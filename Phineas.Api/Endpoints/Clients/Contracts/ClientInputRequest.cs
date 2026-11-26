using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Clients.Contracts;

/// <summary>Payload used to create or update a client profile.</summary>
public sealed record ClientInputRequest
{
    /// <summary>Full name of the client.</summary>
    [Required]
    [MaxLength(200)]
    public string? Name { get; init; }

    /// <summary>Unique e-mail address of the client.</summary>
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string? Email { get; init; }

    /// <summary>Optional phone number (digits, spaces and + - ( ) . only).</summary>
    [MaxLength(30)]
    public string? Phone { get; init; }

    /// <summary>Optional postal address.</summary>
    [MaxLength(500)]
    public string? Address { get; init; }
}