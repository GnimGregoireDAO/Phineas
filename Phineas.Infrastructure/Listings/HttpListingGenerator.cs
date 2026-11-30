using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Listings.Interfaces;

namespace Phineas.Infrastructure.Listings;

internal sealed class HttpListingGenerator(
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

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(BuildPayload(settings.Model, prompt))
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
                throw new ListingProviderRateLimitedException(RetryAfterOf(response));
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
            var content = envelope.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return ListingGenerationSupport.ParseDraft(
                content ?? string.Empty,
                TitleMaxLength,
                DescriptionMaxLength);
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

    private static object BuildPayload(string model, ListingPrompt prompt) => new
    {
        model,
        temperature = 0.7,
        response_format = new { type = "json_object" },
        messages = new object[]
        {
            new { role = "system", content = ListingGenerationSupport.SystemPrompt(prompt) },
            new { role = "user", content = ListingGenerationSupport.UserPrompt(prompt) }
        }
    };

    private static TimeSpan? RetryAfterOf(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;

        if (header?.Delta is { } delta)
        {
            return delta;
        }

        if (header?.Date is { } date)
        {
            var wait = date - DateTimeOffset.UtcNow;
            return wait > TimeSpan.Zero ? wait : TimeSpan.Zero;
        }

        return null;
    }
}
