using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Users;
using Sprout.Infrastructure.Persistence;

namespace Sprout.IntegrationTests;

/// <summary>Checks what the migrations build, above all the rules that only the database can enforce.</summary>
public sealed class SchemaTests : IAsyncLifetime
{
    private readonly SproutApi _api;
    private readonly AsyncServiceScope _scope;
    private readonly AppDbContext _db;

    private readonly User _owner = NewUser("Maya Kern");
    private readonly User _friend = NewUser("Nina Boye");
    private readonly ListType _type;
    private readonly TodoList _list;

    public SchemaTests(SproutApi api)
    {
        _api = api;
        _scope = api.Services.CreateAsyncScope();
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _type = ListType.Create(_owner.Id, "Grocery list", categories: ["Produce", "Dairy"]);
        _list = TodoList.Create(_owner.Id, "Groceries", _type.Id);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Category Produce => _type.OrderedCategories[0];

    public async ValueTask InitializeAsync()
    {
        _db.AddRange(_owner, _friend, _type, _list);
        await _db.SaveChangesAsync(Ct);
    }

    public async ValueTask DisposeAsync() => await _scope.DisposeAsync();

    [Fact]
    public async Task Everything_on_a_list_is_saved_and_loaded()
    {
        var milk = _list.AddItem("Milk", Produce.Id, new DateOnly(2027, 1, 15), _owner.Id);
        milk.SetQuantity(3);
        milk.SetCompleted(true, _owner.Id, new(2027, 1, 15, 10, 30, 0, TimeSpan.Zero));
        _list.AddItem("Stamps", null, null, _owner.Id);
        var friend = _list.Invite("nina@example.com");
        friend.Accept(_friend.Id);
        friend.SetSort(SortMode.Alphabetical);
        _list.Invite("sam@example.com");
        await SaveAndForgetAsync();

        var list = await _db.TodoLists
            .Include(list => list.ListType!.Categories)
            .Include(list => list.Items)
            .Include(list => list.Members)
            .SingleAsync(list => list.Id == _list.Id, Ct);

        list.ListType!.OrderedCategories.Select(category => category.Name).ShouldBe(["Produce", "Dairy"]);
        var items = ItemOrdering.Sort(list.Items, list.ListType, SortMode.MyOrder);
        items.Select(item => (item.Text, item.CategoryId, item.DueOn, item.Quantity, item.CompletedBy)).ShouldBe(
        [
            ("Milk", Produce.Id, new DateOnly(2027, 1, 15), 3, _owner.Id),
            ("Stamps", null, null, 1, null),
        ]);
        list.MemberFor(_owner.Id)!.Role.ShouldBe(ListRole.Owner);
        list.MemberFor(_friend.Id)!.Sort.ShouldBe(SortMode.Alphabetical);
        list.Members.Single(member => member.UserId is null).InvitedEmail.ShouldBe("sam@example.com");
    }

    [Fact]
    public async Task A_category_and_the_items_using_it_can_be_changed_in_one_save()
    {
        var item = _list.AddItem("Rocket", Produce.Id, null, _owner.Id);
        await _db.SaveChangesAsync(Ct);

        item.ClearCategory();
        _type.RemoveCategory(Produce.Id);
        await SaveAndForgetAsync();

        (await _db.TodoItems.SingleAsync(saved => saved.Id == item.Id, Ct)).CategoryId.ShouldBeNull();
        (await _db.Categories.CountAsync(category => category.ListTypeId == _type.Id, Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task Deleting_an_account_deletes_its_lists_but_keeps_its_items_on_other_lists()
    {
        // The friend has a list of their own, using their own type and category.
        var type = ListType.Create(_friend.Id, "Reading list", categories: ["Fiction"]);
        var ownList = TodoList.Create(_friend.Id, "Someday", type.Id);
        ownList.AddItem("Piranesi", type.Categories[0].Id, null, _friend.Id);
        _db.AddRange(type, ownList);

        // They also added and ticked an item on the owner's list.
        _list.Invite("nina@example.com").Accept(_friend.Id);
        var shared = _list.AddItem("Milk", null, null, _friend.Id);
        shared.SetCompleted(true, _friend.Id, new(2027, 1, 15, 10, 30, 0, TimeSpan.Zero));
        await SaveAndForgetAsync();

        await _db.Users.Where(user => user.Id == _friend.Id).ExecuteDeleteAsync(Ct);

        (await _db.TodoLists.AnyAsync(list => list.Id == ownList.Id, Ct)).ShouldBeFalse();
        (await _db.ListTypes.AnyAsync(saved => saved.Id == type.Id, Ct)).ShouldBeFalse();
        (await _db.ListMembers.CountAsync(member => member.TodoListId == _list.Id, Ct)).ShouldBe(1);
        var kept = await _db.TodoItems.SingleAsync(item => item.Id == shared.Id, Ct);
        (kept.Text, kept.IsCompleted, kept.CreatedBy, kept.CompletedBy).ShouldBe(("Milk", true, null, null));
    }

    [Fact]
    public async Task A_type_or_category_in_use_cannot_be_deleted()
    {
        _list.AddItem("Rocket", Produce.Id, null, _owner.Id);
        await _db.SaveChangesAsync(Ct);

        await ShouldBreakAsync(
            "fk_todo_lists_list_types_list_type_id",
            () => _db.ListTypes.Where(type => type.Id == _type.Id).ExecuteDeleteAsync(Ct));
        await ShouldBreakAsync(
            "fk_todo_items_categories_category_id",
            () => _db.Categories.Where(category => category.Id == Produce.Id).ExecuteDeleteAsync(Ct));
    }

    [Fact]
    public async Task Removing_a_category_does_not_silently_clear_it_from_loaded_items()
    {
        _list.AddItem("Rocket", Produce.Id, null, _owner.Id);
        await _db.SaveChangesAsync(Ct);

        _type.RemoveCategory(Produce.Id);

        await ShouldBreakAsync("fk_todo_items_categories_category_id", () => _db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Two_category_moves_at_the_same_time_cannot_both_be_saved()
    {
        await SaveNewAsync(ListType.Create(_owner.Id, "Reading list", categories: ["A", "B", "C"]));
        await using var otherScope = _api.Services.CreateAsyncScope();
        var otherDb = otherScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mine = await LoadAsync(_db);
        var theirs = await LoadAsync(otherDb);

        mine.MoveCategoryUp(mine.OrderedCategories[1].Id);
        theirs.MoveCategoryDown(theirs.OrderedCategories[1].Id);
        await SaveAndForgetAsync();

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => otherDb.SaveChangesAsync(Ct));
        (await LoadAsync(_db)).OrderedCategories.Select(category => (category.Name, category.Position))
            .ShouldBe([("B", 0), ("A", 1), ("C", 2)]);

        Task<ListType> LoadAsync(AppDbContext db) => db.ListTypes
            .Include(type => type.Categories)
            .SingleAsync(type => type.OwnerId == _owner.Id && type.Name == "Reading list", Ct);
    }

    [Fact]
    public async Task Names_are_unique_even_with_different_capitals()
    {
        await ShouldBreakAsync(
            "ix_list_types_owner_id_name",
            () => SaveNewAsync(ListType.Create(_owner.Id, "GROCERY LIST")));
        await ShouldBreakAsync(
            "ix_categories_list_type_id_name",
            () => _db.Categories.Where(category => category.Id == Produce.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(category => category.Name, "DAIRY"), Ct));

        // Another person can use the same name.
        await SaveNewAsync(ListType.Create(_friend.Id, "Grocery list"));
    }

    [Fact]
    public async Task A_person_has_one_default_type()
    {
        await SaveNewAsync(ListType.Create(_owner.Id, "Default list", isDefault: true));

        await ShouldBreakAsync(
            "ix_list_types_one_default",
            () => SaveNewAsync(ListType.Create(_owner.Id, "Another", isDefault: true)));
    }

    [Fact]
    public async Task A_list_has_one_owner_and_each_person_once()
    {
        var friend = _list.Invite("nina@example.com");
        friend.Accept(_friend.Id);
        var invitation = _list.Invite("sam@example.com");
        await _db.SaveChangesAsync(Ct);

        invitation.Accept(_friend.Id);
        await ShouldBreakAsync("ix_list_members_todo_list_id_user_id", () => _db.SaveChangesAsync(Ct));

        await ShouldBreakAsync(
            "ix_list_members_one_owner",
            () => _db.ListMembers.Where(member => member.Id == friend.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(member => member.Role, ListRole.Owner), Ct));
    }

    [Fact]
    public async Task An_active_member_must_have_an_account()
    {
        var invitation = _list.Invite("sam@example.com");
        await _db.SaveChangesAsync(Ct);

        await ShouldBreakAsync(
            "ck_list_members_status",
            () => _db.ListMembers.Where(member => member.Id == invitation.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(member => member.Status, MembershipStatus.Active), Ct));
    }

    [Fact]
    public async Task An_account_is_unique_by_address_and_by_sign_in_id()
    {
        await ShouldBreakAsync(
            "ix_users_email", () => SaveNewAsync(User.Create(Guid.NewGuid().ToString(), _owner.Email, null)));
        await ShouldBreakAsync(
            "ix_users_sign_in_id",
            () => SaveNewAsync(User.Create(_owner.SignInId, $"{Guid.NewGuid()}@example.com", null)));
    }

    [Fact]
    public async Task An_approved_address_added_by_hand_must_be_lower_case() =>
        await ShouldBreakAsync(
            "ck_approved_emails_lower_case",
            () => _db.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO approved_emails (id, email, created_at, updated_at)
                VALUES (gen_random_uuid(), 'Nina@example.com', now(), now())
                """,
                Ct));

    private static User NewUser(string name) =>
        User.Create(Guid.NewGuid().ToString(), $"{Guid.NewGuid()}@example.com", name);

    private async Task SaveAndForgetAsync()
    {
        await _db.SaveChangesAsync(Ct);
        _db.ChangeTracker.Clear();
    }

    private async Task SaveNewAsync(object entity)
    {
        _db.Add(entity);
        await SaveAndForgetAsync();
    }

    /// <summary>Checks that Postgres refuses the change because of this constraint, and not for another reason.</summary>
    private async Task ShouldBreakAsync(string constraint, Func<Task> change)
    {
        var exception = await Should.ThrowAsync<Exception>(change);

        var error = (exception as PostgresException ?? exception.InnerException).ShouldBeOfType<PostgresException>();
        error.ConstraintName.ShouldBe(constraint);
        _db.ChangeTracker.Clear();
    }
}
