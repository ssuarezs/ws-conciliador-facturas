using InvoiceReconciliation.Domain.Entities;

namespace InvoiceReconciliation.Domain.Repositories;

/// <summary>Server B (destination): write side. Only used inside an <see cref="IDestinationUnitOfWork"/>.</summary>
public interface IDestinationDocumentWriteRepository
{
    Task InsertHeaderIfMissingAsync(DocumentHeader header, CancellationToken cancellationToken);

    Task InsertDetailsIfMissingAsync(IReadOnlyCollection<DocumentDetail> details, CancellationToken cancellationToken);
}
