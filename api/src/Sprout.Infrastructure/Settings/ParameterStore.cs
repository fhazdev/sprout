using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.Extensions.Configuration;

namespace Sprout.Infrastructure.Settings;

public static class ParameterStore
{
    /// <summary>
    /// On AWS, adds the settings saved in SSM Parameter Store, such as the database password. ParameterStore:Path
    /// says where they are, and is not set anywhere else. The path in ParameterStore:OptionalPath can be empty.
    /// </summary>
    public static async Task AddParameterStoreAsync(this IConfigurationManager configuration)
    {
        if (configuration["ParameterStore:Path"] is { Length: > 0 } path)
        {
            using var ssm = new AmazonSimpleSystemsManagementClient();
            configuration.AddInMemoryCollection(await ReadAsync(ssm, path));

            if (configuration["ParameterStore:OptionalPath"] is { Length: > 0 } optionalPath)
            {
                configuration.AddInMemoryCollection(await ReadAsync(ssm, optionalPath, isOptional: true));
            }
        }
    }

    /// <summary>Turns names such as "/sprout/dev/api/Access/OwnerEmail" into settings such as "Access:OwnerEmail".</summary>
    internal static async Task<Dictionary<string, string?>> ReadAsync(
        IAmazonSimpleSystemsManagement ssm, string path, bool isOptional = false)
    {
        var settings = new Dictionary<string, string?>();
        var request = new GetParametersByPathRequest { Path = path, Recursive = true, WithDecryption = true };
        do
        {
            var page = await ssm.GetParametersByPathAsync(request);
            foreach (var parameter in page.Parameters ?? [])
            {
                var name = parameter.Name[path.Length..].Trim('/');
                settings[name.Replace("/", ConfigurationPath.KeyDelimiter)] = parameter.Value;
            }

            request.NextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(request.NextToken));

        return settings.Count > 0 || isOptional
            ? settings
            : throw new InvalidOperationException($"There are no settings in Parameter Store under '{path}'.");
    }
}
