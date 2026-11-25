using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class VehicleLocationEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task ChangeLocation_AsMechanic_WritesSpotAndHistory()
    {
        await factory.ResetDataAsync();
        var mechanic = await SeedUserAsync(
            "clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
        var vehicle = await SeedVehicleAsync();
        var siteId = await SeedSiteAsync();

        var response = await SendAsync(
            mechanic,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/location",
            new { siteId, zone = ParkingZone.Workshop, aisle = "B", row = 3, position = 12 });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var updated = await JsonResponse.ReadAsync(response);
        updated.RootElement.GetProperty("siteId").GetGuid().Should().Be(siteId);
        updated.RootElement.GetProperty("zone").GetString().Should().Be("Workshop");
        updated.RootElement.GetProperty("aisle").GetString().Should().Be("B");
        updated.RootElement.GetProperty("row").GetInt32().Should().Be(3);
        updated.RootElement.GetProperty("position").GetInt32().Should().Be(12);
        updated.RootElement.GetProperty("callNumber").GetString().Should().Be("MTL-WS-B03-12");
        updated.RootElement.GetProperty("locatedAt").ValueKind
            .Should().Be(System.Text.Json.JsonValueKind.String);

        var history = await GetJsonAsync(
            $"/api/v1/vehicles/{vehicle.Id}/location-history", mechanic);
        history.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
        var entry = history.RootElement.GetProperty("items")[0];
        entry.GetProperty("newZone").GetString().Should().Be("Workshop");
        entry.GetProperty("newCallNumber").GetString().Should().Be("MTL-WS-B03-12");
        entry.GetProperty("previousZone").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
    }

    [PostgresFact]
    public async Task ChangeLocation_OccupiedSpot_Conflicts()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var first = await SeedVehicleAsync(make: "Honda", model: "Civic");
        var second = await SeedVehicleAsync(make: "Toyota", model: "Corolla");
        var siteId = await SeedSiteAsync();

        var park = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{first.Id}/location",
            new { siteId, zone = ParkingZone.BackLot, aisle = "A", row = 1, position = 1 });
        park.StatusCode.Should().Be(HttpStatusCode.OK);

        // Same spot, other vehicle: the filtered unique index plus the service check.
        var conflict = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{second.Id}/location",
            new { siteId, zone = ParkingZone.BackLot, aisle = "A", row = 1, position = 1 });

        conflict.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await JsonResponse.ReadAsync(conflict);
        body.RootElement.GetProperty("code").GetString().Should().Be("vehicle.location_conflict");

        // Another zone is free: the rule is per spot, not per vehicle.
        var moved = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{second.Id}/location",
            new { siteId, zone = ParkingZone.Wash, aisle = "A", row = 1, position = 1 });
        moved.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [PostgresFact]
    public async Task ChangeLocation_SameVehicleCanMoveAgain()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var siteId = await SeedSiteAsync();

        var first = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/location",
            new { siteId, zone = ParkingZone.Showroom, aisle = "C", row = 2, position = 5 });
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/location",
            new { siteId, zone = ParkingZone.Delivery, aisle = "D", row = 4, position = 8 });
        second.StatusCode.Should().Be(HttpStatusCode.OK);

        var history = await GetJsonAsync(
            $"/api/v1/vehicles/{vehicle.Id}/location-history", director);
        history.RootElement.GetProperty("totalCount").GetInt32().Should().Be(2);
        var newest = history.RootElement.GetProperty("items")[0];
        newest.GetProperty("newCallNumber").GetString().Should().Be("MTL-DL-D04-08");
        newest.GetProperty("previousCallNumber").GetString().Should().Be("MTL-SH-C02-05");
    }

    [Theory]
    [InlineData("{\"siteId\":\"__SITE__\",\"zone\":\"Showroom\",\"aisle\":\"B\"}")]
    [InlineData("{\"siteId\":\"__SITE__\",\"zone\":\"Showroom\",\"row\":3}")]
    [InlineData("{\"siteId\":\"__SITE__\",\"zone\":\"Showshop\",\"aisle\":\"B\",\"row\":3,\"position\":12}")]
    public async Task ChangeLocation_PartialSpotOrUnknownZone_IsBadRequest(string payloadTemplate)
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var siteId = await SeedSiteAsync();

        var payload = payloadTemplate.Replace("__SITE__", siteId.ToString());
        var response = await SendRawAsync(director, HttpMethod.Put, $"/api/v1/vehicles/{vehicle.Id}/location", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Search_FiltersBySiteAndZone()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var workshop = await SeedVehicleAsync(make: "Honda", model: "Civic");
        var showroom = await SeedVehicleAsync(make: "Toyota", model: "Corolla");
        var siteId = await SeedSiteAsync();

        await ParkAsync(director, workshop.Id, siteId, ParkingZone.Workshop);
        await ParkAsync(director, showroom.Id, siteId, ParkingZone.Showroom);

        var byZone = await GetJsonAsync($"/api/v1/vehicles?siteId={siteId}&zone=Workshop", director);
        byZone.RootElement.GetProperty("totalCount").GetInt32().Should().Be(1);
        byZone.RootElement.GetProperty("items")[0].GetProperty("zone").GetString()
            .Should().Be("Workshop");

        var groupable = await GetJsonAsync($"/api/v1/vehicles?siteId={siteId}", director);
        groupable.RootElement.GetProperty("totalCount").GetInt32().Should().Be(2);
        groupable.RootElement.GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("zone").GetString())
            .Should().ContainInOrder("Workshop", "Showroom");
    }

    [PostgresFact]
    public async Task Scan_ByCallNumber_FindsTheVehicle()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicle = await SeedVehicleAsync();
        var siteId = await SeedSiteAsync();

        var parked = await SendAsync(
            director,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/location",
            new { siteId, zone = ParkingZone.FrontLot, aisle = "A", row = 2, position = 7 });
        parked.StatusCode.Should().Be(HttpStatusCode.OK);

        // The QR label prints the call number next to the code: manual scan accepts it.
        var scanned = await GetJsonAsync("/api/v1/vehicles/by-qr/MTL-FL-A02-07", director);
        scanned.RootElement.GetProperty("id").GetGuid().Should().Be(vehicle.Id);
    }

    [PostgresFact]
    public async Task Sites_ReadEndpoint_ListsTheDealerships()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        await SeedSiteAsync();
        await SeedSiteAsync(code: "QUE", name: "Québec - Nord");

        var sites = await GetJsonAsync("/api/v1/sites", director);

        sites.RootElement.GetArrayLength().Should().Be(2);
        sites.RootElement.EnumerateArray()
            .Select(site => site.GetProperty("name").GetString())
            .Should().Contain("Québec - Nord");
    }

    [PostgresFact]
    public async Task ChangeLocation_WithoutIdentity_IsUnauthorized()
    {
        await factory.ResetDataAsync();
        var vehicle = await SeedVehicleAsync();

        var response = await client.SendAsync(new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicle.Id}/location")
            .WithJson(new { zone = ParkingZone.Showroom }));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// The migration seeds a default MTL dealership; the helper reuses it when it
    /// already exists so tests never collide on the unique code index.
    /// </summary>
    private async Task<Guid> SeedSiteAsync(string code = "MTL", string name = "Montréal - Principal")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<
            Phineas.Infrastructure.Persistence.PhineasDbContext>();

        var existing = await dbContext.Sites.FirstOrDefaultAsync(entry => entry.Code == code);
        if (existing is not null)
        {
            return existing.Id;
        }

        var site = new Site
        {
            Code = code,
            Name = name,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Add(site);
        await dbContext.SaveChangesAsync();

        return site.Id;
    }

    private async Task ParkAsync(AppUser actor, Guid vehicleId, Guid siteId, ParkingZone zone) =>
        (await SendAsync(
            actor,
            HttpMethod.Put,
            $"/api/v1/vehicles/{vehicleId}/location",
            new { siteId, zone, aisle = "A", row = 1, position = 1 })).StatusCode
            .Should().Be(HttpStatusCode.OK);

    private async Task<AppUser> SeedDirectorAsync() =>
        await factory.SeedUserAsync(
            "clerk_director", "director@test.local", UserRoleNames.Director);

    private async Task<AppUser> SeedUserAsync(string clerkId, string email, string role) =>
        await factory.SeedUserAsync(clerkId, email, role);

    private async Task<Vehicle> SeedVehicleAsync(
        string make = "Toyota",
        string model = "Corolla")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<
            Phineas.Application.Vehicles.Interfaces.IVehicleRepository>();

        var vehicle = new Vehicle
        {
            Make = make,
            Model = model,
            Year = 2024,
            Mileage = 1_000,
            Status = VehicleStatus.InInspection,
            QrCode = Guid.NewGuid().ToString("N"),
            SiteId = await DefaultSiteIdAsync()
        };

        await repository.AddAsync(vehicle, CancellationToken.None);

        return vehicle;
    }

    private Task<Guid> DefaultSiteIdAsync() => SeedSiteAsync();

    private async Task<HttpResponseMessage> SendAsync(
        AppUser user,
        HttpMethod method,
        string url,
        object payload)
    {
        var request = new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName)
            .WithJson(payload);

        return await client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        AppUser user,
        HttpMethod method,
        string url,
        string jsonPayload)
    {
        var request = new HttpRequestMessage(method, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName);
        request.Content = new StringContent(jsonPayload, System.Text.Encoding.UTF8, "application/json");

        return await client.SendAsync(request);
    }

    private async Task<System.Text.Json.JsonDocument> GetJsonAsync(string url, AppUser user)
    {
        var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Get, url)
            .AsUser(user.ClerkUserId, user.Email, user.DisplayName));
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return await JsonResponse.ReadAsync(response);
    }
}
