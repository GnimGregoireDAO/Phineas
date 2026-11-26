using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Phineas.Api.Authorization;
using Phineas.Api.Hubs;
using Phineas.Domain.Constants;

namespace Phineas.Tests.Api;

// Boots the real hub on a TestServer: the negotiate handshake is exactly what a
// browser does, so this covers the authentication requirement end to end.
public sealed class VehicleStatusHubAuthTests : IAsyncLifetime
{
    private const string Issuer = "https://probe.invalid";
    private const string SigningKey = "phineas-hub-test-signing-key-0123456789";

    private WebApplication? app;
    private HttpClient? client;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        builder.Services.AddSignalR();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.MapInboundClaims = false;
                options.Events = new JwtBearerEvents
                {
                    // Same production handler as Program.cs, exercised end to end.
                    OnMessageReceived = HubAccessToken.UseOnMessageReceived
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = false,
                    ValidateLifetime = false,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                AuthorizationPolicies.Any,
                policy => policy.RequireRole(
                    UserRoleNames.Director,
                    UserRoleNames.SalesAdvisor,
                    UserRoleNames.MechanicPreparer));
        });

        app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<VehicleStatusHub>("/hubs/vehicle-status");

        await app.StartAsync();
        client = app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        if (app is not null)
        {
            await app.DisposeAsync();
        }
    }

    [Fact]
    public async Task Negotiate_WithoutToken_IsUnauthorized()
    {
        var response = await PostNegotiateAsync(null);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Negotiate_WithUnknownRole_IsForbidden()
    {
        var token = CreateToken("user_without_role", []);

        var response = await PostNegotiateAsync(token);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Negotiate_WithAuthorizedRole_ReturnsConnectionToken()
    {
        var token = CreateToken("user_director", [UserRoleNames.Director]);

        var response = await PostNegotiateAsync(token);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        body.Should().Contain("connectionToken");
    }

    [Fact]
    public async Task Negotiate_WithAccessTokenQuery_ReturnsConnectionToken()
    {
        // SignalR cannot send an Authorization header: the token travels as a query value.
        var token = Uri.EscapeDataString(CreateToken("user_mechanic", [UserRoleNames.MechanicPreparer]));

        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/vehicle-status/negotiate?negotiateVersion=1&access_token={token}");

        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await client!.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        body.Should().Contain("connectionToken");
    }

    private async Task<HttpResponseMessage> PostNegotiateAsync(string? token)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/hubs/vehicle-status/negotiate?negotiateVersion=1");

        request.Content = new StringContent(
            "{}",
            Encoding.UTF8,
            "application/json");

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        return await client!.SendAsync(request);
    }

    private static string CreateToken(string subject, IReadOnlyCollection<string> roles) =>
        new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: Issuer,
            claims: roles
                .Select(role => new Claim("role", role))
                .Append(new Claim("sub", subject)),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                SecurityAlgorithms.HmacSha256)));
}
