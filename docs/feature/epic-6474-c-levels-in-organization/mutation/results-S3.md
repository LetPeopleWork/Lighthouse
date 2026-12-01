# Mutation testing — Epic 6474 feature C, slice S3 (a Premium System Admin renames a level)

Run 2026-12-01 against `main` @ `90e82469c`, in a detached worktree at that commit. Gate is 80 % kill rate on each stack
touched. One kill round, tests only, no production edit. The approved oracle files `RenameLevelTest.cs`,
`TerminologyKeyOnLevelWireContractTest.cs`, `RenameLevelDialog.test.tsx` and those of S1 and S2 (among them
`LevelsBox.test.tsx`) are unchanged.

| stack | run | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first run (S3 as reviewed) | 75.48 % | 155 | 117 | 26 | 12 | 8 m 17 s |
| Backend (Stryker.NET) | **kill round** | **97.42 %** | 155 | 151 | 2 | 2 | 7 m 19 s |
| Frontend (StrykerJS 10.1.1) | first run (S3 as reviewed) | 80.90 % | 89 | 72 | 14 | 3 | 1 m 58 s |
| Frontend (StrykerJS 10.1.1) | **kill round** (`--force`) | **96.63 %** | 89 | 86 | 3 | 0 | 1 m 46 s |

Wall clock is from the shell clock before and after each command. Output folders and JSON reports are not committed.
"Tested" counts every scored mutant (killed, survived, no coverage); compile errors and ignored mutants are not counted.

## Backend

Config `stryker.6474c.S3.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs path> --output <scratchpad>`, for both runs (the kill round changed only tests, so the
same config gives a comparable score). `coverage-analysis` is `perTest`, concurrency 4. Twelve files, so one run.

Mutated, as whole files (Stryker.NET ignores line ranges). S3's members in each:

