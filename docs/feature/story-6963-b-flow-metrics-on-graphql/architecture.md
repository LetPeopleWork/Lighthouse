# Architecture brief: story\-6963\-b\-flow\-metrics\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Part B repeats the part A pattern unchanged: GraphQL fields by type extension in Modules/FlowMetrics/Adapters/GraphQl, each with [Cost(10)] and [SafeToCompress]; calculations stay in IUnitMetrics, IUnitSizeMetrics, IWorkOnFeatures, ISleRisk, IBlockedHistoryQuery; rows come from ItemListReader/FlowItemReader, which REST and GraphQL both use. In the web app one reads/<name>Read.ts per question, a use<Chart> hook per chart under charts/, a row in dashboard/movedWidgets.ts, retryOnMount and refetchOnMount false. Rules D1-D11 and X1-X21 of the Story stay.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
Older tab tests are fed by the shared helpers tests/flowMetricsFromService.ts and HeldMetricsService.ts, which the acceptance designer edits; they are no slice support. Production code keeps nothing alive for a test. No approved oracle is edited, except the part A MetricsTab*.test.tsx: S3 the fake of the MetricsTabCycleTimes aging row, S4 the set-up of all four. Those edits are by the acceptance designer, never the crafter, change no check, and are approved by an independent reviewer before craft.
```
Governed slices: S1, S2, S3, S4

#### D3

```text
Checkers: no formal model (read-only answers, no new state, order or concurrency). Types: C# records and enums plus the committed schema and generated TypeScript types. Property testing: not used; the domains are the existing calculations, unchanged, so example comparisons of GraphQL against REST on one seeded unit per level falsify the laws.
```
Governed slices: S1, S2, S3, S4

#### D4

```text
Every new test of part B answers GraphQL with its own fake and samples and imports no metrics helper or service, so S4 can change the helpers inside without touching a part B oracle.
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
No change for the reader on any level. Read-only: no mutation, permission, migration, usage event or new dependency edge; Flow metrics uses Access Contracts only and never Forecasting. openapi/v1.json changes only in S3. No new S107 suppression; split a class instead. No new name says Team or Portfolio. Inputs are validated as REST validates them: start after end and a blank state are invalid-request; list sizes and name lengths have no bound, as today.
```
Governed slices: S1, S2, S3, S4

#### K2

```text
Nothing changes for the user (maintainer, 2026-12-26)
```
Governed slices: S1, S2, S3, S4

#### K3

```text
Charts stand alone: each brings its own query, loading look and failure look (maintainer, 2026-12-26)
```
Governed slices: S1, S2, S3, S4

#### K4

```text
A chart that moved has no switch back to REST. Its REST addresses stay until all modules have moved (maintainer, 2026-12-26)
```
Governed slices: S1, S2, S3, S4

#### K5

```text
The rules of the design, D1 to D11 in feature-delta.md of the Story, are accepted (maintainer, 2026-12-26)
```
Governed slices: S1, S2, S3, S4

#### K6

```text
A value of an earlier range stays hidden beside a current number (maintainer, 2026-12-28)
```
Governed slices: S1, S2, S3, S4

### Reuse

None.

### Impact

None.

### Agreement

schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Producer

Migrated

```text
Adds fields only.
```

schema\.graphql

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

Consumer

Migrated

```text
New reads name new fields; existing documents stay valid.
```

### Not applicable

None.

### Boundaries

None.

### Observations

```text
Schema answer of a unit for one range or day, and the refusal code
```

GraphQL response

```text
how often the server calculated or read the database
```

```text
What a chart shows and which queries it posts
```

rendered DOM and captured requests

```text
answers that render alike
```

### Equality

GraphQL answer against REST answer

```text
Same numbers, same item ids in the same order where REST orders them, same null or empty; field names and date spelling may differ.
```

### Constructors

FlowMetricsOfRange\.Of

\(UnitId\, DateOnly from\, DateOnly to\) \-\> FlowMetricsOfRange or invalid\-request

### Laws

#### L1

```text
For one unit, range and choice a new GraphQL answer equals the REST answer field by field.
```

Refinement

Adapter

FlowMetrics\.Adapters\.GraphQl

##### Treatment

Finite

###### Cases

```text
a leaf unit
```

```text
an upper unit
```

```text
a range with no items
```

```text
The calculations are unchanged; the cases are the levels and the empty range.
```

##### Evidence

None.

#### L2

```text
A metric a level does not have answers null; a range with nothing in it answers an empty list.
```

Invariant

Adapter

FlowMetrics\.Adapters\.GraphQl

##### Treatment

Finite

###### Cases

```text
each level-only field on the other level
```

```text
an empty range
```

```text
The calculations are unchanged; the cases are the levels and the empty range.
```

##### Evidence

None.

### Refuted

```text
Every chart choice can be answered by one query per chart that holds all its reads.
```

```text
Lists asked only on opening and answers shared between charts need separate keys.
```

```text
Opening the time-in-state dialog would ask the bar chart data again.
```

```text
Self-falsification: changing only the shared helpers keeps every part A oracle valid once the services go.
```

```text
Oracles name a service type and pass a service prop, and tsc builds tests.
```

```text
The four MetricsTab part A files import IMetricsService and pass metricsService.
```

```text
Self-falsification: moving a read cannot touch a frozen test.
```

```text
A frozen test holds an answer over REST and feeds GraphQL from its own fake.
```

```text
MetricsTabCycleTimes holds getSleRisk, which moves in S3.
```

```text
Self-falsification: the time-in-state rows need their own item type.
```

```text
Days can stand beside the one row type.
```

```text
{ item: FlowItem, days }
```

### Claims

#### C1

```text
L2: null means the level lacks the metric, empty means nothing in the range
```

```text
an upper unit shows an empty chart or tile for a metric it does not have, or a leaf unit loses one
```

the GraphQL field resolver

```text
a unit of either level and a range
```

a nullable field resolved by the unit kind

the chart hook and the generated types

```text
each level-only field asked on the other level answers null; an empty range answers a list without rows
```

```text
a resolver returning an empty list for the wrong level; the oracle row per level-only field fails on it
```

### States

Excluded

```text
A flowMetrics value whose start is after its end
```

FlowMetricsOfRange

Admitted

```text
A chart waiting, loaded, or failed on its own, with the previous answer only dimmed under a spinner
```

useMetricRead

### Models

None.

### Closure

```text
reading the moved metrics
```

Safety

Pass

DesignedNotBuilt

```text
[UnitRead] refuses before existence; FlowMetricsOfRange.Of refuses an inverted range; a blank state is refused at the field.
```

##### Evidence

None.

```text
every new read
```

Inhabitation

Pass

DesignedNotBuilt

```text
Admitted unit and range reach an existing calculation through MeasuredUnits.
```

##### Evidence

None.

```text
every new read
```

PublicReachability

Pass

DesignedNotBuilt

```text
Query.unit -> flowMetrics / flowMetricsOn / Unit field -> read -> hook -> widget on the Metrics tab and outside it.
```

##### Evidence

None.

```text
reads
```

Liveness

Pass

Indeterminate

```text
Not applicable: one bounded request and response, no waiting protocol.
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
A new Unit or FlowMetrics field added without [SafeToCompress] or [UnitRead]
```

```text
No numbers for a unit one may not read; no secret compressed
```

```text
an unmarked answer is sent uncompressed
```

```text
an unguarded Unit field
```

```text
AccessModuleBoundariesArchUnitTest lists guarded Unit fields
```

crafter

### Architectural tests

#### T1

```text
Flow metrics keeps its allowed edges and layout with the new fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~FlowMetrics&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T2

