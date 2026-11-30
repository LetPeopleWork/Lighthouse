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

## Not mutated (S1)

- `IRefreshLogStore` is an interface with no mutable code; `WorkItemsModule` and `Program.cs` change one
  registration line each, booted by every web-host test in the full suite.

# Mutation testing — 6735 feature B S2 (the user-profile reader and the API-key-permission store)

Run 2026-11-30 against the worktree at `78bb38461` (S2 craft on the fixed oracle, plus its review record). Per-slice
run; gate 80 % on the backend; frontend N/A.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S2 | `stryker.6735-b-s2.backend.json` | **91.51 %** | 105 (+1 no coverage) | 97 | 8 | 1 | 5 m 59 s |

The filter selects `ApiKeyServiceTest`, `ApiKeyServiceCreatesAllOrNothingTest`, `ApiKeyOwnerReconciliationSeederTests`
and `AccessTableStoresParityOnBothProvidersTests` (SQLite and Postgres).

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| `Modules/Access/Adapters/Persistence/UserProfileReader.cs` and `ApiKeyPermissionStore.cs` | all (no survivors) | 0 | 0 |
| `Modules/Access/Application/ApiKeyService.cs` | 79 | 3 | 0 |
| `Services/Implementation/Seeding/ApiKeyOwnerReconciliationSeeder.cs` | 18 | 5 | 1 |

## Accepted survivors (all in lines S2 did not change; S2 only swapped the ports these classes read through)

- `ApiKeyService` lines 196 and 202, `new ApiKeyValidationResult { IsValid = false }` with the initializer removed:
  equivalent, because `false` is the default.
- `ApiKeyService` line 118, the loop body that detaches the permissions of a failed create: the all-or-nothing tests
  observe the outcome (no key, no rows) on both providers, and a later create in the same request still saves, so a
  missing detach shows up only when the same context is reused with those exact entities. Pre-existing.
- `ApiKeyOwnerReconciliationSeeder` lines 24, 38–39: log output only.
- `ApiKeyOwnerReconciliationSeeder` line 21 (early return when no key is unlinked) and line 27 (`anyReconciled`
  starting `true`): no test pins that nothing is read or saved when there is nothing to reconcile. Pre-existing; a
  follow-up for the seeder's tests, listed at the hold.
- `ApiKeyOwnerReconciliationSeeder` line 62 (no coverage): the guard for a key without `CreatedByUser`, which the
  query above already filters out for most rows. Pre-existing.

## Not mutated (S2)

- `IUserProfileReader` and `IApiKeyPermissionStore` are interfaces; `AccessModule` and `Program.cs` change
  registration lines only, booted by every web-host test in the full suite.
