# Mutation testing: Bug 6921 (System scopes and unit names of API keys)

Run 2026-12-23 against `570b559b9`. The gate is an 80 % kill rate per stack the bug changed.

| Stack | Score | Counted | Killed | Survived | No coverage | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Frontend (StrykerJS) | **81.82 %** | 77 | 63 | 13 | 1 | 1 m 01 s |
| Backend | N/A, the fix changes no backend file | | | | | |

Configs: `stryker.6921.frontend.json`, `vitest.stryker.mutation.ts`. `ScopeChip.tsx` is mutated whole, `ApiKeysSettings.tsx`
on lines 62 to 73 and 82 to 94.

| File | Killed | Survived | No coverage |
| --- | --- | --- | --- |
| `ScopeChip.tsx` | 34 | 6 | 0 |
| `ApiKeysSettings.tsx` | 29 | 7 | 1 |

## Closed by this pass

The first run scored 71.60 %. `ScopeChip.test.tsx` then pinned what a System scope and a read-only scope show, which level a
scope without a level is on, and that a scope asks only for the units of its own level: 83.95 % at `d9b42d1b4`. `ScopeChip` was
then split into one small component per kind of scope, so the run above was made again on that code.

## Accepted survivors

- **`ScopeChip` 65, four mutants.** A System scope always comes without a unit and every other scope with one, so either half
  of the check gives the same answer.
- **`ScopeChip` 71, two mutants.** The check for a missing level is there for the type checker; a missing level is no upper level either.
- **`ApiKeysSettings` 64 and 68.** Create stays disabled while a row is incomplete, so no incomplete row reaches this code.
- **`ApiKeysSettings` 72.** A level that is not set is left out of the request either way.
- **`ApiKeysSettings` 87 and 89, four survivors and the one mutant without coverage.** How the chips wrap, and React's keys for them. Neither can be seen in a test
  that has no layout.
