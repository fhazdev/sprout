using System.Net;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.Domain.Lists;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class ListTests(SproutApi api)
{
    [Fact]
    public async Task A_new_list_is_empty_and_belongs_to_its_creator()
    {
        var maya = await api.NewMemberAsync("Maya Kern");
        var type = await maya.GetTypeAsync("Grocery list");

        using var response = await maya.SendAsync(HttpMethod.Post, "lists", new { listTypeId = type.Id, name = " Groceries " });

        var path = response.Headers.Location!.AbsolutePath;
        var list = await maya.GetListAsync(Guid.Parse(path.Split('/')[^1]));
        path.ShouldBe($"/api/v1/lists/{list.Id}");
        (list.Name, list.TypeName, list.ListTypeId).ShouldBe(("Groceries", "Grocery list", type.Id));
        (list.Sort, list.ShowCompleted, list.IsPlain, list.MyRole)
            .ShouldBe((SortMode.Category, false, true, ListRole.Owner));
        list.Categories.ShouldBe(type.Categories);
        list.Items.ShouldBeEmpty();
        var member = list.Members.ShouldHaveSingleItem();
        (member.DisplayName, member.Email, member.Role, member.IsYou)
            .ShouldBe(("Maya Kern", maya.Email, ListRole.Owner, true));
    }

    [Fact]
    public async Task A_list_without_a_name_gets_one()
    {
        var maya = await api.NewMemberAsync();
        var listTypeId = (await maya.GetTypeAsync()).Id;

        await maya.SendAsync(HttpMethod.Post, "lists", new { listTypeId });

        (await maya.GetAsync<List<ListSummaryResponse>>("lists")).ShouldHaveSingleItem().Name.ShouldBe("Untitled list");
    }

    [Fact]
    public async Task A_list_needs_one_of_your_own_types()
    {
        var maya = await api.NewMemberAsync();
        var otherType = await (await api.NewMemberAsync()).GetTypeAsync();

        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.NotFound, "not_found", HttpMethod.Post, "lists", new { listTypeId = otherType.Id });
        (await maya.ShouldRefuseFieldAsync("listTypeId", HttpMethod.Post, "lists", new { listTypeId = Guid.Empty }))
            .ShouldBe("Choose a list type.");
        await maya.ShouldRefuseFieldAsync(
            "name", HttpMethod.Post, "lists", new { listTypeId = Guid.NewGuid(), name = new string('a', 121) });
    }

    [Fact]
    public async Task Your_lists_show_the_most_recently_changed_first()
    {
        var maya = await api.NewMemberAsync("Maya Kern");
        var nina = await api.NewMemberAsync("Nina Boye");
        var groceries = await maya.CreateListAsync("Groceries");
        var errands = await maya.CreateListAsync("Errands", "Default list");
        await nina.CreateListAsync("Not shared");
        var sam = api.NewPerson();
        await api.ApproveAsync(sam.Email);
        await maya.InviteAsync(groceries, sam.Email);
        await maya.InviteAsync(groceries, nina.Email);
        await maya.AddItemAsync(groceries, "Milk");
        var bread = await maya.AddItemAsync(groceries, "Bread");
        await maya.SendAsync(HttpMethod.Put, $"lists/{groceries}/items/{bread.Id}/completed", new { isCompleted = true });

        var lists = await maya.GetAsync<List<ListSummaryResponse>>("lists");

        lists.Select(list => (list.Id, list.Name, list.TypeName, list.OpenCount)).ShouldBe(
            [(groceries, "Groceries", "Grocery list", 1), (errands, "Errands", "Default list", 0)]);
        lists[0].TypeColor.ShouldBe((await maya.GetTypeAsync("Grocery list")).Categories[0].Color);
        lists[0].Members.Select(member => (member.Role, member.Status, member.IsYou)).ShouldBe(
        [
            (ListRole.Owner, MembershipStatus.Active, true),
            (ListRole.Editor, MembershipStatus.Active, false),
            (ListRole.Editor, MembershipStatus.Invited, false),
        ]);
        (await nina.GetAsync<List<ListSummaryResponse>>("lists")).Select(list => list.Name)
            .ShouldBe(["Groceries", "Not shared"]);
    }

    [Fact]
    public async Task Items_are_sorted_the_way_you_chose_with_completed_ones_last()
    {
        var maya = await api.NewMemberAsync();
        var categories = (await maya.GetTypeAsync()).Categories;
        var list = await maya.CreateListAsync();
        await maya.AddItemAsync(list, "Yoghurt", categories[2].Id, new DateOnly(2027, 1, 20));
        await maya.AddItemAsync(list, "Stamps");
        await maya.AddItemAsync(list, "Apples", categories[0].Id, new DateOnly(2027, 1, 25));
        foreach (var text in new[] { "First done", "Last done" })
        {
            var item = await maya.AddItemAsync(list, text);
            await maya.SendAsync(HttpMethod.Put, $"lists/{list}/items/{item.Id}/completed", new { isCompleted = true });
        }

        await ShouldShowAsync(SortMode.Category, ["Apples", "Yoghurt", "Stamps", "Last done", "First done"]);
        await ShouldShowAsync(SortMode.MyOrder, ["Yoghurt", "Stamps", "Apples", "Last done", "First done"]);
        await ShouldShowAsync(SortMode.DueDate, ["Yoghurt", "Apples", "Stamps", "Last done", "First done"]);
        await ShouldShowAsync(SortMode.Alphabetical, ["Apples", "Stamps", "Yoghurt", "Last done", "First done"]);

        async Task ShouldShowAsync(SortMode sort, string[] expected)
        {
            await maya.SendAsync(HttpMethod.Put, $"lists/{list}/sort", new { sort });

            var saved = await maya.GetListAsync(list);
            (saved.Sort, saved.IsPlain).ShouldBe((sort, false));
            saved.Items.Select(item => item.Text).ShouldBe(expected, sort.ToString());
        }
    }

    [Fact]
    public async Task View_settings_are_your_own()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        await maya.InviteAsync(list, nina.Email);

        await nina.SendAsync(HttpMethod.Put, $"lists/{list}/sort", new { sort = "DueDate" });
        await nina.SendAsync(HttpMethod.Put, $"lists/{list}/show-completed", new { showCompleted = true });

        var hers = await maya.GetListAsync(list);
        var theirs = await nina.GetListAsync(list);
        (hers.Sort, hers.ShowCompleted, hers.MyRole).ShouldBe((SortMode.Category, false, ListRole.Owner));
        (theirs.Sort, theirs.ShowCompleted, theirs.MyRole).ShouldBe((SortMode.DueDate, true, ListRole.Editor));
    }

    [Fact]
    public async Task A_list_can_be_renamed_and_deleted()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        await maya.AddItemAsync(list, "Milk");

        await maya.SendAsync(HttpMethod.Put, $"lists/{list}", new { name = "Weekly shop" });
        (await maya.GetListAsync(list)).Name.ShouldBe("Weekly shop");
        (await maya.ShouldRefuseFieldAsync("name", HttpMethod.Put, $"lists/{list}", new { name = " " }))
            .ShouldBe("Give the list a name.");

        await maya.SendAsync(HttpMethod.Delete, $"lists/{list}");
        await maya.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", HttpMethod.Get, $"lists/{list}");
    }

    [Fact]
    public async Task Only_the_owner_can_rename_delete_or_share_a_list()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var member = await maya.InviteAsync(list, nina.Email);

        await ShouldBeForbiddenAsync(HttpMethod.Put, $"lists/{list}", new { name = "Mine" });
        await ShouldBeForbiddenAsync(HttpMethod.Delete, $"lists/{list}");
        await ShouldBeForbiddenAsync(HttpMethod.Post, $"lists/{list}/members", new { email = "sam@example.com" });
        await ShouldBeForbiddenAsync(HttpMethod.Delete, $"lists/{list}/members/{member.Id}");

        Task ShouldBeForbiddenAsync(HttpMethod method, string path, object? body = null) =>
            nina.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "forbidden", method, path, body);
    }

    [Fact]
    public async Task Someone_who_is_not_on_a_list_cannot_tell_that_it_exists()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var item = await maya.AddItemAsync(list, "Milk");
        var owner = (await maya.GetListAsync(list)).Members[0];
        var stranger = await api.NewMemberAsync();

        await ShouldBeMissingAsync(HttpMethod.Get, "");
        await ShouldBeMissingAsync(HttpMethod.Put, "", new { name = "Mine" });
        await ShouldBeMissingAsync(HttpMethod.Delete, "");
        await ShouldBeMissingAsync(HttpMethod.Put, "/sort", new { sort = "MyOrder" });
        await ShouldBeMissingAsync(HttpMethod.Put, "/show-completed", new { showCompleted = true });
        await ShouldBeMissingAsync(HttpMethod.Post, "/items", new { text = "Bread" });
        await ShouldBeMissingAsync(
            HttpMethod.Put, $"/items/{item.Id}", new { text = "Bread", categoryId = (Guid?)null, dueOn = (string?)null });
        await ShouldBeMissingAsync(HttpMethod.Put, $"/items/{item.Id}/completed", new { isCompleted = true });
        await ShouldBeMissingAsync(HttpMethod.Put, $"/items/{item.Id}/quantity", new { quantity = 2 });
        await ShouldBeMissingAsync(HttpMethod.Delete, $"/items/{item.Id}");
        await ShouldBeMissingAsync(HttpMethod.Post, "/members", new { email = stranger.Email });
        await ShouldBeMissingAsync(HttpMethod.Delete, $"/members/{owner.Id}");

        (await maya.GetListAsync(list)).Items.ShouldHaveSingleItem().ShouldBe(item);

        async Task ShouldBeMissingAsync(HttpMethod method, string path, object? body = null)
        {
            var problem = await stranger.ShouldBeRefusedAsync(
                HttpStatusCode.NotFound, "not_found", method, $"lists/{list}{path}", body);
            problem.Detail.ShouldBe("That list could not be found.");
        }
    }
}
