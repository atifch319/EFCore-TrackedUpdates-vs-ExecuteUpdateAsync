# Tracked Entity Updates vs ExecuteUpdateAsync

On this repository's measured 10,000-row workload, loading every matching entity before `SaveChangesAsync` took 4,040.83 ms median elapsed time and allocated 139,591,500 bytes. The same 10,000-row update with `ExecuteUpdateAsync` took 890.71 ms and allocated 64,968 bytes. This repository measures that cost with a fictional healthcare appointment-expiration workload.

**Main takeaway:** If the database can perform a set-based update, don't load thousands of entities unnecessarily.

**Supporting message:** `ExecuteUpdateAsync` is a powerful tool, not a universal replacement for `SaveChangesAsync`.

## Production scenario

A scheduling database contains appointment rows. A background job must expire overdue pending appointments for one clinic:

- only `Pending`
- only `AppointmentDate` before a UTC cutoff
- only the selected clinic
- never completed, canceled, already expired, or soft-deleted rows
- set `AppointmentStatus` and `UpdatedAtUtc`

All data is synthetic.

## Architecture

### Before: tracked updates

```mermaid
flowchart LR
    Job[Expire job] --> Select[EF Core SELECT]
    Select --> Materialize[Materialize 10000 entities]
    Materialize --> Tracker[Change tracker]
    Tracker --> Save[SaveChangesAsync]
    Save --> Batch[Batched per-row UPDATEs]
    Batch --> Sql[SQL Server]
```

### After: ExecuteUpdateAsync

```mermaid
flowchart LR
    Job[Expire job] --> Translate[EF Core translates predicate and setters]
    Translate --> Update[One set-based UPDATE]
    Update --> Sql[SQL Server]
    Sql --> Count[Affected row count]
```

## Representative code

Tracked:

```csharp
var appointments = await db.Appointments
    .Where(a =>
        a.ClinicId == clinicId &&
        a.AppointmentStatus == AppointmentStatus.Pending &&
        a.AppointmentDate < cutoff &&
        !a.IsDeleted)
    .ToListAsync(cancellationToken);

foreach (var appointment in appointments)
{
    appointment.AppointmentStatus = AppointmentStatus.Expired;
    appointment.UpdatedAtUtc = updatedAtUtc;
}

await db.SaveChangesAsync(cancellationToken);
```

Set-based:

```csharp
var affectedRows = await db.Appointments
    .Where(a =>
        a.ClinicId == clinicId &&
        a.AppointmentStatus == AppointmentStatus.Pending &&
        a.AppointmentDate < cutoff &&
        !a.IsDeleted)
    .ExecuteUpdateAsync(setters => setters
        .SetProperty(a => a.AppointmentStatus, AppointmentStatus.Expired)
        .SetProperty(a => a.UpdatedAtUtc, updatedAtUtc),
        cancellationToken);
```

## Actual generated SQL

Tracked `SELECT`:

```sql
SELECT [a].[AppointmentId], [a].[AppointmentDate], [a].[AppointmentStatus], [a].[AppointmentTypeId], [a].[ClinicId], [a].[CreatedAtUtc], [a].[IsDeleted], [a].[Notes], [a].[PatientId], [a].[ProviderId], [a].[RowVersion], [a].[UpdatedAtUtc], [a].[VisitReason]
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)
```

Tracked per-row update inside a batch of 42:

```sql
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p0, [UpdatedAtUtc] = @p1
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p2 AND [RowVersion] = @p3;
```

`ExecuteUpdateAsync`:

```sql
UPDATE [a]
SET [a].[AppointmentStatus] = @p,
    [a].[UpdatedAtUtc] = @p3
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)
```

## Measured environment

| Item | Value |
| --- | --- |
| CPU | Intel Core i7-8550U, 4 cores / 8 threads |
| RAM | 24 GB class laptop, 25,634,836,480 bytes reported |
| OS | Windows 11 Pro 10.0.26300 |
| SDK / runtime | .NET 11.0.100 / .NET 11.0.0 |
| EF Core | 11.0.1 |
| SQL Server | 2025 Enterprise Developer, 17.0.5075.4, compatibility level 170 |
| Database | `EFCoreBulkUpdateDemo`, 1,000,000 synthetic rows |

Host SQL Server 2022 was present, but measurements used the SQL Server 2025 container on port 14336.

## Primary results: 1,000,000 rows, 10,000 matching rows

Each primary scenario used 3 warm-up executions and 10 measured executions per strategy. Warm-up timings were discarded. With 10 measured samples, the median is the average of the 5th and 6th values after sorting.

Allocated-byte figures are process-wide `GC.GetTotalAllocatedBytes(precise: true)` deltas for the measured operation. They include measurement and interceptor overhead. They are not BenchmarkDotNet MemoryDiagnoser results.

| Metric | Tracked update | ExecuteUpdateAsync |
| --- | ---: | ---: |
| Matching / affected rows | 10,000 / 10,000 | 10,000 / 10,000 |
| Median elapsed time | 4,040.83 ms | 890.71 ms |
| Median allocated bytes | 139,591,500 | 64,968 |
| Median process working set | 140,902,400 | 123,101,184 |
| Materialized / tracked entities | 10,000 / 10,000 | 0 / 0 |
| SELECT statements | 1 | 0 |
| UPDATE statements | 10,000 | 1 |
| DbCommand executions | 240 | 1 |

```mermaid
xychart-beta
    title "Median elapsed time, 10000 matching rows"
    x-axis [Tracked, ExecuteUpdate, RawSql]
    y-axis "Milliseconds" 0 --> 4500
    bar [4040.83, 890.71, 1049.38]
```

Calculated from those medians:

