namespace Sprout.Application.Abstractions;

/// <summary>Reads how much of the free limits is used. Each answer is null if its source is not set up.</summary>
public interface IUsageReader
{
    Task<long?> GetDatabaseBytesAsync(CancellationToken ct);

    Task<NeonUsage?> GetNeonUsageAsync(CancellationToken ct);

    /// <returns>US dollars since the start of the month.</returns>
    Task<decimal?> GetAwsSpendAsync(CancellationToken ct);
}

public sealed record NeonUsage(long ComputeSeconds, long? StorageBytes);
