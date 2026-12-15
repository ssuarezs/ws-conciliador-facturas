namespace InvoiceReconciliation.Application;

public sealed record BatchReconciliationSummary(
    int ClaimedCount,
    int AlreadyConsistentCount,
    int RepairedCount,
    int FailedCount,
    bool DestinationUnavailable)
{
    public static BatchReconciliationSummary Empty { get; } = new(0, 0, 0, 0, false);
}
