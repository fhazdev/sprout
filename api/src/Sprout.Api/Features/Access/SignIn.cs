using Sprout.Application.Features.Access.SignIn;

namespace Sprout.Api.Features.Access;

internal static class SignIn
{
    /// <summary>Called when an app starts. It is the only endpoint that creates accounts.</summary>
    public static void MapSignIn(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/sign-in", async (
                ICommandHandler<SignInCommand, SignInResponse> handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.Handle(new SignInCommand(), ct)))
            .WithName(nameof(SignIn))
            .WithTags("Access")
            .WithSummary("Get the caller's account, creating it the first time")
            .RequireAuthorization();
}
