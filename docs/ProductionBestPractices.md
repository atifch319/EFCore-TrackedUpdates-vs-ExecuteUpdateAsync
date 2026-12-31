# Production best practices

Use `ExecuteUpdateAsync` when:

- Many rows need the same property assignments
- The update can be expressed as a set-based predicate
- The application does not need each entity in memory
- The change is a straightforward database-side maintenance operation

Tracked updates remain appropriate when:

- Each entity needs different business logic
- Domain events must be raised from the aggregate
- Relationship graphs are changing
- SaveChanges interceptors own auditing
- Automatic optimistic concurrency is required
- The update depends on values already loaded in memory

Limitations to keep in the design:

- `ExecuteUpdateAsync` does not refresh tracked entities
- It executes immediately
- SaveChanges interceptors do not run
- Optimistic concurrency must be added explicitly when required
- Multiple set-based calls may need an explicit transaction
- Provider translation limits still apply
- Large updates still lock and log heavily
- Affected-row count is not a substitute for per-row concurrency tokens

If the database can perform a set-based update, do not load thousands of entities unnecessarily.

`ExecuteUpdateAsync` is a powerful tool, not a universal replacement for `SaveChangesAsync`.
