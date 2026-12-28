# Mutation testing: 6963, part A (flow metrics on GraphQL)

The gate is 80 % per stack. Each slice has its own run on the files it changed.

## S1, throughput, its tile and arrivals (2026-12-27)

Run on a1c14c5c7 plus the tests named below.

| Stack | First run | After the kill round |
|---|---|---|
| Backend (Stryker.NET), whole files | 73.79 % (366 of 496) | **73.99 % (367 of 496), under the gate** |
| Backend, only the lines S1 changed | 94.74 % (108 of 114) | **95.61 % (109 of 114)** |
| Frontend (StrykerJS) | 81.25 % (273 of 336) | **87.28 % (295 of 338)** |

Times: backend 14 minutes, kill round 3.5 minutes. Frontend 15 minutes, kill round 3.5 minutes, re-check 3.5 minutes.

Configs: `stryker.6963-S1.backend.json`, `stryker.6963-S1.killround.backend.json`, `stryker.6963-S1.frontend.json`,
`vitest.stryker.mutation.ts`.

**How the backend score is counted.** The first run tested 463 mutants; 33 more were reached by no test and count as not
killed, which makes 496. The kill round ran four files again (26 of 29 killed). Their results replace those of the first run,
the other files keep theirs. The second row counts only mutants that start on a line `git diff -U0 da228e253 HEAD` adds.

**Why the whole-file score is under the gate.** Stryker.NET mutates whole files. Four files from before this slice pull the score down, by
their older lines: the two metrics controllers, `FlowMetricsModule` and `GraphQlEndpoint`. The tests of those lines are partly
outside this run (host tests, `GraphQlAtThePort` tests). Their older survivors were not looked at one by one.

**The acceptance tests are in the filter on purpose** (`allowed-slow-classes`). They run in process without a host, and only they reach the
schema fields and the compression of an answer.

**Third frontend run.** Incremental mode kept the old result for mutants in constants of a module, although new tests cover them.
A forced run over `metricTotal`, `throughputRead` and `metricRead` corrected that: 86.39 % became 87.28 %.
After it, one row of `useThroughputChart.test.ts` that repeated an older test was removed; the mutant it shares was already killed in the
first run, before the row existed.

### Backend, per file

| File | Killed, whole file | Killed, changed lines |
|---|---|---|
| `PortfolioMetricsController` | 112 of 163 (68.71 %) | none that compiles |
| `TeamMetricsController` | 107 of 151 (70.86 %) | none that compiles |
| `FlowMetricsModule` | 26 of 48 (54.17 %) | 3 of 4 |
| `GraphQlEndpoint` | 4 of 12 (33.33 %) | 1 of 1 |
| `GraphQlAnswerCompression` | 19 of 22 (86.36 %) | 19 of 22 |
| `TrendDirection` | 4 of 5 (80 %) | 4 of 5 |
| `FlowItemReader` | 4 of 4, was 3 of 4 | 4 of 4 |
| `BreachSafeResponseCompressionProvider` | 9 of 9 | 2 of 2 |
| `FlowItemType` 33, `ItemsPerDayType` 10, `FlowMetricsOfRange` 7, `FlowItem` 6, `FlowItemEstimate` 5, `WorkItemDto` 4, `PortfolioRunChartWorkItemDto` 3, `RunChartDataDto` 3, `WorkItemEstimateDto` 3, `FlowMetricsType` 2, `ItemsPerDay` 2, `MeasuredUnits` 2, `ItemsPerDayReader` 1, `RunChartWorkItemDto` 1 | all | all |

`ArrivalsFields`, `ThroughputFields`, `UnitFlowMetricsField`, `MetricComparison`, `MetricTotal`, `StateCategory` and `ThroughputViewChoice`
gave no mutant that was tested.

### Mutants Stryker could not compile

43 mutants in the files of this slice were never tested and count for nothing, 16 of them in `MeasuredUnits`. The important ones were
broken by hand instead, each with a break that compiles. Every one of these made a test fail:

| Broken by hand | Test that fails |
|---|---|
| A leaf unit, or an upper unit, whose connection is gone is found | `MeasuredUnitsTest`, the row for the leaf unit is new |
| A unit that is gone is found; a controller answers it | The "does not exist" tests of both controllers |
| The level of an upper unit is not compared | `MeasuredUnitsTest` and the acceptance test |
| The filtered view of a leaf unit is ignored | `TeamMetricsControllerTest` and the acceptance test |
| A question that cannot be read, or every answer, may be compressed | `OnlyMarkedAnswersAreCompressedTest` |
| A fragment that names no type hides its fields, or is never compressed | `GraphQlAnswerCompressionTest`, new |
| A property another class adds may be compressed | `GraphQlAnswerCompressionTest`, new |
| Code in front of a property is not seen | `GraphQlAnswerCompressionTest` |
| A missing date becomes a date | The acceptance test against the sample |

