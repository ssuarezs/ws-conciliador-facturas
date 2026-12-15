namespace InvoiceReconciliation.Domain.Entities;

/// <summary>A header with all its details, read from Server A. It is the unit of work.</summary>
public sealed record InvoiceDocument(DocumentHeader Header, IReadOnlyList<DocumentDetail> Details)
{
    public string Uid => Header.UID;
}
