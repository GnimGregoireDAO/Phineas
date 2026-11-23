using Phineas.Application.Dashboard.DTOs;

namespace Phineas.Application.Dashboard.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken);
}
