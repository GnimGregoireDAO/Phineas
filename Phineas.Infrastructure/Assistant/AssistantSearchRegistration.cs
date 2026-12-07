using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Phineas.Application.Assistant;
using Phineas.Application.Assistant.Interfaces;

namespace Phineas.Infrastructure.Assistant;

public static class AssistantSearchRegistration
{
    public static IServiceCollection AddPhineasAssistantSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<AssistantSearchOptions>()
            .Bind(configuration.GetSection(AssistantSearchOptions.SectionName))
            .Validate(options => options.AuditRetentionDays is >= 1 and <= 3650,
                "Assistant audit retention must be between 1 and 3650 days.")
            .ValidateOnStart();
        services.AddSingleton(provider =>
            provider.GetRequiredService<IOptions<AssistantSearchOptions>>().Value);
        services.AddHttpClient<IAssistantIntentProvider, OllamaAssistantIntentProvider>((provider, client) =>
        {
            var settings = provider.GetRequiredService<IOptions<AssistantSearchOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(settings.TimeoutSeconds, 1, 30));
        });
        services.AddHostedService<AssistantAuditRetentionService>();

        return services;
    }
}