```text
The committed schema file matches the server schema the generated types are built from
```

Lighthouse\.Frontend\/schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

```text
O1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TimePerStateFields\.cs

Create

```text
time per state, time in a state and candidates, with their types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowEfficiencyFields\.cs

Create

```text
flow efficiency of the range
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/BlockedFields\.cs

Create

```text
blocked counts of a range and blocked items of a day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Extend

```text
rows of the blocked items of one day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
register the new schema types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
takes blocked rows from ItemListReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
takes blocked rows from ItemListReader
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
new fields
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/timePerStateRead\.ts

Create

```text
time per state, drill-down and candidates
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowEfficiencyRead\.ts

Create

```text
flow efficiency
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts

Create

```text
blocked counts and blocked items of a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx

Create

```text
chart, drill-down and choices stand alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/flowEfficiency\/useFlowEfficiencyTile\.tsx

Create

```text
tile stands alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx

Create

```text
tile and history stand alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Extend

```text
wait states and state mappings
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
four widgets move
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Extend

```text
drops their reads
```

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/BlockedItemsOverTimeChart\.tsx

Extend

```text
takes a loader for the clicked day
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
drops choice and drill-down state
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
moved widgets no longer drawn here
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
drops their fetch keys
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/TimeAndBlockedOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TimeAndBlockedOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test TimeAndBlocked
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/TimeAndBlockedOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabTimeAndBlocked\.test\.tsx

None.

None.

#### Public oracle

```text
Ask a leaf and an upper unit over GraphQL for time per state (also with chosen items and a named Cycle Time), time in one state, candidates, flow efficiency, blocked counts and blocked items of a day; render the four charts with only a unit and a range and on the Metrics tab.
```

```text
Numbers and rows equal REST; blank state or inverted range is invalid-request; no access is refused without numbers; lists and drill-down are asked only when opened; a failed chart leaves the others.
```

```text
A differing number or row, a REST request from a moved chart, a drill-down query before opening, or the previous choice shown as current.
```

##### Promises

P1

P2

P3

P4

P5

P6

P10

#### Prefactoring

```text
Move the blocked-row construction of both controllers into ItemListReader so the GraphQL field calls it.
```

```text
REST blockedItemsAtDate answers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BlockedItems

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BlockedItems&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
FlowMetrics.timePerState(itemIds, definitionId): states {state, workflowOrder, totalDays, completedContributionDays, ongoingContributionDays, itemCount, completedItemCount, ongoingItemCount, meanDays, medianDays nullable}, from IUnitMetrics.CumulativeStateTime, arguments passed as REST passes them. A state name stays a string.
```

```text
FlowMetrics.flowEfficiency {isConfigured, hasDataInScope, efficiencyPercent, totalDoingDays, waitDays} from IUnitMetrics.FlowEfficiency. FlowMetrics.blockedCounts [{recordedAt: LocalDate!, blockedCount}] from IBlockedHistoryQuery.CountHistory; the web read asks it from the day before the range start, as today, so the trend finds its baseline.
```

```text
FlowMetricsOnDay.blockedItems: [FlowItem!]! from IBlockedHistoryQuery.BlockedItemsAt with isBlocked true, the reading blockedSince and the estimate, no staleness, rows built by ItemListReader (moved out of both controllers first). One read keyed by day serves the tile, the history footer (range end) and a clicked bar (that day, asked on click).
```

```text
Charts that move: blockedOverview, blockedCountHistory, stateTimeCumulative, flowEfficiency. Item selection, named Cycle Time choice, drill-down and picker state belong to the state-time hook; wait states, state mappings and named Cycle Times come in through ChartUnit. A new choice keeps the drawn chart dimmed under a spinner and never presents the earlier choice as current (what narrowsAChartAlreadyDrawn does today). BlockedItemsOverTimeChart takes a loader instead of the metrics service.
```

```text
Gone with S1: fetch keys blockedItems, blockedCountHistory, flowEfficiency, cumulativeStateTime, cumulativeStateTimeSelection, cumulativeStateTimeScope; their REST calls in useMetricsData, useStateDrillDown, useCumulativeStateTimeChoices and BlockedItemsOverTimeChart; narrowsAChartAlreadyDrawn. First commits, behaviour unchanged: move blocked rows into ItemListReader; move the drill-down and choice hooks into the module.
```

```text
Slow tests: the BlockedItems classes Slice08BlockedDrilldown, Slice01RuleBasedBlocked, Slice03HistoricPortfolioBlockedCount, Slice04PortfolioBlockedDrillThrough, Slice04BlockedStaleness, Slice02BlockedDuration, Slice03BlockedTrend move to the application-service port, one class per step, rows about answers only; recording rows stay. BaseMetricsView.cumulativeStateTimeDialog.test.tsx and the rows of the four widgets in BaseMetricsView(.loading).test.tsx and useMetricsData.test.ts move to the hooks .test.ts.
```

```text
FlowMetrics.timeInState(state: String!, itemIds): {state, items [{item: FlowItem!, days: Float!}]}: the calculation gives ids and days, ItemListReader gives the one row type for those ids; the dialog asks id, referenceId, name, type, state, stateCategory, url and shows days, as today. Blank state is invalid-request; asked only when a bar is opened. FlowMetrics.timePerStateCandidates {workItemId, referenceId, title, workItemType} is asked only when the picker is opened.
```

```text
Blocked parity with REST. Counts: the read asks from the day before the range start and hands every returned day to the history chart and the trend, so the extra day is drawn as today. Rows of one day: FlowItemReader.RowsAsRead (blocked and blockedSince as read, age as of today, never the age on that day), estimate as REST; the dialog read asks no staleness, which REST does not send.
```

```text
Reused from part A: useMetricRead, FlowItem, FlowItemReader.RowsAsRead, ItemListReader, MovedWidget, ChartUnit. Affected: the blocked and state-time REST routes (unchanged), the Metrics tab, the older tab tests fed by the shared helpers. Prefactoring per file: BaseMetricsView.tsx: first commit moves the choice and drill-down state into one hook, behaviour unchanged; useMetricsData.ts: none, because the slice only deletes blocks from it; the two controllers and ItemListReader: the row move above; widgetNodes.tsx, categoryMetadata.ts, movedWidgets.ts, chartUnit.ts, BlockedItemsOverTimeChart.tsx, FlowMetricsModule.cs, schema.graphql: not-applicable, one responsibility each, lines added or removed only.
```

##### Constraints

None.

##### Reuse

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TimePerStateFields\.cs

CreateNew

```text
time per state, time in a state and candidates, with their types; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowEfficiencyFields\.cs

