using System.Reflection;

namespace Sprout.UnitTests;

/// <summary>Dependencies point inwards: Api, then Infrastructure, then Application, then Domain.</summary>
public sealed class ArchitectureTests
{
    [Theory]
    [InlineData("Sprout.Domain", "Sprout.")]
    [InlineData("Sprout.Domain", "Microsoft.EntityFrameworkCore")]
    [InlineData("Sprout.Domain", "Microsoft.AspNetCore")]
    [InlineData("Sprout.Application", "Sprout.Infrastructure")]
    [InlineData("Sprout.Application", "Sprout.Api")]
    [InlineData("Sprout.Application", "Microsoft.AspNetCore")]
    [InlineData("Sprout.Infrastructure", "Sprout.Api")]
    public void A_project_does_not_reference_an_outer_layer(string project, string forbidden)
    {
        var references = Assembly.Load(project).GetReferencedAssemblies().Select(assembly => assembly.Name!);

        references.ShouldNotContain(name => name.StartsWith(forbidden, StringComparison.Ordinal));
    }
}
