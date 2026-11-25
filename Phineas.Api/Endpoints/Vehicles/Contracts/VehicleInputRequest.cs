using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Vehicles.Contracts;

/// <summary>HTTP payload accepted by the create and update vehicle endpoints.</summary>
public sealed record VehicleInputRequest
{
    /// <summary>Vehicle make.</summary>
    [Required(ErrorMessage = "Make is required.")]
    [StringLength(100, ErrorMessage = "Make cannot exceed 100 characters.")]
    public string? Make { get; init; }

    /// <summary>Vehicle model.</summary>
    [Required(ErrorMessage = "Model is required.")]
    [StringLength(100, ErrorMessage = "Model cannot exceed 100 characters.")]
    public string? Model { get; init; }

    /// <summary>Manufacturing year.</summary>
    [Range(1886, int.MaxValue, ErrorMessage = "Year must be 1886 or later.")]
    public int Year { get; init; }

    /// <summary>Mileage in kilometres.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Mileage cannot be negative.")]
    public int Mileage { get; init; }

    /// <summary>Vehicle identification number (optional).</summary>
    [StringLength(17, ErrorMessage = "VIN must be exactly 17 characters.")]
    [RegularExpression(
        "(?i)^[A-HJ-NPR-Z0-9]{17}$",
        ErrorMessage = "VIN must contain only letters A-Z (except I, O, Q) and digits.")]
    public string? Vin { get; init; }

    /// <summary>Exterior color (optional).</summary>
    [StringLength(50, ErrorMessage = "Color cannot exceed 50 characters.")]
    public string? Color { get; init; }

    /// <summary>Free-form description (optional).</summary>
    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string? Description { get; init; }
}
