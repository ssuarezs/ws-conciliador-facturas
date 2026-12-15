# Invoice Reconciliation Worker (Server A → Server B)

A .NET 8 Worker Service that finds invoices that reached Server A but did not fully reach Server B, and repairs them. It uses the **Outbox pattern** on Server A: the POS → A flow never waits for B.

## How it works

```mermaid
flowchart LR
    POS[POS replicator] -->|INSERT| A[(Server A<br/>DocumentoCabecera<br/>DocumentoDetalleProducto)]
    A -->|AFTER INSERT trigger| O[(OutboxConciliacionB)]
    W[Worker Service] -->|1. usp_OutboxConciliacionB_TomarLote| O
    W -->|2. usp_ConciliacionB_DetectarInconsistencias| B[(Server B)]
    W -->|3. one transaction per UID<br/>INSERT ... IF NOT EXISTS| B
    W -->|4. usp_OutboxConciliacionB_MarcarProcesados| O
```

1. **Trigger (Server A)**: when a header with a configured invoice code is inserted, it writes the UID to `OutboxConciliacionB` as `Pendiente`.
2. **Claim (Server A)**: `usp_OutboxConciliacionB_TomarLote` takes up to `BatchSize` pending UIDs whose detail count equals `TotalRegistros`. It returns 2 result sets: the headers and their details.
3. **Detect (Server B)**: `usp_ConciliacionB_DetectarInconsistencias` gets the UIDs (table-valued parameter) and returns only the inconsistent ones, plus the `ItemId` values B already has:
   | Case | Header in B | Details in B | Repair |
   |---|---|---|---|
   | 3.1 Missing document | no | 0 | insert header + all details |
   | 3.2 Incomplete details | yes | fewer than `TotalRegistros` | insert missing details |
   | 3.3 Missing header | no | 1 or more | insert header + missing details |
4. **Repair (Server B)**: one **unit of work** (transaction) per UID. Every insert checks first (`IF NOT EXISTS` / `WHERE NOT EXISTS` with `UPDLOCK, HOLDLOCK`), so a duplicate key cannot happen. Rows already in B are never changed (insert-only).
5. **Close (Server A)**: all handled UIDs are marked `Procesado` in one call, with the inconsistency type that was fixed (`0` = none).

When a batch is full, the next one starts right away (near real time). When the outbox is empty, the worker waits `PollingIntervalSeconds`.

### Insert order from the POS

The trigger only fires on the header insert and does not read the details:

- **Details first, header last**: the document is ready as soon as the trigger fires.
- **Header first, details later**: the outbox row waits. The claim procedure only takes it when `COUNT(details) = TotalRegistros`.

### Low locking (SQL Server Standard)

- The claim uses `READPAST` on the outbox and on the document tables. It never waits on the POS replicator: a document still being written looks incomplete and is taken later.
- Outbox updates use `ROWLOCK`. The outbox primary key uses `IGNORE_DUP_KEY`, so the trigger can never fail the replicator's insert.
- B transactions hold one document only, in one round trip for the header and one for all missing details (table-valued parameter).
- String parameters are sent as `varchar`, not `nvarchar`, so UID lookups stay index seeks.
- The purge and the "incomplete" marking run in blocks of 4,000 rows (below the 5,000-lock escalation point), with a pause between blocks.
- Optional but recommended on both databases: `ALTER DATABASE ... SET READ_COMMITTED_SNAPSHOT ON` so readers never block writers.

## Outbox states

| Estado | Name | Meaning |
|---|---|---|
| 0 | Pendiente | Waiting, or waiting for its next retry (`FechaProximoIntento`) |
| 1 | EnProceso | Claimed by the worker. If the worker dies, it is claimed again after `LeaseSeconds` |
| 2 | Procesado | Done. `TipoInconsistencia` says what was fixed. Purged after `RetentionDays` |
| 3 | Error | Failed `MaximumAttempts` times. Needs review |
| 4 | Incompleto | Details in A never matched `TotalRegistros` within `IncompleteAfterHours`. Needs review |

**Retries**: a document that fails to repair is retried with exponential backoff (`BackoffBaseSeconds × 2^attempts`, capped at `BackoffMaximumSeconds`). If Server B is down, the whole batch is released **without** counting an attempt, so an outage does not push documents to `Error`.

**Queue again** after fixing the cause:

```sql
EXEC dbo.usp_OutboxConciliacionB_Reencolar @Estado = 3;                 -- all Error rows
EXEC dbo.usp_OutboxConciliacionB_Reencolar @Estado = 4, @UID = 'ABC';   -- one Incompleto row
```

## Project structure

```
database/
  ServerA/  01_OutboxTables  02_Types  03_Trigger  04_Procedures  05_ConfigureDocumentTypes  06_SeedOutbox
  ServerB/  01_Types  02_Procedures
src/
  InvoiceReconciliation.Domain          Entities + repository interfaces (no dependencies)
  InvoiceReconciliation.Application     Business rules: DocumentReconciliationService, OutboxMaintenanceService
  InvoiceReconciliation.Infrastructure  Dapper + Microsoft.Data.SqlClient repositories, unit of work
  InvoiceReconciliation.Worker          Windows Service host, background workers, configuration
```

Repositories are split by server:

- `ISourceOutboxRepository`: Server A (outbox).
- `IDestinationDocumentRepository`: Server B, read side.
- `IDestinationUnitOfWork` / `IDestinationDocumentWriteRepository`: Server B, write side, one transaction per document.

