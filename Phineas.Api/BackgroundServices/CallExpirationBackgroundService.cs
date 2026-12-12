using Phineas.Application.Calling;

namespace Phineas.Api.BackgroundServices;

internal sealed class CallExpirationBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<CallExpirationBackgroundService> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollingInterval =
        TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            PollingInterval,
            timeProvider);

        logger.LogInformation(
            "Call expiration background service started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope =
                        scopeFactory.CreateAsyncScope();

                    var callService = scope.ServiceProvider
                        .GetRequiredService<ICallService>();

                    var expiredCount =
                        await callService.ExpireCallsAsync(
                            stoppingToken);

                    if (expiredCount > 0)
                    {
                        logger.LogInformation(
                            "{ExpiredCount} calls expired.",
                            expiredCount);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        "Call expiration processing failed. " +
                        "Error type: {ErrorType}.",
                        exception.GetType().Name);
                }

                if (!await timer.WaitForNextTickAsync(
                        stoppingToken))
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
        finally
        {
            logger.LogInformation(
                "Call expiration background service stopped.");
        }
    }
}
