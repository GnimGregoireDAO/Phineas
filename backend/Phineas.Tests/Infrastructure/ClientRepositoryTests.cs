using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class ClientRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task AddAsync_NullPhone_IsPersisted()
    {
        await ClearClientsAsync();
        var client = NewClient("Client Sans Telephone", "sans.telephone@example.com");
        await AddAsync(client);

        await using var context = fixture.CreateContext();
        var loaded = await new ClientRepository(context).GetByIdAsync(client.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Phone.Should().BeNull();
    }

    [PostgresFact]
    public async Task AddAsync_DuplicateEmail_ThrowsDuplicateClientEmailException()
    {
        await ClearClientsAsync();
        await AddAsync(NewClient("Client Un", "doublon@example.com"));

        var act = () => AddAsync(NewClient("Client Deux", "doublon@example.com"));

        await act.Should().ThrowAsync<DuplicateClientEmailException>();
    }

    [PostgresFact]
    public async Task SearchAsync_FiltersByNameOrEmail_WithStablePaging()
    {
        await ClearClientsAsync();
        await AddAsync(NewClient("Client Gamma", "gamma@example.com"));
        await AddAsync(NewClient("Client Alpha", "alpha@example.com"));
        await AddAsync(NewClient("Client Beta", "beta@example.com"));
        await AddAsync(NewClient("Autre Personne", "autre@example.org"));

        await using var context = fixture.CreateContext();
        var repository = new ClientRepository(context);

        var firstPage = await repository.SearchAsync(
            new ClientSearchCriteria("client", new PageRequest(1, 2)),
            CancellationToken.None);
        var secondPage = await repository.SearchAsync(
            new ClientSearchCriteria("client", new PageRequest(2, 2)),
            CancellationToken.None);
        var byEmail = await repository.SearchAsync(
            new ClientSearchCriteria("example.org", new PageRequest()),
            CancellationToken.None);

        firstPage.TotalCount.Should().Be(3);
        firstPage.Items.Select(client => client.Name).Should().Equal("Client Alpha", "Client Beta");
        secondPage.Items.Select(client => client.Name).Should().Equal("Client Gamma");
        byEmail.Items.Should().ContainSingle().Which.Name.Should().Be("Autre Personne");
    }

    private async Task AddAsync(Client client)
    {
        await using var context = fixture.CreateContext();
        await new ClientRepository(context).AddAsync(client, CancellationToken.None);
    }

    private async Task ClearClientsAsync()
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlRawAsync("TRUNCATE clients CASCADE;");
    }

    private static Client NewClient(string name, string email) => new() { Name = name, Email = email };
}