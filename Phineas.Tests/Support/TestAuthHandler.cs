using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Phineas.Tests.Support;

/// <summary>
/// Replaces Clerk in acceptance tests: the caller identifies itself with headers,
/// and no header means "anonymous" so protected endpoints answer 401.
/// </summary>
internal sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    public const string SubjectHeader = "X-Test-Sub";
    public const string EmailHeader = "X-Test-Email";
    public const string NameHeader = "X-Test-Name";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(SubjectHeader, out var subjects)
            || subjects.Count == 0
            || string.IsNullOrWhiteSpace(subjects[0]))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new("sub", subjects[0]!) };

        if (Request.Headers.TryGetValue(EmailHeader, out var emails) && emails.Count > 0)
        {
            claims.Add(new Claim("email", emails[0]!));
        }

        if (Request.Headers.TryGetValue(NameHeader, out var names) && names.Count > 0)
        {
            claims.Add(new Claim("name", names[0]!));
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);

        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, SchemeName)));
    }
}
