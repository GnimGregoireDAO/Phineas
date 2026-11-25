using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Event published after a vehicle status change is committed.</summary>
public sealed record VehicleStatusChangedEvent(
    Guid VehicleId,
    VehicleStatus PreviousStatus,
    VehicleStatus NewStatus,
    DateTimeOffset ChangedAt);
