# Mutation testing — Epic 6474 feature D, slice S1 (the connection mapping tab)

Run 2026-12-02 against `main` @ `4d3ec5457` (first run) and @ the kill round's tests, committed as `42254ce13`. Gate is 80 % kill
rate on each stack touched. One kill round, tests only, no production edit; the approved oracle files
`ConnectionMappingEditTest.cs`, `ConnectionMappingWireContractTest.cs` and `ConnectionMappingTab.test.tsx` are unchanged.

| stack | run | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first run (S1 as reviewed) | 83.40 % | 253 | 211 | 21 | 21 | 11 m 53 s |
| Backend (Stryker.NET) | **kill round** | **94.47 %** | 253 | 239 | 9 | 5 | 12 m 46 s |
| Frontend (StrykerJS 10.1.1) | first run (S1 as reviewed) | 54.11 % | 292 | 158 | 104 | 30 | 6 m 11 s |
| Frontend (StrykerJS 10.1.1) | **kill round** (`--force`) | **90.07 %** | 292 | 263 | 29 | 0 | 6 m 32 s |

Wall clock is from the shell clock before and after each command (the frontend first run from Stryker's own "Done in"). The
frontend kill round took three runs (5 m 47 s at 84.25 %, 6 m 12 s at 89.38 %, then the recorded 6 m 32 s), each adding test files
to the Vitest include list, so each used `--force`. Output folders and JSON reports are not committed.

## Backend

Config `stryker.6474d.S1.backend.json`, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file <abs path> --output <scratchpad>`. `coverage-analysis` is `perTest`, concurrency 4. The kill round
used the same config with `Tests.API.ConnectionMappingsControllerTest` (new) added to the filter; the `mutate` list was not narrowed,
so both scores cover the same 253 mutants.

Mutated, as whole files (Stryker.NET ignores line ranges): `ConnectionMappingsController.cs`, `MappingRefusals.cs`, `UnitRefusals.cs`,
`ConcurrencyConflictExceptionFilter.cs`, `ConnectionMappingStore.cs`, `MappingVersion.cs`, every file under
`Application/Mapping/` (the service, its outcomes, `UnitNarrowing`), `UnitItemTypes.cs`, `UnitSettingsService.cs`, and the domain
files `ConnectionMapping.cs`, `ItemTypeName.cs`, `ItemTypeNameOutcome.cs`, `MappingEditOutcome.cs`, `SubsetChange.cs`. Records and
interfaces give no mutants.

Tests run: `Tests.Acceptance.OneStructure` (port scenarios, no host, including the slice's `ConnectionMappingEditTest` and
`ConnectionMappingFirstWriteRaceTest`), every class under `Tests.Modules.OrganisationSetup`, `Tests.API.Filters.ConcurrencyConflictExceptionFilterTest`,
`Tests.API.Helpers.UnitRefusalsTest`, and `Tests.Contracts.ConnectionMappingWireContractTest` by name. That wire contract starts a
host, which mutation configs normally leave out; it is in because before the kill round no test below the host reached the
controller. The filter leaves out `API.Integration`, `Tests.Architecture`, `Integration.Containers` and anything named
`IntegrationTest`; no live tracker category is selected.

### Per file (killed / survived / no coverage of tested)

| file | first run | kill round |
| --- | --- | --- |
| `API/ConnectionMappingsController.cs` | 6 / 1 / 8 of 15 | 12 / 0 / 3 of 15 |
| `API/Helpers/MappingRefusals.cs` | 3 / 3 / 8 of 14 | 14 / 0 / 0 of 14 |
| `API/Helpers/UnitRefusals.cs` | 7 / 0 / 1 of 8 | 8 / 0 / 0 of 8 |
| `API/Filters/ConcurrencyConflictExceptionFilter.cs` | 7 / 2 / 0 of 9 | 7 / 2 / 0 of 9 |
| `Adapters/Persistence/ConnectionMappingStore.cs` | 62 / 5 / 1 of 68 | 63 / 5 / 0 of 68 |
| `Adapters/Persistence/MappingVersion.cs` | 8 / 3 / 0 of 11 | 10 / 1 / 0 of 11 |
| `Application/Mapping/ConnectionMappingAdministrationService.cs` | 39 / 6 / 2 of 47 | 46 / 0 / 1 of 47 |
| `Application/Mapping/UnitNarrowing.cs` | 1 / 0 / 0 of 1 | 1 / 0 / 0 of 1 |
| `Application/Units/UnitItemTypes.cs` | 11 / 1 / 1 of 13 | 11 / 1 / 1 of 13 |
| `Application/Units/UnitSettingsService.cs` | 25 / 0 / 0 of 25 | 25 / 0 / 0 of 25 |
| `Domain/Mapping/ConnectionMapping.cs` | 36 / 0 / 0 of 36 | 36 / 0 / 0 of 36 |
| `Domain/Mapping/ItemTypeName.cs` | 6 / 0 / 0 of 6 | 6 / 0 / 0 of 6 |

Compile-error mutants (not counted, never tested): 23 in the service, 13 in `ConnectionMapping.cs`, 10 in `MappingVersion.cs`, 9 in
the store, 8 in `UnitSettingsService.cs` (the same counts in both runs).

### Closed by this pass

| mutant (first run) | killed by |
| --- | --- |
| `ConnectionMappingsController.cs:37, 51, 60` `?? string.Empty` to another text; `:59` `?? []` dropped | `ConnectionMappingsControllerTest.A_request_without_a_type_or_a_version_hands_the_mapping_empty_text_so_it_refuses_rather_than_fails` (new, controller built with `new`) |
| `MappingRefusals.cs:26-68` every refusal title and detail (8 no coverage, 3 survived) | `ConnectionMappingsControllerTest.A_refused_write_says_why_and_what_to_do`, one row per write outcome, plus the two read refusals |
| `UnitRefusals.cs:45` title of the overtaken unit save | `UnitRefusalsTest.A_save_that_another_change_overtook_is_refused_as_a_concurrency_conflict` (new row in an existing class) |
| `ConnectionMappingAdministrationService.cs:34, 205` the before-the-upgrade branches of the read | `ConnectionMappingAdministrationServiceTest.Before_the_upgrade_the_read_lists_the_Team_and_the_Portfolio_level_and_flags_a_type_on_both` (new, collaborators mocked) |
| `…Service.cs:170, 179, 181` the Portfolio branch of narrowing (finding, listing, ordering Portfolios) | `…Removing_a_type_from_the_Portfolio_level_narrows_the_Portfolios_in_number_order_and_asks_for_their_data_again` |
| `…Service.cs:127` `&&` to `\|\|`, `> 0` to `>= 0` (an empty fetch request after a removal that narrows nobody) | `…A_removal_that_narrows_no_unit_asks_for_no_data_again` |
| `MappingVersion.cs:24` empty version for no level rows; `:47` an empty parse taken as a version | `MappingVersionTest` (new): no rows read as `none`; `""`, `;`, `Team` and a bad token are no version |
| `ConnectionMappingStore.cs:75` the unparsable-version refusal of `TakeIfUnchanged` (no coverage) | `ConnectionMappingStoreTest.A_version_no_read_answered_takes_no_row` (new row in an existing class) |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `ConnectionMappingsController.cs:29, 43, 75`, `…Service.cs:90`, `UnitItemTypes.cs:48` | message of the `_ =>` / `default:` throw | unreachable: the outcome hierarchies are closed (private constructors), so the default arm never runs; the text is for a developer who adds a new outcome |
| `ConnectionMappingStore.cs:114` | `RollbackAsync` removed | equivalent: the `await using` transaction is disposed without a commit, which rolls it back |
| `MappingVersion.cs:20` | `OrderBy` to `OrderByDescending` | equivalent: the version is opaque to every caller and only read back through `Parse`, into a dictionary by level key, so the order of its parts changes nothing |
| `ConnectionMappingStore.cs:27, 157` | `Local ?? query` swapped | not changed by S1 (`Peek`, `Tracked`). Swapped, the database is read first; the tracked row wins only within a unit of work that staged a row, which no filtered test does |
| `ConnectionMappingStore.cs:149` | message of the missing-connection exception | not changed by S1; message wording |
| `ConnectionMappingStore.cs:184` | `continue` removed in `Stage` | not changed by S1. Without it an unchanged level row gets a new token on every stage, so a concurrent write to that level would be refused as changed meanwhile; no filtered test stages a mapping with an unchanged level next to a concurrent read of it |
| `ConcurrencyConflictExceptionFilter.cs:28` | the information log removed or emptied | not changed by S1 (S1 made two constants `internal`); log wording |
| `UnitItemTypes.cs:63` | `FirstOrDefault` to `First` | not changed by S1; throws only for a level the stored structure does not hold, which a save never names |

## Frontend

Config `stryker.6474d.S1.frontend.json`, with the Vitest config `vitest.stryker.mutation.S1.ts`, run from `Lighthouse.Frontend/` as
`pnpm exec stryker run ../docs/feature/epic-6474-d-connection-mapping/mutation/stryker.6474d.S1.frontend.json --incremental`
(each kill-round run with `--force`, because the Vitest include list changed). `coverageAnalysis` is `perTest`; the incremental file
is `reports/mutation/stryker-incremental-6474d-S1.json` (gitignored); temp dir `.stryker-tmp-6474d-S1`.

Mutated: `ConnectionMappingTab.tsx`, `ConnectionMappingLevels.tsx`, `AddItemTypeDialog.tsx`, `RemoveItemTypeDialog.tsx`,
`connectionMappingWords.ts`, `ConnectionMappingService.ts`, `models/Mapping/ConnectionMapping.ts`, `useConnectionMapping.ts`,
`settingsAreas.ts:39-47` (the tab S1 added) and `settingsPanels.tsx:46-49` (its panel). Not mutated: `SettingsTab.ts` (one union
member, a type) and `ApiServiceContext.ts` (the service registered in the default context, no logic).

Tests run in the first run: `ConnectionMappingTab.test.tsx`, `organizationTabs.test.tsx`, `settingsAreas.test.tsx`. The kill round
adds the seven new files below.

### Per file (killed / survived / no coverage of mutants)

| file | first run | kill round |
| --- | --- | --- |
| `Organization/AddItemTypeDialog.tsx` | 14 / 30 / 3 of 47 | 46 / 1 / 0 of 47 |
| `Organization/RemoveItemTypeDialog.tsx` | 23 / 29 / 5 of 57 | 53 / 4 / 0 of 57 |
| `Organization/ConnectionMappingTab.tsx` | 68 / 19 / 3 of 90 | 82 / 8 / 0 of 90 |
| `Organization/ConnectionMappingLevels.tsx` | 21 / 11 / 0 of 32 | 23 / 9 / 0 of 32 |
| `Organization/connectionMappingWords.ts` | 22 / 5 / 2 of 29 | 27 / 2 / 0 of 29 |
| `services/Api/ConnectionMappingService.ts` | 0 / 1 / 17 of 18 | 18 / 0 / 0 of 18 |
| `models/Mapping/ConnectionMapping.ts` | 1 / 5 / 0 of 6 | 5 / 1 / 0 of 6 |
| `hooks/useConnectionMapping.ts` | 3 / 1 / 0 of 4 | 3 / 1 / 0 of 4 |
| `models/Settings/settingsAreas.ts` (39-47) | 5 / 3 / 0 of 8 | 5 / 3 / 0 of 8 |
| `pages/Settings/settingsPanels.tsx` (46-49) | 1 / 0 / 0 of 1 | 1 / 0 / 0 of 1 |
| **total** | **158 / 104 / 30 of 292 (54.11 %)** | **263 / 29 / 0 of 292 (90.07 %)** |

### Closed by this pass

| mutants (first run) | killed by |
| --- | --- |
| `ConnectionMappingService.ts`, all 18 (routes, bodies, query param, parse); `ConnectionMapping.ts:4, 13, 23, 31` schema shapes to `{}` | `ConnectionMappingService.test.ts` (new): each call's route and body, and a mapping or reader missing a field is refused |
| `AddItemTypeDialog.tsx`, 32 (blank and duplicate refusals, trim, error state, saving and failed state, title) | `AddItemTypeDialog.test.tsx` (new, the dialog alone): blank name, a duplicate in another case, the trimmed add with Add held while it saves, a failed add that stays open and can be tried again |
| `RemoveItemTypeDialog.tsx`, 30 (spinner, could-not-read, readers list, removing and failed state, title) | `RemoveItemTypeDialog.test.tsx` (new): reading, could not read, no reader, the readers named and confirmed, a failed removal that reads them again |
| `ConnectionMappingTab.tsx:168` (connections list failed or refused); `:93-97` (the mapping read again after a write); `:56, 59` (the stored key until the levels are read) | `ConnectionMappingTab.states.test.tsx` (new, the tab without routes): both failures with Try again, and a refused add on a tab whose levels never arrive |
| `ConnectionMappingLevels.tsx:31` the both-levels filter dropped; `:53` the level row title | `ConnectionMappingLevels.test.ts` (new, on `typesOnBothLevels`), and the "Team level" check in the tab test above |
| `connectionMappingWords.ts:22, 23, 32, 39` | `connectionMappingWords.test.ts` (new): the sub-tab name from the host, a missing, empty, invalid or host-less address, and the already-on-level line |

### Accepted survivors

| location | mutation | verdict |
| --- | --- | --- |
| `ConnectionMappingTab.tsx:31, 86, 103, 188`, `ConnectionMappingLevels.tsx:51, 52, 55, 96`, `AddItemTypeDialog.tsx:92`, `RemoveItemTypeDialog.tsx:101` | MUI `sx` to `{}` or a value to `""` | equivalent: layout and spacing only; every text, button and state stays |
| `ConnectionMappingLevels.tsx:61` | chip `color` `"warning"` / `"default"` to `""` | presentational: the type on both levels keeps its warning icon and its warning line, which the oracle pins |
| `ConnectionMappingTab.tsx:46` | the lone spinner's `hasContentToDim` to `true` | equivalent here: it wraps no content (`null`), so there is nothing to dim; the oracle's lone-spinner scenario passes either way |
| `connectionMappingWords.ts:34` | `!address` to `false`, or its block emptied | equivalent: a missing or empty address then reaches `new URL`, which throws, and the catch answers the connection's name all the same |
| `ConnectionMapping.ts:46` | `toLowerCase` to `toUpperCase` | equivalent: the key is only compared with other keys made the same way |
| `useConnectionMapping.ts:15`, `RemoveItemTypeDialog.tsx:62` | query key part to `""` or `[]` | the keys still differ by connection (and the readers query is dropped on close, `gcTime: 0`, with one dialog open at a time), so no test can tell; a collision would need another query with the same key |
| `RemoveItemTypeDialog.tsx:43` | list item `key` to `` | React key only; the names still show |
| `settingsAreas.ts:43, 44` | `testId`, `panelTestId` to `""` | pinned by the end-to-end page objects, which this run does not include |
| `settingsAreas.ts:46` | `earlierSlugs` to `["Stryker was here"]` | the tab has no earlier slug; the mutant adds a redirect from a slug nobody links to |

### After the runs

`git status` showed only the new files of this pass after each run; no mutant was left in `src/`, and no `.stryker-tmp-*` folder
remained.

## Runs

- `dotnet test --filter "…ConnectionMappingsControllerTest|…ConnectionMappingAdministrationServiceTest|…MappingVersionTest|…ConnectionMappingStoreTest|…UnitRefusalsTest"`:
  "Passed! - Failed: 0, Passed: 32".
- Stryker.NET first run: "232 total mutants will be tested", "The final mutation score is 83.40 %"; kill round: "248 total mutants
  will be tested" (no-coverage mutants now covered), "The final mutation score is 94.47 %".
- StrykerJS first run: "Ran 76 tests", "Final mutation score of 54.11"; kill round: "Ran 103 tests", "Final mutation score of 90.07",
  "Done in 6 minutes and 31 seconds".
- `pnpm exec vitest run` on the seven new frontend files: all passed, "0 offenders" against the time budget.
- `pnpm exec tsc -p tsconfig.app.json --noEmit`: exit 0. `pnpm biome check` on the new files: no fixes needed after formatting.
- `dotnet build` and the full `dotnet test` and `pnpm test`: not run in this pass (Stryker.NET built the solution, warnings as errors,
  with the new tests in it).
