namespace InvoiceReconciliation.Domain.Entities;

/// <summary>What Server B already holds for a document reported as inconsistent.</summary>
public sealed record DestinationDocumentState(
    string Uid,
    bool HeaderExists,
    int ExistingDetailCount,
    IReadOnlySet<short> ExistingItemIds)
{
    public InconsistencyType Classify(int expectedDetailCount)
    {
        if (!HeaderExists)
        {
            return ExistingDetailCount == 0 ? InconsistencyType.MissingDocument : InconsistencyType.MissingHeader;
        }

        return ExistingDetailCount < expectedDetailCount ? InconsistencyType.IncompleteDetails : InconsistencyType.None;
    }
}
