using System.Security.Cryptography;
using FluentValidation;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Common.Validation;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.Services;

internal sealed class VehicleService(
    IVehicleRepository repository,
    IValidator<SaveVehicleRequest> validator,
    IVehicleDefectService defectService,
    IVehicleReferenceService referenceService) : IVehicleService
{
    public async Task<PagedResult<VehicleResponse>> SearchAsync(
        VehicleSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(criteria.SortBy)
            && !VehicleSearchCriteria.AllowedSortFields.Contains(
                criteria.SortBy, StringComparer.OrdinalIgnoreCase))
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    ["sortBy"] =
                    [
                        $"Allowed sort fields are: {string.Join(", ", VehicleSearchCriteria.AllowedSortFields)}."
                    ]
                });
        }

        var page = criteria.Page.Normalize();
        var result = await repository.SearchAsync(
            criteria with { Page = page },
            cancellationToken);

        return result.Map(vehicle => MapResponse(vehicle));
    }

    public async Task<VehicleResponse> GetAsync(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var vehicle = await repository.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        // The detail screen needs the current defects: one call, no paging.
        return MapResponse(
            vehicle,
            await defectService.GetActiveAsync(vehicleId, cancellationToken));
    }

    public async Task<VehicleResponse> GetByQrCodeAsync(
        string qrCode,
        CancellationToken cancellationToken)
    {
        // The QR label prints the call number next to the code: a mechanic can type
        // either one into the manual scan form.
        var vehicle = await repository.GetByQrCodeAsync(qrCode, cancellationToken)
            ?? await repository.GetByCallNumberAsync(qrCode, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        return MapResponse(vehicle);
    }

    public async Task<VehicleResponse> CreateAsync(
        SaveVehicleRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(request, cancellationToken);

        var vin = NormalizeVin(request.Vin);

        if (vin is not null
            && await repository.VinExistsAsync(vin, excludeVehicleId: null, cancellationToken))
        {
            throw new DuplicateVinException("A vehicle with this VIN already exists.");
        }

        // Free-text entry resolves onto the controlled vocabulary: « HONDA » becomes
        // the existing « Honda » entry instead of a second row.
        var reference = await referenceService.ResolveOrCreateAsync(
            request.Make,
            request.Model,
            actorUserId,
            cancellationToken);

        var vehicle = new Vehicle
        {
            Make = reference.CanonicalMake,
            Model = reference.CanonicalModel,
            MakeId = reference.MakeId,
            ModelId = reference.ModelId,
            Year = request.Year,
            Mileage = request.Mileage,
            Vin = vin,
            Color = NormalizeOptional(request.Color),
            Description = NormalizeOptional(request.Description),
            Status = VehicleStatus.InInspection,
            QrCode = GenerateQrCode()
        };

        await repository.AddAsync(vehicle, cancellationToken);

        return MapResponse(vehicle);
    }

    public async Task<VehicleResponse> UpdateAsync(
        Guid vehicleId,
        SaveVehicleRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var vehicle = await repository.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        await validator.ValidateOrThrowAsync(request, cancellationToken);

        var vin = NormalizeVin(request.Vin);

        if (vin is not null
            && await repository.VinExistsAsync(vin, vehicle.Id, cancellationToken))
        {
            throw new DuplicateVinException("A vehicle with this VIN already exists.");
        }

        var previousMakeId = vehicle.MakeId;
        var previousModelId = vehicle.ModelId;

        var reference = await referenceService.ResolveOrCreateAsync(
            request.Make,
            request.Model,
            actorUserId,
            cancellationToken);

        vehicle.Make = reference.CanonicalMake;
        vehicle.Model = reference.CanonicalModel;
        vehicle.MakeId = reference.MakeId;
        vehicle.ModelId = reference.ModelId;
        vehicle.Year = request.Year;
        vehicle.Mileage = request.Mileage;
        vehicle.Vin = vin;
        vehicle.Color = NormalizeOptional(request.Color);
        vehicle.Description = NormalizeOptional(request.Description);

        await repository.UpdateAsync(vehicle, cancellationToken);

        if (previousMakeId != reference.MakeId || previousModelId != reference.ModelId)
        {
            // The old reference loses a user; the new one already counted this
            // vehicle during resolution.
            await referenceService.MarkUnusedAsync(
                previousMakeId,
                previousModelId,
                cancellationToken);
        }

        return MapResponse(vehicle);
    }

    public async Task DeleteAsync(Guid vehicleId, CancellationToken cancellationToken)
    {
        var vehicle = await repository.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        if (await repository.HasDependentRecordsAsync(vehicleId, cancellationToken))
        {
            throw new VehicleHasDependenciesException(
                "The vehicle still has related records and cannot be deleted.");
        }

        await repository.DeleteAsync(vehicle, cancellationToken);
    }

    private static string GenerateQrCode() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static string? NormalizeVin(string? value)
    {
        var trimmed = NormalizeOptional(value);

        return trimmed?.ToUpperInvariant();
    }

    private static VehicleResponse MapResponse(
        Vehicle vehicle,
        IReadOnlyList<VehicleDefectResponse>? activeDefects = null) =>
        new(
            vehicle.Id,
            vehicle.Make,
            vehicle.Model,
            vehicle.Year,
            vehicle.Mileage,
            vehicle.Vin,
            vehicle.Color,
            vehicle.Description,
            vehicle.Status,
            vehicle.QrCode,
            vehicle.MakeId,
            vehicle.ModelId,
            activeDefects,
            vehicle.SiteId,
            vehicle.Zone,
            vehicle.Aisle,
            vehicle.Row,
            vehicle.Position,
            vehicle.CallNumber,
            vehicle.LocatedAt is null ? null : new DateTimeOffset(vehicle.LocatedAt.Value));
}