| file | S3's members |
| --- | --- |
| `Application/Structure/LevelAdministrationService.cs` | `Rename`, `SaveTheRename` (the dismissal is S2's) |
| `Application/Structure/LevelNames.cs` | the whole record (new) |
| `Application/Structure/TerminologyWords.cs` | `KeysOf` and the two key lists; `From`, `Of`, `WordFor` are earlier |
| `Application/TerminologyService.cs` | `UpdateTerminology` and `AnsweredFrom` |
| `Domain/Structure/OrganisationStructure.cs` | `Rename`'s trimming and `MissingNames` |
| `Domain/Structure/RenameOutcome.cs` | `NameMissing.Fields` |
| `Domain/Structure/TermPair.cs` | `Trimmed` |
| `Adapters/Persistence/OrganisationStructureStore.cs` | `LoadForChange`, `SaveIfUnchanged`, `WriteLevels`, `StoredRecord`, `StructureOf` |
| `API/LevelsController.cs` | `RenameLevel` and its three codes |
| `API/TerminologyController.cs` | `UpdateTerminology`'s refusal |
| `API/DTO/LevelRenameRequest.cs` | the whole record (new); not in the brief's list, mutated because `ToNames` has logic |
| `Models/TerminologyEntry.cs` | `NamesALevel` and `ValueRendering` |

`StructureForChange.cs`, `LevelWriteOutcome.cs`, `TerminologyUpdateOutcome.cs` and `Contracts/LevelRenamed.cs` are
records without logic and are not mutated. `LevelNames.cs`, `RenameOutcome.cs` and `TermPair.cs` give no mutants.

Tests run: `Tests.Acceptance.OneStructure.RenameLevelTest`, every class under `Tests.Modules.OrganisationSetup`,
`Tests.API.LevelsControllerTest`, `Tests.API.TerminologyControllerTest`, `Tests.Models.TerminologyEntryTest` (the unit
tests of `TerminologyEntry.cs`, which is mutated whole), and by name `Tests.Contracts.TerminologyKeyOnLevelWireContractTest`.

- `RenameLevelTest` is the slice's oracle at the application-service port (no host). It is in because only it reaches the
  compare-and-set of `OrganisationStructureStore.SaveIfUnchanged` over a real database and the dual write of the level and
  its Terminology rows in one transaction; no unit test drives either.
- `TerminologyKeyOnLevelWireContractTest` starts a host, which mutation configs normally leave out. It is in because the
  400 with its code `terminology-key-on-level` and `NamesALevel` on the wire of `TerminologyController` are pinned only
  there.

The filter otherwise leaves out `API.Integration`, `Tests.Architecture`, `Integration.Containers` and anything named
`IntegrationTest`; no live tracker category is selected. Stryker reported "143 total mutants will be tested" on the first
run and 153 on the kill round, once the no-coverage mutants had covering tests, against the twelve files above.

### Per file (score / tested / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `API/DTO/LevelRenameRequest.cs` | 50.00 % / 8 / 4 / 0 / 4 | 100.00 % / 8 / 8 / 0 / 0 |
| `API/LevelsController.cs` (whole file) | 23.53 % / 17 / 4 / 11 / 2 | 94.12 % / 17 / 16 / 0 / 1 |
| `API/TerminologyController.cs` | 28.57 % / 7 / 2 / 4 / 1 | 85.71 % / 7 / 6 / 0 / 1 |
| `Models/TerminologyEntry.cs` (whole file) | 42.86 % / 7 / 3 / 4 / 0 | 100.00 % / 7 / 7 / 0 / 0 |
| `Adapters/Persistence/OrganisationStructureStore.cs` | 96.30 % / 27 / 26 / 1 / 0 | 100.00 % / 27 / 27 / 0 / 0 |
| `Application/Structure/LevelAdministrationService.cs` | 66.67 % / 15 / 10 / 0 / 5 | 100.00 % / 15 / 15 / 0 / 0 |
| `Application/Structure/TerminologyWords.cs` (whole file) | 79.17 % / 24 / 19 / 5 / 0 | 91.67 % / 24 / 22 / 2 / 0 |
| `Application/TerminologyService.cs` | 100.00 % / 21 / 21 / 0 / 0 | 100.00 % / 21 / 21 / 0 / 0 |
| `Domain/Structure/OrganisationStructure.cs` (whole file) | 96.55 % / 29 / 28 / 1 / 0 | 100.00 % / 29 / 29 / 0 / 0 |
| `Application/Structure/LevelNames.cs`, `Domain/Structure/RenameOutcome.cs`, `Domain/Structure/TermPair.cs` | no mutants | no mutants |
| **total** | **75.48 % / 155 / 117 / 26 / 12** | **97.42 % / 155 / 151 / 2 / 2** |

Of the first run's 38 mutants not killed, these were in code older than S3, reached because the files are mutated whole:
`TerminologyEntry.cs:11, 13, 15` (the empty-string initialisers), `TerminologyWords.cs:51, 63, 64, 79`,
`OrganisationStructure.cs:19`, and `LevelAdministrationService.cs:43-53` (S2's dismissal, which S2's run killed through
`UpgradeNotesTest`, outside this filter). All but two are killed now.

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelRenameRequest.cs:12` each `?? string.Empty` to `"Stryker was here!"` (no coverage) | `LevelsControllerTest.A_rename_with_every_name_left_out_reaches_the_rename_as_four_empty_names_and_the_refusal_names_all_four` (new) |
| `LevelsController.cs:61, 62` the name-missing title and detail, the `is` / `are` choice and the field separator | the same test, and `A_rename_with_one_empty_name_says_that_name_is_empty` (new) |
| `LevelsController.cs:66, 67` the not-found title and detail | `Renaming_a_level_there_is_not_says_where_to_read_the_levels_that_can_be_renamed` (new) |
| `LevelsController.cs:71, 72` the changed-meanwhile title and detail | `A_rename_lost_to_another_change_says_to_read_the_levels_again` (new) |
| `TerminologyController.cs:41-43` the key-on-level title, detail and the key separator | `TerminologyControllerTest.Words_that_name_a_level_are_refused_naming_each_and_saying_where_to_rename_a_level` (new) |
| `TerminologyEntry.cs:32` `ValueRendering` always answering the word, even the default one | `TerminologyEntryTest.An_entry_renders_its_default_word_with_an_empty_value_and_any_other_word_as_itself` (new) |
| `TerminologyEntry.cs:11, 13, 15` the empty initialisers | `TerminologyEntryTest.A_new_entry_starts_with_every_word_empty` (the touched test, which only asserted not-null) |
| `OrganisationStructureStore.cs:20` `LoadForChange` reading a missing record | `OrganisationStructureStoreTest.Before_the_first_upgrade_there_is_no_structure_to_change` (new class, `ServicePortHarness`) |
| `LevelAdministrationService.cs:43, 44, 47, 48, 53` the dismissal (no coverage here) | `LevelAdministrationServiceTest.A_dismissal_stores_the_line_of_that_connection_in_the_spelling_it_is_shown_in` and `A_type_only_another_connection_has_on_both_levels_is_no_line_to_dismiss_and_nothing_is_stored` (new) |
| `TerminologyWords.cs:39` the `KeysOf` refusal text | `TerminologyWordsTest.A_level_the_organisation_does_not_have_has_no_keys`, which now asserts the sentence, not only the key it echoes |
| `TerminologyWords.cs:51, 79` the second half of the missing-rows refusal; the key separator of the `WordFor` refusal | `Missing_rows_are_refused_naming_each_one` and `A_key_that_names_no_level_has_no_word`, asserting the full sentences |
| `OrganisationStructure.cs:19` the second half of the wrong-levels refusal | `OrganisationStructureTest.One_level_is_refused_naming_the_keys_given`, asserting the remedy |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `LevelsController.cs:73` | the message of the `_` arm to `""` (no coverage) | unreachable: `LevelWriteOutcome` has a private constructor and four sealed cases, all matched above it |
| `TerminologyController.cs:45` | the message of the `_` arm to `""` (no coverage) | unreachable: `TerminologyUpdateOutcome` has a private constructor and two sealed cases, both matched above it |
| `TerminologyWords.cs:63, 64` | `Single` to `SingleOrDefault` in `Of` (older than S3) | equivalent in outcome: a structure without a Team or Portfolio level fails loudly either way, with an `InvalidOperationException` or a `NullReferenceException` on the next line; no path builds one for `Of` |

## Frontend

Config `stryker.6474c.S3.frontend.json`, with the Vitest config `vitest.stryker.mutation.S3.ts`, run from `Lighthouse.Frontend/` as
`LIGHTHOUSE_TEST_WORKERS=3 pnpm exec stryker run ../docs/feature/epic-6474-c-levels-in-organization/mutation/stryker.6474c.S3.frontend.json --incremental`
(the recorded kill-round score adds `--force`, because the Vitest include list changed between the runs). `coverageAnalysis` is
`perTest`; the incremental file is `reports/mutation/stryker-incremental-6474c-S3.json` (gitignored); temp dir `.stryker-tmp-6474c-S3`.

Mutated, at `90e82469c`: `RenameLevelDialog.tsx` (new, whole file); `LevelsBox.tsx` at S3's lines only (37-67, 77-81, 85-88,
96, 101, 134-173, 192-200); `TerminologyConfiguration.tsx:19-21, 47, 201`; `LevelService.ts:31-38` (`renameLevel`);
`Terminology.ts:19` (gives no mutants). `models/Levels/LevelNames.ts` is a type only. Tests run: `RenameLevelDialog.test.tsx`,
`LevelsBox.test.tsx`, `LevelsBox.ready.test.tsx`, `TerminologyConfiguration.test.tsx` and `LevelService.test.ts`, plus
`RenameLevelDialog.fields.test.tsx` and `LevelsBox.renaming.test.tsx` (new) in the kill round.

### Per file (score / mutants / killed / survived / no coverage)

| file | first run | kill round |
| --- | --- | --- |
| `pages/Settings/Organization/RenameLevelDialog.tsx` | 85.71 % / 49 / 42 / 7 / 0 | 95.92 % / 49 / 47 / 2 / 0 |
| `pages/Settings/Organization/LevelsBox.tsx` (S3 lines) | 81.82 % / 33 / 27 / 6 / 0 | 100.00 % / 33 / 33 / 0 / 0 |
| `components/TerminologyConfiguration.tsx` (S3 lines) | 75.00 % / 4 / 3 / 1 / 0 | 75.00 % / 4 / 3 / 1 / 0 |
| `services/Api/LevelService.ts` (lines 31-38) | 0.00 % / 3 / 0 / 0 / 3 | 100.00 % / 3 / 3 / 0 / 0 |
| **total** | **80.90 % / 89 / 72 / 14 / 3** | **96.63 % / 89 / 86 / 3 / 0** |

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `LevelService.ts:31-34` `renameLevel` emptied, the route to an empty string (no coverage) | `LevelService.test.ts` "renames a level by its key, kept whole in the address, to the four names given" (new) |
| `RenameLevelDialog.tsx:20-23` the four field labels to `""` | `RenameLevelDialog.fields.test.tsx` "names each of the four fields, shows no failure before a save, and lets the names it opened with be saved at once" |
| `RenameLevelDialog.tsx:56` the failure cleared at the start of a save set instead | same file, "shows no failure while a save is on its way, and the failure once it is refused" |
| `LevelsBox.tsx:146` the System Admin check taking a loading or failed permissions answer as an answer | `LevelsBox.renaming.test.tsx` "offers no Edit while the permissions are on their way / could not be loaded" (the fallback while they are not known is permissive) |
| `LevelsBox.tsx:149` the licence not yet known taken as no Premium | same file, "offers Edit to a System Admin while the licence is still on its way" |
| `LevelsBox.tsx:96` the header's Edit column always or never there | the same three tests: the header has as many cells as a row |

### Closed after the kill round, proved by hand

Two survivors of the kill round got an assertion afterwards. A third Stryker run was not made (one kill round); each was
proved instead by putting the mutation into the source by hand, running the test red, and restoring the file (`git diff`
empty afterwards). The recorded score stays 96.63 %.

| mutant | killed by | probe |
| --- | --- | --- |
| `RenameLevelDialog.tsx:48` the failure shown from the start (`useState(true)`) | `RenameLevelDialog.fields.test.tsx`, first test, now asserts no failure on opening | `useState(true)` by hand: "1 failed, 1 passed" |
| `TerminologyConfiguration.tsx:21` the Premium explanation emptied | `LevelsBox.renaming.test.tsx` "says why Edit is disabled without Premium, in the words Terminology uses" (new); the oracle reads the tooltip's general sentence only | `""` by hand: "1 failed, 3 passed" |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `RenameLevelDialog.tsx:71` | the field stack's `sx` to `{}` | equivalent: the top padding of the stack only; fields, labels and buttons stay and work |

### After the run

`git status` in the worktree showed only the new and changed files of this pass; no mutant was left in `src/`, and no
`.stryker-tmp-*` folder remained.

## Runs

- Before the first run, in the worktree: `dotnet test --no-build` over the config's filter: "Passed! - Failed: 0, Passed: 556".
- After the new tests, in the worktree: `dotnet build` of the test project, 0 warnings, 0 errors; `dotnet test --no-build` over
  the seven touched or new classes: "Passed! - Failed: 0, Passed: 53".
- Stryker.NET first run: "143 total mutants will be tested", "The final mutation score is 75.48 %"; kill round: "153 total
  mutants will be tested", "The final mutation score is 97.42 %".
- StrykerJS first run: "Instrumented 5 source file(s) with 89 mutant(s)", "Final mutation score of 80.90"; kill round
  (`--force`): "Final mutation score of 96.63", "Done in 1 minute and 45 seconds".
- `pnpm exec vitest run` on `RenameLevelDialog.fields.test.tsx`, `LevelsBox.renaming.test.tsx`, `LevelService.test.ts`:
  3 files, 15 tests passed, 0 time-budget offenders.
- Main moved to `8993de089` (an S2 fix to `OrganisationStructureQuery` and its upgrade-note sentence, and `LevelService.test.ts`)
  during the pass, so the new tests were applied there (the rename test of `LevelService.test.ts` merged into main's version,
  in its `LevelService` block) and re-checked before the commit: `dotnet build` of the test project, 0 warnings, 0 errors;
  `dotnet test --no-build` over the seven classes above plus `RenameLevelTest`: "Passed! - Failed: 0, Passed: 272";
  `pnpm exec vitest run` on the three frontend files: 16 passed, 0 offenders. The Stryker scores stay those of `90e82469c`;
  the mutated S3 files did not change between the two commits.
- `dotnet build`, the full `dotnet test` and `pnpm test`: not measured in this pass.
