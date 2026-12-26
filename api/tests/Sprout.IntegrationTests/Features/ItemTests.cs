using System.Net;
using Microsoft.EntityFrameworkCore;
using Sprout.Application.Features.Items;
using Sprout.Domain.Lists;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class ItemTests(SproutApi api) : IAsyncLifetime
{
    private Person _maya = null!;
    private Guid _list;

    public async ValueTask InitializeAsync()
    {
        _maya = await api.NewMemberAsync();
        _list = await _maya.CreateListAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Items_are_added_at_the_end()
    {
        var category = (await _maya.GetTypeAsync()).Categories[0].Id;

        var milk = await _maya.AddItemAsync(_list, " Milk ", category, new DateOnly(2027, 1, 15));
        var stamps = await _maya.AddItemAsync(_list, "Stamps");

        milk.ShouldBe(new ItemResponse(milk.Id, "Milk", category, new DateOnly(2027, 1, 15), 1, false, 0));
        stamps.ShouldBe(new ItemResponse(stamps.Id, "Stamps", null, null, 1, false, 1));
        (await _maya.GetListAsync(_list)).Items.ShouldBe([milk, stamps]);
    }

    [Fact]
    public async Task An_edit_replaces_the_text_category_and_date()
    {
        var category = (await _maya.GetTypeAsync()).Categories[1].Id;
        var item = await _maya.AddItemAsync(_list, "Bred", dueOn: new DateOnly(2027, 1, 15));

        var edited = await _maya.SendAsync<ItemResponse>(
            HttpMethod.Put, Path(item), new { text = "Bread", categoryId = category, dueOn = (string?)null });

        edited.ShouldBe(item with { Text = "Bread", CategoryId = category, DueOn = null });
        (await _maya.GetListAsync(_list)).Items.ShouldBe([edited]);
    }

    [Fact]
    public async Task Ticking_an_item_twice_leaves_it_ticked()
    {
        var item = await _maya.AddItemAsync(_list, "Milk");

        (await SetCompletedAsync(true)).IsCompleted.ShouldBeTrue();
        (await SetCompletedAsync(true)).IsCompleted.ShouldBeTrue();
        (await SetCompletedAsync(false)).IsCompleted.ShouldBeFalse();

        Task<ItemResponse> SetCompletedAsync(bool isCompleted) =>
            _maya.SendAsync<ItemResponse>(HttpMethod.Put, $"{Path(item)}/completed", new { isCompleted });
    }

    [Fact]
    public async Task When_two_people_tick_an_item_at_once_the_first_is_kept()
    {
        var nina = await api.NewMemberAsync();
        await _maya.InviteAsync(_list, nina.Email);
        var item = await _maya.AddItemAsync(_list, "Milk");
        var path = $"{Path(item)}/completed";
        var body = new { isCompleted = true };
        api.BeforeSave.Once(
            db => db.ChangeTracker.Entries<TodoItem>().Any(entry => entry.Entity.Id == item.Id),
            () => nina.SendAsync(HttpMethod.Put, path, body));

        await _maya.ShouldBeRefusedAsync(HttpStatusCode.Conflict, "conflict", HttpMethod.Put, path, body);

        var ninaId = (await nina.SignInAsync()).Id;
        await api.WithDbAsync(async db =>
            (await db.TodoItems.SingleAsync(saved => saved.Id == item.Id, TestContext.Current.CancellationToken))
                .CompletedBy.ShouldBe(ninaId));
    }

    [Fact]
    public async Task A_quantity_can_be_set_within_the_limits()
    {
        var item = await _maya.AddItemAsync(_list, "Eggs");

        (await _maya.SendAsync<ItemResponse>(HttpMethod.Put, $"{Path(item)}/quantity", new { quantity = 12 }))
            .Quantity.ShouldBe(12);

        await _maya.ShouldRefuseFieldAsync("quantity", HttpMethod.Put, $"{Path(item)}/quantity", new { quantity = 0 });
        await _maya.ShouldRefuseFieldAsync("quantity", HttpMethod.Put, $"{Path(item)}/quantity", new { quantity = 1000 });
    }

    [Fact]
    public async Task An_item_can_be_deleted()
    {
        var item = await _maya.AddItemAsync(_list, "Milk");

        await _maya.SendAsync(HttpMethod.Delete, Path(item));

        (await _maya.GetListAsync(_list)).Items.ShouldBeEmpty();
        await _maya.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", HttpMethod.Delete, Path(item));
    }

    [Fact]
    public async Task An_item_needs_text()
    {
        var item = await _maya.AddItemAsync(_list, "Milk");

        (await _maya.ShouldRefuseFieldAsync("text", HttpMethod.Post, $"lists/{_list}/items", new { text = " " }))
            .ShouldBe("Type what needs doing.");
        await _maya.ShouldRefuseFieldAsync(
            "text", HttpMethod.Post, $"lists/{_list}/items", new { text = new string('a', 501) });
        await _maya.ShouldRefuseFieldAsync(
            "text", HttpMethod.Put, Path(item), new { text = "", categoryId = (Guid?)null, dueOn = (string?)null });
    }

    [Fact]
    public async Task A_category_must_come_from_the_lists_own_type()
    {
        var film = (await _maya.GetTypeAsync("Movie & show list")).Categories[0].Id;
        var item = await _maya.AddItemAsync(_list, "Milk");

        await _maya.ShouldRefuseFieldAsync(
            "categoryId", HttpMethod.Post, $"lists/{_list}/items", new { text = "Bread", categoryId = film });
        await _maya.ShouldRefuseFieldAsync(
            "categoryId", HttpMethod.Put, Path(item), new { text = "Milk", categoryId = film, dueOn = (string?)null });
    }

    [Fact]
    public async Task An_item_cannot_be_reached_through_another_list()
    {
        var item = await _maya.AddItemAsync(_list, "Milk");
        var otherList = await _maya.CreateListAsync("Errands");

        var problem = await _maya.ShouldBeRefusedAsync(
            HttpStatusCode.NotFound, "not_found", HttpMethod.Delete, $"lists/{otherList}/items/{item.Id}");

        problem.Detail.ShouldBe("That item could not be found.");
    }

    [Fact]
    public async Task Everyone_on_a_list_can_change_its_items()
    {
        var nina = await api.NewMemberAsync();
        await _maya.InviteAsync(_list, nina.Email);
        var milk = await _maya.AddItemAsync(_list, "Milk");

        await nina.AddItemAsync(_list, "Bread");
        await nina.SendAsync(HttpMethod.Put, $"{Path(milk)}/completed", new { isCompleted = true });

        (await _maya.GetListAsync(_list)).Items.Select(item => (item.Text, item.IsCompleted))
            .ShouldBe([("Bread", false), ("Milk", true)]);
    }

    private string Path(ItemResponse item) => $"lists/{_list}/items/{item.Id}";
}
