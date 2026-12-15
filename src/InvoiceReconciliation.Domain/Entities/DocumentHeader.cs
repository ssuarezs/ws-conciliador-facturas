namespace InvoiceReconciliation.Domain.Entities;

/// <summary>
/// One row of dbo.DocumentoCabecera. Property names match the existing column names
/// so the data layer can map them without aliases.
/// </summary>
public sealed class DocumentHeader
{
    public string UID { get; init; } = string.Empty;
    public string CodigoInventarioId { get; init; } = string.Empty;
    public string CodigoDocumento { get; init; } = string.Empty;
    public string? EstacionId { get; init; }
    public string NumeroDocumento { get; init; } = string.Empty;
    public DateTime? FechaDocumento { get; init; }
    public string CodigoInventarioIdOrigen { get; init; } = string.Empty;
    public string? CodigoInventarioIdDestino { get; init; }
    public DateTime? FechaRecibido { get; init; }
    public string? UsuarioRecibido { get; init; }
    public DateTime? FechaFinLectura { get; init; }
    public string? UsuarioFinLectura { get; init; }
    public string? Clave { get; init; }
    public DateTime? FechaCargue { get; init; }
    public string? UsuarioCargue { get; init; }
    public string? CodigoDocumentoOrigen { get; init; }
    public string? NumeroDocumentoOrigen { get; init; }
    public string? ConceptoId { get; init; }
    public string? Descripcion { get; init; }
    public string? TipoIdentificacionId { get; init; }
    public string? ClienteDocumento { get; init; }
    public string? Estado { get; init; }
    public decimal? ValorDocumento { get; init; }
    public decimal? IvaDocumento { get; init; }
    public string? MonedaId { get; init; }
    public DateTime? FechaVencimiento { get; init; }
    public string? Complementarios { get; init; }
    public string? TipoContribuyente { get; init; }
    public string? RegistroMercantil { get; init; }
    public string? ActividadComercial { get; init; }
    public bool? Diplomatico { get; init; }
    public decimal TotalUnidades { get; init; }
    public int TotalRegistros { get; init; }
    public int? TotalCajas { get; init; }
    public string? UsuarioCrea { get; init; }
    public DateTime? FechaCrea { get; init; }
    public string? UsuarioModifica { get; init; }
    public DateTime? FechaModifica { get; init; }
    public string? UsuarioAutoriza { get; init; }
    public int? Procesado { get; init; }
    public int? CopiaSalida { get; init; }
    public long? TurnoId { get; init; }
    public int? EnviadoSap { get; init; }
    public int? RecibidoCar { get; init; }
    public int? Compensado { get; init; }
    public string? SubTipoDocumento { get; init; }
    public string? SubTipoDocumentoOrigen { get; init; }
    public string? CodigoSAPClienteEntidad { get; init; }
    public string? PedidoSAP { get; init; }
    public string? Resolucion { get; init; }
    public int? EnviadoSapX { get; init; }
    public string? SerialBIOS { get; init; }
    public DateTime? FechaRegistro { get; init; }
    public string? DocumentoReferencia { get; init; }
    public string? DescAnulacion { get; init; }
    public string? Contingencia { get; init; }
    public string? LecturaCedula { get; init; }
    public decimal? ValorCAC { get; init; }
    public string? TipoContingencia { get; init; }
    public string? UsuarioAutoriza2 { get; init; }
}
