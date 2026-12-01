# Mutation testing — Epic 6474 feature C, slice S1 (the levels shown on Structure & terms)

Run 2026-12-01 against `main` @ `62644563f`. Gate is 80 % kill rate on each stack touched. One kill round, tests only, no
production edit; the approved oracle files `LevelsShownTest.cs`, `LevelsWireContractTest.cs` and `LevelsBox.test.tsx` are unchanged.

| stack | run | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first run (S1 as reviewed) | 83.87 % | 31 | 26 | 5 | 0 | 3 m 28 s |
| Backend (Stryker.NET) | **kill round** | **93.55 %** | 31 | 29 | 2 | 0 | 4 m 16 s |
| Frontend (StrykerJS 10.1.1) | first run (S1 as reviewed) | 76.60 % | 47 | 36 | 8 | 3 | 1 m 06 s |
| Frontend (StrykerJS 10.1.1) | **kill round** (`--force`, plain re-run) | **87.23 %** | 47 | 41 | 6 | 0 | 1 m 02 s |

Wall clock is from the shell clock before and after each command. Output folders and JSON reports are not committed.

## Backend

Configs `stryker.6474c.S1.backend.json` (first run) and `stryker.6474c.S1.backend.kill.json` (the same, plus
`Tests.API.LevelsControllerTest` in the filter), run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs path> --output <scratchpad>`. `coverage-analysis` is `perTest`, concurrency 4.

Mutated, as whole files (Stryker.NET ignores line ranges): `API/LevelsController.cs` (new in S1) and
`Modules/OrganisationSetup/Application/TerminologyService.cs` (S1 changed one line, the `Value` of `AnsweredFrom`).

Tests run: `Tests.Acceptance.OneStructure.LevelsShownTest` (the slice's port scenarios, no host), every class under
`Tests.Modules.OrganisationSetup`, and `Tests.Contracts.LevelsWireContractTest` by name. That wire contract starts a host, which
mutation configs normally leave out; it is in because before the kill round no test below the host reached `LevelsController`, so
without it every controller mutant would show as uncovered. The filter otherwise leaves out `API.Integration`, `Tests.Architecture`,
`Integration.Containers` and anything named `IntegrationTest`; no live tracker category is selected.

### Per file (score / tested / killed / survived)

| file | first run | kill round |
| --- | --- | --- |
| `API/LevelsController.cs` | 0.00 % / 2 / 0 / 2 | 100.00 % / 2 / 2 / 0 |
| `Modules/OrganisationSetup/Application/TerminologyService.cs` | 89.66 % / 29 / 26 / 3 | 93.10 % / 29 / 27 / 2 |

On the lines S1 changed (all of `LevelsController.cs`, line 72 of `TerminologyService.cs`): first run 1 of 3, kill round 3 of 3.
`LevelsController.cs` gives only two mutants: its route switch and its constant code are not mutated by Stryker.NET; both are pinned
by the wire contract. Two `TerminologyService.cs` mutants were compile errors and are not counted.

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelsController.cs:29` refusal title to `""` | `LevelsControllerTest.Before_the_levels_are_built_the_refusal_says_so_and_how_to_get_them_built` (new, controller built with `new`, no host) |
| `LevelsController.cs:30` refusal detail to `""` | same test |
| `TerminologyService.cs:51` remedy text of the refused rename to `""` | `TerminologyServiceWithLevelsTest.An_update_that_would_leave_a_level_without_a_word_is_refused_and_saves_nothing`, which now also reads the remedy |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `TerminologyService.cs:44` | `structure is not null && words is not null` to `\|\|` | equivalent: `words` is null exactly when `structure` is null (`TerminologyWords.Of` and `With` never return null), so both forms decide alike. Line not changed by S1 |
| `TerminologyService.cs:50` | the `", "` separator of `string.Join` to `""` | message formatting only: it changes how two or more refused renames are listed in the exception text. Line not changed by S1 |

## Frontend

