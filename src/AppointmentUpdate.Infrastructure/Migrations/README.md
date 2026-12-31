# Migrations

This demonstration creates `EFCoreBulkUpdateDemo` from the deterministic SQL scripts in `/database`.

The scripts keep index definitions, seed shape, and reset logic identical for every benchmark run. Entity Framework Core migrations are intentionally not the source of truth for this performance project, because seed volume and restore behavior need to stay explicit and reviewable.

The EF Core model in `AppointmentDbContext` is aligned with `database/02-create-schema.sql` and `database/03-create-indexes.sql`.
