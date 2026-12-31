using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Amazon.Budgets;
using Amazon.Budgets.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sprout.Application.Abstractions;
using Sprout.Infrastructure.Persistence;

namespace Sprout.Infrastructure.Telemetry;

internal sealed class UsageReader(
    AppDbContext db,
    HttpClient neon,
    IAmazonBudgets budgets,
    IOptions<NeonOptions> neonOptions,
    IOptions<TelemetrySourceOptions> sourceOptions)
    : IUsageReader
{
    public async Task<long?> GetDatabaseBytesAsync(CancellationToken ct) =>
        await db.Database
            .SqlQuery<long>($"SELECT pg_database_size(current_database()) AS \"Value\"")
            .TagWith("DatabaseSize")
            .SingleAsync(ct);

    public async Task<NeonUsage?> GetNeonUsageAsync(CancellationToken ct)
    {
        var options = neonOptions.Value;
        if (options.ApiKey.Length == 0 || options.ProjectId.Length == 0)
        {
            return null;
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"projects/{Uri.EscapeDataString(options.ProjectId)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        using var response = await neon.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var project = (await response.Content.ReadFromJsonAsync<ProjectResponse>(ct))!.Project;
        return new NeonUsage(project.ComputeTimeSeconds, project.StorageBytes);
    }

    public async Task<decimal?> GetAwsSpendAsync(CancellationToken ct)
    {
        var options = sourceOptions.Value;
        if (options.Budget.Length == 0)
        {
            return null;
        }

        var response = await budgets.DescribeBudgetAsync(
            new DescribeBudgetRequest { AccountId = options.AccountId, BudgetName = options.Budget }, ct);
        return response.Budget.CalculatedSpend?.ActualSpend?.Amount;
    }

    private sealed record ProjectResponse([property: JsonRequired] Project Project);

    private sealed record Project(
        [property: JsonPropertyName("compute_time_seconds"), JsonRequired] long ComputeTimeSeconds,
        [property: JsonPropertyName("synthetic_storage_size")] long? StorageBytes);
}
