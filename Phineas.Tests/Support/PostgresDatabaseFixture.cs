using Microsoft.EntityFrameworkCore;
using Npgsql;
using Phineas.Infrastructure;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Tests.Support;

public sealed class PostgresDatabaseFixture : IAsyncLifetime
{
    private readonly string? serverConnectionString =
        Environment.GetEnvironmentVariable(PostgresFactAttribute.ConnectionVariable);

    private readonly string databaseName = $"phineas_test_{Guid.NewGuid():N}";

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

    public PhineasDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PhineasDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options);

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