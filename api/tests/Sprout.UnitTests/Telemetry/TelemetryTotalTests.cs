using Sprout.Domain.Telemetry;

namespace Sprout.UnitTests.Telemetry;

public sealed class TelemetryTotalTests
{
    private static readonly double[] _shares = [0.5, 0.95, 0.99];

    [Fact]
    public void Percentiles_are_close_to_the_real_ones()
    {
        // Every time from 1 to 1000 ms once, over two days.
        var even = Total([.. Enumerable.Range(1, 500).Select(half => half * 2d)]);
        var odd = Total([.. Enumerable.Range(1, 500).Select(half => (half * 2d) - 1)]);

        TelemetryTotal.Percentiles([even, odd], _shares).ShouldBe([500, 950, 990], tolerance: 1);
    }

    [Fact]
    public void Percentiles_are_never_longer_than_the_longest_time()
    {
        TelemetryTotal.Percentiles([Total(110)], _shares).ShouldAllBe(ms => ms > 100 && ms <= 110);
        TelemetryTotal.Percentiles([Total(0)], _shares).ShouldBe([0, 0, 0]);
    }

    [Fact]
    public void Times_beyond_the_last_limit_count_up_to_the_longest()
    {
        var percentiles = TelemetryTotal.Percentiles([Total(5, 50_000)], [0.5, 1]);

        percentiles[0].ShouldBe(5);
        percentiles[1].ShouldBe(50_000);
    }

    private static TelemetryTotal Total(params double[] times)
    {
        var total = TelemetryTotal.Create(TelemetryPeriod.Day, DateTimeOffset.UnixEpoch, TelemetryKind.Request, "GET /");
        Array.ForEach(times, ms => total.Add(ms));
        return total;
    }
}
