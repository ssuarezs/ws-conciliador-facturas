namespace InvoiceReconciliation.Domain.Entities;

/// <param name="BatchSize">Most documents to claim.</param>
/// <param name="LeaseSeconds">How long a claimed row stays reserved before another cycle can take it again.</param>
/// <param name="ReconciliationDelaySeconds">Minimum age of an outbox row, so the normal POS replication to B can land first.</param>
public sealed record OutboxClaimRequest(int BatchSize, int LeaseSeconds, int ReconciliationDelaySeconds);
