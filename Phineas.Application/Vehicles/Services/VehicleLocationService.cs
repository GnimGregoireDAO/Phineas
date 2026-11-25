using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Rules;

namespace Phineas.Application.Vehicles.Services;

internal sealed class VehicleLocationService(
    IVehicleRepository vehicleRepository,
    IVehicleLocationRepository locationRepository,
    IVehicleService vehicleService) : IVehicleLocationService
{
    public async Task<VehicleResponse> ChangeLocationAsync(
        Guid vehicleId,
        UpdateVehicleLocationRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        var siteId = request.SiteId ?? vehicle.SiteId;

        if (siteId is null)
        {
            // The tenant decision keeps the door open to several sites; until one is
            // assigned, the vehicle cannot be parked anywhere.
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    ["siteId"] = ["This vehicle has no site yet; provide one."]
                });
        }

        var site = await locationRepository.GetSiteByIdAsync(siteId.Value, cancellationToken)
            ?? throw new VehicleReferenceNotFoundException("The requested site does not exist.");

        var describedParts = new object?[] { request.Aisle, request.Row, request.Position }
            .Count(part => part is not null);

        // A spot is either fully described or empty: a partial spot would produce an
        // ambiguous call number and escape the one-vehicle-per-spot index.
        if (describedParts is not 0 and not 3)
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    ["aisle"] = ["Aisle, row and position must be provided together."]
                });
        }

        string? callNumber = null;
        string? aisle = null;
        int? row = null;
        int? position = null;

        if (request.Aisle is not null)
        {
            aisle = request.Aisle.Trim().ToUpperInvariant();
            row = request.Row;
            position = request.Position;

            try
            {
                callNumber = VehicleLocationRules.BuildCallNumber(
                    site.Code,
                    request.Zone,
                    aisle,
                    row.Value,
                    position.Value);
            }
            catch (ArgumentException exception)
            {
                throw new RequestValidationException(
                    new Dictionary<string, string[]> { ["aisle"] = [exception.Message] });
            }

            var occupant = await locationRepository.FindVehicleAtSpotAsync(
                siteId.Value,
                request.Zone,
                aisle,
                row.Value,
                position.Value,
                vehicle.Id,
                cancellationToken);

            if (occupant is not null)
            {
                throw new VehicleLocationConflictException(
                    $"The spot {callNumber} is already occupied by another vehicle.");
            }
        }

        var previousZone = vehicle.Zone;
        var previousCallNumber = vehicle.CallNumber;

        vehicle.SiteId = siteId;
        vehicle.Zone = request.Zone;
        vehicle.Aisle = aisle;
        vehicle.Row = row;
        vehicle.Position = position;
        vehicle.CallNumber = callNumber;
        vehicle.LocatedAt = DateTime.UtcNow;

        await locationRepository.AddHistoryAsync(
            new VehicleLocationHistory
            {
                VehicleId = vehicle.Id,
                PreviousZone = previousZone,
                NewZone = request.Zone,
                PreviousCallNumber = previousCallNumber,
                NewCallNumber = callNumber,
                ChangedById = actorUserId,
                ChangedAt = DateTime.UtcNow
            },
            cancellationToken);

        await vehicleRepository.UpdateAsync(vehicle, cancellationToken);

        // Re-read through the vehicle service so the response stays in one shape.
        return await vehicleService.GetAsync(vehicleId, cancellationToken);
    }

    public async Task<PagedResult<VehicleLocationHistoryResponse>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        if (await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken) is null)
        {
            throw new VehicleNotFoundException("The requested vehicle does not exist.");
        }

        var result = await locationRepository.GetHistoryAsync(
            vehicleId,
            page.Normalize(),
            cancellationToken);

        return result.Map(entry => new VehicleLocationHistoryResponse(
            entry.Id,
            entry.VehicleId,
            entry.PreviousZone,
            entry.NewZone,
            entry.PreviousCallNumber,
            entry.NewCallNumber,
            entry.ChangedById,
            entry.ChangedByName,
            new DateTimeOffset(DateTime.SpecifyKind(entry.ChangedAt, DateTimeKind.Utc))));
    }
}
