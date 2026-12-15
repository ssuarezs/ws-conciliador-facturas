using System.ComponentModel.DataAnnotations;

namespace InvoiceReconciliation.Application;

public sealed class OutboxMaintenanceOptions
{
    public const string SectionName = "OutboxMaintenance";

    [Range(1, 1440)]
    public int IntervalMinutes { get; init; } = 60;

    [Range(1, 3650)]
    public int RetentionDays { get; init; } = 7;

    /// <summary>Kept under 5000 so SQL Server does not escalate to a table lock.</summary>
    [Range(100, 4999)]
    public int BlockSize { get; init; } = 4000;

    [Range(0, 60000)]
    public int DelayBetweenBlocksMilliseconds { get; init; } = 200;

    [Range(1, 8760)]
    public int IncompleteAfterHours { get; init; } = 24;
}
