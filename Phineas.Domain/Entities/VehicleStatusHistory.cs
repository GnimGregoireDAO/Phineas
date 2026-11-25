using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

public class VehicleStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public Guid ChangedByUserId { get; set; }
    public VehicleStatus PreviousStatus { get; set; }
    public VehicleStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }

    /// <summary>Optional free-form explanation supplied by the actor.</summary>
    public string? Note { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public AppUser ChangedByUser { get; set; } = null!;
}
