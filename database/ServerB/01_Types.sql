-- Server B: table types used by the worker. Compatible with SQL Server 2012+.
-- Run before 02_Procedures.sql.

IF TYPE_ID(N'dbo.DocumentoEsperadoType') IS NULL
    CREATE TYPE dbo.DocumentoEsperadoType AS TABLE (
        UID            varchar(16) NOT NULL PRIMARY KEY,
        TotalRegistros int         NOT NULL
    );
GO

-- Same columns, in the same order, as dbo.DocumentoDetalleProducto.
IF TYPE_ID(N'dbo.DocumentoDetalleProductoType') IS NULL
    CREATE TYPE dbo.DocumentoDetalleProductoType AS TABLE (
        UID                 varchar(16)    NOT NULL,
        ItemId              smallint       NOT NULL,
        ProductoId          varchar(20)    NOT NULL,
        Cantidad            numeric(10, 2) NOT NULL,
        PVEtiqueta          numeric(18, 3) NOT NULL,
        IvaPorcentaje       numeric(6, 2)  NOT NULL,
        AreaInventarioId    varchar(3)     NULL,
        CajaEmpaqueId       varchar(20)    NULL,
        PorcentajeDescuento numeric(6, 2)  NULL,
        PoliticaDescuentoId int            NULL,
        IndicadorRegistro   char(1)        NULL,
        CodigoVendedor      varchar(20)    NULL,
        ReteIvaPorcentaje   numeric(6, 2)  NULL,
        DetalleDescuento    varchar(10)    NULL,
        ConceptoDescuentoId varchar(3)     NULL,
        UsuarioDescuento    varchar(20)    NULL,
        ObsDescuento        varchar(500)   NULL,
        PvGravado           numeric(18, 3) NULL,
        PvBase              numeric(18, 3) NULL,
        IvaMonto            numeric(18, 3) NULL,
        MontoDescuento      numeric(18, 3) NULL,
        CodigoEAN           varchar(50)    NULL,
        LoteId              varchar(10)    NULL,
        SerialId            varchar(10)    NULL,
        MontoDescuentoCAC   numeric(18, 3) NULL,
        PRIMARY KEY (UID, ItemId)
    );
GO
