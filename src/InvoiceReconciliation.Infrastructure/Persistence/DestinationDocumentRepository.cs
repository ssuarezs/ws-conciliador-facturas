using System.Data;
using Dapper;
using InvoiceReconciliation.Domain.Entities;
using InvoiceReconciliation.Domain.Repositories;

namespace InvoiceReconciliation.Infrastructure.Persistence;

/// <summary>Server B, read side.</summary>
public sealed class DestinationDocumentRepository(SqlServerConnectionSettings destinationSettings)
    : IDestinationDocumentRepository
{
    public async Task<IReadOnlyDictionary<string, DestinationDocumentState>> FindInconsistentDocumentsAsync(
        IReadOnlyCollection<InvoiceDocument> documents,
        CancellationToken cancellationToken)
    {
        await using var connection = destinationSettings.CreateConnection();
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.usp_ConciliacionB_DetectarInconsistencias",
            new { Documentos = TableValuedParameters.ToExpectedDocuments(documents) },
            commandType: CommandType.StoredProcedure,
            commandTimeout: destinationSettings.CommandTimeoutSeconds,
            cancellationToken: cancellationToken));

        var inconsistentRows = (await results.ReadAsync<InconsistentDocumentRow>()).ToList();
        var existingItemIdsByUid = (await results.ReadAsync<ExistingItemRow>())
            .ToLookup(row => row.UID, row => row.ItemId, StringComparer.OrdinalIgnoreCase);

        return inconsistentRows.ToDictionary(
            row => row.UID,
            row => new DestinationDocumentState(
                row.UID,
                row.CabeceraExiste,
                row.DetallesExistentes,
                existingItemIdsByUid[row.UID].ToHashSet()),
            StringComparer.OrdinalIgnoreCase);
    }

    private sealed record InconsistentDocumentRow(string UID, bool CabeceraExiste, int DetallesExistentes);

    private sealed record ExistingItemRow(string UID, short ItemId);
}
