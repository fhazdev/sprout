using Sprout.Application.Features.Access.DeleteAccount;

namespace Sprout.Api.Features.Access;

internal static class DeleteAccount
{
    public static void MapDeleteAccount(this IEndpointRouteBuilder routes) =>
        routes.MapDelete("/account", async (ICommandHandler<DeleteAccountCommand> handler, CancellationToken ct) =>
            {
                await handler.Handle(new DeleteAccountCommand(), ct);
                return TypedResults.NoContent();
            })
            .WithName(nameof(DeleteAccount))
            .WithTags("Access")
            .WithSummary("Delete the caller's account and everything they own");
}
