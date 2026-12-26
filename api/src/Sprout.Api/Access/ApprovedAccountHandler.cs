using Microsoft.AspNetCore.Authorization;
using Sprout.Application.Errors;
using Sprout.Application.Features.Access.GetAccount;

namespace Sprout.Api.Access;

internal sealed class ApprovedAccountRequirement : IAuthorizationRequirement;

/// <summary>Finds the caller's account on each request, and refuses anyone who is not approved.</summary>
internal sealed class ApprovedAccountHandler(
    ISignIn signIn, IQueryHandler<GetAccountQuery, AccountResponse?> getAccount, CurrentUser currentUser)
    : AuthorizationHandler<ApprovedAccountRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ApprovedAccountRequirement requirement)
    {
        // This also runs for callers who have not signed in, who are refused for that reason.
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var ct = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        var account = await getAccount.Handle(new GetAccountQuery(signIn.Id), ct)
            // Thrown so that the response has the same code as a refused sign-in.
            ?? throw new NotApprovedException();

        currentUser.Set(account);
        context.Succeed(requirement);
    }
}
