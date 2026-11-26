using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Documents.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class DocumentsEndpointsTests : IDisposable
{
    private const string DocumentsUrl = "/api/v1/documents";
    private static readonly byte[] PdfBytes = "%PDF-1.7\n%Phineas test document\n"u8.ToArray();

    private readonly PhineasApiFactory factory;
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public DocumentsEndpointsTests(PhineasApiFactory factory)
    {
        this.factory = factory;
        app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IDocumentStorage, InMemoryDocumentStorage>()));
        client = app.CreateClient();
    }

    [PostgresFact]
    public async Task Upload_WithoutAuthentication_Returns401()
    {
        await factory.ResetDataAsync();
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(UploadRequest(null, PdfBytes, "application/pdf", vehicleId));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [PostgresFact]
    public async Task Upload_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await SeedMechanicAsync();
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(UploadRequest(mechanic, PdfBytes, "application/pdf", vehicleId));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task Upload_WithoutParent_Returns400()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();

        var response = await client.SendAsync(UploadRequest(director, PdfBytes, "application/pdf", null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task Upload_ContentNotMatchingDeclaredType_Returns400()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var vehicleId = await SeedVehicleAsync();

        var response = await client.SendAsync(
            UploadRequest(director, "Ceci n'est pas un PDF"u8.ToArray(), "application/pdf", vehicleId));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [PostgresFact]
    public async Task SensitiveDocument_DirectorDownloadIsAudited_AndMechanicIsDenied()
    {
        await factory.ResetDataAsync();
        var director = await SeedDirectorAsync();
        var mechanic = await SeedMechanicAsync();
        var vehicleId = await SeedVehicleAsync();

        var upload = await client.SendAsync(UploadRequest(director, PdfBytes, "application/pdf", vehicleId, isSensitive: true));
        upload.StatusCode.Should().Be(HttpStatusCode.Created);
        var documentId = (await JsonResponse.ReadAsync(upload)).RootElement.GetProperty("id").GetGuid();

        var download = await client.SendAsync(Request(HttpMethod.Get, $"{DocumentsUrl}/{documentId}/content", director));
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        (await download.Content.ReadAsByteArrayAsync()).Should().Equal(PdfBytes);
        download.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        download.Headers.GetValues("X-Content-Type-Options").Should().ContainSingle("nosniff");

        var denied = await client.SendAsync(Request(HttpMethod.Get, $"{DocumentsUrl}/{documentId}/content", mechanic));
        denied.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var mechanicList = await client.SendAsync(Request(HttpMethod.Get, $"{DocumentsUrl}?vehicleId={vehicleId}", mechanic));
        (await JsonResponse.ReadAsync(mechanicList)).RootElement.GetProperty("totalCount").GetInt32().Should().Be(0);

        await using var db = factory.CreateDbContext();
        var logs = await db.DocumentAccessLogs.Where(log => log.DocumentId == documentId).ToListAsync();
        logs.Should().ContainSingle();
        logs[0].Action.Should().Be("Download");
        logs[0].AccessedByUserId.Should().Be(director.Id);
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, AppUser user) =>
        new HttpRequestMessage(method, url).AsUser(user.ClerkUserId, user.Email);

    private static HttpRequestMessage UploadRequest(
        AppUser? user,
        byte[] bytes,
        string contentType,
        Guid? vehicleId,
        bool isSensitive = false)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", "contrat.pdf");

        if (vehicleId is { } id)
        {
            form.Add(new StringContent(id.ToString()), "vehicleId");
        }

        form.Add(new StringContent(isSensitive ? "true" : "false"), "isSensitive");

        var request = new HttpRequestMessage(HttpMethod.Post, DocumentsUrl) { Content = form };

        return user is null ? request : request.AsUser(user.ClerkUserId, user.Email);
    }

    private async Task<Guid> SeedVehicleAsync()
    {
        await using var db = factory.CreateDbContext();
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 1000,
            Status = VehicleStatus.Available,
            QrCode = Guid.NewGuid().ToString("N")
        };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return vehicle.Id;
    }

    private Task<AppUser> SeedDirectorAsync() =>
        factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);

    private Task<AppUser> SeedMechanicAsync() =>
        factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);
}