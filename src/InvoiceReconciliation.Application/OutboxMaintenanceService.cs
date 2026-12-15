using InvoiceReconciliation.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceReconciliation.Application;

/// <summary>Marks stale incomplete documents and purges old processed rows, always in small blocks.</summary>
public sealed class OutboxMaintenanceService(
    ISourceOutboxRepository sourceOutboxRepository,
    IOptions<OutboxMaintenanceOptions> options,
    ILogger<OutboxMaintenanceService> logger)
{
    private readonly OutboxMaintenanceOptions maintenanceOptions = options.Value;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var incompleteCount = await RunInBlocksAsync(
            blockCancellationToken => sourceOutboxRepository.MarkIncompleteBlockAsync(
                maintenanceOptions.IncompleteAfterHours, maintenanceOptions.BlockSize, blockCancellationToken),
            cancellationToken);

        var purgedCount = await RunInBlocksAsync(
            blockCancellationToken => sourceOutboxRepository.PurgeReconciledBlockAsync(
                maintenanceOptions.RetentionDays, maintenanceOptions.BlockSize, blockCancellationToken),
            cancellationToken);

        if (incompleteCount > 0)
        {
            logger.LogWarning("{IncompleteCount} outbox rows marked as incomplete.", incompleteCount);
        }

        logger.LogInformation("Outbox purge deleted {PurgedCount} processed rows.", purgedCount);
    }

    private async Task<int> RunInBlocksAsync(Func<CancellationToken, Task<int>> runBlockAsync, CancellationToken cancellationToken)
    {
        var totalAffected = 0;
        while (true)
        {
            var affectedInBlock = await runBlockAsync(cancellationToken);
            totalAffected += affectedInBlock;
            if (affectedInBlock < maintenanceOptions.BlockSize)
            {
                return totalAffected;
            }

            await Task.Delay(maintenanceOptions.DelayBetweenBlocksMilliseconds, cancellationToken);
        }
    }
}
