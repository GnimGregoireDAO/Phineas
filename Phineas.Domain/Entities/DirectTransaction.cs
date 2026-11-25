namespace Phineas.Domain.Entities;

public class DirectTransaction : Transaction
{
    public required string PaymentMethod { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? StripePaymentIntentId { get; set; }
}
