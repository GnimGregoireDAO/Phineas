using Phineas.Domain.Constants;

namespace Phineas.Application.Users.Options;

public sealed class BootstrapDirectorSettings
{
    public static BootstrapDirectorSettings ForEnvironment(
        IReadOnlyCollection<string> emails,
        string? defaultSelfSignupRole,
        bool demoDataOnly,
        bool isProduction)
    {
        var explicitlyPending = string.Equals(
            defaultSelfSignupRole?.Trim(),
            "Pending",
            StringComparison.OrdinalIgnoreCase);
        var effectiveRole = explicitlyPending
            ? null
            : string.IsNullOrWhiteSpace(defaultSelfSignupRole) && isProduction
                ? UserRoleNames.SalesAdvisor
                : defaultSelfSignupRole;

        return new BootstrapDirectorSettings(
            emails,
            effectiveRole,
            demoDataOnly || isProduction);
    }

    public BootstrapDirectorSettings(
        IReadOnlyCollection<string> emails,
        string? defaultSelfSignupRole = null,
        bool demoDataOnly = false)
    {
        Emails = emails ?? throw new ArgumentNullException(nameof(emails));
        if (!string.IsNullOrWhiteSpace(defaultSelfSignupRole) && !demoDataOnly)
        {
            throw new ArgumentException(
                "Automatic self-signup roles require an explicit demo-only data declaration.",
                nameof(demoDataOnly));
        }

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
