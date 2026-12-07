using FluentAssertions;
using Phineas.Api.Endpoints.Calling;

namespace Phineas.Tests.Api;

public sealed class TurnOptionsTests
{
    [Fact]
    public void Issue_ConfiguredRelay_ReturnsExpiringCoturnCredentials()
    {
        var options = new TurnOptions
        {
            Urls = ["turn:relay.example.test:3478"],
            SharedSecret = "0123456789abcdef0123456789abcdef",
            CredentialLifetimeSeconds = 600
        };

        var result = options.Issue(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            DateTimeOffset.UnixEpoch);

        result.Username.Should().Be("600:00000000000000000000000000000001");
        result.Credential.Should().Be("VnyxyiFT1zuvvONwbJtA93VPuJc=");
        result.ExpiresAt.Should().Be(DateTimeOffset.UnixEpoch.AddMinutes(10));
        options.IsValid().Should().BeTrue();
    }

    [Fact]
    public void IsValid_RelayUrlWithoutSharedSecret_ReturnsFalse()
    {
        var options = new TurnOptions { Urls = ["turn:relay.example.test:3478"] };

        options.IsValid().Should().BeFalse();
    }
}
