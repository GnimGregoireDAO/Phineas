using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

public sealed record VehicleSearchCriteria(
    string? Search,
    VehicleStatus? Status,
    string? SortBy,
    bool Descending,
    PageRequest Page,
    DefectCategory? DefectCategory = null,
    DefectSeverity? DefectSeverity = null,
    Guid? SiteId = null,
    ParkingZone? Zone = null,
    string? Make = null,
    string? Model = null,
    int? YearFrom = null,
    int? YearTo = null,
    int? MileageFrom = null,
    int? MileageTo = null,
    string? Color = null)
{
    /// <summary>Sort fields accepted by the search endpoint.</summary>
    public static readonly IReadOnlyList<string> AllowedSortFields =
        ["make", "model", "year", "mileage", "status"];

    /// <summary>
    /// Free-text terms parsed from <see cref="Search"/>. All terms must match;
    /// numeric terms target the year and mileage.
    /// </summary>
    public VehicleSearchTerms Terms => VehicleSearchTerms.Parse(Search);
}