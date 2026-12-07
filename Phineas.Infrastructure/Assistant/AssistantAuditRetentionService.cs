using System.Data.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Phineas.Application.Assistant;
using Phineas.Application.Assistant.Interfaces;

namespace Phineas.Infrastructure.Assistant;

internal sealed class AssistantAuditRetentionService(
    IServiceScopeFactory scopeFactory,
    AssistantSearchOptions options,
    ILogger<AssistantAuditRetentionService> logger) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.AuditPolicyApproved)
        {
            return;
        }

        await DeleteExpiredEventsAsync(stoppingToken);
        using var timer = new PeriodicTimer(CleanupInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DeleteExpiredEventsAsync(stoppingToken);
        }
    }

    private async Task DeleteExpiredEventsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IAssistantAuditRepository>();
            var cutoff = DateTimeOffset.UtcNow.AddDays(-options.AuditRetentionDays);
            var deletedCount = await repository.DeleteExpiredAsync(cutoff, cancellationToken);
            logger.LogInformation(
                "Deleted {DeletedCount} expired assistant audit events.",
                deletedCount);
        }
        catch (DbException exception)
        {
            logger.LogError(exception, "Assistant audit retention cleanup failed.");
        }
    }
}
