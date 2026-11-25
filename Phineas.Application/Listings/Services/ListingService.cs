using FluentValidation;
using Phineas.Application.Common.Validation;
using Phineas.Application.Listings.DTOs;
using Phineas.Application.Listings.Exceptions;
using Phineas.Application.Listings.Interfaces;
using Phineas.Application.Vehicles.Interfaces;

namespace Phineas.Application.Listings.Services;

public sealed class ListingService(
    IVehicleRepository vehicles,
    IListingGenerator generator,
    IValidator<GenerateListingRequest> validator) : IListingService
{
    public async Task<ListingDraftResponse> GenerateAsync(
        GenerateListingRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(request, cancellationToken);

        var vehicle = await vehicles.GetByIdAsync(request.VehicleId, cancellationToken)
            ?? throw new ListingVehicleNotFoundException();

        var language = ListingLanguages.Normalize(request.Language);
        var prompt = new ListingPrompt(
            vehicle.Make,
            vehicle.Model,
            vehicle.Year,
            vehicle.Mileage,
            vehicle.Color,
            vehicle.Description,
            language,
            string.IsNullOrWhiteSpace(request.Tone) ? null : request.Tone.Trim());

        var draft = await generator.GenerateAsync(prompt, cancellationToken);

        return new ListingDraftResponse(vehicle.Id, draft.Title, draft.Description, language);
    }
}