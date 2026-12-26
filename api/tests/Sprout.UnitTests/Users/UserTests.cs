using Sprout.Domain.Common;
using Sprout.Domain.Users;

namespace Sprout.UnitTests.Users;

public sealed class UserTests
{
    [Fact]
    public void An_account_keeps_a_normalised_address_and_its_own_id()
    {
        var user = User.Create("google-123", " Maya.Kern@Example.com ", " Maya Kern ");

        user.Email.ShouldBe("maya.kern@example.com");
        user.DisplayName.ShouldBe("Maya Kern");
        user.SignInId.ShouldBe("google-123");
        user.Id.ShouldNotBe(Guid.Empty);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Without_a_name_an_account_uses_the_address(string? displayName) =>
        User.Create("google-123", "maya.kern@example.com", displayName).DisplayName.ShouldBe("maya.kern");

    [Fact]
    public void A_long_name_is_shortened_without_splitting_an_emoji()
    {
        var name = User.Create("google-123", "maya@example.com", new string('a', 79) + "🌱🌱").DisplayName;

        name.ShouldBe(new string('a', 79) + "🌱");
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void An_address_is_required(string? email)
    {
        Should.Throw<DomainException>(() => User.Create("google-123", email!, "Maya"));
        Should.Throw<DomainException>(() => ApprovedEmail.Create(email!));
    }

    [Fact]
    public void Approved_addresses_are_normalised() =>
        ApprovedEmail.Create(" Nina@Example.com ").Email.ShouldBe("nina@example.com");
}