CreateNew

```text
flow efficiency of the range; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/BlockedFields\.cs

CreateNew

```text
blocked counts of a range and blocked items of a day; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

ItemListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs\:8

Extend

```text
rows of the blocked items of one day
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:12

Extend

```text
register the new schema types
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:30

Extend

```text
takes blocked rows from ItemListReader
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:29

Extend

```text
takes blocked rows from ItemListReader
```

FlowMetrics

Lighthouse\.Frontend\/schema\.graphql\:113

Extend

```text
new fields
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/timePerStateRead\.ts

CreateNew

```text
time per state, drill-down and candidates; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowEfficiencyRead\.ts

CreateNew

```text
flow efficiency; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts

CreateNew

```text
blocked counts and blocked items of a day; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useStateDrillDown

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx

CreateNew

```text
chart, drill-down and choices stand alone; follows Lighthouse.Frontend/src/pages/Common/MetricsView/useStateDrillDown.ts
```

useWithinSleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/flowEfficiency\/useFlowEfficiencyTile\.tsx

CreateNew

```text
tile stands alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/cycleTimes/useWithinSleTile.tsx
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx

CreateNew

```text
tile and history stand alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

chartUnitOf

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts\:43

Extend

```text
wait states and state mappings
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts\:119

Extend

```text
four widgets move
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts\:110

Extend

```text
drops their reads
```

BlockedItemsOverTimeChart

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/BlockedItemsOverTimeChart\.tsx\:14

Extend

```text
takes a loader for the clicked day
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:63

Extend

```text
drops choice and drill-down state
```

widgetFetchRequirements

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:210

Extend

```text
drops their fetch keys
```

buildWidgetNodes

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:50

Extend

```text
moved widgets no longer drawn here
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TimePerStateFields\.cs

Changed

```text
time per state, time in a state and candidates, with their types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowEfficiencyFields\.cs

Changed

