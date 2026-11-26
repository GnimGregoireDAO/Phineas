using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Phineas.Application.Listings;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Application.Vehicles.Services;

public sealed class VehicleDescriptionService(
    IVehicleRepository vehicles,
    IVehicleDescriptionTranslationRepository translations,
    IDescriptionTranslator translator,
    ILogger<VehicleDescriptionService> logger) : IVehicleDescriptionService
{
    public const int MaxTranslatedLength = 4000;

    public async Task<VehicleDescriptionResponse> GetAsync(
        Guid vehicleId,
        string? language,
        CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        var target = ListingLanguages.Normalize(language);
        if (!ListingLanguages.IsSupported(target))
        {
            target = ListingLanguages.Default;
        }

        if (string.IsNullOrWhiteSpace(vehicle.Description))
        {
            return new VehicleDescriptionResponse(vehicle.Id, target, null, DescriptionTranslationStatus.Original);
        }

        var source = vehicle.Description;
        var hash = Hash(source);
        var cached = await translations.GetAsync(vehicle.Id, target, cancellationToken);

        if (cached is not null && cached.SourceHash == hash)
        {
            return new VehicleDescriptionResponse(vehicle.Id, target, cached.Text, DescriptionTranslationStatus.Translated);
        }

        if (!translator.IsEnabled)
        {
            return Unavailable(vehicle.Id, target, source);
        }

        string translated;
        try
        {
            translated = (await translator.TranslateAsync(source, target, cancellationToken)).Trim();
        }
        catch (Exception exception) when (exception is ListingProviderUnavailableException
            or ListingProviderRateLimitedException
            or ListingProviderInvalidResponseException)
        {
            logger.LogWarning("The description of vehicle {VehicleId} could not be translated.", vehicle.Id);
            return Unavailable(vehicle.Id, target, source);
        }

        if (translated.Length == 0)
        {
            return Unavailable(vehicle.Id, target, source);
        }

        if (translated.Length > MaxTranslatedLength)
        {
            translated = translated[..MaxTranslatedLength];
        }

        await translations.SaveAsync(vehicle.Id, target, hash, translated, cancellationToken);

        return new VehicleDescriptionResponse(vehicle.Id, target, translated, DescriptionTranslationStatus.Translated);
    }

    public static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static VehicleDescriptionResponse Unavailable(Guid vehicleId, string language, string source) =>
        new(vehicleId, language, source, DescriptionTranslationStatus.Unavailable);
}