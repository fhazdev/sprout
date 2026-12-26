using System.Net;
using System.Net.Http.Json;
using Sprout.Api.Features.Health;

namespace Sprout.IntegrationTests;

public sealed class HealthTests(SproutApi api)
{
    [Fact]
    public async Task Health_is_ok_without_signing_in()
    {
        var response = await api.CreateClient().GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(TestContext.Current.CancellationToken);
        body.ShouldBe(new HealthResponse("ok"));
    }
}
