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
