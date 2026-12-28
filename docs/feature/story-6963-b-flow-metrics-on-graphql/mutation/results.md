# Mutation testing: Story 6963, part B

## B1 (slice S1: time per state, flow efficiency, blocked items)

Run 2026-12-28 on branch `story-6963-b`, slice base `6b48f9edb`. The backend ran on `43cd1c1f1`; the frontend ran on the same
commit plus the X22 change (not yet committed). Gate: 80 % per stack.

| stack | whole files | lines the slice changed, files that existed before | tested | killed |
| --- | --- | --- | --- | --- |
| Backend (Stryker.NET), first run, 32 min | 81.71 % | 4/5 | 410 run, 421 scored | 344 |
| Backend after the kill round | 81.95 % (345/421) | 5/5 | | 345 |
| Frontend (StrykerJS), first run, 18 min | 80.41 % (197/245) | 37/42 (88.1 %) | 245 | 197 |
| Frontend after the kill round | 87.76 % (215/245) | 40/42 (95.2 %) | | 215 |

The after-figures add the mutants the narrowed kill round killed to the first run. The narrowed runs' own scores
(backend 42.86 %, frontend 86.86 %) are not comparable and are not the result.

Configs: `stryker.6963-B1.{backend,frontend}.json`, the two `killround` ones, and their vitest configs.

### Closed by this pass

| test | scenario it pins |
| --- | --- |
| `WorkItemRepositoryTest.ItemsOfLeafUnitWithIds_ReadsNeitherAnotherUnitsItemNorOneNotAskedFor` | asked by id, an item of another unit never comes back |
| `useBlockedCharts.test.ts` | the tile counts and titles the blocked items, the history is rated by the unit's threshold, nothing is drawn or dimmed before the answers are there |
| `useFlowEfficiencyTile.test.ts` | nothing to dim before the answer |
| `useChartUnit.test.ts` | blocked work is set up only with a rule that has a condition |
| `useTimePerState.test.ts` | the median days reach the chart |
| `useTimePerStateChart.test.tsx` | the list of a bar closes again |

After the kill round `useBlockedCharts.test.ts` was tightened (both hooks share one cache, so the counts have arrived when
"nothing to dim" is checked). Shown by a deliberate break of that line (`&&` to `||`): the test fails, and passes restored.
No second Stryker round, so the table does not count it.

### Accepted survivors

Backend (76):

- Debug log statements and their texts in the controllers and in `LeafUnitItems` / `UpperUnitItems`.
- Service registrations in `FlowMetricsModule` (17): the filtered tests start no host.
- Older code the slice did not change: the block removals and `Open to` filter in the controllers, the other queries of
  `WorkItemRepository`, one null fallback in `LeafUnitItems`.

Frontend (30, less the `&&` mutants of `hasContentToDim` and `body` now caught):

- Query names and failure messages of the reads (query texts).
- `?? []` and `?? false` fallbacks for settings a unit always has.
- `useTimePerState` line 27: with nothing chosen both branches ask the same question (equivalent).
- `useBlockedCharts` line 98: equivalent for the footer age. `BlockedItemsOverTimeChart` `++` to `--`: the click number only has
  to differ (equivalent).
- `useScopeChoice` line 26 and `useMetricsData` line 104: no difference a reader can see was found; not proved equivalent.
- `useTimePerStateChart` lines 88, 90 and 120: the dimming of an empty chart, the fallback of the rating before the first
  answer, and an empty-string fallback of the dialog title that is never shown (styling or unreachable).

### Not mutated

Interfaces and contracts, `index.ts`, test helpers and samples.

## B2 (slice S2: Feature sizes, both estimate answers, work distribution)

Run 2026-12-28 on branch `story-6963-b2-pre`. Mutated: what the S2 commits changed (`df28d7823`, `3ddce7664`,
`c9e4867ef`, `93adfec43`, `e575f6705`, `b1ea58ce4`; the frontend also the cherry-picked fix `c43d096f4`, here
`a6dd50ac7`). The backend ran before that cherry-pick, which changes no backend file. Gate: 80 % per stack.

| stack | all mutated code | lines the slice changed, files that existed before | tested | killed |
| --- | --- | --- | --- | --- |
| Backend (Stryker.NET), first run, 26 min | 82.30 % | 9/9 | 242 | 200 |
| Backend with the one added test | 82.72 % (201/243) | 9/9 | | 201 |
| Frontend (StrykerJS), first run, 30 min | 84.62 % (198/234) | 42/53 (79.2 %) | 234 | 198 |
| Frontend after the kill round, 5 min | 91.45 % (214/234) | 43/53 (81.1 %) | | 214 |

The backend mutates whole files, the frontend the changed lines (new files whole). The after-figures add to the first
run what was killed since: on the frontend by the narrowed round (its own score, 87.70 %, is not comparable), on the
backend by a deliberate break that is the surviving mutant itself. One more frontend test (the names of the estimates
against Cycle Time, `estimationRead.ts` line 108) came after the kill round; a deliberate break shows it fails, and the
table does not count it.

Configs: `stryker.6963-B2.{backend,frontend}.json`, `stryker.6963-B2.killround.frontend.json`, and their vitest configs.

### Closed by this pass

| test | scenario it pins |
| --- | --- |
| `FeatureSizesOfRangeTest` | the list and the number left out come from one read |
| `sizeAndEstimatesRead.test.ts` | the three estimate statuses and the estimate names arrive unchanged; the comparison of size percentiles keeps its values |
| `flowItemFields.test.ts` | a Feature row names the unit that owns it |
| `sizeAndEstimates.test.ts` | a leaf unit asks no estimates for its size chart; size percentile tile and estimate chart have something to dim only with an answer; a Feature not yet started is rated; an item without a parent is not one more parent; the rating of the estimate chart (red, green) |

