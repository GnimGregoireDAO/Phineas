namespace Phineas.Infrastructure.Listings;

internal sealed class ListingGeneratorOptions
{
    /// <summary>Provider name: "Http" (OpenAI-compatible API) or "Ollama" (local, free).</summary>
    public string Provider { get; set; } = ListingGeneratorRegistration.HttpProvider;

    public bool Enabled { get; set; }

    public string BaseUrl { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    /// <summary>Only required by the Http provider; Ollama runs without an API key.</summary>
    public string ApiKey { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 30;
}
