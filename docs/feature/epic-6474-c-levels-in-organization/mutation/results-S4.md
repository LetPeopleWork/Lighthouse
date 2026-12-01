# Mutation testing — Epic 6474 feature C, slice S4 (a Premium System Admin removes the empty level above and adds it back)

Run 2026-12-01 against `main` @ `f9d675536`, in a detached worktree at that commit. Gate is 80 % kill rate on each stack
touched. One kill round, tests only, no production edit. The approved oracle files of S1 to S4 (among them
`RemoveLevelAboveTest.cs`, `LevelRemovedWireContractTest.cs`, `LevelsBox.removeLevel.test.tsx`,
`OverviewDashboard.levels.test.tsx`, `LevelsBox.test.tsx`, `LevelAdministrationServiceTest.cs`, `OrganisationStructureTest.cs`,
`TerminologyWordsTest.cs`, `OrganisationStructureQueryTest.cs`) are unchanged.

| stack | run | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.1.0) | first run (S4 as reviewed) | 74.84 % | 310 | 232 | 38 | 40 | 8 m 10 s |
| Backend (Stryker.NET 5.1.0) | kill round (`.kill.json` as run) | 84.52 % | 310 | 262 | 24 | 24 | 23 m 38 s |
| Backend (Stryker.NET 5.1.0) | **kill round, `LevelsController.cs` from its confirmation run** | **88.06 %** | 310 | 273 | 17 | 20 | + 3 m 28 s |
| Frontend (StrykerJS) | first run (S4 as reviewed) | 79.33 % | 150 | 119 | 25 | 6 | 5 m 7 s |
| Frontend (StrykerJS) | **kill round** (`--force`) | **98.00 %** | 150 | 147 | 3 | 0 | 5 m 7 s |

Wall clock is from the shell clock before and after each command. The backend kill round shared the machine with
another session's Stryker.NET run, which explains most of its length. Output folders and JSON reports are not
committed. "Tested" counts every scored mutant (killed, survived, no coverage); compile errors and ignored mutants are
not counted.

## Backend

Configs `stryker.6474c.S4.backend.json` (first run) and `stryker.6474c.S4.backend.kill.json` (kill round), run from
`Lighthouse.Backend/Lighthouse.Backend.Tests/` as `dotnet stryker --config-file <abs path> --output <scratchpad>`.
`coverage-analysis` is `perTest`, concurrency 4. Fifteen files, so one run.

Mutated, as whole files (Stryker.NET ignores line ranges). S4's members in each:

