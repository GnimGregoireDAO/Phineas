using System.Globalization;
using System.Text;
using System.Text.Json;
using Phineas.Application.Listings;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;

namespace Phineas.Infrastructure.Listings;

/// <summary>
/// Prompt and response handling shared by the HTTP and Ollama listing providers.
/// Keeping it here ensures both providers produce the same draft shape.
/// </summary>
internal static class ListingGenerationSupport
{
    internal static string SystemPrompt(ListingPrompt prompt) =>
        "You write vehicle sale listings for a car dealership in Quebec. " +
        $"Write in {ListingLanguages.DisplayName(prompt.Language)}. " +
        "Use only the facts provided; never invent equipment, history, warranty or price. " +
        "Answer only with a JSON object {\"title\": string, \"description\": string}. " +
        "The title has at most 120 characters and the description at most 1500 characters.";

    internal static string UserPrompt(ListingPrompt prompt)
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

    internal static string CombinedPrompt(ListingPrompt prompt) =>
        $"{SystemPrompt(prompt)}{Environment.NewLine}{Environment.NewLine}{UserPrompt(prompt)}";

    internal static ListingDraft ParseDraft(string content, int titleMaxLength, int descriptionMaxLength)
    {
        try
        {
            using var draft = JsonDocument.Parse(StripCodeFence(content));
            var title = draft.RootElement.GetProperty("title").GetString()?.Trim();
            var description = draft.RootElement.GetProperty("description").GetString()?.Trim();

            if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(description))
            {
                throw new ListingProviderInvalidResponseException();
            }

            return new ListingDraft(Truncate(title, titleMaxLength), Truncate(description, descriptionMaxLength));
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

    internal static string StripCodeFence(string content)
    {
        var text = content.Trim();
        const string fence = "```";

        if (text.StartsWith(fence, StringComparison.Ordinal))
        {
            var firstNewLine = text.IndexOf('\n');
            var lastFence = text.LastIndexOf(fence, StringComparison.Ordinal);

            if (firstNewLine >= 0 && lastFence > firstNewLine)
            {
                text = text[(firstNewLine + 1)..lastFence];
            }
        }

        return text.Trim();
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length > maxLength ? value[..maxLength] : value;
}