```text
flow efficiency of the range
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/BlockedFields\.cs

Changed

```text
blocked counts of a range and blocked items of a day
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Changed

```text
rows of the blocked items of one day
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
register the new schema types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
takes blocked rows from ItemListReader
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
takes blocked rows from ItemListReader
```

source

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
new fields
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/timePerStateRead\.ts

Changed

```text
time per state, drill-down and candidates
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowEfficiencyRead\.ts

Changed

```text
flow efficiency
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blockedRead\.ts

Changed

```text
blocked counts and blocked items of a day
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/timePerState\/useTimePerStateChart\.tsx

Changed

```text
chart, drill-down and choices stand alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/flowEfficiency\/useFlowEfficiencyTile\.tsx

Changed

```text
tile stands alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/blocked\/useBlockedCharts\.tsx

Changed

```text
tile and history stand alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Changed

```text
wait states and state mappings
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
four widgets move
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
drops their reads
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Charts\/BlockedItemsOverTimeChart\.tsx

Changed

```text
takes a loader for the clicked day
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
drops choice and drill-down state
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
moved widgets no longer drawn here
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
drops their fetch keys
```

##### Agreement

blocked\-and\-state\-time\-rest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Producer

UnchangedCompatible

```text
The REST answers stay as they are; CLI, MCP and scripts keep reading them.
```

blocked\-and\-state\-time\-rest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Consumer

Migrated

```text
The web app reads these over GraphQL.
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL unit(...).flowMetrics / flowMetricsOn; the Metrics tab and the chart outside it
```

###### Driven ports

```text
IUnitMetrics
```

```text
IBlockedHistoryQuery
```

```text
Adapters.GraphQl -> Application -> Contracts/Domain; web widgets -> hooks -> reads
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y6

Stressor

```text
Second round: rows of a past blocked day built with the age of that day instead of today
```

```text
ages as REST shows them
```

```text
none
```

```text
a different age in the dialog
```

```text
oracle row on a past day compares age with REST
```

acceptance designer

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeatureSizeFields\.cs

Create

```text
Feature sizes and their types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/EstimationFields\.cs

Create

```text
both estimate answers and their types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FeatureSizeReader\.cs

Create

```text
size rows for both levels, used by REST and GraphQL
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs

Extend

```text
answers which Feature the reader may open
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs

Extend

```text
one copy of the readability rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs

Extend

```text
comparison of size percentiles
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
register reader and types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs

Extend

```text
asks the same readability rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
takes rows from the reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
takes rows from the reader
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
new fields
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts

Create

```text
Feature sizes, percentiles and comparison
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts

Create

```text
both estimate answers
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featureSize\/useFeatureSizeCharts\.tsx

Create

```text
size chart and tile stand alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/estimation\/useEstimationChart\.tsx

Create

```text
estimate chart stands alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workDistribution\/useWorkDistributionChart\.tsx

Create

```text
work distribution stands alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Extend

```text
Feature size target
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
four widgets move
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Extend

```text
drops their reads
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
moved widgets no longer drawn here
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
drops their fetch keys
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~SizeAndEstimatesOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test SizeAndEstimates
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabSizeAndEstimates\.test\.tsx

None.

None.

#### Public oracle

```text
Ask a leaf and an upper unit over GraphQL for Feature sizes, both estimate answers and the lists work distribution reads, as a reader who may not open some Features; render the four widgets with only a unit and a range and on the Metrics tab.
```

```text
Numbers and rows equal REST; hiddenCount says how many were left out; sizeAgainstEstimate is null on a leaf unit; a range without Features answers empty lists.
```

```text
A hidden Feature or unit name in the answer, hiddenCount 0 while items are left out, an empty list where the level lacks the metric, or a REST request from a moved chart.
```

##### Promises

P1

P4

P5

P6

P7

P8

P10

#### Prefactoring

```text
Move the Feature size rows of TeamFeatureSizeMetricsController and PortfolioMetricsController into a module reader that the GraphQL field calls.
```

```text
REST allFeaturesForSizeChart answers of both levels
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/TeamItemsTheReaderMayOpenTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TeamItemsTheReaderMayOpenTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
FlowMetrics.featureSizes {items: [FlowItem!]!, hiddenCount, percentiles: [PercentileValue!]!, comparison: PercentileComparison!}, on every level (nullable in the schema per the rule, answered on both). items: IUnitSizeMetrics.ForSizeChart. Leaf unit: size is its own share, owningUnitName as open to the reader, estimate null, Features the reader may not open left out and counted in hiddenCount. Upper unit: total size, estimate, hiddenCount 0. percentiles from Percentiles, comparison from PercentilesComparison. Each is resolved only when asked; no loaded unit is kept on the parent.
```

```text
FlowMetrics.sizeAgainstEstimate, null on a leaf unit: {status, estimationUnit, useNonNumericEstimation, categoryValues, featureEstimations {featureId, estimationNumericValue, estimationDisplayValue}} from IUnitSizeMetrics.AgainstEstimate. FlowMetrics.estimateAgainstCycleTime on every level: {status, diagnostics {totalCount, mappedCount, unmappedCount, invalidCount}, estimationUnit, useNonNumericEstimation, categoryValues, dataPoints {workItemIds, estimationNumericValue, estimationDisplayValue, cycleTime}, items: [FlowItem!]!} from IUnitMetrics.EstimationVsCycleTime; items are the closed items the points name. status is one enum EstimationStatus.
```

