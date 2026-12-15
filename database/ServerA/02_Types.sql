-- Server A: table types used by the worker. Run after 01 and before 04.

IF TYPE_ID(N'dbo.OutboxUidType') IS NULL
    CREATE TYPE dbo.OutboxUidType AS TABLE (
        UID varchar(16) NOT NULL PRIMARY KEY
    );
GO

IF TYPE_ID(N'dbo.OutboxResultadoConciliacionType') IS NULL
    CREATE TYPE dbo.OutboxResultadoConciliacionType AS TABLE (
        UID                varchar(16) NOT NULL PRIMARY KEY,
        TipoInconsistencia tinyint     NOT NULL
    );
GO
