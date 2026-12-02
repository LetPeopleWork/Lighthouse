# Mutation testing — 6735 feature B2 S1 (the terminology store)

Run 2026-12-02 against `d0d5ad7f5` (S1 craft and its rework). This is the per-slice run of the AFK
`refactor-review-mutation` wrap-up. The gate is 80 % on the backend; the frontend is N/A because S1 changes no
frontend file.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6735-b2-s1.backend.json` | **100.00 %** | 22 | 22 | 0 | 0 | 7 m 49 s |

The filter selects the terminology service tests (with and without levels), the store's unit and parity tests
(SQLite and Postgres), the level administration and upgrade tests, and `RenameLevelTest`.

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| `Modules/OrganisationSetup/Application/TerminologyService.cs` | 17 | 0 | 0 |
| `Modules/OrganisationSetup/Adapters/Persistence/TerminologyStore.cs` | 4 | 0 | 0 |
| `Modules/OrganisationSetup/Application/Structure/LevelTerminologyRows.cs` | 1 | 0 | 0 |

## Not mutated

- `ITerminologyRows` and `ITerminologyStore` are interfaces with no mutable code; `OrganisationSetupModule` and
  `Program.cs` change one registration line each, booted by every web-host test in the full suite.
