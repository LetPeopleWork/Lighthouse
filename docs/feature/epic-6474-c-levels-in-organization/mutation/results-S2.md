# Mutation testing — Epic 6474 feature C, slice S2 (the upgrade notes on Structure & terms)

Run 2026-12-01 against `main` @ `bfef9f97f`, in a detached worktree at that commit. Gate is 80 % kill rate on each stack
touched. One kill round, tests only, no production edit; the approved oracle files `UpgradeNotesTest.cs`,
`UpgradeNotesWireContractTest.cs`, `UpgradeNotesBox.test.tsx` and S1's are unchanged.

| stack | run | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first run (S2 as reviewed) | 80.00 % | 65 | 52 | 8 | 5 | 6 m 45 s |
| Backend (Stryker.NET) | **kill round** | **100.00 %** | 65 | 65 | 0 | 0 | 5 m 48 s |
| Frontend (StrykerJS 10.1.1) | first run (S2 as reviewed) | 58.70 % | 92 | 54 | 30 | 8 | 2 m 01 s |
| Frontend (StrykerJS 10.1.1) | **kill round** (`--force`) | **84.78 %** | 92 | 78 | 14 | 0 | 2 m 29 s |

Wall clock is from the shell clock before and after each command. Output folders and JSON reports are not committed.
"Tested" counts every scored mutant (killed, survived, no coverage); compile errors and Stryker's own "block already
covered" removals are not counted.

## Backend

Config `stryker.6474c.S2.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs path> --output <scratchpad>`, for both runs (the kill round changed only tests, so
the same config gives a comparable score). `coverage-analysis` is `perTest`, concurrency 4.

Mutated, as whole files (Stryker.NET ignores line ranges): `OrganisationStructureQuery.cs`,
`LevelAdministrationService.cs`, `UpgradeNoteDismissalStore.cs`, `UpgradeNoteSources.cs`, `ConnectionMapping.cs`,
`ItemTypeSpelling.cs` and `API/LevelsController.cs`. `API/DTO/UpgradeNoteDismissalRequest.cs` is a record with no logic
and is not mutated.

