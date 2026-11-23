using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Vehicles.Contracts;

/// <summary>Query parameters accepted by the vehicle search endpoint.</summary>
public sealed record VehicleSearchQuery
{
    /// <summary>Free-text search on make, model, VIN or QR code.</summary>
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
}
