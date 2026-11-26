using Phineas.Application.Vehicles.DTOs;
using Phineas.Domain.Entities;

namespace Phineas.Application.Vehicles.Interfaces;

public interface IVehicleReferenceRepository
{
    Task<VehicleMake?> GetMakeByKeyAsync(
        string normalizedKey,
        CancellationToken cancellationToken);

    Task<VehicleModel?> GetModelByKeyAsync(
        Guid makeId,
        string normalizedKey,
        CancellationToken cancellationToken);

    Task AddMakeAsync(VehicleMake make, CancellationToken cancellationToken);

    Task AddModelAsync(VehicleModel model, CancellationToken cancellationToken);

    /// <summary>Increments the usage counters after a vehicle takes this reference.</summary>
    Task MarkUsedAsync(Guid makeId, Guid modelId, CancellationToken cancellationToken);

    /// <summary>Decrements the usage counters when a vehicle leaves this reference.</summary>
    Task MarkUnusedAsync(Guid? makeId, Guid? modelId, CancellationToken cancellationToken);

    Task<IReadOnlyList<VehicleMakeResponse>> GetMakesAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<int> CountMakesAsync(bool includeInactive, CancellationToken cancellationToken);

    Task<IReadOnlyList<VehicleModelResponse>> GetModelsAsync(
        Guid? makeId,
        bool includeInactive,
        CancellationToken cancellationToken);

    Task<VehicleMake?> GetMakeByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<VehicleModel?> GetModelByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Moves every vehicle from one reference to another, in one transaction.</summary>
    Task ReassignVehiclesAsync(
        Guid sourceId,
        Guid targetId,
        VehicleReferenceTable table,
        CancellationToken cancellationToken);

    /// <summary>Recomputes and stores the real usage counts after a merge.</summary>
    Task RefreshUsageCountsAsync(Guid makeId, CancellationToken cancellationToken);

    /// <summary>Moves a model to another make when two makes merge.</summary>
    Task MoveModelToMakeAsync(Guid modelId, Guid targetMakeId, CancellationToken cancellationToken);

    /// <summary>Deactivates the merged-away entry.</summary>
    Task DeactivateAsync(Guid id, VehicleReferenceTable table, CancellationToken cancellationToken);
}
