-- Server B: finds which documents of a batch are inconsistent. Compatible with SQL Server 2012+.
--
-- Input: the UIDs claimed in Server A with their TotalRegistros.
-- Result set 1: one row per inconsistent document:
--   CabeceraExiste = 0 and DetallesExistentes = 0  -> case 3.1 (missing document)
--   CabeceraExiste = 1 and DetallesExistentes < TotalRegistros -> case 3.2 (incomplete details)
--   CabeceraExiste = 0 and DetallesExistentes > 0  -> case 3.3 (missing header)
-- Result set 2: the ItemId values that already exist in B for those documents, so the
-- worker only sends the missing ones.
-- Documents not in result set 1 are already consistent in B.

IF OBJECT_ID(N'dbo.usp_ConciliacionB_DetectarInconsistencias', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_ConciliacionB_DetectarInconsistencias;
GO
CREATE PROCEDURE dbo.usp_ConciliacionB_DetectarInconsistencias
    @Documentos dbo.DocumentoEsperadoType READONLY
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Inconsistentes TABLE (
        UID                varchar(16) NOT NULL PRIMARY KEY,
        CabeceraExiste     bit         NOT NULL,
        DetallesExistentes int         NOT NULL
    );

    INSERT INTO @Inconsistentes (UID, CabeceraExiste, DetallesExistentes)
    SELECT e.UID,
           CASE WHEN c.UID IS NULL THEN 0 ELSE 1 END,
           detalles.Cantidad
    FROM @Documentos AS e
    LEFT JOIN dbo.DocumentoCabecera AS c ON c.UID = e.UID
    CROSS APPLY (SELECT COUNT(*) AS Cantidad
                 FROM dbo.DocumentoDetalleProducto AS d
                 WHERE d.UID = e.UID) AS detalles
    WHERE c.UID IS NULL
       OR detalles.Cantidad < e.TotalRegistros;

    SELECT UID, CabeceraExiste, DetallesExistentes
    FROM @Inconsistentes;

    SELECT d.UID, d.ItemId
    FROM dbo.DocumentoDetalleProducto AS d
    INNER JOIN @Inconsistentes AS i ON i.UID = d.UID
    WHERE i.DetallesExistentes > 0;
END
GO
