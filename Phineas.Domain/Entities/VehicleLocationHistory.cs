using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

/// <summary>
/// One recorded move of a vehicle, following the <see cref="VehicleStatusHistory"/>
/// pattern: the entry is never rewritten, it keeps who moved it and when.
/// </summary>
public class VehicleLocationHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }

    /// <summary>Zone before the move; null on the first location.</summary>
    public ParkingZone? PreviousZone { get; set; }

    public ParkingZone NewZone { get; set; }

    /// <summary>Call number before the move; null on the first location.</summary>
    public string? PreviousCallNumber { get; set; }

    public string? NewCallNumber { get; set; }

    public Guid ChangedById { get; set; }
    public DateTime ChangedAt { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public AppUser ChangedByUser { get; set; } = null!;
}
