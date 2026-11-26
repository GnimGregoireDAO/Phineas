using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Read model returned by the vehicle defect endpoints.</summary>
public sealed record VehicleDefectResponse(
    Guid Id,
    Guid VehicleId,
    DefectCategory Category,
    DefectSeverity Severity,
    string? Note,
    Guid ReportedById,
    string ReportedByName,
    DateTimeOffset ReportedAt,
    Guid? ResolvedById,
    string? ResolvedByName,
    DateTimeOffset? ResolvedAt)
{
    /// <summary>True while the defect has not been resolved.</summary>
    public bool IsActive => ResolvedAt is null;
}
