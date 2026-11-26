namespace Phineas.Domain.Entities;

public class FinancingTransaction : Transaction
{
    public decimal DownPayment { get; set; }
    public int TermMonths { get; set; }
    public decimal InterestRate { get; set; }
    public string? Lender { get; set; }

    public ICollection<Installment> Installments { get; set; } = new HashSet<Installment>();
}
