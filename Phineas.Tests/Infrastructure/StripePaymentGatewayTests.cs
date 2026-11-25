using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Phineas.Application.Transactions.DTOs;
using Phineas.Application.Transactions.Exceptions;
using Phineas.Infrastructure.Payments;

namespace Phineas.Tests.Infrastructure;

public sealed class StripePaymentGatewayTests
{
    private const string WebhookSecret = "whsec_phineas_test_secret";

    [Fact]
    public async Task CreatePaymentIntentAsync_Disabled_ThrowsUnavailableWithoutCallingStripe()
    {
        var gateway = CreateGateway(enabled: false);

        var act = () => gateway.CreatePaymentIntentAsync(new PaymentIntentRequest(Guid.NewGuid(), 10m), CancellationToken.None);

        await act.Should().ThrowAsync<PaymentProviderUnavailableException>();
        gateway.PublishableKey.Should().BeEmpty();
    }

    [Fact]
    public void ParseWebhook_ForgedSignature_IsRejected()
    {
        var gateway = CreateGateway(enabled: true);

        var act = () => gateway.ParseWebhook(SucceededEvent(), "t=1,v1=forged");

        act.Should().Throw<InvalidPaymentWebhookException>();
    }

    [Fact]
    public void ParseWebhook_SignedSucceededEvent_ReturnsPaymentIntentAndAmount()
    {
        var gateway = CreateGateway(enabled: true);
        var payload = SucceededEvent();

        var paymentEvent = gateway.ParseWebhook(payload, Sign(payload));

        paymentEvent.Should().Be(new PaymentWebhookEvent(PaymentWebhookEventTypes.PaymentSucceeded, "pi_test", 2_500_000));
    }

    private static StripePaymentGateway CreateGateway(bool enabled) =>
        new(Options.Create(new StripePaymentOptions
        {
            Enabled = enabled,
            SecretKey = "sk_test_phineas",
            PublishableKey = "pk_test_phineas",
            WebhookSecret = WebhookSecret
        }));

    private static string SucceededEvent() =>
        """
        {"id":"evt_test","object":"event","api_version":"2024-06-20","created":1700000000,"livemode":false,"type":"payment_intent.succeeded","data":{"object":{"id":"pi_test","object":"payment_intent","amount":2500000,"amount_received":2500000,"currency":"cad","livemode":false}}}
        """;

    private static string Sign(string payload)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(WebhookSecret));
        var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{payload}")))
            .ToLowerInvariant();

        return $"t={timestamp},v1={signature}";
    }
}