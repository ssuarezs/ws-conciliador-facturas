namespace InvoiceReconciliation.Domain.Entities;

/// <summary>Stored in OutboxConciliacionB.TipoInconsistencia.</summary>
public enum InconsistencyType : byte
{
    None = 0,
    MissingDocument = 1,
    IncompleteDetails = 2,
    MissingHeader = 3,
}
