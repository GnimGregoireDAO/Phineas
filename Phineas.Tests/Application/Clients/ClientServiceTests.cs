using FluentAssertions;
using Moq;
using Phineas.Application.Clients.DTOs;
using Phineas.Application.Clients.Exceptions;
using Phineas.Application.Clients.Interfaces;
using Phineas.Application.Clients.Services;
using Phineas.Application.Clients.Validators;
using Phineas.Application.Common.Exceptions;
using Phineas.Application.Common.Models;
using Phineas.Domain.Entities;

namespace Phineas.Tests.Application.Clients;

public sealed class ClientServiceTests
{
    private readonly Mock<IClientRepository> repository = new();
    private readonly ClientService service;

    public ClientServiceTests()
    {
        service = new ClientService(repository.Object, new SaveClientRequestValidator());
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_NormalisesEmailAndBlankFields()
    {
        Client? saved = null;
        repository
            .Setup(r => r.EmailExistsAsync("client.test@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        repository
            .Setup(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()))
            .Callback<Client, CancellationToken>((client, _) => saved = client)
            .Returns(Task.CompletedTask);

        var response = await service.CreateAsync(
            new SaveClientRequest("  Client Test ", "  Client.Test@Example.COM ", "   ", null),
            CancellationToken.None);

        saved.Should().NotBeNull();
        saved!.Email.Should().Be("client.test@example.com");
        saved.Name.Should().Be("Client Test");
        saved.Phone.Should().BeNull();
        response.Email.Should().Be("client.test@example.com");
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ThrowsAndDoesNotSave()
    {
        repository
            .Setup(r => r.EmailExistsAsync("client.test@example.com", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => service.CreateAsync(
            new SaveClientRequest("Client Test", "client.test@example.com", null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<DuplicateClientEmailException>();
        repository.Verify(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_InvalidPhone_ThrowsValidationError()
    {
        var act = () => service.CreateAsync(
            new SaveClientRequest("Client Test", "client.test@example.com", "514-ABC-0000", null),
            CancellationToken.None);

        var exception = (await act.Should().ThrowAsync<RequestValidationException>()).Which;
        exception.Errors.Should().ContainKey("phone");
        repository.Verify(r => r.AddAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ThrowsNotFound()
    {
        repository
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Client?)null);

        var act = () => service.UpdateAsync(
            Guid.NewGuid(),
            new SaveClientRequest("Client Test", "client.test@example.com", null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<ClientNotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_EmailOwnedByAnotherClient_ThrowsConflict()
    {
        var client = new Client { Name = "Client Test", Email = "client.test@example.com" };
        repository
            .Setup(r => r.GetByIdAsync(client.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);
        repository
            .Setup(r => r.EmailExistsAsync("autre.client@example.com", client.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => service.UpdateAsync(
            client.Id,
            new SaveClientRequest("Client Test", "autre.client@example.com", null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<DuplicateClientEmailException>();
        repository.Verify(r => r.UpdateAsync(It.IsAny<Client>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SearchAsync_ReturnsSummariesWithoutPhoneOrAddress()
    {
        var client = new Client
        {
            Name = "Client Test",
            Email = "client.test@example.com",
            Phone = "514 555-0000",
            Address = "1 rue Exemple"
        };
        repository
            .Setup(r => r.SearchAsync(It.IsAny<ClientSearchCriteria>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<Client>([client], 1, 20, 1));

        var result = await service.SearchAsync(
            new ClientSearchCriteria(null, new PageRequest()),
            CancellationToken.None);

        result.Items.Should().ContainSingle()
            .Which.Should().Be(new ClientSummaryResponse(client.Id, "Client Test", "client.test@example.com"));
    }
}