```text
Work distribution gets no field: its hook reads the closed items (cycleTimes items) and the items in progress of the range end, with forecasts for the list it opens, and the parent names read it uses today. The size tile and size chart share one request; the size target comes in through ChartUnit. View Data of the process behaviour chart of the Feature size already lists what it draws; the size chart keeps its own list.
```

```text
Widgets that move: featureSize, featureSizePercentiles, estimationVsCycleTime, workDistribution. Gone: fetch keys featureSizeData, featureSizeEstimation, featureSizePercentilesInfo, estimationVsCycleTime, cycleTimeData, the workItemLookup sources and workItemLookup, and their REST calls. inProgressItems stays for sleRisk until S3. First commit, behaviour unchanged: the size rows leave the two controllers into the module, and the rule of which Feature a reader may open is asked through the UnitsOpenToReader contract of Access, one copy of the rule.
```

```text
Reused from part A: useMetricRead, ItemListReader, PercentileComparison, ChartUnit, MovedWidget. Affected: the size and estimate REST routes (unchanged), the Metrics tab, the rows of BaseMetricsView.loading.test.tsx that hold getEstimationVsCycleTimeData and getAllFeaturesForSizeChart (Estimation vs. Cycle Time framing and window change; Feature Size framed, empty, left-out count, could not load; the Portfolio & Features opening row): they are fed by the helper from the same method names. Prefactoring per file: the two controllers: move the size rows first; useMetricsData.ts, BaseMetricsView.tsx: none, because the slice only removes lines; TeamFeaturesDto.cs, FeatureReadability.cs, UnitsOpenToReader.cs: the readability rule commit; widgetNodes.tsx, categoryMetadata.ts, movedWidgets.ts, chartUnit.ts, PercentileComparison.cs, FlowMetricsModule.cs: not-applicable, one responsibility each.
```

##### Constraints

None.

##### Reuse

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeatureSizeFields\.cs

CreateNew

```text
Feature sizes and their types; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/EstimationFields\.cs

CreateNew

```text
both estimate answers and their types; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

ItemListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FeatureSizeReader\.cs

CreateNew

```text
size rows for both levels, used by REST and GraphQL; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Application/ItemListReader.cs
```

UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs\:9

Extend

```text
answers which Feature the reader may open
```

FeatureReadability

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs\:10

Extend

```text
one copy of the readability rule
```

PercentileComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs\:6

Extend

```text
comparison of size percentiles
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:12

Extend

```text
register reader and types
```

TeamFeaturesDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs\:11

Extend

```text
asks the same readability rule
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:28

Extend

```text
takes rows from the reader
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:29

Extend

```text
takes rows from the reader
```

FlowMetrics

Lighthouse\.Frontend\/schema\.graphql\:113

Extend

```text
new fields
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts

CreateNew

```text
Feature sizes, percentiles and comparison; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts

CreateNew

```text
both estimate answers; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featureSize\/useFeatureSizeCharts\.tsx

CreateNew

```text
size chart and tile stand alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/estimation\/useEstimationChart\.tsx

CreateNew

```text
estimate chart stands alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workDistribution\/useWorkDistributionChart\.tsx

CreateNew

```text
work distribution stands alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

chartUnitOf

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts\:43

Extend

```text
Feature size target
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts\:119

Extend

```text
four widgets move
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts\:110

Extend

```text
drops their reads
```

widgetFetchRequirements

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:210

Extend

```text
drops their fetch keys
```

buildWidgetNodes

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:50

Extend

```text
moved widgets no longer drawn here
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeatureSizeFields\.cs

Changed

```text
Feature sizes and their types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/EstimationFields\.cs

Changed

```text
both estimate answers and their types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FeatureSizeReader\.cs

Changed

```text
size rows for both levels, used by REST and GraphQL
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs

Changed

```text
answers which Feature the reader may open
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/FeatureReadability\.cs

Changed

```text
one copy of the readability rule
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs

Changed

```text
comparison of size percentiles
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
register reader and types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs

Changed

```text
asks the same readability rule
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Changed

```text
takes rows from the reader
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
takes rows from the reader
```

source

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
new fields
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featureSizesRead\.ts

Changed

```text
Feature sizes, percentiles and comparison
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/estimationRead\.ts

Changed

```text
both estimate answers
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featureSize\/useFeatureSizeCharts\.tsx

Changed

```text
size chart and tile stand alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/estimation\/useEstimationChart\.tsx

Changed

```text
estimate chart stands alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workDistribution\/useWorkDistributionChart\.tsx

Changed

```text
work distribution stands alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Changed

```text
Feature size target
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
four widgets move
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
drops their reads
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
moved widgets no longer drawn here
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
drops their fetch keys
```

##### Agreement

size\-and\-estimate\-rest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Producer

UnchangedCompatible

```text
The REST answers stay as they are; CLI, MCP and scripts keep reading them.
```

size\-and\-estimate\-rest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Consumer

Migrated

```text
The web app reads these over GraphQL.
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL unit(...).flowMetrics; the size, estimate and work distribution charts on the tab and outside it
```

###### Driven ports

```text
IUnitSizeMetrics
```

```text
IUnitMetrics
```

```text
IUnitsOpenToReaderQuery
```

