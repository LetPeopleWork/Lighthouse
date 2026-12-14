# Mutation testing — 6851 (adding a level anywhere, slice S1)

Run 2026-12-14 against `main` @ `29e10155f` (first runs) and `fe33a21bf` (kill round, frontend after-run on the
working tree with `UsageData.test.ts` added). Gate is 80 % kill rate on both stacks.

| stack | run | before | after kill round | tested after | killed | survived | no coverage | wall clock (after) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | structure | 55.75 % | **98.28 %** | 173 | 171 | 1 | 1 | 2 m 32 s |
| Backend (Stryker.NET) | cleanup | 72.82 % | **86.41 %** | 103 | 89 | 9 | 5 | 2 m 56 s |
| Backend (Stryker.NET) | api | 66.89 % | **83.44 %** | 151 | 126 | 13 | 12 | 2 m 11 s |
| Backend, all three | | 63.8 % | **90.4 %** | 427 | 386 | 23 | 18 | |
| Frontend (StrykerJS) | | 79.69 % | **83.59 %** | 128 | 107 | 20 | 1 | 32 s (incremental) |

"Tested" counts killed, survived and no coverage; compile errors and ignored mutants are left out, as Stryker does.
The structure "after" is its second kill-round run; its first kill-round run scored 97.13 % before two more rows
(an only-leaf structure's words, two absent positions compared) killed `TerminologyWords.Of` line 69 and
`LevelPosition` line 60.

Configs: `stryker.6851.structure.backend.json`, `stryker.6851.cleanup.backend.json`, `stryker.6851.api.backend.json`,
`stryker.6851.frontend.json`, `vitest.stryker.6851.ts` (copied to `Lighthouse.Frontend/` for the run). Every backend
config passed `check-stryker-config.py` before each run; coverage analysis `perTest`; no acceptance, integration,
host or container suite is selected. The frontend "before" run was made with `UsageData.test.ts` held aside, the
"after" run incrementally with it in place.

## Backend

| file | run | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| OrganisationStructure.cs | structure | 72 | 0 | 0 |
| LevelPosition.cs | structure | 29 | 0 | 0 |
| LevelAllowance.cs | structure | 2 | 1 | 0 |
| Level.cs | structure | 2 | 0 | 0 |
| LevelAddBack.cs | structure | 9 | 0 | 0 |
| LevelAdministrationService.cs | structure | 19 | 0 | 1 |
| LevelTerminologyRows.cs | structure | 3 | 0 | 0 |
| TerminologyWords.cs | structure | 35 | 1 | 0 |
| LevelIntroducedUpperItemForecastCleanupHandler.cs | cleanup | 2 | 0 | 0 |
| LevelIntroducedUpperItemWorkCleanupHandler.cs | cleanup | 4 | 0 | 0 |
| RemainingWorkRefresh.cs | cleanup | 66 | 0 | 0 |
| ItemForecastStore.cs | cleanup | 17 | 9 | 5 |
| LevelsController.cs | api | 64 | 2 | 0 |
| LevelAddRequest.cs | api | 8 | 0 | 0 |
| UsageDataController.cs | api | 10 | 0 | 11 |
| UsageDataEventShapes.cs | api | 16 | 0 | 0 |
| PostHogUsageDataPublisher.cs | api | 28 | 11 | 1 |

### Closed by this pass

- `OrganisationStructureAddAnywhereTest`: an add above the leaf level moves every level above up one place and
  sits right above the leaf; an add above the top moves nothing; the new id is the highest held plus one; not
  found, blank names and a third level without Premium leave the levels as they were; a second level without
  Premium is still added; no allowance is a programming error; an only-leaf structure has no level right above.
- `LevelPositionTest`: the refusal of a place below the leaf, leaf and right-above places, `IsAbove`, ordering,
  the four operators, absent positions, `ToString`.
- `LevelAddAnywhereServiceTest`: a third level is saved and announced with the level right above the leaf; a
  second level writes its Terminology rows; no Premium and no licence refuse; a lost save announces nothing;
  blank names, an unknown level and unbuilt levels save nothing; a rename and the add-back write the rows; a
  lost add-back says so.
- `TerminologyWordsTest` (new rows): which levels have rows, the seeded words of the add-back, the words of an
  only-leaf structure.
- `LevelIntroducedUpperItemWorkCleanupHandlerTest`, `LevelIntroducedUpperItemForecastCleanupHandlerTest`: items of
  upper units pushed off the place right above the leaf lose their work and completion rows (each item once);
  items still on that place keep them; a null event is refused.
- `RemainingWorkRefreshOffTheSecondPlaceTest`: an upper unit pushed off the second place is left with no work and
  saved without the pass; on the second place, with its level not listed, and before the levels are built, the
  pass runs.
- `ForecastConfirmationRepositoryRelationalTest` (new rows): dropping the completion rows of one Feature leaves
  every other row; dropping for no Feature deletes nothing.
- `LevelsControllerAddAnywhereTest` (review finding F1 and the named add): with three levels, `DELETE` of the
  middle level id answers 404 `level-not-found` and never calls `RemoveLevelAbove`; the levels read in place
  order; a named add answers the added level; the refusal texts of a named add; names left out reach the add as
  empty names; outcomes an add, a removal or a rename never has are programming errors.

### Accepted survivors

- `LevelAllowance.cs` line 14, block removal of the private constructor body: the two allowances are static
  properties built once when the type loads, before Stryker switches the mutant on, so the mutant never reaches a
  test. `OrganisationStructureAddAnywhereTest.Without_Premium_a_third_level_is_refused_and_nothing_changes` fails
  when the limit is not stored.
- `TerminologyWords.cs` line 68, `Single` to `SingleOrDefault` for the leaf level: a structure always holds the
  leaf level (its constructor refuses one without it), so both answer the same. Pre-existing line.
- `LevelAdministrationService.cs` line 103, no coverage, the message of a throw no add can reach: an added level
  always leaves a level right above the leaf.
- `LevelsController.cs` lines 64 and 117, `Single` to `SingleOrDefault` for the leaf level: the levels read always
  hold exactly one leaf level, so both answer the same.
- `ItemForecastStore.cs` line 45, the early `return` for no items: without it the delete runs over an empty id list
  and deletes nothing, the same outcome. The other 13 survivors and no-coverage mutants of the file (lines 17, 32,
  36, 56, 82, 108, 114, 120, 131, 133) are in code this slice did not change; the file is mutated whole because
  Stryker.NET ignores line ranges.
- `UsageDataController.cs` (11 no coverage: lines 52, 88, 90, 116, 118, the consent token routes) and
  `PostHogUsageDataPublisher.cs` (11 survived, 1 no coverage: lines 174, 192, 216, 226, 306, 313-315, key choice,
  GeoIP flag and service registration): all in code this slice did not change. The slice's lines in these files
  (the level-place check and its pass-through to the message) are killed.

### Not mutated

- DTOs, records and enums with no logic: `UsageDataEventBatchDto.cs`, `UsageDataEventName.cs`,
  `UsageDataLevelPlace.cs`, `IItemForecastStore.cs`, `ILevelAdministration.cs`, `LevelWriteOutcome.cs`,
  `LevelAddOutcome.cs`, `LevelIntroduced.cs`, `LevelView.cs` (one expression-bodied position property, covered
  through `LevelPosition.At`), `UsageDataEventReported.cs`; and `Program.cs`.
- `Feature.cs` (one expression-bodied `DropWorkOfEveryLeafUnit` in a 227-line file; both clean-up tests and the
  refresh test fail when it does not clear the work), `ConnectionMappingAdministrationService.cs` (318 lines) and
  `OrganisationStructureQuery.cs`: their change only removed an `OrderBy`, which leaves nothing to mutate.

### Review finding F5

The public `[NonAction] AddLevel(CancellationToken)` overload in `LevelsController` was called only by three rows of
`LevelsControllerLevelAboveTest`. It is removed; those rows call the route's action with `request: null`, as a
bodiless `POST` does.

## Frontend

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| LevelNamesDialog.tsx | 43 | 3 | 0 |
| LevelsBox.tsx (changed lines) | 23 | 10 | 1 |
| RenameLevelDialog.tsx (changed lines) | 2 | 0 | 0 |
| useLevelAboveChanges.ts (changed lines) | 13 | 3 | 0 |
| levelsSentence.ts (changed lines) | 3 | 1 | 0 |
| UsageData.ts (changed lines) | 13 | 0 | 0 |
| LevelService.ts (changed lines) | 10 | 3 | 0 |

### Closed by this pass

- `UsageData.test.ts` (review finding F4): `usageDataLevelPlaceOf` answers Second, Third, Fourth and FifthOrHigher
  for ordinals 2 to 5 and 9, and refuses ordinals 1, 0 and 2.5 with its `RangeError`. It killed the five
  survivors and no-coverage mutants of `UsageData.ts`. The four-row `it.each` in `LevelsBox.addLevel.test.tsx` was
  left as it is: that file is the slice's oracle, which this pass may not edit.

### Accepted survivors

- `LevelsBox.tsx` lines 40, 41, 45: the "three levels" and "four levels" sentences and the fallback for more.
  No test renders three or more levels and reads the count sentence; the sentence is copy, and a test for it
  would render the box for a string. Low value; left for the slice that next touches the box.
- `LevelsBox.tsx` line 56: a refusal without its own message shows the general could-not-save line; the tests
  cover an `ApiError` with a message and a plain failure, not an `ApiError` with an empty message.
- `LevelsBox.tsx` lines 96 and 285: the add button's accessible name and the dialog title. The oracle finds the
  button by its row, not its name.
- `LevelsBox.tsx` lines 120 and 148: the remove button shows only on the top, non-leaf row. The oracle's
  removal rows use two levels, where the top row is the only one that is not the leaf, so the three conditions
  cannot be told apart.
- `LevelNamesDialog.tsx` lines 56, 71, 85: clearing a previous failure on retry, the stack padding (layout), and
  `failure &&` versus `failure ||` (an empty failure renders an empty alert either way unless set).
- `useLevelAboveChanges.ts` lines 58, 102, 104: the add-back versus named-add branch when nothing is being
  removed, and the two follow-ups after a change (refetching terminology, telling the unit lists); no test
  observes those follow-ups.
- `levelsSentence.ts` line 11: the sentence template. `levelsSentence.test.ts` asserts the whole sentence and
  fails when it changes, so this reads as a `perTest` coverage blur of the vitest runner, not a missing test.
- `LevelService.ts` line 53: the add-back is posted without a body when either `below` or `names` is missing. Only
  "both given" and "both missing" are tested; one given without the other is a caller error the types already
  rule out.
