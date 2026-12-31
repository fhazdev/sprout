using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sprout.Domain.Telemetry;

namespace Sprout.Application.Features.Telemetry.CollectTelemetry;

/// <summary>Adds up the log lines of the day that starts at <paramref name="startsAt" />. The lines are listed in docs/plan.md, under "Telemetry".</summary>
internal sealed partial class DayReport(DateTimeOffset startsAt)
{
    /// <summary>A day with more has one cause, and the newest are enough to find it.</summary>
    private const int MaxErrors = 100;

    /// <summary>The apps send this each time they are opened, and only approved people get an answer to count.</summary>
    private const string OpeningAnApp = "POST /api/v1/sign-in";

    private readonly Dictionary<(TelemetryPeriod, DateTimeOffset, TelemetryKind, string, int, string), TelemetryTotal>
        _totals = [];

    private readonly List<Request> _requests = [];
    private readonly Dictionary<string, int> _queriesByTrace = [];
    private readonly Dictionary<string, string> _exceptionsByTrace = [];

    /// <summary>Requests that the API logged. API Gateway logs these too.</summary>
    private readonly HashSet<string> _answeredByApi = [];

    /// <summary>Lines that should be JSON and are not.</summary>
    public int Unreadable { get; private set; }

    public void AddApiLine(LogLine line)
    {
        if (!line.Text.StartsWith('{'))
        {
            // Lambda writes its own lines as text, with this only on the first one after a cold start.
            if (LambdaStart().Match(line.Text) is { Success: true } start)
            {
                Add(line.At, TelemetryKind.ColdStart, "Lambda", ms: double.Parse(start.Groups[1].Value, CultureInfo.InvariantCulture));
            }

            return;
        }

        Read(line, json =>
        {
            var trace = Text(json, "@tr");
            if (Text(json, "Route") is { } route)
            {
                AddRequest(line.At, json, route, trace);
            }
            else if (Text(json, "Query") is { } query)
            {
                AddQuery(line.At, json, query, trace);
            }
            else if (json.TryGetProperty("ConnectMs", out var connecting))
            {
                Add(line.At, TelemetryKind.ColdStart, "Neon", ms: connecting.GetDouble());
            }
            else if (json.TryGetProperty("PageLoadMs", out var loading))
            {
                Add(line.At, TelemetryKind.PageLoad, "web", ms: loading.GetDouble());
            }
            else if (Text(json, "BrowserError") is { } type)
            {
                Add(line.At, TelemetryKind.BrowserError, type);
            }
            else if (Text(json, "Exception") is { } exception && trace is not null)
            {
                // The first line is the type, and the rest says where.
                _exceptionsByTrace[trace] = exception.Split('\n', 2)[0];
            }
        });
    }

    /// <summary>Add these after the API's, to tell which requests never reached it.</summary>
    public void AddGatewayLine(LogLine line)
    {
        if (!line.Text.StartsWith('{'))
        {
            // AWS writes a line of its own, as text, to try out its access when the gateway's settings change.
            return;
        }

        Read(line, json =>
        {
            // API Gateway writes every value as text, and "-" for one that is missing.
            var id = Given("requestId");
            if (int.TryParse(Given("status"), CultureInfo.InvariantCulture, out var status)
                && status >= 400 && (id is null || !_answeredByApi.Contains(id)))
            {
                _ = double.TryParse(Given("ms"), CultureInfo.InvariantCulture, out var ms);
                var code = Given("refusal")?.ToLowerInvariant() ?? "no_answer";
                _requests.Add(new(line.At, Given("route") ?? "unknown", status, code, ms, null, id));
            }

            string? Given(string name) => Text(json, name) is { } value and not "-" ? value : null;
        });
    }

