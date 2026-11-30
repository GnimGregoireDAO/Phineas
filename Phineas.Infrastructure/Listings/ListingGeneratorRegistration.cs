using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.Interfaces;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Infrastructure.Listings;

public static class ListingGeneratorRegistration
{
    public const string SectionName = "ListingGenerator";
    public const string HttpProvider = "Http";
    public const string OllamaProvider = "Ollama";

    public static IServiceCollection AddPhineasListingGenerator(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<ListingGeneratorOptions>()
            .Bind(configuration.GetSection(SectionName))
            .Validate(
                options => !options.Enabled
                    || (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _)
                        && !string.IsNullOrWhiteSpace(options.Model)
                        && (IsOllama(options) || !string.IsNullOrWhiteSpace(options.ApiKey))),
                "ListingGenerator requires BaseUrl and Model when Enabled is true; "
                    + "ApiKey is required only for the Http provider.")
            .Validate(
                options => options.TimeoutSeconds is > 0 and <= 120,
                "ListingGenerator:TimeoutSeconds must be between 1 and 120.")
            .ValidateOnStart();

        // The provider is chosen at composition time from configuration so the
        // Application layer never depends on a concrete HTTP client.
        var providerName = configuration[$"{SectionName}:Provider"] ?? HttpProvider;

        if (string.Equals(providerName, OllamaProvider, StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IListingGenerator, OllamaListingGenerator>(ConfigureClient);
        }
        else
        {
            services.AddHttpClient<IListingGenerator, HttpListingGenerator>(ConfigureClient);
        }

        // The description translator always uses the OpenAI-compatible endpoint.
        // Ollama serves it under /v1 and needs no Authorization header.
        services.AddHttpClient<IDescriptionTranslator, HttpDescriptionTranslator>(ConfigureTranslatorClient);

        return services;
    }

    private static void ConfigureClient(IServiceProvider provider, HttpClient client)
    {
        var options = provider.GetRequiredService<IOptions<ListingGeneratorOptions>>().Value;
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        if (!options.Enabled)
        {
            return;
        }

        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");

        if (!IsOllama(options))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }
    }

    private static void ConfigureTranslatorClient(IServiceProvider provider, HttpClient client)
    {
        var options = provider.GetRequiredService<IOptions<ListingGeneratorOptions>>().Value;
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        if (!options.Enabled)
        {
            return;
        }

        var suffix = IsOllama(options) ? "/v1/" : "/";
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + suffix);

        if (!IsOllama(options))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }
    }

    private static bool IsOllama(ListingGeneratorOptions options) =>
        string.Equals(options.Provider, OllamaProvider, StringComparison.OrdinalIgnoreCase);
}
