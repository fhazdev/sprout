using Sprout.Application.Features.Items;
using Sprout.Application.Features.Lists.CreateList;
using Sprout.Application.Features.Lists.GetList;
using Sprout.Application.Features.ListTypes;
using Sprout.Application.Features.Members;

namespace Sprout.IntegrationTests.Support;

/// <summary>Requests that many tests need on the way to what they check.</summary>
internal static class Requests
{
    public static async Task<ListTypeResponse> GetTypeAsync(this Person person, string name = "Grocery list") =>
        (await person.GetAsync<List<ListTypeResponse>>("list-types")).Single(type => type.Name == name);

    /// <summary>Creates a list of one of the person's types, and returns its id.</summary>
    public static async Task<Guid> CreateListAsync(
        this Person person, string name = "Groceries", string type = "Grocery list")
    {
        var listTypeId = (await person.GetTypeAsync(type)).Id;
        return (await person.SendAsync<CreateListResponse>(HttpMethod.Post, "lists", new { listTypeId, name })).Id;
    }

    public static Task<ListResponse> GetListAsync(this Person person, Guid listId) =>
        person.GetAsync<ListResponse>($"lists/{listId}");

    public static Task<ItemResponse> AddItemAsync(
        this Person person, Guid listId, string text, Guid? categoryId = null, DateOnly? dueOn = null) =>
        person.SendAsync<ItemResponse>(
            HttpMethod.Post, $"lists/{listId}/items", new { text, categoryId, dueOn });

    public static Task<MemberResponse> InviteAsync(this Person person, Guid listId, string email) =>
        person.SendAsync<MemberResponse>(HttpMethod.Post, $"lists/{listId}/members", new { email });
}
