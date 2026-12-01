# Mutation testing — Story 6370 S05b, slice S1 (lookups by condition filter in the database)

Run 2026-12-01 against `d7202563a` (S1 craft plus the tightened oracle). Per-slice run of the AFK
`refactor-review-mutation` wrap-up. Gate: 80 % on the backend; the frontend is N/A because S1 changes no frontend file.

| run | config | whole-file score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6370-s1.backend.json` | 24.47 % | 35 (+59 no coverage) | 23 | 12 | 59 | 6 m 11 s |
| S1, lines the slice changed | same run | **100 %** | 3 | 3 | 0 | 0 | — |

The filter selects `RepositoryConditionLookupOnBothProvidersTests` (SQLite and Postgres), `RepositoryBaseTest` and
`FeatureRepositoryTest`. Stryker.NET ignores line spans, so both files are mutated whole; the gate is read on the
lines the slice changed, and every other survivor predates the slice.

| file | lines changed by S1 | mutants on them | killed |
| --- | --- | --- | --- |
| `Services/Implementation/Repositories/RepositoryBase.cs` | 41–44 (`Exists`), 56–59 (`GetByPredicate`) | 2 tested (line 43 equality, line 58 `SingleOrDefault` to `Single`), 2 block removals ignored by config | 2 |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 51–54 (`GetByPredicate` override) | 1 tested (line 53 `SingleOrDefault` to `Single`), 1 block removal ignored | 1 |

## Survivors and no-coverage mutants (all on lines S1 did not change)

- `RepositoryBase` lines 26, 37, 71, 87, 98 (statement and string): `LogDebug` calls; log output only.
- `RepositoryBase` line 53, `SingleOrDefault` to `Single` in `GetById`: a missing id is not asked by these tests;
  `GetById` is untouched by the slice.
- `RepositoryBase` line 99, removing `Update(item)`: the selected tests do not call `Update`; untouched.
- `RepositoryBase` lines 32 and 93 (no coverage): `Add` logging and `Save`; untouched.
- `FeatureRepository` 57 no-coverage mutants (lines 32–184): the named Feature reads (`GetFeaturesForTeam`,
  forecast confirmation, ordering) are proven by their own relational test classes, which this slice-scoped filter
  does not select. None of these lines changed.

No kill round was needed: no survivor sits on a changed line.
