# Mutation testing — 6841 (a unit on any level, slice S2)

Run 2026-12-14 against `main` @ `cd9891aee` (frozen slice code, range 012116e17..cd9891aee). Gate is 80 % kill rate per stack.

| stack | run | before | after kill round | tested | killed | survived + no coverage | wall clock (after) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend | api | 73.77 % | **78.14 %** | 183 | 143 | 40 | 2 m 20 s |
| Backend | units | 64.71 % | **78.82 %** | 85 | 67 | 18 | 2 m 50 s |
| Backend | workitems | 83.46 % | 83.46 % (not re-run, no test added) | 127 | 106 | 21 | 2 m 50 s |
| **Backend total** | | 74.9 % | **80.0 %** (316 / 395) | 395 | 316 | 79 | |
| Frontend | one run | 74.23 % | **85.05 %** (second incremental round) | 194 | 165 | 29 | 4 m 27 s |

Every backend config passed `check-stryker-config.py` before each run; coverage analysis `perTest`; no acceptance,
integration, host, wire-contract or container class is selected. Frontend: `stryker.6841.frontend.json` with the changed
line ranges, `vitest.stryker.6841.ts` copied to `Lighthouse.Frontend/` for the run; `git status` showed no mutant left after.

The frontend's first kill round (`unitAddress.test.ts`) reached 78.87 %; the second (`DataOverviewTable.states.test.tsx`) 85.05 %.

## Closed by this pass

- `UnitControllerAnyLevelTest` (new, fast): items of an upper unit on level 3 are read from that unit; items of a leaf
  unit from that team; level 0 finds no items even where a team and a unit hold the number; a delete on level 0 is not
  found; a create with no body read is not found; without the structure only level 2 is held (`HeldLevels`).
- `UnitOnAnUpperLevelTest` (new): the leaf level is not upper; only a unit on level 2 is a Portfolio; an upper unit is
  refused on the leaf level, with its message.
- `UpperUnitCreateOnTheStructureTest` (new): an upper unit is not created on the leaf level; it is saved with the
  structure unchanged; a level removed between the check and the save is not found and nothing is committed; a create
  that loses every compare-and-set gives up after exactly three attempts; before the levels are built a unit on level 3
  is not found and not saved.
- `unitAddress.test.ts` (two new `it.each`): `levelOfAddress` takes only a plain number of 1 or more (" 3", "3 ", "0",
  "x" name nothing); `upperLevelOfAddress` never answers the Teams.
- `DataOverviewTable.states.test.tsx` (new): while loading the table shows a spinner and neither rows nor "No Teams
  found", with or without units known from before; after a failure it says "Error loading data. Please try again
  later." and nothing else; once loaded with no units it says "No Teams found." with no spinner or failure; a filter
  matching nothing says so. RED seen: with `!hasError &&` removed from the empty-message condition (line 304), "says it
  could not load, and nothing else, with no units known" failed (1 failed, 5 passed); restored, 6 passed.

## Accepted survivors (backend)

- `UnitLevelColumn.cs` (16 survived): EF builds its model once per process and caches it before Stryker switches a
  mutant on, so the mutants never reach a test. The columns and check constraints are pinned by the relational and
  migration suites, which a mutant run does not select.
- `UpperUnitEndpoints.cs` lines 56, 60, 126-135, 187-224; `RbacGuardAttribute.cs` 57, 105, 121; `PortfolioRepository.cs`
  13-81; `Portfolio.cs` 25, 33, 102: code this slice did not change. The files are mutated whole because Stryker.NET
  ignores line ranges; the slice's lines in them are killed.
- `UnitController.cs` 102 and 107, `UnitsController.cs` 38-39 and 60-61 (the leaf branches of `All`, `Create`, `Save`):
  they need the real endpoint objects; `UnitOnALevelAboveTest` (acceptance, left out of the filter) pins them.
- `StructureRead.cs` 22 (`FirstOrDefault` to `First`): reachable only on a migrated structure with no level right above
  the leaf; pinned by the acceptance tests.
- `ItemHolderStore.cs` 63, `DefaultSizeGuessStore.cs` 68 and 76, `FeatureBlockedEvents.cs` 85: pre-existing lines.

## Accepted survivors (frontend)

- `UnitDetail.tsx` 25 and `UnitCreate.tsx` 23 (`&&` to `||`, condition to `true`): equivalent. `levelOfAddress` answers
  only undefined or a level of 1 or more, and level 1 returns on the line before, so the only value reaching the check
  that is not upper is undefined, for which `isUpperLevel(undefined)` is already false.
- `DataOverviewTable.tsx` (14 left): lines 362 and 366 are the `Fade` and `Alert` styling; 386 the grid's storage key;
  111 the column list's empty start; 298, 304, 360, 378-381 the remaining state conditions, whose loaded and failed
  looks the new states spec pins; the survivors there were not investigated further once the stack passed the gate.
- `OverviewDashboard.tsx` 184 (`deleteType === "portfolio" && deleteLevel !== undefined`): every upper-unit delete sets
  both, so the guard cannot be told apart through the page. 250: the free-tier tooltip copy for Teams.
- `UnitsOfLevelTable.tsx` 74: the free-tier tooltip copy for upper units.
- `UpperUnitUnavailable.tsx` 6: the alert's bottom margin (layout).
- `EditPortfolio.tsx` 195 (the "no upper level in the address" check turned always true): not explained. The edit-page
  specs in the include list should see the unavailable alert replace the form; this may be a `perTest` coverage blur.
  Open item: re-run this file with `coverageAnalysis: "off"` before writing a test.
- `UnitLevel.ts` 18 (`.min(TEAM_LEVEL)` removed): no stored or served level is below 1; the schema guards input the
  backend never sends.

## Not mutated

- One-line `IsPortfolio` to `IsUpper`, `UnitId.Of` or `ForUpperUnit` swaps inside files the slice did not otherwise change:
  `OwnerSettingRefusals.cs`, `LighthouseAppContext.cs` (1214 lines), `UnitDeletedMembershipCleanupHandler.cs`,
  `DemoBlockedHistoryBackfillHandler.cs`, `TeamDeletedForecastRetriggerHandler.cs`,
  `UnitRefreshRequestedForecastInputsInvalidationHandler.cs`, `UnitStore.cs`, `ConnectionMappingAdministrationService.cs`,
  `UnitSettingsService.cs`, `UnitUpdater.cs`, `FetchShapeStore.cs`, `PortfolioDeletedOrphanedFeatureCleanupHandler.cs`,
  `TeamDeletedRefreshLogCleanupHandler.cs`, `RefreshLogService.cs`, `UpperUnitHolding.cs`.
- `Unit.cs`: one expression-bodied `PlaceOn` in 312 lines, killed through `Portfolio.PlaceOnUpperLevel`.
- Nothing to mutate: `FeatureBlockedTransition.cs`, `IUnitLifecycle.cs`, `DefaultSizeGuessConfiguration.cs`,
  `FeatureBlocked.cs`, `IBackdatedBlockedSpells.cs`; `FeatureListOwners.cs`, `FeatureListService.cs`,
  `IFeatureListService.cs` (deletions only).
