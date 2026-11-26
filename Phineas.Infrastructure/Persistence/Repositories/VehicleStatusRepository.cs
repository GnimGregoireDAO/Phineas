using Microsoft.EntityFrameworkCore;
using Phineas.Application.Common.Models;
using Phineas.Application.Vehicles.DTOs;
using Phineas.Application.Vehicles.Exceptions;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class VehicleStatusRepository(PhineasDbContext dbContext) : IVehicleStatusRepository
{
    public async Task ChangeStatusAsync(
        Vehicle vehicle,
        VehicleStatus newStatus,
        Guid actorUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var previousStatus = vehicle.Status;
        var changedAt = DateTimeOffset.UtcNow;

        vehicle.Status = newStatus;

        dbContext.VehicleStatusHistory.Add(new VehicleStatusHistory
        {
            VehicleId = vehicle.Id,
            ChangedByUserId = actorUserId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedAt = changedAt.UtcDateTime,
            Note = note
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new VehicleConcurrencyException(
                "The vehicle was modified by another user while its status was being changed.");
        }
    }

    public async Task<PagedResult<VehicleStatusHistoryEntry>> GetHistoryAsync(
        Guid vehicleId,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var normalized = page.Normalize();

        var query = dbContext.VehicleStatusHistory
            .AsNoTracking()
            .Where(history => history.VehicleId == vehicleId)
            .OrderByDescending(history => history.ChangedAt)
            .ThenBy(history => history.Id);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(normalized.Skip)
            .Take(normalized.PageSize)
            .Select(history => new VehicleStatusHistoryEntry(
                history.Id,
                history.VehicleId,
                history.PreviousStatus,
                history.NewStatus,
                history.ChangedByUserId,
                history.ChangedByUser.DisplayName,
                history.ChangedAt,
                history.Note))
            .ToListAsync(cancellationToken);

        return new PagedResult<VehicleStatusHistoryEntry>(
            items,
            normalized.Page,
            normalized.PageSize,
            totalCount);
    }
}
