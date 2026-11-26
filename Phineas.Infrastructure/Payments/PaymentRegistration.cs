using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Transactions.Interfaces;

namespace Phineas.Infrastructure.Payments;

public static class PaymentRegistration
{
    public const string SectionName = "Payments:Stripe";

    public static IServiceCollection AddPhineasPayments(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StripePaymentOptions>()
            .Bind(configuration.GetSection(SectionName))
            .Validate(
                options => !options.Enabled
                    || (options.SecretKey.StartsWith("sk_", StringComparison.Ordinal)
                        && options.PublishableKey.StartsWith("pk_", StringComparison.Ordinal)
                        && options.WebhookSecret.StartsWith("whsec_", StringComparison.Ordinal)),
                "Payments:Stripe requires SecretKey (sk_), PublishableKey (pk_) and WebhookSecret (whsec_) when Enabled is true.")
            .Validate(
                options => options.Currency.Length == 3,
                "Payments:Stripe:Currency must be a three-letter ISO code.")
            .ValidateOnStart();

        services.AddSingleton<IPaymentGateway, StripePaymentGateway>();

        return services;
    }
}