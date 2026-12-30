using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Sprout.Application.Features.Access.SignIn;

namespace Sprout.IntegrationTests.Support;

/// <summary>Someone using the API, with their own access token.</summary>
public sealed class Person(HttpClient http, string signInId, string email)
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private int _requestCount;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public string SignInId => signInId;

    public string Username => SignInProvider.UsernameFor(signInId);

    public string Email => email;

    /// <summary>Sent with every request, so that a test can find its own log lines.</summary>
    public ActivityTraceId TraceId { get; } = ActivityTraceId.CreateRandom();

    public int RequestCount => _requestCount;

    public Task<SignInResponse> SignInAsync() => SendAsync<SignInResponse>(HttpMethod.Post, "sign-in");

    public Task<T> GetAsync<T>(string path) => SendAsync<T>(HttpMethod.Get, path);

    public async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendAsync(method, path, body);
        return (await response.Content.ReadFromJsonAsync<T>(_json, Ct))!;
    }

    /// <summary>Sends a request that should succeed.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null)
    {
        var response = await SendAnyAsync(method, path, body);
        response.IsSuccessStatusCode.ShouldBeTrue(
            $"{method} {path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync(Ct)}");
        return response;
    }

    /// <summary>Sends a request that should be refused, and returns the reason.</summary>
    public async Task<ProblemDetails> ShouldBeRefusedAsync(
        HttpStatusCode status, string code, HttpMethod method, string path, object? body = null)
    {
        using var response = await SendAnyAsync(method, path, body);
        response.StatusCode.ShouldBe(status, $"{method} {path}");
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(_json, Ct))!;
        problem.Extensions["code"]!.ToString().ShouldBe(code, $"{method} {path}: {problem.Detail}");
        return problem;
    }

    /// <summary>Sends a request that should be refused because of this field, and returns the message for it.</summary>
    public async Task<string> ShouldRefuseFieldAsync(string field, HttpMethod method, string path, object body)
    {
        var problem = await ShouldBeRefusedAsync(HttpStatusCode.BadRequest, "validation_failed", method, path, body);

        var errors = ((JsonElement)problem.Extensions["errors"]!).Deserialize<Dictionary<string, string[]>>()!;
        errors.Keys.ShouldBe([field]);
        return errors[field].ShouldHaveSingleItem();
    }

    public void UseToken(string? token) =>
        http.DefaultRequestHeaders.Authorization =
            token is null ? null : new AuthenticationHeaderValue("Bearer", token);

    public void Accept(string mediaType) =>
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue(mediaType));

    /// <summary>Sends a request, whatever the answer.</summary>
    public async Task TrySendAsync(HttpMethod method, string path) => (await SendAnyAsync(method, path, null)).Dispose();

    public void UseClient(string client) => UseHeader("X-Sprout-Client", client);

    public void UseHeader(string name, string value)
    {
        http.DefaultRequestHeaders.Remove(name);
        http.DefaultRequestHeaders.TryAddWithoutValidation(name, value);
    }

    /// <param name="body">Sent as it is if it is text, or as JSON if not.</param>
    private async Task<HttpResponseMessage> SendAnyAsync(HttpMethod method, string path, object? body)
    {
        Interlocked.Increment(ref _requestCount);
        using var request = new HttpRequestMessage(method, $"/api/v1/{path}");
        request.Headers.Add("traceparent", $"00-{TraceId}-{ActivitySpanId.CreateRandom()}-01");
        request.Content = body switch
        {
            null => null,
            string text => new StringContent(text, new MediaTypeHeaderValue("application/json")),
            _ => JsonContent.Create(body, options: _json),
        };
        return await http.SendAsync(request, Ct);
    }
}
