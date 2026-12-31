# Optimistic concurrency

`SaveChangesAsync` automatically includes configured `RowVersion` tokens in each tracked `UPDATE`.

`ExecuteUpdateAsync` does not automatically apply those original tracked values. The two primary benchmark implementations therefore do not provide identical concurrency guarantees. The performance comparison used a controlled workload with no competing writers and then verified identical business results.

Separate concurrency tests recorded:

| Scenario | Strategy | Expected behavior | Actual behavior | Status |
| --- | --- | --- | --- | --- |
| Competing writer changes the row after it was loaded | Tracked `SaveChangesAsync` | `DbUpdateConcurrencyException` | Exception thrown | Pass |
| Competing writer confirms the appointment | `ExecuteUpdateAsync` without a `RowVersion` predicate | Update can overwrite the newer status | Affected rows = 1 | Pass |
| Competing writer changes the row | `ExecuteUpdateAsync` with `RowVersion` predicate | Affected rows = 0 | Affected rows = 0 | Pass |
| Tracked entity left stale after set-based update | Later `SaveChangesAsync` | Conflict because `RowVersion` changed | `DbUpdateConcurrencyException` | Pass |

Checking the affected-row count of a bulk `ExecuteUpdateAsync` is not equivalent to per-row optimistic concurrency. A bulk predicate can update 9,999 rows and skip 1 conflicting row, and the returned count alone does not identify which original row versions were expected.

A single `RowVersion` predicate works for one known row. A bulk update of many rows with different original versions cannot express those per-row tokens in one simple set-based statement.