Not broken by hand: the older lines of `GraphQlEndpoint` (30 to 33, 49, 56), and breaks that empty a whole method.

### Tests this led to

| Test | What nothing noticed before |
|---|---|
| `FlowItemReaderTest`, item of another kind | An item the rule of the unit is not made for was called blocked |
| `MeasuredUnitsTest`, leaf unit without its connection | See above |
| `GraphQlAnswerCompressionTest`, two additions | See above |
| `metricTotal.test.ts` | The trend lost its labels, values and change, or its direction |
| `metricRead.test.ts` | The unfiltered view was asked with a wrong word; two ranges on a printed page shared one answer; a printed page took an answer already there |
| `useThroughputChart.test.ts` | Blackout days counted as days without Throughput; the filter was offered before the licence is known |
| `useArrivalsChart.test.ts` | Blackout days counted as days without a start; the chart lost its total |
| `ThroughputChartFilterToggle.test.tsx` | The switch showed "off" while the chart was filtered |
| `forecastFilterConditions.test.ts` | A stored filter that cannot be read, or names no conditions |
| `itemsPerDay.test.ts` | A Feature nobody owns |

The printed page that takes an answer already there was shown by a break by hand (`refetchOnMount: false`), not by a mutant.

### Survivors that stay, backend (changed lines)

| Where | Why |
|---|---|
| `GraphQlAnswerCompression` 30 | Equivalent: an empty catch block answers null as well |
| `GraphQlAnswerCompression` 51 | GraphQL knows no fourth kind of selection |
| `GraphQlAnswerCompression` 67 | Equivalent: the mark itself says that it is not inherited |
| `TrendDirection` 21 | Text of an exception |
| `FlowMetricsModule` 28 | Not real: without the registration `RunChartWireContractTest` fails. It starts a host and was not in the run |

### Survivors that stay, frontend

| Where | Why |
|---|---|
| `TotalBody` (14), `ThroughputBody` 22 (3) | Look only: spacing, size, colour |
| `forecastFilterConditions` 12 (5) | Equivalent: without the check, reading an empty text fails and gives no conditions too |
| `useArrivalsChart` 34, 35, `useThroughputChart` 74, 75 | Before the first answer only. The rating stays the same; at most the words of its tip differ |
| `useMetricRead` 35 (3) | Equivalent: a pending read counts as loading whatever this field says, and nothing else reads it |
| `metricRead` 96 | Equivalent: an answer never gets old, so mounting does not ask again |
| `metricRead` 104 | Equivalent: a printed answer is old at once, so any value but `false` asks again |
| `metricRead` 105 (2), `throughputRead` 26, `useChartUnit` 45, 46 | A name inside a key; the keys still differ from each other |
| `useChartUnit` 30, 52, 53 | Text in the console. A read that swallows its error still ends as failed |
| `itemsPerDay` 31 | The server lists every item it names by id |
| `ThroughputChart` 13 | A test id; no page shows this chart yet |
| `categoryMetadata` 248, 249 | Does not pass the type check: the text is no key of a request |

### Not mutated

- `Program.cs`, attributes, records without logic, GraphQL documents, and what `src/tests` holds.
- `UnitQuery` and `UnitType`: only marks were added.
- `widgetNodes`, `widgetFooters`, `widgetViewData`, `metricsApplicability`, `metricsFetchKeys`, `TeamMetricsView`,
  `PortfolioMetricsView`: code was removed, or one property is passed on.
- Of `BaseMetricsView`, `useMetricsData`, `categoryMetadata`, `RunChartData` and `ThroughputChartFilterToggle` only the changed ranges.

## S2, work in progress, total age, aging and predictability (2026-12-27)

Run on 0f80a7c5f plus the tests named below.

| Stack | First run | After the kill round |
|---|---|---|
| Backend (Stryker.NET), whole files | 75.43 % (396 of 525) | not run again, **under the gate** |
| Backend, only the lines S2 changed | 97.78 % (44 of 45) | the one survivor is killed, shown by a break by hand |
| Frontend (StrykerJS) | 72.44 % (326 of 450) | **92.00 % (414 of 450)** |

