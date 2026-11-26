using System.ComponentModel.DataAnnotations;

namespace Phineas.Api.Endpoints.Transactions.Contracts;

/// <summary>Payload used by the director to reject a pending transaction.</summary>
public sealed record RejectTransactionInputRequest
{
    /// <summary>Reason shown to the sales team, at most 2000 characters.</summary>
    [Required]
    [MaxLength(2000)]
    public string? Reason { get; init; }
}