Config `stryker.6474c.S1.frontend.json`, with the Vitest config `vitest.stryker.mutation.S1.ts`, run from `Lighthouse.Frontend/` as
`pnpm exec stryker run ../docs/feature/epic-6474-c-levels-in-organization/mutation/stryker.6474c.S1.frontend.json --incremental`
(the recorded kill-round score adds `--force`, because the Vitest include list changed between the runs). `coverageAnalysis` is
`perTest`; the incremental file is `reports/mutation/stryker-incremental-6474c-S1.json` (gitignored); temp dir `.stryker-tmp-6474c-S1`.

Mutated: `LevelsBox.tsx`, `useLevels.ts`, `LevelService.ts`, `Level.ts` and `settingsAreas.ts:33-33` (the tab label S1 renamed).
Tests run: `LevelsBox.test.tsx`, `organizationTabs.test.tsx`, `settingsAreas.test.tsx`, `resolveSettingsLocation.test.ts`, plus the
two new files below in the kill round.

### Per file (score / mutants / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `pages/Settings/Organization/LevelsBox.tsx` | 82.50 % / 40 / 33 / 7 / 0 | 85.00 % / 40 / 34 / 6 / 0 |
| `hooks/useLevels.ts` | 100.00 % / 2 / 2 / 0 / 0 | 100.00 % / 2 / 2 / 0 / 0 |
| `services/Api/LevelService.ts` | 0.00 % / 3 / 0 / 0 / 3 | 100.00 % / 3 / 3 / 0 / 0 |
| `models/Levels/Level.ts` | 0.00 % / 1 / 0 / 1 / 0 | 100.00 % / 1 / 1 / 0 / 0 |
| `models/Settings/settingsAreas.ts` (line 33) | 100.00 % / 1 / 1 / 0 / 0 | 100.00 % / 1 / 1 / 0 / 0 |
| **total** | **76.60 % / 47 / 36 / 8 / 3** | **87.23 % / 47 / 41 / 6 / 0** |

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelService.ts:10, 11` method bodies emptied, `:12` route to `""` (no coverage) | `LevelService.test.ts` "reads the levels in their order with the words the organisation gave them" (new) |
| `Level.ts:8` schema shape to `{}` | same test: an empty shape strips every field from the parsed level |
| `LevelsBox.tsx:96` loaded check to `true` (the box stays "loading" and dimmed after the levels came) | `LevelsBox.ready.test.tsx` "marks itself ready, undimmed and without a spinner" (new; end-to-end page objects wait for `data-widget-status="ready"`) |

`LevelService.test.ts` also refuses a level number below 1, one that is not whole, and a level without a word, which pins the
schema's `int().positive()` and required fields (no mutants are made there).

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `LevelsBox.tsx:60` | failure row `sx` to `{}`, `"flex"` to `""`, `"center"` to `""` | equivalent: layout of the could-not-load row (icon, text and button on one line); the text and the Try again button stay and work |
| `LevelsBox.tsx:78` | frame `sx` to `{}`, `"100%"` to `""` | equivalent: width of the frame only |
| `LevelsBox.tsx:101` | sentence `sx={{ mb: 1 }}` to `{}` | equivalent: spacing under the sentence only |

### After the run

`git status` showed only the new files of this pass; no mutant was left in `src/`, and no `.stryker-tmp-*` folder remained.

## Runs

- `dotnet test --no-build --filter "FullyQualifiedName~Tests.API.LevelsControllerTest|FullyQualifiedName~TerminologyServiceWithLevelsTest"`:
  "Passed! - Failed: 0, Passed: 6".
- Stryker.NET first run: "The final mutation score is 83.87 %"; kill round: "The final mutation score is 93.55 %".
- StrykerJS first run: "Final mutation score of 76.60"; kill round (`--force`): "Final mutation score of 87.23", "Done in 1 minute and 0 seconds".
- `pnpm exec vitest run` on `LevelService.test.ts`, `LevelsBox.ready.test.tsx`, `LevelsBox.test.tsx`: 3 files, 9 tests passed,
  0 time-budget offenders.
- `dotnet build`, the full `dotnet test` and `pnpm test`: not measured in this pass (Stryker.NET built the solution, warnings as
  errors, with the new test in it).
