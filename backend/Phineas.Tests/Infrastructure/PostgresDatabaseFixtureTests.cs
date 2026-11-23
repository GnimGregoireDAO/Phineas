using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class PostgresDatabaseFixtureTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task InitializeAsync_AppliesMigrations_SeedsTheThreeRoles()
    {
        await using var context = fixture.CreateContext();

        var roleCount = await context.Roles.CountAsync();

        roleCount.Should().Be(3);
    }
}