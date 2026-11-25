using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;

namespace Phineas.Infrastructure.Persistence.Repositories;

internal sealed class ClientRepository(PhineasDbContext dbContext) : IClientRepository
{
    private const string LikeEscape = "\\";
    private const string EmailIndexName = "ix_clients_email";

    public Task<Client?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Clients.SingleOrDefaultAsync(client => client.Id == id, cancellationToken);

    public async Task<PagedResult<Client>> SearchAsync(
        ClientSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var page = criteria.Page.Normalize();
        var query = dbContext.Clients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var pattern = $"%{EscapeLikePattern(criteria.Search.Trim())}%";
            query = query.Where(client =>
                EF.Functions.ILike(client.Name, pattern, LikeEscape)
                || EF.Functions.ILike(client.Email, pattern, LikeEscape));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(client => client.Name)
            .ThenBy(client => client.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Client>(items, page.Page, page.PageSize, totalCount);
    }

    public Task<bool> EmailExistsAsync(string email, Guid? excludeClientId, CancellationToken cancellationToken) =>
        dbContext.Clients
            .AsNoTracking()
            .AnyAsync(
                client => client.Email == email
                    && (!excludeClientId.HasValue || client.Id != excludeClientId.Value),
                cancellationToken);

    public async Task AddAsync(Client client, CancellationToken cancellationToken)
    {
        dbContext.Clients.Add(client);
        await SaveAsync(cancellationToken);
    }

    public async Task UpdateAsync(Client client, CancellationToken cancellationToken)
    {
        if (dbContext.Entry(client).State == EntityState.Detached)
        {
            dbContext.Clients.Update(client);
        }

        await SaveAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: EmailIndexName
        })
        {
            throw new DuplicateClientEmailException();
        }
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
}