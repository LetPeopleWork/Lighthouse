# Feature Delta: story-6963-flow-metrics-on-graphql

**ADO**: Story #6963 *Flow metrics move to GraphQL*, under Epic #6959. Needs #6378 (one metrics service for every unit). Epic #6299
*Custom Metric Reports* waits for it.

**Read first**: ADR-301 (rules for every module), ADR-302 (one metrics service), and
`docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md` (G1 to G10).

## Wave: DISCUSS / Request (verbatim)

Maintainer, 2026-12-26:

> lets do 6378 waves first (everything pre-deliver), adn then do this epic waves (up until pre-deliver). aight?

Read by the host as #6963: #6378 is already in DELIVER, and #6963 is the Story between it and Epic #6299.

Story #6963:

> Dashboards and reports: each chart declares the fields it needs, so that a report can reuse it. The module's frontend code lives in
> its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with
> its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST
> endpoints are marked deprecated.

## Wave: DISCUSS / What the code shows (2026-12-26)

Read on `origin/main` (`b64c6af2e`) and on the branch of #6378 (`dcbbd0701`), whose second half is still being built.

- **79 REST reads, no change operations**: 37 for a Team, 39 for a Portfolio, 3 for a Team's Feature sizes. 33 exist for both levels.
- **One hook loads the whole Metrics tab** (`hooks/useMetricsData.ts`, 785 lines), and one function draws every widget
  (`widgetNodes.tsx`, 571 lines). A chart cannot be used outside the tab today. Each request already has its own loading and failure state.
- **The answers are used outside the tab too**: the forecast view and the backtest of a Team read them
  (`TeamForecastView.tsx`, `BacktestForecaster.tsx`).
- **Logic in the controllers**: whether an item is blocked, staleness, estimates, the day an age is counted to, blackout days, and
  which units a reader may open. It must leave them first.
- **GraphQL answers are not compressed**; REST reads are. Reports did not mind (a few kilobytes). Lists of items are larger.
- **Real differences between levels**: SLE risk, Features worked on and forecast inputs exist for the leaf unit only; the process
  behaviour chart of sizes and size against estimate exist above it only (ADR-302, L7 and L8).

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| F1 | Nothing changes for the user: same charts, numbers, words, loading and failure looks | Confirmed (G5 of the Epic) |
| F2 | A metric exists once, for a unit on any level. Where a level does not have it, the answer says so; the screen hides it as today | Confirmed in principle (G3, G4); the form is for DESIGN |
| F3 | Metrics that are missing on a level (F2) are not added here | Proposed; ADR-302 already calls them missing features outside #6378 |
| F4 | One slow or failed chart never holds up another | Confirmed (F1: it is so today) |
| F5 | GraphQL answers get compressed, or DESIGN shows with measurements that it is not needed | Proposed |
| F6 | The move goes chart group by chart group. In between, the tab reads some charts over REST and some over GraphQL. Every slice can be released | Confirmed (G1) |
| F7 | A chart that moved has no switch back to REST. Its REST addresses stay, deprecated and frozen, until #6969 | Confirmed (G8, G9) |
| F8 | **Charts stand alone.** Each chart brings its own query, loading look and failure look, and works anywhere given a unit and a range, so #6299 can place it in a report | Confirmed (maintainer, 2026-12-26) |
| F9 | One Story, two nwdes features (parts A and B below), as for #6378. #6299 waits for the whole Story | Confirmed (maintainer, 2026-12-26) |

## Wave: DISCUSS / Promises

| # | Promise |
|---|---|
| P1 | Every chart and tile of the Metrics tab shows the same numbers as before, on every level |
| P2 | Someone who may not read a unit gets "not allowed" and no numbers, whether or not the unit exists |
| P3 | Someone who may read gets "not found" for a unit number that does not exist on the named level |
| P4 | A range whose start is after its end is refused, as today |
| P5 | Time in one state without naming the state is refused, as today |
| P6 | A chart whose data cannot be loaded says so, and the others still show |
| P7 | An answer for an earlier range or unit never appears under the current one |
| P8 | A list that leaves out items the reader may not open still says how many were left out |
| P9 | The forecast view and the backtest of a Team work as before |
| P10 | The REST addresses answer as before, and are marked deprecated |

**Exploration judgment:** skipped for all promises. No behaviour is new; refusals, late answers and hidden items exist and are tested today.

## Wave: DISCUSS / Slices (the cut is confirmed, F9; the content per slice is for DESIGN)

