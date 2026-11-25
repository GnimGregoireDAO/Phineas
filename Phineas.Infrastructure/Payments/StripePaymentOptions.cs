namespace Phineas.Infrastructure.Payments;

internal sealed class StripePaymentOptions
{
    public bool Enabled { get; set; }

    public string SecretKey { get; set; } = string.Empty;

    public string PublishableKey { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;

    public string Currency { get; set; } = "cad";
}