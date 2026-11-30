# Mutation testing — Epic 6474 feature B, slice S3 (one data freshness value per level)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1`. Gate is 80 % kill rate on each stack touched.

## Frontend

**S3's frontend meets the gate: 85.51 % (59 of 69) after one kill round, up from 66.67 % (46 of 69).** Every mutant left is
equivalent or sits in code no input can reach (see below). Counted over the mutants Stryker made, all on lines S3 wrote: the two row
components are new in S3, and `SettingsService.ts` is mutated only on lines 22-40, the two freshness methods.

| run | score | mutants | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| run A (S3 as reviewed) | 66.67 % | 69 | 46 | 15 | 0 | 8 | — |
| **kill round** (tests below, incremental) | **85.51 %** | 69 | 59 | 8 | 0 | 2 | 41 s |

Config, run from `Lighthouse.Frontend/` as `pnpm exec stryker run stryker.6474b-s3.frontend.json`, with the Vitest config
`vitest.mutation.6474b-s3.config.ts`. Mutated: `LevelFreshnessRow.tsx`, `RefreshSettingUpdater.tsx`, `SettingsService.ts:22-40`,
`RefreshAndOrderingTab.tsx:14-16` (no mutant: the tab only places the rows). Tests run: every `src/pages/Settings/Refresh/*.test.tsx`
(the kill round widened this from the oracle file alone, so the new files count), `src/pages/Settings/Organization/**/*.test.tsx` and
`SettingsService.test.ts`. The JSON report `stryker-S3-frontend.json` is gitignored (`**/mutation/stryker-*.json`), as in S1 and S2.

### Per file (score / mutants / killed / survived / no coverage)

| file | run A | kill round |
| --- | --- | --- |
| `pages/Settings/Refresh/LevelFreshnessRow.tsx` | 76.67 % / 30 / 23 / 7 / 0 | 93.33 % / 30 / 28 / 2 / 0 |
| `pages/Settings/Refresh/RefreshSettingUpdater.tsx` | 69.70 % / 33 / 23 / 8 / 2 | 75.76 % / 33 / 25 / 6 / 2 |
| `services/Api/SettingsService.ts` (lines 22-40) | 0.00 % / 6 / 0 / 0 / 6 | 100.00 % / 6 / 6 / 0 / 0 |
| **total** | **66.67 % / 69 / 46 / 15 / 8** | **85.51 % / 69 / 59 / 8 / 2** |

`RefreshSettingUpdater.tsx` stays under 80 % on its own; all eight of its mutants left are equivalent or unreachable (table below).

### Kill round

Tests only, no production edit. The approved oracle `RefreshSettingUpdater.test.tsx` is unchanged.

| mutant | killed by |
| --- | --- |
| `LevelFreshnessRow.tsx:17` `value >= 1` to `value > 1` | `LevelFreshnessRow.test.tsx` "is named after its level, accepts 1 minute as the smallest value and saves it" |
| `LevelFreshnessRow.tsx:35` `if (!saved)` to `if (true)` | `LevelFreshnessRow.test.tsx` "keeps the value the admin typed once it is saved" |
| `LevelFreshnessRow.tsx:52` `slotProps` to `{}` | `LevelFreshnessRow.test.tsx` "is named after its level, …" (finds the field by its accessible name, checks `min="1"`) |
| `LevelFreshnessRow.tsx:53` `htmlInput` to `{}` | same test |
| `LevelFreshnessRow.tsx:55` `aria-label` to `` `` `` | same test |
| `RefreshSettingUpdater.tsx:49` `level.levelId === levelId` to `false` | `RefreshSettingUpdater.values.test.tsx` "compares a later change with the value saved last, not with the one first loaded" |
| `RefreshSettingUpdater.tsx:42` effect dependencies `[settingsService]` to `[]` | `RefreshSettingUpdater.values.test.tsx` "shows the values of a new settings service in place of the old ones" |
| `SettingsService.ts:22, 23, 25` (method bodies, route) | `SettingsService.test.ts` "should read the data freshness of each level" |
| `SettingsService.ts:32, 33, 35` (method bodies, route) | `SettingsService.test.ts` "should send one level's data freshness" |

`SettingsService.test.ts` also gains "should reject a data freshness without its minutes" (the list is parsed, not trusted).

Break check: Stryker is the deliberate break here. Each mutant in the table was killed in the kill round by the new test named
beside it (its `killedBy` in the report), and each had survived or had no coverage in run A.

### Mutants left, with the reason each is equivalent or unreachable

