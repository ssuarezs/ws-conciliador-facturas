-- Server A: outbox procedures. Compatible with SQL Server 2012+ (no CREATE OR ALTER).
-- Estado values: 0 = Pendiente, 1 = EnProceso, 2 = Procesado, 3 = Error, 4 = Incompleto

----------------------------------------------------------------------------------------------
-- Claims a batch of pending documents that are fully replicated from the POS
-- (COUNT(details) = TotalRegistros) and returns two result sets:
--   1) the headers   2) their details.
-- READPAST skips rows locked by the POS replicator or another worker, so this never waits:
-- a document still being written looks incomplete and is taken in a later cycle.
-- A claimed row stays EnProceso until @SegundosBloqueo passes; if the worker dies, the row
-- is claimed again after that.
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_TomarLote', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_TomarLote;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_TomarLote
    @TamanoLote      int,
    @SegundosBloqueo int,
    @SegundosRetraso int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Ahora datetime = GETDATE();
    DECLARE @Lote TABLE (UID varchar(16) NOT NULL PRIMARY KEY);

    WITH Candidatos AS (
        SELECT TOP (@TamanoLote) o.UID, o.Estado, o.FechaProximoIntento
        FROM dbo.OutboxConciliacionB AS o WITH (ROWLOCK, UPDLOCK, READPAST)
        WHERE o.Estado IN (0, 1)
          AND o.FechaProximoIntento <= @Ahora
          AND o.FechaInsercion <= DATEADD(SECOND, -@SegundosRetraso, @Ahora)
          AND EXISTS (
                SELECT 1
                FROM dbo.DocumentoCabecera AS c WITH (READPAST)
                WHERE c.UID = o.UID
                  AND c.TotalRegistros = (SELECT COUNT(*)
                                          FROM dbo.DocumentoDetalleProducto AS d WITH (READPAST)
                                          WHERE d.UID = o.UID))
        ORDER BY o.FechaProximoIntento
    )
    UPDATE Candidatos
    SET Estado = 1,
        FechaProximoIntento = DATEADD(SECOND, @SegundosBloqueo, @Ahora)
    OUTPUT inserted.UID INTO @Lote (UID);

    SELECT c.UID, c.CodigoInventarioId, c.CodigoDocumento, c.EstacionId, c.NumeroDocumento, c.FechaDocumento,
           c.CodigoInventarioIdOrigen, c.CodigoInventarioIdDestino, c.FechaRecibido, c.UsuarioRecibido,
           c.FechaFinLectura, c.UsuarioFinLectura, c.Clave, c.FechaCargue, c.UsuarioCargue,
           c.CodigoDocumentoOrigen, c.NumeroDocumentoOrigen, c.ConceptoId, c.Descripcion,
           c.TipoIdentificacionId, c.ClienteDocumento, c.Estado, c.ValorDocumento, c.IvaDocumento,
           c.MonedaId, c.FechaVencimiento, c.Complementarios, c.TipoContribuyente, c.RegistroMercantil,
           c.ActividadComercial, c.Diplomatico, c.TotalUnidades, c.TotalRegistros, c.TotalCajas,
           c.UsuarioCrea, c.FechaCrea, c.UsuarioModifica, c.FechaModifica, c.UsuarioAutoriza,
           c.Procesado, c.CopiaSalida, c.TurnoId, c.EnviadoSap, c.RecibidoCar, c.Compensado,
           c.SubTipoDocumento, c.SubTipoDocumentoOrigen, c.CodigoSAPClienteEntidad, c.PedidoSAP,
           c.Resolucion, c.EnviadoSapX, c.SerialBIOS, c.FechaRegistro, c.DocumentoReferencia,
           c.DescAnulacion, c.Contingencia, c.LecturaCedula, c.ValorCAC, c.TipoContingencia,
           c.UsuarioAutoriza2
    FROM dbo.DocumentoCabecera AS c
    INNER JOIN @Lote AS l ON l.UID = c.UID;

    SELECT d.UID, d.ItemId, d.ProductoId, d.Cantidad, d.PVEtiqueta, d.IvaPorcentaje, d.AreaInventarioId,
           d.CajaEmpaqueId, d.PorcentajeDescuento, d.PoliticaDescuentoId, d.IndicadorRegistro,
           d.CodigoVendedor, d.ReteIvaPorcentaje, d.DetalleDescuento, d.ConceptoDescuentoId,
           d.UsuarioDescuento, d.ObsDescuento, d.PvGravado, d.PvBase, d.IvaMonto, d.MontoDescuento,
           d.CodigoEAN, d.LoteId, d.SerialId, d.MontoDescuentoCAC
    FROM dbo.DocumentoDetalleProducto AS d
    INNER JOIN @Lote AS l ON l.UID = d.UID
    ORDER BY d.UID, d.ItemId;
END
GO

