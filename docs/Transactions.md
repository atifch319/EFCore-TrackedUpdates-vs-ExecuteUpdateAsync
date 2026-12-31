# Transaction behavior

`ExecuteUpdateAsync` executes immediately. It is still a SQL `UPDATE`, so it participates in the current database transaction if one exists. It is not nontransactional.

Multiple `ExecuteUpdateAsync` calls are not automatically grouped into one application transaction. Verified behavior:

- The first `ExecuteUpdateAsync` committed even though a later statement failed.
- Wrapping two `ExecuteUpdateAsync` calls in `BeginTransactionAsync` and rolling back left both appointments `Pending`.
- A tracked `SaveChangesAsync` that failed optimistic concurrency rolled back the whole save, including the appointment that had not been concurrently modified.

Primary benchmark transaction boundaries:

- Tracked path: one `SaveChangesAsync` call. EF Core uses the provider's normal save transaction behavior for the batched updates.
- `ExecuteUpdateAsync` path: one SQL `UPDATE` statement. SQL Server executes that statement atomically. No extra application transaction is opened.
- Raw SQL path: one parameterized `UPDATE`.

Chunked set-based updates use one statement per chunk. If a later chunk fails, earlier chunks remain committed unless the caller supplies an explicit transaction that covers every chunk. Partial completion is a real operational risk.
