namespace Phineas.Domain.Entities;

public class Installment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FinancingTransactionId { get; set; }
    public int Number { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? PaidAt { get; set; }

    public FinancingTransaction FinancingTransaction { get; set; } = null!;
}