```text
Adapters.GraphQl -> Application -> Contracts/Domain; Access only through Contracts
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y4

Stressor

```text
A reader may not open some Features of a leaf unit, and the rows move out of the controller
```

```text
Hidden Features and unit names stay hidden, their number stays
```

```text
none
```

```text
a Feature of an unreadable unit in items or a data point list
```

```text
oracle row with such a reader on featureSizes and estimate items
```

acceptance designer

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeaturesWorkedOnFields\.cs

Create

```text
Features in progress and worked on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitSleRiskField\.cs

Create

```text
SLE risk on the unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitForecastInputField\.cs

Create

```text
forecast inputs on the unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Extend

```text
rows of the Features in progress
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
register new fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
shared rows, deprecation marks
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
new fields
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featuresWorkedOnRead\.ts

Create

```text
Features in progress and comparison
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/sleRiskRead\.ts

Create

```text
SLE risk
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/forecastInputCandidatesRead\.ts

Create

```text
forecast inputs
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/sleRisk\/useSleRiskTile\.tsx

Create

```text
tile stands alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featuresWorkedOn\/useFeaturesWorkedOnTile\.tsx

Create

```text
tile stands alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Extend

```text
reads SLE risk itself
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx

Extend

```text
reads SLE risk itself
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
last widgets move, extras go
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
entry exports the reads the pages use and drops the hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
takes the unit, no service
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Extend

```text
no REST reads
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Extend

```text
candidates over GraphQL
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx

Extend

```text
throughput over GraphQL
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~LeafUnitMetricsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test LeafUnitMetrics BacktestForecaster TeamForecastView
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabLeafUnitMetrics\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

None.

None.

#### Public oracle

```text
Ask a leaf and an upper unit over GraphQL for Features in progress and worked on, SLE risk and forecast inputs; open the Metrics tab, forecast view and backtest; render aging chart and WIP tile alone.
```

```text
Numbers equal REST; the upper unit answers null; hidden Features are counted or left out as REST does; these screens make no REST metrics request.
```

```text
A REST metrics request from the tab, forecast view or backtest, an empty list instead of null on an upper unit, an unguarded Unit field, or a chart left loading without an SLE risk.
```

##### Promises

P1

P4

P5

P6

P7

P8

P9

P10

#### Prefactoring

```text
Move the Features in progress rows and the forecast candidate filtering of TeamMetricsController into the module.
```

```text
REST featuresInProgress and forecastInputCandidates answers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TeamMetricsControllerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Leaf unit only, null on an upper unit: FlowMetricsOnDay.featuresInProgress {items: [FlowItem!]!, hiddenCount} from IWorkOnFeatures.InProgress (rows as REST: own share, blocked, owning unit, forecasts); FlowMetrics.featuresWorkedOnComparison {count, comparison} from Comparison; Unit.sleRisk [{referenceId, risk, finishedItemsStillOpenAtThisAge, finishedItemsThatWentOnToMiss nullable}] from ISleRisk, empty without a published target; Unit.forecastInputCandidates {currentWipCount, backlogCount, features {id, name, remainingWork}} from WithOpenWork and ForecastInputCandidates, only Features the reader may open. The two Unit fields carry [UnitRead] and take no dates.
```

```text
Web: sleRisk and featuresWorkedOnOverview move; the features in progress stop being a page prop and are the chart read; wipOverview and aging take sleRisk from its read and then stand alone; a missing sleRisk answer is no risk, never a chart left loading. Backtest asks the throughput read, the forecast view the candidates read, both through the module entry. BaseMetricsView tells a leaf from an upper unit by level.
```

```text
Order, each commit builds: 1 backend fields and schema; 2 reads, hooks and the two widgets; 3 backtest and forecast view; 4 BaseMetricsView stops asking the service which unit it has. Prefactoring per file: BaseMetricsView.tsx: first commit takes the unit kind from level, behaviour unchanged; useMetricsData.ts: not touched; TeamMetricsController.cs: the row move; TeamMetricsView.tsx, TeamForecastView.tsx, BacktestForecaster.tsx, useAgingChart.tsx, useWipTile.tsx, movedWidgets.ts, index.ts, ItemListReader.cs, FlowMetricsModule.cs, schema.graphql: not-applicable, one responsibility each.
```

```text
Reused from part A: useMetricRead, throughputRead, ItemListReader, MovedWidget. Affected: the leaf-unit REST routes (unchanged), Metrics tab, forecast view, backtest. TeamMetricsView.hiddenFeatures.test.tsx rows move to the features hook .test.ts.
```

```text
MetricsTabCycleTimes.test.tsx, aging row: its own GraphQL fake learns Unit.sleRisk and no check changes. The acceptance designer edits it; an independent reviewer approves it before craft.
```

##### Constraints

None.

##### Reuse

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeaturesWorkedOnFields\.cs

CreateNew

```text
Features in progress and worked on; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitSleRiskField\.cs

CreateNew

```text
SLE risk on the unit; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitForecastInputField\.cs

CreateNew

```text
forecast inputs on the unit; follows Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Adapters/GraphQl/CycleTimeFields.cs
```

ItemListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs\:8

Extend

```text
rows of the Features in progress
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:12

Extend

```text
register new fields
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:30

Extend

```text
shared rows, deprecation marks
```

FlowMetrics

Lighthouse\.Frontend\/schema\.graphql\:113

Extend

```text
new fields
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featuresWorkedOnRead\.ts

CreateNew

```text
Features in progress and comparison; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/sleRiskRead\.ts

CreateNew

```text
SLE risk; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/forecastInputCandidatesRead\.ts

