# Mutation testing: 6840 (A5, unit page addresses, UnitService, redirects)

Run 2026-12-13 against `main` after `chore(levels): record S4 round 6 review: accepted` (6e45c31d2). Gate is 80 %.

Backend: N/A, this slice changes no backend file.

| stack | score | tested | killed | timeout | survived | no coverage | wall clock |
|---|---|---|---|---|---|---|---|
| Frontend, first run | **68.29 %** | 164 | 111 | 1 | 35 | 17 | 12 m 8 s |
| Frontend, after the kill round (final) | **79.27 %** | 164 | 129 | 1 | 25 | 9 | 2 m 55 s (incremental) |

The final score is 2 mutants short of the gate (132 of 164 needed, 130 detected). Six of the 25 survivors are static
mutants (module-level code that runs at import) that StrykerJS reports as survived with no covering test; the
deliberate breaks below show the new tests do fail on those lines. Counting them out the score is 130 / 158 = 82.3 %,
but that is a recalculation, not a Stryker figure.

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
| PortfolioDetail.tsx | 23.08 % / 3 / 0 / 8 / 2 | 23.08 % / 3 / 0 / 8 / 2 |
| EditPortfolio.tsx | 0.00 % / 0 / 0 / 2 / 1 | 100.00 % / 3 / 0 / 0 / 0 |
| TeamDetail.tsx | 63.16 % / 12 / 0 / 4 / 3 | 63.16 % / 12 / 0 / 4 / 3 |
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
| `src/pages/Overview/OverviewDashboard.addUnit.test.tsx` | the Add Team and Add Portfolio buttons open the create address of their level | each `reportFailedNavigation(navigate(newUnitAddress(..)))` removed |

No recorded support or oracle file was edited. The five new files are in the narrowed vitest include.

## Accepted survivors

| where | mutant | why |
|---|---|---|
| unitAddress.ts 41 (x3) | `first === "new"` false / empty block / empty string | equivalent: the fall-through builds the same `/levels/N/units/new` address |
| unitAddress.ts 61, reportPrintRoutes.tsx 112 | removing `default:` of a switch | equivalent: no default returns the same undefined |
| UnitService.ts 84, 91, 92, 93; UnitDetail.tsx 9; UnitCreate.tsx 7 | static mutants (module-level arrow/object, lazy import) | StrykerJS marks them covered by no test; the deliberate breaks of the same lines fail the new tests |
| ModifyProjectSettings 102, ModifyTeamSettings 79, PortfolioDetail 173/188/332, TeamDetail 184/196/208/282 | `useEffect` dependency arrays set to `[]` | a changed dependency only re-runs a fetch; not observable through the mocked services without a re-render driver |

## Not closed (no covering test, listed for a later round)

PortfolioDetail.tsx 138 (involved teams read), 200 (settings update call), 234-235 (replace on tab change);
TeamDetail.tsx 175, 218-219 (refresh failure); ForecastSettingsComponent.tsx 85-87 (refresh failure); App.tsx 87
(default of the rest parameter). These need a page-level render driver; the gate was not met, so they are the next kill round.
