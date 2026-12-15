using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Phineas.Api.Authorization;
using Phineas.Api.BackgroundServices;
using Phineas.Api.Endpoints.Assistant;
using Phineas.Api.Endpoints.Calling;
using Phineas.Api.Endpoints.Listings;
using Phineas.Api.Endpoints.Messaging;
using Phineas.Api.Hubs;
using Phineas.Api.Hubs.Calling;
using Phineas.Api.Middleware;
using Phineas.Application;
using Phineas.Application.Calling;
using Phineas.Application.Messaging;
using Phineas.Application.Users.Options;
using Phineas.Application.Vehicles.Interfaces;
using Phineas.Domain.Constants;
using Phineas.Infrastructure;
using Phineas.Infrastructure.Persistence;
using Phineas.Infrastructure.Listings;
using Phineas.Infrastructure.Payments;
using Phineas.Infrastructure.Storage;
using Phineas.Infrastructure.Assistant;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction()
    || !builder.Configuration.GetValue<bool>("AiFeatures:Enabled"))
{
    builder.Configuration["ListingGenerator:Enabled"] = "false";
    builder.Configuration["AssistantSearch:Enabled"] = "false";
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:DefaultConnection in appsettings.Development.json for local development.");
var clerkAuthority = builder.Configuration["Clerk:Authority"];
var authorizedParties = builder.Configuration
    .GetSection("Clerk:AuthorizedParties")
    .Get<string[]>() ?? [];

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        var components = document.Components ??= new OpenApiComponents();
        var securitySchemes = components.SecuritySchemes
            ?? new Dictionary<string, IOpenApiSecurityScheme>();
        securitySchemes["bearerAuth"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        components.SecuritySchemes = securitySchemes;
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("bearerAuth", document)] = []
        });

        return Task.CompletedTask;
    });
});
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddLocalization();
builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "postgres", tags: ["ready"]);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton<CallSignalingRateLimitFilter>();
builder.Services.AddSignalR()
    .AddHubOptions<CallingHub>(options =>
    {
        options.AddFilter<CallSignalingRateLimitFilter>();
    });
builder.Services.AddSingleton(BootstrapDirectorSettings.ForEnvironment(
    builder.Configuration.GetSection("Bootstrap:DirectorEmails").Get<string[]>() ?? [],
    builder.Configuration["Bootstrap:DefaultSelfSignupRole"],
    builder.Configuration.GetValue<bool>("Bootstrap:DemoDataOnly"),
    builder.Environment.IsProduction()));
builder.Services.AddPhineasApplication();
builder.Services.AddOptions<TurnOptions>()
    .BindConfiguration("Calling:Turn")
    .Validate(options => options.IsValid(), "Invalid TURN configuration.")
    .ValidateOnStart();
builder.Services.AddScoped<IVehicleStatusNotifier, SignalRVehicleStatusNotifier>();
builder.Services.AddScoped<IMessageNotifier, SignalRMessageNotifier>();
builder.Services.AddScoped<
    ICallNotifier, SignalRCallNotifier>();
builder.Services.AddPhineasInfrastructure(connectionString);
builder.Services.AddPhineasDocumentStorage(builder.Configuration);
builder.Services.AddPhineasListingGenerator(builder.Configuration);
builder.Services.AddPhineasPayments(builder.Configuration);
builder.Services.AddPhineasAssistantSearch(builder.Configuration);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(ListingsController.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("app_user_id")?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy(AssistantSearchController.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("app_user_id")?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy(ConversationsController.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("app_user_id")?.Value ?? "anonymous",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        // SignalR (WebSocket) cannot send an Authorization header: browsers pass the
        // same Clerk JWT through the access_token query string on /hubs only.
        policy.WithOrigins(origins).AllowCredentials().AllowAnyHeader().AllowAnyMethod();
    });
});
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = string.IsNullOrWhiteSpace(clerkAuthority)
            ? "https://clerk-authority-not-configured.invalid"
            : clerkAuthority;
        options.RequireHttpsMetadata = true;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Authority,
            // Clerk session tokens carry no `aud` claim; the application is checked through `azp` below.
            ValidateAudience = false,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var authorizedParty = context.Principal?.FindFirst("azp")?.Value;
                if (authorizedParty is null
                    || !authorizedParties.Contains(authorizedParty, StringComparer.OrdinalIgnoreCase))
                {
                    context.Fail("The token was issued for an unauthorized application.");
                }

                return Task.CompletedTask;
            },
            OnMessageReceived = HubAccessToken.UseOnMessageReceived
        };
    });
builder.Services.AddScoped<IClaimsTransformation, RoleClaimsTransformation>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.DirectorOnly, policy => policy.RequireRole(UserRoleNames.Director));
    options.AddPolicy(AuthorizationPolicies.DirectorOrSalesAdvisor, policy => policy.RequireRole(UserRoleNames.Director, UserRoleNames.SalesAdvisor));
    options.AddPolicy(AuthorizationPolicies.Any, policy => policy.RequireRole(UserRoleNames.Director, UserRoleNames.SalesAdvisor, UserRoleNames.MechanicPreparer));
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

var callingOptions = builder.Configuration
    .GetSection(CallingOptions.SectionName)
    .Get<CallingOptions>()
    ?? new CallingOptions();

if (callingOptions.RingingTimeoutSeconds <= 0 ||
    callingOptions.ConnectionTimeoutSeconds <= 0 ||
    callingOptions.ReconnectionTimeoutSeconds <= 0 ||
    callingOptions.HeartbeatIntervalSeconds <= 0 ||
    callingOptions.HeartbeatTimeoutSeconds <=
        callingOptions.HeartbeatIntervalSeconds ||
    callingOptions.RateLimiting is null ||
    callingOptions.RateLimiting.PermitLimit <= 0 ||
    callingOptions.RateLimiting.WindowSeconds <= 0)
{
    throw new InvalidOperationException(
        "Invalid Calling configuration.");
}

builder.Services.AddSingleton(callingOptions);

builder.Services.AddHostedService<
    CallExpirationBackgroundService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    if (string.IsNullOrWhiteSpace(clerkAuthority))
    {
        app.Logger.LogWarning(
            "Clerk:Authority is not configured. " +
            "Authenticated API requests will be rejected");
    }
}

if (app.Environment.IsDevelopment()
    || app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<PhineasDbContext>();
    await dbContext.Database.MigrateAsync();
    if (app.Environment.IsDevelopment())
    {
        // Idempotent: the search query relies on this extension being present.
        await DatabaseInitializer.EnsureExtensionsAsync(dbContext);
    }
}

var supportedCultures = new[] { "fr", "en", "es" };
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture(supportedCultures[0])
    .AddSupportedCultures(supportedCultures)
    .AddSupportedUICultures(supportedCultures));
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapHub<VehicleStatusHub>("/hubs/vehicle-status");
app.MapHub<MessagingHub>(
    "/hubs/messaging",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    });
app.MapHub<CallingHub>(
    "/hubs/calling",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    });
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

await app.RunAsync();
#pragma warning disable CS1591
public partial class Program;
#pragma warning restore CS1591