The estimate chart rating had lost its test with the old row in `BaseMetricsView.test.tsx`; shown to fail by a break.

### Accepted survivors

Backend (42): debug log statements and texts and one block no test reaches in `PortfolioMetricsController` (19, older
code); service registrations in `FlowMetricsModule` (23, older lines, the filtered tests start no host).

Frontend (19 after the added test):

- Failure messages of the reads, and the guards for an answer the schema cannot give on that level
  (`estimationRead`, `featureSizesRead`, `processBehaviourItemsRead`).
- `BaseMetricsView` line 270, four mutants: no test sees a difference in whether the tab asks for the estimate answer
  to place the frame; not proved equivalent.
- `categoryMetadata` (2): an extra fetch key that no state is kept under.
- `workItemColumns` `some` to `every`: the rows of one list all come with forecasts or all without.
- `useEstimationChart` status fallback before the first answer, `useFeatureSizeCharts` `size !== undefined` (a row
  without a size exceeds no percentile), `useWorkDistributionChart` and `FeatureSizeScatterPlotChart` initial empty
  lists, `flowItemFields` empty-name fallback text.

### Not mutated

Interfaces and contracts, `index.ts`, test helpers and samples, and files whose only change is an import or a namespace.

## B3: what only a leaf unit has

Run 2026-12-28 on `story-6963-b2-pre` @ `9320baf7c`, files and lines of `git diff a7a270ddd 16246a9c8`. Gate is 80 %.

| stack | score | on the slice's lines | killed / tested | wall clock |
| --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **80.66 %** | 92.31 % (12/13) | 171 / 212 | 29 m 49 s |
| Frontend, full run | **80.21 %** | 80.21 % | 154 / 192 | 22 m 21 s |
| Frontend, kill round (4 files) | **90.82 %** | 90.82 % | 89 / 98 | about 10 m |

Frontend after the kill round, combined: 169 / 192 = **88.02 %**.

Configs: `stryker.6963-B3.backend.json`, `stryker.6963-B3.frontend.json`, `stryker.6963-B3.killround.frontend.json`,
`vitest.stryker.6963-B3.mutation.ts`, `vitest.stryker.6963-B3.killround.mutation.ts`.

### Not mutated by the backend run

`FeaturesInProgressFields`, `FeaturesWorkedOnFields`, `UnitForecastInputField` and `UnitSleRiskField` gave only
compile errors, so Stryker never tested them. Three deliberate breaks, each restored, turned
`LeafUnitMetricsOverGraphQlTest` red: the unit's own share replaced by the total size (1 failure), the hidden count
replaced by 0 (2), a null risk fact replaced by 0 (3).

### Closed by this pass

- `useForecastReads.test.ts`: neither backtest period is shown while one is on its way; one failed period fails both;
  the filter chooses the view.
- `leafUnitTiles.answers.test.ts`: the SLE risk rating counts items at risk, items in progress and the target; a risk
  that cannot be loaded claims no number; the Features tile shows no number or rating before its answer and is dimmable
  only after it.
- `WorkItemsDialog.standIns.test.tsx`: an untracked item never takes the row of a tracked one.

### Accepted survivors

- Backend: `FlowItemForecastLoader` always adding the stand-in: the extra entry is never asked for. The other backend
  survivors are on lines the slice did not change (`FlowMetricsModule`, `TeamMetricsController`).
- `useForecastReads`: the empty period of a disabled query (equivalent); the loading flag without a backtest result
  (not rendered then); the flag when one period failed and the other is still on its way; asking with no period.
- Reads (`featuresWorkedOnRead`, `sleRiskRead`, `forecastInputCandidatesRead`): key names, log messages, an empty
  "asked of" object, and an optional chain for a unit that does not exist, where no picks are shown either way.
- `BacktestForecaster` line 461: the styling of the error box.
- `WorkItemsDialog` `id <= 0`: an item with id 0 is renumbered to another unique id.
- `useWorkItemAgePercentilesTile`: an empty list of kept reads. No test observes it; not shown to be equivalent.

## Slice B4: the old way goes (2026-12-29)

| Stack | Score | Killed | Survived | Scope |
|---|---|---|---|---|
| Web | **91.30 %** | 21 of 23 | 2 | The lines changed since the B3 run in `useAgingChart`, `sleRiskOfUnit`, `useWipTile`, `dashboardFrame`, `BaseMetricsView`, `widgetStatus` and `categoryMetadata` |
| Backend | no run | | | The slice changes one line of logic, in `ReplacedRoutesAreDeprecatedFilter`. It was broken by hand and `MetricsRoutesAreDeprecated` went red |

The run also covers the change of B3 that keeps the aging chart and the WIP tile loading until the SLE risk is there. The first try
ended before any mutant: tests of the forecast page ran out of time on a busy machine. They pass alone (163 of 163), have nothing to do with these
files and are left out of the configuration.

### Accepted survivors

- `sleRiskOfUnit`: `"ready"` to an empty text. Only "loading" and "failed" change how the statuses are combined; equivalent.
- `widgetStatus`: the value of a chart that asks for nothing. Its status is ready, so nothing is dimmed; not shown to be equivalent.

### Not mutated

`chartWidgets.ts` and `metricsQuery.ts` are renamed files whose content the earlier runs covered.
