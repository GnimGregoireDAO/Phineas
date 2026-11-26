using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Listings.Contracts;

/// <summary>Request for an AI listing draft.</summary>
public sealed record GenerateListingInputRequest
{
    /// <summary>Vehicle to describe.</summary>
    [Required]
    public Guid? VehicleId { get; init; }

    /// <summary>Optional desired tone, for example "dynamique" or "sobre".</summary>
    [MaxLength(50)]
    public string? Tone { get; init; }

    /// <summary>Draft language: fr (default), en or es.</summary>
    [MaxLength(2)]
    public string? Language { get; init; }
}