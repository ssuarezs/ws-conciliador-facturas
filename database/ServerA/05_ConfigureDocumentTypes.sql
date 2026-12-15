-- Server A: document codes that go to the outbox (invoices).
-- Replace the sample values with the real CodigoDocumento values, then run.
-- Changes take effect right away; no worker restart needed.

/*
INSERT INTO dbo.OutboxConciliacionBTipoDocumento (CodigoDocumento, Descripcion)
SELECT v.CodigoDocumento, v.Descripcion
FROM (VALUES
        ('FAC', 'Factura de venta')
     ) AS v (CodigoDocumento, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.OutboxConciliacionBTipoDocumento AS t
                  WHERE t.CodigoDocumento = v.CodigoDocumento);
*/

SELECT CodigoDocumento, Descripcion FROM dbo.OutboxConciliacionBTipoDocumento;
