using InvoiceReconciliation.Domain.Entities;

namespace InvoiceReconciliation.Domain.Repositories;

/// <summary>Server A (origin): the outbox and the documents it points to.</summary>
public interface ISourceOutboxRepository
{
    /// <summary>Claims pending documents whose details are complete in Server A.</summary>
    Task<IReadOnlyList<InvoiceDocument>> ClaimPendingBatchAsync(OutboxClaimRequest request, CancellationToken cancellationToken);

    Task MarkReconciledAsync(IReadOnlyCollection<ReconciliationOutcome> outcomes, CancellationToken cancellationToken);

    Task RecordFailureAsync(string uid, string error, RetryPolicy retryPolicy, CancellationToken cancellationToken);

    /// <summary>Puts claimed rows back to pending without counting an attempt.</summary>
    Task ReleaseBatchAsync(IReadOnlyCollection<string> uids, int retryDelaySeconds, CancellationToken cancellationToken);

    /// <returns>Rows changed in this block.</returns>
    Task<int> MarkIncompleteBlockAsync(int incompleteAfterHours, int blockSize, CancellationToken cancellationToken);

    /// <returns>Rows deleted in this block.</returns>
    Task<int> PurgeReconciledBlockAsync(int retentionDays, int blockSize, CancellationToken cancellationToken);
}
