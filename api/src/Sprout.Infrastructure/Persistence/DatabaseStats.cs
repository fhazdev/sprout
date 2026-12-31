using Microsoft.EntityFrameworkCore;
using Sprout.Application.Abstractions;

namespace Sprout.Infrastructure.Persistence;

internal sealed class DatabaseStats(AppDbContext db) : IDatabaseStats
{
    public Task<long> GetBytesAsync(CancellationToken ct) =>
        db.Database
            .SqlQuery<long>($"SELECT pg_database_size(current_database()) AS \"Value\"")
            .TagWith("DatabaseSize")
            .SingleAsync(ct);

    public Task<List<TableSize>> GetTablesAsync(CancellationToken ct) =>
        db.Database
            .SqlQuery<TableSize>(
                $"""
                SELECT relname::text AS "Name", pg_total_relation_size(oid) AS "Bytes"
                FROM pg_class
                WHERE relkind = 'r' AND relnamespace = 'public'::regnamespace
                """)
            .OrderByDescending(table => table.Bytes).ThenBy(table => table.Name)
            .TagWith("TableSizes")
            .ToListAsync(ct);

    public Task<List<IndexSize>> GetIndexesAsync(CancellationToken ct) =>
        db.Database
            .SqlQuery<IndexSize>(
                $"""
                SELECT i.relname::text AS "Name", t.relname::text AS "Table", pg_relation_size(i.oid) AS "Bytes"
                FROM pg_index
                JOIN pg_class i ON i.oid = indexrelid
                JOIN pg_class t ON t.oid = indrelid
                WHERE t.relnamespace = 'public'::regnamespace AND NOT indisunique
                """)
            .OrderByDescending(index => index.Bytes).ThenBy(index => index.Name)
            .TagWith("IndexSizes")
            .ToListAsync(ct);
}
