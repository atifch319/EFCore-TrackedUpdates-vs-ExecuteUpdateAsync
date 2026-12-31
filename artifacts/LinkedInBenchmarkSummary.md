# LinkedIn benchmark summary

Database size: 1,000,000 synthetic appointment rows  
Matching rows: 10,000 overdue pending appointments for clinic 10  
Verified affected rows: 10,000 for both strategies  
Same 10,000 appointment IDs updated by both strategies  
Remeasured: 2026-12-31 after API smoke tests

Each primary scenario used 3 warm-up executions and 10 measured executions per strategy. The published median is the average of the 5th and 6th sorted measured values.

Allocated-byte figures are process-wide `GC.GetTotalAllocatedBytes` deltas. They include measurement and interceptor overhead. They are not BenchmarkDotNet MemoryDiagnoser results.

| Metric | Tracked updates | ExecuteUpdateAsync |
| --- | ---: | ---: |
| Median elapsed time | 4,040.83 ms | 890.71 ms |
| Median allocated bytes | 139,591,500 | 64,968 |
| SELECT statements | 1 | 0 |
| UPDATE statements | 10,000 | 1 |
| DbCommand executions | 240 | 1 |
| Materialized entities | 10,000 | 0 |

Calculations from those medians:

- 4.54 times as much elapsed time for the tracked path
- 77.96% less elapsed time with `ExecuteUpdateAsync`
- 99.95% fewer allocated bytes
- 99.58% fewer `DbCommand` executions

Tests: 30 passed, 0 failed, 0 skipped.

Strongest verified discovery: for 10,000 matching rows, EF Core still emitted 10,000 `UPDATE` statements, but batching reduced that to 240 commands. The set-based path used 1 command. Process-wide allocation deltas were 64,968 bytes versus 139,591,500 bytes.

On this 10,000-row workload, loading every matching entity before `SaveChangesAsync` was the slower measured path.

Both strategies updated the same 10,000 appointment IDs. That check did not compare every business column.

On 100 and 1,000 matching rows, parameterized raw SQL had a lower median than `ExecuteUpdateAsync`: 64.47 ms versus 73.63 ms, and 162.53 ms versus 181.27 ms. On 10,000 matching rows, raw SQL median was 1,049.38 ms.

Recommended headline:

**Updating 10,000 Records in EF Core? Stop Loading Every Entity First.**

Tracked example:

```csharp
var appointments = await db.Appointments
    .Where(a => a.ClinicId == clinicId && a.AppointmentStatus == AppointmentStatus.Pending && a.AppointmentDate < cutoff && !a.IsDeleted)
    .ToListAsync();
foreach (var appointment in appointments)
{
    appointment.AppointmentStatus = AppointmentStatus.Expired;
    appointment.UpdatedAtUtc = updatedAtUtc;
}
await db.SaveChangesAsync();
```

Set-based example:

```csharp
await db.Appointments
    .Where(a => a.ClinicId == clinicId && a.AppointmentStatus == AppointmentStatus.Pending && a.AppointmentDate < cutoff && !a.IsDeleted)
    .ExecuteUpdateAsync(s => s
        .SetProperty(a => a.AppointmentStatus, AppointmentStatus.Expired)
        .SetProperty(a => a.UpdatedAtUtc, updatedAtUtc));
```

Captured SQL:

```sql
-- Tracked SaveChanges batch member
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p0, [UpdatedAtUtc] = @p1
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p2 AND [RowVersion] = @p3;

-- ExecuteUpdateAsync, complete captured predicate
SET NOCOUNT OFF;
UPDATE [a]
SET [a].[AppointmentStatus] = @p,
    [a].[UpdatedAtUtc] = @p3
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit);
```

Production tradeoffs that belong in the same post:

- `ExecuteUpdateAsync` does not refresh tracked entities
- SaveChanges interceptors do not run
- `RowVersion` checks are not automatic
- Multiple set-based calls need an explicit transaction when atomicity is required
- Parameterized raw SQL remained competitive and had a lower median than `ExecuteUpdateAsync` on the 100-row and 1,000-row matching sets

These results show `ExecuteUpdateAsync` faster than tracked updates on this workload. They are not proof that `ExecuteUpdateAsync` is universally faster than every alternative.
