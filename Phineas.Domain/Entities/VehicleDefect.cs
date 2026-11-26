using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

/// <summary>
/// A defect reported on a vehicle. Defects are never deleted: resolving one sets
/// <see cref="ResolvedAt"/> and <see cref="ResolvedById"/>, which keeps the whole
/// history dated and readable.
/// </summary>
public class VehicleDefect
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public DefectCategory Category { get; set; }
    public DefectSeverity Severity { get; set; }

    /// <summary>Free-form detail reported by the mechanic.</summary>
    public string? Note { get; set; }

    public Guid ReportedById { get; set; }
    public DateTime ReportedAt { get; set; }

    /// <summary>Set when the defect is resolved; <c>null</c> while it is active.</summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>User who resolved the defect, if it was resolved.</summary>
    public Guid? ResolvedById { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public AppUser ReportedByUser { get; set; } = null!;
    public AppUser? ResolvedByUser { get; set; }

    /// <summary>True while the defect has not been resolved.</summary>
    public bool IsActive => ResolvedAt is null;
}
