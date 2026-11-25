using Microsoft.Extensions.Logging;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Rules;

namespace Phineas.Application.Vehicles.Services;

internal sealed class VehicleStatusService(
    IVehicleRepository vehicleRepository,
    IVehicleStatusRepository statusRepository,
    IVehicleStatusNotifier notifier,
    ILogger<VehicleStatusService> logger) : IVehicleStatusService
{
    private const int MaximumNoteLength = 500;

    public async Task<VehicleResponse> ChangeStatusAsync(
        Guid vehicleId,
        ChangeVehicleStatusRequest request,
        Guid actorUserId,
        IReadOnlyCollection<string> actorRoles,
        CancellationToken cancellationToken)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken)
            ?? throw new VehicleNotFoundException("The requested vehicle does not exist.");

        if (!actorRoles.Any(role => VehicleStatusRules.CanRoleSetStatus(role, request.Status)))
        {
            throw new StatusChangeForbiddenException(
                "None of your roles is allowed to assign this status.");
        }

        var previousStatus = vehicle.Status;

        if (!VehicleStatusRules.IsTransitionAllowed(previousStatus, request.Status))
        {
            throw new InvalidStatusTransitionException(
                $"A vehicle cannot move from {previousStatus} to {request.Status}.");
        }

        var note = NormalizeNote(request.Note);

        if (note?.Length > MaximumNoteLength)
        {
            throw new InvalidStatusTransitionException(
                $"A status note cannot exceed {MaximumNoteLength} characters.");
        }

        await statusRepository.ChangeStatusAsync(
            vehicle,
            request.Status,
            actorUserId,
            note,
            cancellationToken);

        // The commit already happened: a failing push must not fail the request.
        try
        {
            await notifier.NotifyAsync(
                new VehicleStatusChangedEvent(
                    vehicle.Id,
                    previousStatus,
                    request.Status,
                    DateTimeOffset.UtcNow),
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "The vehicle status change {VehicleId} was committed but could not be published.",
                vehicle.Id);
        }

        return MapResponse(vehicle, request.Status);
    }

    public async Task<PagedResult<VehicleStatusHistoryResponse>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        // An unknown vehicle has no history: report it like every other vehicle route.
        if (await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken) is null)
        {
            throw new VehicleNotFoundException("The requested vehicle does not exist.");
        }

        var result = await statusRepository.GetHistoryAsync(
            vehicleId,
            page.Normalize(),
            cancellationToken);

        return result.Map(history => new VehicleStatusHistoryResponse(
            history.Id,
            history.PreviousStatus,
            history.NewStatus,
            history.ChangedByUserId,
            history.ChangedByName,
            new DateTimeOffset(DateTime.SpecifyKind(history.ChangedAt, DateTimeKind.Utc)),
            history.Note));
    }

    private static string? NormalizeNote(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static VehicleResponse MapResponse(Vehicle vehicle, Domain.Enums.VehicleStatus status) =>
        new(
            vehicle.Id,
            vehicle.Make,
            vehicle.Model,
            vehicle.Year,
            vehicle.Mileage,
            vehicle.Vin,
            vehicle.Color,
            vehicle.Description,
            status,
            vehicle.QrCode);
}
