using System.Text.Json;
using Phineas.Application.Common;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;

namespace Phineas.Tests.Support;

internal sealed class FakePaymentGateway : IPaymentGateway
{
    public const string ValidSignature = "fake-valid-signature";

    public bool IsEnabled { get; set; } = true;

    public string PublishableKey => "pk_test_fake";

    public List<PaymentIntentRequest> Requests { get; } = [];

    public Task<PaymentIntentResult> CreatePaymentIntentAsync(PaymentIntentRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        return Task.FromResult(new PaymentIntentResult(
            $"pi_{request.TransactionId:N}",
            $"pi_{request.TransactionId:N}_secret_fake",
            Money.ToCents(request.Amount),
            "cad"));
    }

    public PaymentWebhookEvent? ParseWebhook(string payload, string? signatureHeader)
    {
        if (signatureHeader != ValidSignature)
        {
            throw new InvalidPaymentWebhookException();
        }

        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;

        return root.GetProperty("type").GetString() == PaymentWebhookEventTypes.PaymentSucceeded
            ? new PaymentWebhookEvent(
                PaymentWebhookEventTypes.PaymentSucceeded,
                root.GetProperty("paymentIntentId").GetString()!,
                root.GetProperty("amountInCents").GetInt64())
            : null;
    }

    public static string SucceededPayload(string paymentIntentId, long amountInCents) =>
        JsonSerializer.Serialize(new
        {
            type = PaymentWebhookEventTypes.PaymentSucceeded,
            paymentIntentId,
            amountInCents
        });
}