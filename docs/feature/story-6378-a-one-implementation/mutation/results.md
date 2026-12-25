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
