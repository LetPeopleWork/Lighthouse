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
