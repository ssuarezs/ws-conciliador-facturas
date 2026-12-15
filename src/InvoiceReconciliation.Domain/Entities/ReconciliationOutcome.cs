namespace InvoiceReconciliation.Domain.Entities;

public sealed record ReconciliationOutcome(string Uid, InconsistencyType InconsistencyType);
