namespace Sprout.Domain.Telemetry;

/// <summary>What a total counts. Saved as numbers, so never change what a number means.</summary>
public enum TelemetryKind
{
    /// <summary>Requests to an endpoint, such as "GET /api/v1/lists", with their status.</summary>
    Request = 0,

    /// <summary>A database query, such as "GetList.Items".</summary>
    Query = 1,

    /// <summary>Measured reads that went through a whole table.</summary>
    FullScan = 2,

    /// <summary>Measured reads that used an index.</summary>
    Index = 3,

    /// <summary>Waiting for "Lambda" to start, or for "Neon" to wake up.</summary>
    ColdStart = 4,

    /// <summary>Times an app was opened, by its version, such as "android/1.4.0".</summary>
    Client = 5,

    /// <summary>Loading the web app in a browser, always called "web".</summary>
    PageLoad = 6,

    /// <summary>Errors in the web app, by their JavaScript type, such as "TypeError".</summary>
    BrowserError = 7,
}

public enum TelemetryPeriod
{
    Hour = 0,
    Day = 1,
}