`DocumentHeader` and `DocumentDetail` keep the existing Spanish column names as property names, so Dapper maps them with no aliases.

## Setup

### 1. Databases (SQL Server 2012+)

Run in this order:

**Server A**
1. `database/ServerA/01_OutboxTables.sql`
2. `database/ServerA/02_Types.sql`
3. `database/ServerA/03_Trigger.sql`
4. `database/ServerA/04_Procedures.sql`
5. `database/ServerA/05_ConfigureDocumentTypes.sql`: put the real invoice `CodigoDocumento` values here. **Without rows in this table the trigger queues nothing.**
6. Optional: `database/ServerA/06_SeedOutbox.sql` to queue documents created before the trigger existed.

**Server B**
1. `database/ServerB/01_Types.sql`
2. `database/ServerB/02_Procedures.sql`

All scripts can be run again safely.

### 2. Permissions for the service account

```sql
-- Server A
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_TomarLote         TO [service_account];
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_MarcarProcesados  TO [service_account];
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_RegistrarFallo    TO [service_account];
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_LiberarLote       TO [service_account];
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_MarcarIncompletos TO [service_account];
GRANT EXECUTE ON dbo.usp_OutboxConciliacionB_Purgar            TO [service_account];
GRANT EXECUTE ON TYPE::dbo.OutboxUidType                       TO [service_account];
GRANT EXECUTE ON TYPE::dbo.OutboxResultadoConciliacionType     TO [service_account];

-- Server B
GRANT EXECUTE ON dbo.usp_ConciliacionB_DetectarInconsistencias TO [service_account];
GRANT EXECUTE ON TYPE::dbo.DocumentoEsperadoType               TO [service_account];
GRANT EXECUTE ON TYPE::dbo.DocumentoDetalleProductoType        TO [service_account];
GRANT SELECT, INSERT ON dbo.DocumentoCabecera                  TO [service_account];
GRANT SELECT, INSERT ON dbo.DocumentoDetalleProducto           TO [service_account];
```

### 3. Configuration (`appsettings.json`)

| Setting | Default | Meaning |
|---|---|---|
| `ConnectionStrings:ServerA` / `ServerB` | | Connection strings |
| `Database:CommandTimeoutSeconds` | 30 | SQL command timeout |
| `Reconciliation:BatchSize` | 200 | Documents per batch |
| `Reconciliation:PollingIntervalSeconds` | 2 | Wait when the outbox is empty |
| `Reconciliation:ReconciliationDelaySeconds` | 60 | Minimum age of an outbox row before it is checked, so the normal POS → B replication can land first |
| `Reconciliation:LeaseSeconds` | 300 | How long a claimed row stays reserved |
| `Reconciliation:MaximumAttempts` | 10 | Failures before `Error` |
| `Reconciliation:BackoffBaseSeconds` / `BackoffMaximumSeconds` | 10 / 3600 | Retry delay |
| `Reconciliation:ServerUnavailableDelaySeconds` | 30 | Wait when A or B cannot be reached |
| `OutboxMaintenance:IntervalMinutes` | 60 | How often purge and incomplete marking run |
| `OutboxMaintenance:RetentionDays` | 7 | Age of `Procesado` rows before purge |
| `OutboxMaintenance:BlockSize` | 4000 | Rows per block (max 4999) |
| `OutboxMaintenance:DelayBetweenBlocksMilliseconds` | 200 | Pause between blocks |
| `OutboxMaintenance:IncompleteAfterHours` | 24 | Age before a never-complete row becomes `Incompleto` |

Invalid values stop the service at start-up.

### 4. Install as a Windows Service

```powershell
dotnet publish src/InvoiceReconciliation.Worker -c Release -r win-x64 --self-contained false -o C:\Services\InvoiceReconciliation

New-EventLog -LogName Application -Source InvoiceReconciliation.Worker   # once, as admin

sc.exe create InvoiceReconciliation binPath= "C:\Services\InvoiceReconciliation\InvoiceReconciliation.Worker.exe" start= delayed-auto obj= "DOMAIN\service_account" password= "..."
sc.exe failure InvoiceReconciliation reset= 86400 actions= restart/60000/restart/60000/restart/60000
sc.exe start InvoiceReconciliation
```

Logs go to the Windows Event Log (Application). Warnings and errors from all sources, and information from this service.

## Monitoring

```sql
-- Queue status
SELECT Estado, COUNT(*) AS Documentos, MIN(FechaInsercion) AS MasAntiguo
FROM dbo.OutboxConciliacionB WITH (NOLOCK)
GROUP BY Estado;

-- What was repaired today
SELECT TipoInconsistencia, COUNT(*) AS Documentos
FROM dbo.OutboxConciliacionB WITH (NOLOCK)
WHERE Estado = 2 AND FechaProcesado >= CAST(GETDATE() AS date)
GROUP BY TipoInconsistencia;

-- Rows that need review
SELECT UID, CodigoDocumento, Estado, Intentos, UltimoError, FechaInsercion
FROM dbo.OutboxConciliacionB WITH (NOLOCK)
WHERE Estado IN (3, 4);
```

## Notes

- **Race with the POS → B replicator**: if the worker inserts a document in B before the POS replicator does, the replicator may get a duplicate key on B. `ReconciliationDelaySeconds` gives the normal flow time to finish first. Raise it if the replicator is often slow.
- Only inserts are synced. Later changes in A (for example a voided invoice) are not copied to B.
- Running more than one worker instance is safe: the claim uses `UPDLOCK, READPAST`, so two instances never take the same row.
