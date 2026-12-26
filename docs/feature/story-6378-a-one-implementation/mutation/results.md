# Mutation testing: Story 6378, part A

Backend only; no frontend file changes in part A. One run per slice, on its frozen code. Gate: 80 % kill rate on new code, and no
surviving or uncovered mutant added in moved code.

## A1: cache by level and id

Run 2026-12-24 at `26c9ed926`, config `stryker.6378-a1.backend.json`, 2 min 27 s.

| File | Tested | Killed | Survived | Compile error |
|---|---|---|---|---|
| `MetricsCache.cs` | 8 | 2 | 6 | 3 |
| `MetricsCacheKey.cs` | 2 | 2 | 0 | 0 |
| `UnitMetricsCaches.cs` | 2 | 2 | 0 | 0 |
| **All** | **12** | **6 (50 %)** | **6** | **3** |

**Accepted survivors, all six:** the statement and the text of the three debug log lines in `MetricsCache` (lines 15, 19 and 30). No user
or caller sees them, and a test on log wording would only repeat the code. Without them the score is 6 of 6.

**Never tested, three compile errors:** the bodies of `GetOrCalculate` and of its cache hit, and the negated hit check. `UnitMetricsCachesTest`
covers what they stand for: it fails when nothing is remembered and when a remembered answer is not returned.

**Not mutated:** `BaseMetricsService`, `TeamMetricsService` and `UpperUnitMetricsService` only got other constructor parameters and other
names at the call to the cache. Their rules move in A2 to A5 and are mutated there.

## A2: the time in state and named Cycle Time calculators

Run 2026-12-24 at `674bfdbff`, config `stryker.6378-a2.backend.json`, 5 min 28 s. The first run, before the kill round, gave 92.57 %
(11 survivors, 2 uncovered).

| File | Counted | Killed | Survived | No coverage | Compile error |
|---|---|---|---|---|---|
| `AgeInStateCalculator.cs` | 25 | 24 | 0 | 1 | 3 |
| `CumulativeStateTimeCalculator.cs` | 73 | 73 | 0 | 0 | 7 |
| `NamedCycleTimeCalculator.cs` | 54 | 52 | 2 | 0 | 1 |
| `StateHistory.cs` | 23 | 23 | 0 | 0 | 0 |
| **All** | **175** | **172 (98.29 %)** | **2** | **1** | **11** |

**Accepted, all three, because nothing outside can see the change:**

- `NamedCycleTimeCalculator` line 21, `end <= start` to `end < start`: with start and end at the same place the list of states between
  them is empty either way.
- `NamedCycleTimeCalculator` line 84, the early return removed: without a start moment no entry can cross the later end, so the answer
  is still "no value".
- `AgeInStateCalculator` line 62, a block no test reaches: items without a started date are left out before the method is called.

**Compile errors** were never tested. They are type errors such as a sum of two dates or a missing `out` value.

**What the slice's slow tests lost on the way.** An independent comparison of the 122 old test methods with their replacements found
checks that had gone missing, among them the exact mean per state (the first mutation run found the same). They are back; the
comparison read about 40 old methods in full and the rest by their assertions only.

## A3: counts, comparisons and charts

Run 2026-12-25 on the frozen code of A3, config `stryker.6378-a3.backend.json`, fast test classes only. The first run, before the kill
round, gave 91.89 % (11 survivors, 7 uncovered); the trend of the Predictability Score had no fast test at all.

| File | Counted | Killed | Survived | No coverage | Compile error |
|---|---|---|---|---|---|
| `CycleTimeSamples.cs` | 19 | 19 | 0 | 0 | 0 |
| `DailyCounts.cs` | 62 | 61 | 0 | 1 | 3 |
| `EstimationCharts.cs` | 31 | 29 | 2 | 0 | 0 |
| `ProcessBehaviourCharts.cs` | 32 | 32 | 0 | 0 | 0 |
| `PeriodComparison.cs` | 75 | 73 | 2 | 0 | 0 |
| `StandardPercentiles.cs` | 3 | 3 | 0 | 0 | 0 |
| **All** | **222** | **217 (97.75 %)** | **4** | **1** | **3** |

**Accepted, all five, because nothing outside can see the change:**

- `DailyCounts` line 133, a block no test reaches: only items with a start or created date count as in progress.
- `EstimationCharts` lines 33 and 111, the early return for no items: the code after it builds the same answer.
- `PeriodComparison` line 97, `>` to `>=`: equal values are already "flat" one line before.
- `PeriodComparison` line 171, `FirstOrDefault` to `First`: every percentile list that is not empty holds the 50th.

**The slow tests of A3** (27 rows, 2 classes) moved to the service port; two wire tests stay, one per route. The host compared every old
check with the new ones and found none missing.

## A4: items, throughput and the refresh reaction

Run 2026-12-25 on the frozen code of A4, config `stryker.6378-a4.backend.json`, fast test classes only. `PeriodComparison.cs` and
`PeriodScore.cs` are in it again because of `f29fc2770` (no Predictability Score trend for a period with nothing closed).

