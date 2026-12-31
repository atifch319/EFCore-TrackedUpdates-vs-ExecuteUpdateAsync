# Change tracker consistency

`ExecuteUpdateAsync` does not synchronize entities that are already tracked.

Verified behavior in this project:

1. A pending appointment was loaded into a `DbContext`.
2. `ExecuteUpdateAsync` expired the same row in the database.
3. The tracked instance still reported `AppointmentStatus.Pending`.
4. A later `SaveChangesAsync` on that stale instance threw `DbUpdateConcurrencyException` because `RowVersion` is configured as a concurrency token.

The concurrency exception is the observed outcome for this model. A model without a concurrency token could overwrite the set-based update instead.

Safer patterns:

- Use a separate `DbContext` for the set-based operation.
- Call `ReloadAsync` when the tracked instance must remain in use. This project verified that reload refreshes the expired status.
- Call `ChangeTracker.Clear()` only when no pending tracked changes need to be preserved.

Do not clear the tracker indiscriminately if the same context still holds unsaved inserts, updates, or deletes.
