using Microsoft.EntityFrameworkCore;
using Phineas.Application.Dashboard.DTOs;
using Phineas.Application.Dashboard.Interfaces;
using Phineas.Domain.Enums;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class DashboardReadRepository(PhineasDbContext dbContext) : IDashboardReadRepository
{
    public async Task<IReadOnlyList<StatusCount>> CountVehiclesByStatusAsync(
        IReadOnlyCollection<VehicleStatus> visibleStatuses,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle => visibleStatuses.Contains(vehicle.Status))
            .GroupBy(vehicle => vehicle.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return rows.Select(row => new StatusCount(row.Status, row.Count)).ToArray();
    }

    public async Task<IReadOnlyList<RecentStatusChange>> GetRecentChangesAsync(
        IReadOnlyCollection<VehicleStatus> visibleStatuses,
        int take,
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.VehicleStatusHistory
            .AsNoTracking()
            .Where(history => visibleStatuses.Contains(history.NewStatus))
            .OrderByDescending(history => history.ChangedAt)
            .ThenBy(history => history.Id)
            .Take(take)
            .Select(history => new
            {
                history.VehicleId,
                history.Vehicle.Year,
                history.Vehicle.Make,
                history.Vehicle.Model,
                history.PreviousStatus,
                history.NewStatus,
                history.ChangedAt,
                history.ChangedByUser.DisplayName,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new RecentStatusChange(
                row.VehicleId,
                $"{row.Year} {row.Make} {row.Model}",
                row.PreviousStatus,
                row.NewStatus,
                new DateTimeOffset(DateTime.SpecifyKind(row.ChangedAt, DateTimeKind.Utc)),
                row.DisplayName))
            .ToArray();
    }
}
