using InvoiceReconciliation.Application;
using Microsoft.Extensions.Options;

namespace InvoiceReconciliation.Worker;

public sealed class OutboxMaintenanceWorker(
    OutboxMaintenanceService maintenanceService,
    IOptions<OutboxMaintenanceOptions> options,
    ILogger<OutboxMaintenanceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.Value.IntervalMinutes));
        try
        {
            do
            {
                try
                {
                    await maintenanceService.RunAsync(stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Outbox maintenance failed. It will run again at the next interval.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Service is stopping.
        }
    }
}