Frontend kill round: 16 minutes, forced over the files with new tests, merged into the incremental file.

Configs: `stryker.6963-S2.backend.json`, `stryker.6963-S2.frontend.json`, `vitest.stryker.6963-S2.mutation.ts`.

**How the backend score is counted.** Killed over killed, survived and reached by no test; mutants that do not compile count for
nothing. The second row counts only mutants that start on a line `git diff -M -U0 920667fca HEAD` adds. A first count by the host
gave 49 of 50; the one survivor is the same.

**Why the whole-file score is under the gate.** Stryker.NET mutates whole files. What survives is in lines S2 did not change: the
date range checks and log texts of the two metrics controllers, the registrations in `FlowMetricsModule`, and older null fallbacks
in the delivery and Feature answers.

### Backend, per file

| File | Killed, whole file |
|---|---|
| `PortfolioMetricsController` | 112 of 162 |
| `TeamMetricsController` | 108 of 150 |
| `FlowMetricsModule` | 27 of 49 |
| `DeliveryWithLikelihoodDto` | 12 of 19 |
| `FeatureDto` | 22 of 25 |
| `FeatureListRowDto` | 20 of 22 |
| `DtoExtensions` | 1 of 2 |
| `PortfolioSettingDto` | 0 of 1 |
| `UnitsOpenToReaderLookup` | 13 of 14 |
| `FlowItemType` 37, `FlowItem` 8, `OutlookReason` 8, `FlowMetricsOfRange` 6, `FlowItemReader` 4, `WorkItemDto` 4, `FlowItemForecastLoader` 4, `FlowMetricsOnDayType` 2, `ForecastDate` 2, `WhenForecastDto`, `UnitsOpenToReader`, `FlowItemStaleness`, `FlowMetricsRefusals`, `PredictabilityScore`, `ItemListReader` 1 each | all |

**No mutant that compiled:** `PredictabilityFields` and `FlowItemForecastField`. Their proof is
`WorkInProgressAndPredictabilityOverGraphQlTest`: predictability against what REST answers, and the forecasts of a whole list read
at once, with hidden units counted and not named.

### Tests this led to

| Test | What nothing noticed before |
|---|---|
| `FeatureDtoTest`, one assertion | A Feature without named Cycle Times answered no list at all |
| `flowItemFields.test.ts` | A word of a stale or forecast reason, the blocked date, a forecast, or "none asked" read as "none" |
| `useChartUnit.test.ts`, five rows | Which thresholds let a unit's items go stale. The only earlier cover was through the whole page |
| `chartUnit.test.ts` | A Service Level Expectation with only its days or only its probability |
| `firstAndOlderAnswers.test.ts` | A chart dimmed nothing on a first load, or did not keep the older answer |
| `useWorkInProgressCharts.test.ts` | Ratings from counts and missing answers; aging chart lines outside the tab; WIP over time with a total |
| `usePredictabilityChart.test.ts` | Filter switched off kept the filtered score; an unknown licence offered the Premium switch |
| `categoryMetadata.test.ts` | A moved chart waited for something it does not need |
| `PredictabilityBody.test.tsx` | The chart body drew nothing (shown by a break by hand, written after the last run) |
| `BaseMetricsView.test.tsx`, one row changed | The total age rating took the wrong end of the range. The row passed before its data arrived |

The `displayTotal` assertion was also written after the last run and shown by a break by hand.

### Survivors that stay, frontend

| Where | Why |
|---|---|
| `PredictabilityBody` 15 to 31 (13) | Look only: spacing, layout, and an empty inner title |
| `PredictabilityBody` 11, `useWorkInProgressChart` 30 | Killed by hand after the run, see above |
| `metricTotal` 12, 22 | Text of the query documents; the frontend tests answer from a mock service and never read it |
| `predictabilityRead` 28, 41, 48, `snapshotComparisonRead` 23, 45, `predictabilityComparisonRead` 24 | Texts of queries and failure messages |
| `metricRead` 96 | Equivalent: an answer never gets old, so mounting does not ask again |
| `metricRead` 104, 105 | A printed answer is old at once; a name inside a key, and the keys still differ |
| `MovedWidget` 39 | Equivalent: only "loading" and "error" change the combined status |
| `useTotalAgeTile` 38 | Equivalent: once both answers are there the total is there |
| `useStaleTile` 18 | Equivalent: the value put in the empty list is not stale and is filtered out |
| `useAgingChart` 73, `useWorkInProgressChart` 37 | The empty list is read only before the first answer, to rate nothing |
| `useFlowDiagram` 54 | Equivalent: the chart is only drawn once that answer is there |
| `useFlowDiagram` 51, 72 | Titles of the chart and of its item list |
| `BaseMetricsView` 287 | Not equivalent. The changed row in `BaseMetricsView.test.tsx` kills it (break by hand); the run used the row before the change |

