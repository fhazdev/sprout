using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sprout.Application.Abstractions;
using Sprout.Application.Errors;
using Sprout.Domain.Common;
using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Telemetry;
using Sprout.Domain.Users;

namespace Sprout.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    /// <summary>Compares text without regard to case, so a unique index on "Dairy" also refuses "dairy".</summary>
    internal const string CaseInsensitive = "case_insensitive";

    public DbSet<User> Users => Set<User>();

    public DbSet<ApprovedEmail> ApprovedEmails => Set<ApprovedEmail>();

    public DbSet<ListType> ListTypes => Set<ListType>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<TodoList> TodoLists => Set<TodoList>();

    public DbSet<TodoItem> TodoItems => Set<TodoItem>();

    public DbSet<ListMember> ListMembers => Set<ListMember>();

    public DbSet<TelemetryDay> TelemetryDays => Set<TelemetryDay>();

    public DbSet<TelemetryTotal> TelemetryTotals => Set<TelemetryTotal>();

    public DbSet<TelemetryError> TelemetryErrors => Set<TelemetryError>();

    async Task IAppDbContext.SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsConflict(exception))
        {
            throw new ConflictException("Someone else changed this at the same time. Reload and try again.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasCollation(CaseInsensitive, locale: "und-u-ks-level2", provider: "icu", deterministic: false);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Entities create their own ids. Without this, EF takes a new item on an existing list for a saved one,
        // and updates it instead of inserting it.
        foreach (var entity in modelBuilder.Model.GetEntityTypes()
            .Where(entity => entity.ClrType.IsAssignableTo(typeof(Entity))))
        {
            modelBuilder.Entity(entity.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }

        modelBuilder.UseSnakeCaseNames();
    }

    /// <summary>Handlers check first, so these only fail when two requests arrive together.</summary>
    private static bool IsConflict(DbUpdateException exception) =>
        exception is DbUpdateConcurrencyException
        || exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
                or PostgresErrorCodes.ForeignKeyViolation
                or PostgresErrorCodes.RestrictViolation, // From Postgres 18, for keys that refuse a delete.
        };
}