----------------------------------------------------------------------------------------------
-- Marks reconciled documents as Procesado and stores which inconsistency was fixed.
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_MarcarProcesados', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_MarcarProcesados;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_MarcarProcesados
    @Resultados dbo.OutboxResultadoConciliacionType READONLY
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE o
    SET Estado = 2,
        FechaProcesado = GETDATE(),
        TipoInconsistencia = r.TipoInconsistencia,
        UltimoError = NULL
    FROM dbo.OutboxConciliacionB AS o WITH (ROWLOCK)
    INNER JOIN @Resultados AS r ON r.UID = o.UID;
END
GO

----------------------------------------------------------------------------------------------
-- Records a failed attempt. Retries with exponential backoff; after @MaximoIntentos the row
-- goes to Error for manual review.
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_RegistrarFallo', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_RegistrarFallo;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_RegistrarFallo
    @UID                   varchar(16),
    @Error                 varchar(1000),
    @MaximoIntentos        int,
    @SegundosBackoffBase   int,
    @SegundosBackoffMaximo int
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.OutboxConciliacionB WITH (ROWLOCK)
    SET Intentos = Intentos + 1,
        UltimoError = @Error,
        Estado = CASE WHEN Intentos + 1 >= @MaximoIntentos THEN 3 ELSE 0 END,
        FechaProximoIntento = DATEADD(SECOND,
            CASE
                WHEN Intentos >= 15 THEN @SegundosBackoffMaximo
                WHEN @SegundosBackoffBase * POWER(2, Intentos) > @SegundosBackoffMaximo THEN @SegundosBackoffMaximo
                ELSE @SegundosBackoffBase * POWER(2, Intentos)
            END,
            GETDATE())
    WHERE UID = @UID;
END
GO

----------------------------------------------------------------------------------------------
-- Gives a claimed batch back without counting an attempt (used when Server B is down).
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_LiberarLote', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_LiberarLote;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_LiberarLote
    @Uids          dbo.OutboxUidType READONLY,
    @SegundosEspera int
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE o
    SET Estado = 0,
        FechaProximoIntento = DATEADD(SECOND, @SegundosEspera, GETDATE())
    FROM dbo.OutboxConciliacionB AS o WITH (ROWLOCK)
    INNER JOIN @Uids AS u ON u.UID = o.UID
    WHERE o.Estado = 1;
END
GO

----------------------------------------------------------------------------------------------
-- Marks one block of pending documents whose details never became complete as Incompleto.
-- Returns the number of rows changed; the worker calls it again until it returns less than
-- @TamanoBloque.
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_MarcarIncompletos', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_MarcarIncompletos;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_MarcarIncompletos
    @HorasLimite  int,
    @TamanoBloque int
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE TOP (@TamanoBloque) o
    SET Estado = 4,
        UltimoError = 'Details in Server A never matched TotalRegistros.'
    FROM dbo.OutboxConciliacionB AS o WITH (ROWLOCK, READPAST)
    WHERE o.Estado = 0
      AND o.FechaInsercion < DATEADD(HOUR, -@HorasLimite, GETDATE())
      AND NOT EXISTS (
            SELECT 1
            FROM dbo.DocumentoCabecera AS c
            WHERE c.UID = o.UID
              AND c.TotalRegistros = (SELECT COUNT(*)
                                      FROM dbo.DocumentoDetalleProducto AS d
                                      WHERE d.UID = o.UID));

    SELECT @@ROWCOUNT AS FilasAfectadas;
END
GO

----------------------------------------------------------------------------------------------
-- Deletes one block of processed rows older than @DiasRetencion. Error and Incompleto rows
-- are never purged. Keep @TamanoBloque under 5000 so SQL Server does not escalate to a
-- table lock.
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_Purgar', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_Purgar;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_Purgar
    @DiasRetencion int,
    @TamanoBloque  int
AS
BEGIN
    SET NOCOUNT ON;

    DELETE TOP (@TamanoBloque)
    FROM dbo.OutboxConciliacionB WITH (ROWLOCK, READPAST)
    WHERE Estado = 2
      AND FechaProcesado < DATEADD(DAY, -@DiasRetencion, GETDATE());

    SELECT @@ROWCOUNT AS FilasAfectadas;
END
GO

----------------------------------------------------------------------------------------------
-- Manual operation: puts Error (3) or Incompleto (4) rows back to Pendiente.
-- Example: EXEC dbo.usp_OutboxConciliacionB_Reencolar @Estado = 3;
--          EXEC dbo.usp_OutboxConciliacionB_Reencolar @Estado = 4, @UID = 'ABC123';
----------------------------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.usp_OutboxConciliacionB_Reencolar', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_OutboxConciliacionB_Reencolar;
GO
CREATE PROCEDURE dbo.usp_OutboxConciliacionB_Reencolar
    @Estado tinyint,
    @UID    varchar(16) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Estado NOT IN (3, 4)
    BEGIN
        RAISERROR('Only Error (3) or Incompleto (4) rows can be queued again.', 16, 1);
        RETURN;
    END

    UPDATE dbo.OutboxConciliacionB
    SET Estado = 0,
        Intentos = 0,
        FechaProximoIntento = GETDATE(),
        UltimoError = NULL
    WHERE Estado = @Estado
      AND (@UID IS NULL OR UID = @UID);

    SELECT @@ROWCOUNT AS FilasAfectadas;
END
GO