    public (IReadOnlyCollection<TelemetryTotal> Totals, IReadOnlyCollection<TelemetryError> Errors) Finish()
    {
        // Lines with the same time can be in any order, so requests wait until every line has been read.
        foreach (var request in _requests)
        {
            var queries = request.TraceId is null ? 0 : _queriesByTrace.GetValueOrDefault(request.TraceId);
            Add(
                request.At, TelemetryKind.Request, request.Endpoint, request.Status, request.Code, request.Ms, queries);
        }

        var errors = _requests
            .Where(request => request.Status >= 500)
            .OrderByDescending(request => request.At)
            .Take(MaxErrors)
            .Select(request => TelemetryError.Create(
                request.At, request.Endpoint, request.Status, request.Code,
                request.TraceId is null ? null : _exceptionsByTrace.GetValueOrDefault(request.TraceId),
                request.TraceId, request.GatewayId))
            .ToList();

        return (_totals.Values, errors);
    }

    private void AddRequest(DateTimeOffset at, JsonElement json, string route, string? trace)
    {
        var endpoint = $"{Text(json, "Method")} {route}";
        var status = (int)Number(json, "Status");
        var gatewayId = Text(json, "GatewayRequestId");
        _requests.Add(new(at, endpoint, status, Text(json, "Code") ?? "", Number(json, "Ms"), trace, gatewayId));

        if (gatewayId is not null)
        {
            _answeredByApi.Add(gatewayId);
        }

        // Anyone can send any version to a public endpoint, and each one would be a new total.
        if (endpoint == OpeningAnApp && status < 400 && Text(json, "Client") is { } client)
        {
            Add(at, TelemetryKind.Client, client);
        }
    }

    private void AddQuery(DateTimeOffset at, JsonElement json, string query, string? trace)
    {
        var isMeasured = json.TryGetProperty("Scanned", out var scanned);
        Add(
            at, TelemetryKind.Query, query, code: Text(json, "Error") ?? "", ms: Number(json, "Ms"),
            rows: (long)Math.Max(Number(json, "Rows"), 0), scanned: isMeasured ? scanned.GetInt64() : null);

        foreach (var table in Texts(json, "FullScans"))
        {
            Add(at, TelemetryKind.FullScan, table);
        }

        foreach (var index in Texts(json, "Indexes"))
        {
            Add(at, TelemetryKind.Index, index);
        }

        if (trace is not null)
        {
            _queriesByTrace[trace] = _queriesByTrace.GetValueOrDefault(trace) + 1;
        }
    }

    private void Add(
        DateTimeOffset at, TelemetryKind kind, string name, int status = 0, string code = "", double ms = 0,
        int queries = 0, long rows = 0, long? scanned = null)
    {
        foreach (var period in (TelemetryPeriod[])[TelemetryPeriod.Hour, TelemetryPeriod.Day])
        {
            // Creating it first shortens its name, which could make two names the same.
            var starts = period == TelemetryPeriod.Day ? startsAt : startsAt.AddHours(Math.Floor((at - startsAt).TotalHours));
            var total = TelemetryTotal.Create(period, starts, kind, name, status, code);
            var key = (period, total.StartsAt, kind, total.Name, status, total.Code);
            if (!_totals.TryAdd(key, total))
            {
                total = _totals[key];
            }

            total.Add(ms, queries, rows, scanned);
        }
    }

    private void Read(LogLine line, Action<JsonElement> read)
    {
        try
        {
            using var json = JsonDocument.Parse(line.Text);
            read(json.RootElement);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            Unreadable++;
        }
    }

    private static string? Text(JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static double Number(JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) ? value.GetDouble() : 0;

    private static IEnumerable<string> Texts(JsonElement json, string name) =>
        json.TryGetProperty(name, out var values) ? values.EnumerateArray().Select(value => value.GetString()!) : [];

    [GeneratedRegex(@"^REPORT .*\bInit Duration: ([0-9.]+) ms", RegexOptions.Singleline)]
    private static partial Regex LambdaStart();

    private sealed record Request(
        DateTimeOffset At, string Endpoint, int Status, string Code, double Ms, string? TraceId, string? GatewayId);
}
