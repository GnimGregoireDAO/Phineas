namespace Phineas.Application.Listings;

public static class ListingLanguages
{
    public const string Default = "fr";

    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fr"] = "Canadian French",
        ["en"] = "English",
        ["es"] = "Spanish"
    };

    public static bool IsSupported(string language) => Names.ContainsKey(language.Trim());

    public static string Normalize(string? language) =>
        string.IsNullOrWhiteSpace(language) ? Default : language.Trim().ToLowerInvariant();

    public static string DisplayName(string language) =>
        Names.TryGetValue(language, out var name) ? name : Names[Default];
}