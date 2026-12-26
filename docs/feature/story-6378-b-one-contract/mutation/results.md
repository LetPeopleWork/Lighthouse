# Mutation testing: Story 6378, part B

Backend only; no frontend file changes in part B. One run per slice, on its frozen code. Gate: 80 % kill rate on the lines a slice changed.

## B1: sizes and the answers only a leaf unit has

Run 2026-12-26 at `a0a68ec6a`, config `stryker.6378-b1.backend.json`, fast test classes only, 2 min 52 s. Counted are the lines B1 changed
since `c2a81e932`; over the whole files the score is 96.63 %.

| File | Killed | Survived | Compile error |
|---|---|---|---|
| `UnitSizeMetrics.cs` | 30 | 0 | 1 |
| `WorkOnFeatures.cs` | 16 | 0 | 1 |
| `SleRisk.cs` | 7 | 1 | 0 |
| `LeafUnitItems.cs` | 6 | 0 | 0 |
| `UpperUnitItems.cs` | 6 | 0 | 2 |
| `LeafUnitThroughputMetrics.cs` | 5 | 0 | 0 |
| `LeafUnitCreatedItems.cs` | 2 | 1 | 1 |
| **All** | **72 (97.3 %)** | **2** | **5** |

`ThroughputViewQuery` got no mutant on its changed lines.

**The first run** (`4b9094209`, 3 min 47 s) gave 65 of 104 (62.5 %). 34 of its 39 survivors changed the text of a log call or removed one. No
answer depends on them, so the config leaves log calls out now (`ignore-methods`). Three survivors were real gaps, each closed by a test
that kills it: the moment each point of the size process behaviour chart stands at, the text of that chart when nothing closed had a size
(`UnitSizeMetricsProcessBehaviourTest`), and a Feature shared with another leaf unit (`WorkOnFeaturesSharedBetweenUnitsTest`).

**Accepted survivors:**

- `LeafUnitCreatedItems` line 23: the separator between item types in the cache key. It only matters when two lists of types read the same
  without it, such as `Story` and `Bug` next to one type named `StoryBug`.
- `SleRisk` line 53, `> 0` to `>= 0`: an item in progress on a day has an age of at least 1, so none reaches the filter with 0.

**Compile errors:** a choice between a pattern variable and an empty list, and methods the types do not have.

**The slow test classes of B1** (3 classes, 62 tests, and 2 tests of their shared set-up) moved off the web host; none stays. The host
compared every old check with what proves it now and found none missing. That a route does not exist or takes no dates is held by the
committed OpenAPI document.

**Answers:** `metrics-answers-compare d5b62805f cac3a03e7` is identical, 366 responses and 3 snapshot tables.

## B2: what a unit records over time is listed once

Run 2026-12-26 at `ff6eefb3a`, config `stryker.6378-b2.backend.json`, fast test classes only, 4 min 38 s. Whole files: 91.43 %. On the lines B2
changed: 19 of 21 caught (90.5 %).

- The two that were left are the order of the blocked items in `DemoBlockedHistoryBackfillHandler`, on both levels. The new test
  `A_refresh_of_a_demo_unit_makes_up_when_its_items_were_blocked_and_how_many_were_each_day` fails for both when the order is reversed by hand.
  Stryker was not run again for them.
- Six mutants on the changed lines did not compile (`unit is Team` and `unit is Portfolio` turned round, and blocks removed), so Stryker says nothing
  about them. The choice of the level is pinned by exact values in `PercentileFamiliesTest`: the families, the lookback and the items of each level.
- The other survivors stand on lines B2 did not change.

## B3: the callers outside Flow metrics ask the new contracts

Run 2026-12-26 at `97b5afaf4`, config `stryker.6378-b3.backend.json`, fast test classes only, 9 min 53 s, on a copy of the committed state. Whole
files: 83.13 %. On the lines B3 changed: 9 of 9 caught (100 %).

- Few mutants fall on the changed lines, because most of them only hand a unit, two dates and a filter mode on, and Stryker does not change
  arguments. The independent review found that gap: a start date moved by one day passed. Commit `5fa724530` closed it, and there every route of the
  three metrics controllers was broken by hand, start and end, with a failing test each time.
- Two mutants did not compile (`Count` to `Sum` over a condition, in the two Reports series).
- The survivors stand on lines B3 did not change.

**The slow test classes of B3:** two classes (33 test cases) moved off the web host, one wire contract test stays for the run charts.
`MetricsEndpointIntegrationTest` stays: it reads the telemetry endpoint, which only a started host has. The host compared every old check with what
proves it now and found none missing.

**Answers:** `metrics-answers-compare e36b25396 dda0b51bf` is identical, 366 responses and 3 snapshot tables. Only tests and records changed after it.

## B4: the two old services go

B4 only deletes product code, so there is no changed line to mutate. The question here was another one: did 154 deleted test methods take a check
with them? So the same 25 files of Flow metrics were mutated twice on 2026-12-26, with the same config apart from the test classes: at `c8bcfb037`
with the old tests (`stryker.6378-b4-old.backend.json`, 96.57 %) and at `1b1ffec48` without them (`stryker.6378-b4-new.backend.json`, 96.39 %).
581 mutants, 10 min 30 s each.

- One mutant was caught by the old tests only: a Feature of size 0 counted towards the baseline of the size process behaviour chart.
- The review found one more that no mutator makes: a leaf unit without work has no forecast candidates.
- `d204be1f2` closed both, and two empty cases the review doubted. Each new test failed for a break made by hand.
- Stryker was not run again for them.

**Answers:** `metrics-answers-compare 7b28e4781 9cd601989` is identical, 366 responses and 3 snapshot tables. Only tests and records changed after it.

## Test files outside the declared oracles

These are unit tests of B1 that no slice declares as oracle or support, on purpose:

- `UnitSizeMetricsPeriodBeforeTest`: rules of the size comparison, moved down from host-starting classes (`6378ef06b`).
- `UnitSizeMetricsProcessBehaviourTest`, `WorkOnFeaturesSharedBetweenUnitsTest`: written to kill mutants of B1 (`72d7eef97`).

`ProcessBehaviourChartsTest`, `EstimationChartsTest` and `ChartTestData` belong to part A, where they are declared.
