using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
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

    [Fact]
    public async Task The_database_check_is_ok_when_the_database_can_be_read()
    {
        var response = await api.CreateClient().GetAsync(
            "/api/v1/health/database", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task The_database_check_fails_when_the_login_is_wrong()
    {
        var login = new NpgsqlConnectionStringBuilder(
            api.Services.GetRequiredService<IConfiguration>().GetConnectionString("Sprout"))
        { Password = "wrong" };
        await using var broken = api.WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:Sprout", login.ConnectionString));
        var client = broken.CreateClient();

        var database = await client.GetAsync("/api/v1/health/database", TestContext.Current.CancellationToken);
        var health = await client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);

        database.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
