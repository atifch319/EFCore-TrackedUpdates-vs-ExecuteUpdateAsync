# Version compatibility

These are different version axes:

- EF Core package version
- .NET target framework
- C# language version
- SQL Server engine version
- Database compatibility level

## EF Core

| EF Core | Bulk update options |
| --- | --- |
| Before 7 | Tracked `SaveChangesAsync`, or parameterized SQL |
| 7 | `ExecuteUpdate` and `ExecuteDelete` introduced |
| 8 and later | Same APIs, with broader translation support over time |
| 10 | Named query filters; this project uses a named soft-delete filter |
| 11 | Current package used here: 11.0.1. Official EF Core 11 notes mention an `ExecuteUpdate` fix for nested complex-type assignment. This project does not use complex types. |

`ExecuteUpdateAsync` does not require .NET 11. Older EF Core versions were not benchmarked in this repository.

## This repository

- Target framework: `net11.0`
- C#: 15, the default for .NET 11
- SQL Server: 2025, compatibility level 170
- EF Core SQL Server provider: 11.0.1

Official references:

- https://learn.microsoft.com/en-us/ef/core/saving/execute-insert-update-delete
- https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating
- https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-7.0/whatsnew
- https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/whatsnew
