using InvoiceReconciliation.Domain.Entities;

namespace InvoiceReconciliation.Domain.Repositories;

/// <summary>Server B (destination): read side.</summary>
public interface IDestinationDocumentRepository
{
    /// <returns>Only the inconsistent documents, by UID. A document missing from the result is consistent.</returns>
    Task<IReadOnlyDictionary<string, DestinationDocumentState>> FindInconsistentDocumentsAsync(
        IReadOnlyCollection<InvoiceDocument> documents,
        CancellationToken cancellationToken);
}
