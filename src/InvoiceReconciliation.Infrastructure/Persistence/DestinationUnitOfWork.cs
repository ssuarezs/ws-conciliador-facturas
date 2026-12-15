using InvoiceReconciliation.Domain.Repositories;
using Microsoft.Data.SqlClient;

namespace InvoiceReconciliation.Infrastructure.Persistence;

internal sealed class DestinationUnitOfWork : IDestinationUnitOfWork
{
    private readonly SqlConnection connection;
    private readonly SqlTransaction transaction;
    private bool committed;

    public DestinationUnitOfWork(SqlConnection connection, SqlTransaction transaction, int commandTimeoutSeconds)
    {
        this.connection = connection;
        this.transaction = transaction;
        Documents = new DestinationDocumentWriteRepository(connection, transaction, commandTimeoutSeconds);
    }

    public IDestinationDocumentWriteRepository Documents { get; }

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        await transaction.CommitAsync(cancellationToken);
        committed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (!committed && transaction.Connection is not null)
        {
            try
            {
                await transaction.RollbackAsync();
            }
            catch (Exception exception) when (exception is SqlException or InvalidOperationException)
            {
                // The connection is broken: SQL Server already rolled the transaction back.
                // Swallowing keeps the original error from being hidden.
            }
        }

        await transaction.DisposeAsync();
        await connection.DisposeAsync();
    }
}

public sealed class DestinationUnitOfWorkFactory(SqlServerConnectionSettings destinationSettings)
    : IDestinationUnitOfWorkFactory
{
    public async Task<IDestinationUnitOfWork> BeginAsync(CancellationToken cancellationToken)
    {
        var connection = destinationSettings.CreateConnection();
        try
        {
            await connection.OpenAsync(cancellationToken);
            var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            return new DestinationUnitOfWork(connection, transaction, destinationSettings.CommandTimeoutSeconds);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
