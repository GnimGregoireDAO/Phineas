using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Phineas.Application.Calling;
using Phineas.Infrastructure;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Tests.Support;

[CollectionDefinition("api")]
public sealed class ApiCollection : ICollectionFixture<PhineasApiFactory>;

/// <summary>
/// Boots the real API (Program) on a TestServer, against its own temporary
/// PostgreSQL database and a test authentication scheme. No Clerk call, no Internet.
/// </summary>
public sealed class PhineasApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string? serverConnectionString =
        Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable);

    private readonly string databaseName = $"phineas_api_test_{Guid.NewGuid():N}";

    private readonly string documentRoot = Path.Combine(Path.GetTempPath(), $"phineas-api-documents-{Guid.NewGuid():N}");

    public string ConnectionString { get; private set; } = string.Empty;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(serverConnectionString);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString,
                ["Clerk:Authority"] = "https://clerk.example.test",
                ["Clerk:AuthorizedParties:0"] = "test-client",
                ["Bootstrap:DirectorEmails:0"] = "director@test.local",
                ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName,
                _ => { });
        });
    }

    public WebApplicationFactory<Program> CreateCallingTestFactory(
        ManualTimeProvider clock)
    {
        return WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);

                var expirationWorker = services.FirstOrDefault(
                    descriptor =>
                        descriptor.ServiceType == typeof(IHostedService)
                        && descriptor.ImplementationType?.Name
                            == "CallExpirationBackgroundService");

                if (expirationWorker is not null)
                {
                    services.Remove(expirationWorker);
                }

                services.RemoveAll<CallingOptions>();
                services.AddSingleton(new CallingOptions());
            });
        });
    }

    public static async Task<int> ExpireCallsAsync(
        WebApplicationFactory<Program> testFactory)
    {
        await using var scope =
            testFactory.Services.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<ICallService>();

        return await service.ExpireCallsAsync(
            CancellationToken.None);
    }

    public async Task InitializeAsync()
    {
        if (!IsAvailable)
        {
            return;
        }

        await ExecuteOnServerAsync($"CREATE DATABASE \"{databaseName}\"");

        ConnectionString = new NpgsqlConnectionStringBuilder(serverConnectionString)
        {
            Database = databaseName
        }.ConnectionString;

        // The factory's ConfigureAppConfiguration runs after Program has already
        // built its configuration, so these values must exist before the host starts.
        SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionString);
        SetEnvironmentVariable("Clerk__Authority", "https://clerk.example.test");
        SetEnvironmentVariable("Clerk__AuthorizedParties__0", "test-client");
        SetEnvironmentVariable("Bootstrap__DirectorEmails__0", "director@test.local");
        SetEnvironmentVariable("Cors__AllowedOrigins__0", "http://localhost:5173");
        SetEnvironmentVariable("DocumentStorage__LocalRootPath", documentRoot);

        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync();
        // The API creates this at startup; the acceptance harness must provide it too.
        await DatabaseInitializer.EnsureExtensionsAsync(dbContext);
    }

    public async Task DisposeAsync()
    {
        ClearEnvironmentVariables();

        if (Directory.Exists(documentRoot))
        {
            Directory.Delete(documentRoot, recursive: true);
        }

        if (IsAvailable)
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)");
        }
    }

    private static void SetEnvironmentVariable(string key, string value) =>
        Environment.SetEnvironmentVariable(key, value);

    private static void ClearEnvironmentVariables()
    {
        foreach (var key in TestConfigurationKeys)
        {
            Environment.SetEnvironmentVariable(key, null);
        }
    }

    private static readonly string[] TestConfigurationKeys =
    [
        "ConnectionStrings__DefaultConnection",
        "Clerk__Authority",
        "Clerk__AuthorizedParties__0",
        "Bootstrap__DirectorEmails__0",
        "Cors__AllowedOrigins__0",
        "DocumentStorage__LocalRootPath"
    ];

    /// <summary>Starts every test from empty tables while keeping the seeded roles.</summary>
    public async Task ResetDataAsync()
    {
        await using var dbContext = CreateDbContext();

        await dbContext.Database.ExecuteSqlRawAsync(
            "TRUNCATE app_user_roles, app_users, clients, transactions, documents, " +
            "announcements, installments, vehicle_status_history, vehicle_defects, " +
            "vehicles, vehicle_location_history, sites, vehicle_models, vehicle_makes, document_access_logs CASCADE;");
    }

    public PhineasDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PhineasDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options);

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(serverConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
