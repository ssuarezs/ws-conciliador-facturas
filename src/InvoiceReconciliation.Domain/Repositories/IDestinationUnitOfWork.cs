namespace InvoiceReconciliation.Domain.Repositories;

/// <summary>
/// One transaction in Server B for one document (header + details).
/// Disposing without <see cref="CommitAsync"/> rolls back.
/// </summary>
public interface IDestinationUnitOfWork : IAsyncDisposable
{
    IDestinationDocumentWriteRepository Documents { get; }

    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IDestinationUnitOfWorkFactory
{
    Task<IDestinationUnitOfWork> BeginAsync(CancellationToken cancellationToken);
}