### Not mutated

- `Program.cs`, `OutlookReasonKind`, `IFlowItemKey`, `IUnitsOpenToReaderQuery`, `FlowMetricsOfDay` (declarations).
- `AccessModule` and `ForecastingModule` (registrations), `DeliveriesController` (one renamed call), files with only a new import.
- The GraphQL documents of the new reads, and what `src/tests` holds.

## S3, Cycle Times, the share within the SLE and the age percentiles (2026-12-28)

Run on 8dfa6d03f plus the tests named below.

| Stack | First run | After the kill round |
|---|---|---|
| Backend (Stryker.NET), whole files | 76.97 % (401 of 521) | **85.03 % (443 of 521)** |
| Backend, only the lines S3 changed | 85.00 % (17 of 20) | **95.00 % (19 of 20)** |
| Frontend (StrykerJS) | 87.91 % (371 of 422) | **93.13 % (393 of 422)** |

Times: backend 22 minutes, kill round 5 minutes. Frontend 37 minutes, kill round 6.5 minutes.

Configs: `stryker.6963-S3.backend.json`, `stryker.6963-S3.killround.backend.json`, `stryker.6963-S3.frontend.json`,
`stryker.6963-S3.killround.frontend.json`, `vitest.stryker.6963-S3.mutation.ts`.

**How the scores are counted.** Killed over killed, survived and reached by no test; mutants that do not compile count for nothing. The
second backend row counts only mutants that start on a line `git diff -M -U0 0a5873443 HEAD` adds. The kill round ran the two metrics
controllers again on the backend, and seven files or ranges on the frontend. A mutant killed in either run counts as killed, because
the narrowed backend run leaves out the acceptance tests that killed some of them in the first run. On the frontend all but one
mutant are on changed lines (392 of 421).

The tests of `NumberAskedFor`, the choice after a change of days, the older value beside a loading tile and the help link were written
before the first run.

### Backend, per file (after the kill round)

| File | Killed, whole file | Killed, changed lines |
|---|---|---|
| `PortfolioMetricsController` | 136 of 155, was 107 | 2 of 2 |
| `TeamMetricsController` | 120 of 142, was 107 | 2 of 2 |
| `UnitMetrics` | 50 of 58 | 2 of 3 |
| `FlowMetricsModule` | 27 of 49 | none |
| `CycleTimeDefinition` | 5 of 8 | 5 of 5 |
| `FeatureDto` | 21 of 23 | none |
| `FeatureListRowDto` | 20 of 22 | none |
| `FlowItemType` 40, `FlowItem` 8, `FlowItemReader` 4, `WorkItemDto` 4, `CycleTimesType` 2, `ItemListReader` 2, `CycleTimesOfDefinition`, `CycleTimesOfDefinitionFields`, `PredictabilityScore`, `RunChartWorkItemDto` 1 each | all | all |

`AgePercentileFields`, `CycleTimeFields`, `ItemsInProgressFields`, `NamedCycleTimeAnswer`, `PercentileAnswer`, `PercentileComparison`,
`StateAgePercentiles`, `WithinSleAnswer` and `WithinSleFields` gave no mutant that was tested. Their proof is
`CycleTimesAndAgesOverGraphQlTest`, which compares every answer with what REST gives.

### Mutants Stryker could not compile, broken by hand

16 mutants on changed lines did not compile. The breaks below compile, and each round made tests fail.

| Broken by hand | Test that fails |
|---|---|
| Over GraphQL a named Cycle Time answers the default percentiles, and no range has an outlier limit (both at once) | `CycleTimesAndAgesOverGraphQlTest` (7) |
| Over REST a named Cycle Time answers the default percentiles | `CycleTimesAndAgesOverGraphQlTest` (2); no test of a controller alone notices |
| A stored moment is answered as none | The samples and the comparison with REST of all three `FlowMetricsOverGraphQl` classes |
| Time per state of a definition the unit does not have (the survivor in `UnitMetrics` 155) | `NamedMeasureByLevelTest`, on both levels |

### Tests this led to

