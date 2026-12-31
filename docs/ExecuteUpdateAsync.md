# ExecuteUpdateAsync

`SetBasedAppointmentUpdateService` translates the same business predicate into one set-based `UPDATE`:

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

Execution process:

1. EF Core translates the predicate and setters to SQL.
2. SQL Server receives one set-based `UPDATE`.
3. SQL Server updates the matching rows.
4. EF Core returns the affected-row count.

No entities are materialized. The change tracker is unused. `SaveChangesAsync` is not called. The statement executes immediately.

Actual generated SQL captured from EF Core 11.0.1:

```sql
SET NOCOUNT OFF;
UPDATE [a]
SET [a].[AppointmentStatus] = @p,
    [a].[UpdatedAtUtc] = @p3
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)
```

The global soft-delete filter is present in the generated `UPDATE`. The explicit `!a.IsDeleted` predicate is also translated, which is why `IsDeleted` appears twice.

`ExecuteUpdateAsync` was introduced in EF Core 7. It does not require .NET 11. This repository uses EF Core 11 because that is the current stack under test, not because the API is new in EF Core 11.
