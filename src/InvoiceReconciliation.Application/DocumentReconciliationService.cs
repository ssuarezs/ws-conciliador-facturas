using InvoiceReconciliation.Domain.Entities;
using InvoiceReconciliation.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceReconciliation.Application;

public sealed class DocumentReconciliationService(
    ISourceOutboxRepository sourceOutboxRepository,
    IDestinationDocumentRepository destinationDocumentRepository,
    IDestinationUnitOfWorkFactory destinationUnitOfWorkFactory,
    IOptions<ReconciliationOptions> options,
    ILogger<DocumentReconciliationService> logger)
{
    private const int MaximumErrorLength = 1000;

    private readonly ReconciliationOptions reconciliationOptions = options.Value;

    public async Task<BatchReconciliationSummary> ReconcileNextBatchAsync(CancellationToken cancellationToken)
    {
        var claimRequest = new OutboxClaimRequest(
            reconciliationOptions.BatchSize,
            reconciliationOptions.LeaseSeconds,
            reconciliationOptions.ReconciliationDelaySeconds);

        var documents = await sourceOutboxRepository.ClaimPendingBatchAsync(claimRequest, cancellationToken);
        if (documents.Count == 0)
        {
            return BatchReconciliationSummary.Empty;
        }

        IReadOnlyDictionary<string, DestinationDocumentState> inconsistentStates;
        try
        {
            inconsistentStates = await destinationDocumentRepository.FindInconsistentDocumentsAsync(documents, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Server B is not reachable. Releasing {DocumentCount} documents.", documents.Count);
            var claimedUids = documents.Select(document => document.Uid).ToList();
            await sourceOutboxRepository.ReleaseBatchAsync(
                claimedUids, reconciliationOptions.ServerUnavailableDelaySeconds, CancellationToken.None);
            return new BatchReconciliationSummary(documents.Count, 0, 0, 0, DestinationUnavailable: true);
        }

        var outcomes = new List<ReconciliationOutcome>(documents.Count);
        var repairedCount = 0;
        var failedCount = 0;

        foreach (var document in documents)
        {
            if (!inconsistentStates.TryGetValue(document.Uid, out var destinationState))
            {
                outcomes.Add(new ReconciliationOutcome(document.Uid, InconsistencyType.None));
                continue;
            }

            var inconsistencyType = destinationState.Classify(document.Header.TotalRegistros);
            try
            {
                await RepairDocumentAsync(document, destinationState, cancellationToken);
                outcomes.Add(new ReconciliationOutcome(document.Uid, inconsistencyType));
                repairedCount++;
                logger.LogInformation(
                    "Document {Uid} repaired in Server B ({InconsistencyType}).", document.Uid, inconsistencyType);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failedCount++;
                logger.LogError(exception, "Document {Uid} could not be repaired ({InconsistencyType}).", document.Uid, inconsistencyType);
                await sourceOutboxRepository.RecordFailureAsync(
                    document.Uid, Truncate(exception.Message), CreateRetryPolicy(), CancellationToken.None);
            }
        }

        if (outcomes.Count > 0)
        {
            await sourceOutboxRepository.MarkReconciledAsync(outcomes, CancellationToken.None);
        }

        return new BatchReconciliationSummary(
            documents.Count,
            outcomes.Count - repairedCount,
            repairedCount,
            failedCount,
            DestinationUnavailable: false);
    }

    private async Task RepairDocumentAsync(
        InvoiceDocument document,
        DestinationDocumentState destinationState,
        CancellationToken cancellationToken)
    {
        var missingDetails = document.Details
            .Where(detail => !destinationState.ExistingItemIds.Contains(detail.ItemId))
            .ToList();

        await using var unitOfWork = await destinationUnitOfWorkFactory.BeginAsync(cancellationToken);

        if (!destinationState.HeaderExists)
        {
            await unitOfWork.Documents.InsertHeaderIfMissingAsync(document.Header, cancellationToken);
        }

        if (missingDetails.Count > 0)
        {
            await unitOfWork.Documents.InsertDetailsIfMissingAsync(missingDetails, cancellationToken);
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }

    private RetryPolicy CreateRetryPolicy() => new(
        reconciliationOptions.MaximumAttempts,
        reconciliationOptions.BackoffBaseSeconds,
        reconciliationOptions.BackoffMaximumSeconds);

    private static string Truncate(string message) =>
        message.Length <= MaximumErrorLength ? message : message[..MaximumErrorLength];
}
