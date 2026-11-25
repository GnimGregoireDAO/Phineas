using System.Net;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class AnnouncementsEndpointsTests(PhineasApiFactory factory)
{
    private const string AnnouncementsUrl = "/api/v1/announcements";

    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task List_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(Request(HttpMethod.Get, AnnouncementsUrl, mechanic));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Create_ForUnknownVehicle_Returns404()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();

        var response = await client.SendAsync(Request(HttpMethod.Post, AnnouncementsUrl, advisor)
            .WithJson(new { vehicleId = Guid.NewGuid(), title = "Titre", description = "Texte" }));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [PostgresFact]
    public async Task DraftLifecycle_FollowsLegalTransitionsOnly()
    {
        await factory.ResetDataAsync();
        var advisor = await SeedAdvisorAsync();
        var vehicleId = await SeedVehicleAsync();

        var created = await client.SendAsync(Request(HttpMethod.Post, AnnouncementsUrl, advisor)
            .WithJson(new { vehicleId, title = "Honda Civic 2022", description = "Brouillon généré puis relu." }));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var createdBody = await JsonResponse.ReadAsync(created);
        createdBody.RootElement.GetProperty("status").GetString().Should().Be("Draft");
        createdBody.RootElement.GetProperty("createdByUserId").GetGuid().Should().Be(advisor.Id);
        var id = createdBody.RootElement.GetProperty("id").GetGuid();
        var url = $"{AnnouncementsUrl}/{id}";

        var edited = await client.SendAsync(Request(HttpMethod.Put, url, advisor)
            .WithJson(new { title = "Honda Civic 2022 — une seule propriétaire", description = "Texte corrigé." }));
        edited.StatusCode.Should().Be(HttpStatusCode.OK);

        var notReviewed = await client.SendAsync(Request(HttpMethod.Post, $"{url}/publish", advisor)
            .WithJson(new { reviewed = false }));
        notReviewed.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var published = await client.SendAsync(Request(HttpMethod.Post, $"{url}/publish", advisor)
            .WithJson(new { reviewed = true }));
        published.StatusCode.Should().Be(HttpStatusCode.OK);
        var publishedBody = await JsonResponse.ReadAsync(published);
        publishedBody.RootElement.GetProperty("status").GetString().Should().Be("Published");
        publishedBody.RootElement.GetProperty("title").GetString().Should().Be("Honda Civic 2022 — une seule propriétaire");

        var editAfterPublish = await client.SendAsync(Request(HttpMethod.Put, url, advisor)
            .WithJson(new { title = "Trop tard", description = "Texte." }));
        editAfterPublish.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var archived = await client.SendAsync(Request(HttpMethod.Post, $"{url}/archive", advisor));
        archived.StatusCode.Should().Be(HttpStatusCode.OK);

        var republish = await client.SendAsync(Request(HttpMethod.Post, $"{url}/publish", advisor)
            .WithJson(new { reviewed = true }));
        republish.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, AppUser user) =>
        new HttpRequestMessage(method, url).AsUser(user.ClerkUserId, user.Email);

    private Task<AppUser> SeedAdvisorAsync() =>
        factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var db = factory.CreateDbContext();
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 18500,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N")
        };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return vehicle.Id;
    }
}