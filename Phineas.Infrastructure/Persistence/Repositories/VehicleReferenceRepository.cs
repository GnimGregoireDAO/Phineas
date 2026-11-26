using Microsoft.EntityFrameworkCore;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleReferenceRepository(PhineasDbContext dbContext)
    : IVehicleReferenceRepository
{
    public async Task<VehicleMake?> GetMakeByKeyAsync(
        string normalizedKey,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleMakes.FirstOrDefaultAsync(
            make => make.NormalizedName == normalizedKey,
            cancellationToken);

    public async Task<VehicleModel?> GetModelByKeyAsync(
        Guid makeId,
        string normalizedKey,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleModels.FirstOrDefaultAsync(
            model => model.MakeId == makeId && model.NormalizedName == normalizedKey,
            cancellationToken);

    public async Task AddMakeAsync(VehicleMake make, CancellationToken cancellationToken)
    {
        await dbContext.VehicleMakes.AddAsync(make, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddModelAsync(VehicleModel model, CancellationToken cancellationToken)
    {
        await dbContext.VehicleModels.AddAsync(model, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkUsedAsync(
        Guid makeId,
        Guid modelId,
        CancellationToken cancellationToken)
    {
        // Counters are denormalized on purpose: the listing must stay a single read.
        var make = await dbContext.VehicleMakes.SingleAsync(entry => entry.Id == makeId, cancellationToken);
        make.UsedCount += 1;

        var model = await dbContext.VehicleModels.SingleAsync(entry => entry.Id == modelId, cancellationToken);
        model.UsedCount += 1;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkUnusedAsync(
        Guid? makeId,
        Guid? modelId,
        CancellationToken cancellationToken)
    {
        if (makeId is null || modelId is null)
        {
            return;
        }

        var make = await dbContext.VehicleMakes.SingleOrDefaultAsync(
            entry => entry.Id == makeId.Value, cancellationToken);
        var model = await dbContext.VehicleModels.SingleOrDefaultAsync(
            entry => entry.Id == modelId.Value, cancellationToken);

        if (make is not null)
        {
            make.UsedCount = Math.Max(0, make.UsedCount - 1);
        }

        if (model is not null)
        {
            model.UsedCount = Math.Max(0, model.UsedCount - 1);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VehicleMakeResponse>> GetMakesAsync(
        int skip,
        int take,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = dbContext.VehicleMakes.AsNoTracking().AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(make => make.IsActive);
        }

        return await query
            .OrderBy(make => make.Name)
            .Skip(skip)
            .Take(take)
            .Select(make => new VehicleMakeResponse(
                make.Id,
                make.Name,
                make.Source,
                make.UsedCount,
                make.IsActive))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountMakesAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = dbContext.VehicleMakes.AsNoTracking().AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(make => make.IsActive);
        }

        return query.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<VehicleModelResponse>> GetModelsAsync(
        Guid? makeId,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var query = dbContext.VehicleModels.AsNoTracking().AsQueryable();

        if (makeId.HasValue)
        {
            query = query.Where(model => model.MakeId == makeId.Value);
        }

        if (!includeInactive)
        {
            query = query.Where(model => model.IsActive);
        }

        return await query
            .OrderBy(model => model.Make.Name)
            .ThenBy(model => model.Name)
            .Select(model => new VehicleModelResponse(
                model.Id,
                model.MakeId,
                model.Make.Name,
                model.Name,
                model.Source,
                model.UsedCount,
                model.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<VehicleMake?> GetMakeByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleMakes.FirstOrDefaultAsync(make => make.Id == id, cancellationToken);

    public async Task<VehicleModel?> GetModelByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await dbContext.VehicleModels.FirstOrDefaultAsync(model => model.Id == id, cancellationToken);

    public async Task ReassignVehiclesAsync(
        Guid sourceId,
        Guid targetId,
        VehicleReferenceTable table,
        CancellationToken cancellationToken)
    {
        if (table == VehicleReferenceTable.Make)
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "UPDATE vehicles SET make_id = {0} WHERE make_id = {1}",
                new object?[] { targetId, sourceId },
                cancellationToken);
        }
        else
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "UPDATE vehicles SET model_id = {0} WHERE model_id = {1}",
                new object?[] { targetId, sourceId },
                cancellationToken);
        }
    }

    public async Task MoveModelToMakeAsync(
        Guid modelId,
        Guid targetMakeId,
        CancellationToken cancellationToken) =>
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE vehicle_models SET make_id = {0} WHERE id = {1}",
            new object?[] { targetMakeId, modelId },
            cancellationToken);

    public async Task RefreshUsageCountsAsync(
        Guid makeId,
        CancellationToken cancellationToken)
    {
        var makeCount = await dbContext.Vehicles.AsNoTracking()
            .CountAsync(vehicle => vehicle.MakeId == makeId, cancellationToken);

        var make = await dbContext.VehicleMakes.SingleAsync(entry => entry.Id == makeId, cancellationToken);
        make.UsedCount = makeCount;

        var modelIds = await dbContext.VehicleModels.AsNoTracking()
            .Where(model => model.MakeId == makeId)
            .Select(model => model.Id)
            .ToListAsync(cancellationToken);

        foreach (var modelId in modelIds)
        {
            var count = await dbContext.Vehicles.AsNoTracking()
                .CountAsync(vehicle => vehicle.ModelId == modelId, cancellationToken);
            var model = await dbContext.VehicleModels.SingleAsync(
                entry => entry.Id == modelId, cancellationToken);
            model.UsedCount = count;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(
        Guid id,
        VehicleReferenceTable table,
        CancellationToken cancellationToken)
    {
        if (table == VehicleReferenceTable.Make)
        {
            var make = await dbContext.VehicleMakes.SingleAsync(entry => entry.Id == id, cancellationToken);
            make.IsActive = false;
        }
        else
        {
            var model = await dbContext.VehicleModels.SingleAsync(entry => entry.Id == id, cancellationToken);
            model.IsActive = false;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
