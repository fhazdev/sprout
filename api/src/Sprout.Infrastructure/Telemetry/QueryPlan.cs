using System.Text.Json;

namespace Sprout.Infrastructure.Telemetry;

/// <summary>What Postgres did to answer a query.</summary>
/// <param name="Scanned">Rows it looked at, including those it threw away.</param>
/// <param name="FullScans">Tables it read from start to end.</param>
internal sealed record QueryPlan(long Scanned, IReadOnlyCollection<string> FullScans, IReadOnlyCollection<string> Indexes)
{
    /// <summary>Reads the output of EXPLAIN (ANALYZE, FORMAT JSON). Its filters can hold query values.</summary>
    public static QueryPlan Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var scanned = 0d;
        var fullScans = new SortedSet<string>(StringComparer.Ordinal);
        var indexes = new SortedSet<string>(StringComparer.Ordinal);
        Visit(document.RootElement[0].GetProperty("Plan"));
        return new QueryPlan((long)Math.Round(scanned), fullScans, indexes);

        void Visit(JsonElement node)
        {
            if (Text(node, "Index Name") is { } index && Number(node, "Actual Loops") > 0)
            {
                indexes.Add(index);
            }

            // A bitmap index scan has no table of its own. The rows it finds are counted by the node above it.
            if (Text(node, "Relation Name") is { } table)
            {
                // Postgres reports the average for each loop.
                var rows = Number(node, "Actual Rows")
                    + Number(node, "Rows Removed by Filter")
                    + Number(node, "Rows Removed by Index Recheck");
                scanned += rows * Number(node, "Actual Loops");

                if (Text(node, "Node Type") == "Seq Scan" && Number(node, "Actual Loops") > 0)
                {
                    fullScans.Add(table);
                }
            }

            if (node.TryGetProperty("Plans", out var children))
            {
                foreach (var child in children.EnumerateArray())
                {
                    Visit(child);
                }
            }
        }
    }

    private static string? Text(JsonElement node, string name) =>
        node.TryGetProperty(name, out var value) ? value.GetString() : null;

    private static double Number(JsonElement node, string name) =>
        node.TryGetProperty(name, out var value) ? value.GetDouble() : 0;
}
