using Phineas.Application.Clients.DTOs;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;

namespace Phineas.Application.Clients.Interfaces;

public interface IClientRepository
{
    Task<Client?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<Client>> SearchAsync(ClientSearchCriteria criteria, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, Guid? excludeClientId, CancellationToken cancellationToken);

    Task AddAsync(Client client, CancellationToken cancellationToken);

    Task UpdateAsync(Client client, CancellationToken cancellationToken);
}