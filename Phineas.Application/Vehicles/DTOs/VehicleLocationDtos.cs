using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Payload describing where a vehicle is parked.</summary>
public sealed record UpdateVehicleLocationRequest(
    ParkingZone Zone,
    string? Aisle,
    int? Row,
    int? Position,
    Guid? SiteId);

/// <summary>Read model of one recorded move.</summary>
public sealed record VehicleLocationHistoryResponse(
    Guid Id,
    Guid VehicleId,
    ParkingZone? PreviousZone,
    ParkingZone NewZone,
    string? PreviousCallNumber,
    string? NewCallNumber,
    Guid ChangedById,
    string ChangedByName,
    DateTimeOffset ChangedAt);