Too large for one nwdes feature (at most five slices), so two:

| Slice | What the user sees over GraphQL, on any level | Size |
|---|---|---|
| **A1** (skeleton) | Throughput: the chart and its tile, and Arrivals, which the tile compares with. Brings the module folder, the compression answer and the pattern every later chart follows | L |
| **A2** | WIP over time, items in progress, Total Work Item Age, predictability | M |
| **A3** | Cycle Time and Work Item Age: scatterplot, percentiles, outliers, named Cycle Times, SLE, age per state | L |
| **A4** | Process behaviour charts and the charts over time | M |
| **B1** | Time per state with its drill-down, flow efficiency, blocked items and their history | M |
| **B2** | Feature sizes and estimates | M |
| **B3** | What only a leaf unit has: Features in progress and worked on, SLE risk, forecast inputs. Then the old service goes and all REST addresses are marked deprecated | M |

## Wave: DISCUSS / Not in this Story

Charts in reports (#6299); new metrics or metrics added to a level; the forecasts themselves and other modules; removing REST (#6969);
any change of a chart's look.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. The unit read guard of ADR-301 on every new field. What a reader may not open inside a list stays hidden (P8) |
| Lighthouse-Clients CLI / MCP | None. REST stays for them until #6969 |
| Website marketing surface | N/A, because users see no change |
| Context map (ADR-270) | Flow metrics. No new concept, term or domain event. Whether the lists need a new edge (estimates, forecasts, readable units) is for DESIGN |
| UI surface (ADR-271) | N/A, because no screen moves |
| Improvement backlog | #6378 comes first and is in progress. #6380 does not touch this module's answers. The Epic's own check (2026-12-23) found nothing else |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-26)

Records: ADR-304 (a chart stands alone) and an amendment to ADR-301 (compression). Designed against the #6378 branch at `dcbbd0701`;
names from its unfinished slices (B2 to B4) are checked again before DELIVER.

| # | Decision | Why |
|---|---|---|
| D1 | **One entry per question about time**: `Unit.flowMetrics(from, to)` for a range and `Unit.flowMetricsOn(day)` for a single day. Every metric is a field below one of them | The access check and "start is after end" each sit in one place instead of in 60 methods |
| D2 | A range that starts after it ends, and a drill-down without a state, are errors with the code `invalid-request`, not refusals in the answer | The app never sends them. Same choice as X2 of #6970 |
| D3 | **A metric a level does not have is a field that answers null.** Null means "not available on this level", an empty list means "nothing in this range". The Metrics tab keeps its list of which widget a level has and asks nothing for the others | One set of fields for every level (G3, G4). Deciding by the answer would show a spinner and then take the tile away |
| D4 | **One row type, `FlowItem`**, for the items of every level. It says whether the row is a Feature. `size`, `owningUnitName` and forecasts are filled for Features on every level and null for Work Items. On a leaf unit, `size` is that unit's own share of the Feature, as today | Today two DTOs per answer say the same thing. Leaf units show Features too, in their size chart and Features in progress |
| D5 | **An answer over days lists each item once** and per day only the ids. The frontend rebuilds today's shape from it | WIP over time repeats an item for every day it was open; that is the largest answer |
| D6 | The forecasts of an item are a field that **Forecasting adds to `FlowItem` by name**, loaded for all rows at once. It reads its row through `IFlowItemKey` in Flow metrics' `Contracts`, which gives the Feature's id or none. Without one the answer is null | Flow metrics may not depend on Forecasting (its list of allowed edges is empty and stays so); Forecasting may use Flow metrics' Contracts. Work Items and Features are numbered separately, so an id alone would give Work Item 42 the dates of Feature 42 |
| D7 | Process behaviour charts and estimate against Cycle Time **bring the items behind their points** | Today a click on a point looks the item up in the answers of other charts, so such a chart cannot stand alone |
| D8 | **What the controllers work out moves into the module first**, behaviour-free: blocked, staleness, estimate, the day an age counts to, blackout days, readable units. One `FlowItemReader` in `Application` answers the rows; REST and GraphQL both use it | It exists twice today, once per controller, and would exist three times |
| D9 | Several metrics in one request must work. A1 pins it with a request that asks for many at once | Fields of a query may run at the same time, and one database context does not allow two reads at once. By the library's default each field gets services of its own; the test proves it for ours |
| D10 | A GraphQL answer is compressed **only when every field asked for is marked as safe to compress**; a change never is | See "Compression" |
| D11 | The unused REST read `started` of a Portfolio gets no GraphQL field | The frontend never calls it; `arrivals` is the same answer |

### Schema (shape, not every field)

```graphql
type Unit {
  flowMetrics(from: LocalDate!, to: LocalDate!): FlowMetrics!
  flowMetricsOn(day: LocalDate!): FlowMetricsOnDay!
  sleRisk: [ItemSleRisk!]                    # null: not on this level. No dates, it is about today
  forecastInputCandidates: ForecastInputCandidates
}
type FlowMetrics {
  throughput(view: ThroughputView = UNFILTERED): ItemsPerDay!
  arrivals: ItemsPerDay!
  workInProgress: ItemsPerDay!
  cycleTimes(definitionId: Int): CycleTimes!       # items, percentiles, outliers
  processBehaviour(metric: ProcessBehaviourMetric!, view: ThroughputView = UNFILTERED): ProcessBehaviour
  featureSizes: FeatureSizes
  ...                                              # comparisons, time per state, efficiency, over time
}
type ItemsPerDay { total: Int!  days: [DayOfItems!]!  items: [FlowItem!]!  blackoutDays: [Int!]! }
type DayOfItems { itemIds: [Int!]! }
```

`ThroughputView`, `ProcessBehaviourMetric`, `StateCategory`, `BaselineStatus`, `SpecialCause` and the reasons of staleness are enums. A
state name stays a string, because users choose it. A unit without a throughput filter answers `FILTERED` like `UNFILTERED`, as today.

### A chart that stands alone (F8)

```text
report or Metrics tab ──► <Chart unit window />
                             │  useThroughputChart(unit, window)
                             │    ├─ reads: throughput, arrivals      (shared, one request per answer)
                             │    └─ gives: status, body, header, trend, View Data
                             └► a frame: WidgetShell on the tab, another one in a report (#6299)
```

- **Chart = a hook and a body.** The hook names the reads it needs and works out everything the frame shows. Body and frame fetch nothing.
- **A read = one question to the server**, in one file with its fields, keyed by unit, range and choices. Two charts that need the same
  answer share one request, as today. A query per chart would ask for the items in progress eight times.
- **The unit** arrives as a small `ChartUnit`: its key, last update, words, limits, SLE, doing states, named Cycle Times. The Metrics
  tab builds it from the unit it already has.
- **Switching categories asks nothing again.** Answers are forgotten once nobody uses them, and today the one hook keeps those of every
  category opened so far. So a chart also lists its reads for a given unit and range, and the dashboard keeps the reads of all visited
  categories in use. A chart that comes back must also not ask on mounting (`refetchOnMount: false` on the reads), because an answer
  counts as old at once. A test switches away and back and counts the requests.
- **Outside the tab**, `useChartUnit(unit)` builds the `ChartUnit` from the unit's existing read. The blackout periods are a read like any
  other. So a unit and a range are enough (F8). A1 delivers it, and its test renders the chart with nothing else.
- `useMetricsData`, `widgetNodes`, `categoryMetadata`'s list of what each widget fetches, and `workItemLookup` disappear step by step.
- **While the move runs**, a chart that has not moved keeps the old hook. A read both kinds need stays in one place: the old hook takes
  the moved answer from the new read, so nothing is asked twice.

### Compression (F5)

REST compresses only `GET`, on purpose: if an answer holds a secret beside text an attacker can choose, its compressed size gives the
secret away (BREACH). GraphQL uses `POST`, so nothing is compressed. The rule for GraphQL becomes: **uncompressed, unless every field asked for is marked as safe
to compress.** The mark is an attribute, put there by hand as `[UnitRead]` is, on every field a module adds to a type by extension: on
`Query`, on `Unit`, and on nested types such as `FlowItem`. The plain properties of a type follow the field that answers it. The
GraphQL address tells the compression provider once the answer is known. So a later field with a secret or log text stays uncompressed
without anyone thinking of it, and ADR-301 rule 12 holds. A change is never compressed. In this Story the fields of Flow metrics
get the mark, and with them `Query.unit` and `FlowItem.forecasts`, which their queries pass through. None of them holds a secret. The Standalone app accepts requests from any site, so the mark is what protects there, not
the JSON-only address. A1 measures the largest answers on the demo data before and after.

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| `IUnitMetrics`, `IUnitSizeMetrics`, `IUnitThroughput`, `ISleRisk`, `IWorkOnFeatures`, blocked history, over-time history | REUSE | #6378 made them one per metric for any unit |
| `[UnitRead]`, unit lookup, schema file test, `askGraphQl`, `ServicePortHarness` | REUSE | From #6960 |
| Row logic in the two metrics controllers and `TeamFeatureSizeMetricsController` | EXTEND (move) | D8 |
| `useMetricsQuery` (keys, previous answer while loading, no caching) | REUSE | It already gives F4 and P7 |
| `WidgetShell` and its loading and failure looks | REUSE | No new look |
| Chart components in `components/Common/Charts` | REUSE (move) | They already take plain data. Charts of Deliveries stay where they are |
| `BreachSafeResponseCompressionProvider` | EXTEND | D10 |
| `FlowItem`, `FlowItemReader`, `ItemsPerDay`, the reads, `ChartUnit` | CREATE_NEW | Nothing answers rows for any level or lets a chart name its data |
| `MetricsService.ts`, `TeamMetricsService`, `ProjectMetricsService`, `models/Metrics/*` | REPLACE | By the reads and generated types; gone in B3 |

## Wave: DESIGN / Boundaries

- **Contexts (ADR-270):** Flow metrics. New edge: Flow metrics → Access, for the guard attributes and the readable units in its
  `Contracts` only, as Organisation set-up already has. Forecasting's schema part names `FlowItem` by text, which is no code edge. A1
  updates ADR-270 and `ARCHITECTURE.md` section 4.
- **Frontend:** `src/modules/flow-metrics` with `reads/`, `charts/` and `dashboard/`, and one public entry. The forecast view and the
  backtest use that entry.
- **UI surface (ADR-271):** unchanged, the Metrics tab of a unit.

## Wave: DESIGN / Looks

No new screen and no changed look, so no sketch to approve. Each chart keeps its loading look (dimmed under a spinner, or a lone spinner)
and its could-not-load message. The page of a unit one may not read stops with its own message before any chart asks.

## Wave: DESIGN / Slices

Every slice starts with behaviour-free commits: move the row logic (D8) and the frontend files it needs.

| Slice | Delivers | Rigor (accepted, 2026-12-26) |
|---|---|---|
| **A1** | Throughput chart and tile and Arrivals (the tile compares both), stand-alone, on any level. `flowMetrics`, `FlowItem`, `ItemsPerDay`, `ChartUnit`, compression, D9 | `thorough` |
| **A2** | WIP and its age over time, the flow diagram, items in progress (WIP, stale, aging chart), predictability | `standard` |
| **A3** | Cycle Time scatterplot, percentiles, outliers, named Cycle Times, SLE share, Work Item Age percentiles, age per state | `thorough` |
| **A4** | Process behaviour charts with their items (D7), load balance, the three charts over time | `standard` |
| **B1** | Time per state with drill-down and choices, flow efficiency, blocked items and history | `standard` |
| **B2** | Feature sizes, estimates, work distribution | `standard` |
| **B3** | Features in progress and worked on, SLE risk, forecast inputs, backtest. The old hook and services go; all 79 REST addresses are marked deprecated | `standard` |

The aging chart and the WIP tile in A2 need reads of A3 (percentiles) and B3 (SLE risk). They take them from the old hook until then, so
these two stand alone only once B3 is done.

### Where every REST read goes

"Range" is `flowMetrics(from, to)`, "day" is `flowMetricsOn(day)`. A comparison is the field `comparison` beside its metric.

| REST read | GraphQL field | Slice |
|---|---|---|
| `throughput`, `throughputInfo` | range: `throughput(view)`, `throughputComparison` | A1 |
| `arrivals`, `arrivalsInfo` | range: `arrivals`, `arrivalsComparison` | A1 |
| `started` | none (D11) | |
| `wipOverTime`, `wipOverviewInfo` | range: `workInProgress`, `wipComparison` | A2 |
| `wip` | day: `itemsInProgress` (with staleness, blocked since, state on that day) | A2 |
| `totalWorkItemAge`, `totalWorkItemAgeInfo` | day: `totalWorkItemAge`; range: `totalWorkItemAgeComparison` | A2 |
| `multiitemforecastpredictabilityscore`, `predictabilityScoreInfo` | range: `predictability(view)`, `predictabilityComparison` | A2 |
| `cycleTimeData`, `cycleTimePercentiles`, `cycleTimePercentilesInfo`, `cycleTime/outliers` | range: `cycleTimes(definitionId)` with `items`, `percentiles`, `comparison`, `outliers` | A3 |
| `withinSleInfo` | range: `withinSle` | A3 |
| `workItemAgePercentiles` | day: `workItemAgePercentiles` | A3 |
| `ageInStatePercentiles` | range: `ageInStatePercentiles` | A3 |
| the six `.../pbc` | range: `processBehaviour(metric, view)` with `items` | A4 |
| `percentiles-over-time` | range: `percentilesOverTime(metric, horizon)` | A4 |
| `process-behavior-over-time` | range: `processBehaviourOverTime(metric)` | A4 |
| `within-sle-over-time` | range: `withinSleOverTime(horizon)` | A4 |
| `cumulativeStateTime`, `/items`, `/candidates` | range: `timePerState(itemIds, definitionId)`, `timeInState(state, itemIds)`, `timePerStateCandidates` | B1 |
| `flowEfficiencyInfo` | range: `flowEfficiency` | B1 |
| `blockedCountHistory`, `blockedItemsAtDate` | range: `blockedCounts`; day: `blockedItems` | B1 |
| `allFeaturesForSizeChart`, `sizePercentiles`, `featureSizePercentilesInfo` | range: `featureSizes` with `items`, `hiddenCount`, `percentiles`, `comparison` | B2 |
| `featureSizeEstimation`, `estimationVsCycleTime` | range: `sizeAgainstEstimate`, `estimateAgainstCycleTime` with `items` | B2 |
| `featuresInProgress`, `featuresWorkedOnInfo` | day: `featuresInProgress` with `items`, `hiddenCount`; range: `featuresWorkedOnComparison` | B3 |
| `sleRisk`, `forecastInputCandidates` | on `Unit` itself, no dates | B3 |

`FlowItem` holds what the screens read today: the fields of `WorkItemDto`, tags and additional fields (for the throughput filter), and for
Features size, owning unit and forecasts. A chart's read asks only for the ones its body and its item list show.

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, no web host. One row per promise, on a leaf unit and on an upper unit.
- **Same numbers (P1):** `metrics-answers-compare`, which #6378 used, compares REST before and after each slice, which covers D8. A test
  per read compares the GraphQL answer with the REST answer on the demo data; it goes when REST goes.
- **Guard tests:** the existing ones cover access and names. New: a real Flow metrics query is compressed, and the same query
  with one unmarked added field is not (D10).
- **Frontend:** a chart's rules are tested on its hook or a function (`.test.ts`); one or two component tests prove the wiring; one test
  renders a chart outside the Metrics tab.
- **Formal model:** not used. No new state, order or concurrency; late answers are covered by the existing keyed queries.
- **E2E:** 21 specs, 4 page objects and 1 helper name a `/metrics/` address (counted by text, not read one by one). The slice that moves a
  chart makes those that wait for a REST answer wait for `data-widget-status="ready"`.

### Slow tests in the area (CI run 51261936979 of 2026-12-23)

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| A1 | `MetricsEndpointIntegrationTest` | 4 | 13.9 s | Read first; move to the service port, keep one row as wire contract if it needs a host |
| A2 | `Staleness.Slice01ServerMarksStaleTest` | 21 | 14.9 s | Service port, on `FlowItemReader` |
| A2 | `Staleness.Slice01StaleSignalTest` | 6 | 6.2 s | Service port |
| A3 | `CycleTimeDefinitionValidityIntegrationTest` | 6 | 5.7 s | Only the rows that read metrics; the rest is a setting |
| A4 | `PercentilesOverTime.Slice03bDateRangeTest` | 22 | 12.6 s | Service port |
| B1 | `BlockedItems`: `Slice08BlockedDrilldown`, `Slice01RuleBasedBlocked`, `Slice03HistoricPortfolioBlockedCount`, `Slice04PortfolioBlockedDrillThrough`, `Slice04BlockedStaleness`, `Slice02BlockedDuration`, `Slice03BlockedTrend` | 38 | 25.4 s | Service port |
| stay | `Story6084TheFillRunsEverywhere`, `Slice07WhereTheLimitsActuallyMoved`, `Slice09TheFillShipsOptIn`, the two demo backfill classes, `Slice02FeatureBlockedCapture`, `Slice05PredefinedField` | 35 | 70.6 s | Their subject is the background fill, the recording or a setting, not an answer |
| all | `BaseMetricsView.loading.test.tsx` | 137 | 13.5 s | Each slice takes its charts' rows to the chart's hook |
| all | `BaseMetricsView.test.tsx` | 157 | 6.8 s | Same |
| all | `useMetricsData.test.ts` | 110 | 3.0 s | Goes with the hook, row by row |
| B1 | `BaseMetricsView.cumulativeStateTimeDialog.test.tsx` | 6 | 2.2 s | To the chart's hook |
| B3 | `TeamMetricsView.hiddenFeatures.test.tsx` | 15 | 2.9 s | To the chart's hook |

The slow `TeamForecastView.realityCheck.*` files test the reality check, which does not change here.

## Wave: DESIGN / Risks

1. **#6378 is not finished.** B2 to B4 may rename what this design names. Before DELIVER: a check against its merged code.
2. **A number changes in a move nobody sees.** The two comparisons under Tests run in every slice.
3. **Two ways at once.** Between slices the tab has moved and unmoved charts. The shared-read rule keeps requests at one per answer.
4. **Hot Chocolate's cost limit** may refuse a wide question. A1 asks for the widest one on purpose and sets the weights.
5. **The bridge outlives the Story** if part B stalls. B3 deletes it, and #6299 waits for the whole Story.

## Wave: DEVOPS (2026-12-26)

- **Platform risk:** one change, compression of GraphQL answers (D10). Same process, port, database and secrets; no migration. The
  existing switch `ResponseCompression:Enabled` turns it off without a release.
- **Rollback:** the previous release. REST stays, so an old browser tab keeps working during an update.
- **What to watch:** answer size and time of the Metrics tab before and after A1, on the demo data, in the slice record.
- **Pipeline:** no new stage. The schema file and the generated types are already part of every build.
- **OpenAPI contract (ADR-297):** marking 79 addresses deprecated changes `openapi/v1.json`; it is no breaking change. B3 does it once.
- **Usage data:** N/A, because users see no change. The existing events of the Metrics tab come from the browser and stay.

## For Epic #6299

Asked for by the design of #6299 (2026-12-26): `FlowItem` carries the tags and additional field values by definition id; every read has a
print mode that always asks the server; a chart's hook and body take their settings (lines, outliers, what its own selector chose) from outside; the names of parents are a read of
their own.

A report places a chart by giving it a unit and a range. Its print page may
use the reads that needs, `useChartUnit` and the blackout periods included (ADR-305), and #6299 decides which settings are stored.

## Wave: DESIGN / Review (2026-12-26)

An independent review took two rounds. Its findings of both are worked in above; the last two (the mark on every added field, no asking
on mounting) were applied as the reviewer proposed and not reviewed again. One point was withdrawn by the reviewer: it said an upper unit's predictability score is asked for a single day. On the #6378 branch
`PortfolioMetricsController` passes the start and the end, as for a leaf unit.

## Before DELIVER

The maintainer accepted the design, ADR-304, the compression rule and the rigor per slice on 2026-12-26. DELIVER starts when #6378 is
merged and the maintainer says so. First a short check of the names and tests in this file against the merged code.

## Wave: DELIVER / Decisions and corrections

Wins over what stands above.

| # | Decision of the maintainer | When |
|---|---|---|
| V1 | AFK mode. Each slice ends with refactor, review and its own mutation run, and is pushed on its own with CI watched | 2026-12-27 |
| V2 | When `origin/main` moved before a push: merge it if possible, rebase if not. Both stacks are built again before the push. A conflict that is not trivial is a stop | 2026-12-27 |
| V3 | The heavy runs of Epic #6707, which runs in parallel in the main checkout, go first | 2026-12-27 |
| V4 | The rule that hides the names of units a reader may not know (`UnitsOpenToReaderLookup`, `UnitsOpenToReader`, `OutlookReasonDto`) must belong to a module and does not stay in `API`. It moves in this Story. Answers O1 and replaces D16 of the design record, which left it in `API` | 2026-12-27 |
| V5 | The review of the whole of part A runs on `sonnet`, not on `haiku`. Both reviews of A2 on `haiku` left many questions unjudged | 2026-12-27 |
| V6 | The AFK run goes on through part B: after part A is green, its own nwdes feature is created and B1 to B3 are delivered, then it holds | 2026-12-28 |
| V7 | Refactor, review and mutation run stay per slice. The full gates, E2E, the push and the CI run come in four batches: A3; A4 with the final gates of part A; B1 with B2; B3 with the final gates of part B. Changes the push half of V1 | 2026-12-28 |
| V8 | B3 is cut in two. **B3, the last charts:** Features in progress and worked on, SLE risk, forecast inputs, the backtest. **B4, the old way goes:** the bridge, the old hook and services are deleted and the REST addresses are marked deprecated. Both go out in the last batch of V7 | 2026-12-28 |
| V9 | Part B may start beside A4, in its own worktree: design and the tests of B1. The craft of B1 starts only once A4 is pushed | 2026-12-28 |
| V10 | No review window after A4 | 2026-12-28 |

**Check against the merged code of #6378 (2026-12-27).** The 79 reads and the services this design names are there under these names. Corrections:

- `CycleTimeDefinitionValidityIntegrationTest` is gone; #6378 moved it. A3 has no slow backend test left on the list.
- `MetricsEndpointIntegrationTest` (A1) checks the operations endpoint, not an answer of this module. It stays as it is.
- The other slow backend classes of the list still start a host and stay planned for the slice named there.

The two nwdes features are `story-6963-a-flow-metrics-on-graphql` (A1 to A4, there S1 to S4) and `story-6963-b-flow-metrics-on-graphql` (B1 to B3).

### Design record of part A (2026-12-27)

`architecture.md` of `story-6963-a-flow-metrics-on-graphql`. All of D1 to D11 are kept, apart from the open question below.

**Answered by V4 (2026-12-27).** The host's reading of V4: the lookup and the names go to Access, the reason text to Forecasting, as
behaviour-free first commits of A2. The design of A2 is corrected before its tests are written. The question was:

| # | Question | Accepted design | Proposal of the design record |
|---|---|---|---|
| O1 | Where does the rule live that hides the names of units a reader may not know? | D8: it moves into Flow metrics, with the rest of the row logic | It stays in the API and is asked through a port of Forecasting, `IOutlookForReader`. About 40 files use the rule, and no row of Flow metrics needs it; only the forecast on a Feature does |

**Choices of the design record** (engineering, open to revision)

| # | Choice | Why |
|---|---|---|
| X1 | `flowMetricsOn(day)` starts in A2, not in A1 | A GraphQL type cannot be empty, and A1 has no metric of a single day |
| X2 | The reads get `retryOnMount: false` beside `refetchOnMount: false` | Otherwise a failed read is asked again on every change of category |
| X3 | Load balance gets no field of its own | It is built from the WIP, age and process behaviour reads |
| X4 | An unknown named Cycle Time answers `not-found`, a wrong horizon of the history `invalid-request` | The same refusals as REST, in the words of D2 |
| X5 | The oracle of A1 makes one edit to `GraphQlAtThePortTest.cs`: it registers the module and opens the seed to other fixtures | Later slices then leave that file alone |
| X6 | New edge Forecasting to Access, contracts only, in A2 | The forecast on a row names units, so it has to know who asks. Confirmed when the design of A2 followed V4 |
| X7 | Archived Deliveries still word their stored names through the REST shape in API | Their read path may not depend on any module. Which names are shown is decided in Access all the same |
| X8 | Three staleness types count as shared in the catalogue of the shared kernel | Flow metrics now judges staleness in its row; the catalogue has to say who uses a type |
| X9 | Forecasting loads the forecasts of a list with a data loader, not with a batch resolver | The GraphQL library refuses a batch resolver on a field that another module adds at run time. The result is the same: one read for the whole list |
| X10 | The schema of A2 uses the shared `PercentileValue`, and staleness carries no "since" | One type for a percentile is enough, and no chart shows the "since" |
| X11 | The results of the predictability score come sorted by their value | A list in a GraphQL answer has an order; the REST answer was a set of pairs without one |
| X12 | The tile for the total age keeps its own component | The shared one would add a number per day that the tile does not show today |
| X13 | The REST methods in `MetricsService.ts` that nobody calls any more stay until B3 | They go together with the old services. Until then the test helper answers through them |
| X14 | A named Cycle Time a unit does not have is not refused: its items and percentiles are empty, and there is no outlier limit. Replaces the "unknown named Cycle Time" half of X4 | X4 said "the same refusals as REST", but REST refuses nothing here. A refusal would turn an empty chart into a "could not load" one, which F1 forbids |
| X15 | A named Cycle Time of an item also carries its end date | The scatterplot places the dot by it |
| X16 | The scatterplot and the percentile tiles keep their drawing component in `components/Common/Charts`, as the aging chart did in A2 | Moving them brings nothing |
| X17 | A value beside a tile's own number (a trend, the list behind the share within the SLE) stays away until it belongs to the current range | P7: an answer of an earlier range never appears under the current one. The list behind the share within the SLE did show the older items before this Story; that was a mistake, not a look to keep. Confirmed by the maintainer on 2026-12-28 |
| X18 | `ProcessBehaviourReader` may name every process behaviour metric, beside the writer of the recorded days | The rule keeps recorded and rebuilt days on the same metrics. The reader picks the calculation for one asked metric and records nothing |
| X19 | The history of the limits answers nothing (null) for the size of the items on a leaf unit, where REST answers an empty list | The decision that a metric a level does not have is null wins. The tab of a leaf unit never asks for it, so no reader sees a difference |
| X20 | Only the share within the SLE over time refuses a horizon. The percentiles over time refuse nothing but a range that starts after its end | That is what REST does; the design assumed a refused horizon for both |
| X21 | View Data of the process behaviour chart of the Feature size lists only the Features the chart draws, like the other five charts. Until now it listed all Features of the size chart, also open ones and ones without a size | The maintainer, 2026-12-28: "keep like this, makes sense". A wanted difference from REST; the size chart keeps its own list |
| X22 | Time per state combines picked items and a named Cycle Time. Until now the picked items were ignored once a Cycle Time was chosen | The maintainer, 2026-12-28: "make it work properly". A wanted difference a user can see |
| X23 | The unit a chart is given carries no Feature size target, although the design of B2 names one | The old hook worked the target out, but no chart, tile or list ever read it. Nothing a user sees is lost |
| X24 | The entry of the module exports the pieces of B3 as `SleRiskTile`, `FeaturesWorkedOnTile`, `AgingChart` and `WipTile`, each given a unit and a range | The design names only their hooks. The names follow the charts of B1 and B2 |
| X25 | B4 may also edit the set-up of the part B oracles that name what it deletes: MetricsTabTimeAndBlocked, MetricsTabSizeAndEstimates, MetricsTabLeafUnitMetrics and LeafUnitMetricsOutsideTheTab | The design allows this for the four files of part A only, but these four use the same service in their set-up. No check changes: where a test calls the old service to prove that a REST request would be seen, it sends that request itself. An independent reviewer approves the edits |
| X26 | While the SLE risk is on its way, the aging chart and the tile of the Work Items in progress say they are loading: their items are in sight, dimmed under the spinner. When the risk cannot be loaded, they show their items without it | Found by the review of B3. The design let a late risk read as "no risk", which breaks the rule that an answer on its way never looks like an empty one, and changed what readers see today. Taken in AFK mode, open to the maintainer |

**Corrections to the plan**

- After a range change, a category somebody returns to must show the dimmed picture under a spinner, as today, never a lone spinner. The
  design record names this as a risk; F1 forbids it, so A1 keeps today's look and a test pins it.
- `Slice01StaleSignalTest` tests the refresh signal, not an answer. It stays.
- The cost limit per request and the services per field are read from the library's documentation, not tried. A1's oracle asks the widest
  request at once and so proves both.

### Finalize checklist of part A (A1 to A4, 2026-12-28)

The Story is finalized with part B; its evolution record is written then. These are the answers for part A.

| Item | Answer |
|---|---|
| Maintainer decisions | Checked in the code one by one by the review of the whole part (D1 to D11, X1 to X21, V4): all kept. Two wanted differences a user can see: X21, and X17, which hides a value of an earlier range |
| Docs prose | `docs/concepts/api-versioning.md` says that the web app reads most of the Metrics tab over GraphQL. No other page describes something that changed: no page said what View Data of the Feature size process behaviour chart lists |
| Screenshots | N/A, because no chart looks different |
| Demo data | N/A, because no data is new |
| Website assets | N/A, because no picture changes |
| Clients (CLI, MCP) | N/A, because every REST address answers as before |
| Context map, `ARCHITECTURE.md` | ADR-270: the edge Forecasting to Access. `ARCHITECTURE.md`, the GraphQL band: the flow metrics of a range and of a day |
| Usage-data event | N/A, because users see no change (DEVOPS) |
| Expensive tests in the area | Moved or deleted with their proof elsewhere: `Slice01ServerMarksStale` (A2), `Slice03bDateRange` (A4, no host any more). Stay with a reason: `MetricsEndpointIntegrationTest`, `Slice01StaleSignalTest`. Frontend tests declared: `BaseMetricsView.loading` 83 to 61, `BaseMetricsView` 143 to 75, `useMetricsData` 46 to 29; the rest goes with part B |
| Mutation | Per slice, in `story-6963-a-flow-metrics-on-graphql/mutation/results.md` |
| Release notes | N/A; written at /release |
