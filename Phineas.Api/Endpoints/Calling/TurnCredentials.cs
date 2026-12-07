namespace Phineas.Api.Endpoints.Calling;

/// <summary>Temporary credentials issued to a call endpoint.</summary>
/// <param name="Urls">The configured TURN relay URLs.</param>
/// <param name="Username">The expiring TURN username.</param>
/// <param name="Credential">The temporary TURN password.</param>
/// <param name="ExpiresAt">The UTC expiry of the credential.</param>
public sealed record TurnCredentials(
    string[] Urls,
    string Username,
    string Credential,
    DateTimeOffset ExpiresAt);
