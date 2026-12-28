using System.Net;
using Sprout.Application.Features.ListTypes;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class ListTypeTests(SproutApi api) : IAsyncLifetime
{
    private Person _maya = null!;

    public async ValueTask InitializeAsync() => _maya = await api.NewMemberAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_type_can_be_created_renamed_and_deleted()
    {
        var type = await _maya.SendAsync<ListTypeResponse>(
            HttpMethod.Post, "list-types", new { name = " Packing ", blurb = "For trips" });

        (type.Name, type.Blurb, type.Categories.Count, type.ListCount, type.IsDefault, type.HasQuantities)
            .ShouldBe(("Packing", "For trips", 0, 0, false, false));

        // Only the capitals change, so the name does not clash with itself.
        await _maya.SendAsync(HttpMethod.Put, $"list-types/{type.Id}", new { name = "PACKING" });
        (await _maya.GetTypeAsync("PACKING")).Id.ShouldBe(type.Id);

        await _maya.SendAsync(HttpMethod.Delete, $"list-types/{type.Id}");
        (await _maya.GetAsync<List<ListTypeResponse>>("list-types")).ShouldNotContain(other => other.Id == type.Id);
    }

    [Fact]
    public async Task Type_names_are_unique_for_each_person()
    {
        var type = await _maya.GetTypeAsync("Default list");

        await _maya.ShouldBeRefusedAsync(
            HttpStatusCode.Conflict, "conflict", HttpMethod.Post, "list-types", new { name = "grocery LIST" });
        await _maya.ShouldBeRefusedAsync(
            HttpStatusCode.Conflict, "conflict", HttpMethod.Put, $"list-types/{type.Id}", new { name = "grocery LIST" });
    }

    [Fact]
    public async Task Names_are_required_and_limited()
    {
        var type = await _maya.GetTypeAsync();
        var categories = $"list-types/{type.Id}/categories";
        var category = $"{categories}/{type.Categories[0].Id}";

        foreach (var name in new[] { "", new string('a', 81) })
        {
            await _maya.ShouldRefuseFieldAsync("name", HttpMethod.Post, "list-types", new { name });
            await _maya.ShouldRefuseFieldAsync("name", HttpMethod.Put, $"list-types/{type.Id}", new { name });
            await _maya.ShouldRefuseFieldAsync("name", HttpMethod.Post, categories, new { name });
            await _maya.ShouldRefuseFieldAsync("name", HttpMethod.Put, category, new { name });
        }

        await _maya.ShouldRefuseFieldAsync(
            "blurb", HttpMethod.Post, "list-types", new { name = "Packing", blurb = new string('a', 121) });
    }

    [Fact]
    public async Task A_type_with_lists_cannot_be_deleted()
    {
        await _maya.CreateListAsync();
        var type = await _maya.GetTypeAsync();
        type.ListCount.ShouldBe(1);

        var problem = await _maya.ShouldBeRefusedAsync(
            HttpStatusCode.Conflict, "conflict", HttpMethod.Delete, $"list-types/{type.Id}");

        problem.Detail.ShouldBe("Grocery list still has lists. Delete them first.");
    }

    [Fact]
    public async Task Only_groceries_start_with_quantities()
    {
        var types = await _maya.GetAsync<List<ListTypeResponse>>("list-types");

        types.Where(type => type.HasQuantities).Select(type => type.Name).ShouldBe(["Grocery list"]);
    }

    [Fact]
    public async Task Turning_quantities_off_keeps_them()
    {
        var type = await _maya.GetTypeAsync();
        var list = await _maya.CreateListAsync();
        var eggs = await _maya.AddItemAsync(list, "Eggs");
        await _maya.SendAsync(HttpMethod.Put, $"lists/{list}/items/{eggs.Id}/quantity", new { quantity = 12 });

        await SetAsync(false);
        (await _maya.GetTypeAsync()).HasQuantities.ShouldBeFalse();
        (await _maya.GetListAsync(list)).HasQuantities.ShouldBeFalse();

        await SetAsync(true);
        var shown = await _maya.GetListAsync(list);
        shown.HasQuantities.ShouldBeTrue();
        shown.Items.ShouldBe([eggs with { Quantity = 12 }]);

        Task SetAsync(bool hasQuantities) =>
            _maya.SendAsync(HttpMethod.Put, $"list-types/{type.Id}/has-quantities", new { hasQuantities });
    }

    [Fact]
    public async Task Categories_can_be_added_renamed_and_deleted()
    {
        var type = await _maya.GetTypeAsync("Default list");
        var path = $"list-types/{type.Id}/categories";

        await SendAsync(HttpMethod.Post, path, new { name = " Home " });
        var categories = await SendAsync(HttpMethod.Post, path, new { name = "Work" });
        categories.Select(category => category.Name).ShouldBe(["Home", "Work"]);

        await _maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Post, path, new { name = "home" });

        categories = await SendAsync(HttpMethod.Put, $"{path}/{categories[0].Id}", new { name = "House" });
        categories.Select(category => category.Name).ShouldBe(["House", "Work"]);

        categories = await SendAsync(HttpMethod.Delete, $"{path}/{categories[0].Id}");
        categories.Select(category => category.Name).ShouldBe(["Work"]);
        (await _maya.GetTypeAsync("Default list")).Categories.ShouldBe(categories);
    }

    [Fact]
    public async Task Moving_a_category_re_groups_every_list_of_the_type()
    {
        var type = await _maya.GetTypeAsync();
        var (first, second) = (type.Categories[0], type.Categories[1]);
        Guid[] lists = [await _maya.CreateListAsync("Weekly"), await _maya.CreateListAsync("Party")];
        foreach (var list in lists)
        {
            await _maya.AddItemAsync(list, "Bread", second.Id);
            await _maya.AddItemAsync(list, "Apples", first.Id);
        }

        await ShouldShowAsync("Apples", "Bread");
        (await MoveAsync("Down")).Take(2).ShouldBe([second, first]);
        await ShouldShowAsync("Bread", "Apples");
        (await MoveAsync("Up")).ShouldBe(type.Categories);
        (await MoveAsync("Up")).ShouldBe(type.Categories);

        Task<List<CategoryResponse>> MoveAsync(string direction) =>
            SendAsync(HttpMethod.Post, $"list-types/{type.Id}/categories/{first.Id}/move", new { direction });

        async Task ShouldShowAsync(params string[] expected)
        {
            foreach (var list in lists)
            {
                (await _maya.GetListAsync(list)).Items.Select(item => item.Text).ShouldBe(expected);
            }
        }
    }

    [Fact]
    public async Task Deleting_a_category_keeps_its_items_without_one()
    {
        var type = await _maya.GetTypeAsync();
        var list = await _maya.CreateListAsync();
        var apples = await _maya.AddItemAsync(list, "Apples", type.Categories[0].Id);
        var bread = await _maya.AddItemAsync(list, "Bread", type.Categories[1].Id);

        await _maya.SendAsync(HttpMethod.Delete, $"list-types/{type.Id}/categories/{type.Categories[0].Id}");

        (await _maya.GetListAsync(list)).Items.ShouldBe([bread, apples with { CategoryId = null }]);
    }

    [Fact]
    public async Task A_missing_category_is_not_found()
    {
        var type = await _maya.GetTypeAsync();
        var other = (await _maya.GetTypeAsync("Movie & show list")).Categories[0];
        var path = $"list-types/{type.Id}/categories/{other.Id}";

        await ShouldBeMissingAsync(_maya, HttpMethod.Put, path, new { name = "Mine" });
        await ShouldBeMissingAsync(_maya, HttpMethod.Post, $"{path}/move", new { direction = "Up" });
        await ShouldBeMissingAsync(_maya, HttpMethod.Delete, path);
    }

    [Fact]
    public async Task Other_peoples_types_are_not_found_even_when_a_list_is_shared()
    {
        var type = await _maya.GetTypeAsync();
        var nina = await api.NewMemberAsync();
        await _maya.InviteAsync(await _maya.CreateListAsync(), nina.Email);
        var path = $"list-types/{type.Id}";
        var category = $"{path}/categories/{type.Categories[0].Id}";

        await ShouldBeMissingAsync(nina, HttpMethod.Put, path, new { name = "Mine" });
        await ShouldBeMissingAsync(nina, HttpMethod.Put, $"{path}/has-quantities", new { hasQuantities = false });
        await ShouldBeMissingAsync(nina, HttpMethod.Delete, path);
        await ShouldBeMissingAsync(nina, HttpMethod.Post, $"{path}/categories", new { name = "Mine" });
        await ShouldBeMissingAsync(nina, HttpMethod.Put, category, new { name = "Mine" });
        await ShouldBeMissingAsync(nina, HttpMethod.Post, $"{category}/move", new { direction = "Down" });
        await ShouldBeMissingAsync(nina, HttpMethod.Delete, category);

        (await _maya.GetTypeAsync()).Categories.ShouldBe(type.Categories);
    }

    private Task<List<CategoryResponse>> SendAsync(HttpMethod method, string path, object? body = null) =>
        _maya.SendAsync<List<CategoryResponse>>(method, path, body);

    private static async Task ShouldBeMissingAsync(
        Person person, HttpMethod method, string path, object? body = null) =>
        await person.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", method, path, body);
}