Tests run: `Tests.Acceptance.OneStructure.UpgradeNotesTest` (the slice's port scenarios, no host), every class under
`Tests.Modules.OrganisationSetup`, `Tests.API.LevelsControllerTest`, and by name `Tests.Contracts.UpgradeNotesWireContractTest`
and `Tests.Contracts.UpgradeNoteDismissalRequestWireContractTest`. Those two wire contracts start a host, which mutation
configs normally leave out; they are in because the two S2 routes of `LevelsController` (the System Admin guard, the
204 and the 400 with its code, the request's required fields) are pinned only there. The filter otherwise leaves out
`API.Integration`, `Tests.Architecture`, `Integration.Containers` and anything named `IntegrationTest`; no live tracker
category is selected. Stryker reported "60 total mutants will be tested" on the first run (65 on the kill round, once
the no-coverage mutants had covering tests), against the seven files above.

### Per file (score / tested / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `API/LevelsController.cs` | 50.00 % / 4 / 2 / 2 / 0 | 100.00 % / 4 / 4 / 0 / 0 |
| `Adapters/Persistence/UpgradeNoteDismissalStore.cs` | 61.54 % / 13 / 8 / 2 / 3 | 100.00 % / 13 / 13 / 0 / 0 |
| `Adapters/Persistence/UpgradeNoteSources.cs` | 100.00 % / 1 / 1 / 0 / 0 | 100.00 % / 1 / 1 / 0 / 0 |
| `Application/Structure/LevelAdministrationService.cs` | 85.71 % / 7 / 6 / 0 / 1 | 100.00 % / 7 / 7 / 0 / 0 |
| `Application/Structure/OrganisationStructureQuery.cs` | 80.00 % / 15 / 12 / 2 / 1 | 100.00 % / 15 / 15 / 0 / 0 |
| `Domain/Mapping/ConnectionMapping.cs` (whole file) | 92.00 % / 25 / 23 / 2 / 0 | 100.00 % / 25 / 25 / 0 / 0 |
| `Domain/Mapping/ItemTypeSpelling.cs` | no mutants | no mutants |
| **total** | **80.00 % / 65 / 52 / 8 / 5** | **100.00 % / 65 / 65 / 0 / 0** |

`ConnectionMapping.cs` is mutated whole; S2 changed its lines 82, 85, 93, 101 and 111. Only line 101
(`TypesOnBothLevelsIn`) gives mutants: 4, of which the first run killed 2 and the kill round 4. Swapping the comparer
argument for `ItemTypeSpelling.Comparer` on the other four lines gives Stryker.NET nothing to mutate. `ItemTypeSpelling.cs`
gives no mutants at all (a field initialiser and two one-line delegations); the acceptance scenario's case-mixed
dismissals pin its behaviour.

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelsController.cs:58, 59` refusal title and detail of the not-found dismissal to `""` | `LevelsControllerTest.Dismissing_a_type_line_that_is_not_shown_says_which_one_and_where_to_find_the_lines_to_dismiss` (new, controller built with `new`, no host) |
| `UpgradeNoteDismissalStore.cs:16, 30` the `false` / `true` answers of `Dismiss` flipped | `UpgradeNoteDismissalStoreTest.The_first_dismissal_of_a_pair_is_stored_and_the_same_pair_in_another_case_is_dismissed_already` (new class, `ServicePortHarness`) |
| `UpgradeNoteDismissalStore.cs:37, 39` the race branch (no coverage) | `UpgradeNoteDismissalStoreTest.When_another_admin_dismisses_the_same_pair_meanwhile_the_dismissal_is_dismissed_already`: a save interceptor stores the same pair over a second connection just before the save, so the unique index refuses it |
| `UpgradeNoteDismissalStore.cs:42` the rethrow removed (no coverage) | `UpgradeNoteDismissalStoreTest.A_save_that_fails_for_another_cause_is_not_taken_for_a_dismissal` |
| `LevelAdministrationService.cs:14` the not-built branch removed (no coverage) | `LevelAdministrationServiceTest.Before_the_first_upgrade_a_dismissal_finds_no_line_and_stores_nothing` (new) |
| `OrganisationStructureQuery.cs:39` the not-built branch removed (no coverage) | `OrganisationStructureQueryTest.Before_the_first_upgrade_there_are_no_upgrade_notes_and_nothing_else_is_read` (new) |
| `OrganisationStructureQuery.cs:44` the missing connection's name to `"Stryker was here!"` | `OrganisationStructureQueryTest.A_unit_whose_connection_has_no_name_is_named_with_an_empty_connection_name` (new) |
| `OrganisationStructureQuery.cs:57` `ThenBy` to `ThenByDescending` on the type | `OrganisationStructureQueryTest.The_types_one_connection_lists_on_both_levels_read_in_alphabetical_order_not_in_the_mappings_order` (new) |
| `ConnectionMapping.cs:101` `Any(Portfolio)` to `true` and to `!=` | `ConnectionMappingTest.An_admin_is_told_of_the_types_on_both_levels_only_while_the_structure_has_a_Portfolio_level` (new; a structure whose upper level is not the Portfolio level is built through the internal constructor, as the store builds one from stored keys) |

`OrganisationStructureQueryTest` kept its mocks in fields that NUnit shares across the fixture's tests; the touched class
now builds fresh mocks per test in a `[SetUp]`, so a `VerifyNoOtherCalls` no longer sees an earlier test's calls.

### Accepted survivors

None.

## Frontend

Config `stryker.6474c.S2.frontend.json`, with the Vitest config `vitest.stryker.mutation.S2.ts`, run from `Lighthouse.Frontend/` as
`pnpm exec stryker run ../docs/feature/epic-6474-c-levels-in-organization/mutation/stryker.6474c.S2.frontend.json --incremental`
(the recorded kill-round score adds `--force`, because the Vitest include list changed between the runs). `coverageAnalysis` is
`perTest`; the incremental file is `reports/mutation/stryker-incremental-6474c-S2.json` (gitignored); temp dir `.stryker-tmp-6474c-S2`.

Mutated: `UpgradeNotesBox.tsx`, `UpgradeNotes.ts` and `LevelService.ts:28-47` (the two methods S2 added, at
`bfef9f97f`; S3's `bc35e9c0e` moved them to lines 40-59, so a re-run on a later commit needs the range moved too). Tests run:
`UpgradeNotesBox.test.tsx` and `LevelService.test.ts`, plus `UpgradeNotesBox.dismissal.test.tsx` (new) in the kill round.

### Per file (score / mutants / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `pages/Settings/Organization/UpgradeNotesBox.tsx` | 68.35 % / 79 / 54 / 24 / 1 | 82.28 % / 79 / 65 / 14 / 0 |
| `services/Api/LevelService.ts` (lines 28-47) | 0.00 % / 7 / 0 / 0 / 7 | 100.00 % / 7 / 7 / 0 / 0 |
| `models/Levels/UpgradeNotes.ts` | 0.00 % / 6 / 0 / 6 / 0 | 100.00 % / 6 / 6 / 0 / 0 |
| **total** | **58.70 % / 92 / 54 / 30 / 8** | **84.78 % / 92 / 78 / 14 / 0** |

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelService.ts:28-47` both method bodies emptied, routes to `""`, the posted body to `{}` (no coverage) | `LevelService.test.ts` "reads the upgrade notes of both kinds with every field of each line" and "dismisses a type line by its connection and type" (new) |
| `UpgradeNotes.ts:7, 15, 22` each schema shape to `{}`; `:8` the unit kinds to `[]` or `""` | the same read test (an empty shape strips every field), and "refuses upgrade notes with a unit on a level that is neither Team nor Portfolio / a type line without its connection" (new) |
| `UpgradeNotesBox.tsx:35` the Portfolio settings path to `""` | `UpgradeNotesBox.dismissal.test.tsx` "leads the line of a Portfolio that reads no types to that Portfolio's settings" |
| `UpgradeNotesBox.tsx:78, 101` the saving state and the disabled check | same file, "shows a box with only a type line, says nothing of a failure before one, and holds Dismiss while the dismissal is saved" |
| `UpgradeNotesBox.tsx:107` the failure text shown always | same test |
| `UpgradeNotesBox.tsx:150` "no type lines" taken as always true | same test (a box with only a type line) |
| `UpgradeNotesBox.tsx:81, 89` the done state and its early return | "hides a dismissed type line at once and asks for the notes again, even while they still name it" |
| `UpgradeNotesBox.tsx:82` `onDismissed()` removed | same test (the notes are asked twice) |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `UpgradeNotesBox.tsx:45` | frame `sx` to `{}`, `"100%"` to `""` | equivalent: width of the frame only |
| `UpgradeNotesBox.tsx:56` | needs-a-type row `sx` to `{}`, `"flex"` / `"center"` to `""` | equivalent: layout of the row (sentence and button on one line); text and link stay and work |
| `UpgradeNotesBox.tsx:95` | type-line row `sx` to `{}`, `"flex"` / `"center"` to `""` | equivalent: layout only; text and Dismiss stay and work |
| `UpgradeNotesBox.tsx:119` | could-not-load row `sx` to `{}`, `"flex"` / `"center"` to `""` | equivalent: layout only; message and Try again stay and work |
| `UpgradeNotesBox.tsx:75` | initial dismissal state `"idle"` to `""` | equivalent: every branch tests for `"saving"`, `"failed"` or `"done"`, so an unnamed start behaves as `"idle"` |
| `UpgradeNotesBox.tsx:159, 165` | React list `key` templates to an empty string | equivalent: keys only steer reconciliation; each list is replaced whole on a new answer, and React only warns on duplicate keys |

### After the run

`git status` in the worktree showed only the new and changed files of this pass; no mutant was left in `src/`, and no
`.stryker-tmp-*` folder remained.

## Runs

- `dotnet test --no-build --filter "FullyQualifiedName~UpgradeNoteDismissalStoreTest|FullyQualifiedName~LevelAdministrationServiceTest|FullyQualifiedName~OrganisationStructureQueryTest|FullyQualifiedName~Tests.API.LevelsControllerTest|FullyQualifiedName~ConnectionMappingTest"`:
  "Passed! - Failed: 0, Passed: 33".
- Stryker.NET first run: "60 total mutants will be tested", "The final mutation score is 80.00 %"; kill round: "65 total
  mutants will be tested", "The final mutation score is 100.00 %".
- StrykerJS first run: "Instrumented 3 source file(s) with 92 mutant(s)", "Final mutation score of 58.70"; kill round (`--force`):
  "Final mutation score of 84.78", "Done in 2 minutes and 28 seconds".
- `pnpm exec vitest run` on `UpgradeNotesBox.dismissal.test.tsx`, `LevelService.test.ts`, `UpgradeNotesBox.test.tsx`: 3 files,
  20 tests passed, 0 time-budget offenders.
- Main moved to `bc35e9c0e` (S3 prefactoring) during the pass, so the new tests were re-checked there before the commit:
  `dotnet build` of the test project, 0 warnings, 0 errors; `dotnet test --no-build` over the five classes above plus
  `UpgradeNotesTest`: "Passed! - Failed: 0, Passed: 239"; `pnpm exec vitest run` on `UpgradeNotesBox.dismissal.test.tsx` and
  `LevelService.test.ts`: 11 passed, 0 offenders. The Stryker scores stay those of `bfef9f97f`.
- `dotnet build`, the full `dotnet test` and `pnpm test`: not measured in this pass (Stryker.NET built the solution, warnings as
  errors, with the new tests in it; `dotnet build` of the test project gave 0 warnings, 0 errors).
