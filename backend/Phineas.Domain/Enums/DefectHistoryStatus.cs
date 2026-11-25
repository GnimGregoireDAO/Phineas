namespace Phineas.Domain.Enums;

/// <summary>Scope of a vehicle defect listing.</summary>
public enum DefectHistoryStatus
{
    /// <summary>Only defects that are still active.</summary>
    Active,

    /// <summary>Only defects already resolved.</summary>
    Resolved,

    /// <summary>Active and resolved defects, the full history.</summary>
    All
}
