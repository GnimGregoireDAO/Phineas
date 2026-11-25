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
public sealed class TransactionDecisionEndpointsTests : IDisposable
{
    private const string TransactionsUrl = "/api/v1/transactions";

    private readonly PhineasApiFactory factory;
    private readonly FakePaymentGateway payments = new();
    private readonly WebApplicationFactory<Program> app;
    private readonly HttpClient client;

    public TransactionDecisionEndpointsTests(PhineasApiFactory factory)
    {
        this.factory = factory;
        app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IPaymentGateway>(payments)));
        client = app.CreateClient();
    }

    [PostgresFact]
    public async Task Approve_PaidDirectSale_SellsTheVehicle_AndCannotBeDecidedTwice()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var advisor = await factory.SeedUserAsync("clerk_advisor", "advisor@test.local", UserRoleNames.SalesAdvisor);
        var (clientId, vehicleId) = await SeedClientAndVehicleAsync(VehicleStatus.Available);

        var created = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, advisor)
            .WithJson(new { clientId, vehicleId, kind = "Direct", amount = 25000.00m }));
        var transactionId = (await JsonResponse.ReadAsync(created)).RootElement.GetProperty("id").GetGuid();
        var approveUrl = $"{TransactionsUrl}/{transactionId}/approve";

        var unpaid = await client.SendAsync(Request(HttpMethod.Post, approveUrl, director));
        unpaid.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await JsonResponse.ReadAsync(unpaid)).RootElement.GetProperty("code").GetString().Should().Be("payment.required");

        await client.SendAsync(Request(HttpMethod.Post, $"{TransactionsUrl}/{transactionId}/payment-session", advisor));
        var webhook = new HttpRequestMessage(HttpMethod.Post, "/api/v1/payments/stripe/webhook")
        {
            Content = new StringContent(
                FakePaymentGateway.SucceededPayload($"pi_{transactionId:N}", 2_500_000),
                Encoding.UTF8,
                "application/json")
        };
        webhook.Headers.Add("Stripe-Signature", FakePaymentGateway.ValidSignature);
        (await client.SendAsync(webhook)).StatusCode.Should().Be(HttpStatusCode.OK);

        var byAdvisor = await client.SendAsync(Request(HttpMethod.Post, approveUrl, advisor));
        byAdvisor.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var approved = await client.SendAsync(Request(HttpMethod.Post, approveUrl, director));
        approved.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await JsonResponse.ReadAsync(approved)).RootElement;
        body.GetProperty("status").GetString().Should().Be("Approved");
        body.GetProperty("decidedByUserId").GetGuid().Should().Be(director.Id);

        await using (var db = factory.CreateDbContext())
        {
            (await db.Vehicles.FindAsync(vehicleId))!.Status.Should().Be(VehicleStatus.Sold);
        }

        var again = await client.SendAsync(Request(HttpMethod.Post, approveUrl, director));
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await JsonResponse.ReadAsync(again)).RootElement.GetProperty("code").GetString().Should().Be("transaction.not_pending");
    }

    [PostgresFact]
    public async Task Reject_RequiresAReason_AndLeavesTheVehicleReserved()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync("clerk_director", "director@test.local", UserRoleNames.Director);
        var (clientId, vehicleId) = await SeedClientAndVehicleAsync(VehicleStatus.Reserved);

        var created = await client.SendAsync(Request(HttpMethod.Post, TransactionsUrl, director)
            .WithJson(new
            {
                clientId,
                vehicleId,
                kind = "Financing",
                amount = 30000m,
                financing = new { downPayment = 5000m, termMonths = 60, interestRate = 6.99m, lender = "Banque Exemple" }
            }));
        var transactionId = (await JsonResponse.ReadAsync(created)).RootElement.GetProperty("id").GetGuid();
        var rejectUrl = $"{TransactionsUrl}/{transactionId}/reject";

        var blank = await client.SendAsync(Request(HttpMethod.Post, rejectUrl, director).WithJson(new { reason = "   " }));
        blank.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var rejected = await client.SendAsync(Request(HttpMethod.Post, rejectUrl, director)
            .WithJson(new { reason = "Dossier de financement incomplet" }));
        rejected.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = (await JsonResponse.ReadAsync(rejected)).RootElement;
        body.GetProperty("status").GetString().Should().Be("Rejected");
        body.GetProperty("rejectionReason").GetString().Should().Be("Dossier de financement incomplet");

        await using var db = factory.CreateDbContext();
        (await db.Vehicles.FindAsync(vehicleId))!.Status.Should().Be(VehicleStatus.Reserved);
    }

    public void Dispose()
    {
        client.Dispose();
        app.Dispose();
    }

    private static HttpRequestMessage Request(HttpMethod method, string url, AppUser user) =>
        new HttpRequestMessage(method, url).AsUser(user.ClerkUserId, user.Email);

    private async Task<(Guid ClientId, Guid VehicleId)> SeedClientAndVehicleAsync(VehicleStatus status)
    {
        await using var db = factory.CreateDbContext();
        var buyer = new Client { Name = "Client Décision", Email = $"decision_{Guid.NewGuid():N}@example.com" };
        var vehicle = new Vehicle
        {
            Make = "Toyota",
            Model = "Corolla",
            Year = 2021,
            Mileage = 12000,
            Status = status,
            QrCode = Guid.NewGuid().ToString("N")
        };
        db.Clients.Add(buyer);
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        return (buyer.Id, vehicle.Id);
    }
}