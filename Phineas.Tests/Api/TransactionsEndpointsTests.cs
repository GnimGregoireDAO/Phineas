using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Phineas.Application.Transactions.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Domain.Entities;
using Phineas.Domain.Enums;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class TransactionsEndpointsTests : IDisposable
{
    private const string TransactionsUrl = "/api/v1/transactions";
    private const string WebhookUrl = "/api/v1/payments/stripe/webhook";

    private readonly PhineasApiFactory factory;
    private readonly FakePaymentGateway payments = new();
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public TransactionsEndpointsTests(PhineasApiFactory factory)
    {
        this.factory = factory;
        app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IPaymentGateway>(payments)));
        client = app.CreateClient();
    }

    [PostgresFact]
    public async Task List_AsMechanicPreparer_IsForbidden()
    {
        await factory.ResetDataAsync();
        var mechanic = await factory.SeedUserAsync("clerk_mechanic", "mechanic@test.local", UserRoleNames.MechanicPreparer);

        var response = await client.SendAsync(Request(HttpMethod.Get, TransactionsUrl, mechanic));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [PostgresFact]
    public async Task DirectSale_IsCreatedPending_PaidThroughStripeWebhook_AndOnlyOncePerVehicle()
    {
        await factory.ResetDataAsync();
        var advisor = await factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        var (clientId, vehicleId) = await SeedClientAndVehicleAsync(VehicleStatus.Available);

        var created = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, advisor)
            .WithJson(new { clientId, vehicleId, kind = "Direct", amount = 25000.00m }));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = (await JsonResponse.ReadAsync(created)).RootElement;
        body.GetProperty("status").GetString().Should().Be("Pending");
        body.GetProperty("createdByUserId").GetGuid().Should().Be(advisor.Id);
        body.GetProperty("payment").GetProperty("isPaid").GetBoolean().Should().BeFalse();
        var transactionId = body.GetProperty("id").GetGuid();

        var duplicate = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, advisor)
            .WithJson(new { clientId, vehicleId, kind = "Direct", amount = 25000.00m }));
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var session = await client.SendAsync(Request(HttpMethod.Post, $"{TransactionsUrl}/{transactionId}/payment-session", advisor));
        session.StatusCode.Should().Be(HttpStatusCode.OK);
        var sessionBody = (await JsonResponse.ReadAsync(session)).RootElement;
        sessionBody.GetProperty("clientSecret").GetString().Should().Be($"pi_{transactionId:N}_secret_fake");
        sessionBody.GetProperty("amountInCents").GetInt64().Should().Be(2_500_000);

        var forged = await client.SendAsync(Webhook(FakePaymentGateway.SucceededPayload($"pi_{transactionId:N}", 2_500_000), "forged"));
        forged.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var webhook = await client.SendAsync(Webhook(
            FakePaymentGateway.SucceededPayload($"pi_{transactionId:N}", 2_500_000),
            FakePaymentGateway.ValidSignature));
        webhook.StatusCode.Should().Be(HttpStatusCode.OK);

        var read = await client.SendAsync(Request(HttpMethod.Get, $"{TransactionsUrl}/{transactionId}", advisor));
        (await JsonResponse.ReadAsync(read)).RootElement.GetProperty("payment").GetProperty("isPaid").GetBoolean().Should().BeTrue();
    }

    [PostgresFact]
    public async Task Create_ForVehicleInInspection_Returns409()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var (clientId, vehicleId) = await SeedClientAndVehicleAsync(VehicleStatus.InInspection);

        var response = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, director)
            .WithJson(new { clientId, vehicleId, kind = "Direct", amount = 15000m }));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await JsonResponse.ReadAsync(response)).RootElement.GetProperty("code").GetString()
            .Should().Be("transaction.vehicle_not_sellable");
    }

    [PostgresFact]
    public async Task Create_Financing_ReturnsProvidedTerms()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var (clientId, vehicleId) = await SeedClientAndVehicleAsync(VehicleStatus.Reserved);

        var response = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, director)
            .WithJson(new
            {
                clientId,
                vehicleId,
                kind = "Financing",
                amount = 30000m,
                financing = new { downPayment = 5000m, termMonths = 60, interestRate = 6.99m, lender = "Banque Exemple" }
            }));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var financing = (await JsonResponse.ReadAsync(response)).RootElement.GetProperty("financing");
        financing.GetProperty("termMonths").GetInt32().Should().Be(60);
        financing.GetProperty("lender").GetString().Should().Be("Banque Exemple");
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, AppUser user) =>
        new HttpRequestMessage(method, url).AsUser(user.ClerkUserId, user.Email);

    private static HttpRequestMessage Webhook(string payload, string signature)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, WebhookUrl)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("Stripe-Signature", signature);

        return request;
    }

    private async Task<(Guid ClientId, Guid VehicleId)> SeedClientAndVehicleAsync(VehicleStatus status)
    {
        await using var db = factory.CreateDbContext();
        var buyer = new Client { Name = "Client Achat", Email = $"achat_{Guid.NewGuid():N}@example.com" };
        var vehicle = new Vehicle
        {
            Make = "Honda",
            Model = "Civic",
            Year = 2022,
            Mileage = 18500,
            Status = status,
            QrCode = Guid.NewGuid().ToString("N")
        };
        db.Clients.Add(buyer);
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return (buyer.Id, vehicle.Id);
    }
}