using Phineas.Application.Common.Models;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.DTOs;

/// <summary>Filtering options of the vehicle defect listing.</summary>
public sealed record VehicleDefectFilter(
    Guid VehicleId,
    DefectCategory? Category,
    DefectSeverity? Severity,
    DefectHistoryStatus Status,
    PageRequest Page);
