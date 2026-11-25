using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Vehicles.Contracts;

/// <summary>Query parameters accepted by the vehicle search endpoint.</summary>
public sealed record VehicleSearchQuery
{
    /// <summary>
    /// Free-text search on make, model, description, VIN or QR code. Split into
    /// terms that must all match; case- and accent-insensitive.
    /// </summary>
    public string? Search { get; init; }

    /// <summary>Restrict results to this status.</summary>
    public VehicleStatus? Status { get; init; }

    /// <summary>Sort field: make, model, year, mileage or status.</summary>
    public string? SortBy { get; init; }

    /// <summary>Sort descending when <c>true</c>.</summary>
    public bool Descending { get; init; }

    /// <summary>Page number, starting at 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Page size, clamped to 100.</summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// Restrict results to vehicles carrying an active defect of this category.
    /// Combined with the other filters (logical AND).
    /// </summary>
    public DefectCategory? DefectCategory { get; init; }

    /// <summary>Restrict results to vehicles carrying an active defect of this severity.</summary>
    public DefectSeverity? DefectSeverity { get; init; }

    /// <summary>Restrict results to this dealership.</summary>
    public Guid? SiteId { get; init; }

    /// <summary>Restrict results to this parking zone.</summary>
    public ParkingZone? Zone { get; init; }
}
