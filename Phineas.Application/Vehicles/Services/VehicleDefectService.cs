using FluentValidation;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Common.Validation;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Services;

internal sealed class VehicleDefectService(
    IVehicleRepository vehicleRepository,
    IVehicleDefectRepository defectRepository,
    IValidator<VehicleDefectInput> validator) : IVehicleDefectService
{
    private const int MaximumNoteLength = 2000;

    public async Task<PagedResult<VehicleDefectResponse>> GetHistoryAsync(
        Guid vehicleId,
        VehicleDefectFilter filter,
        CancellationToken cancellationToken)
    {
        await EnsureVehicleExistsAsync(vehicleId, cancellationToken);

        var result = await defectRepository.SearchAsync(
            filter with { Page = filter.Page.Normalize() },
            cancellationToken);

        return result.Map(MapResponse);
    }

    public async Task<VehicleDefectResponse> CreateAsync(
        Guid vehicleId,
        VehicleDefectInput input,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await EnsureVehicleExistsAsync(vehicleId, cancellationToken);
        await ValidateAsync(input, validator, cancellationToken);

        var defect = new VehicleDefect
        {
            VehicleId = vehicleId,
            Category = input.Category,
            Severity = input.Severity,
            Note = NormalizeNote(input.Note),
            ReportedById = actorUserId,
            ReportedAt = DateTime.UtcNow
        };

        await defectRepository.AddAsync(defect, cancellationToken);

        return MapResponse(await RequireEntryAsync(
            vehicleId,
            defect.Id,
            cancellationToken));
    }

    public async Task<VehicleDefectResponse> UpdateAsync(
        Guid vehicleId,
        Guid defectId,
        VehicleDefectInput input,
        CancellationToken cancellationToken)
    {
        await EnsureVehicleExistsAsync(vehicleId, cancellationToken);
        await ValidateAsync(input, validator, cancellationToken);

        var defect = await RequireDefectAsync(vehicleId, defectId, cancellationToken);

        if (defect.IsActive is false)
        {
            // The recorded history is not rewritten: a resolved defect keeps its
            // original category and severity.
            throw new VehicleDefectConflictException(
                "A resolved defect can no longer be modified.");
        }

        defect.Category = input.Category;
        defect.Severity = input.Severity;
        defect.Note = NormalizeNote(input.Note);

        await defectRepository.UpdateAsync(defect, cancellationToken);

        return MapResponse(await RequireEntryAsync(vehicleId, defectId, cancellationToken));
    }

    public async Task<VehicleDefectResponse> ResolveAsync(
        Guid vehicleId,
        Guid defectId,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        await EnsureVehicleExistsAsync(vehicleId, cancellationToken);

        var defect = await RequireDefectAsync(vehicleId, defectId, cancellationToken);

        if (defect.IsActive is false)
        {
            throw new VehicleDefectConflictException(
                "The defect is already resolved; its history stays as recorded.");
        }

        await defectRepository.ResolveAsync(defect, actorUserId, cancellationToken);

        return MapResponse(await RequireEntryAsync(vehicleId, defectId, cancellationToken));
    }

    /// <summary>
    /// Active defects of the vehicle, used by the vehicle detail so one call shows
    /// the current state without paging through the whole history.
    /// </summary>
    public async Task<IReadOnlyList<VehicleDefectResponse>> GetActiveAsync(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        var entries = await defectRepository.GetActiveAsync(vehicleId, cancellationToken);

        return entries.Select(MapResponse).ToArray();
    }

    private static async Task ValidateAsync(
        VehicleDefectInput input,
        IValidator<VehicleDefectInput> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateOrThrowAsync(input, cancellationToken);

        var note = NormalizeNote(input.Note);

        if (note?.Length > MaximumNoteLength)
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    ["note"] = [$"A defect note cannot exceed {MaximumNoteLength} characters."]
                });
        }
    }

    private async Task EnsureVehicleExistsAsync(
        Guid vehicleId,
        CancellationToken cancellationToken)
    {
        if (await vehicleRepository.GetByIdAsync(vehicleId, cancellationToken) is null)
        {
            throw new VehicleNotFoundException("The requested vehicle does not exist.");
        }
    }

    private async Task<VehicleDefect> RequireDefectAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken) =>
        await defectRepository.GetByIdAsync(vehicleId, defectId, cancellationToken)
        ?? throw new VehicleDefectNotFoundException(
            "The requested defect does not exist for this vehicle.");

    private async Task<VehicleDefectEntry> RequireEntryAsync(
        Guid vehicleId,
        Guid defectId,
        CancellationToken cancellationToken) =>
        await defectRepository.GetEntryByIdAsync(vehicleId, defectId, cancellationToken)
        ?? throw new VehicleDefectNotFoundException(
            "The requested defect does not exist for this vehicle.");

    private static string? NormalizeNote(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static VehicleDefectResponse MapResponse(VehicleDefectEntry entry) => new(
        entry.Id,
        entry.VehicleId,
        entry.Category,
        entry.Severity,
        entry.Note,
        entry.ReportedById,
        entry.ReportedByName,
        ToOffset(entry.ReportedAt),
        entry.ResolvedById,
        entry.ResolvedByName,
        entry.ResolvedAt is null ? null : ToOffset(entry.ResolvedAt.Value));

    private static DateTimeOffset ToOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
