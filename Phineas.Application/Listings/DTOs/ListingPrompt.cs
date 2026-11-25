namespace Phineas.Application.Listings.DTOs;

public sealed record ListingPrompt(
    string Make,
    string Model,
    int Year,
    int Mileage,
    string? Color,
    string? ExistingDescription,
    string Language,
    string? Tone);