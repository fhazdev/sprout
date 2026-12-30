using Amazon.CognitoIdentityProvider;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;
using Sprout.Domain.Users;
using Sprout.Infrastructure.Persistence;
using Sprout.IntegrationTests;
using Sprout.IntegrationTests.Support;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(SproutApi))]

namespace Sprout.IntegrationTests;

/// <summary>Runs the real API against a real Postgres in Docker, shared by every test.</summary>
public sealed class SproutApi : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string OwnerEmail = "owner@example.com";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public SignInProvider SignInProvider { get; } = new();

    public UserPool UserPool { get; } = new();

    public BeforeSave BeforeSave { get; } = new();

    public LogCapture Logs { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // This also fails if the model has changed since the last migration.
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    /// <summary>Someone who is approved and has signed in, so they have an account.</summary>
    public async Task<Person> NewMemberAsync(string name = "Maya Kern")
    {
        var person = NewPerson(name);
        await ApproveAsync(person.Email);
        await person.SignInAsync();
        return person;
    }

    /// <summary>The app owner, signed in. Every test shares this account.</summary>
    public async Task<Person> GetAppOwnerAsync()
    {
        var person = NewPerson("Francis Hale", OwnerEmail, signInId: "app-owner");
        await person.SignInAsync();
        return person;
    }

    /// <summary>Someone who has a Google account, but is not approved.</summary>
    public Person NewPerson(
        string? name = "Maya Kern", string? email = null, string? signInId = null, object? emailVerified = null)
    {
        email ??= $"{Guid.NewGuid()}@example.com";
        signInId ??= Guid.NewGuid().ToString();
        SignInProvider.Add(signInId, email, name, emailVerified);

        var person = new Person(CreateClient(), signInId, email);
        person.UseToken(SignInProvider.TokenFor(signInId));
        return person;
    }

    public Task ApproveAsync(string email) => WithDbAsync(async db =>
    {
        db.Add(ApprovedEmail.Create(email));
        await db.SaveChangesAsync();
    });

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sprout", _postgres.GetConnectionString());
        builder.UseSetting("Access:OwnerEmail", OwnerEmail);
        builder.UseSetting("Authentication:Schemes:Bearer:Authority", SignInProvider.Authority);
        builder.UseSetting("Authentication:Schemes:Bearer:ValidAudiences:0", SignInProvider.ClientId);
        builder.UseSetting("SignIn:UserPoolId", UserPool.Id);
        builder.UseSetting("Telemetry:MeasuredReadPercent", "100");
        builder.UseSetting("Telemetry:SlowConnectionMilliseconds", "0");

        builder.ConfigureTestServices(services =>
        {
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(BeforeSave, new RequireQueryNames()));
            services.AddSingleton<ILogEventSink>(Logs);
            services.AddSingleton(new Lazy<IAmazonCognitoIdentityProvider>(UserPool));
            services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, options => options.BackchannelHttpHandler = SignInProvider);
            services.ConfigureHttpClientDefaults(client =>
                client.ConfigurePrimaryHttpMessageHandler(() => SignInProvider));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        UserPool.Dispose();
        await _postgres.DisposeAsync();
    }
}