| Test | What nothing noticed before |
|---|---|
| `CycleTimeDefinitionsTest`, `NumberAskedFor` | Zero or a negative number asked for a definition |
| `UnitMetricsRequestValidationTest`, all routes | Metric routes of an upper unit, and some of a leaf unit, refused a range of one day or took days in the wrong order |
| `GetBlockedItemsAtDate` in both controller tests | The items blocked on a past day lost their estimate |
| `useCycleTimeCharts.test.ts` | The default tile kept the numbers of a named Cycle Time after the reader went back, or after the next choice failed; the list showed items of the range before; a rating without a Service Level Expectation or without Cycle Times; a scatterplot drawn without its percentiles; the choice survived a change of days |
| `answerBeside.test.ts` | The older value left a tile that is itself still dimmed |
| `useChartUnit.test.ts` | Named Cycle Times offered before the licence is known |
| `blackoutPeriodsRead.test.ts` | A new read for the same service, which loses the older picture; a failed read marked a day |
| `BaseMetricsView.test.tsx` | The stale rating without the unit's thresholds (the row was red either way, now amber); the rating of work distribution from linked items |
| `widgetInfoMetadata.test.ts` | The help link of the Work Item Age percentiles |

### Survivors that stay, backend

| Where | Why |
|---|---|
| `UnitMetrics` 155 | Not real: `NamedMeasureByLevelTest` kills it, see above. It was not in the run |
| Both controllers | Log lines and their texts, and lines S3 did not change: `TeamMetricsController` 111, 131, 176, 515, `PortfolioMetricsController` 525 |
| `FlowMetricsModule` (22) | Registrations; the tests that build the whole container start a host and were not in the run |
| `FeatureDto` 33, 34, `FeatureListRowDto` 29, 30, `UnitMetrics` 30, 98, 106, 157, 183, 203, `CycleTimeDefinition` 7, 9, 11 | Lines S3 did not change: null fallbacks, a log text, the smallest age, empty names |

### Survivors that stay, frontend

| Where | Why |
|---|---|
| Ten reads, `name` | A name inside a key. One empty name still differs from all others |
| Four reads, `failureMessage` | Text in the console |
| `flowItemFields` 70 | Text of a query document; the backend and the generated types check it |
| `blackoutPeriodsRead` 20 | Equivalent: nothing is spread into the key either way |
| `CycleTimeScatterPlotChart` 214 (3) | Only while the chart is dimmed or has failed: whether the default lines stay under the default dots |
| `useAgingChart` 60, 73, 78, `useWorkItemAgePercentilesTile` 37, 56, `useCycleTimePercentilesTile` 125, `useCycleTimeScatterplot` 122 | The empty list is read only before the first answer |
| `useWorkItemAgePercentilesTile` 27 | Only where the risk is not passed in; the tab always passes it |
| `useChosenCycleTime` 53 | Equivalent: a read that is ready has an answer |
| `useCycleTimePercentilesTile` 29 | Equivalent: the same reads twice, and doubles are dropped |
| `useCycleTimePercentilesTile` 68 | Equivalent: nothing can fail where nothing can be chosen |
| `useCycleTimeScatterplot` 102 | Equivalent: only "loading" and "error" change the combined status |

### Not mutated

- `Program.cs`, `index.ts`, type declarations, and what `src/tests` holds.
- `widgetNodes`, `widgetFooters`, `widgetViewData`, `metricsApplicability`, `metricsFetchKeys`: code was only removed.

### Outside mutation

`FlowMetricsWiring` (test set-up) did not register `IWithinSleInfoQuery`, so the GraphQL tests outside Flow metrics could not build the
schema. Added; `ReportSectionsOverGraphQlTest` failed before and passes after. `Test-Fast.ps1`: 18073 passed, 0 failed.

## S4, the process behaviour charts and the charts over time (2026-12-28)

Run on 0262b4608.

| Stack | First run | After the kill round |
|---|---|---|
| Backend (Stryker.NET), whole files | 83.33 % (335 of 402) | **83.58 % (336 of 402)** |
| Backend, only the lines S4 changed | 91.30 % (42 of 46) | **93.48 % (43 of 46)** |
| Frontend (StrykerJS) | 79.64 % (266 of 334) | **94.01 % (314 of 334)** |

Times: backend 24 minutes; frontend 29 minutes, its kill round 13 minutes. The backend was not run again: the one survivor closed was
broken by hand. The frontend ran again over the four files with new tests, incremental with `--force`; the other files keep the
figures of the first run. Every frontend mutant is on a line S4 changed, so there is no second frontend figure.

