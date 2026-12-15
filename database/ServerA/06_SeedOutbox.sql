-- Server A (optional, one time): queues documents created before the trigger existed,
-- so the worker can check them against Server B. Inserts in blocks to keep locks short.
-- Set @Desde and @Hasta, then run in a low-traffic window.

DECLARE @Desde        smalldatetime = '2026-01-01';
DECLARE @Hasta        smalldatetime = GETDATE();
DECLARE @TamanoBloque int = 4000;
DECLARE @Filas        int = 1;

WHILE @Filas > 0
BEGIN
    INSERT INTO dbo.OutboxConciliacionB (UID, CodigoDocumento, FechaInsercion, Estado, Intentos, FechaProximoIntento)
    SELECT TOP (@TamanoBloque) c.UID, c.CodigoDocumento, GETDATE(), 0, 0, GETDATE()
    FROM dbo.DocumentoCabecera AS c
    INNER JOIN dbo.OutboxConciliacionBTipoDocumento AS t ON t.CodigoDocumento = c.CodigoDocumento
    WHERE c.FechaDocumento >= @Desde
      AND c.FechaDocumento <  @Hasta
      AND NOT EXISTS (SELECT 1 FROM dbo.OutboxConciliacionB AS o WHERE o.UID = c.UID);

    SET @Filas = @@ROWCOUNT;
    WAITFOR DELAY '00:00:00.200';
END
GO
