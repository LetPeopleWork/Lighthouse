# Mutation testing — Epic 6474 feature C, final cross-slice refactor

Run 2026-12-01 against `main` @ `7563c5e02`, in a detached worktree at that commit. Slices S1 to S4 each had their own
run (`results-S1.md` to `results-S4.md`); this run covers only the production code that changed after S4's run:

- `ae3ca7364` — `ConnectionMapping.TypesOnBothLevelsIn` asks `structure.Holds(LevelId.Portfolio)` instead of searching
  the levels itself.
- `dcfad2d91` — `LevelsBox.tsx` decides "level 1 is where the work is done" once, in `isWhereTheWorkIsDone`, used by
  the row description, the Remove guard and the leaf lookup.

`docs/settings/usagedata.md` also changed after S4; it is prose and has nothing to mutate. Gate is 80 % kill rate per
stack. No kill round was needed, no test was added, no production file and no approved oracle file of S1 to S4 was
edited.

| stack | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **100.00 %** | 23 | 23 | 0 | 0 | 3 m 31 s |
| Frontend (StrykerJS) | **100.00 %** | 10 | 10 | 0 | 0 | 28 s |

Wall clock is from the shell clock before and after each command. "Tested" counts every scored mutant (killed,
survived, no coverage); compile errors and ignored mutants are not counted. Output folders and JSON reports are not
committed.

## Backend

Config `stryker.6474c.final.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs path> --output <scratchpad>`, `coverage-analysis` `perTest`, concurrency 4.

Mutated: `Modules/OrganisationSetup/Domain/Mapping/ConnectionMapping.cs`, whole file (Stryker.NET ignores line ranges).
Tests: every class under `Tests.Modules.OrganisationSetup` and `Tests.Acceptance.OneStructure.UpgradeNotesTest` (port
scenarios, no host). The filter leaves out `API.Integration`, `Tests.Architecture`, `Integration.Containers` and
anything named `IntegrationTest`; no live tracker category and no host-starting suite is selected. 565 tests found.

- The changed line 101 gives two mutants (the condition to `true` and to `false`); both are killed. The equality the
  line used to carry (`level.Id == LevelId.Portfolio`, S2's `!=` mutant) now lives in `OrganisationStructure.Holds`,
  which S4's run mutated.
- 11 mutants of the file end as compile errors (lines 56, 64, 76, 81, 88: `OriginOf`, `NeedsItemTypes`, `Resolve`'s
  conditions and counts). They are not scored, so not tested; none is on a line this refactor changed.
- 1 mutant is ignored by a source annotation.

## Frontend

Configs `stryker.6474c.final.frontend.json` and `vitest.stryker.mutation.final.ts`, run from `Lighthouse.Frontend/` as
`LIGHTHOUSE_TEST_WORKERS=3 pnpm exec stryker run ../docs/feature/epic-6474-c-levels-in-organization/mutation/stryker.6474c.final.frontend.json --incremental`.
`coverageAnalysis` `perTest`, temp dir `.stryker-tmp-6474c-final`. No incremental file existed, so this was a full run.

Mutated: only the lines `dcfad2d91` changed in `src/pages/Settings/Organization/LevelsBox.tsx` (42, 45–47, 93, 204).
Specs: `LevelsBox.test.tsx`, `LevelsBox.ready.test.tsx`, `LevelsBox.renaming.test.tsx`, `LevelsBox.removeLevel.test.tsx`.

| line | mutants (all killed) |
| --- | --- |
| 42 `isWhereTheWorkIsDone` | body to `() => undefined`; condition to `true`, to `false`; `===` to `!==` |
| 46, 47 descriptions | each string to `""` |
| 93 Remove guard | condition to `true`; `&&` to `\|\|`; `!isWhereTheWorkIsDone(level)` to `isWhereTheWorkIsDone(level)` |
| 204 leaf lookup | `levels.answer?.find` to `levels.answer.find` |

`git status` in the worktree after the run showed only the three new config files: Stryker reset `LevelsBox.tsx`.

## Survivors

None on either stack.
