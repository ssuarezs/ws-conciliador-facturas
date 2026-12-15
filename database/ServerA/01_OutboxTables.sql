-- Server A: outbox tables. Compatible with SQL Server 2012+.
-- Estado values: 0 = Pendiente, 1 = EnProceso, 2 = Procesado, 3 = Error, 4 = Incompleto

IF OBJECT_ID(N'dbo.OutboxConciliacionBTipoDocumento', N'U') IS NULL
BEGIN
    -- Document codes (CodigoDocumento) that the trigger sends to the outbox.
    CREATE TABLE dbo.OutboxConciliacionBTipoDocumento (
        CodigoDocumento varchar(5)   NOT NULL,
        Descripcion     varchar(100) NULL,
        CONSTRAINT PK_OutboxConciliacionBTipoDocumento PRIMARY KEY CLUSTERED (CodigoDocumento)
    );
END
GO

IF OBJECT_ID(N'dbo.OutboxConciliacionB', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OutboxConciliacionB (
        UID                 varchar(16)   NOT NULL,
        CodigoDocumento     varchar(5)    NOT NULL,
        FechaInsercion      datetime      NOT NULL CONSTRAINT DF_OutboxConciliacionB_FechaInsercion DEFAULT (GETDATE()),
        Estado              tinyint       NOT NULL CONSTRAINT DF_OutboxConciliacionB_Estado DEFAULT (0),
        Intentos            int           NOT NULL CONSTRAINT DF_OutboxConciliacionB_Intentos DEFAULT (0),
        FechaProximoIntento datetime      NOT NULL CONSTRAINT DF_OutboxConciliacionB_FechaProximoIntento DEFAULT (GETDATE()),
        FechaProcesado      datetime      NULL,
        TipoInconsistencia  tinyint       NULL, -- 0 = none, 1 = missing document, 2 = incomplete details, 3 = missing header
        UltimoError         varchar(1000) NULL,
        -- IGNORE_DUP_KEY keeps a duplicate UID from ever failing the POS replicator's insert.
        CONSTRAINT PK_OutboxConciliacionB PRIMARY KEY CLUSTERED (UID) WITH (IGNORE_DUP_KEY = ON)
    );

    CREATE NONCLUSTERED INDEX IX_OutboxConciliacionB_Estado_FechaProximoIntento
        ON dbo.OutboxConciliacionB (Estado, FechaProximoIntento)
        INCLUDE (FechaInsercion);

    CREATE NONCLUSTERED INDEX IX_OutboxConciliacionB_Estado_FechaProcesado
        ON dbo.OutboxConciliacionB (Estado, FechaProcesado);
END
GO
