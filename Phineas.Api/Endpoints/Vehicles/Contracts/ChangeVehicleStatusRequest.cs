using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Vehicles.Contracts;

/// <summary>HTTP payload accepted by the vehicle status change endpoint.</summary>
public sealed record ChangeVehicleStatusHttpRequest
{
    /// <summary>Target vehicle status.</summary>
    public VehicleStatus Status { get; init; }


    /// <summary>Optional explanation recorded in the status history.</summary>
    public string? Note { get; init; }
}
