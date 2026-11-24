using Phineas.Application.Clients.DTOs;
using Phineas.Application.Common.Models;

namespace Phineas.Application.Clients.Interfaces;

public interface IClientService
{
    Task<PagedResult<ClientSummaryResponse>> SearchAsync(
        ClientSearchCriteria criteria,
        CancellationToken cancellationToken);

    Task<ClientResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<ClientResponse> CreateAsync(SaveClientRequest request, CancellationToken cancellationToken);

    Task<ClientResponse> UpdateAsync(Guid id, SaveClientRequest request, CancellationToken cancellationToken);
}