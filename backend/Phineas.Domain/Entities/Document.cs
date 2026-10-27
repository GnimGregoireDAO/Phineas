namespace Phineas.Domain.Entities;

public abstract class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ClientId { get; set; }
    public Guid? VehicleId { get; set; }
    public Guid? TransactionId { get; set; }
    public required string FileName { get; set; }
    public required string StorageKey { get; set; }
    public bool IsSensitive { get; set; }
    public DateTime UploadedAt { get; set; }

    public Client? Client { get; set; }
    public Vehicle? Vehicle { get; set; }
    public Transaction? Transaction { get; set; }
    public ICollection<DocumentAccessLog> AccessLogs { get; set; } = new HashSet<DocumentAccessLog>();
}
