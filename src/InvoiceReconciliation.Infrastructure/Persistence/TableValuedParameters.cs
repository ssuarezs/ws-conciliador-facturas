using System.Data;
using Dapper;
using InvoiceReconciliation.Domain.Entities;

namespace InvoiceReconciliation.Infrastructure.Persistence;

/// <summary>Builds the table-valued parameters. Column order must match the SQL table types.</summary>
internal static class TableValuedParameters
{
    public static SqlMapper.ICustomQueryParameter ToOutboxUids(IEnumerable<string> uids)
    {
        var table = new DataTable();
        table.Columns.Add("UID", typeof(string));
        foreach (var uid in uids)
        {
            table.Rows.Add(uid);
        }

        return table.AsTableValuedParameter("dbo.OutboxUidType");
    }

    public static SqlMapper.ICustomQueryParameter ToReconciliationOutcomes(IEnumerable<ReconciliationOutcome> outcomes)
    {
        var table = new DataTable();
        table.Columns.Add("UID", typeof(string));
        table.Columns.Add("TipoInconsistencia", typeof(byte));
        foreach (var outcome in outcomes)
        {
            table.Rows.Add(outcome.Uid, (byte)outcome.InconsistencyType);
        }

        return table.AsTableValuedParameter("dbo.OutboxResultadoConciliacionType");
    }

    public static SqlMapper.ICustomQueryParameter ToExpectedDocuments(IEnumerable<InvoiceDocument> documents)
    {
        var table = new DataTable();
        table.Columns.Add("UID", typeof(string));
        table.Columns.Add("TotalRegistros", typeof(int));
        foreach (var document in documents)
        {
            table.Rows.Add(document.Uid, document.Header.TotalRegistros);
        }

        return table.AsTableValuedParameter("dbo.DocumentoEsperadoType");
    }

    public static SqlMapper.ICustomQueryParameter ToDocumentDetails(IEnumerable<DocumentDetail> details)
    {
        var table = new DataTable();
        table.Columns.Add("UID", typeof(string));
        table.Columns.Add("ItemId", typeof(short));
        table.Columns.Add("ProductoId", typeof(string));
        table.Columns.Add("Cantidad", typeof(decimal));
        table.Columns.Add("PVEtiqueta", typeof(decimal));
        table.Columns.Add("IvaPorcentaje", typeof(decimal));
        table.Columns.Add("AreaInventarioId", typeof(string));
        table.Columns.Add("CajaEmpaqueId", typeof(string));
        table.Columns.Add("PorcentajeDescuento", typeof(decimal));
        table.Columns.Add("PoliticaDescuentoId", typeof(int));
        table.Columns.Add("IndicadorRegistro", typeof(string));
        table.Columns.Add("CodigoVendedor", typeof(string));
        table.Columns.Add("ReteIvaPorcentaje", typeof(decimal));
        table.Columns.Add("DetalleDescuento", typeof(string));
        table.Columns.Add("ConceptoDescuentoId", typeof(string));
        table.Columns.Add("UsuarioDescuento", typeof(string));
        table.Columns.Add("ObsDescuento", typeof(string));
        table.Columns.Add("PvGravado", typeof(decimal));
        table.Columns.Add("PvBase", typeof(decimal));
        table.Columns.Add("IvaMonto", typeof(decimal));
        table.Columns.Add("MontoDescuento", typeof(decimal));
        table.Columns.Add("CodigoEAN", typeof(string));
        table.Columns.Add("LoteId", typeof(string));
        table.Columns.Add("SerialId", typeof(string));
        table.Columns.Add("MontoDescuentoCAC", typeof(decimal));

        foreach (var detail in details)
        {
            // A null value in Rows.Add becomes DBNull.
            table.Rows.Add(
                detail.UID, detail.ItemId, detail.ProductoId, detail.Cantidad, detail.PVEtiqueta,
                detail.IvaPorcentaje, detail.AreaInventarioId, detail.CajaEmpaqueId, detail.PorcentajeDescuento,
                detail.PoliticaDescuentoId, detail.IndicadorRegistro, detail.CodigoVendedor,
                detail.ReteIvaPorcentaje, detail.DetalleDescuento, detail.ConceptoDescuentoId,
                detail.UsuarioDescuento, detail.ObsDescuento, detail.PvGravado, detail.PvBase, detail.IvaMonto,
                detail.MontoDescuento, detail.CodigoEAN, detail.LoteId, detail.SerialId, detail.MontoDescuentoCAC);
        }

        return table.AsTableValuedParameter("dbo.DocumentoDetalleProductoType");
    }
}
