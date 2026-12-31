using Sprout.Domain.Lists;
using Sprout.Domain.ListTypes;
using Sprout.Domain.Telemetry;
using Sprout.Domain.Users;

namespace Sprout.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }

    DbSet<ApprovedEmail> ApprovedEmails { get; }

    DbSet<ListType> ListTypes { get; }

    DbSet<Category> Categories { get; }

    DbSet<TodoList> TodoLists { get; }

    DbSet<TodoItem> TodoItems { get; }

    DbSet<ListMember> ListMembers { get; }

    DbSet<TelemetryDay> TelemetryDays { get; }

    DbSet<TelemetryTotal> TelemetryTotals { get; }

    DbSet<TelemetryError> TelemetryErrors { get; }

    /// <exception cref="ConflictException">Someone else changed the same thing first.</exception>
    Task SaveChangesAsync(CancellationToken ct);
}
