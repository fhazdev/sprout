using Microsoft.Extensions.Options;
using Sprout.Domain.Users;

namespace Sprout.Application.Features.Access;

/// <summary>Decides who can use Sprout. Addresses must already be normalised.</summary>
internal sealed class Allowlist(IAppDbContext db, IOptions<AccessOptions> options)
{
    private readonly string _ownerEmail = EmailAddress.Normalise(options.Value.OwnerEmail);

    public bool IsAppOwner(string email) => email == _ownerEmail;

    public async Task<bool> IsApprovedAsync(string email, CancellationToken ct) =>
        IsAppOwner(email) || await db.ApprovedEmails
            .TagWith("Approval")
            .AnyAsync(approved => approved.Email == email, ct);
}
