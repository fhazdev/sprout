namespace Sprout.Application.Features.Health.CheckDatabase;

internal sealed class CheckDatabaseHandler(IAppDbContext db) : IQueryHandler<CheckDatabaseQuery, bool>
{
    public async Task<bool> Handle(CheckDatabaseQuery query, CancellationToken ct = default)
    {
        _ = await db.Users.TagWith("DatabaseCheck").AnyAsync(ct);
        return true;
    }
}
