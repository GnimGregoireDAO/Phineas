using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Authentication.Contracts;

/// <summary>Contains the account type selected during sign-up.</summary>
public sealed record SynchronizeProfileRequest
{
    /// <summary>Gets the requested application role for this profile.</summary>
    [Required, StringLength(64)]
    public required string AccountType { get; init; }
}
