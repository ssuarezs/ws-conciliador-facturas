namespace InvoiceReconciliation.Domain.Entities;

/// <summary>
/// One row of dbo.DocumentoDetalleProducto. Property names match the existing column names
/// so the data layer can map them without aliases.
/// </summary>
public sealed class DocumentDetail
{
    public string UID { get; init; } = string.Empty;
    public short ItemId { get; init; }
    public string ProductoId { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }
    public decimal PVEtiqueta { get; init; }
    public decimal IvaPorcentaje { get; init; }
    public string? AreaInventarioId { get; init; }
    public string? CajaEmpaqueId { get; init; }
    public decimal? PorcentajeDescuento { get; init; }
    public int? PoliticaDescuentoId { get; init; }
    public string? IndicadorRegistro { get; init; }
    public string? CodigoVendedor { get; init; }
    public decimal? ReteIvaPorcentaje { get; init; }
    public string? DetalleDescuento { get; init; }
    public string? ConceptoDescuentoId { get; init; }
    public string? UsuarioDescuento { get; init; }
    public string? ObsDescuento { get; init; }
    public decimal? PvGravado { get; init; }
    public decimal? PvBase { get; init; }
    public decimal? IvaMonto { get; init; }
    public decimal? MontoDescuento { get; init; }
    public string? CodigoEAN { get; init; }
    public string? LoteId { get; init; }
    public string? SerialId { get; init; }
    public decimal? MontoDescuentoCAC { get; init; }
}
