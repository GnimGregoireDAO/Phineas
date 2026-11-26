using Phineas.Application.Vehicles.DTOs;

namespace Phineas.Application.Vehicles.Interfaces;

public interface ISiteService
{
    Task<IReadOnlyList<SiteResponse>> GetAsync(CancellationToken cancellationToken);
}
