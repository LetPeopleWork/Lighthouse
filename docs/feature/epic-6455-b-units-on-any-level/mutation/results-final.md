# Mutation testing: final run of feature B (units on any level)

Run 2026-12-15 against `main` @ `505d3c292` (production code unchanged up to `315b1c5c9`, which only adds docs). Scope:
the production files the final refactor and the review fix `3b995dfec` changed after their slice's earlier mutation
run. Gate is 80 % on the backend. Stryker.NET 5.2.0, `perTest`, class-name filter.

| stack | scope | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, changed members only | `LevelUnitCount.UnitsOn`, `UnitReader.UnitCountOn`, the mapping read's level list (line 305 to 309 of `ConnectionMappingAdministrationService`), `TeamRepository.CountOn`, `PortfolioRepository.CountOn` | **100 %** | 7 | 7 | 0 | 0 |
| Backend, all five files, first run | whole files | 64.81 % | 108 | 70 | 2 | 36 |
| Backend, all five files, after the kill rounds | whole files | **85.19 %** | 108 | 92 | 2 | 14 |
| Frontend | not run, see below | | | | | |

"Tested" counts killed, survived and no coverage; compile errors and ignored mutants are left out, as Stryker does.

Configs: `stryker.final.backend.json` (first run, all five files, 3 m 16 s), `stryker.final.mapping.backend.json`
(kill round on `ConnectionMappingAdministrationService.cs`, 3 m 33 s), `stryker.final.repositories.backend.json` (kill
round on the two repositories after the new `UnitReaderTest` rows, 2 m 14 s). Every config passed
`check-stryker-config.py` before its run. The acceptance classes `UnitCountsPerLevelTest` (the oracle of the review fix,
the only test that counts per level through the real reader and repositories), `ConnectionMappingEditTest`,
`CopyMappingTest` and `ConnectionMappingFirstWriteRaceTest` are listed under `allowed-slow-classes`: all four run at the
application-service port on in-process SQLite with no web host, and the last three are the only tests of the mapping
service's edit, copy and race paths. No integration, host or container class is in any filter.

## Backend

| file | run | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| LevelUnitCount.cs | first | 1 | 0 | 0 |
| UnitReader.cs | first | 6 | 1 | 0 |
| ConnectionMappingAdministrationService.cs | first | 48 | 0 | 17 |
| ConnectionMappingAdministrationService.cs | mapping kill round | 64 | 0 | 1 |
| TeamRepository.cs | first | 7 | 1 | 4 |
| TeamRepository.cs | repositories kill round | 10 | 1 | 1 |
| PortfolioRepository.cs | first | 8 | 0 | 15 |
| PortfolioRepository.cs | repositories kill round | 11 | 0 | 12 |

### Closed by this pass

- `ConnectionMappingAdministrationService.cs`: the 16 uncovered mutants of the copy refusal, the copy that is already
  the same and the take-if-unchanged race are killed by the existing port classes `CopyMappingTest` and
  `ConnectionMappingFirstWriteRaceTest`, added to the filter of the kill round. No new test.
- `UnitReaderTest` (new rows): each connection counts its own Teams and its own Portfolios (kills the `_ => true` to
  `false` mutants of both `CountsByConnection`); the units owning fields on a connection are listed by number (kills
  `OrderBy` to `OrderByDescending` and `AsEnumerable` to `Reverse` in both `OwnedFieldsOnConnection`). The killed mutants
  are the deliberate break of each row.

### Accepted survivors

- `UnitReader.cs` line 9: the text of the refusal message when the structure query is missing (already accepted in
  the S5 run); the refusal itself is pinned by `UnitReaderLevelAboveTest`.
- `TeamRepository.cs` line 39, `teamIds.Count == 0` forced false: an empty list then runs a query that answers an empty
  name map, the same names as `UnitNames.None`. Equivalent; the branch only saves a query.
- `ConnectionMappingAdministrationService.cs` line 84 (no coverage): the message of the `InvalidOperationException` for an
  add outcome an add never answers, a programming error.
- `TeamRepository.cs` line 48 and `PortfolioRepository.cs` lines 13, 25, 31, 36 to 42, 78, 84 (no coverage):
  `AllWithoutIncludes`, `AllIds`, `AllWithoutForecasts`, `OneWithoutForecasts`, `Remove` and `PortfoliosWithoutForecasts`.
  Feature B's final pass did not change them; they are in scope only because Stryker.NET mutates whole files, and their
  tests (`TeamRepositoryTest`, `PortfolioRepositoryTest`) start a web host, which the filter leaves out.

### Not mutated

None of the changed backend files is left out.

## Frontend

Not run: the frontend production changes since the earlier runs are renames and the relocation of two place
constants, with no logic change. Files: `App.tsx`, `components/Common/DataOverviewTable/DataOverviewTable.tsx`,
`components/Common/DataOverviewTable/DeliveriesChips.tsx`, `components/Common/OnboardingStepper/OnboardingStepper.tsx`,
`hooks/useMetricsData.ts`, `hooks/useUnitLists.ts`, `models/Levels/Level.ts`, `models/Mapping/UnitLevel.ts`,
`models/Portfolio/Portfolio.ts`, `models/Units/unitAddress.ts`, `models/UsageData/UsageData.ts`,
`pages/Overview/OverviewDashboard.tsx`, `pages/Portfolios/Detail/PortfolioForecastView.tsx`,
`pages/Portfolios/Detail/PortfolioMetricsView.tsx`, `pages/Portfolios/Detail/UpperUnitDetail.tsx`,
`pages/Settings/Organization/AddLevelOnTopButton.tsx` (was `AddLevelAboveButton.tsx`),
`pages/Settings/Organization/LevelsBox.tsx`, `pages/Settings/Organization/RemoveLevelButton.tsx`,
`pages/Settings/Organization/useTopLevelChanges.ts` (was `useLevelAboveChanges.ts`),
`pages/Teams/Detail/TeamFeatureList.tsx`, `pages/Units/Detail/ItemsHeldElsewhereNote.tsx` and
`pages/Units/Detail/UpperUnitFeatureList.tsx` (moved from `pages/Portfolios/Detail/`), `services/Api/LevelService.ts`,
`services/Api/PortfolioService.ts`, `services/UsageData/usageDataFeaturesHeld.ts`,
`services/UsageData/usageDataRouteKeys.ts`, all under `Lighthouse.Frontend/src/` (diff `b083526c9..HEAD`).
