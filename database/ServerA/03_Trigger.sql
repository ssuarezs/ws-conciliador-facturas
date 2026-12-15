-- Server A: trigger that fills the outbox.
--
-- Works whatever order the POS replicator uses:
--   * Details first, header last: the header insert fires the trigger and the
--     document is ready right away.
--   * Header first, details later: the outbox row is created now, and the claim
--     procedure only takes it once COUNT(details) = TotalRegistros.
-- The trigger does no reads on the detail table and never fails the replicator's insert.

IF OBJECT_ID(N'dbo.TR_DocumentoCabecera_OutboxConciliacionB', N'TR') IS NOT NULL
    DROP TRIGGER dbo.TR_DocumentoCabecera_OutboxConciliacionB;
GO

CREATE TRIGGER dbo.TR_DocumentoCabecera_OutboxConciliacionB
ON dbo.DocumentoCabecera
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.OutboxConciliacionB (UID, CodigoDocumento, FechaInsercion, Estado, Intentos, FechaProximoIntento)
    SELECT i.UID, i.CodigoDocumento, GETDATE(), 0, 0, GETDATE()
    FROM inserted AS i
    INNER JOIN dbo.OutboxConciliacionBTipoDocumento AS t ON t.CodigoDocumento = i.CodigoDocumento
    WHERE NOT EXISTS (SELECT 1 FROM dbo.OutboxConciliacionB AS o WHERE o.UID = i.UID);
END
GO
