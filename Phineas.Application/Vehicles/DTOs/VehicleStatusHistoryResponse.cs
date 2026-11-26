using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Read model returned by the vehicle status history endpoint.</summary>
public sealed record VehicleStatusHistoryResponse(
    Guid Id,
    VehicleStatus? PreviousStatus,
    VehicleStatus NewStatus,
    Guid ChangedByUserId,
    string ChangedByName,
    DateTimeOffset ChangedAt,
    string? Note);
