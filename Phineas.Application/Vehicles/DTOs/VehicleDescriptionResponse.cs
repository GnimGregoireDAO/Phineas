namespace Phineas.Application.Vehicles.DTOs;

public enum DescriptionTranslationStatus
{
    Original,
    Translated,
    Unavailable
}

public sealed record VehicleDescriptionResponse(
    Guid VehicleId,
    string Language,
    string? Text,
    DescriptionTranslationStatus Status);