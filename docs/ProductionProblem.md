# Production problem

A fictional healthcare scheduling platform stores appointment rows in `Scheduling.Appointments`. A nightly maintenance job must mark overdue pending appointments as expired for one clinic.

Business rules:

- Update only `Pending` appointments.
- Update only appointments whose `AppointmentDate` is earlier than a fixed UTC cutoff.
- Update only the selected clinic.
- Leave completed, canceled, expired, and soft-deleted rows unchanged.
- Set `AppointmentStatus` to `Expired`.
- Set `UpdatedAtUtc` to the operation timestamp.

The expensive implementation loads every matching entity, tracks it, mutates two properties, and then asks `SaveChangesAsync` to emit one `UPDATE` per row. For 10,000 matching rows this project measured 10,000 entities materialized, 10,000 tracked entities, 10,000 SQL `UPDATE` statements, and 240 `DbCommand` executions.

The set-based implementation sends one `UPDATE` and never materializes the rows.

All data in this repository is synthetic. No real patient information is included.
