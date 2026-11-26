using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Application.Vehicles.Services;

/// <summary>
/// Owns the make/model reference data: free-text entry resolves onto a controlled,
/// unique vocabulary, and duplicates are merged rather than duplicated.
/// </summary>
internal sealed class VehicleReferenceService(IVehicleReferenceRepository repository)
    : IVehicleReferenceService
{
    private const int MaximumNameLength = 100;

    public async Task<ResolvedVehicleMakeModel> ResolveOrCreateAsync(
        string make,
        string model,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var canonicalMake = RequireName(make, "make");
        var canonicalModel = RequireName(model, "model");

        var makeKey = ReferenceNameRules.NormalizeKey(canonicalMake);
        var existingMake = await repository.GetMakeByKeyAsync(makeKey, cancellationToken);

        if (existingMake is null)
        {
            existingMake = new VehicleMake
            {
                Name = canonicalMake,
                NormalizedName = makeKey,
                Source = ReferenceSource.User,
                CreatedById = actorUserId,
                CreatedAt = DateTime.UtcNow
            };

            await repository.AddMakeAsync(existingMake, cancellationToken);
        }

        var modelKey = ReferenceNameRules.NormalizeKey(canonicalModel);
        var existingModel = await repository.GetModelByKeyAsync(
            existingMake.Id,
            modelKey,
            cancellationToken);

        if (existingModel is null)
        {
            existingModel = new VehicleModel
            {
                MakeId = existingMake.Id,
                Name = canonicalModel,
                NormalizedName = modelKey,
                Source = ReferenceSource.User,
                CreatedById = actorUserId,
                CreatedAt = DateTime.UtcNow
            };

            await repository.AddModelAsync(existingModel, cancellationToken);
        }

        // Keep « CX-5 » as typed once it exists; the key stays the uniqueness guard.
        canonicalMake = existingMake.Name;
        canonicalModel = existingModel.Name;

        await repository.MarkUsedAsync(existingMake.Id, existingModel.Id, cancellationToken);

        return new ResolvedVehicleMakeModel(
            existingMake.Id,
            existingModel.Id,
            canonicalMake,
            canonicalModel);
    }

    public Task MarkUnusedAsync(
        Guid? makeId,
        Guid? modelId,
        CancellationToken cancellationToken) =>
        repository.MarkUnusedAsync(makeId, modelId, cancellationToken);

    public async Task<PagedResult<VehicleMakeResponse>> GetMakesAsync(
        PageRequest page,
        bool includeInactive,
        CancellationToken cancellationToken)
    {
        var normalized = page.Normalize();

        var items = await repository.GetMakesAsync(
            normalized.Skip,
            normalized.PageSize,
            includeInactive,
            cancellationToken);
        var totalCount = await repository.CountMakesAsync(includeInactive, cancellationToken);

        return new PagedResult<VehicleMakeResponse>(
            items,
            normalized.Page,
            normalized.PageSize,
            totalCount);
    }

    public Task<IReadOnlyList<VehicleModelResponse>> GetModelsAsync(
        Guid? makeId,
        bool includeInactive,
        CancellationToken cancellationToken) =>
        repository.GetModelsAsync(makeId, includeInactive, cancellationToken);

    public async Task<VehicleMakeResponse> CreateMakeAsync(
        CreateVehicleMakeRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var name = RequireName(request.Name, "name");
        var key = ReferenceNameRules.NormalizeKey(name);

        if (await repository.GetMakeByKeyAsync(key, cancellationToken) is not null)
        {
            throw new DuplicateReferenceException(
                $"A make equivalent to « {name} » already exists.");
        }

        var make = new VehicleMake
        {
            Name = name,
            NormalizedName = key,
            Source = ReferenceSource.User,
            CreatedById = actorUserId,
            CreatedAt = DateTime.UtcNow
        };

        await repository.AddMakeAsync(make, cancellationToken);

        return new VehicleMakeResponse(
            make.Id,
            make.Name,
            make.Source,
            make.UsedCount,
            make.IsActive);
    }

    public async Task<VehicleModelResponse> CreateModelAsync(
        CreateVehicleModelRequest request,
        Guid actorUserId,
        CancellationToken cancellationToken)
    {
        var name = RequireName(request.Name, "name");

        var make = await repository.GetMakeByIdAsync(request.MakeId, cancellationToken)
            ?? throw new VehicleReferenceNotFoundException("The requested make does not exist.");

        var key = ReferenceNameRules.NormalizeKey(name);

        if (await repository.GetModelByKeyAsync(make.Id, key, cancellationToken) is not null)
        {
            throw new DuplicateReferenceException(
                $"A model equivalent to « {name} » already exists for {make.Name}.");
        }

        var model = new VehicleModel
        {
            MakeId = make.Id,
            Name = name,
            NormalizedName = key,
            Source = ReferenceSource.User,
            CreatedById = actorUserId,
            CreatedAt = DateTime.UtcNow
        };

        await repository.AddModelAsync(model, cancellationToken);

        return new VehicleModelResponse(
            model.Id,
            model.MakeId,
            make.Name,
            model.Name,
            model.Source,
            model.UsedCount,
            model.IsActive);
    }

    public async Task MergeAsync(
        MergeVehicleReferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (request.SourceId == request.TargetId)
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    ["targetId"] = ["The source and the target must be different entries."]
                });
        }

        if (request.Kind == ReferenceKind.Make)
        {
            var source = await repository.GetMakeByIdAsync(request.SourceId, cancellationToken)
                ?? throw new VehicleReferenceNotFoundException("The source make does not exist.");
            var target = await repository.GetMakeByIdAsync(request.TargetId, cancellationToken)
                ?? throw new VehicleReferenceNotFoundException("The target make does not exist.");

            await MergeModelsIntoTargetAsync(source.Id, target.Id, cancellationToken);
            await repository.ReassignVehiclesAsync(
                source.Id,
                target.Id,
                VehicleReferenceTable.Make,
                cancellationToken);
            await repository.DeactivateAsync(
                source.Id,
                VehicleReferenceTable.Make,
                cancellationToken);
            await repository.RefreshUsageCountsAsync(target.Id, cancellationToken);

        }
        else
        {
            var source = await repository.GetModelByIdAsync(request.SourceId, cancellationToken)
                ?? throw new VehicleReferenceNotFoundException("The source model does not exist.");
            var target = await repository.GetModelByIdAsync(request.TargetId, cancellationToken)
                ?? throw new VehicleReferenceNotFoundException("The target model does not exist.");

            if (source.MakeId != target.MakeId)
            {
                throw new RequestValidationException(
                    new Dictionary<string, string[]>
                    {
                        ["targetId"] = ["Both models must belong to the same make."]
                    });
            }

            await repository.ReassignVehiclesAsync(
                source.Id,
                target.Id,
                VehicleReferenceTable.Model,
                cancellationToken);
            await repository.DeactivateAsync(
                source.Id,
                VehicleReferenceTable.Model,
                cancellationToken);
            await repository.RefreshUsageCountsAsync(target.MakeId, cancellationToken);

        }
    }

    /// <summary>
    /// When two makes merge, their models must not stay attached to a deactivated
    /// parent: each source model that has no equivalent under the target is moved.
    /// </summary>
    private async Task MergeModelsIntoTargetAsync(
        Guid sourceMakeId,
        Guid targetMakeId,
        CancellationToken cancellationToken)
    {
        var sourceModels = await repository.GetModelsAsync(
            sourceMakeId,
            includeInactive: true,
            cancellationToken);
        var targetModels = await repository.GetModelsAsync(
            targetMakeId,
            includeInactive: true,
            cancellationToken);

        foreach (var sourceModel in sourceModels)
        {
            var equivalent = targetModels.FirstOrDefault(candidate =>
                ReferenceNameRules.NormalizeKey(candidate.Name)
                == ReferenceNameRules.NormalizeKey(sourceModel.Name));

            if (equivalent is not null)
            {
                await repository.ReassignVehiclesAsync(
                    sourceModel.Id,
                    equivalent.Id,
                    VehicleReferenceTable.Model,
                    cancellationToken);
                await repository.DeactivateAsync(
                    sourceModel.Id,
                    VehicleReferenceTable.Model,
                    cancellationToken);
            }
            else
            {
                await repository.MoveModelToMakeAsync(sourceModel.Id, targetMakeId, cancellationToken);
            }
        }
    }

    private static string RequireName(string value, string field)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]> { [field] = ["A name is required."] });
        }

        var normalized = ReferenceNameRules.Normalize(trimmed);

        if (normalized.Length > MaximumNameLength)
        {
            throw new RequestValidationException(
                new Dictionary<string, string[]>
                {
                    [field] = [$"A name cannot exceed {MaximumNameLength} characters."]
                });
        }

        return normalized;
    }
}