| File | Counted | Killed | Survived | No coverage | Compile error |
|---|---|---|---|---|---|
| `ItemSizes.cs` | 13 | 12 | 1 | 0 | 0 |
| `LeafUnitItems.cs` | 3 | 2 | 1 | 0 | 7 |
| `LeafUnitRefreshedMetricsUpdateHandler.cs` | 5 | 5 | 0 | 0 | 0 |
| `UnitItems.cs` | 1 | 0 | 0 | 1 | 2 |
| `UnitThroughput.cs` | 13 | 9 | 4 | 0 | 2 |
| `UpperUnitItems.cs` | 4 | 4 | 0 | 0 | 2 |
| `PeriodComparison.cs` | 83 | 81 | 2 | 0 | 0 |
| **All** | **122** | **113 (92.62 %)** | **8** | **1** | **13** |

**The uncovered one** is the text that refuses a unit of an unknown kind (`UnitItems` line 34). `UnitItemsOfAnUnknownLevelTest` covers it
now; Stryker did not run again for this one line.

**Accepted, all eight, because no answer changes:**

- `ItemSizes` line 60, the shortcut for no parents: asking for the children of nobody gives nothing too.
- `LeafUnitItems` line 45, `item.Team ?? leafUnit` to `leafUnit`: the items asked for are the items of that unit.
- `UnitThroughput` line 22, twice: a debug log line.
- `UnitThroughput` lines 30 and 48, the shortcut for `SkipFilter`: the filter leaves every item in when it is told to skip.
- `PeriodComparison` line 122, `>` to `>=`: equal values are already "flat" one line before.
- `PeriodComparison` line 197, `FirstOrDefault` to `First`: every percentile list that is not empty holds the 50th.

**Compile errors: Stryker never tried these places, so the host broke them by hand** and ran the fast classes:

| Broken by hand | Tests that fail |
|---|---|
| `LeafUnitItems`: the category of a past day stays today's | `GetWipSnapshotForTeam_ItemMovedOnSinceEndDate_ReportsStateItHadOnEndDate` |
| `LeafUnitItems`: the moment of the state entry stays today's | `GetWipSnapshotForTeam_SeveralTransitionsBeforeEndDate_ReportsTheLastOne` |
| `UnitThroughput`: a leaf unit's blackout days are not left out | two tests of `UnitItemsTest`, the `GetBlackoutAwareThroughputForTeam_*` and `GetCurrentThroughputForTeam_*` tests |
| `UpperUnitItems`: the state changes are lost | `Every_item_carries_what_the_metrics_read_and_its_own_state_changes(Upper)` and five tests of the upper unit service |

20 of 302 failed. The other compile errors are the opposite direction of the same conditions, or cannot be compiled at all.

**The slow test class of A4** (`ForecastFilterThroughputChartIntegrationTest`, 12 rows, 28 checks) moved to the service port and to the
classes that decide; none of its checks starts a host now. The host compared every old check with the new ones and found none missing.

## A5: every metric in one place

Run 2026-12-26 on `c00e60843`, config `stryker.6378-a5.backend.json`, fast test classes only, 4 min 46 s. Counted are the lines A5 changed
since `804bd6333`. Over the whole files the score is 62.98 % (165 of 262): the two services per level still hold code A5 did not touch
(item sizes, risk, work on Features, log lines), whose test classes are mostly not in this filter. Part B moves that code and measures it.

| File | Counted | Killed | Survived | No coverage | Compile error |
|---|---|---|---|---|---|
| `UnitMetrics.cs` | 71 | 59 | 12 | 0 | 6 |
| `DailyCounts.cs` | 7 | 7 | 0 | 0 | 2 |
| `UpperUnitMetricsService.cs` | 4 | 2 | 2 | 0 | 0 |
| `TeamMetricsService.cs` | 1 | 1 | 0 | 0 | 0 |
| **All** | **83** | **69 (83.13 %)** | **14** | **0** | **8** |

The changed lines of `UnitItems`, `LeafUnitItems` and `UpperUnitItems` got no mutant.

**Real gaps, closed by `CycleTimeAnswersFollowTheQuestionTest`** (not run through Stryker again; the same breaks made by hand fail all
6 cases):

- `UpperUnitMetricsService` lines 161 and 167: the dates in the cache key of the Cycle Time list, which A5 made an upper unit remember.
- `UnitMetrics` line 117, twice: definition 0 means no definition.

**Proven by fast tests outside this filter:** line 30 (a chosen outlier rule: `CycleTimeOutliersAtTheEdgeOfTheirLimitsTest`), line 155 (a
definition that does not exist: `NamedMeasureByLevelTest`), line 183 (no wait states: `StateTimeByLevelTest`).

**Accepted, because no answer changes:** line 98 and 106, `> 0` to `>= 0` (an item in progress or finished counts at least one day); line
154, twice (no definition has the number 0 or none); line 157 (the same text in every such key); line 203, twice (a debug log line).

**Compile errors:** the choice between a named and the default Cycle Time (line 122) and between a leaf and an upper unit's throughput
(line 266) cannot be mutated. The rows of `UnitMetricsTest` ask for both of the first, and its blackout and filter test for both of the
second. The rest are operators that do not exist for the types, or a pattern variable used without its value.

**The slow test classes of A5** (4 classes, 27 tests) moved off the web host; none stays.
