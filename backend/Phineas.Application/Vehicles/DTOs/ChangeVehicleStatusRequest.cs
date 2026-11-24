using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Payload used to change a vehicle status.</summary>
public sealed record ChangeVehicleStatusRequest(
    VehicleStatus Status,
    string? Note);
