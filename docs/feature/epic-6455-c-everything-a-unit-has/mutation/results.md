# Mutation testing — slice S1 (metrics of an upper unit on any level)

Run 2026-12-18 against `main` @ `30e91dddd` (plus the two kill tests below). Gate is 80 % on each stack.

## Backend (Stryker.NET)

Configs: `stryker.S1.backend.json` (first run), `stryker.S1.kill.backend.json` (kill round, narrowed to the two files with S1-owned survivors).
Filter: unit and in-process port test classes by name; `UpperUnitMetricsOnAnyLevelTest` is included (in-process harness, no host). `perTest` coverage. Wall clock 9 m 47 s (first run), 2 m 36 s (kill round).

| view | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- |
| First run, raw, 18 whole files | 62.03 % | 553 | 410 | 143 | (in survived) |
| First run, S1 scope (see below) | 90.6 % | 297 | 269 | 28 | |
| After the kill round, S1 scope | 92.6 % | 297 | 275 | 22 | |

The raw number is buried by two big files whose S1 change is a few lines (Stryker.NET mutates whole files):
`UpperUnitMetricsService.cs` (743 lines, 35 changed; mostly a rename; real change: item sizes read through `ItemSizes` in the
feature-size chart, lines 99-150, 529-531, 548-550) scored 27 %, and `PortfolioMetricsController.cs` (624 lines, one real change at
line 279, the rest the field rename) scored 55 %. Their untouched code is covered by host-based integration suites that the filter leaves out.
S1 scope = all other files whole, plus the S1-changed lines of these two (controller line 280: killed). Files not mutated because S1 only
renamed them: PercentileFamilies, WithinSleFamilies, WithinSleInfoQuery, UpperUnitBlockedHistory, IUpperUnitMetricsService, the Blackout/Demo
handlers, PortfolioReportMetricSeries, DefaultFeatureSize, WorkItemsModule, DemoDataService, Program, UpperUnitUpdater; FlowMetricsModule (DI line).

Per file, first run (killed incl. timeout / killed+survived+no coverage): 4 snapshot models 8/8; StoredUnitKind 13/15; OverTimeHistoryFiller 83/95
(S1 changed 3 lines; survivors are at untouched lines); ItemSizes 6/7; OverTimeFillTarget 8/8; PercentileSnapshotWriter 30/31;
ProcessBehaviorSnapshotWriter 27/27; WithinSleSnapshotWriter 21/24; the four recording handlers 13/13, 15/15, 15/15, 9/10;
UnitItemsRefreshed handler 9/10 (after the kill round 10/10).

### Closed by this pass
- `UpperUnitMetricsServiceTests.GetFeatureSizeProcessBehaviourChart_SizedItemsOnly_InClosedOrderThenById_BaselineAndDisplay`: baseline and display items
  in closed-date order with the id as tie-break, zero-size items left out; killed the 4 ordering and 2 `sizes[f] > 0` baseline survivors (lines 103, 104, 109).
- `UnitItemsRefreshedMetricsInvalidationHandlerTest.HandleAsync_ItemsWithoutAParent_AreNotLookedUpAsParents`: killed the `reference.Length >= 0` survivor (line 49).
Both tests were seen failing against the mutants in the kill-round run, which now reports no survivor on those lines.

### Accepted survivors
- UpperUnitMetricsService 123, 139: message strings of the feature-size chart; wording is not the behaviour.
- UpperUnitMetricsService 531 (`s > 0` to `s >= 0`) survived only in the narrowed kill run, where the class that kills it is not in the filter; the full run killed it.
- ItemSizes 46: `parentIds.Count == 0 ? empty : ChildrenOf(...)`; mutating to always call `ChildrenOf` with an empty list returns the same empty answer; equivalent.
- StoredUnitKind 52 (`ignoreCase: false` to true) and 42 (exception text): the level names are fixed spellings; equivalent / message text. Line 52 is outside the S1 diff.
- OverTimeHistoryFiller (12), WithinSleSnapshotWriter 22/32/62, WithinSleRecordingHandler 44, PercentileSnapshotWriter 112: lines S1 did not change (log texts, channel options, pass time limit, early returns); pre-existing, reported not fixed.
- Controller and service survivors outside the S1 lines: not S1's; covered by host suites the filter leaves out.

