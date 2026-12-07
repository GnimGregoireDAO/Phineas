using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Phineas.Api.Endpoints.Calling;

/// <summary>Configuration for coturn-compatible credential issuance.</summary>
public sealed class TurnOptions
{
    /// <summary>Relay URLs exposed to the call endpoint.</summary>
    public string[] Urls { get; init; } = [];
    /// <summary>The server-side secret shared by the API and relay.</summary>
    public string SharedSecret { get; init; } = string.Empty;
    /// <summary>The lifetime of each credential in seconds.</summary>
    public int CredentialLifetimeSeconds { get; init; } = 600;

    /// <summary>Validates the options when relay URLs are configured.</summary>
    public bool IsValid()
    {
        return Urls.Length == 0 ||
            (SharedSecret.Length >= 32 &&
             CredentialLifetimeSeconds is >= 120 and <= 3600 &&
             Urls.All(IsTurnUrl));
    }

    /// <summary>Issues a temporary username and password.</summary>
    public TurnCredentials Issue(Guid userId, DateTimeOffset now)
    {
        var expiresAt = now.AddSeconds(CredentialLifetimeSeconds);
        var expiry = expiresAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var username = $"{expiry}:{userId:N}";
        var credential = Convert.ToBase64String(HMACSHA1.HashData(
            Encoding.UTF8.GetBytes(SharedSecret),
            Encoding.UTF8.GetBytes(username)));

        return new TurnCredentials(Urls, username, credential, expiresAt);
    }

    private static bool IsTurnUrl(string url) =>
        !string.IsNullOrWhiteSpace(url) &&
        !url.Any(char.IsWhiteSpace) &&
        (url.StartsWith("turn:", StringComparison.OrdinalIgnoreCase) && url.Length > 5 ||
         url.StartsWith("turns:", StringComparison.OrdinalIgnoreCase) && url.Length > 6);
}
