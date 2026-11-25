using Phineas.Application.Transactions.DTOs;

namespace Phineas.Application.Transactions.Interfaces;

public interface IPaymentGateway
{
    bool IsEnabled { get; }

    string PublishableKey { get; }

    Task<PaymentIntentResult> CreatePaymentIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken);

    PaymentWebhookEvent? ParseWebhook(string payload, string? signatureHeader);
}