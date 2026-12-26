using Sprout.Api.Features.Lists;
using Sprout.Application.Features.Members;
using Sprout.Application.Features.Members.InviteMember;

namespace Sprout.Api.Features.Members;

public sealed record InviteMemberRequest(string Email);

internal static class InviteMember
{
    public static void MapInviteMember(this IEndpointRouteBuilder routes) =>
        routes.MapPost("", async (
                Guid listId, InviteMemberRequest request,
                ICommandHandler<InviteMemberCommand, MemberResponse> handler, CancellationToken ct) =>
            {
                var member = await handler.Handle(new InviteMemberCommand(listId, request.Email), ct);
                return TypedResults.CreatedAtRoute(member, nameof(GetList), new { listId });
            })
            .WithName(nameof(InviteMember));
}
