using Microsoft.Extensions.DependencyInjection;
using Sprout.Application.Features.Members.InviteMember;
using Sprout.Application.Features.Members.RemoveMember;

namespace Sprout.Application.Features.Members;

internal static class MembersFeature
{
    public static IServiceCollection AddMembersFeature(this IServiceCollection services) =>
        services
            .AddCommandHandler<InviteMemberCommand, MemberResponse, InviteMemberHandler>()
            .AddValidator<InviteMemberCommand, InviteMemberValidator>()
            .AddCommandHandler<RemoveMemberCommand, RemoveMemberHandler>();
}