| location | mutation | verdict |
| --- | --- | --- |
| `LevelFreshnessRow.tsx:41` | `sx={{ alignItems: "baseline" }}` to `{}` | equivalent: styling only, aligns the text with the field; nothing a test or user can act on changes |
| `LevelFreshnessRow.tsx:41` | `"baseline"` to `""` | equivalent: same styling value |
| `RefreshSettingUpdater.tsx:18` | initial levels `[]` to `["Stryker was here"]` | equivalent: the start state is loading, and `LoadingAnimation` renders no rows while loading or on error; the first answer replaces the list |
| `RefreshSettingUpdater.tsx:19` | initial `isLoading` `true` to `false` | equivalent: the effect sets it to `true` before the first paint the test (or user) can see |
| `RefreshSettingUpdater.tsx:20` | initial `hasError` `false` to `true` | equivalent: the effect sets it to `false` before the first paint |
| `RefreshSettingUpdater.tsx:52` | `return true` to `return false` after a save | equivalent: a saved value changes the row's key, so the row is built again from the saved value; the row's own reset on `false` runs on the row being replaced |
| `RefreshSettingUpdater.tsx:53` | `catch` block emptied | equivalent: it then returns `undefined`, which the row treats exactly like `false` (shows the saved value again) |
| `RefreshSettingUpdater.tsx:68` | row key to `` `` `` | equivalent: every reload passes through the loading look, which removes the rows, so no stale row is kept; after a save the row's props carry the new saved value; React only logs a duplicate-key warning |
| `RefreshSettingUpdater.tsx:39` | `.catch` callback emptied (no coverage) | unreachable: `fetchData` catches every error itself, so its promise never rejects; the `.catch` stays because the lint rule against floating promises asks for it |
| `RefreshSettingUpdater.tsx:40` | `console.error` text to `""` (no coverage) | unreachable, same reason; log text only |

### Runs

- `pnpm exec stryker run stryker.6474b-s3.frontend.json` (kill round, incremental): 85.51 %, "Final mutation score of 85.51 is greater
  than or equal to break threshold 80", done in 41 s.
- `pnpm exec vitest run src/pages/Settings/Refresh src/services/Api/SettingsService.test.ts`: 4 files, 21 tests passed.
- `pnpm test --changed`: exit 0, 3 files, 12 tests passed, 0 time-budget offenders.
- `pnpm biome check ./src`: "Checked 1534 files … No fixes applied."

## Backend

**S3's backend meets the gate on both runs: run A 93.22 % (55 of 59), up from 69.49 % (41 of 59); run B 85.71 % (24 of 28), up from
75.00 % (21 of 28)**, on the lines S3 changed (`git diff -U0 d6cd8911a HEAD`, counter `scratchpad/b-s3/mut-count.py`), after one kill
round. Tests only, no production edit. Every mutant left is equivalent (see below).

| run | score | mutants | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| run A (S3 as reviewed), changed lines | 69.49 % | 59 | 41 | 12 | 0 | 6 | — |
| **run A kill round**, changed lines | **93.22 %** | 59 | 55 | 3 | 0 | 1 | 4 m 29 s |
| run B (S3 as reviewed), changed lines | 75.00 % | 28 | 21 | 5 | 0 | 2 | — |
| **run B kill round**, changed lines | **85.71 %** | 28 | 24 | 3 | 0 | 1 | 4 m 52 s |

