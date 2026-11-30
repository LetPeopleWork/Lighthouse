# Mutation testing — 6735 feature B S1 (the refresh-log store)

Run 2026-11-30 against the worktree at `4a6a5219c` (S1 craft) plus its review record. This is the per-slice run of
the AFK `refactor-review-mutation` wrap-up. The gate is 80 % on the backend; the frontend is N/A because S1 changes
no frontend file.

| run | config | score | tested | killed | survived | no coverage | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6735-b-s1.backend.json` | **87.10 %** | 30 (+1 no coverage) | 26 | 3 | 1 | 1 | 5 m 04 s |

The filter selects `RefreshLogServiceTest` and `RefreshLogStoreParityOnBothProvidersTests` (SQLite and Postgres).

| file | killed | survived | no coverage | timeout |
| --- | --- | --- | --- | --- |
| `Modules/WorkItems/Adapters/Persistence/RefreshLogStore.cs` | 7 | 0 | 0 | 1 |
| `Modules/WorkItems/Application/RefreshLogService.cs` | 19 | 3 | 1 | 0 |

## Accepted survivors

- `RefreshLogService` line 57 (statement and string) and line 98 (statement): log output only.
- `RefreshLogService` line 81, `_ => false` (no coverage): the default arm of the orphan switch, which every current
  `RefreshType` value bypasses. The line predates this slice, which changed only the port the method reads through.

## Not mutated

- `IRefreshLogStore` is an interface with no mutable code; `WorkItemsModule` and `Program.cs` change one
  registration line each, booted by every web-host test in the full suite.
