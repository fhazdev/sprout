using Serilog.Events;
using Sprout.IntegrationTests.Support;

namespace Sprout.IntegrationTests.Features;

/// <summary>What the web app reports about itself. Anyone can send these, so little of it is trusted.</summary>
public sealed class BrowserTests(SproutApi api)
{
    [Fact]
    public async Task A_page_load_is_logged_and_needs_no_account_or_database()
    {
        var visitor = NewVisitor();

        await visitor.SendAsync(HttpMethod.Post, "page-loads", new { ms = 812.4 });

        var lines = await api.Logs.ForAsync(visitor);
        Values(lines, "PageLoadMs").ShouldBe([812d]);
        lines.ShouldNotContain(line => line.Properties.ContainsKey("Query"));
    }

    [Fact]
    public async Task A_browser_error_is_logged_by_its_type_and_place()
    {
        var visitor = NewVisitor();

        await visitor.SendAsync(HttpMethod.Post, "browser-errors", new { type = "TypeError", place = "index-B1_x-2.js:12:345" });
        await visitor.SendAsync(HttpMethod.Post, "browser-errors", new { type = "Private", place = "index.js:1:2" });

        var lines = await api.Logs.ForAsync(visitor);
        Values(lines, "BrowserError").ShouldBe(["TypeError", "Other"]);
        Values(lines, "Place").ShouldBe(["index-B1_x-2.js:12:345", "index.js:1:2"]);
        lines.Select(LogCapture.ToJson).ShouldAllBe(line => !line.Contains("Private"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(600_001)]
    public async Task An_impossible_page_load_is_refused(double ms) =>
        await NewVisitor().ShouldRefuseFieldAsync("ms", HttpMethod.Post, "page-loads", new { ms });

    [Theory]
    [InlineData("")]
    [InlineData("maya@example.com")]
    [InlineData("https://example.com/index.js:1:2")]
    [InlineData("index.js:1:2\nmore")]
    public async Task A_place_that_is_not_in_one_of_our_files_is_refused(string place) =>
        await NewVisitor().ShouldRefuseFieldAsync("place", HttpMethod.Post, "browser-errors", new { type = "Error", place });

    private Person NewVisitor()
    {
        var visitor = api.NewPerson();
        visitor.UseToken(null);
        return visitor;
    }

    private static List<object?> Values(IEnumerable<LogEvent> lines, string name) =>
        [.. lines.Where(line => line.Properties.ContainsKey(name)).Select(line => ((ScalarValue)line.Properties[name]).Value)];
}
