using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

public class Vehicle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Make { get; set; }
    public required string Model { get; set; }
    public int Year { get; set; }
    public int Mileage { get; set; }
    public VehicleStatus Status { get; set; }
    public required string QrCode { get; set; }
    /// <summary>Reference make. Nullable during the expand phase, required after the backfill.</summary>
    public Guid? MakeId { get; set; }

    /// <summary>Reference model. Nullable during the expand phase, required after the backfill.</summary>
    public Guid? ModelId { get; set; }

    public string? Vin { get; set; }

    public string? Color { get; set; }

    public string? Description { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = new HashSet<Transaction>();
    public ICollection<Announcement> Announcements { get; set; } = new HashSet<Announcement>();
    public ICollection<Document> Documents { get; set; } = new HashSet<Document>();
    public ICollection<VehicleStatusHistory> StatusHistory { get; set; } = new HashSet<VehicleStatusHistory>();
    public ICollection<VehicleDefect> Defects { get; set; } = new HashSet<VehicleDefect>();
    public VehicleMake? MakeRef { get; set; }
    public VehicleModel? ModelRef { get; set; }
}
