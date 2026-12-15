namespace InvoiceReconciliation.Domain.Entities;

public sealed record RetryPolicy(int MaximumAttempts, int BackoffBaseSeconds, int BackoffMaximumSeconds);
