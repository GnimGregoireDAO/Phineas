using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Clients.Contracts;

public sealed record ClientInputRequest
{
    [Required]
    [MaxLength(200)]
    public string? Name { get; init; }

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string? Email { get; init; }

    [MaxLength(30)]
    public string? Phone { get; init; }

    [MaxLength(500)]
    public string? Address { get; init; }
}