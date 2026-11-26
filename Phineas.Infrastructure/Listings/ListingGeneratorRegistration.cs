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
                        && !string.IsNullOrWhiteSpace(options.ApiKey)),
                "ListingGenerator requires BaseUrl, Model and ApiKey when Enabled is true.")
            .Validate(
                options => options.TimeoutSeconds is > 0 and <= 120,
                "ListingGenerator:TimeoutSeconds must be between 1 and 120.")
            .ValidateOnStart();

        services.AddHttpClient<IListingGenerator, HttpListingGenerator>(ConfigureClient);
        services.AddHttpClient<IDescriptionTranslator, HttpDescriptionTranslator>(ConfigureClient);

        services.AddHttpClient<Phineas.Application.Vehicles.Interfaces.IDescriptionTranslator, HttpDescriptionTranslator>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<ListingGeneratorOptions>>().Value;
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

            if (options.Enabled)
            {
                client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
            }
        });

        return services;
    }

    private static void ConfigureClient(IServiceProvider provider, HttpClient client)
    {
        var options = provider.GetRequiredService<IOptions<ListingGeneratorOptions>>().Value;
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);

        if (options.Enabled)
        {
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }
    }
}