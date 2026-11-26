namespace Phineas.Api.Authorization;

internal static class AuthorizationPolicies
{
    public const string DirectorOnly = "DirectorOnly";
    public const string DirectorOrSalesAdvisor = "DirectorOrSalesAdvisor";
    public const string Any = "Any";
}