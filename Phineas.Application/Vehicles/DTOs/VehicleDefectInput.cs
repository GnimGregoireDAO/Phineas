using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>
/// Payload describing a defect. The same shape serves creation and update: the
/// difference is whether the defect already has a history.
/// </summary>
public sealed record VehicleDefectInput(
    DefectCategory Category,
    DefectSeverity Severity,
    string? Note);
