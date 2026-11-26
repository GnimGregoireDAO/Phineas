namespace Phineas.Application.Transactions.DTOs;

public sealed record PaymentSessionResponse(string ClientSecret, string PublishableKey, long AmountInCents, string Currency);

public sealed record PaymentIntentRequest(Guid TransactionId, decimal Amount);

public sealed record PaymentIntentResult(string PaymentIntentId, string ClientSecret, long AmountInCents, string Currency);

public sealed record PaymentWebhookEvent(string Type, string PaymentIntentId, long AmountInCents);

public static class PaymentWebhookEventTypes
{
    public const string PaymentSucceeded = "payment_intent.succeeded";
}