using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Infrastructure.Persistence;
using Sprout.IntegrationTests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(SproutApi))]

namespace Sprout.IntegrationTests;

/// <summary>Runs the real API against a real Postgres in Docker, shared by every test.</summary>
public sealed class SproutApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // This also fails if the model has changed since the last migration.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sprout", _postgres.GetConnectionString());

        // Many tests expect Postgres to refuse a change, and each refusal would log an error.
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "None");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
