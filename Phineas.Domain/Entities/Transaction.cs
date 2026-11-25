using Phineas.Domain.Enums;

namespace Phineas.Domain.Entities;

public abstract class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClientId { get; set; }
    public Guid VehicleId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? DecidedByUserId { get; set; }
    public decimal TotalAmount { get; set; }
    public TransactionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecisionAt { get; set; }
    public string? RejectionReason { get; set; }

    public Client Client { get; set; } = null!;
    public Vehicle Vehicle { get; set; } = null!;
    public AppUser CreatedByUser { get; set; } = null!;
    public AppUser? DecidedByUser { get; set; }
    public ICollection<Document> Documents { get; set; } = new HashSet<Document>();
}
