using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Phineas.Application.Listings;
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

            using var draft = JsonDocument.Parse(StripCodeFence(content ?? string.Empty));
            var title = draft.RootElement.GetProperty("title").GetString()?.Trim();
            var description = draft.RootElement.GetProperty("description").GetString()?.Trim();

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(description))
            {
                throw new ListingProviderInvalidResponseException();
            }

            return new ListingDraft(Truncate(title, TitleMaxLength), Truncate(description, DescriptionMaxLength));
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
            new { role = "system", content = SystemPrompt(prompt) },
            new { role = "user", content = UserPrompt(prompt) }
        }
    };

    private static string SystemPrompt(ListingPrompt prompt) =>
        "You write vehicle sale listings for a car dealership in Quebec. " +
        $"Write in {ListingLanguages.DisplayName(prompt.Language)}. " +
        "Use only the facts provided; never invent equipment, history, warranty or price. " +
        "Answer only with a JSON object {\"title\": string, \"description\": string}. " +
        "The title has at most 120 characters and the description at most 1500 characters.";

    private static string UserPrompt(ListingPrompt prompt)
    {
        var builder = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"Make: {prompt.Make}")
            .AppendLine(CultureInfo.InvariantCulture, $"Model: {prompt.Model}")
            .AppendLine(CultureInfo.InvariantCulture, $"Year: {prompt.Year}")
            .AppendLine(CultureInfo.InvariantCulture, $"Mileage: {prompt.Mileage} km");

        if (!string.IsNullOrWhiteSpace(prompt.Color))
        {
            builder.AppendLine(CultureInfo.InvariantCulture, $"Color: {prompt.Color}");
        }

        if (!string.IsNullOrWhiteSpace(prompt.ExistingDescription))
        {
            builder.AppendLine(CultureInfo.InvariantCulture, $"Staff notes: {prompt.ExistingDescription}");
        }

        if (!string.IsNullOrWhiteSpace(prompt.Tone))
        {
            builder.AppendLine(CultureInfo.InvariantCulture, $"Desired tone: {prompt.Tone}");
        }

        return builder.ToString();
    }

    private static string StripCodeFence(string content)
    {
        var text = content.Trim();

        if (text.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = text.IndexOf('\n');
            var lastFence = text.LastIndexOf("```", StringComparison.Ordinal);

            if (firstNewLine >= 0 && lastFence > firstNewLine)
            {
                text = text[(firstNewLine + 1)..lastFence];
            }
        }

        return text.Trim();
    }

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

    private static string Truncate(string value, int maxLength) =>
        value.Length > maxLength ? value[..maxLength] : value;
}