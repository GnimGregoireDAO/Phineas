using System.Net;
using FluentAssertions;
using Phineas.Tests.Support;

namespace Phineas.Tests.Api;

[Collection("api")]
public sealed class HealthEndpointsTests(PhineasApiFactory factory)
{
    private readonly HttpClient client = factory.CreateClient();

    [PostgresFact]
    public async Task Live_IsAnonymousAndHealthy()
    {
        var response = await client.GetAsync("/health/live");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }

    [PostgresFact]
    public async Task Ready_IsAnonymousAndChecksTheDatabase()
    {
        var response = await client.GetAsync("/health/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("Healthy");
    }
}