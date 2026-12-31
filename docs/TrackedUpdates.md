# Tracked entity updates

`TrackedAppointmentUpdateService` uses the conventional EF Core unit-of-work:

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

Execution process:

1. EF Core generates a `SELECT`.
2. SQL Server returns the matching rows.
3. EF Core materializes `Appointment` instances.
4. The instances enter the change tracker.
5. Application code changes `AppointmentStatus` and `UpdatedAtUtc`.
6. EF Core detects the modifications.
7. `SaveChangesAsync` generates one `UPDATE` per modified entity.
8. The SQL Server provider batches those statements. This run used the default batch size of 42.
9. SQL Server updates each row by primary key and `RowVersion`.

EF Core does not necessarily make one network round trip per entity. In the 10,000-row primary scenario the interceptor recorded:

- 1 `SELECT` statement
- 10,000 `UPDATE` statements
- 240 `DbCommand` executions
- 240 reader executions, because each batched `UPDATE` uses `OUTPUT INSERTED.[RowVersion]`

Actual generated `SELECT`:

```sql
SELECT [a].[AppointmentId], [a].[AppointmentDate], [a].[AppointmentStatus], [a].[AppointmentTypeId], [a].[ClinicId], [a].[CreatedAtUtc], [a].[IsDeleted], [a].[Notes], [a].[PatientId], [a].[ProviderId], [a].[RowVersion], [a].[UpdatedAtUtc], [a].[VisitReason]
FROM [Scheduling].[Appointments] AS [a]
WHERE [a].[IsDeleted] = CAST(0 AS bit) AND [a].[ClinicId] = @clinicId AND [a].[AppointmentStatus] = 1 AND [a].[AppointmentDate] < @cutoff AND [a].[IsDeleted] = CAST(0 AS bit)
```

Actual per-entity update shape inside a batch:

```sql
UPDATE [Scheduling].[Appointments] SET [AppointmentStatus] = @p0, [UpdatedAtUtc] = @p1
OUTPUT INSERTED.[RowVersion]
WHERE [AppointmentId] = @p2 AND [RowVersion] = @p3;
```

Batching is enabled. The tracked implementation was not slowed down artificially, and `SaveChangesAsync` is called once after the loop.
