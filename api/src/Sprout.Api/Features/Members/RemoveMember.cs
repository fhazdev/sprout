using Sprout.Application.Features.Members.RemoveMember;

namespace Sprout.Api.Features.Members;

internal static class RemoveMember
{
    public static void MapRemoveMember(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/{memberId:guid}", async (
                Guid listId, Guid memberId, ICommandHandler<RemoveMemberCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new RemoveMemberCommand(listId, memberId), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(RemoveMember));
}