Configs, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs>/stryker.6474b.S3.backend.runX.json --output <abs>/out-S3-runX`. Run A mutates the OrganisationSetup
files and runs `Tests.Acceptance.OneStructure.OneFreshnessValue` plus every `Tests.Modules.OrganisationSetup` class (so the new classes
there count with no filter change). Run B mutates `UnitUpdater`, `RefreshLoopWakeUp`, the wake-up handler and `AppSettingsController`; the
kill round adds `AppSettingsControllerDataFreshnessTest` to its filter. The output folders are not committed.

### Per file, changed lines (score / mutants / killed / survived / no coverage)

| file | before | kill round |
| --- | --- | --- |
| `Modules/OrganisationSetup/Adapters/Persistence/AppSettingStore.cs` | 0.00 % / 2 / 0 / 0 / 2 | 100.00 % / 2 / 2 / 0 / 0 |
| `Modules/OrganisationSetup/Adapters/Startup/LevelFreshnessSeeder.cs` | 66.67 % / 21 / 14 / 5 / 2 | 80.95 % / 21 / 17 / 3 / 1 |
| `Modules/OrganisationSetup/Application/Structure/LevelFreshnessService.cs` | 57.89 % / 19 / 11 / 7 / 1 | 100.00 % / 19 / 19 / 0 / 0 |
| `Modules/OrganisationSetup/Domain/DataFreshness.cs` | 100.00 % / 12 / 12 / 0 / 0 | 100.00 % / 12 / 12 / 0 / 0 |
| `Modules/OrganisationSetup/Domain/Structure/OrganisationStructure.cs` | 80.00 % / 5 / 4 / 0 / 1 | 100.00 % / 5 / 5 / 0 / 0 |
| **run A total** | **69.49 % / 59 / 41 / 12 / 6** | **93.22 % / 59 / 55 / 3 / 1** |
| `API/AppSettingsController.cs` | 75.00 % / 4 / 3 / 0 / 1 | 100.00 % / 4 / 4 / 0 / 0 |
| `Modules/WorkItems/Adapters/Background/UnitUpdater.cs` | 80.95 % / 21 / 17 / 3 / 1 | 90.48 % / 21 / 19 / 1 / 1 |
| `Modules/WorkItems/Application/Policies/LevelFreshnessChangedWakeUpHandler.cs` | 33.33 % / 3 / 1 / 2 / 0 | 33.33 % / 3 / 1 / 2 / 0 |
| **run B total** | **75.00 % / 28 / 21 / 5 / 2** | **85.71 % / 28 / 24 / 3 / 1** |

### Kill round

| mutant (before) | killed by |
| --- | --- |
| `AppSettingStore.cs:11` `FirstOrDefault` to `First`, `==` to `!=` | `AppSettingStoreTest.The_freshness_minutes_of_a_level_are_its_own` (own SQLite database via `ServicePortHarness`) |
| `LevelFreshnessSeeder.cs:31` `\|\|` to `&&`; `:33` `return` removed | `LevelFreshnessSeederTest.Levels_that_all_have_a_value_are_left_as_they_are`, `Without_a_stored_structure_nothing_is_saved` |
| `LevelFreshnessSeeder.cs:55` `\|\|` to `&&` | `LevelFreshnessSeederTest.A_level_with_only_its_previous_interval_gets_the_new_install_default` |
| `LevelFreshnessService.cs:30` refusal text to `""` | `LevelFreshnessServiceTest.Saving_a_value_for_a_level_the_organisation_lacks_is_refused_naming_the_level` |
| `LevelFreshnessService.cs:48` conditional true/false; `:50` `Min` to `Max` | `LevelFreshnessServiceTest.The_next_check_comes_after_the_shortest_check_period_of_all_levels`, `Without_a_stored_structure_the_new_install_default_holds` |
| `LevelFreshnessService.cs:60` `FirstOrDefault` to `First`; `:61` conditional false; `:67` `?? []` removed | `LevelFreshnessServiceTest.Without_a_stored_structure_the_new_install_default_holds` |
| `LevelFreshnessService.cs:66` `??=` to `=` | `LevelFreshnessServiceTest.The_structure_is_read_from_the_store_once_for_every_question_that_follows` |
| `OrganisationStructure.cs:56` not-found block removed | `OrganisationStructureTest.Setting_the_freshness_of_a_level_the_organisation_does_not_have_is_refused_and_changes_nothing` |
| `AppSettingsController.cs:33` DTO initializer emptied | `AppSettingsControllerDataFreshnessTest.Reading_the_data_freshness_lists_each_level_with_its_value` (new file; the oracle class is untouched) |
| `UnitUpdater.cs:81` debug line removed, text to `""` | `UnitUpdaterTest.Schedule_RefreshesTheUnitsTheirLevelsValueMakesDue_AtTheirOwnAge`, which now also reads the debug lines. The class already pins the loop's log lines; this one is the only record of why a unit refreshed and how old its data was |

### Mutants left, with the reason each is equivalent

| location | mutation | verdict |
| --- | --- | --- |
| `LevelFreshnessSeeder.cs:30` | `?? []` removed | equivalent: the list is null only when the structure is null, and `structure is null \|\|` returns before `Count` is read |
| `LevelFreshnessSeeder.cs:40` | log statement removed, log text to `""` | equivalent: log text only, no behaviour reads it |
| `LevelFreshnessSeeder.cs:49` | block removed for a level with no previous-release keys (no coverage) | equivalent: the default key pair is `(null, null)`, no setting has a null key, so both reads give null and the method returns null as before |
| `UnitUpdater.cs:61` | `sleep.CancelAsync()` removed | equivalent in outcome: it only stops a pending delay early after a wake-up; the loop goes on the same way, the timer runs out unseen |
| `UnitUpdater.cs:91` | cancellation catch block emptied (no coverage) | equivalent: it then returns a zero pause, and the loop ends anyway because stopping was requested |
| `LevelFreshnessChangedWakeUpHandler.cs:13` | log statement removed, log text to `""` | equivalent: log text only; the wake-up itself is killed by the acceptance scenario |

### Runs

- `dotnet test --no-build --filter "<the six touched classes>"`: 29 passed, 0 failed.
- Stryker run A kill round: "The final mutation score is 82.00 %" (all lines), 93.22 % on changed lines, 4 m 29 s.
- Stryker run B kill round: "The final mutation score is 85.71 %" (all lines and changed lines), 4 m 52 s.
- `Lighthouse.Backend/Test-Fast.ps1` (builds first): "Passed! - Failed: 0, Passed: 13173, Skipped: 0, Total: 13173".
- `dotnet build` in `Lighthouse.Backend/`: "Build succeeded. 0 Warning(s) 0 Error(s)".
