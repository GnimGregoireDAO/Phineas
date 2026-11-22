using Phineas.Application.Dashboard.DTOs;
using Phineas.Domain.Enums;

namespace Phineas.Application.Dashboard.Interfaces;

public interface IDashboardReadRepository
{
    Task<IReadOnlyList<StatusCount>> CountVehiclesByStatusAsync(
        IReadOnlyCollection<VehicleStatus> visibleStatuses,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecentStatusChange>> GetRecentChangesAsync(
        IReadOnlyCollection<VehicleStatus> visibleStatuses,
        int take,
        CancellationToken cancellationToken);
}
