using System.Data;
using Dapper;
using InvoiceReconciliation.Domain.Entities;
using InvoiceReconciliation.Domain.Repositories;

namespace InvoiceReconciliation.Infrastructure.Persistence;

/// <summary>Server A. All work goes through the outbox stored procedures.</summary>
public sealed class SourceOutboxRepository(SqlServerConnectionSettings sourceSettings) : ISourceOutboxRepository
{
    public async Task<IReadOnlyList<InvoiceDocument>> ClaimPendingBatchAsync(
        OutboxClaimRequest request,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        using var results = await connection.QueryMultipleAsync(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_TomarLote",
            new
            {
                TamanoLote = request.BatchSize,
                SegundosBloqueo = request.LeaseSeconds,
                SegundosRetraso = request.ReconciliationDelaySeconds,
            },
            cancellationToken));

        var headers = (await results.ReadAsync<DocumentHeader>()).ToList();
        var detailsByUid = (await results.ReadAsync<DocumentDetail>())
            .ToLookup(detail => detail.UID, StringComparer.OrdinalIgnoreCase);

        return headers
            .Select(header => new InvoiceDocument(header, detailsByUid[header.UID].ToList()))
            .ToList();
    }

    public async Task MarkReconciledAsync(
        IReadOnlyCollection<ReconciliationOutcome> outcomes,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        await connection.ExecuteAsync(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_MarcarProcesados",
            new { Resultados = TableValuedParameters.ToReconciliationOutcomes(outcomes) },
            cancellationToken));
    }

    public async Task RecordFailureAsync(
        string uid,
        string error,
        RetryPolicy retryPolicy,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        await connection.ExecuteAsync(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_RegistrarFallo",
            new
            {
                UID = uid,
                Error = error,
                MaximoIntentos = retryPolicy.MaximumAttempts,
                SegundosBackoffBase = retryPolicy.BackoffBaseSeconds,
                SegundosBackoffMaximo = retryPolicy.BackoffMaximumSeconds,
            },
            cancellationToken));
    }

    public async Task ReleaseBatchAsync(
        IReadOnlyCollection<string> uids,
        int retryDelaySeconds,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        await connection.ExecuteAsync(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_LiberarLote",
            new { Uids = TableValuedParameters.ToOutboxUids(uids), SegundosEspera = retryDelaySeconds },
            cancellationToken));
    }

    public async Task<int> MarkIncompleteBlockAsync(
        int incompleteAfterHours,
        int blockSize,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_MarcarIncompletos",
            new { HorasLimite = incompleteAfterHours, TamanoBloque = blockSize },
            cancellationToken));
    }

    public async Task<int> PurgeReconciledBlockAsync(
        int retentionDays,
        int blockSize,
        CancellationToken cancellationToken)
    {
        await using var connection = sourceSettings.CreateConnection();
        return await connection.ExecuteScalarAsync<int>(StoredProcedure(
            "dbo.usp_OutboxConciliacionB_Purgar",
            new { DiasRetencion = retentionDays, TamanoBloque = blockSize },
            cancellationToken));
    }

    private CommandDefinition StoredProcedure(string name, object parameters, CancellationToken cancellationToken) =>
        new(name, parameters, commandType: CommandType.StoredProcedure,
            commandTimeout: sourceSettings.CommandTimeoutSeconds, cancellationToken: cancellationToken);
}
