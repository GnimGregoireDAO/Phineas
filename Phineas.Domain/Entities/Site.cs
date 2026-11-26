namespace Phineas.Domain.Entities;

/// <summary>
/// A dealership. Sites are global reference data (makes and models are universal);
/// operational records carry a <c>SiteId</c>. The tenant analysis kept the door open
/// to several sites per user with a single column.
/// </summary>
public class Site
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Short code used in call numbers, e.g. MTL.</summary>
    public required string Code { get; set; }

    public required string Name { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}
