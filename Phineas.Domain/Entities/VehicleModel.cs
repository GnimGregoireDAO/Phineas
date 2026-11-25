using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

/// <summary>
/// A vehicle model, always attached to its make.
/// </summary>
public class VehicleModel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MakeId { get; set; }

    /// <summary>Canonical label, stored on the vehicles that use it.</summary>
    public required string Name { get; set; }

    /// <summary>Uniqueness key inside the make (case, spacing and accents insensitive).</summary>
    public required string NormalizedName { get; set; }

    public ReferenceSource Source { get; set; } = ReferenceSource.User;

    /// <summary>Number of vehicles currently using this model.</summary>
    public int UsedCount { get; set; }

    /// <summary>False once merged into another entry.</summary>
    public bool IsActive { get; set; } = true;

    public Guid? CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }

    public VehicleMake Make { get; set; } = null!;
}
