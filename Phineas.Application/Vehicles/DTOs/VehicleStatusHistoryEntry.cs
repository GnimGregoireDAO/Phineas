using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Read model for a vehicle status history row, used by the application layer
/// after it loads the rows through the status repository.
/// </summary>
public sealed record VehicleStatusHistoryEntry(
    Guid Id,
    Guid VehicleId,
    Domain.Enums.VehicleStatus PreviousStatus,
    Domain.Enums.VehicleStatus NewStatus,
    Guid ChangedByUserId,
    string ChangedByName,
    DateTime ChangedAt,
    string? Note);
