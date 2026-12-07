using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Phineas.Domain.Entities;
using Phineas.Infrastructure.Persistence.Repositories;
using Phineas.Tests.Support;

namespace Phineas.Tests.Infrastructure;

[Collection("postgres")]
public sealed class AssistantAuditRepositoryTests(PostgresDatabaseFixture fixture)
{
    [PostgresFact]
    public async Task StartAndComplete_PersistPrivacyMinimizedAuditFields()
    {
        var correlationId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        await using var context = fixture.CreateContext();
        var repository = new AssistantAuditRepository(context);

        await repository.StartAsync(
            correlationId,
            actorId,
            "Director",
            "VehicleInventory",
            "Ollama",
            "fixture-model",
            DateTimeOffset.UtcNow,
            CancellationToken.None);
        await repository.CompleteAsync(
            correlationId,
            "Success",
            2,
            """{"makeSpecified":true,"page":1,"pageSize":20}""",
            125,
            CancellationToken.None);

        var page = await repository.GetPageAsync(1, 10, CancellationToken.None);
        var entry = page.Items.Should().ContainSingle().Which;
        entry.CorrelationId.Should().Be(correlationId);
        entry.ActorUserId.Should().Be(actorId);
        entry.ActorRoles.Should().Be("Director");
        entry.Scope.Should().Be("VehicleInventory");
        entry.Provider.Should().Be("Ollama");
        entry.Model.Should().Be("fixture-model");
        entry.Outcome.Should().Be("Success");
        entry.ResultCount.Should().Be(2);
        entry.SanitizedFilters.Should().NotContain("raw question");
        entry.DurationMilliseconds.Should().Be(125);
    }

    [PostgresFact]
    public async Task DeleteExpiredAsync_RemovesOnlyEventsOlderThanCutoff()
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-90);
        var expiredId = Guid.NewGuid();
        var retainedId = Guid.NewGuid();
        await using var context = fixture.CreateContext();
        context.AssistantAuditEvents.AddRange(
            new AssistantAuditEvent
            {
                CorrelationId = expiredId,
                ActorUserId = Guid.NewGuid(),
                ActorRoles = "Director",
                Scope = "VehicleInventory",
                CreatedAt = cutoff.AddSeconds(-1),
                Provider = "Ollama",
                Model = "fixture-model",
                Outcome = "Success"
            },
            new AssistantAuditEvent
            {
                CorrelationId = retainedId,
                ActorUserId = Guid.NewGuid(),
                ActorRoles = "Director",
                Scope = "VehicleInventory",
                CreatedAt = cutoff,
                Provider = "Ollama",
                Model = "fixture-model",
                Outcome = "Success"
            });
        await context.SaveChangesAsync();
        var repository = new AssistantAuditRepository(context);

        var deletedCount = await repository.DeleteExpiredAsync(cutoff, CancellationToken.None);

        deletedCount.Should().Be(1);
        context.ChangeTracker.Clear();
        (await context.AssistantAuditEvents.AnyAsync(item => item.CorrelationId == expiredId)).Should().BeFalse();
        (await context.AssistantAuditEvents.AnyAsync(item => item.CorrelationId == retainedId)).Should().BeTrue();
    }
}
