using eShop.EventBus.Abstractions;
using Microsoft.Extensions.Options;
using eShop.OrderProcessor.Events;

namespace eShop.OrderProcessor.Services;

public class GracePeriodCheckFunction(
    IOptions<BackgroundTaskOptions> options,
    IEventBus eventBus,
    ILogger<GracePeriodCheckFunction> logger,
    IGracePeriodOrdersRepository repository)
{
    private readonly BackgroundTaskOptions _options = options?.Value ?? throw new ArgumentNullException(nameof(options));

    // Schedule is every 30 seconds by default (NCRONTAB: seconds minutes hours day month day-of-week),
    // matching the previous BackgroundService's CheckUpdateTime default. Override via the
    // GracePeriodCheckSchedule app setting without redeploying code.
    [Function("GracePeriodCheckFunction")]
    public async Task RunAsync([TimerTrigger("%GracePeriodCheckSchedule%")] TimerInfo timer, CancellationToken cancellationToken)
    {
        logger.LogDebug("GracePeriodCheckFunction is checking confirmed grace period orders");

        var orderIds = await repository.GetConfirmedGracePeriodOrdersAsync(
            TimeSpan.FromMinutes(_options.GracePeriodTime),
            cancellationToken);

        foreach (var orderId in orderIds)
        {
            var confirmGracePeriodEvent = new GracePeriodConfirmedIntegrationEvent(orderId);

            logger.LogInformation("Publishing integration event: {IntegrationEventId} - ({@IntegrationEvent})", confirmGracePeriodEvent.Id, confirmGracePeriodEvent);

            await eventBus.PublishAsync(confirmGracePeriodEvent);
        }
    }
}
