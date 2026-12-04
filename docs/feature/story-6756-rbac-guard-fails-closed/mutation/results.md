# Mutation testing — 6756 (RBAC guard fails closed)

Run 2026-12-04 against the candidate at `59872e2d3` (production code frozen since `a797830f4`). Gate is 80 % kill rate
on the feature's changed code.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.1.0), changed lines | **100 %** | 2 | 2 | 0 | 0 | about 3 min |
| Backend, whole file `RbacGuardAttribute.cs` | **100 %** | 35 | 35 | 0 | 0 | (same run) |
| Frontend | N/A | | | | | |

Frontend: N/A, the Story changed no frontend file.

Config: `stryker.6756.backend.json`, mutating only `Modules/Access/Adapters/Http/RbacGuardAttribute.cs`, test filter
`RbacGuardAttributeTest`, `coverage-analysis: perTest`.

## Backend

Changed lines (`git diff -U0 dadacc447 HEAD` on the production file):

| line | mutant | status |
| --- | --- | --- |
| 37 | `rbacAdministrationService is null` → `is not null` | Killed |
| 41 | `context.Result = new StatusCodeResult(403);` removed | Killed |

The block-removal mutant of the same branch (line 38) is `Ignored` by Stryker's block-already-covered filter. The
whole file also has 7 such `Ignored` block removals and 8 `CompileError` mutants (pattern and `is not` rewrites that
do not compile). Both kinds are left out of the counts, as in earlier features.

No survivors, so there was no kill round.
