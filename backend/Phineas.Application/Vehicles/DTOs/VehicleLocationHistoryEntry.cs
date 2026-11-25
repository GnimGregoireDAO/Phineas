using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>History row flattened with the actor display name.</summary>
public sealed record VehicleLocationHistoryEntry(
    Guid Id,
    Guid VehicleId,
    ParkingZone? PreviousZone,
    ParkingZone NewZone,
    string? PreviousCallNumber,
    string? NewCallNumber,
    Guid ChangedById,
    string ChangedByName,
    DateTime ChangedAt);
