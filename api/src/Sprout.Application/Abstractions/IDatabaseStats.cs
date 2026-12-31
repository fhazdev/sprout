namespace Sprout.Application.Abstractions;

/// <summary>Asks Postgres how much space the database takes up now.</summary>
public interface IDatabaseStats
{
    Task<long> GetBytesAsync(CancellationToken ct);

    /// <summary>Every table, with the largest first.</summary>
    Task<List<TableSize>> GetTablesAsync(CancellationToken ct);

    /// <summary>Indexes that only make reads faster. Those that also keep values unique are left out.</summary>
    Task<List<IndexSize>> GetIndexesAsync(CancellationToken ct);
}

/// <param name="Bytes">Includes the table's indexes.</param>
public sealed record TableSize(string Name, long Bytes);

public sealed record IndexSize(string Name, string Table, long Bytes);
