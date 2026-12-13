# Mutation testing: 6840 (A5, unit page addresses, UnitService, redirects)

Run 2026-12-13 against `main` after `chore(levels): record S4 round 6 review: accepted` (6e45c31d2). Gate is 80 %.

Backend: N/A, this slice changes no backend file.

| stack | score | tested | killed | timeout | survived | no coverage | wall clock |
|---|---|---|---|---|---|---|---|
| Frontend, first run | **68.29 %** | 164 | 111 | 1 | 35 | 17 | 12 m 8 s |
| Frontend, after the kill round (final) | **82.93 %** | 164 | 135 | 1 | 21 | 7 | 2 m 55 s and 4 m 49 s (incremental reruns) |

The gate is met on Stryker's own figure: 136 of 164 detected (132 needed). The six static survivors below are still
reported as survived although deliberate breaks of the same lines fail the new tests.

Configs: `stryker.6840.frontend.json`, `vitest.stryker.6840.ts` (copied to `Lighthouse.Frontend/` for the run; gitignored there).
`mutate`: the changed line ranges of every edited production file, whole files for `unitAddress.ts`, `UnitService.ts`,
`UnitDetail.tsx`, `UnitCreate.tsx`. perTest coverage, incremental file `reports/mutation/stryker-incremental-6840.json`, inPlace,
type checks on. `git status` was clean after each run.

## Per file

| file | first run: score / killed / timeout / survived / no cov | final: score / killed / timeout / survived / no cov |
|---|---|---|
| DataOverviewTable.tsx | 100.00 % / 1 / 0 / 0 / 0 | 100.00 % / 1 / 0 / 0 / 0 |
| DeliveriesChips.tsx | 100.00 % / 1 / 0 / 0 / 0 | 100.00 % / 1 / 0 / 0 / 0 |
| RowActionsCell.tsx | 100.00 % / 4 / 0 / 0 / 0 | 100.00 % / 4 / 0 / 0 / 0 |
| OnboardingStepper.tsx | 100.00 % / 2 / 0 / 0 / 0 | 100.00 % / 2 / 0 / 0 / 0 |
| ModifyProjectSettings.tsx | 0.00 % / 0 / 0 / 1 / 0 | 0.00 % / 0 / 0 / 1 / 0 |
| ModifyTeamSettings.tsx | 0.00 % / 0 / 0 / 1 / 0 | 0.00 % / 0 / 0 / 1 / 0 |
| unitAddress.ts | 90.00 % / 53 / 1 / 5 / 1 | 93.33 % / 55 / 1 / 4 / 0 |
| reportPrintRoutes.tsx | 75.00 % / 3 / 0 / 1 / 0 | 75.00 % / 3 / 0 / 1 / 0 |
| OverviewDashboard.tsx | 0.00 % / 0 / 0 / 0 / 2 | 100.00 % / 2 / 0 / 0 / 0 |
| PortfolioDetail.tsx | 23.08 % / 3 / 0 / 8 / 2 | 53.85 % / 7 / 0 / 4 / 2 |
| EditPortfolio.tsx | 0.00 % / 0 / 0 / 2 / 1 | 100.00 % / 3 / 0 / 0 / 0 |
| TeamDetail.tsx | 63.16 % / 12 / 0 / 4 / 3 | 73.68 % / 14 / 0 / 4 / 1 |
| EditTeam.tsx | 0.00 % / 0 / 0 / 3 / 2 | 100.00 % / 5 / 0 / 0 / 0 |
| ForecastSettingsComponent.tsx | 0.00 % / 0 / 0 / 0 / 3 | 0.00 % / 0 / 0 / 0 / 3 |
| UnitDetail.tsx | 66.67 % / 4 / 0 / 1 / 1 | 83.33 % / 5 / 0 / 1 / 0 |
| UnitCreate.tsx | 50.00 % / 3 / 0 / 2 / 1 | 83.33 % / 5 / 0 / 1 / 0 |
| UnitService.ts | 76.67 % / 23 / 0 / 7 / 0 | 86.67 % / 26 / 0 / 4 / 0 |
| App.tsx | 66.67 % / 2 / 0 / 0 / 1 | 66.67 % / 2 / 0 / 0 / 1 |

## Closed by the kill round (tests added, each seen red on a deliberate break)

