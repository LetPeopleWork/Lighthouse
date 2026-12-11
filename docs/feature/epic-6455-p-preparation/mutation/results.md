# Mutation testing, feature P (Epic 6455)

Gate: 80 % kill rate on each stack a slice touches. One run per slice, on its frozen code.

## S1, level numbers (#6846)

Run 2026-12-11 on `52ef155c3`.

| Stack | Score | Config |
|---|---|---|
| Backend (Stryker.NET) | **90.38 %** | `stryker.6846.backend.json` |
| Frontend (StrykerJS) | **98.72 %** (93.59 % before the two tests below) | `stryker.6846.frontend.json` |

The backend filter takes in five wire contract tests: the level addresses and answers are proven only there.

**Closed by this pass**

- The word of the level above while the levels load: `ConnectionMappingTab.states.test.tsx`.
- A Portfolio's settings read the types of level 2: `WorkItemTypesComponent.mapping.test.tsx`, now for a Team and a Portfolio.

**Accepted survivors**

- Seven message texts in the two controllers: no test pins the wording.
- `LevelsController.TheAddedLevel`, `FirstOrDefault` to `First`: both throw when no level was added.
- `LevelId.Of`, always Team: not changed by this slice, and covered by tests outside the filter.
- `UpgradeNotesBox`, the React key of a line.


## S2, throughput (#6847)

First run 2026-12-11 on `424226678`: **77.22 %** (`stryker.6847.backend.json`, 148 mutants), under the 80 % gate.
Kill round: `stryker.6847.kill.backend.json`, only the nine files that still had survivors and only the tests that cover them. **85.40 %** on that narrowed set.

| File | First run | Kill round |
|---|---|---|
| `Throughput.cs` | 64.3 % | 57.1 % (see the note below the table) |
| `ProcessBehaviorSnapshotWriter.cs` | 88.5 % | 96.2 % |
| `LeafCapacityStore.cs` | 84.6 % | 92.3 % |
| `ForecastFilterRuleService.cs` | 74.5 % | 84.3 % |
| `ForecastRunPlan.cs` | 84.2 % | 89.5 % |
| `ForecastingAnswersToFlowMetrics.cs` | 0 % | 100 % |
| `RunChartWorkItemDto.cs` | 0 % | 100 % |
| `PortfolioRunChartWorkItemDto.cs` | 33.3 % | 100 % |
| `RunChartDataDto.cs` | 40.0 % | 80.0 % |

The narrowed filter leaves out the tests that kill the `Throughput` mutants on `Total`, `DaysWithThroughput` and `WithoutDays` (lines 21, 23, 41): they show as not covered in the kill round and were killed in the first run, so that figure is lower only because of the filter. Five tests were added after the kill-round run (the `Throughput` two-day row, the plan's missing Feature WIP, `RunChartDataDto.Total`, recording on a day that has a row); they passed in Test-Fast but no mutation run measured them.

**Closed by this pass**

- `Throughput` equality and hash: `ThroughputTest` (day order does not matter, a longer window is another throughput, one day alike is not enough, the count and the ids each reach the hash).
- `ProcessBehaviorSnapshotWriter`: a band flat on only one of average and upper limit still gets a row; the rolling window reads `days - 1`, fixed dates 30; recording again on a day replaces its limits.
- `LeafCapacityStore.ForTeam` without waiting, for a Team that is not stored.
- `ForecastFilterRuleService`: the summary and its plural, an empty day range still counts as applied, everything excluded falls back to the unfiltered sample, no stored rules to edit, `ValidateRuleSet`.
- `ForecastRunPlan`: nobody waits, a row waits for every row of the Feature it waits on, a row without a Feature waits for none, a missing Feature WIP is refused and named.
- `ForecastingAnswersToFlowMetrics`: the forecast service is looked up once.
- The run chart DTOs (moved files): size and owning team, tags and additional fields, age anchored only for an open item, one blocked question per item across days, order within a day.

**Accepted survivors**

- `Throughput` line 68, `Order()` to `OrderDescending()`: both sides of the equality and the hash use the same helper, so any fixed order gives the same answers. Equivalent.
- `ForecastFilterRuleService` line 53, the whitespace check: a blank rule set deserializes to nothing, which returns the same null. Equivalent.
- `ForecastFilterRuleService` line 119, `ReferenceEquals` negated: the comparer is only asked about items whose reference ids hash alike, and the string comparison that follows gives the same answer. Equivalent.
- `ForecastFilterRuleService` line 124 to 126, the null checks of the comparer: `Except` never hands it a null item.
- `ForecastFilterRuleService` line 133, `GetHashCode` emptied: equality still decides, only speed changes.
- `ForecastRunPlan` line 183, the early return when nobody waits: a fast path, the general path gives the same empty arrays.
- `LeafCapacityStore` line 84: the message of a programming error that no input reaches. (`ForecastRunPlan` line 170 is the same kind and is now pinned by a test added after the run.)
- `ForecastThroughput` line 22: covered by tests outside the narrowed filter.