## Frontend (StrykerJS)

Configs: `stryker.S1.frontend.json`, `vitest.stryker.S1.ts` (copied to `Lighthouse.Frontend/` for the run, removed afterwards). Scope: the 58 line ranges S1 changed in 17 production files (tests excluded), `perTest` coverage, incremental file `reports/mutation/stryker-incremental-S1.json` (not committed). The five approved oracle files ran as part of the spec set and were not edited.

| view | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| First run | **85.83 %** | 127 | 109 | 17 | 1 | 9 m 35 s |
| After the kill round (incremental) | **94.49 %** | | 120 | 6 | 1 | |

`git status` after the runs: clean apart from the new files of this run and the three test files below.

### Closed by this pass
- `useLevelItemWords.test.tsx`: levels arriving out of order and a level four above the Teams (nearest level below decides `sizedBy`), and the Teams level once the levels are read (`sizedBy` null).
- `CategorySelector.test.tsx`: the portfolio chip is named with the term for the unit's items, no other chip is.
- `TerminologyContext.test.tsx`: `TerminologyOverride` names its own terms, leaves the others to the outer list and follows a change of its terms.

### Accepted survivors
- useLevelItemWords 13 (`>` to `>=` on ordinals: two levels never share an ordinal; equivalent), 24 (`?? []` fallback while the levels are not read; the `find` finds nothing for either value; equivalent), 28 (the fallback object literal is reached only by an unmapped level; nothing renders it differently).
- widgetInfoMetadata 31 (empty string for a help sentence the test does not read in this wording).
- PortfolioMetricsView 41 and 45 (empty object / array literals of a default prop that the view never reads when the data is present).

## S1 re-run after the walkthrough fixes

Backend: N/A. No backend file changed since its run at `98aec1431`.

Frontend (StrykerJS): `git diff 98aec1431 HEAD -- Lighthouse.Frontend/src` changed 9 production files (`ProcessBehaviourChart.tsx`, `useLevelItemWords.ts`, `CountedItems.ts` new, `ItemWords.ts`, `BaseMetricsView.tsx`, `FeatureSizePercentilesWidget.tsx`, `ItemSizeWord.tsx`, `PbcOverTimeWidget.tsx`, `widgetNodes.tsx`). Their ranges in `stryker.S1.frontend.json` now follow the changed lines at HEAD; the other files keep their earlier ranges. `ProcessBehaviourChart*.test.tsx` joined the spec set in `vitest.stryker.S1.ts`. Run with `--incremental` (`perTest`); the five approved oracle files were not edited.

| view | score | tested | killed | survived | no coverage | error | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Incremental, before the kill round | **95.07 %** | 143 | 135 | 6 | 1 | 1 | 4 m 14 s |
| Incremental, after the kill round | **96.48 %** | 143 | 137 | 4 | 1 | 1 | 2 m 55 s |
| Full `--force` run, same code | **96.48 %** | 143 | 137 | 4 | 1 | 1 | 7 m 06 s |

Gate (80 %) met. `git status` after the runs shows only the edits of this commit.

### Closed by this pass
- `ProcessBehaviourChart.test.tsx`: a chart given words for an empty range still shows the service's own reason when the baseline is missing (only an insufficient-data status uses the words).
- `BaseMetricsView.test.tsx`: the info of the size widget tells what the unit's size counts once the page names it (the `sizedBy` wiring into the info owner).

### Accepted survivors
- useLevelItemWords 13 (`>` to `>=` on ordinals; two levels never share one, equivalent), 24 (`?? []` fallback; `find` on either value finds nothing, equivalent), 28 (fallback object literal for an unmapped level, not rendered differently).
- useLevelItemWords 27 (`level === TEAM_LEVEL` to `false`): a test added in this pass (`name the Teams' items as Work Items, not Features, before the levels are read`) fails under this mutation when I applied it by hand, but Stryker still reports the mutant as survived in both the incremental and the `--force` run, and the test is not named in its list. Cause not found; not claimed as killed.
- widgetInfoMetadata 31: empty string for a help sentence no test reads in this wording (unchanged line, as before).
