using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Enums;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleReferenceService
{
    /// <summary>
    /// Resolves a typed make/model onto the reference data, creating it when new.
    /// Never creates a near-duplicate: an existing entry (case-insensitive) wins and
    /// its canonical label is returned. Used by vehicle create/update.
    /// </summary>
    Task<ResolvedVehicleMakeModel> ResolveOrCreateAsync(
        string make,
        string model,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<PagedResult<VehicleMakeResponse>> GetMakesAsync(
        PageRequest page,
        bool includeInactive,
        CancellationToken cancellationToken);

    /// <summary>Models of one make, or every model when <paramref name="makeId"/> is null.</summary>
    Task<IReadOnlyList<VehicleModelResponse>> GetModelsAsync(
        Guid? makeId,
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<VehicleMakeResponse> CreateMakeAsync(
        CreateVehicleMakeRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    Task<VehicleModelResponse> CreateModelAsync(
        CreateVehicleModelRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Merges a duplicate into the surviving entry: vehicles are reassigned, the
    /// source is deactivated, the target keeps its identity.
    /// </summary>
    Task MergeAsync(
        MergeVehicleReferenceRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Decrements the usage counters when a vehicle leaves a reference (edition).
    /// </summary>
    Task MarkUnusedAsync(
        Guid? makeId,
        Guid? modelId,
        CancellationToken cancellationToken);
}
