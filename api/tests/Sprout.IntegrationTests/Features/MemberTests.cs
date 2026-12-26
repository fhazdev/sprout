using System.Net;
using Sprout.Application.Features.Lists.GetLists;
using Sprout.Domain.Lists;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

public sealed class MemberTests(SproutApi api)
{
    [Fact]
    public async Task Someone_with_an_account_joins_at_once()
    {
        var maya = await api.NewMemberAsync("Maya Kern");
        var nina = await api.NewMemberAsync("Nina Boye");
        var list = await maya.CreateListAsync();

        var member = await maya.InviteAsync(list, nina.Email.ToUpperInvariant());

        (member.DisplayName, member.Email, member.Initials, member.Role, member.Status, member.IsYou)
            .ShouldBe(("Nina Boye", nina.Email, "NB", ListRole.Editor, MembershipStatus.Active, false));
        (await maya.GetListAsync(list)).Members[1].ShouldBe(member);
        (await nina.GetListAsync(list)).MyRole.ShouldBe(ListRole.Editor);
    }

    [Fact]
    public async Task The_app_owners_invitation_approves_someone_new_who_joins_when_they_sign_in()
    {
        var owner = await api.GetAppOwnerAsync();
        var nina = api.NewPerson("Nina Boye");
        var list = await owner.CreateListAsync();

        var invitation = await owner.InviteAsync(list, nina.Email);
        (invitation.DisplayName, invitation.Status).ShouldBe((nina.Email, MembershipStatus.Invited));

        await nina.SignInAsync();

        (await nina.GetAsync<List<ListSummaryResponse>>("lists")).ShouldHaveSingleItem().Id.ShouldBe(list);
        var member = (await owner.GetListAsync(list)).Members[1];
        (member.Id, member.DisplayName, member.Status)
            .ShouldBe((invitation.Id, "Nina Boye", MembershipStatus.Active));
    }

    [Fact]
    public async Task Anyone_else_can_only_invite_approved_people()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var stranger = api.NewPerson();
        var path = $"lists/{list}/members";

        (await maya.ShouldRefuseFieldAsync("email", HttpMethod.Post, path, new { email = stranger.Email }))
            .ShouldBe("This person has not been approved to use Sprout yet. Ask the app owner.");
        await stranger.ShouldBeRefusedAsync(HttpStatusCode.Forbidden, "not_approved", HttpMethod.Post, "sign-in");

        await api.ApproveAsync(stranger.Email);
        (await maya.InviteAsync(list, stranger.Email)).Status.ShouldBe(MembershipStatus.Invited);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nina")]
    public async Task An_invitation_needs_an_email_address(string email)
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();

        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "validation_failed", HttpMethod.Post, $"lists/{list}/members", new { email });
    }

    [Fact]
    public async Task Nobody_can_be_added_twice()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync();
        var sam = api.NewPerson();
        await api.ApproveAsync(sam.Email);
        var list = await maya.CreateListAsync();
        await maya.InviteAsync(list, nina.Email);
        await maya.InviteAsync(list, sam.Email);

        foreach (var email in new[] { maya.Email, nina.Email, sam.Email })
        {
            await maya.ShouldBeRefusedAsync(
                HttpStatusCode.Conflict, "conflict", HttpMethod.Post, $"lists/{list}/members", new { email });
        }
    }

    [Fact]
    public async Task Someone_who_is_removed_loses_the_list_and_can_be_invited_again()
    {
        var maya = await api.NewMemberAsync();
        var nina = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var member = await maya.InviteAsync(list, nina.Email);

        await maya.SendAsync(HttpMethod.Delete, $"lists/{list}/members/{member.Id}");

        await nina.ShouldBeRefusedAsync(HttpStatusCode.NotFound, "not_found", HttpMethod.Get, $"lists/{list}");
        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.NotFound, "not_found", HttpMethod.Delete, $"lists/{list}/members/{member.Id}");
        await maya.InviteAsync(list, nina.Email);
        await nina.GetListAsync(list);
    }

    [Fact]
    public async Task The_owner_cannot_be_removed()
    {
        var maya = await api.NewMemberAsync();
        var list = await maya.CreateListAsync();
        var owner = (await maya.GetListAsync(list)).Members[0];

        await maya.ShouldBeRefusedAsync(
            HttpStatusCode.BadRequest, "invalid_request", HttpMethod.Delete, $"lists/{list}/members/{owner.Id}");
    }
}
