using Sprout.Domain.Users;

namespace Sprout.UnitTests.Users;

public sealed class AvatarTests
{
    [Theory]
    [InlineData("Maya Kern", "MK")]
    [InlineData("Maya Anne Kern", "MA")]
    [InlineData("maya", "MA")]
    [InlineData("M", "M")]
    [InlineData("sam.oyelaran@example.com", "SO")]
    [InlineData("🌱 Maya Kern", "MK")]
    [InlineData("🌱", "?")]
    [InlineData("", "?")]
    public void Initials_come_from_the_first_two_words(string name, string initials) =>
        Avatar.InitialsFor(name).ShouldBe(initials);

    [Fact]
    public void An_address_always_gets_the_same_colour()
    {
        var colors = Enumerable.Range(0, 200).Select(n => Avatar.ColorFor($"person{n}@example.com")).ToArray();

        colors.Distinct().Count().ShouldBe(6);
        Avatar.ColorFor("person0@example.com").ShouldBe(colors[0]);
    }
}
