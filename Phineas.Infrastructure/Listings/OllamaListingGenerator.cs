using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Listings.Interfaces;

namespace Phineas.Infrastructure.Listings;

/// <summary>
/// Generates listing drafts with a local Ollama instance. Ollama serves an
/// OpenAI-compatible API, but /api/generate is used here because it accepts a
/// single prompt and forces valid JSON output without an API key.
/// </summary>
internal sealed class OllamaListingGenerator(
    HttpClient httpClient,
    IOptions<ListingGeneratorOptions> options) : IListingGenerator
{
    private const int TitleMaxLength = 200;
    private const int DescriptionMaxLength = 5000;

    public async Task<ListingDraft> GenerateAsync(ListingPrompt prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);

        var settings = options.Value;
        if (!settings.Enabled)
        {
            throw new ListingProviderUnavailableException();
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/generate")
        {
            Content = JsonContent.Create(new
            {
                model = settings.Model,
                prompt = ListingGenerationSupport.CombinedPrompt(prompt),
                stream = false,
                format = "json",
                options = new { temperature = 0.7 }
            })
        };

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new ListingProviderUnavailableException(exception);
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ListingProviderUnavailableException(exception);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new ListingProviderRateLimitedException();
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ListingProviderUnavailableException();
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            return Parse(body);
        }
    }

    internal static ListingDraft Parse(string body)
    {
        try
        {
            using var envelope = JsonDocument.Parse(body);
            var content = envelope.RootElement.GetProperty("response").GetString() ?? string.Empty;

            return ListingGenerationSupport.ParseDraft(content, TitleMaxLength, DescriptionMaxLength);
        }
        catch (Exception exception) when (exception is JsonException
            or KeyNotFoundException
            or InvalidOperationException
            or IndexOutOfRangeException
            or ArgumentOutOfRangeException)
        {
            throw new ListingProviderInvalidResponseException(exception);
        }
    }
}
