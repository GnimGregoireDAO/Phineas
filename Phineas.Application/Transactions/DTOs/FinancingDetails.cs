namespace Phineas.Application.Transactions.DTOs;

public sealed record FinancingDetails(decimal DownPayment, int TermMonths, decimal InterestRate, string Lender);