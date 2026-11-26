using System.Net;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class ClientsEndpointsTests(PhineasApiFactory factory)
{
    private const string ClientsUrl = "/api/v1/clients";

    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task Create_AsDirector_Returns201WithNormalisedEmail()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, director)
            .WithJson(new
            {
                name = "Client Exemple",
                email = "  Client.Exemple@Example.COM ",
                phone = "514 555-0000",
                address = "1 rue Exemple"
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var created = await JsonResponse.ReadAsync(response);
        created.RootElement.GetProperty("id").GetGuid().Should().NotBeEmpty();
        created.RootElement.GetProperty("email").GetString().Should().Be("client.exemple@example.com");
        created.RootElement.GetProperty("phone").GetString().Should().Be("514 555-0000");
    }

    [PostgresFact]
    public async Task Create_AsSalesAdvisor_Returns201()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();

        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, advisor)
            .WithJson(new { name = "Client Conseiller", email = "conseiller.client@example.com" }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [PostgresFact]
    public async Task Create_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await SeedMechanicAsync();

        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, mechanic)
            .WithJson(new { name = "Client Interdit", email = "interdit@example.com" }));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Search_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await SeedMechanicAsync();

        var response = await client.SendAsync(Request(HttpMethod.Get, ClientsUrl, mechanic));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Search_WithoutAuthentication_Returns401()
    {
        await factory.ResetDataAsync();

        var response = await client.GetAsync(ClientsUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Create_DuplicateEmail_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await CreateClientAsync(director, "Client Un", "doublon@example.com");

        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, director)
            .WithJson(new { name = "Client Deux", email = "DOUBLON@example.com" }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [PostgresFact]
    public async Task Create_InvalidPhone_Returns400WithPhoneError()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, director)
            .WithJson(new { name = "Client Test", email = "client.test@example.com", phone = "514-ABC-0000" }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await JsonResponse.ReadAsync(response);
        problem.RootElement.GetProperty("errors").TryGetProperty("phone", out _).Should().BeTrue();
    }

    [PostgresFact]
    public async Task Search_AsSalesAdvisor_ReturnsSummariesWithoutPhoneOrAddress()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        await CreateClientAsync(advisor, "Client Alpha", "alpha@example.com", "514 555-0001", "1 rue Alpha");
        await CreateClientAsync(advisor, "Autre Personne", "autre@example.org");

        var response = await client.SendAsync(
            Request(HttpMethod.Get, $"{ClientsUrl}?search=alpha&page=1&pageSize=20", advisor));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await JsonResponse.ReadAsync(response);
        page.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);

        var item = page.RootElement.GetProperty("items")[0];
        item.GetProperty("name").GetString().Should().Be("Client Alpha");
        item.TryGetProperty("phone", out _).Should().BeFalse();
        item.TryGetProperty("address", out _).Should().BeFalse();
    }

    [PostgresFact]
    public async Task Get_UnknownClient_Returns404()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(
            Request(HttpMethod.Get, $"{ClientsUrl}/{Guid.NewGuid()}", director));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task Update_AsSalesAdvisor_Returns200AndClearsOptionalFields()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        var clientId = await CreateClientAsync(advisor, "Client Avant", "avant@example.com", "514 555-0002", "2 rue Avant");

        var response = await client.SendAsync(Request(HttpMethod.Put, $"{ClientsUrl}/{clientId}", advisor)
            .WithJson(new { name = "Client Apres", email = "avant@example.com", phone = (string?)null, address = "   " }));

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await JsonResponse.ReadAsync(response);
        updated.RootElement.GetProperty("name").GetString().Should().Be("Client Apres");
        updated.RootElement.GetProperty("phone").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        updated.RootElement.GetProperty("address").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, AppUser user) =>
        new HttpRequestMessage(method, url).AsUser(user.ClerkUserId, user.Email);

    private async Task<Guid> CreateClientAsync(
        AppUser user,
        string name,
        string email,
        string? phone = null,
        string? address = null)
    {
        var response = await client.SendAsync(Request(HttpMethod.Post, ClientsUrl, user)
            .WithJson(new { name, email, phone, address }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await JsonResponse.ReadAsync(response);
        return created.RootElement.GetProperty("id").GetGuid();
    }

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);

    private Task<AppUser> SeedAdvisorAsync() =>
        factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);

    private Task<AppUser> SeedMechanicAsync() =>
        factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
}