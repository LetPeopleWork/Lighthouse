# Mutation testing — 6841 (a unit on any level, slice S2)

Run 2026-12-14 against `main` @ `cd9891aee` (frozen slice code, range 012116e17..cd9891aee). Gate is 80 % kill rate per stack.

| stack | run | before | after kill round | tested | killed | survived + no coverage | wall clock (after) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend | api | 73.77 % | **78.14 %** | 183 | 143 | 40 | 2 m 20 s |
| Backend | units | 64.71 % | **78.82 %** | 85 | 67 | 18 | 2 m 50 s |
| Backend | workitems | 83.46 % | 83.46 % (not re-run, no test added) | 127 | 106 | 21 | 2 m 50 s |
| **Backend total** | | 74.9 % | **80.0 %** (316 / 395) | 395 | 316 | 79 | |
| Frontend | one run | 74.23 % | **78.87 %** (incremental) | 194 | 153 | 41 | 1 m 54 s |

Every backend config passed `check-stryker-config.py` before each run; coverage analysis `perTest`; no acceptance,
integration, host, wire-contract or container class is selected. Frontend: `stryker.6841.frontend.json` with the changed
line ranges, `vitest.stryker.6841.ts` copied to `Lighthouse.Frontend/` for the run; `git status` showed no mutant left after.

**The frontend stack is below the gate (78.87 %).** Two more kills reach 80 %; see "Open" below.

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

## Open (frontend, below the gate)

- `DataOverviewTable.tsx` 298-386 (26 survived): no test renders the table with `isLoading` or `hasError`. One spec that
  renders it loading, failed and empty would close most of them and lift the stack over 80 %.
- `UnitDetail.tsx` 25 and `UnitCreate.tsx` 23 (`&&` to `||`): an address naming level 1 on the upper-unit pages. The
  covering specs are the slice's oracle files, which this pass may not edit; a new spec is needed.
- `OverviewDashboard.tsx` 184 and 250, `UnitsOfLevelTable.tsx` 74, `UpperUnitUnavailable.tsx` 6, `EditPortfolio.tsx` 195,
  `UnitLevel.ts` 18: copy strings and a delete-dialog condition; not yet triaged.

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
