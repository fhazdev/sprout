using System.Net;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Runtime;
using Microsoft.EntityFrameworkCore;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.Application.Features.ListTypes;
using Sprout.Domain.Lists;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class DeleteAccountTests(SproutApi api)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Deleting_an_account_removes_everything_the_person_owns()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync("Nina Boye");
        var id = (await maya.SignInAsync()).Id;
        var list = await maya.CreateListAsync();
        await maya.AddItemAsync(list, "Milk", (await maya.GetTypeAsync()).Categories[0].Id);
        await maya.InviteAsync(list, nina.Email);
        await nina.AddItemAsync(list, "Bread");

        await DeleteAsync(maya);

        await api.WithDbAsync(async db =>
        {
            (await db.Users.AnyAsync(user => user.Id == id, Ct)).ShouldBeFalse();
            (await db.ListTypes.AnyAsync(type => type.OwnerId == id, Ct)).ShouldBeFalse();
            (await db.TodoLists.AnyAsync(saved => saved.OwnerId == id, Ct)).ShouldBeFalse();
            (await db.TodoItems.AnyAsync(item => item.TodoListId == list, Ct)).ShouldBeFalse();
            (await db.ListMembers.AnyAsync(member => member.TodoListId == list, Ct)).ShouldBeFalse();
        });
        (await nina.GetAsync<List<ListSummaryResponse>>("lists")).ShouldBeEmpty();
        (await nina.GetAsync<List<ListTypeResponse>>("list-types")).Count.ShouldBe(3);
    }

    [Fact]
    public async Task Items_on_other_peoples_lists_stay_without_the_persons_name()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync("Nina Boye");
        var list = await nina.CreateListAsync();
        await nina.InviteAsync(list, maya.Email);
        var item = await maya.AddItemAsync(list, "Milk");
        await maya.SendAsync(HttpMethod.Put, $"lists/{list}/items/{item.Id}/completed", new { isCompleted = true });

        await DeleteAsync(maya);

        var kept = await nina.GetListAsync(list);
        kept.Items.ShouldHaveSingleItem().Text.ShouldBe("Milk");
        kept.Members.ShouldHaveSingleItem().Email.ShouldBe(nina.Email);
        await api.WithDbAsync(async db =>
        {
            var saved = await db.TodoItems.SingleAsync(saved => saved.Id == item.Id, Ct);
            (saved.CreatedBy, saved.CompletedBy, saved.IsCompleted).ShouldBe((null, null, true));
        });
    }

    [Fact]
    public async Task No_copy_of_the_address_is_left()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync("Nina Boye");
        await nina.InviteAsync(await nina.CreateListAsync(), maya.Email);
        // An invitation that arrived during sign-in waits until the next one.
        var waiting = await nina.CreateListAsync("Waiting");
        await api.WithDbAsync(async db =>
        {
            (await db.TodoLists.Include(list => list.Members).SingleAsync(list => list.Id == waiting, Ct))
                .Invite(maya.Email);
            await db.SaveChangesAsync(Ct);
        });

        await DeleteAsync(maya);

        await api.WithDbAsync(async db =>
        {
            (await db.ApprovedEmails.AnyAsync(approved => approved.Email == maya.Email, Ct)).ShouldBeFalse();
            (await db.ListMembers.AnyAsync(member => member.InvitedEmail == maya.Email, Ct)).ShouldBeFalse();
        });
        api.UserPool.Deleted.Count(username => username == maya.Username).ShouldBe(1);
    }

    [Fact]
    public async Task Coming_back_needs_a_new_invitation_and_starts_again()
    {
        var maya = await api.NewMemberAsync();
        var before = await maya.SignInAsync();
        await maya.CreateListAsync();
        await DeleteAsync(maya);

        await maya.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Get, "lists");
        await maya.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Post, "sign-in");

        await api.ApproveAsync(maya.Email);
        (await maya.SignInAsync()).Id.ShouldNotBe(before.Id);
        (await maya.GetAsync<List<ListSummaryResponse>>("lists")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Nothing_is_deleted_when_Cognito_does_not_answer()
    {
        await ShouldBeKeptAsync(new AmazonServiceException("Not now."));
        await ShouldBeKeptAsync(new HttpRequestException("No connection."));

        async Task ShouldBeKeptAsync(Exception exception)
        {
            var maya = await api.NewMemberAsync();
            await maya.CreateListAsync();
            api.UserPool.Fail(maya.Username, exception);

            await maya.ShouldBeRefusedAsync(
                HttpStatusCode.ServiceUnavailable, "sign_in_unavailable", HttpMethod.Delete, "account");

            (await maya.GetAsync<List<ListSummaryResponse>>("lists")).Count.ShouldBe(1);
            await DeleteAsync(maya);
        }
    }

    [Fact]
    public async Task Someone_already_gone_from_Cognito_can_still_delete_their_account()
    {
        var maya = await api.NewMemberAsync();
        api.UserPool.Fail(maya.Username, new UserNotFoundException("Gone."));

        await DeleteAsync(maya);

        await maya.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Get, "lists");
    }

    [Fact]
    public async Task A_list_created_at_the_same_moment_refuses_the_deletion_and_it_can_be_repeated()
    {
        var maya = await api.NewMemberAsync();
        api.BeforeSave.Once(
            db => db.ChangeTracker.Entries().Any(entry =>
                entry.State == EntityState.Deleted && entry.Entity is Domain.Users.User user && user.Email == maya.Email),
            () => maya.CreateListAsync());

        await maya.ShouldBeRefusedAsync(HttpStatusCode.Conflict, "conflict", HttpMethod.Delete, "account");
        (await maya.GetAsync<List<ListSummaryResponse>>("lists")).Count.ShouldBe(1);

        await DeleteAsync(maya);
    }

    [Fact]
    public async Task Where_the_user_pool_is_shared_Cognito_is_left_alone()
    {
        await using var local = api.WithWebHostBuilder(builder => builder.UseSetting("SignIn:UserPoolId", ""));
        var maya = await api.NewMemberAsync();
        var mayaLocally = new Person(local.CreateClient(), maya.SignInId, maya.Email);
        mayaLocally.UseToken(SignInProvider.TokenFor(maya.SignInId));

        await DeleteAsync(mayaLocally);

        api.UserPool.Deleted.ShouldNotContain(maya.Username);
    }

    private static async Task DeleteAsync(Person person)
    {
        using var response = await person.SendAsync(HttpMethod.Delete, "account");
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
