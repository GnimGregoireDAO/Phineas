using Phineas.Domain.Constants;

namespace Phineas.Application.Users.Options;

public sealed class BootstrapDirectorSettings
{
    public BootstrapDirectorSettings(
        IReadOnlyCollection<string> emails,
        string? defaultSelfSignupRole = null)
    {
        Emails = emails ?? throw new ArgumentNullException(nameof(emails));
        if (!string.IsNullOrWhiteSpace(defaultSelfSignupRole)
            && !string.Equals(
                defaultSelfSignupRole,
                UserRoleNames.SalesAdvisor,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Only the {UserRoleNames.SalesAdvisor} role can be assigned to self-signups.",
                nameof(defaultSelfSignupRole));
        }

        DefaultSelfSignupRole = string.IsNullOrWhiteSpace(defaultSelfSignupRole)
            ? null
            : UserRoleNames.SalesAdvisor;
    }

    public IReadOnlyCollection<string> Emails { get; }

    public string? DefaultSelfSignupRole { get; }
}
