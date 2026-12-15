using System.ComponentModel.DataAnnotations;

namespace InvoiceReconciliation.Application;

public sealed class ReconciliationOptions
{
    public const string SectionName = "Reconciliation";

    [Range(1, 5000)]
    public int BatchSize { get; init; } = 200;

    /// <summary>Wait between cycles when the last batch was not full.</summary>
    [Range(1, 3600)]
    public int PollingIntervalSeconds { get; init; } = 2;

    /// <summary>Minimum age of an outbox row before it is checked, so the normal POS replication to B can land first.</summary>
    [Range(0, 86400)]
    public int ReconciliationDelaySeconds { get; init; } = 60;

    [Range(30, 86400)]
    public int LeaseSeconds { get; init; } = 300;

    [Range(1, 1000)]
    public int MaximumAttempts { get; init; } = 10;

    [Range(1, 86400)]
    public int BackoffBaseSeconds { get; init; } = 10;

    [Range(1, 86400)]
    public int BackoffMaximumSeconds { get; init; } = 3600;

    /// <summary>Wait after Server A or Server B could not be reached.</summary>
    [Range(1, 3600)]
    public int ServerUnavailableDelaySeconds { get; init; } = 30;
}
