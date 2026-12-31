# Performance results

All numbers below were measured on the environment in `BenchmarkMethodology.md`. No unexecuted scenario is reported as a result.

Primary A-series numbers, generated SQL, execution plans, STATISTICS IO/TIME, and 1,000,000-row equivalence were recaptured on 2026-12-31 after the API smoke tests. Database-size and batch-size tables were measured earlier the same day on the same machine.

Each primary scenario used 3 warm-up executions and 10 measured executions per strategy. Warm-up timings were discarded. With 10 measured samples, the median is the average of the 5th and 6th values after sorting.

Allocated-byte figures are process-wide `GC.GetTotalAllocatedBytes(precise: true)` deltas for the measured operation. They include measurement and interceptor overhead. They are not BenchmarkDotNet MemoryDiagnoser results.

## Primary table: 1,000,000 rows, 10,000 matching rows

| Metric | Tracked update | ExecuteUpdateAsync |
| --- | ---: | ---: |
| Matching rows | 10,000 | 10,000 |
| Verified affected rows | 10,000 | 10,000 |
| Median elapsed time | 4,040.83 ms | 890.71 ms |
| Elapsed-time standard deviation | 630.86 ms | 310.01 ms |
| Median allocated bytes | 139,591,500 | 64,968 |
| Median process working set | 140,902,400 | 123,101,184 |
| Materialized entities | 10,000 | 0 |
| Tracked entities | 10,000 | 0 |
| SELECT statements | 1 | 0 |
| UPDATE statements | 10,000 | 1 |
| DbCommand executions | 240 | 1 |
| SQL Server CPU, diagnostic UPDATE | captured separately | 538 ms |
| Logical reads, diagnostic full SELECT / set-based UPDATE | 18,337 SELECT reads | 64,632 UPDATE reads |

Parameterized raw SQL on the same scenario: median 1,049.38 ms, 55,744 allocated bytes, 1 command.

Both primary strategies updated the same 10,000 appointment IDs. That stored check confirmed matching IDs for the expired set. Remaining eligible rows, other clinics, soft-deleted rows, and completed rows were unchanged. The snapshot did not compare every business column. See `artifacts/result-equivalence/primary-1000000-10000.json`.

## Update-size table, 1,000,000-row database

Each row is a separate matching-row count. Results are compared only within the same affected-row count.

| Affected rows | Tracked median ms | ExecuteUpdate median ms | Raw SQL median ms | Allocation difference | Command-count difference |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 100 | 308.95 | 73.63 | 64.47 | 1,408,928 bytes | 3 |
| 1,000 | 517.22 | 181.27 | 162.53 | 13,954,096 bytes | 24 |
| 10,000 | 4,040.83 | 890.71 | 1,049.38 | 139,526,532 bytes | 239 |
| 50,000 | 19,486.43 | 4,168.06 | 4,238.87 | 690,379,512 bytes | 1,191 |

On the 100-row and 1,000-row matching sets, parameterized raw SQL had a lower median elapsed time than `ExecuteUpdateAsync`: 64.47 ms versus 73.63 ms, and 162.53 ms versus 181.27 ms. On the 10,000-row and 50,000-row matching sets, `ExecuteUpdateAsync` had a lower median than raw SQL. `ExecuteUpdateAsync` was faster than the tracked path at every measured matching-row count in this remeasurement. These results are not proof that `ExecuteUpdateAsync` is universally faster.

The 100-row samples had high elapsed-time variance. Report those medians as evidence from this laptop run.

## Calculations for the 10,000-row primary scenario

- Times faster: `4040.83 / 890.71 = 4.54`
- Percentage less elapsed time: `77.96%`
- Percentage fewer allocated bytes: `99.95%`
- Percentage fewer DbCommand executions: `99.58%`

Fewer commands are not the same thing as the same percentage of latency reduction. The tracked path still issued 240 commands rather than 10,000 because batching was enabled.

## Database-size comparison, 10,000 matching rows

These figures come from the earlier same-day `database-size` run.

| Table size | Tracked median ms | ExecuteUpdate median ms |
| ---: | ---: | ---: |
| 100,000 | 4,269.37 | 1,280.10 |
| 1,000,000 | 4,094.76 | 1,183.27 |

On this machine and dataset, increasing the table from 100,000 to 1,000,000 rows did not produce a large elapsed-time change for either strategy when the matching-row count stayed at 10,000. That result is specific to that earlier run.

## Batch-size comparison, 1,000 matching rows

These figures come from the earlier same-day `batch-size` run.

| MaxBatchSize | Median elapsed ms | DbCommand executions |
| --- | ---: | ---: |
| Default | 478.88 | 25 |
| 20 | 477.30 | 51 |
| 42 | 528.67 | 25 |
| 100 | 587.03 | 11 |

The default command count matches `MaxBatchSize` 42: 1 `SELECT` plus 24 update batches. Raising the batch size reduced commands and did not reduce elapsed time in that short sample. Batching many per-row `UPDATE` statements is still different from one set-based `UPDATE`.

## Large update

These single-run diagnostics were recaptured after the primary remeasurement.

- One set-based update of 50,000 rows: 6,489.21 ms
- Used log space: 134,164,480 bytes before, 154,468,352 bytes after
- Chunked set-based update, 10 chunks of 5,000: 5,951.66 ms, 50,000 affected rows

Chunking was faster than one set-based update in this later diagnostic sample. An earlier same-day sample had the opposite order: 4,351.35 ms for one update and 6,501.48 ms for 10 chunks. Chunking can still be useful for lock duration and partial-failure control. A single diagnostic sample is not a ranking.

## Execution plans

The representative tracked-style `SELECT` plan used a parallel clustered index scan.

The representative set-based `UPDATE` plan used an index seek on `IX_Appointments_ClinicId_AppointmentStatus_AppointmentDate`, then updated the clustered index and the nonclustered index because `AppointmentStatus` is an index key.

`ExecuteUpdateAsync` does not guarantee an index seek. SQL Server chose these plans from the available indexes, statistics, and cost estimates. Estimated subtree costs in the XML are optimizer estimates, not measured durations. The update plan estimated 113,077 rows while the actual matching count was 10,000.

Index maintenance cost: every expired row changes `AppointmentStatus`, which is part of the nonclustered index key, so the update plan includes both a clustered index update and a nonclustered index update.
