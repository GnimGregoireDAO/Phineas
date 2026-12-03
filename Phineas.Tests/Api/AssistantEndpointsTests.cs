using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Phineas.Application.Assistant.DTOs;
using Phineas.Application.Assistant.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class AssistantEndpointsTests(PhineasApiFactory factory)
{
    [PostgresFact]
    public async Task SearchRequiresAuthenticationAndAuditReadIsDirectorOnly()
    {
        await factory.ResetDataAsync();
        var director = await factory.SeedUserAsync(
            "clerk_assistant_director", "assistant-director@test.local", UserRoleNames.Director);
        var mechanic = await factory.SeedUserAsync(
            "clerk_assistant_mechanic", "assistant-mechanic@test.local", UserRoleNames.MechanicPreparer);
        var service = new Mock<IAssistantSearchService>();
        service.Setup(item => item.SearchAsync(
                director.Id,
                It.Is<IReadOnlyCollection<string>>(roles => roles.Contains(UserRoleNames.Director)),
                It.IsAny<AssistantSearchRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantSearchResponse(
                Guid.NewGuid(),
                AssistantIntentOutcome.Search,
                "Aucun véhicule correspondant n’a été trouvé.",
                [],
                1,
                20,
                0));
        service.Setup(item => item.GetAuditPageAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssistantAuditPage([], 1, 50, 0));

        using var app = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAssistantSearchService>();
                services.AddSingleton(service.Object);
            }));
        using var client = app.CreateClient();

        var anonymousResponse = await client.PostAsync(
            "/api/v1/assistant/search",
            new StringContent("""{"question":"Find a Honda"}""", System.Text.Encoding.UTF8, "application/json"));
        anonymousResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var searchResponse = await client.SendAsync(new HttpRequestMessage(
                HttpMethod.Post,
                "/api/v1/assistant/search")
            .AsUser(director.ClerkUserId, director.Email)
            .WithJson(new { question = "Find a Honda" }));
        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var searchBody = JsonDocument.Parse(await searchResponse.Content.ReadAsStringAsync());
        searchBody.RootElement.GetProperty("outcome").GetString().Should().Be("Search");
        service.Verify(item => item.SearchAsync(
            director.Id,
            It.Is<IReadOnlyCollection<string>>(roles => roles.Contains(UserRoleNames.Director)),
            It.IsAny<AssistantSearchRequest>(),
            It.IsAny<CancellationToken>()), Times.Once);

        var deniedAuditResponse = await client.SendAsync(new HttpRequestMessage(
                HttpMethod.Get,
                "/api/v1/assistant/audit")
            .AsUser(mechanic.ClerkUserId, mechanic.Email));
        deniedAuditResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