CreateNew

```text
forecast inputs; follows Lighthouse.Frontend/src/modules/flow-metrics/reads/useMetricRead.ts
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/sleRisk\/useSleRiskTile\.tsx

CreateNew

```text
tile stands alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featuresWorkedOn\/useFeaturesWorkedOnTile\.tsx

CreateNew

```text
tile stands alone; follows Lighthouse.Frontend/src/modules/flow-metrics/charts/workInProgress/useStaleTile.tsx
```

useAgingChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx\:41

Extend

```text
reads SLE risk itself
```

useWipTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx\:18

Extend

```text
reads SLE risk itself
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts\:119

Extend

```text
last widgets move, extras go
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:13

Extend

```text
entry exports the reads the pages use and drops the hook
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:63

Extend

```text
takes the unit, no service
```

TeamMetricsView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:14

Extend

```text
no REST reads
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx\:35

Extend

```text
candidates over GraphQL
```

BacktestForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx\:53

Extend

```text
throughput over GraphQL
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FeaturesWorkedOnFields\.cs

Changed

```text
Features in progress and worked on
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitSleRiskField\.cs

Changed

```text
SLE risk on the unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitForecastInputField\.cs

Changed

```text
forecast inputs on the unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Changed

```text
rows of the Features in progress
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
register new fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
shared rows, deprecation marks
```

source

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
new fields
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/featuresWorkedOnRead\.ts

Changed

```text
Features in progress and comparison
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/sleRiskRead\.ts

Changed

```text
SLE risk
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/forecastInputCandidatesRead\.ts

Changed

```text
forecast inputs
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/sleRisk\/useSleRiskTile\.tsx

Changed

```text
tile stands alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/featuresWorkedOn\/useFeaturesWorkedOnTile\.tsx

Changed

```text
tile stands alone
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Changed

```text
reads SLE risk itself
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx

Changed

```text
reads SLE risk itself
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
last widgets move, extras go
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
entry exports the reads the pages use and drops the hook
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
takes the unit, no service
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Changed

```text
no REST reads
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Changed

```text
candidates over GraphQL
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx

Changed

```text
throughput over GraphQL
```

##### Agreement

leaf\-unit\-rest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Producer

UnchangedCompatible

```text
The REST answers stay as they are; CLI, MCP and scripts keep reading them.
```

leaf\-unit\-rest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Consumer

Migrated

```text
The web app reads these over GraphQL.
```

##### Not applicable

None.

##### Boundaries

```text
GraphQL unit(...) leaf-unit fields; Metrics tab, forecast view, backtest; the OpenAPI document
```

###### Driven ports

```text
IWorkOnFeatures
```

```text
ISleRisk
```

```text
IUnitsOpenToReaderQuery
```

```text
Adapters.GraphQl -> Application -> Contracts; pages use only the module entry
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y5

Stressor

```text
The part A aging row holds getSleRisk over REST and its own GraphQL fake knows no sleRisk field
```

```text
every check of the row unchanged
```

```text
the fake learns the field
```

```text
a changed or dropped check, or an edit by the crafter
```

```text
reviewer approves the edit before craft; run the file after step 2
```

acceptance designer

##### Architectural tests

###### T3

```text
The two new Unit fields are listed among the guarded ones
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~AccessModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
metrics services leave the context
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
takes no service
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
no service handed to widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
fetch requirements go
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.ts

Extend

```text
no fetch keys
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
entry drops the hook
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Extend

```text
no metrics service
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Extend

```text
no metrics service
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
deprecation marks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
deprecation marks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
deprecation marks
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
regenerated once
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/MetricsRoutesAreDeprecatedTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MetricsRoutesAreDeprecatedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~API.Swagger&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
bash .claude/scripts/heavy-run.sh pnpm --dir Lighthouse.Frontend build
bash .claude/scripts/heavy-run.sh pnpm --dir Lighthouse.Frontend test
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

None.

None.

#### Public oracle

```text
Read the API description; build and test the web app.
```

```text
Every metrics operation of both levels is marked deprecated, its path and shape unchanged; the web app builds without IMetricsService or a metricsService prop, and its screens show the same numbers with no REST metrics request.
```

```text
A metrics operation without the mark, a changed path or schema, a remaining import of a deleted file, production code kept for a test, or a changed check in a part A oracle.
```

##### Promises

P1

P9

P10

P11

#### Prefactoring

None.

#### Records

##### Decisions

```text
Order, each commit builds: 1 the acceptance designer changes the helpers inside (flowMetricsFromService, HeldMetricsService, MockApiServiceProvider, FeatureListTestKit, RealityCheckFixture, BaseMetricsViewOnService) so nothing in them imports what goes; 2 older tests move off the services, the four MetricsTab files in set-up only, approved before craft; 3 delete useMetricsData, metricsApplicability, metricsFetchKeys and the fetch requirements with their tests, then TeamMetricsService.ts, ProjectMetricsService.ts, FeatureSizeMetricsService.ts, OverTimeMetricsService.ts, MetricsServiceContract.ts, MetricsService.ts and their tests (MetricsService.test.ts, MetricsService.withinSle.test.ts, TeamMetricsService.test.ts, ProjectMetricsService.test.ts); 4 delete the models/Metrics files nothing imports; 5 deprecation marks and openapi/v1.json.
```