| test file (new) | pins | break that made it fail |
|---|---|---|
| `src/models/Units/unitAddress.edit.test.ts` | an old `edit` link with no unit stays `/levels/1/units/edit` | dropped `second !== undefined` |
| `src/services/Api/UnitService.levels.test.ts` | leaf vs upper unit read by level; non-404 failures reach the caller; upper-unit settings get base values | `&& error.code === 404` dropped; `withBaseValues` replaced |
| `src/pages/Units/UnitPages.test.tsx` | UnitDetail and UnitCreate show the page of their level, and send an unknown level to the overview | `<EditPortfolio />` replaced; `Navigate` replaced by null |
| `src/pages/Units/Edit/UnitSaveAddresses.test.tsx` | where leaf and upper units go after save (wizard to metrics, copy to settings, edit to the unit page); failed first read of a new leaf unit logs and still navigates | each address string, the navigate call, and the console.error removed in turn |
| `src/pages/Teams/Detail/TeamDetail.refreshFailure.test.tsx` | a refused data update of a leaf unit is logged and asked at its level address | console.error removed |
| `src/pages/Portfolios/Detail/PortfolioDetail.involvedTeams.test.tsx` | the settings of every involved leaf unit are read from the Teams level; a tab change replaces the history entry | `?? []` replaced by `[]`; `{ replace: true }` replaced by `{}` |
| `src/pages/Overview/OverviewDashboard.addUnit.test.tsx` | the Add Team and Add Portfolio buttons open the create address of their level | each `reportFailedNavigation(navigate(newUnitAddress(..)))` removed |

No recorded support or oracle file was edited. The five new files are in the narrowed vitest include.

## Accepted survivors

| where | mutant | why |
|---|---|---|
| unitAddress.ts 41 (x3) | `first === "new"` false / empty block / empty string | equivalent: the fall-through builds the same `/levels/N/units/new` address |
| unitAddress.ts 61, reportPrintRoutes.tsx 112 | removing `default:` of a switch | equivalent: no default returns the same undefined |
| UnitService.ts 84, 91, 92, 93; UnitDetail.tsx 9; UnitCreate.tsx 7 | static mutants (module-level arrow/object, lazy import) | StrykerJS marks them covered by no test; the deliberate breaks of the same lines fail the new tests |
| ModifyProjectSettings 102, ModifyTeamSettings 79, PortfolioDetail 173/188/332, TeamDetail 184/196/208/282 | `useEffect` dependency arrays set to `[]` | a changed dependency only re-runs a fetch; not observable through the mocked services without a re-render driver |

## Not closed (listed for a later round)

PortfolioDetail.tsx 138 (optional chaining and empty-array fallbacks, equivalent when the unit is present), 200 (settings update
call); TeamDetail.tsx 175 (settings update call); ForecastSettingsComponent.tsx 85-87 (refresh failure of the forecast filter);
App.tsx 87 (default of the rest parameter). They need a settings-edit or forecast-filter driver; the gate is met without them.

## Final run over the frontend fixes made after the S4 run (6840b)

Run 2026-12-13 against `main` @ `276d1fb04`. Scope: only the lines changed after `b353f8af2` in `useUnitLists.ts`,
`PortfolioDetail.tsx`, `PortfolioMetricsView.tsx`, `EditPortfolio.tsx`, `TeamForecastView.tsx`, `TeamMetricsView.tsx`,
`EditTeam.tsx` and `UnitService.ts` (line ranges in `stryker.6840b.frontend.json`, perTest, narrowed config
`vitest.stryker.6840b.ts`). The backend has no change after the S3 run, so no backend run: N/A.

| stack | score | tested | killed | survived | wall clock |
| --- | --- | --- | --- | --- | --- |
| Frontend first run | 46.88 % | 32 | 15 | 11 + 6 no coverage | 2 m 32 s |
| Frontend after one kill round | **84.38 %** | 32 | 27 | 5 | 2 m 54 s |

Kill round (new test files only):

| test file (new) | pins |
| --- | --- |
| `src/services/Api/UnitService.lists.test.ts` | the Teams level list drops an element that is no leaf unit; an upper level list keeps every element as an upper unit |
| `src/hooks/useUnitLists.rerender.test.tsx` | the shared upper-unit list asks the unit service it has when it asks |
| `src/pages/Teams/Detail/TeamForecastView.unitSettings.test.tsx` | the forecast view reads the settings of its leaf unit, nothing for a unit without an id, and again for the next unit |

Accepted survivors (5): `useUnitLists.ts` leaf-unit ask dependency array, and the `[unitService]` dependency arrays
of the two metrics views (the service of a page does not change while it is mounted, so no user-visible behaviour
differs; a rerender test did not kill the first); `TeamForecastView.tsx` two optional chainings on `team`, typed
non-null, so unreachable through the public props.

`git status` after the run: only the new tests and configs, no stray mutants in `src/`.
