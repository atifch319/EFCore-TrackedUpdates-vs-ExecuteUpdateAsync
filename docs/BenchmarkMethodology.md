# Benchmark methodology

## Environment

- CPU: Intel Core i7-8550U, 4 cores / 8 logical processors
- RAM: 25,634,836,480 bytes
- OS: Windows 11 Pro, 10.0.26300
- .NET SDK: 11.0.100
- .NET runtime: 11.0.0
- EF Core: 11.0.1
- SQL Server: 2025 Enterprise Developer Edition, 17.0.5075.4, Linux container
- Compatibility level: 170
- Recovery model: SIMPLE
- Connection: `localhost,14336`, Encrypt=True, TrustServerCertificate=True
- Command timeout: 180 seconds
- Isolation: database default with READ_COMMITTED_SNAPSHOT ON

Local SQL Server 2022 Developer Edition was installed on the host, but the requested SQL Server 2025 engine was available through Docker and was used for all measurements.

## Fairness rules

Every measured execution started from restored benchmark rows. Reset work was excluded from elapsed time. Each strategy used a fresh `DbContext`. Matching row counts were verified before each execution. Strategy order was randomized with seed `20261231`.

Primary scenarios used 3 warm-up executions and 10 measured executions.

## What was measured

The integration runner recorded elapsed time, `GC.GetTotalAllocatedBytes`, process working set, materialized entities, tracked entities, and interceptor command counts.

BenchmarkDotNet 0.15.8 could not run on .NET 11. See `artifacts/benchmarkdotnet/BLOCKED.md`. Allocation numbers in this repository are process-wide totals for the measured operation, not MemoryDiagnoser results.

SQL Server CPU and logical reads were captured separately with `SET STATISTICS IO/TIME` and actual XML plans. Those diagnostic captures were not mixed into the primary timed loop.

## Deviations

- Optional 5,000,000-row and 100,000-matching-row scenarios were not executed.
- Lock-escalation tracing with Extended Events was not executed.
- Query Store was scripted but not used as a primary measurement source.
- The first execution-plan capture failed because `SET STATISTICS XML OFF` ran while a reader was still open. The capture was fixed and rerun.
- Peak working set is the process working set after the operation, not an isolated delta.
- After API smoke tests, the primary 1,000,000-row scenarios, generated SQL, plans, STATISTICS IO/TIME, and 1,000,000-row equivalence were recaptured. Database-size and batch-size tables remain from the earlier same-day run.
