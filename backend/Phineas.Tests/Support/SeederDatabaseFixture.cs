using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Infrastructure;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Tests.Support;

/// <summary>
/// Creates and drops its own database for tests that must manipulate rows with
/// raw SQL (fixture repair scenarios) rather than through the application.
/// </summary>
public sealed class SeederDatabaseFixture : IAsyncLifetime
{
    private readonly string? serverConnectionString =
        Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable);

    private readonly string databaseName = $"phineas_seeder_{Guid.NewGuid():N}";

    public string ConnectionString { get; private set; } = string.Empty;

    public bool IsAvailable => !string.IsNullOrWhiteSpace(serverConnectionString);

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

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
        // The API creates this at startup; the fixtures must provide it too.
        await DatabaseInitializer.EnsureExtensionsAsync(context);
    }

    public PhineasDbContext CreateContext() => new(new DbContextOptionsBuilder<PhineasDbContext>()
        .UseNpgsql(ConnectionString)
        .UseSnakeCaseNamingConvention()
        .Options);

    public async Task ExecuteSqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        if (!IsAvailable)
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)");
    }

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(serverConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
