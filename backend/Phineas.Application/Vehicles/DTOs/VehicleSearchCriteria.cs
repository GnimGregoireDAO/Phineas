using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

public sealed record VehicleSearchCriteria(
    string? Search,
    VehicleStatus? Status,
    string? SortBy,
    bool Descending,
    PageRequest Page
);