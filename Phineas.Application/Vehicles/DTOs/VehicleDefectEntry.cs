using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Persistence row for a defect, flattened with the actor display names so the
/// service can map it without a second query.
/// </summary>
public sealed record VehicleDefectEntry(
    Guid Id,
    Guid VehicleId,
    DefectCategory Category,
    DefectSeverity Severity,
    string? Note,
    Guid ReportedById,
    string ReportedByName,
    DateTime ReportedAt,
    Guid? ResolvedById,
    string? ResolvedByName,
    DateTime? ResolvedAt);
