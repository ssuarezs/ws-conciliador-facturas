using Dapper;
using InvoiceReconciliation.Domain.Entities;
using InvoiceReconciliation.Domain.Repositories;
using Microsoft.Data.SqlClient;

namespace InvoiceReconciliation.Infrastructure.Persistence;

/// <summary>
/// Server B, write side. Every insert checks existence first (UPDLOCK, HOLDLOCK), so a row
/// written meanwhile by the POS replicator or another worker never causes a duplicate key.
/// </summary>
internal sealed class DestinationDocumentWriteRepository(
    SqlConnection connection,
    SqlTransaction transaction,
    int commandTimeoutSeconds) : IDestinationDocumentWriteRepository
{
    private static readonly string InsertHeaderIfMissingSql = $"""
        IF NOT EXISTS (SELECT 1 FROM dbo.DocumentoCabecera WITH (UPDLOCK, HOLDLOCK) WHERE UID = @UID)
            INSERT INTO dbo.DocumentoCabecera ({string.Join(", ", DocumentColumns.Header)})
            VALUES ({string.Join(", ", DocumentColumns.Header.Select(column => "@" + column))});
        """;

    private static readonly string InsertDetailsIfMissingSql = $"""
        INSERT INTO dbo.DocumentoDetalleProducto ({string.Join(", ", DocumentColumns.Detail)})
        SELECT {string.Join(", ", DocumentColumns.Detail.Select(column => "source." + column))}
        FROM @Detalles AS source
        WHERE NOT EXISTS (SELECT 1
                          FROM dbo.DocumentoDetalleProducto AS target WITH (UPDLOCK, HOLDLOCK)
                          WHERE target.UID = source.UID AND target.ItemId = source.ItemId);
        """;

    public Task InsertHeaderIfMissingAsync(DocumentHeader header, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            InsertHeaderIfMissingSql, header, transaction, commandTimeoutSeconds, cancellationToken: cancellationToken));

    public Task InsertDetailsIfMissingAsync(IReadOnlyCollection<DocumentDetail> details, CancellationToken cancellationToken) =>
        connection.ExecuteAsync(new CommandDefinition(
            InsertDetailsIfMissingSql,
            new { Detalles = TableValuedParameters.ToDocumentDetails(details) },
            transaction,
            commandTimeoutSeconds,
            cancellationToken: cancellationToken));
}
