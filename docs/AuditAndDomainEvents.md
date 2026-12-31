# Audit fields and domain events

Tracked updates can run application logic in:

- `SaveChanges` overrides
- `SaveChanges` interceptors
- entity property setters
- domain methods

`ExecuteUpdateAsync` skips materialization and `SaveChanges`. SaveChanges interceptors are not invoked.

This project includes `AuditSaveChangesInterceptor`, which sets `UpdatedAtUtc` when a tracked appointment is modified and the timestamp was not already changed.

Verified behavior:

| Audit mechanism | Tracked update | ExecuteUpdateAsync | Required application handling |
| --- | --- | --- | --- |
| SaveChanges interceptor sets `UpdatedAtUtc` | Timestamp is populated when omitted | Interceptor is not invoked | Include `UpdatedAtUtc` in the set-based setters |
| Explicit `UpdatedAtUtc` assignment | Timestamp matches the request | Timestamp matches the request when the setter is present | Keep the setter in the primary benchmark path |
| Database constraints and triggers | Still apply | Still apply | Do not assume database rules are bypassed |
| Domain events | Can be raised from tracked application code | Not raised automatically | Publish events explicitly if the business process requires them |

The primary benchmark sets `UpdatedAtUtc` in both implementations so the business outcome is identical. Automated tests also verify the interceptor path and the set-based path separately.
