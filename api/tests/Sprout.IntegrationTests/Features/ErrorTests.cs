using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Abstractions;
using Sprout.Application.Errors;
using Sprout.Domain.ListTypes;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class ErrorTests(SproutApi api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("{")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"sort": 1}""")]
    [InlineData("""{"sort": "Random"}""")]
    public async Task A_request_that_cannot_be_read_is_refused(string body)
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();

        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Put, $"lists/{list}/sort", body);
    }

    [Fact]
    public async Task Leaving_out_a_field_does_not_count_as_clearing_it()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var item = await maya.AddItemAsync(list, "Milk", dueOn: new DateOnly(2027, 1, 15));
        var path = $"lists/{list}/items/{item.Id}";

        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Put, $"{path}/completed", new { });
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Put, path, new { text = "Milk" });
    }

    [Fact]
    public async Task An_unknown_address_is_not_found()
    {
        var maya = await api.NewMemberAsync();

        await maya.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", HttpMethod.Get, "nothing-here");
        await maya.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", HttpMethod.Get, "lists/not-an-id");
    }

    /// <summary>JSON allows this character in text, but Postgres does not.</summary>
    [Fact]
    public async Task Null_characters_are_removed()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();

        (await maya.AddItemAsync(list, "Mi\0lk")).Text.ShouldBe("Milk");
        await maya.SendAsync(HttpMethod.Post, "list-types", new { name = "Pack\0ing", blurb = "For \0trips" });
        (await maya.GetTypeAsync("Packing")).Blurb.ShouldBe("For trips");
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Post, $"lists/{list}/items", new { text = "\0" });
    }

    [Fact]
    public async Task Changes_that_meet_in_the_database_are_a_conflict()
    {
        var maya = await api.NewMemberAsync();
        var type = await maya.GetTypeAsync();
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        // Loaded before the other request changes it.
        var stale = (await db.ListTypes.FindAsync([type.Id], Ct))!;
        await maya.SendAsync(HttpMethod.Put, $"list-types/{type.Id}", new { name = "Food" });
        stale.Rename("Shopping");
        await Should.ThrowAsync<ConflictException>(() => db.SaveChangesAsync(Ct));

        db.ListTypes.Entry(stale).State = EntityState.Detached;
        db.ListTypes.Add(ListType.Create(stale.OwnerId, "food"));
        await Should.ThrowAsync<ConflictException>(() => db.SaveChangesAsync(Ct));
    }
}