| file | S4's members |
| --- | --- |
| `Domain/Structure/OrganisationStructure.cs` | the leaf and level-above fields, `Holds`, `RemoveLevelAbove`, `AddLevelAbove`, `Held`, `Replace`, `IsALeafWithAtMostOneLevelAbove` |
| `Domain/Structure/LevelRemovalOutcome.cs`, `LevelAddOutcome.cs` | the whole records (new); give no mutants |
| `Application/Structure/LevelAdministrationService.cs` | `RemoveLevelAbove`, `AddLevelAbove`, `SaveTheRemoval`, `SavedAndAnnounced` |
| `Application/Structure/LevelAddBack.cs`, `LevelTerminologyRows.cs` | the whole classes (new; `Follow` moved here from S3's `SaveTheRename`) |
| `Application/Structure/TerminologyWords.cs` | `Of` without a level above, `SeededLevelAbove`, `WordFor`'s empty words, `SeedTheStructure`'s refusal |
| `Application/Structure/OrganisationStructureQuery.cs` | `Structure`'s unit counts |
| `Application/TerminologyService.cs` | `AnsweredFrom` for a removed level |
| `Application/Units/UnitLifecycleService.cs` | `CreatePortfolio`'s removed-level check, `TheLevelAboveIsRemoved`, `SavedOnTheLevelAbove` with its retries, `SavedWithoutTheLevels` |
| `Adapters/Persistence/OrganisationStructureStore.cs` | `WriteLevels`' deletion of a removed level's record |
| `Adapters/Persistence/LevelUnitCount.cs` | the whole class (new) |
| `Adapters/Startup/OrganisationStructureMigrator.cs` | `AddTheLevelAboveBackForPortfoliosWithoutIt` and its call in `Seed` |
| `API/LevelsController.cs` | `RemoveLevel`, `AddLevel`, `LevelsHeld`, `TheAddedLevel`, `NotBuilt`, `NoLevelAboveToRemove`, `LevelsChangedMeanwhile` |
| `API/Helpers/UnitRefusals.cs` | `LevelRemoved`, `LevelsChangedMeanwhile` |

Not mutated: `API/Helpers/OwnerSettingRefusals.cs` (S4 adds one delegating line with no mutable expression; the other
160 lines are older), `API/PortfoliosController.cs` (S4 adds two type checks that hand the outcome to `UnitRefusals`,
pinned by `LevelRemovedWireContractTest`; the other 180 lines are older and not in the brief),
`LevelWriteOutcome.cs`, `UnitSaveOutcome.cs`, `Contracts/LevelRemoved.cs`, `Contracts/LevelView.cs`,
`ILevelAdministration.cs`, `ILevelUnitCount.cs`, `OrganisationSetupModule.cs` (records, interfaces and registrations
without logic).

Tests run, first run: `Tests.Acceptance.OneStructure.RemoveLevelAboveTest`, every class under
`Tests.Modules.OrganisationSetup`, `Tests.API.LevelsControllerTest`, `Tests.API.PortfoliosControllerTest`, and by name
`Tests.Contracts.LevelRemovedWireContractTest`.

- `RemoveLevelAboveTest` is the slice's oracle at the application-service port (no host). It is in because only it
  reaches the compare-and-set of a removal, an add-back and a Portfolio create over a real database, the retries of
  `SavedOnTheLevelAbove` when another write overtakes the create, and the start-up add-back; no unit test drives them.
- `LevelRemovedWireContractTest` starts a host, which mutation configs normally leave out. It is in because the 409
  with code `level-removed` from the Portfolio create route, and the status codes of `RemoveLevel` and `AddLevel`, are
  pinned only there.

The kill round widens the filter in two ways, recorded in `stryker.6474c.S4.backend.kill.json`:

- the whole folder `Tests.Acceptance.OneStructure` instead of `RemoveLevelAboveTest` alone. `LevelTerminologyRows.Follow`
  now carries S3's rename write, which only `RenameLevelTest` drives over a database; the sorting of the upgrade notes in
  `OrganisationStructureQuery` is pinned by `UpgradeNotesTest`; and the first-start path of the migrator by the
  folder's upgrade scenarios. Those mutants were survivors or uncovered only because their tests were outside the filter.
- `Tests.API.Helpers.UnitRefusalsTest` (the unit tests of `UnitRefusals.cs`, which is mutated whole) and the new
  `Tests.API.LevelsControllerLevelAboveTest`.

The kill round as run missed `LevelsControllerLevelAboveTest`: its name does not contain `LevelsControllerTest`, the
term the run used. Its 11 kills were confirmed by a narrowed run of `LevelsController.cs` alone with that class,
`LevelsControllerTest`, `RemoveLevelAboveTest` and `LevelRemovedWireContractTest` ("45 total mutants will be tested",
"The final mutation score is 89.80 %", 3 m 28 s). The committed `.kill.json` names the class, so a re-run reproduces the
combined figure. The first run reported "270 total mutants will be tested", the kill round 286.

The filter otherwise leaves out `API.Integration`, `Tests.Architecture`, `Integration.Containers` and anything named
`IntegrationTest`; no live tracker category is selected.

### Per file (score / tested / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `API/Helpers/UnitRefusals.cs` (whole file) | 14.29 % / 7 / 1 / 2 / 4 | 100.00 % / 7 / 7 / 0 / 0 |
| `API/LevelsController.cs` (whole file) | 67.35 % / 49 / 33 / 8 / 8 | 89.80 % / 49 / 44 / 1 / 4 (confirmation run) |
| `Adapters/Persistence/LevelUnitCount.cs` | 80.00 % / 5 / 4 / 1 / 0 | 100.00 % / 5 / 5 / 0 / 0 |
| `Adapters/Persistence/OrganisationStructureStore.cs` | 87.10 % / 31 / 27 / 4 / 0 | 90.32 % / 31 / 28 / 3 / 0 |
| `Adapters/Startup/OrganisationStructureMigrator.cs` (whole file) | 26.09 % / 46 / 12 / 16 / 18 | 43.48 % / 46 / 20 / 10 / 16 |
| `Application/Structure/LevelAddBack.cs` | 80.00 % / 5 / 4 / 0 / 1 | 100.00 % / 5 / 5 / 0 / 0 |
| `Application/Structure/LevelAdministrationService.cs` | 86.67 % / 15 / 13 / 1 / 1 | 100.00 % / 15 / 15 / 0 / 0 |
| `Application/Structure/LevelTerminologyRows.cs` | 50.00 % / 2 / 1 / 1 / 0 | 100.00 % / 2 / 2 / 0 / 0 |
| `Application/Structure/OrganisationStructureQuery.cs` (whole file) | 80.00 % / 15 / 12 / 3 / 0 | 100.00 % / 15 / 15 / 0 / 0 |
| `Application/Structure/TerminologyWords.cs` (whole file) | 83.87 % / 31 / 26 / 1 / 4 | 96.77 % / 31 / 30 / 1 / 0 |
| `Application/TerminologyService.cs` | 100.00 % / 18 / 18 / 0 / 0 | 100.00 % / 18 / 18 / 0 / 0 |
| `Application/Units/UnitLifecycleService.cs` (whole file) | 88.24 % / 34 / 30 / 0 / 4 | 94.12 % / 34 / 32 / 2 / 0 |
| `Domain/Structure/OrganisationStructure.cs` (whole file) | 98.08 % / 52 / 51 / 1 / 0 | 100.00 % / 52 / 52 / 0 / 0 |
| `LevelRemovalOutcome.cs`, `LevelAddOutcome.cs` | no mutants | no mutants |
| **total** | **74.84 % / 310 / 232 / 38 / 40** | **88.06 % / 310 / 273 / 17 / 20** |

The migrator is the one file under the gate. S4's mutants in it are on lines 33 and 103-112: the call and the condition
are killed, and the two left are the add-back's log line. The other 40 are in the first-start upgrade and
the re-read of units an older release changed, which no earlier slice's run mutated; 26 of them are still not killed
(see "Accepted survivors").

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelsController.cs:55, 95` the not-built refusal of `RemoveLevel` and `AddLevel` (no coverage) | `LevelsControllerLevelAboveTest.Removing_a_level_before_the_levels_are_built_says_they_are_not_built_yet`, `Adding_a_level_before_the_levels_are_built_says_they_are_not_built_yet_and_nothing_is_tried` (new class) |
| `LevelsController.cs:65` the leaf title | `The_level_where_the_work_is_done_cannot_be_removed_and_nothing_is_tried` |
| `LevelsController.cs:69, 70` a level the instance does not hold reaching the removal (`||`, block removed) | `A_level_the_instance_does_not_hold_is_not_removed_and_nothing_is_tried`, which asserts the removal is never asked for |
| `LevelsController.cs:82` the holds-units title | `A_level_that_still_holds_units_says_how_many_to_delete_first_in_the_organisations_word` |
| `LevelsController.cs:107, 108, 112` the add refusals' title and detail | `Adding_a_level_the_structure_cannot_find_says_where_to_read_the_levels`, `Adding_a_level_that_is_there_already_says_so_in_the_organisations_word` |
| `LevelsController.cs:168, 175` the not-removed and changed-meanwhile titles | the not-held and `A_removal_lost_to_another_change_says_to_load_the_levels_again` tests |
| `UnitRefusals.cs:29, 36` the level-removed and levels-changed titles | `UnitRefusalsTest.A_create_on_a_removed_level_is_refused_...`, `A_create_that_kept_losing_to_other_level_changes_is_refused_...` (added to the existing class) |
| `UnitRefusals.cs:21, 22, 43, 44` (older, no coverage) | the existing `UnitRefusalsTest`, now in the filter |
| `LevelUnitCount.cs:21` a level with another key counting the Portfolios | `LevelUnitCountTest.The_Portfolios_are_counted_on_the_level_above_and_on_no_level_with_another_key` (new, `ServicePortHarness`) |
| `OrganisationStructureMigrator.cs:105` `||` to `&&`: a start with no Portfolio adding the removed level back | `OrganisationStructureMigratorTest.A_start_without_Portfolios_leaves_the_removed_level_above_removed` (new, `ServicePortHarness`) |
| `LevelAddBack.cs:17`, `LevelAdministrationService.cs:64` a missing structure (no coverage) | `LevelAboveBeforeTheUpgradeTest` (new): both answer NotFound and save nothing |
| `TerminologyWords.cs:82-84` the missing-rows refusal of `SeededLevelAbove` (no coverage) | `LevelAboveBeforeTheUpgradeTest.The_level_above_cannot_take_its_seeded_words_while_rows_are_missing_and_the_refusal_names_them` |
| `UnitLifecycleService.cs:98` a create before the levels are built (no coverage) | `PortfolioCreateBeforeTheUpgradeTest` (new) |
| `OrganisationStructure.cs:116` `> 0` to `>= 0` | `OrganisationStructureWithoutLevelsTest` (new): an empty structure is refused with an `ArgumentException`, not an index error |
| `LevelAdministrationService.cs:83`, `LevelTerminologyRows.cs:20`, `OrganisationStructureQuery.cs:67, 68`, `OrganisationStructureStore.cs:65`, migrator first-start lines | the `Tests.Acceptance.OneStructure` folder in the filter (`RenameLevelTest`, `UpgradeNotesTest`, the upgrade scenarios) |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `LevelsController.cs:152` | `FirstOrDefault` to `First` in `TheAddedLevel` | equivalent in outcome: with no level above after a Done add both throw `InvalidOperationException`; only the message differs, and no path reaches it |
| `LevelsController.cs:85, 115, 143, 153` | the messages of the `_` arms and of the add's `??` throw (no coverage) | unreachable: `LevelWriteOutcome` has a private constructor and its sealed cases are all matched above; a Done add is read back with its level above |
| `OrganisationStructureStore.cs:76` | `All` to `Any` in `WriteLevels` | equivalent in stored outcome: with two levels every record is deleted and rewritten from the structure with the same key and words; with one level `Any` and `All` agree |
| `OrganisationStructureStore.cs:79, 80` | either of `stored.Levels.Remove(record)` and `context.Remove(record)` removed | equivalent: each alone deletes the row (a record dropped from the required collection is deleted as an orphan; a removed entity is deleted wherever it is held) |
| `TerminologyWords.cs:65` | `Single` to `SingleOrDefault` for the Team level (older than S4) | as in S3: a structure without the Team level cannot be built, so both fail loudly |
| `UnitLifecycleService.cs:36, 55` | the save of the connection's list after a refused Team or Portfolio (older than S4) | not S4's; the list is saved by the next accepted save on the same request, and no test in this filter reads it after a refusal alone. Follow-up for the owner of the item-type narrowing |
| `OrganisationStructureMigrator.cs:111` | the add-back's warning, its statement and its text | log line; no behaviour reads it |
| `OrganisationStructureMigrator.cs:32, 99` | the older debug and information log lines | log lines |
| `OrganisationStructureMigrator.cs:40-42, 54-60, 68, 89-93, 121, 140, 143, 147, 157, 178` | the first-start upgrade's refusals, the race with another instance, the re-read of units an older release changed and its loss notices (older than S4, 21 mutants) | not S4's code, mutated only because the file is mutated whole; no earlier slice's run mutated this file. The first-start scenarios live in `API.Integration` and the `Integration.Containers` race tests, which this config leaves out. Follow-up: a mutation run of the migrator with its own port scenarios |

## Frontend

Config `stryker.6474c.S4.frontend.json`, with the Vitest config `vitest.stryker.mutation.S4.ts`, run from
`Lighthouse.Frontend/` as
`LIGHTHOUSE_TEST_WORKERS=3 pnpm exec stryker run ../docs/feature/epic-6474-c-levels-in-organization/mutation/stryker.6474c.S4.frontend.json --incremental`
(the recorded kill-round score adds `--force`, because the Vitest include list changed between the runs).
`coverageAnalysis` is `perTest`; the incremental file is `reports/mutation/stryker-incremental-6474c-S4.json`
(gitignored); temp dir `.stryker-tmp-6474c-S4`.

Mutated, at `f9d675536`: `RemoveLevelButton.tsx`, `AddLevelAboveButton.tsx`, `useLevelAboveChanges.ts`,
`RemoveLevelDialog.tsx`, `couldNotSave.ts` (new, whole files); `LevelsBox.tsx` at S4's lines only (35, 72-76, 89-91,
100-101, 114-119, 152-161, 195-200, 219-231, 240-247); `useLevels.ts:21` (`hasLevelAbove`); `LevelService.ts:11, 47-57`
(`removeLevelAbove`, `addLevelAbove`); `Header.tsx:47, 67-69`; `OverviewDashboard.tsx:53, 269, 342, 376-387`;
`OnboardingStepper.tsx:65, 76, 78, 115`. Not mutated: `OverviewDashboard.tsx`'s delete dialog, moved unchanged into
`OwnerDeleteDialog.tsx` by S4 (a move, not new behaviour); the one-line import changes of `RenameLevelDialog.tsx` and
`UpgradeNotesBox.tsx`; `Level.ts`, `LevelNames.ts`, `UsageDataEventName.ts` (types and an enum value).

Tests run: `LevelsBox.removeLevel.test.tsx`, `useLevelAboveChanges.test.tsx`, `LevelsBox.test.tsx`,
`LevelsBox.ready.test.tsx`, `LevelsBox.renaming.test.tsx`, `RenameLevelDialog.test.tsx`, `UpgradeNotesBox.test.tsx`,
`LevelService.test.ts`, `Header.test.tsx`, `Header.featuresNav.test.tsx`, `OverviewDashboard.levels.test.tsx`,
`OverviewDashboard.test.tsx`, `OnboardingStepper.test.tsx`, plus `RemoveLevelButton.test.tsx`,
`RemoveLevelDialog.test.tsx` and `Header.teamsOnlyNav.test.tsx` (new) in the kill round.

### Per file (score / mutants / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `pages/Settings/Organization/useLevelAboveChanges.ts` | 75.68 % / 37 / 28 / 9 / 0 | 100.00 % / 37 / 37 / 0 / 0 |
| `pages/Settings/Organization/LevelsBox.tsx` (S4 lines) | 97.30 % / 37 / 36 / 1 / 0 | 97.30 % / 37 / 36 / 1 / 0 |
| `pages/Settings/Organization/RemoveLevelButton.tsx` | 80.00 % / 20 / 16 / 4 / 0 | 100.00 % / 20 / 20 / 0 / 0 |
| `pages/Settings/Organization/RemoveLevelDialog.tsx` | 61.11 % / 18 / 11 / 7 / 0 | 94.44 % / 18 / 17 / 1 / 0 |
| `pages/Overview/OverviewDashboard.tsx` (S4 lines) | 100.00 % / 9 / 9 / 0 / 0 | 100.00 % / 9 / 9 / 0 / 0 |
| `services/Api/LevelService.ts` (S4 lines) | 0.00 % / 7 / 0 / 1 / 6 | 100.00 % / 7 / 7 / 0 / 0 |
| `pages/Settings/Organization/AddLevelAboveButton.tsx` | 83.33 % / 6 / 5 / 1 / 0 | 83.33 % / 6 / 5 / 1 / 0 |
| `components/Common/OnboardingStepper/OnboardingStepper.tsx` (S4 lines) | 83.33 % / 6 / 5 / 1 / 0 | 100.00 % / 6 / 6 / 0 / 0 |
| `hooks/useLevels.ts` (line 21) | 100.00 % / 5 / 5 / 0 / 0 | 100.00 % / 5 / 5 / 0 / 0 |
| `components/App/Header/Header.tsx` (S4 lines) | 75.00 % / 4 / 3 / 1 / 0 | 100.00 % / 4 / 4 / 0 / 0 |
| `pages/Settings/Organization/couldNotSave.ts` | 100.00 % / 1 / 1 / 0 / 0 | 100.00 % / 1 / 1 / 0 / 0 |
| **total** | **79.33 % / 150 / 119 / 25 / 6** | **98.00 % / 150 / 147 / 3 / 0** |

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelService.ts:11, 47-57` the route key, both bodies and both routes (no coverage) | `LevelService.test.ts` "removes the level above by the key it is stored under", "adds the level above back by posting to the levels" (new) |
| `useLevelAboveChanges.ts:40` `isSaving` always false | `useLevelAboveChanges.test.tsx` "marks a removal as saving once a level is picked to remove" (new) |
| `useLevelAboveChanges.ts:50, 51` the holds-units check widened or always true | "after %s passes it on and asks the levels again only for a level that holds units", three rows: the holds-units refusal, another refusal, a failure that is no `ApiError` |
| `useLevelAboveChanges.ts:57, 68, 69` the words and levels not read again | "reads the words and the levels again after the level above is removed / added back" |
| `useLevelAboveChanges.ts:36, 65` the add failure shown from the start, or not cleared on the next add | "shows no failure before an add, the failure once an add fails, and none while the next add is on its way" |
| `RemoveLevelDialog.tsx:30, 33, 34, 37, 40, 41` failure shown at once, Remove never held, failure kept on a retry, no close on success, Remove held after a failure | `RemoveLevelDialog.test.tsx` (new), two tests |
| `RemoveLevelButton.tsx:9, 10, 23` an unknown unit count taken for an empty level, or a made-up reason shown | `RemoveLevelButton.test.tsx` (new), on a fake clock past the tooltip delay |
| `Header.tsx:69` an extra empty navigation entry with the Teams only | `Header.teamsOnlyNav.test.tsx` "offers Overview and Reports only once the levels are known to be one" (new) |
| `OnboardingStepper.tsx:78` the step memo kept when the levels turn out to be one | `OnboardingStepper.test.tsx` "is done once the levels, on their way at first, turn out to be one" (added to S4's describe) |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `AddLevelAboveButton.tsx:17` | the box's `sx` to `{}` | equivalent: the top margin only; the button and the failure stay and work |
| `RemoveLevelDialog.tsx:52` | the failure's `sx` to `{}` | equivalent: the top margin only |
| `LevelsBox.tsx:200` | the leaf found as the first level | equivalent: the levels read is ordered by ordinal (the backend's `OrganisationStructureQuery` sorts it), so the first level is the leaf |

### After the run

`git status` in the worktree showed only the new and changed files of this pass; no mutant was left in `src/`, and no
`.stryker-tmp-*` folder remained.

## Runs

- Before the first run, in the worktree: `dotnet test --no-build` over the first config's filter: "Passed! - Failed: 0,
  Passed: 408".
- After the new backend tests: `dotnet build` of the test project, 0 warnings, 0 errors; `dotnet test --no-build` over the
  seven new or touched classes: "Passed! - Failed: 0, Passed: 19".
- Stryker.NET first run: "270 total mutants will be tested", "The final mutation score is 74.84 %"; kill round: "286 total
  mutants will be tested", "The final mutation score is 84.52 %"; confirmation of `LevelsController.cs`: "45 total mutants
  will be tested", "The final mutation score is 89.80 %".
- StrykerJS first run: "Instrumented 11 source file(s) with 150 mutant(s)", "Final mutation score of 79.33"; kill round
  (`--force`): "Final mutation score of 98.00", "Done in 5 minutes and 6 seconds".
- `pnpm exec vitest run` on `RemoveLevelButton.test.tsx`, `RemoveLevelDialog.test.tsx`, `useLevelAboveChanges.test.tsx`,
  `LevelService.test.ts`: 25 passed, 0 time-budget offenders; on `OnboardingStepper.test.tsx`: 28 passed, 0 offenders; on
  `Header.teamsOnlyNav.test.tsx`: 1 passed, 0 offenders.
- `dotnet build`, the full `dotnet test` and `pnpm test`: not measured in this pass.
