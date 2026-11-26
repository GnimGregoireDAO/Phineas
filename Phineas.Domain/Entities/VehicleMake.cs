using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

/// <summary>
/// A vehicle make from the reference data. Makes are universal: one global table,
/// not a copy per dealership.
/// </summary>
public class VehicleMake
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Canonical label, stored on the vehicles that use it.</summary>
    public required string Name { get; set; }

    /// <summary>Uniqueness key (case, spacing and diacritics insensitive).</summary>
    public required string NormalizedName { get; set; }

    public ReferenceSource Source { get; set; } = ReferenceSource.User;

    /// <summary>Number of vehicles currently using this make.</summary>
    public int UsedCount { get; set; }

    /// <summary>False once merged into another entry.</summary>
    public bool IsActive { get; set; } = true;

    public Guid? CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<VehicleModel> Models { get; set; } = new HashSet<VehicleModel>();
}