- **4.54 times** as much elapsed time for the tracked path
- **77.96%** less elapsed time with `ExecuteUpdateAsync`
- **99.95%** fewer allocated bytes
- **99.58%** fewer `DbCommand` executions

The command-count reduction is larger than the latency reduction. Batching already reduced 10,000 updates to 240 commands.

Raw SQL median on the same scenario was 1,049.38 ms. Parameterized raw SQL remained competitive with `ExecuteUpdateAsync`.

Both strategies updated the same 10,000 appointment IDs on the 1,000,000-row table. The stored 10,000-row check did not compare every business column.

These results show `ExecuteUpdateAsync` faster than tracked updates on this workload. They are not proof that `ExecuteUpdateAsync` is universally faster.

## Update size on 1,000,000 rows

Compare strategies only within the same matching-row count.

| Matching rows | Tracked ms | ExecuteUpdate ms | Raw SQL ms |
| ---: | ---: | ---: | ---: |
| 100 | 308.95 | 73.63 | 64.47 |
| 1,000 | 517.22 | 181.27 | 162.53 |
| 10,000 | 4,040.83 | 890.71 | 1,049.38 |
| 50,000 | 19,486.43 | 4,168.06 | 4,238.87 |

On 100 and 1,000 matching rows, parameterized raw SQL had a lower median than `ExecuteUpdateAsync`: 64.47 ms versus 73.63 ms, and 162.53 ms versus 181.27 ms. `ExecuteUpdateAsync` was faster than tracked updates at every measured matching-row count in this remeasurement. `ExecuteUpdateAsync` is not universally faster.

## Tests

```text
total: 30
failed: 0
succeeded: 30
skipped: 0
```

6 unit tests and 24 SQL Server integration tests passed. EF Core InMemory was not used.

## Production tradeoffs

- Tracked `SaveChangesAsync` applied `RowVersion` checks automatically. `ExecuteUpdateAsync` did not.
- A stale tracked entity later threw `DbUpdateConcurrencyException` after a set-based update because this model uses `RowVersion`.
- SaveChanges audit interceptors did not run for `ExecuteUpdateAsync`. `UpdatedAtUtc` had to be set explicitly.
- Two `ExecuteUpdateAsync` calls were not atomic unless an explicit transaction was used.
- Soft-delete query filters appeared in the generated `UPDATE`.
- The set-based update still paid index-maintenance cost because `AppointmentStatus` is an index key.
- A later 50,000-row diagnostic sample had a chunked update at 5,951.66 ms and one set-based update at 6,489.21 ms. An earlier same-day sample had the opposite order.

## Run locally

```powershell
docker compose up -d
$env:APPOINTMENT_SQL_CONNECTION = "Server=localhost,14336;Database=EFCoreBulkUpdateDemo;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;Encrypt=True"
dotnet build -c Release
dotnet test -c Release
dotnet run --project .\benchmarks\AppointmentUpdate.IntegrationRunner -c Release -- primary
dotnet run --project .\benchmarks\AppointmentUpdate.IntegrationRunner -c Release -- full
$env:ASPNETCORE_ENVIRONMENT = "Demo"
dotnet run --project .\src\AppointmentUpdate.Api -c Release
```

Docker Compose starts SQL Server 2025. Port 14336 is used because 1433 and 14333 were already occupied on the measurement machine.

Example request:

```http
POST /api/appointments/expire/set-based
Content-Type: application/json

{
  "clinicId": 10,
  "cutoffUtc": "2026-12-01T00:00:00Z"
}
```

The demo API accepts only the trusted clinic id `10`. Reset is available only in Development or Demo.

## Artifacts

- [Generated SQL](artifacts/generated-sql/)
- [Benchmark CSVs](artifacts/integration-benchmarks/)
- [Execution plans](artifacts/execution-plans/)
- [SQL Server diagnostics](artifacts/sql-server-diagnostics/)
- [Result equivalence](artifacts/result-equivalence/)
- [Environment](artifacts/environment/)
- [BenchmarkDotNet blocker](artifacts/benchmarkdotnet/BLOCKED.md)

## Known limitations

- BenchmarkDotNet 0.15.8 does not recognize .NET 11, so MemoryDiagnoser results are unavailable.
- Optional 5,000,000-row and 100,000-matching-row runs were not executed.
- Extended Events lock tracing was not executed.
- Working-set figures are process snapshots, not retained managed-heap measurements.
- Allocated-byte figures are process-wide `GC.GetTotalAllocatedBytes` deltas. They include measurement and interceptor overhead.
- Results are from one laptop and one SQL Server container. They are evidence, not a universal ranking.

## Documentation

- [Production problem](docs/ProductionProblem.md)
- [Tracked updates](docs/TrackedUpdates.md)
- [ExecuteUpdateAsync](docs/ExecuteUpdateAsync.md)
- [Change tracking](docs/ChangeTracking.md)
- [Optimistic concurrency](docs/OptimisticConcurrency.md)
- [Audit and domain events](docs/AuditAndDomainEvents.md)
- [Transactions](docs/Transactions.md)
- [Benchmark methodology](docs/BenchmarkMethodology.md)
- [Performance results](docs/PerformanceResults.md)
- [Version compatibility](docs/VersionCompatibility.md)
- [Production best practices](docs/ProductionBestPractices.md)

## Official references

- https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete
- https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating
- https://learn.microsoft.com/en-us/ef/core/change-tracking/
- https://learn.microsoft.com/en-us/ef/core/saving/concurrency
- https://learn.microsoft.com/en-us/ef/core/saving/transactions
- https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors
- https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-7.0/whatsnew
- https://learn.microsoft.com/en-us/ef/core/querying/filters
