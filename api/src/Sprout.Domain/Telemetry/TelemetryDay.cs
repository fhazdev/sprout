namespace Sprout.Domain.Telemetry;

/// <summary>A day, in the job's time zone, whose logs have been added up, and how much of the free limits was used by then.</summary>
public sealed class TelemetryDay
{
    private TelemetryDay() { }

    public DateOnly Day { get; private set; }

    /// <summary>Null when it is unknown, as for days that were filled in later.</summary>
    public long? DatabaseBytes { get; private set; }

    /// <summary>Compute time since the start of Neon's month, for dev and prod together.</summary>
    public long? NeonComputeSeconds { get; private set; }

    /// <summary>Storage for dev and prod together.</summary>
    public long? NeonStorageBytes { get; private set; }

    /// <summary>US dollars since the start of the month, in this AWS account.</summary>
    public decimal? AwsSpend { get; private set; }

    public static TelemetryDay Create(DateOnly day) => new() { Day = day };

    /// <summary>Keeps the earlier figure for anything that could not be read this time.</summary>
    public void SetUsage(long? databaseBytes, long? neonComputeSeconds, long? neonStorageBytes, decimal? awsSpend)
    {
        DatabaseBytes = databaseBytes ?? DatabaseBytes;
        NeonComputeSeconds = neonComputeSeconds ?? NeonComputeSeconds;
        NeonStorageBytes = neonStorageBytes ?? NeonStorageBytes;
        AwsSpend = awsSpend ?? AwsSpend;
    }
}