Configs: `stryker.6963-S4.backend.json`, `stryker.6963-S4.frontend.json`, `vitest.stryker.6963-S4.mutation.ts`.

### Backend, survivors on lines S4 changed

| Where | What became of it |
|---|---|
| `ProcessBehaviourReader` 78, the days in the other order | Closed by `ProcessBehaviourReaderTest`, the items behind the days come in the order of the days (arrivals and WIP) |
| `ProcessBehaviourReader` 39, no early return when no point names an item | Equivalent: with no id named every metric finds no item. Only the reads are saved |
| `ProcessBehaviourReader` 81, the text for an unknown metric | Unreachable: GraphQL and REST can only ask for the six metrics |
| `OverTimeRefusalSentences` 11, the text for an unknown refusal | Unreachable: the three refusals each have their sentence |

### Backend, survivors in code S4 did not change

63, not chased: `PortfolioMetricsController` 19 and `TeamMetricsController` 22 (the calls that log the asked days and their texts,
one `Any` to `All` at `TeamMetricsController` 111, and four emptied blocks no test reaches), and `FlowMetricsModule` 22
(registrations; the tests that build the whole container start a host and were not in the run).

### Mutants Stryker could not compile, broken by hand

| Broken by hand | Test that fails |
|---|---|
| The items of the Cycle Time chart are looked up for Throughput only | `ProcessBehaviourReaderTest`, Cycle Time on both levels |
| The items of the total age chart are looked up for WIP only | `ProcessBehaviourReaderTest`, total age on both levels |
| The filtered view of a leaf unit's Throughput is not used | `ProcessBehaviourReaderTest`, the filtered view changes the Throughput chart |
| The chart field always answers none | `ProcessBehaviourAndHistoryOverGraphQlTest` (4) |
| A leaf unit asked for the size chart gets an empty wrapper instead of none, which answers null beside an error | Nothing did. Now `AMetricALevelDoesNotHaveOverGraphQlTest` |

### Frontend, per file (after the kill round)

| File | Killed |
|---|---|
| `useProcessBehaviourChart.tsx` | 115 of 116, was 85 |
| `processBehaviourRead.ts` | 43 of 45, was 31 |
| `useChosenRecord.ts` | 34 of 38, was 29 |
| `useTotalAgeOverTimeChart.tsx` | 9 of 10, was 8 |
| `withinSleOverTimeRead.ts` | 17 of 20 |
| `processBehaviourOverTimeRead.ts` | 12 of 14 |
| `percentilesOverTimeRead.ts` | 9 of 12 |
| `processBehaviourItemsRead.ts` | 10 of 14 |
| All others | all |

7 mutants of `useProcessBehaviourChart.tsx` stop the module from loading; Stryker counts them neither way.

### Frontend, tests this led to

| Test | What nothing noticed before |
|---|---|
| `processBehaviourRead.test.ts` | A status, axis or signal of the answer read as another word, and a word the page does not know drawn anyway |
| `useProcessBehaviourChart.test.ts` | The title and frame of a chart; the forecast filter offered on another chart, or as premium before the licence is known; a filtered question for another chart; dimming and listed items before the first answer; what a level without the metric is drawn with |
| `useOverTimeCharts.test.ts` | A record chosen before asked for again, and the earlier choices asked for a new range |
| `useWorkInProgressCharts.test.ts` | The total age rating taken from the second day of the range instead of the last |

### Frontend, survivors that stay

| Where | Why |
|---|---|
| Four reads, `name` | A name inside a key. One empty name still differs from all others |
| Five reads, `failureMessage` | Text in the console |
| `processBehaviourRead` and `processBehaviourItemsRead`, the view `UNFILTERED`; `percentilesOverTimeRead`, `WORK_ITEM_AGE`; `withinSleOverTimeRead`, the word for no SLE | An empty word is refused by the type check; a recorded day is never answered as having no SLE |
| `processBehaviourItemsRead` 42 | The items are never asked for a metric the level does not have |
| `useChosenRecord` 17 (2), 19, 35 | Equivalent: the first render fills the list in, another range leaves the held list empty anyway, and the flag is set in the same render |
| `useProcessBehaviourChart` 218, `useTotalAgeOverTimeChart` 31 | Equivalent: an extra entry in a list that is read for properties it does not have |

`recordedDays.westOfUtc.test.ts` runs in the mutation run without its New York time zone, so it could kill nothing about days there.
