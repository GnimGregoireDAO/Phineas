using Phineas.Application.Dashboard.DTOs;
using Phineas.Application.Dashboard.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Enums;

namespace Phineas.Application.Dashboard.Services;

internal sealed class DashboardService(IDashboardReadRepository repository) : IDashboardService
{
    private const int RecentChangesCount = 10;

    private static readonly VehicleStatus[] AllStatuses = Enum.GetValues<VehicleStatus>();

    // To confirm with the team: a mechanic only sees vehicles being prepared.
    private static readonly VehicleStatus[] MechanicStatuses = [VehicleStatus.InInspection, VehicleStatus.Cleaning];

    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var visibleStatuses = ResolveVisibleStatuses(roles);

        // Sequential on purpose: a DbContext does not support parallel queries.
        var counts = await repository.CountVehiclesByStatusAsync(visibleStatuses, cancellationToken);
        var recentChanges = await repository.GetRecentChangesAsync(
            visibleStatuses,
            RecentChangesCount,
            cancellationToken);

        var vehiclesByStatus = visibleStatuses
            .Select(status => new StatusCount(status, counts.Where(count => count.Status == status).Sum(count => count.Count)))
            .ToArray();

        return new DashboardSummaryResponse(
            vehiclesByStatus,
            vehiclesByStatus.Sum(count => count.Count),
            recentChanges);
    }

    private static VehicleStatus[] ResolveVisibleStatuses(IReadOnlyCollection<string> roles)
    {
        if (roles.Contains(UserRoleNames.Director) || roles.Contains(UserRoleNames.SalesAdvisor))
        {
            return AllStatuses;
        }

        return roles.Contains(UserRoleNames.MechanicPreparer) ? MechanicStatuses : [];
    }
}
