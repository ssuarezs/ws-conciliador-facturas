namespace InvoiceReconciliation.Infrastructure.Persistence;

/// <summary>Column lists of the shared tables, in table order. They match the entity property names.</summary>
internal static class DocumentColumns
{
    public static readonly string[] Header =
    [
        "UID", "CodigoInventarioId", "CodigoDocumento", "EstacionId", "NumeroDocumento", "FechaDocumento",
        "CodigoInventarioIdOrigen", "CodigoInventarioIdDestino", "FechaRecibido", "UsuarioRecibido",
        "FechaFinLectura", "UsuarioFinLectura", "Clave", "FechaCargue", "UsuarioCargue",
        "CodigoDocumentoOrigen", "NumeroDocumentoOrigen", "ConceptoId", "Descripcion",
        "TipoIdentificacionId", "ClienteDocumento", "Estado", "ValorDocumento", "IvaDocumento",
        "MonedaId", "FechaVencimiento", "Complementarios", "TipoContribuyente", "RegistroMercantil",
        "ActividadComercial", "Diplomatico", "TotalUnidades", "TotalRegistros", "TotalCajas",
        "UsuarioCrea", "FechaCrea", "UsuarioModifica", "FechaModifica", "UsuarioAutoriza",
        "Procesado", "CopiaSalida", "TurnoId", "EnviadoSap", "RecibidoCar", "Compensado",
        "SubTipoDocumento", "SubTipoDocumentoOrigen", "CodigoSAPClienteEntidad", "PedidoSAP",
        "Resolucion", "EnviadoSapX", "SerialBIOS", "FechaRegistro", "DocumentoReferencia",
        "DescAnulacion", "Contingencia", "LecturaCedula", "ValorCAC", "TipoContingencia",
        "UsuarioAutoriza2",
    ];

    public static readonly string[] Detail =
    [
        "UID", "ItemId", "ProductoId", "Cantidad", "PVEtiqueta", "IvaPorcentaje", "AreaInventarioId",
        "CajaEmpaqueId", "PorcentajeDescuento", "PoliticaDescuentoId", "IndicadorRegistro",
        "CodigoVendedor", "ReteIvaPorcentaje", "DetalleDescuento", "ConceptoDescuentoId",
        "UsuarioDescuento", "ObsDescuento", "PvGravado", "PvBase", "IvaMonto", "MontoDescuento",
        "CodigoEAN", "LoteId", "SerialId", "MontoDescuentoCAC",
    ];
}
