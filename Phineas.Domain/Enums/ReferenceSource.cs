namespace Phineas.Domain.Enums;

/// <summary>
/// Origin of a reference entry. `System` entries come from the backfill or from
/// automatic resolution; `User` entries were typed by a human and reviewed.
/// </summary>
public enum ReferenceSource
{
    System,
    User
}
