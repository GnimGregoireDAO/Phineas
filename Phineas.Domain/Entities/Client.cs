namespace Phineas.Domain.Entities;

public class Client
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }

    public ICollection<Transaction> Transactions { get; set; } = new HashSet<Transaction>();
    public ICollection<Document> Documents { get; set; } = new HashSet<Document>();
}