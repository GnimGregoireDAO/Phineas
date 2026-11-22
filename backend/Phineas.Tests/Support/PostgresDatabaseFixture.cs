using Microsoft.EntityFrameworkCore;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Tests.Support;

public sealed class PostgresDatabaseFixture
{
    private readonly string _connectionString;

    public PostgresDatabaseFixture()
    {
        _connectionString =
            Environment.GetEnvironmentVariable("PHINEAS_TEST_CONNECTION")
            ?? throw new InvalidOperationException(
                "La variable PHINEAS_TEST_CONNECTION est manquante.");
    }

    public PhineasDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PhineasDbContext>()
            .UseNpgsql(_connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new PhineasDbContext(options);
    }
}