using InvoiceReconciliation.Application;
using Microsoft.Extensions.Options;

namespace InvoiceReconciliation.Worker;

/// <summary>
/// Runs batches back to back while there is work (near real time), and waits the polling
/// interval when the outbox is drained.
/// </summary>
public sealed class ReconciliationWorker(
    DocumentReconciliationService reconciliationService,
    IOptions<ReconciliationOptions> options,
    ILogger<ReconciliationWorker> logger) : BackgroundService
{
    private readonly ReconciliationOptions reconciliationOptions = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = await RunCycleAsync(stoppingToken);
            if (delay > TimeSpan.Zero)
            {
                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private async Task<TimeSpan> RunCycleAsync(CancellationToken stoppingToken)
    {
        try
        {
            var summary = await reconciliationService.ReconcileNextBatchAsync(stoppingToken);
            if (summary.ClaimedCount > 0)
            {
                logger.LogInformation(
                    "Batch done: {ClaimedCount} claimed, {AlreadyConsistentCount} already consistent, {RepairedCount} repaired, {FailedCount} failed.",
                    summary.ClaimedCount, summary.AlreadyConsistentCount, summary.RepairedCount, summary.FailedCount);
            }

            if (summary.DestinationUnavailable)
            {
                return TimeSpan.FromSeconds(reconciliationOptions.ServerUnavailableDelaySeconds);
            }

            return summary.ClaimedCount >= reconciliationOptions.BatchSize
                ? TimeSpan.Zero
                : TimeSpan.FromSeconds(reconciliationOptions.PollingIntervalSeconds);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return TimeSpan.Zero;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Reconciliation cycle failed. Server A may be unreachable.");
            return TimeSpan.FromSeconds(reconciliationOptions.ServerUnavailableDelaySeconds);
        }
    }
}
