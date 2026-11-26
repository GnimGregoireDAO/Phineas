using FluentValidation;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Common.Models;
using Phineas.Application.Common.Validation;
using Phineas.Domain.Entities;

namespace Phineas.Application.Clients.Services;

public sealed class ClientService(
    IClientRepository repository,
    IValidator<SaveClientRequest> validator) : IClientService
{
    public async Task<PagedResult<ClientSummaryResponse>> SearchAsync(
        ClientSearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        var result = await repository.SearchAsync(criteria, cancellationToken);

        return result.Map(ToSummary);
    }

    public async Task<ClientResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var client = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new ClientNotFoundException();

        return ToResponse(client);
    }

    public async Task<ClientResponse> CreateAsync(SaveClientRequest request, CancellationToken cancellationToken)
    {
        var normalized = Normalize(request);
        await validator.ValidateOrThrowAsync(normalized, cancellationToken);

        if (await repository.EmailExistsAsync(normalized.Email, null, cancellationToken))
        {
            throw new DuplicateClientEmailException();
        }

        var client = new Client
        {
            Name = normalized.Name,
            Email = normalized.Email,
            Phone = normalized.Phone,
            Address = normalized.Address
        };

        await repository.AddAsync(client, cancellationToken);

        return ToResponse(client);
    }

    public async Task<ClientResponse> UpdateAsync(
        Guid id,
        SaveClientRequest request,
        CancellationToken cancellationToken)
    {
        var normalized = Normalize(request);
        await validator.ValidateOrThrowAsync(normalized, cancellationToken);

        var client = await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new ClientNotFoundException();

        if (await repository.EmailExistsAsync(normalized.Email, id, cancellationToken))
        {
            throw new DuplicateClientEmailException();
        }

        client.Name = normalized.Name;
        client.Email = normalized.Email;
        client.Phone = normalized.Phone;
        client.Address = normalized.Address;

        await repository.UpdateAsync(client, cancellationToken);

        return ToResponse(client);
    }

    private static SaveClientRequest Normalize(SaveClientRequest request) =>
        new(
            request.Name?.Trim() ?? string.Empty,
            request.Email?.Trim().ToLowerInvariant() ?? string.Empty,
            BlankToNull(request.Phone),
            BlankToNull(request.Address));

    private static string? BlankToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ClientResponse ToResponse(Client client) =>
        new(client.Id, client.Name, client.Email, client.Phone, client.Address);

    private static ClientSummaryResponse ToSummary(Client client) =>
        new(client.Id, client.Name, client.Email);
}