using Microsoft.Extensions.Options;
using Phineas.Application.Common;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Application.Transactions.Interfaces;
using Stripe;

namespace Phineas.Infrastructure.Payments;

internal sealed class StripePaymentGateway(IOptions<StripePaymentOptions> options) : IPaymentGateway
{
    public bool IsEnabled => options.Value.Enabled;

    public string PublishableKey => options.Value.Enabled ? options.Value.PublishableKey : string.Empty;

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(
        PaymentIntentRequest request,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            throw new PaymentProviderUnavailableException();
        }

        var amount = Money.ToCents(request.Amount);
        var service = new PaymentIntentService(new StripeClient(settings.SecretKey));

        try
        {
            var intent = await service.CreateAsync(
                new PaymentIntentCreateOptions
                {
                    Amount = amount,
                    Currency = settings.Currency,
                    AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
                    Metadata = new Dictionary<string, string> { ["transactionId"] = request.TransactionId.ToString() }
                },
                new RequestOptions { IdempotencyKey = $"phineas-transaction-{request.TransactionId:N}-{amount}" },
                cancellationToken);

            return new PaymentIntentResult(intent.Id, intent.ClientSecret, intent.Amount, intent.Currency);
        }
        catch (StripeException exception)
        {
            throw new PaymentProviderUnavailableException(exception);
        }
    }

    public PaymentWebhookEvent? ParseWebhook(string payload, string? signatureHeader)
    {
        var settings = options.Value;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(signatureHeader))
        {
            throw new InvalidPaymentWebhookException();
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload,
                signatureHeader,
                settings.WebhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException exception)
        {
            throw new InvalidPaymentWebhookException(exception);
        }

        return stripeEvent.Type == PaymentWebhookEventTypes.PaymentSucceeded
            && stripeEvent.Data.Object is PaymentIntent intent
                ? new PaymentWebhookEvent(PaymentWebhookEventTypes.PaymentSucceeded, intent.Id, intent.AmountReceived)
                : null;
    }
}