```text
IMetricsService, services/Api/MetricsService.ts and the BaseMetricsView metricsService prop are removed completely. The four part A MetricsTab*.test.tsx (Throughput, CycleTimes, ProcessBehaviour, WorkInProgress) get an edit of set-up only (the type import, the prop, createHeldMetricsService) with no change of a check, by the acceptance designer, approved by an independent reviewer before craft. Part A is closed by then.
```

```text
Consumers: tests/ReportPrintTestKit.tsx imports only deferred from HeldMetricsService, unchanged. tests/MockApiServiceProvider.ts loses the metrics service factories and keys. E2E tests/helpers/api/teamMetrics.ts calls REST, which stays; tests/models/metrics/MetricsPage.ts drops the /metrics/ branch of its hold-back route, which already holds GraphQL by window. Tests using teamMetricsService or portfolioMetricsService (forecast view, backtest, feature lists, levelWords, FlowEfficiencyOverviewWidget) move to GraphQL answers.
```

```text
Reused from part A: the reads and hooks; nothing new is built. Affected: every consumer of the deleted services; REST clients see only the deprecation mark. Prefactoring per file: BaseMetricsView.tsx: none, because the slice only removes lines and one prop use; useMetricsData.ts: none, because it is deleted; ApiServiceContext.ts, PortfolioMetricsView.tsx, TeamMetricsView.tsx, index.ts, widgetNodes.tsx, categoryMetadata.ts, widgetStatus.ts and the three controllers: not-applicable, removals or one attribute only.
```

##### Constraints

None.

##### Reuse

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:86

Extend

```text
metrics services leave the context
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:63

Extend

```text
takes no service
```

buildWidgetNodes

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:50

Extend

```text
no service handed to widgets
```

getFetchRequirementsForWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:274

Extend

```text
fetch requirements go
```

widgetStatusFor

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.ts\:50

Extend

```text
no fetch keys
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:13

Extend

```text
entry drops the hook
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:12

Extend

```text
no metrics service
```

TeamMetricsView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:14

Extend

```text
no metrics service
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:30

Extend

```text
deprecation marks
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:29

Extend

```text
deprecation marks
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:28

Extend

```text
deprecation marks
```

deprecated

Lighthouse\.Backend\/openapi\/v1\.json\:1768

Extend

```text
regenerated once
```

##### Impact

source

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
metrics services leave the context
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
takes no service
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
no service handed to widgets
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
fetch requirements go
```

source

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.ts

Changed

```text
no fetch keys
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
entry drops the hook
```

source

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Changed

```text
no metrics service
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Changed

```text
no metrics service
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
deprecation marks
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
deprecation marks
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Changed

```text
deprecation marks
```

source

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
regenerated once
```

test

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

UnchangedCompatible

```text
imports deferred only
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Migrated

```text
loses the metrics service factories
```

test

Lighthouse\.Frontend\/src\/tests\/HeldMetricsService\.ts

Migrated

```text
same exports, local types
```

test

Lighthouse\.Frontend\/src\/tests\/flowMetricsFromService\.ts

Migrated

```text
same exports
```

test

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx

Migrated

```text
no metrics service
```

test

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

Migrated

```text
no metrics service
```

test

Lighthouse\.Frontend\/src\/services\/Api\/MetricsService\.test\.ts

Changed

```text
deleted with the services it tests
```

test

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts

Migrated

```text
waits for widget status
```

test

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teamMetrics\.ts

UnchangedCompatible

```text
REST stays
```

source

Lighthouse\.Frontend\/src\/services\/Api\/MetricsService\.ts

Changed

```text
deleted, with IMetricsService
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

Migrated

```text
set-up only, no check changes
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

Migrated

```text
set-up only, no check changes
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

Migrated

```text
set-up only, no check changes
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

Migrated

```text
set-up only, no check changes
```

##### Agreement

openapi\/v1\.json

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedRoutesAreDeprecatedFilter\.cs

Producer

UnchangedCompatible

```text
Routes and shapes stay; only the mark is added.
```

metrics\-rest

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teamMetrics\.ts

Consumer

UnchangedCompatible

```text
Calls an address that stays.
```

##### Not applicable

architectural_tests

```text
Deletions and an attribute cross no new boundary; the compiler refuses a remaining import and the existing laws stay.
```

prefactoring

```text
No move before behaviour: the slice deletes files and adds one attribute per action. Per file, BaseMetricsView.tsx: none, lines are only removed; useMetricsData.ts: none, it is deleted; ApiServiceContext.ts, PortfolioMetricsView.tsx, TeamMetricsView.tsx, index.ts, widgetNodes.tsx, categoryMetadata.ts, widgetStatus.ts, the three controllers and openapi/v1.json: removals, one attribute or a regenerated file.
```

##### Boundaries

```text
The API description document; pnpm build and the web screens
```

###### Driven ports

```text
Swashbuckle operation filter
```

```text
pages use only the flow-metrics module entry
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y7

Stressor

```text
Changing inside the shared fakes rewires many older tests at once
```

```text
each still fails for the defect it caught
```

```text
changed fake answers
```

```text
a test green because no answer is served
```

```text
compare test names and counts before and after; break one behaviour per rewired fake
```

acceptance designer

###### Y8

SinglePointOfFailure

```text
A consumer of the old services is missed
```

```text
every commit builds
```

```text
none
```

```text
a remaining import or REST call
```

```text
pnpm build after each deletion
```

crafter

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
