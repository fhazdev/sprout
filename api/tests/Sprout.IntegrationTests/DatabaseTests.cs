using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sprout.Infrastructure.Persistence;

namespace Sprout.IntegrationTests;

public sealed class DatabaseTests(SproutApi api)
{
    [Fact]
    public async Task The_api_reaches_the_same_Postgres_version_as_production()
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var version = await db.Database
            .SqlQuery<int>($"SELECT current_setting('server_version_num')::int / 10000 AS \"Value\"")
            .SingleAsync(TestContext.Current.CancellationToken);

        version.ShouldBe(18);
    }
}
