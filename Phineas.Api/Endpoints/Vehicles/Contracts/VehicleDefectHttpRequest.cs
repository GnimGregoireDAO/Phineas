using Phineas.Domain.Enums;

namespace Phineas.Api.Endpoints.Vehicles.Contracts;

/// <summary>HTTP payload used to report or update a vehicle defect.</summary>
public sealed record VehicleDefectHttpRequest
{
    /// <summary>Controlled category of the defect.</summary>
    public DefectCategory Category { get; init; }

    /// <summary>How urgently the defect blocks the vehicle.</summary>
    public DefectSeverity Severity { get; init; }

    /// <summary>Optional free-form detail.</summary>
    public string? Note { get; init; }
}
