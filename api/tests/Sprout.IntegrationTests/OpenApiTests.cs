using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Sprout.IntegrationTests;

public sealed class OpenApiTests(SproutApi api)
{
    /// <summary>
    /// The apps generate their types from api/openapi.json. When the API changes, this updates the file and fails once.
    /// </summary>
    [Fact]
    public async Task Openapi_json_matches_the_api()
    {
        var ct = TestContext.Current.CancellationToken;
        var document = await api.Services
            .GetRequiredKeyedService<IOpenApiDocumentProvider>("v1")
            .GetOpenApiDocumentAsync(ct);
        document.Servers?.Clear();
        var expected = (await document.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1, ct)).ReplaceLineEndings("\n") + "\n";

        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "../../openapi.json"));
        var saved = File.Exists(path) ? await File.ReadAllTextAsync(path, ct) : "";
        if (saved.ReplaceLineEndings("\n") != expected)
        {
            await File.WriteAllTextAsync(path, expected, ct);
            Assert.Fail("api/openapi.json was out of date. It is now updated, so run \"npm run api-types\" in web and commit both.");
        }
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
