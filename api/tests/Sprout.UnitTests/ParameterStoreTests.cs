using Amazon;
using Amazon.Runtime;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Sprout.Infrastructure.Settings;

namespace Sprout.UnitTests;

public sealed class ParameterStoreTests
{
    private const string Path = "/sprout/dev/api";

    [Fact]
    public async Task Settings_are_read_from_every_page_and_named_as_the_app_expects()
    {
        using var ssm = new FakeParameterStore(
            [new() { Name = $"{Path}/ConnectionStrings/Sprout", Value = "Host=example" }],
            [new() { Name = $"{Path}/Access/OwnerEmail", Value = "owner@example.com" }]);

        var settings = await ParameterStore.ReadAsync(ssm, Path);

        settings.ShouldBe(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sprout"] = "Host=example",
            ["Access:OwnerEmail"] = "owner@example.com",
        });
        ssm.Requests.ShouldAllBe(request => request.Path == Path && request.WithDecryption == true);
    }

    [Fact]
    public async Task A_folder_with_no_settings_stops_the_app()
    {
        using var ssm = new FakeParameterStore([[]]);

        var error = await Should.ThrowAsync<InvalidOperationException>(() => ParameterStore.ReadAsync(ssm, Path));

        error.Message.ShouldContain(Path);
    }

    [Fact]
    public async Task An_optional_folder_can_have_no_settings()
    {
        using var ssm = new FakeParameterStore([[]]);

        (await ParameterStore.ReadAsync(ssm, Path, isOptional: true)).ShouldBeEmpty();
    }

    private sealed class FakeParameterStore(params List<Parameter>[] pages)
        : AmazonSimpleSystemsManagementClient(new AnonymousAWSCredentials(), RegionEndpoint.USWest2)
    {
        public List<GetParametersByPathRequest> Requests { get; } = [];

        public override Task<GetParametersByPathResponse> GetParametersByPathAsync(
            GetParametersByPathRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            var page = int.Parse(request.NextToken ?? "0");
            return Task.FromResult(new GetParametersByPathResponse
            {
                Parameters = pages[page],
                NextToken = page + 1 < pages.Length ? $"{page + 1}" : null,
            });
        }
    }
}
