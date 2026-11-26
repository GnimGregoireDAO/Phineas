namespace Phineas.Domain.Entities;

public class DocumentAccessLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DocumentId { get; set; }
    public Guid AccessedByUserId { get; set; }
    public DateTime AccessedAt { get; set; }
    public required string Action { get; set; }

    public Document Document { get; set; } = null!;
    public AppUser AccessedByUser { get; set; } = null!;
}
