# Architecture brief: story\-6963\-a\-flow\-metrics\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Schema roots. Unit.flowMetrics(from: LocalDate!, to: LocalDate!): FlowMetrics! arrives in S1, Unit.flowMetricsOn(day: LocalDate!): FlowMetricsOnDay! in S2, because a GraphQL type without a field cannot exist. Both are UnitRead fields, so the order of refusals is fixed: right to read, then unit exists (Query.unit), then range. Every metric is a field a class of Flow metrics adds to FlowMetrics or FlowMetricsOnDay by name.
```

#### D2

```text
The value a root hands to its metric fields is a key only: FlowMetricsOfRange(UnitId, from, to) or FlowMetricsOfDay(UnitId, day). It never holds a loaded unit or a database context. Each metric field loads its unit through MeasuredUnits with its own services, because sibling fields run at the same time and a tracked unit of another field's context must not be shared.
```

#### D3

```text
Layers and owners. Domain: PeriodComparison and the pure rules stay as they are. Application of Flow metrics owns the row (FlowItem), who the row is about (FlowItemReader), days with ids (ItemsPerDay) and finding a unit with its connection (MeasuredUnits). Adapters/GraphQl owns the schema types and the translation of a missing unit to not-found and of a reversed range to invalid-request. API builds the REST answers from the same rows. No per-process state is added.
```

#### D4

```text
Null means the level does not have the metric. Empty lists mean nothing in the range. Only processBehaviour(FEATURE_SIZE) of a leaf unit is null in part A; every other field of part A exists on every level. A field that can be null says so in its schema description.
```

#### D5

```text
Cost. Every field that reads the database carries Cost(10): Query.unit, Unit.flowMetrics, Unit.flowMetricsOn and each metric field. Pure fields carry none. The widest request of S1 is one unit with throughput UNFILTERED and FILTERED, throughputComparison, arrivals and arrivalsComparison: seven reads, 70, plus about 20 for nested objects. All fields of part A in one request are about 30 reads, 300 plus about 100. The library's documented limit is 1000 for fields and for types; Lighthouse sets no other. S1's oracle sends the widest request; if it is refused, set the weight or list size of the field named in the refusal, never the global limit.
```

#### D6

```text
Services per field. Metric fields take their services as method parameters. The library's default gives each query field a scope of its own; the oracle of S1 proves it by asking all fields at once against one SQLite database. If a field is found sharing a scope, that field gets the library's per-resolver scope attribute; fields are not made to run one after another.
```

#### D7

```text
Compression. The mark is SafeToCompress, an attribute in Platform/Host. GraphQlAnswerCompression decides over the parsed document and the schema, before the first byte: every field of every operation and fragment is looked up; a field needs the mark on its own resolver member, unless it is a plain property of the runtime type of its parent, which follows the field that answered the parent; __typename follows too. A mutation or subscription, an unknown field or a document that does not parse gives no. GraphQlEndpoint puts SafeToCompressAnswer among the features of the HttpContext only for a yes. BreachSafeResponseCompressionProvider then lets that answer through; the switch, the never-compress marker and what the client accepts still apply. No list of names exists, so an unmarked field needs nobody to think of it.
```

#### D8

```text
Who marks: OrganisationSetup marks Query.unit, Unit.level and Unit.number; Flow metrics marks every field it adds; Forecasting marks FlowItem.forecasts (S2). Reports marks nothing, so its answers stay uncompressed. No architecture test lists marked fields: the default is uncompressed and the oracle of S1 adds an unmarked field to Query, to Unit and to FlowItem and sees each one stop compression.
```

#### D9

```text
Edge Access to Flow metrics, for the declaration attributes in Access's Contracts only. The general rule for Contracts already allows it. The one list that grows is OtherOutsideTypesReachingTheApplication in AccessModuleBoundariesArchUnitTest: UnitFlowMetricsField in S1 and UnitFlowMetricsOnDayField in S2. The metric fields below them need no Access attribute, because they are not fields of Query, Unit or Mutation. ADR-270 gets one line under its diagram and one clause in the row Access to every context; ARCHITECTURE.md section 4 says that Flow metrics also adds its fields to the schema and names Access's Contracts for it.
```

#### D10

```text
Frontend module src/modules/flow-metrics. reads: one file per question with its document, key and mapping. charts: one folder per chart or tile with a hook that returns { status, hasContentToDim, body, header, trend, viewData } and a body that gets plain data. dashboard: what only the Metrics tab needs. index.ts is the one entry other code may import. src/hooks may not import a module, and that list of exceptions only shrinks, so useMetricsData moves into dashboard in S1 before it asks the new reads.
```

#### D11

```text
Reads. The key is ["flowMetrics", read name, { level, number, unitUpdatedAt, from, to, ...choices }]. Options are those of useMetricsQuery plus refetchOnMount false and retryOnMount false; without the second, a chart whose read failed would ask again each time its category is opened, which it does not do today. A changed key still asks. Print mode is a second factory over the same document whose options always ask the server and never use a kept answer. Settings a chart's own controls change (filter, lines, outliers, chosen selector) arrive as properties with a change callback; the tab keeps their state.
```

#### D12

```text
Visited categories. Each chart publishes readsOf(unit, range). KeptReads in dashboard keeps one observer per read of every category visited for the present unit and range, so the answers outlive the unmounted charts; useVisitedCategories resets it on a new unit or range, as today.
```

#### D13

```text
Bridge while the move runs. A moved answer is asked by the new read only. The old hook calls the same read, with the same key, and rebuilds the old shape through one mapping per read; the REST methods of that answer are no longer called by the tab. The mapping leaves out size and owningTeam for a Work Item instead of setting them to undefined, because the item list tells a Feature row by the presence of owningTeam.
```

#### D14

```text
No model for the metric fields, the row, the reads or the compression rule: they add no shared state, no protocol with more than one step, no order, no retry and no crash window. They are functions of one request over stored data. The one new concurrent thing, sibling fields of a request, adds no shared state because each has its own context, and is observed by the oracle of S1. The maintainer accepted 'Formal model: not used' with the design on 2026-12-26. Finite and table tests cover each claim.
```

#### D15

```text
Same numbers. metrics-answers-compare runs on REST before and after each slice and covers what moves out of the controllers. In the oracle one row per read builds the REST controller in the same scope of services, without a host, and compares its answer with the schema's answer for the same unit, on a leaf unit and on an upper unit. Each oracle writes its schema answers to one committed sample that the frontend oracle feeds to the charts, so the two stacks cannot drift.
```

#### D16

```text
Readable units. Two answers of part A name units a reader may not know: the forecast of a Feature in the items in progress (S2) and in the closed items (S3) says which leaf units have no forecast. Which unit names a reader may see is a rule of Access: UnitsOpenToReader in its Contracts, answered by UnitsOpenToReaderLookup in its Application and asked by other contexts through IUnitsOpenToReaderQuery in its Contracts. How reasons without a forecast are counted and worded is a rule of Forecasting: OutlookReason in its Application, which takes UnitsOpenToReader. API holds neither rule: its controllers ask Access, and OutlookReasonDto is only the REST shape filled from OutlookReason. Flow metrics itself names no unit but the owning unit REST gives today, so it needs only the declaration attributes of Access.
```

#### D17

```text
Every oracle compiles on today's types: backend oracles send documents as text; frontend oracles stub the HTTP adapter of axios as the reports tests do and find the module's entry with import.meta.glob, so a missing chart is a failed assertion and not a failed import.
```

### Constraints

#### K1

```text
Nothing changes for the user: numbers, looks, texts, the item lists and their columns stay as they are. No widget, metric or usage-data event is added.
```

#### K2

```text
REST answers keep their JSON byte for byte in shape and value; openapi/v1.json does not change in part A and nothing is marked deprecated before part B.
```

#### K3

```text
Range: from and to are calendar days, both included; from after to is refused with code invalid-request; from equal to to is allowed. The authority sets no longest range and this design sets none.
```

#### K4

```text
No new type, member, field, file or test is named after Team or Portfolio. The schema test refuses such names; existing ones are cited as they are.
```

#### K5

```text
Flow metrics reaches no type of Forecasting and its Application reaches no API, EF Core, Data or adapter type. No new constructor or method suppresses the rule on too many parameters; a class is split instead and parameters are not bundled.
```

#### K6

```text
New backend tests start no web host and no container and select no connector category. No nWave scenario tag is written into code. Each test must fail for a real defect.
```

#### K7

```text
A chart that moved has no switch back to REST. BacktestForecaster, the forecast inputs of the forecast view, SLE risk, blocked items, time per state and feature sizes stay on REST until part B. Reports read frozen numbers and read none of these addresses.
```

#### K8

```text
New code comments state a reason in plain words and cite no story, decision or ADR number.
```

#### K9

```text
Nothing changes for the user (maintainer, 2026-12-26)
```

#### K10

```text
Charts stand alone: each brings its own query, loading look and failure look (maintainer, 2026-12-26)
```

#### K11

```text
A chart that moved has no switch back to REST. Its REST addresses stay until all modules have moved (maintainer, 2026-12-26)
```

#### K12

```text
The rules of the design, D1 to D11 in feature-delta.md of the Story, are accepted (maintainer, 2026-12-26)
```

### Reuse

None.

### Impact

None.

### Agreement

schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Producer

Migrated

```text
The code builds the schema; the committed file is rewritten from it in the same commit
```

schema\.graphql

Lighthouse\.Frontend\/codegen\.ts

Consumer

Migrated

```text
Types are generated from the file; the new scalar DateTime is mapped to string
```

schema\.graphql

Lighthouse\.Frontend\/src\/modules\/reports\/reportQuery\.ts

Consumer

UnchangedCompatible

```text
Fields are only added
```

REST metrics answers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Producer

UnchangedCompatible

```text
Same JSON, built from the shared rows
```

REST metrics answers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Producer

UnchangedCompatible

```text
Same JSON, built from the shared rows
```

REST metrics answers

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx

Consumer

UnchangedCompatible

```text
Keeps reading throughput over REST until part B
```

REST metrics answers

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teamMetrics\.ts

Consumer

UnchangedCompatible

```text
Asks REST itself; the address stays
```

metric reads of the tab

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Consumer

Migrated

```text
Takes moved widgets from the module's entry
```

### Not applicable

None.

### Boundaries

```text
POST /api/graphql: Query.unit(level, number) { flowMetrics(from, to) flowMetricsOn(day) }. In tests the same schema is asked in process.
```

#### Driven ports

```text
IUnitMetrics, IUnitThroughput, IThroughputViewQuery, ILeafUnitItems, IUpperUnitItems, IUnitSizeMetrics, IOverTimeHistory, IWithinSleInfoQuery, IBlockedHistoryQuery, IChartBlackoutDays of Flow metrics, unchanged
```

```text
IUnitReader of Organisation set-up, IConnectionReader of Tracker integration, IBlockedItemService of Work Items, IRbacAdministrationService of Access through the UnitRead declaration
```

```text
Adapters/GraphQl to Application to Domain and Contracts. API to Application. Forecasting to Flow metrics' Contracts, never back. Modules to Platform/Host for the compression mark. Frontend: pages to the module's entry; the module to components, hooks, models, services, utils and, until part B, the pages it came from.
```

#### Failures

##### B1

```text
The caller may not read the unit: code not-allowed, no numbers
```

Refusal

```text
O1
```

##### B2

```text
The unit, or the connection it is stored on, is not there: code not-found
```

Refusal

```text
O1
```

##### B3

```text
from is after to: code invalid-request with the text REST gives
```

Refusal

```text
O1
```

##### B4

```text
A read fails for any other reason: the chart shows could-not-load, the others show; the reader reloads or changes the range
```

Refusal

```text
O4
```

### Observations

```text
The answer of the schema to a document and variables, for a named caller
```

JSON with data and errors

```text
which services or how many database reads produced it
```

```text
The REST answer of the metrics controllers
```

JSON

```text
whether its rows were built in the controller or by FlowItemReader
```

```text
Whether the bytes of an answer are compressed, seen in Content-Encoding
```

br\, gzip or none

```text
why an answer stayed uncompressed
```

```text
What a chart or tile shows: status, numbers, trend, rating, items behind it
```

rendered text and data\-widget\-status

```text
which category or page placed it
```

```text
Requests the page sends: address, operation name and variables
```

ordered list

```text
whether two charts wanted the answer or one
```

### Equality

sameMetricAnswer

```text
A schema answer equals the REST answer of the same unit, range and choice when total, item ids per day in any order within a day, blackout days, and every field of each listed item agree; instants are compared as instants, days as calendar days. The place of an item in the list of items is not compared.
```

### Constructors

FlowItem\.Of

\(WorkItemBase item\, ILighthouseClock clock\) \-\> FlowItem\; then OnDay\, Blocked\, WithEstimate return a new row

ItemsPerDay\.Of

\(IReadOnlyList\<FlowItem\> items\, IReadOnlyList\<IReadOnlyList\<int\>\> idsPerDay\, int\[\] blackoutDays\) \-\> ItemsPerDay

FlowMetricsOfRange\.Of

\(UnitId unit\, DateOnly from\, DateOnly to\) \-\> FlowMetricsOfRange or refusal invalid\-request

### Laws

#### L1

```text
Rebuilding days from ItemsPerDay gives the items the REST answer lists on each day
```

RoundTrip

Application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDay\.cs

##### Treatment

Finite

###### Cases

```text
an item open on many days
```

```text
a day without items
```

```text
a range of one day
```

```text
an item in no day is not listed
```

```text
The mapping is one lookup by id; the cases are its branches.
```

##### Evidence

None.

#### L2

```text
The total of ItemsPerDay is the number of ids over all days, not the number of listed items
```

Invariant

Application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDay\.cs

##### Treatment

Finite

###### Cases

```text
one item on three days counts three, as today
```

```text
no items
```

```text
Counting has two cases.
```

##### Evidence

None.

#### L3

```text
An answer is sent compressed exactly when it is a query whose every field is marked or follows a marked parent, and REST would compress it too
```

Invariant

Infrastructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlAnswerCompression\.cs

##### Treatment

Finite

###### Cases

```text
all marked
```

```text
one unmarked on Query
```

```text
one unmarked on Unit
```

```text
one unmarked on a nested type
```

```text
an unmarked field only inside a fragment
```

```text
a mutation
```

```text
a document that does not parse
```

```text
the switch is off
```

```text
the client accepts nothing
```

```text
A finite set of places a field can stand in.
```

##### Evidence

None.

#### L4

```text
A caller without the right gets not-allowed whether or not the unit exists and whatever the range is; one with the right gets not-found, then invalid-request
```

Invariant

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsField\.cs

##### Treatment

Finite

###### Cases

```text
no right, unit exists
```

```text
no right, unit missing
```

```text
no right, reversed range
```

```text
right, unit missing
```

```text
right, reversed range
```

```text
Three checks in a fixed order.
```

##### Evidence

None.

#### L5

```text
Under a new key a chart never shows the answer of the earlier key as ready
```

Invariant

Application

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

##### Treatment

Finite

###### Cases

```text
range changed while the first answer is late
```

```text
unit changed
```

```text
filter switched
```

```text
Keyed queries; the late answer has another key.
```

##### Evidence

None.

### Refuted

```text
A key of level and number says which item a row is
```

```text
Work Items and Features are numbered separately, so the row's number alone is no Feature number
```

```text
Work Item 42 would show the forecast of Feature 42; IFlowItemKey carries the Feature's number or none
```

```text
A read that does not ask on mounting never asks again after a category switch
```

```text
The library asks on mounting when there is no answer and the last try failed
```

```text
Throughput failed, the reader opens Portfolio view and comes back: a second request. retryOnMount false closes it
```

### Claims

#### C1

```text
A metric field cannot be reached with a reversed range or without the check of the right
```

```text
Numbers of a unit the caller may not read, or an empty chart for a mistake
```

Flow metrics

```text
UnitId and two days
```

FlowMetricsOfRange\.Of\, called by UnitFlowMetricsField only

metric fields added to FlowMetrics

```text
error code of the answer
```

```text
A C# caller may build the record by reflection or a later field may hand it out; the access test covers every field of Unit and Query
```

#### C2

```text
An answer is compressed only with a positive decision
```

```text
The size of a compressed answer gives a secret away
```

Platform

```text
document and schema
```

GraphQlAnswerCompression

BreachSafeResponseCompressionProvider

```text
Content-Encoding
```

```text
A person may put the mark on a field that holds a secret; review owns that
```

### States

Admitted

```text
a unit on any level with a range of one day or more
```

None.

Admitted

```text
a failed read beside ready ones
```

None.

Excluded

```text
from after to
```

None.

Excluded

```text
a unit of a level the organisation does not have
```

None.

Unknown

```text
an answer larger than any demo data gives; no longest range is set
```

Flow metrics

### Models

None.

### Closure

```text
Metric fields behind the right to read
```

Safety

Pass

DesignedNotBuilt

```text
The UnitRead check runs before the resolver; the existing access test covers each field of Unit
```

##### Evidence

None.

```text
A moved metric of a readable unit
```

Inhabitation

Pass

DesignedNotBuilt

```text
unit key and days -> FlowMetricsOfRange -> MeasuredUnits -> existing metric port -> FlowItemReader -> ItemsPerDay
```

##### Evidence

None.

```text
A moved chart on the tab and outside it
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/graphql -> Program.AddGraphQlSchema with AddFlowMetricsToSchema -> read -> chart hook -> body in WidgetShell or any frame
```

##### Evidence

None.

```text
Progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous request per read waits on no other process and no new background work exists; a failed read ends in the could-not-load look
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: sibling fields have services of their own
```

```text
every field answers
```

```text
slower answer
```

```text
a failed or mixed answer because one database context was used twice
```

```text
S1's oracle asks all at once
```

Flow metrics

#### Y2

Stressor

```text
Assumption negated: the cost of a wide request stays under the limit
```

```text
the frontend's own requests answer
```

```text
a refusal of a hand-made wider request
```

```text
a chart refused by the limit
```

```text
each oracle sends the frontend's documents
```

Flow metrics

#### Y3

Stressor

```text
Assumption negated: moving row logic changes no number
```

```text
REST answers before and after are the same
```

```text
none
```

```text
a changed number nobody notices
```

```text
metrics-answers-compare plus one comparison per read
```

Flow metrics

#### Y4

Stressor

```text
Assumption negated: moved and unmoved charts show the same answer
```

```text
one request per answer
```

```text
a chart waits for a read it shares
```

```text
two requests or two different answers for one number
```

```text
the bridge asks the new read with the same key; a count of requests in the oracle
```

Flow metrics

#### Y5

Stressor

```text
Second set, walked: slow connection, server stopped mid-answer, tab left open over an update of the server
```

```text
the look of loading or could-not-load; REST still answers an old tab
```

```text
reload of the page
```

```text
an older window shown as current
```

```text
keyed reads and WidgetShell are reused
```

Flow metrics

#### Y6

SinglePointOfFailure

```text
The one address of GraphQL
```

```text
REST addresses stay
```

```text
moved charts show could-not-load
```

```text
an empty chart that reads as no data
```

```text
same process as REST, so no new failure of its own
```

Platform

#### Y7

Bypass

```text
A field added later without the mark by habit, or marked by habit
```

```text
uncompressed is the default
```

```text
a larger answer
```

```text
a compressed secret
```

```text
the mark is reviewed where the field is written
```

Platform

### Architectural tests

#### T1

```text
Each new field of Query, Unit and Mutation says how access to it is checked
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
Flow metrics reaches no Forecasting type, and its Application no API, EF Core, Data or adapter type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~FlowMetricsApplicationOutboundArchUnitTest|FullyQualifiedName~FlowMetricsDoesNotReachForecastingArchUnitTest|FullyQualifiedName~ContextContractsArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T3

```text
The committed schema is the schema the code builds, and names no Team or Portfolio
```

schema\.graphql

Program\.AddGraphQlSchema

Lighthouse\.Frontend\/codegen\.ts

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Create

```text
The row of any level; owns age, days and state shown. WorkItemDto cannot be it, because Application may name no API type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemEstimate\.cs

Create

```text
Value, display value and unit of an estimate; the rule of WorkItemEstimateDto.For moves here
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

Create

```text
Blocked and estimate for the rows of one unit; replaces the private pair IsBlockedIn and RowsOf in each controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MeasuredUnits\.cs

Create

```text
A unit with its connection by UnitId; the same lookup in APIHelpers is an API type and split by kind of unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDay\.cs

Create

```text
Each item once, ids per day, blackout days, total. RunChartData repeats an item per day and stays for the calculation
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

Create

```text
Throughput and started items of any unit as ItemsPerDay
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsField\.cs

Create

```text
Unit.flowMetrics; UnitRead, Cost(10), SafeToCompress
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfRange\.cs

Create

```text
Unit key and range; the one place that refuses a reversed range
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsType\.cs

Create

```text
Names the type FlowMetrics and says what null means
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputFields\.cs

Create

```text
throughput and throughputComparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ArrivalsFields\.cs

Create

```text
arrivals and arrivalsComparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsPerDayType\.cs

Create

```text
Schema type of an answer over days
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/DayOfItems\.cs

Create

```text
Ids of one day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Create

```text
Schema type of the row, fields bound one by one so a new member of FlowItem does not reach the schema unseen
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AdditionalFieldAnswer\.cs

Create

```text
Definition id and value; GraphQL has no dictionary
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricTotal\.cs

Create

```text
Total, daily average and comparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricComparison\.cs

Create

```text
Schema type over InfoWidgetComparisonDto
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ComparisonDetail\.cs

Create

```text
One detail row of a comparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TrendDirection\.cs

Create

```text
Closed enum with the mapping from up, down, flat, none
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputViewChoice\.cs

Create

```text
Enum ThroughputView with the mapping to the ThroughputView of Contracts, which is a record and no enum
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers the readers; AddFlowMetricsToSchema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
AddGraphQlSchema joins AddFlowMetricsToSchema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAttribute\.cs

Create

```text
The mark a module puts on a field
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAnswer\.cs

Create

```text
What the address tells the compression provider
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlAnswerCompression\.cs

Create

```text
Decides over document and schema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Extend

```text
Asks for the decision and sets the feature before the first byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/BreachSafeResponseCompressionProvider\.cs

Extend

```text
Lets an answer with the feature through beside GET and HEAD
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

Extend

```text
Marks Query.unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs

Extend

```text
Marks level and number, which are resolver methods
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Extend

```text
Built from FlowItem; JSON unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs

Extend

```text
Built from FlowItem; JSON unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioRunChartWorkItemDto\.cs

Extend

```text
Built from FlowItem; JSON unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs

Extend

```text
Built from ItemsPerDay; no longer remembers who is blocked
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs

Extend

```text
Built from FlowItemEstimate
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
throughput, arrivals, wipOverTime answer through the readers; still names IThroughputViewQuery for predictability and process behaviour
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
throughput, arrivals, started, wipOverTime answer through the readers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Constructor parameters
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Constructor parameters
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/RunChartPayloadContractDtoTest\.cs

Extend

```text
Builds the DTO from the row; the asserted JSON stays
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Extend

```text
Registers the new readers for scenarios at the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

Create

```text
Blocked once per item, estimate, Feature fields, age only for items in Doing
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemsPerDayReaderTest\.cs

Create

```text
Days and ids, leaf view against upper unit, unit without connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/BreachSafeResponseCompressionProviderTest\.cs

Extend

```text
Rows for a posted answer with and without the feature
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Lists UnitFlowMetricsField among the GraphQL adapters that carry Access's declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Rows for the new Application types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Extend

```text
Namespace row Modules.FlowMetrics.Adapters.GraphQl
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
The three new types of Platform/Host
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Edge Access to Flow metrics, Contracts only
```

ARCHITECTURE\.md

Extend

```text
Section 4: Flow metrics adds its fields to the schema and names Access's Contracts for it
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Rewritten by the committed-schema test's switch
```

Lighthouse\.Frontend\/codegen\.ts

Extend

```text
Maps DateTime to string
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Create

```text
The entry: charts of S1, useChartUnit, MovedWidget, KeptReads, useMetricsData
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

Create

```text
Key, options and print mode of every read; reuses metricsQueryOptions
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Create

```text
The fragment of a row and its mapping to the row the item list takes
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts

Create

```text
The fragment of an answer over days and its mapping to RunChartData
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricTotal\.ts

Create

```text
The fragment of total and comparison and its mapping
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputRead\.ts

Create

```text
Throughput by view
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputComparisonRead\.ts

Create

```text
Total and comparison of throughput
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsRead\.ts

Create

```text
Arrivals
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsComparisonRead\.ts

Create

```text
Total and comparison of arrivals
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/standAloneChart\.ts

Create

```text
What a chart hook gives to a frame
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Create

```text
ChartUnit and chartUnitOf
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts

Create

```text
ChartUnit from a unit key alone
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.tsx

Create

```text
Hook; takes the filter setting from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputBody\.tsx

Create

```text
Body, from ThroughputRunChartCard without its request
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx

Create

```text
Hook and body in a WidgetShell, for a place that has only a unit and a range
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/useTotalThroughputTile\.tsx

Create

```text
Hook of the tile with trend and rating
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/TotalThroughputBody\.tsx

Create

```text
Body, from TotalThroughputWidget
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.tsx

Create

```text
Hook over BarRunChart, whose list context is arrivals
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/useTotalArrivalsTile\.tsx

Create

```text
Hook of the tile with trend and rating
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/TotalArrivalsBody\.tsx

Create

```text
Body, from TotalArrivalsWidget
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Create

```text
Moved from src/hooks; takes throughput, arrivals and their totals from the new reads
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx

Create

```text
Keeps the reads of visited categories in use
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx

Create

```text
Runs a chart hook and fills WidgetShell
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Create

```text
Widget key to chart and its reads
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Create

```text
Moved; the throughput and arrivals rows go to the chart hooks
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx

Create

```text
Moved
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.test\.tsx

Create

```text
Away and back asks nothing, also after a failed read; a new range asks
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.test\.ts

Create

```text
Status, filter, View Data, rating rows from the tab's tests
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.test\.ts

Create

```text
Same for arrivals and both tiles
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.test\.ts

Create

```text
The way back to days; no size or owner on a Work Item
```

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.ts

Extend

```text
Removed: moved to the module
```

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.test\.ts

Extend

```text
Removed: moved to the module
```

Lighthouse\.Frontend\/src\/hooks\/metricsDataModules\.test\.tsx

Extend

```text
Removed: moved to the module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Extend

```text
The two exceptions of useMetricsData leave the shrinking list and the count in the test's name
```

Lighthouse\.Frontend\/src\/fileSize\.enforcement\.test\.ts

Extend

```text
The moved file's row follows it
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
Level property; moved widgets through MovedWidget and KeptReads
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
Drops the four moved widgets; the flow diagram keeps the bridge's data
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
Drops what the four moved widgets fetch; keeps their place, title and trend
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Extend

```text
Drops the four moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Extend

```text
Drops the ratings of the four moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.tsx

Extend

```text
Removed: became ThroughputBody
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.loading\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.tsx

Extend

```text
Removed: became TotalThroughputBody
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.tsx

Extend

```text
Removed: became TotalArrivalsBody
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

```text
Level property; rows of the four widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

```text
Level property; rows of the four widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.cumulativeStateTimeDialog\.test\.tsx

Extend

```text
Level property
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.hooks\.test\.tsx

Extend

```text
Import of the moved hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Extend

```text
The four widgets fetch nothing through the old hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Extend

```text
Rows of the four widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Extend

```text
Passes its level
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Extend

```text
Passes its level
```

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts

Extend

```text
Holds back posted questions for the window too
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ThroughputAndArrivalsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ThroughputAndArrivalsOverGraphQlTest|FullyQualifiedName~OnlyMarkedAnswersAreCompressedTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics/ThroughputOutsideTheTab.test.tsx src/pages/Common/MetricsView/MetricsTabThroughput.test.tsx
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/OnlyMarkedAnswersAreCompressedTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/FlowMetricsAtThePortTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/throughput\-and\-arrivals\-answers\.json

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ThroughputOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

None.

None.

#### Public oracle

```text
Alex and Ines post unit(level, number) { flowMetrics(from, to) { throughput, throughput FILTERED, throughputComparison, arrivals, arrivalsComparison } } in one request, for a leaf unit and an upper unit, one Ines may not read, one that does not exist, and with from after to; the same question through the address with and without an unmarked field. The throughput chart is given only a unit key and a range, and the Metrics tab is opened, switched to another category and back, and moved to another range while the first answer is held; one read fails.
```

```text
The answers equal the REST answers of the same scope and the committed sample; not-allowed without numbers for an existing and a missing unit alike, not-found, invalid-request; Content-Encoding br only for the fully marked question. The chart outside the tab draws the sample's bars and opens the list behind a bar with the same columns; on the tab each answer is asked once, nothing again on the way back, throughput is not asked over REST, the held answer never shows as ready, and only the failed chart says it could not be loaded.
```

```text
The check of the right is left out or runs after the unit lookup; two fields share a database context; the leaf unit's view is ignored; an item is listed per day; an unmarked field is compressed; the bridge asks a second time; the chart needs a value from the tab
```

##### Promises

P1

P2

P3

P4

P5

P6

P8

P9

#### Prefactoring

```text
L3 to L4, commits 1 to 3 before any schema field. Backend: split-now does not apply, each touched production file holds one type; the row rules of WorkItemDto, RunChartWorkItemDto, PortfolioRunChartWorkItemDto and WorkItemEstimateDto move to FlowItem, FlowItemEstimate and FlowItemReader, and the private pair IsBlockedIn and RowsOf leaves both controllers, so that the schema and REST read one row. Frontend: useMetricsData.ts moves from src/hooks to the module's dashboard folder, so that it may import the new reads; the three views move to charts.
```

```text
JSON of every REST metrics answer; what the tab shows and asks
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkItemDtoTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemDtoTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Order of commits. (1) Rows: FlowItem, FlowItemEstimate, FlowItemReader; WorkItemDto, RunChartWorkItemDto, PortfolioRunChartWorkItemDto, WorkItemEstimateDto and RunChartDataDto are built from the row; IsBlockedIn and RowsOf leave both controllers. (2) Units and days: MeasuredUnits, ItemsPerDay, ItemsPerDayReader; throughput, arrivals and started of both controllers answer through them. (3) Frontend: useMetricsData.ts and its two test files move to the module, the four throughput and arrivals views move to charts, with new imports only. (4) Compression mark, decision and provider. (5) Schema. (6) Reads, charts, bridge. (7) ADR-270 and ARCHITECTURE.md. Commits 1 to 3 change no behaviour.
```

```text
FlowItem is a sealed record in Application. It owns what WorkItemDto works out today: the state shown, started date for that state, Cycle Time, age, and the three days in the instance's zone. FlowItem.Of(item, clock) gives the row of today; OnDay(day, stateOnThatDay) gives the row of a past day; Blocked(blocked, since) and WithEstimate(estimate) add what FlowItemReader looks up. Fields: Id, ReferenceId, Name, Type, State, StateCategory, Url, ParentReferenceId, IsFeature, IsBlocked, StartedDate, ClosedDate, CurrentStateEnteredAt, StartedDay, ClosedDay, CurrentStateEnteredDay, CycleTime, WorkItemAge, Estimate, Tags, AdditionalFieldValues, Size, OwningUnitName. Size and OwningUnitName are null for a Work Item and for a Feature hold Size and OwningTeam. The older public constructors of WorkItemDto stay and delegate to the row, so FeatureDto and FeaturesController are untouched.
```

```text
FlowItemReader.Rows(UnitOnItsConnection unit, IEnumerable<WorkItemBase> items) answers one row per distinct item, asks IBlockedItemService once per item and EstimateNormalizer for the estimate. RowsOnDay(unit, items, day) sets the age of items in Doing to that day, as RunChartWorkItemDto does; wipOverTime uses it now. It holds IBlockedItemService and ILighthouseClock only.
```

```text
MeasuredUnits.Find(UnitId) answers UnitOnItsConnection or null, through IUnitReader and IConnectionReader, for both kinds of unit. ItemsPerDayReader answers Throughput(unit, from, to, ThroughputView) and Started(unit, from, to). A leaf unit is asked through IThroughputViewQuery, any other through IUnitThroughput, where the view changes nothing, as REST does today. Blackout days come from IChartBlackoutDays.
```

```text
Schema types of S1, C# name in brackets. FlowMetrics (FlowMetricsOfRange, no field of its own). ItemsPerDay (ItemsPerDay): total Int!, days [DayOfItems!]!, items [FlowItem!]!, blackoutDays [Int!]!. DayOfItems: itemIds [Int!]!. FlowItem (FlowItemType over FlowItem, fields bound one by one): the fields above; url, dates, days, estimate, size, owningUnitName nullable, all others not null; stateCategory is an enum. ItemEstimate (FlowItemEstimate): value, displayValue, unit, all nullable. AdditionalFieldAnswer: definitionId Int!, value String. MetricTotal: total Int!, dailyAverage Float!, comparison MetricComparison!. MetricComparison: direction TrendDirection!, metricLabel, currentLabel, currentValue, previousLabel, previousValue, percentageDelta, detailRows [ComparisonDetail!]. TrendDirection: UP, DOWN, FLAT, NONE. ThroughputView (ThroughputViewChoice): UNFILTERED, FILTERED.
```

```text
Fields added to FlowMetrics by ThroughputFields and ArrivalsFields: throughput(view: ThroughputView! = UNFILTERED): ItemsPerDay!, throughputComparison: MetricTotal!, arrivals: ItemsPerDay!, arrivalsComparison: MetricTotal!. Each Cost(10) and SafeToCompress. No field of S1 is null for a level: all four exist on every level.
```

```text
Range check: UnitFlowMetricsField.GetFlowMetrics([Parent] UnitId unit, DateOnly from, DateOnly to) calls FlowMetricsOfRange.Of, the only place that compares the two, and throws GraphQLException with code invalid-request and the text REST answers. UnitAccessCheck puts the right in front of this resolver and Query.unit has already answered not-found, so the check runs once per flowMetrics field and after both.
```

```text
The library's DateTime scalar comes in with startedDate, closedDate and currentStateEnteredAt. codegen.ts maps it to string, or type generation stops. The item list needs the instants, because it shows the day in the reader's own time zone. FlowItemType hands them out as UTC instants.
```

```text
What the item list behind a bar and View Data need, checked in WorkItemsDialog, workItemColumns and the two contexts closedItems and arrivals: referenceId, name, url, type, state, stateCategory, owningUnitName, startedDate, closedDate, cycleTime, workItemAge, estimate, parentReferenceId, isBlocked, size, startedDay, closedDay. The filter preview also needs tags and additionalFieldValues. The unmoved flow diagram and process behaviour charts take the same rows from the bridge, so currentStateEnteredAt and currentStateEnteredDay are asked too. Not asked: forecasts, which these answers never carried although the column is offered for Features, named Cycle Times (always empty here), blocked since (always null here), staleness.
```

```text
Readers of throughput and arrivals today. Moves: the throughput and arrivals charts, their two tiles, and through the bridge the flow diagram, the ratings and the item lookup of the process behaviour charts. Stays on REST: BacktestForecaster. No other caller: the forecast view reads only forecast inputs, reports read frozen numbers, Overview reads neither.
```

```text
ChartUnit: { level, number, updatedAt, itemWord, itemsWord, hasThroughputFilter } in S1; later slices add the settings their charts show. chartUnitOf(entity, level, settings) builds it on the tab. useChartUnit({ level, number }) builds it outside from UnitService.getUnit and getUnitSettings, so a unit key and a range are enough; it reports loading and failure like a read. BaseMetricsView gets the level as a required property from its two callers.
```

```text
useThroughputChart(unit, range, settings) reads throughput and, when the filter is on, throughput FILTERED. useTotalThroughputTile and useTotalArrivalsTile read their comparison and, for the rating, throughput and arrivals. useArrivalsChart reads arrivals and throughput. widgetNodes, categoryMetadata, widgetFooters and widgetViewData drop these four widget keys; the rating and trend functions they call are reused as they are. BaseMetricsView draws a moved widget with MovedWidget, which runs the hook and hands the result to WidgetShell.
```

```text
E2E: MetricsPage.holdAnswersForWindowStarting holds back requests to a metrics address by their query text, which no longer sees throughput and arrivals. It also holds a post to /api/graphql whose variables carry from equal to the start day. No other page object or spec waits for a throughput or arrivals address.
```

```text
Slow tests: MetricsEndpointIntegrationTest checks the operations endpoint and stays. The throughput and arrivals rows of BaseMetricsView.loading.test.tsx, BaseMetricsView.test.tsx and useMetricsData.test.ts move to the hooks' .test.ts files; one component test per moved view stays for the wiring.
```

```text
Measured in this slice, on demo data, for the slice record: bytes and time of the four answers over REST before and over GraphQL after, compressed and not.
```

```text
Edits the acceptance designer makes to a finished support, GraphQlAtThePortTest.cs, once: TheSchemaLighthouseBuilds also registers AddFlowMetrics, because without it the committed-schema test would take the services of the metric fields for arguments; and Seed and the harness become protected, so FlowMetricsAtThePortTest can store items. Both compile today and change no answer. FlowMetricsAtThePortTest is the new shared base of part A: a leaf unit and an upper unit with a connection, estimation, tags, one blackout day, items closed and started over several days, and a way to ask the REST controller of the same scope without a host. Later slices use it and do not edit it.
```

```text
OnlyMarkedAnswersAreCompressedTest runs without a host: it maps the GraphQL address on a small endpoint builder, puts UseResponseCompression of an ApplicationBuilder with the real provider in front of it, and sends a DefaultHttpContext that accepts br. Its unmarked fields are test classes that extend Query, Unit and FlowItem. Red today because no posted answer is compressed; the rows that expect no compression guard the rule and are green from the start.
```

##### Constraints

None.

##### Reuse

FlowItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

CreateNew

```text
The row of any level; owns age, days and state shown. WorkItemDto cannot be it, because Application may name no API type
```

FlowItemEstimate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemEstimate\.cs

CreateNew

```text
Value, display value and unit of an estimate; the rule of WorkItemEstimateDto.For moves here
```

FlowItemReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

CreateNew

```text
Blocked and estimate for the rows of one unit; replaces the private pair IsBlockedIn and RowsOf in each controller
```

MeasuredUnits

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MeasuredUnits\.cs

CreateNew

```text
A unit with its connection by UnitId; the same lookup in APIHelpers is an API type and split by kind of unit
```

ItemsPerDay

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDay\.cs

CreateNew

```text
Each item once, ids per day, blackout days, total. RunChartData repeats an item per day and stays for the calculation
```

ItemsPerDayReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

CreateNew

```text
Throughput and started items of any unit as ItemsPerDay
```

UnitFlowMetricsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsField\.cs

CreateNew

```text
Unit.flowMetrics; UnitRead, Cost(10), SafeToCompress
```

FlowMetricsOfRange

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfRange\.cs

CreateNew

```text
Unit key and range; the one place that refuses a reversed range
```

FlowMetricsType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsType\.cs

CreateNew

```text
Names the type FlowMetrics and says what null means
```

ThroughputFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputFields\.cs

CreateNew

```text
throughput and throughputComparison
```

ArrivalsFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ArrivalsFields\.cs

CreateNew

```text
arrivals and arrivalsComparison
```

ItemsPerDayType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsPerDayType\.cs

CreateNew

```text
Schema type of an answer over days
```

DayOfItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/DayOfItems\.cs

CreateNew

```text
Ids of one day
```

FlowItemType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

CreateNew

```text
Schema type of the row, fields bound one by one so a new member of FlowItem does not reach the schema unseen
```

AdditionalFieldAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AdditionalFieldAnswer\.cs

CreateNew

```text
Definition id and value; GraphQL has no dictionary
```

MetricTotal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricTotal\.cs

CreateNew

```text
Total, daily average and comparison
```

MetricComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricComparison\.cs

CreateNew

```text
Schema type over InfoWidgetComparisonDto
```

ComparisonDetail

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ComparisonDetail\.cs

CreateNew

```text
One detail row of a comparison
```

TrendDirection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TrendDirection\.cs

CreateNew

```text
Closed enum with the mapping from up, down, flat, none
```

ThroughputViewChoice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputViewChoice\.cs

CreateNew

```text
Enum ThroughputView with the mapping to the ThroughputView of Contracts, which is a record and no enum
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers the readers; AddFlowMetricsToSchema
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
AddGraphQlSchema joins AddFlowMetricsToSchema
```

SafeToCompressAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAttribute\.cs

CreateNew

```text
The mark a module puts on a field
```

SafeToCompressAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAnswer\.cs

CreateNew

```text
What the address tells the compression provider
```

GraphQlAnswerCompression

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlAnswerCompression\.cs

CreateNew

```text
Decides over document and schema
```

GraphQlEndpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs\:11

Extend

```text
Asks for the decision and sets the feature before the first byte
```

BreachSafeResponseCompressionProvider

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/BreachSafeResponseCompressionProvider\.cs\:13

Extend

```text
Lets an answer with the feature through beside GET and HEAD
```

UnitQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs\:11

Extend

```text
Marks Query.unit
```

UnitType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs\:9

Extend

```text
Marks level and number, which are resolver methods
```

RunChartWorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs\:11

Extend

```text
Built from FlowItem; JSON unchanged
```

PortfolioRunChartWorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioRunChartWorkItemDto\.cs\:12

Extend

```text
Built from FlowItem; JSON unchanged
```

RunChartDataDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs\:19

Extend

```text
Built from ItemsPerDay; no longer remembers who is blocked
```

WorkItemEstimateDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs\:7

Extend

```text
Built from FlowItemEstimate
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
throughput, arrivals, wipOverTime answer through the readers; still names IThroughputViewQuery for predictability and process behaviour
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
throughput, arrivals, started, wipOverTime answer through the readers
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Constructor parameters
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Constructor parameters
```

RunChartPayloadContractDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/RunChartPayloadContractDtoTest\.cs\:8

Extend

```text
Builds the DTO from the row; the asserted JSON stays
```

FlowMetricsWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs\:29

Extend

```text
Registers the new readers for scenarios at the port
```

FlowItemReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

CreateNew

```text
Blocked once per item, estimate, Feature fields, age only for items in Doing
```

ItemsPerDayReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemsPerDayReaderTest\.cs

CreateNew

```text
Days and ids, leaf view against upper unit, unit without connection
```

BreachSafeResponseCompressionProviderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/BreachSafeResponseCompressionProviderTest\.cs\:20

Extend

```text
Rows for a posted answer with and without the feature
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Lists UnitFlowMetricsField among the GraphQL adapters that carry Access's declaration
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Rows for the new Application types
```

ModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:11

Extend

```text
Namespace row Modules.FlowMetrics.Adapters.GraphQl
```

PlatformLaneMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs\:47

Extend

```text
The three new types of Platform/Host
```

Bounded

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
Edge Access to Flow metrics, Contracts only
```

Lighthouse

ARCHITECTURE\.md\:1

Extend

```text
Section 4: Flow metrics adds its fields to the schema and names Access's Contracts for it
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Rewritten by the committed-schema test's switch
```

codegen

Lighthouse\.Frontend\/codegen\.ts\:1

Extend

```text
Maps DateTime to string
```

index

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

CreateNew

```text
The entry: charts of S1, useChartUnit, MovedWidget, KeptReads, useMetricsData
```

metricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

CreateNew

```text
Key, options and print mode of every read; reuses metricsQueryOptions
```

flowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

CreateNew

```text
The fragment of a row and its mapping to the row the item list takes
```

itemsPerDay

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts

CreateNew

```text
The fragment of an answer over days and its mapping to RunChartData
```

metricTotal

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricTotal\.ts

CreateNew

```text
The fragment of total and comparison and its mapping
```

throughputRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputRead\.ts

CreateNew

```text
Throughput by view
```

throughputComparisonRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputComparisonRead\.ts

CreateNew

```text
Total and comparison of throughput
```

arrivalsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsRead\.ts

CreateNew

```text
Arrivals
```

arrivalsComparisonRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsComparisonRead\.ts

CreateNew

```text
Total and comparison of arrivals
```

standAloneChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/standAloneChart\.ts

CreateNew

```text
What a chart hook gives to a frame
```

chartUnit

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

CreateNew

```text
ChartUnit and chartUnitOf
```

useChartUnit

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts

CreateNew

```text
ChartUnit from a unit key alone
```

useThroughputChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.tsx

CreateNew

```text
Hook; takes the filter setting from outside
```

ThroughputBody

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputBody\.tsx

CreateNew

```text
Body, from ThroughputRunChartCard without its request
```

ThroughputChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx

CreateNew

```text
Hook and body in a WidgetShell, for a place that has only a unit and a range
```

useTotalThroughputTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/useTotalThroughputTile\.tsx

CreateNew

```text
Hook of the tile with trend and rating
```

TotalThroughputBody

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/TotalThroughputBody\.tsx

CreateNew

```text
Body, from TotalThroughputWidget
```

useArrivalsChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.tsx

CreateNew

```text
Hook over BarRunChart, whose list context is arrivals
```

useTotalArrivalsTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/useTotalArrivalsTile\.tsx

CreateNew

```text
Hook of the tile with trend and rating
```

TotalArrivalsBody

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/TotalArrivalsBody\.tsx

CreateNew

```text
Body, from TotalArrivalsWidget
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

CreateNew

```text
Moved from src/hooks; takes throughput, arrivals and their totals from the new reads
```

KeptReads

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx

CreateNew

```text
Keeps the reads of visited categories in use
```

MovedWidget

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx

CreateNew

```text
Runs a chart hook and fills WidgetShell
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

CreateNew

```text
Widget key to chart and its reads
```

useMetricsData\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

CreateNew

```text
Moved; the throughput and arrivals rows go to the chart hooks
```

metricsDataModules\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx

CreateNew

```text
Moved
```

KeptReads\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.test\.tsx

CreateNew

```text
Away and back asks nothing, also after a failed read; a new range asks
```

useThroughputChart\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.test\.ts

CreateNew

```text
Status, filter, View Data, rating rows from the tab's tests
```

useArrivalsChart\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.test\.ts

CreateNew

```text
Same for arrivals and both tiles
```

itemsPerDay\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.test\.ts

CreateNew

```text
The way back to days; no size or owner on a Work Item
```

useMetricsData

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.ts

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It moved to modules/flow-metrics/dashboard/useMetricsData.ts. CreateNew is the only word the tool accepts for a path that is gone.
```

mockBlackoutPeriodService

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.test\.ts

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It moved to modules/flow-metrics/dashboard/useMetricsData.test.ts. CreateNew is the only word the tool accepts for a path that is gone.
```

serviceWith

Lighthouse\.Frontend\/src\/hooks\/metricsDataModules\.test\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It moved to modules/flow-metrics/dashboard/metricsDataModules.test.tsx. CreateNew is the only word the tool accepts for a path that is gone.
```

frontendRoot

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts\:9

Extend

```text
The two exceptions of useMetricsData leave the shrinking list and the count in the test's name
```

frontendRoot

Lighthouse\.Frontend\/src\/fileSize\.enforcement\.test\.ts\:15

Extend

```text
The moved file's row follows it
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:89

Extend

```text
Level property; moved widgets through MovedWidget and KeptReads
```

buildPbcNode

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:76

Extend

```text
Drops the four moved widgets; the flow diagram keeps the bridge's data
```

categoryMetadata

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:212

Extend

```text
Drops what the four moved widgets fetch; keeps their place, title and trend
```

ViewDataInputs

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:27

Extend

```text
Drops the four moved widgets
```

RagFooter

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts\:41

Extend

```text
Drops the ratings of the four moved widgets
```

ThroughputRunChartCard

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It became modules/flow-metrics/charts/throughput/ThroughputBody.tsx. CreateNew is the only word the tool accepts for a path that is gone.
```

mockCanUsePremiumFeatures

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.test\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. Its rows went to useThroughputChart.test.ts and ThroughputBody.test.tsx in modules/flow-metrics/charts/throughput. CreateNew is the only word the tool accepts for a path that is gone.
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.loading\.test\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. Its rows went to useThroughputChart.test.ts and ThroughputBody.test.tsx in modules/flow-metrics/charts/throughput. CreateNew is the only word the tool accepts for a path that is gone.
```

TotalThroughputWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It became modules/flow-metrics/charts/totalThroughput/TotalThroughputBody.tsx. CreateNew is the only word the tool accepts for a path that is gone.
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.test\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. Its rows went to modules/flow-metrics/charts/TotalBody.test.tsx and charts/arrivals/useArrivalsChart.test.ts. CreateNew is the only word the tool accepts for a path that is gone.
```

TotalArrivalsWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. It became modules/flow-metrics/charts/totalArrivals/TotalArrivalsBody.tsx. CreateNew is the only word the tool accepts for a path that is gone.
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.test\.tsx

CreateNew

```text
The file existed when S1 was designed; S1 removed it and it is not created again. Its rows went to modules/flow-metrics/charts/TotalBody.test.tsx and charts/arrivals/useArrivalsChart.test.ts. CreateNew is the only word the tool accepts for a path that is gone.
```

render

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:750

Extend

```text
Level property; rows of the four widgets leave
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:309

Extend

```text
Level property; rows of the four widgets leave
```

RENDER\_HEAVY

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.cumulativeStateTimeDialog\.test\.tsx\:153

Extend

```text
Level property
```

AnyMetricsService

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.hooks\.test\.tsx\:15

Extend

```text
Import of the moved hook
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts\:16

Extend

```text
The four widgets fetch nothing through the old hook
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts\:12

Extend

```text
Rows of the four widgets leave
```

TeamMetricsView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:34

Extend

```text
Passes its level
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:18

Extend

```text
Passes its level
```

MetricsPage

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts\:932

Extend

```text
Holds back posted questions for the window too
```

WorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs\:12

Extend

```text
Built from FlowItem; JSON unchanged
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Changed

```text
The row of any level; owns age, days and state shown. WorkItemDto cannot be it, because Application may name no API type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemEstimate\.cs

Changed

```text
Value, display value and unit of an estimate; the rule of WorkItemEstimateDto.For moves here
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

Changed

```text
Blocked and estimate for the rows of one unit; replaces the private pair IsBlockedIn and RowsOf in each controller
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MeasuredUnits\.cs

Changed

```text
A unit with its connection by UnitId; the same lookup in APIHelpers is an API type and split by kind of unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDay\.cs

Changed

```text
Each item once, ids per day, blackout days, total. RunChartData repeats an item per day and stays for the calculation
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

Changed

```text
Throughput and started items of any unit as ItemsPerDay
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsField\.cs

Changed

```text
Unit.flowMetrics; UnitRead, Cost(10), SafeToCompress
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfRange\.cs

Changed

```text
Unit key and range; the one place that refuses a reversed range
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsType\.cs

Changed

```text
Names the type FlowMetrics and says what null means
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputFields\.cs

Changed

```text
throughput and throughputComparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ArrivalsFields\.cs

Changed

```text
arrivals and arrivalsComparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsPerDayType\.cs

Changed

```text
Schema type of an answer over days
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/DayOfItems\.cs

Changed

```text
Ids of one day
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Changed

```text
Schema type of the row, fields bound one by one so a new member of FlowItem does not reach the schema unseen
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AdditionalFieldAnswer\.cs

Changed

```text
Definition id and value; GraphQL has no dictionary
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricTotal\.cs

Changed

```text
Total, daily average and comparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/MetricComparison\.cs

Changed

```text
Schema type over InfoWidgetComparisonDto
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ComparisonDetail\.cs

Changed

```text
One detail row of a comparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/TrendDirection\.cs

Changed

```text
Closed enum with the mapping from up, down, flat, none
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ThroughputViewChoice\.cs

Changed

```text
Enum ThroughputView with the mapping to the ThroughputView of Contracts, which is a record and no enum
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Registers the readers; AddFlowMetricsToSchema
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
AddGraphQlSchema joins AddFlowMetricsToSchema
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAttribute\.cs

Changed

```text
The mark a module puts on a field
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/SafeToCompressAnswer\.cs

Changed

```text
What the address tells the compression provider
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlAnswerCompression\.cs

Changed

```text
Decides over document and schema
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Changed

```text
Asks for the decision and sets the feature before the first byte
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/BreachSafeResponseCompressionProvider\.cs

Changed

```text
Lets an answer with the feature through beside GET and HEAD
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

Changed

```text
Marks Query.unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs

Changed

```text
Marks level and number, which are resolver methods
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Changed

```text
Built from FlowItem; JSON unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartWorkItemDto\.cs

Changed

```text
Built from FlowItem; JSON unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioRunChartWorkItemDto\.cs

Changed

```text
Built from FlowItem; JSON unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/RunChartDataDto\.cs

Changed

```text
Built from ItemsPerDay; no longer remembers who is blocked
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs

Changed

```text
Built from FlowItemEstimate
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
throughput, arrivals, wipOverTime answer through the readers; still names IThroughputViewQuery for predictability and process behaviour
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
throughput, arrivals, started, wipOverTime answer through the readers
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Changed

```text
Constructor parameters
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Changed

```text
Constructor parameters
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/RunChartPayloadContractDtoTest\.cs

Changed

```text
Builds the DTO from the row; the asserted JSON stays
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Changed

```text
Registers the new readers for scenarios at the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

Changed

```text
Blocked once per item, estimate, Feature fields, age only for items in Doing
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemsPerDayReaderTest\.cs

Changed

```text
Days and ids, leaf view against upper unit, unit without connection
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/BreachSafeResponseCompressionProviderTest\.cs

Changed

```text
Rows for a posted answer with and without the feature
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
Lists UnitFlowMetricsField among the GraphQL adapters that carry Access's declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
Rows for the new Application types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Changed

```text
Namespace row Modules.FlowMetrics.Adapters.GraphQl
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Changed

```text
The three new types of Platform/Host
```

document

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Changed

```text
Edge Access to Flow metrics, Contracts only
```

document

ARCHITECTURE\.md

Changed

```text
Section 4: Flow metrics adds its fields to the schema and names Access's Contracts for it
```

contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Rewritten by the committed-schema test's switch
```

implementation

Lighthouse\.Frontend\/codegen\.ts

Changed

```text
Maps DateTime to string
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
The entry: charts of S1, useChartUnit, MovedWidget, KeptReads, useMetricsData
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

Changed

```text
Key, options and print mode of every read; reuses metricsQueryOptions
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Changed

```text
The fragment of a row and its mapping to the row the item list takes
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.ts

Changed

```text
The fragment of an answer over days and its mapping to RunChartData
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricTotal\.ts

Changed

```text
The fragment of total and comparison and its mapping
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputRead\.ts

Changed

```text
Throughput by view
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/throughputComparisonRead\.ts

Changed

```text
Total and comparison of throughput
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsRead\.ts

Changed

```text
Arrivals
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/arrivalsComparisonRead\.ts

Changed

```text
Total and comparison of arrivals
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/standAloneChart\.ts

Changed

```text
What a chart hook gives to a frame
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Changed

```text
ChartUnit and chartUnitOf
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts

Changed

```text
ChartUnit from a unit key alone
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.tsx

Changed

```text
Hook; takes the filter setting from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputBody\.tsx

Changed

```text
Body, from ThroughputRunChartCard without its request
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/ThroughputChart\.tsx

Changed

```text
Hook and body in a WidgetShell, for a place that has only a unit and a range
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/useTotalThroughputTile\.tsx

Changed

```text
Hook of the tile with trend and rating
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalThroughput\/TotalThroughputBody\.tsx

Changed

```text
Body, from TotalThroughputWidget
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.tsx

Changed

```text
Hook over BarRunChart, whose list context is arrivals
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/useTotalArrivalsTile\.tsx

Changed

```text
Hook of the tile with trend and rating
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/totalArrivals\/TotalArrivalsBody\.tsx

Changed

```text
Body, from TotalArrivalsWidget
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
Moved from src/hooks; takes throughput, arrivals and their totals from the new reads
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx

Changed

```text
Keeps the reads of visited categories in use
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx

Changed

```text
Runs a chart hook and fills WidgetShell
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
Widget key to chart and its reads
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Changed

```text
Moved; the throughput and arrivals rows go to the chart hooks
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx

Changed

```text
Moved
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.test\.tsx

Changed

```text
Away and back asks nothing, also after a failed read; a new range asks
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/throughput\/useThroughputChart\.test\.ts

Changed

```text
Status, filter, View Data, rating rows from the tab's tests
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/arrivals\/useArrivalsChart\.test\.ts

Changed

```text
Same for arrivals and both tiles
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsPerDay\.test\.ts

Changed

```text
The way back to days; no size or owner on a Work Item
```

implementation

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.ts

Changed

```text
Removed: moved to the module
```

test

Lighthouse\.Frontend\/src\/hooks\/useMetricsData\.test\.ts

Changed

```text
Removed: moved to the module
```

test

Lighthouse\.Frontend\/src\/hooks\/metricsDataModules\.test\.tsx

Changed

```text
Removed: moved to the module
```

test

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Changed

```text
The two exceptions of useMetricsData leave the shrinking list and the count in the test's name
```

test

Lighthouse\.Frontend\/src\/fileSize\.enforcement\.test\.ts

Changed

```text
The moved file's row follows it
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
Level property; moved widgets through MovedWidget and KeptReads
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
Drops the four moved widgets; the flow diagram keeps the bridge's data
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
Drops what the four moved widgets fetch; keeps their place, title and trend
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Changed

```text
Drops the four moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Changed

```text
Drops the ratings of the four moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.tsx

Changed

```text
Removed: became ThroughputBody
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/ThroughputRunChartCard\.loading\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.tsx

Changed

```text
Removed: became TotalThroughputBody
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalThroughputWidget\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.tsx

Changed

```text
Removed: became TotalArrivalsBody
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/TotalArrivalsWidget\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Changed

```text
Level property; rows of the four widgets leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Changed

```text
Level property; rows of the four widgets leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.cumulativeStateTimeDialog\.test\.tsx

Changed

```text
Level property
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.hooks\.test\.tsx

Changed

```text
Import of the moved hook
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Changed

```text
The four widgets fetch nothing through the old hook
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Changed

```text
Rows of the four widgets leave
```

implementation

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Changed

```text
Passes its level
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Changed

```text
Passes its level
```

implementation

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts

Changed

```text
Holds back posted questions for the window too
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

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

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Extend

```text
Staleness and the Feature key; blocked since, OnDay and InState are there since S1
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

Extend

```text
Hands each row the staleness policy of its unit; constructor unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

Extend

```text
Work in progress per day for every level, over the InProgress it has since S1
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IFlowItemKey\.cs

Create

```text
The Feature's id or none, for other contexts that add a field to the row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsOnDayField\.cs

Create

```text
Unit.flowMetricsOn
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfDay\.cs

Create

```text
Unit key and day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOnDayType\.cs

Create

```text
Names the type and says what null means
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsInProgressFields\.cs

Create

```text
itemsInProgress and totalWorkItemAge
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WorkInProgressFields\.cs

Create

```text
workInProgress, wipComparison, totalWorkItemAgeComparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityFields\.cs

Create

```text
predictability and its comparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/SnapshotComparison\.cs

Create

```text
Count and comparison of two days
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityScore\.cs

Create

```text
Score, percentiles and results without a dictionary
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Extend

```text
blockedSince and staleness
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemStaleness\.cs

Create

```text
Reasons as a closed enum
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastField\.cs

Create

```text
FlowItem.forecasts, loaded for all rows at once from the Features IFeatureWorkReader gives; asks Access who asks and which unit names they may see
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

Create

```text
Dates, units without forecast, reasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
AddForecastingToSchema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Joins Forecasting's schema part; no longer registers UnitsOpenToReaderLookup
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Extend

```text
Staleness, blocked since and state on a day from the row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Takes the row for the common part; reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

Extend

```text
Staleness rows from the host tests; builds the reader as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastFieldTest\.cs

Create

```text
One load for many rows, null for a Work Item, a hidden unit is counted and not named
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleScenarios\.cs

Extend

```text
Rows move to the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleSpecifications\.cs

Extend

```text
Rows move to the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
The moved class leaves the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Lists UnitFlowMetricsOnDayField, FlowItemForecastField and OutlookReason; the comment covers them
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
UnitsOpenToReader reached but not published until the field; with the field IFlowItemKey, IUnitsOpenToReaderQuery and UnitsOpenToReader published in place and RequestCaller reached but not published
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Extend

```text
Staleness, blocked since, forecasts, as a second fragment so S1's reads stay as small; the one place that turns a kind of the schema into the model's word
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts

Create

```text
Items in progress on a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/totalWorkItemAgeRead\.ts

Create

```text
Total age on a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workInProgressRead\.ts

Create

```text
Work in progress per day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/snapshotComparisonRead\.ts

Create

```text
WIP and total age against the day before the range
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityRead\.ts

Create

```text
Score by view
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityComparisonRead\.ts

Create

```text
Score against the range before
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Extend

```text
WIP limit, SLE, doing states, stale limits
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressChart\.tsx

Create

```text
WIP over time
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

Create

```text
Total age over time
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useFlowDiagram\.tsx

Create

```text
Flow diagram from three reads
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx

Create

```text
WIP tile; SLE risk from outside until part B
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useStaleTile\.tsx

Create

```text
Stale items tile
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeTile\.tsx

Create

```text
Total age tile
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Create

```text
Aging chart; SLE risk, percentiles and age per state from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityTile\.tsx

Create

```text
Score tile
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx

Create

```text
Score chart; filter setting from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/PredictabilityBody\.tsx

Create

```text
Body, from PredictabilityScoreDetailsWidget without its request
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressCharts\.test\.ts

Create

```text
Status, trend, rating and View Data rows from the tab's tests
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.test\.ts

Create

```text
Same for predictability
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.tsx

Extend

```text
Removed: became PredictabilityBody
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.loading\.test\.tsx

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useFilteredView\.ts

Extend

```text
Removed: both users have moved
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Edge Access to Forecasting, Access owns which unit names a reader may see, Forecasting adds a field to the row through Flow metrics' Contracts
```

ARCHITECTURE\.md

Extend

```text
Section 4: Forecasting's schema part and its edge to Access's Contracts
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Rewritten by the committed-schema test's switch: flowMetricsOn, work in progress, age, predictability, forecasts
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
Exports the charts of this slice
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
Rows for the widgets of this slice; useChart takes the extras of the tab
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Extend

```text
Four keys and their REST calls leave; three answers come from the new reads
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Extend

```text
Rows of the moved answers go to the charts' hooks
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
Drops what the moved widgets fetch
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Extend

```text
The moved widgets fetch nothing through the old hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Extend

```text
Drops the ratings of the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
Drops the state and data only the moved widgets used
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Rows for new Application and Contracts types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers ItemListReader; adds the fields of this slice to the schema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs

Create

```text
Moved from API/DTO: the readable upper units and the names of the readable leaf units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IUnitsOpenToReaderQuery\.cs

Create

```text
The one question another context asks; Access's IRbacAdministrationService answers ids and no names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitsOpenToReaderLookup\.cs

Create

```text
Moved from API; implements the query
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Registers the lookup and the query as one instance per scope
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

Extend

```text
Removed: moved to Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

Extend

```text
Removed: moved to Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReason\.cs

Create

```text
The rule of OutlookReasonDto: kind, count, readable names and level of a reason without a forecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReasonKind\.cs

Create

```text
Closed kinds: UnitHasNoForecast, ItemHasNoWorkItems, ItemHasNoChildren; NoForecastReason carries ids and is no enum
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

Extend

```text
Only the REST shape, filled from OutlookReason; keeps the words of the kind
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Reasons filled from OutlookReason; import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
Reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs

Extend

```text
Reasons filled from OutlookReason
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Extend

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Import of the lookup
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Import of the lookup
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
Import of the lookup
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/UnitsOpenToReaderLookupTest\.cs

Create

```text
Moved from API beside its subject
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitsOpenToReaderLookupTest\.cs

Extend

```text
Removed: moved to Modules/Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OutlookReasonTest\.cs

Create

```text
The rows of OutlookReasonDtoTest on the type that holds the rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/OutlookReasonDtoTest\.cs

Extend

```text
Removed: its rows go to OutlookReasonTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OpenToTheReader\.cs

Extend

```text
Import of the moved types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/UpperItemRowTest\.cs

Extend

```text
Import of UnitsOpenToReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
Names the three types of Access
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

Extend

```text
The question for one day beside the one for a range
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.test\.ts

Extend

```text
Key and variables of the question for one day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/WorkInProgressChart\.tsx

Create

```text
WIP over time outside the tab, as ThroughputChart
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx

Extend

```text
Hands the extras of the tab to the chart hook
```

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Extend

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Extend

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Extend

```text
Rows of the keys that leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Create

```text
The items in progress of a unit on a day as rows; ItemsPerDayReader answers days and FlowItemReader has no ports to find items
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

Create

```text
Items in progress on a day for both kinds of unit: state, age and blocked on that day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastDate\.cs

Create

```text
A percentile of a forecast as a date, for REST and the schema; the rule sits in WhenForecastDto today, which Forecasting may not name
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WhenForecastDto\.cs

Extend

```text
Filled from ForecastDate; constructor and properties unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Extend

```text
Registers ItemListReader beside ItemsPerDayReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Builds the controller by hand: one more argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Builds the controller by hand: one more argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs

Extend

```text
Builds both controllers by hand at four places: one more argument each
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts

Create

```text
Each kind of the schema gives the word the forecast texts test for
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~WorkInProgressAndPredictabilityOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics/WorkInProgressOutsideTheTab.test.tsx src/pages/Common/MetricsView/MetricsTabWorkInProgress.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/work\-in\-progress\-answers\.json

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/WorkInProgressOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

None.

None.

#### Public oracle

```text
Ask flowMetrics { workInProgress wipComparison totalWorkItemAgeComparison predictability predictability FILTERED predictabilityComparison } and flowMetricsOn(past day) { itemsInProgress with staleness, blockedSince, state, forecasts; totalWorkItemAge } for a leaf and an upper unit; render the WIP chart from a unit key and a range; open the tab, change the range while an answer is held, let one read fail.
```

```text
Same answers as REST in the same scope and the committed sample; an item that has moved on since shows its state of that day on an upper unit; a Work Item with the number of a Feature has null forecasts; a unit the reader may not know is counted, not named. Each answer asked once and not over REST; the failed chart alone says so; the held answer is never shown as ready.
```

```text
The row's number is used as Feature number; staleness counts to today; the upper unit gives today's state; the items are read once per widget; a hidden unit is named
```

##### Promises

P1

P4

P5

P6

P9

#### Prefactoring

```text
L3 to L4, commits 1 to 4 before the schema. No production file whose types move holds several types to split; Program.cs only loses a registration. The rule for readable unit names moves from API to Access; the wording of reasons without a forecast from OutlookReasonDto and the reading of a forecast as dates from WhenForecastDto to Forecasting; staleness and the state on a day move from WorkItemDto and the controllers' wip answers into FlowItem and ItemListReader; PredictabilityScoreDetailsWidget moves into the module.
```

```text
JSON of every REST answer that names units or reasons without a forecast or carries forecast dates, JSON of wip on every level, and what the tab shows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~NamesTheReaderMayReadTest|FullyQualifiedName~UpperItemDatesAndProgressTest|FullyQualifiedName~ForecastBeyondTheHorizonTest|FullyQualifiedName~WorkItemDtoTests)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~AccessAndLicensingMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Order of commits. Every commit builds and passes the tests named with it; 1 to 4 change no behaviour. (1) Access. UnitsOpenToReader.cs moves from API/DTO to Modules/Access/Contracts and UnitsOpenToReaderLookup.cs from API to Modules/Access/Application; IUnitsOpenToReaderQuery.cs is new; AccessModule registers what Program registered; the API files that name the types get the import, DtoExtensions and PortfolioSettingDto build the EntityReferenceDto; the lookup's test moves and the six test files that name the types get the import; AccessAndLicensingMembership names the three types. Only API asks them, so ContextContractsMembership has no row for them yet. (2) Forecasting. OutlookReason.cs, OutlookReasonKind.cs and ForecastDate.cs in Modules/Forecasting/Application take over the rules of OutlookReasonDto.cs and WhenForecastDto.cs, which stay as the REST shapes; FeatureDto, FeatureListRowDto, DeliveryWithLikelihoodDto and ArchivedDeliveryProjection fill them; OutlookReasonDtoTest becomes OutlookReasonTest. AccessModuleBoundariesArchUnitTest lists OutlookReason, and ContextContractsMembership gets one row that stands until commit 6: Access.Contracts.UnitsOpenToReader in ReachedButNotPublished. (3) FlowItem.cs gets Staleness, ItemListReader.cs is new with InProgressOn(unit, day) for both kinds of unit; both controllers' wip answers read it, WorkItemDto.cs and FeatureDto.cs take the row for what they have in common. (4) Frontend: PredictabilityScoreDetailsWidget.tsx becomes PredictabilityBody.tsx. (5) Schema of Flow metrics with IFlowItemKey; AccessModuleBoundariesArchUnitTest lists UnitFlowMetricsOnDayField. (6) Forecasting's field with the remaining rows of the rule files, ADR-270 and ARCHITECTURE.md. (7) Reads, charts, movedWidgets, bridge. Commits 1, 2, 5 and 6 each run ContextContractsMembershipArchUnitTest, AccessModuleBoundariesArchUnitTest and AccessAndLicensingMembershipArchUnitTest before they are made.
```

```text
InProgressOn sits in a class of its own, ItemListReader(FlowItemReader, IBlockedHistoryQuery, IUpperUnitItems) in Flow metrics' Application, as ItemsPerDayReader does for the days, so the constructors of FlowItemReader and ItemsPerDayReader do not change and nobody who builds them is touched. The items and whether and since when each was blocked come from IBlockedHistoryQuery.InProgressAsOf on every level, handed to FlowItem.Blocked; the state on that day comes from IUpperUnitItems.StatesOn for an upper unit through FlowItem.InState, and stays today's for a leaf unit, as REST does; FlowItem.OnDay counts the age to that day, and staleness counts to it too. FlowItemReader hands each row StalenessPolicy.For(unit); staleness is worked out once in FlowItem and WorkItemDto.CarryStaleness reads it. Who builds what in commit 3: FlowMetricsModule and FlowMetricsWiring.AddTheItemsPerDayOfAUnit register ItemListReader, the container builds it, and every test that asks for a controller through a container has its ports already. TeamMetricsController and PortfolioMetricsController take it as one more constructor parameter, the last; they are built by hand in TeamMetricsControllerTest, in PortfolioMetricsControllerTests and at four places of UnitMetricsRouteHandOnTest, which change with them. RunChartPayloadContractDtoTest, FlowItemReaderTest and ItemsPerDayReaderTest build FlowItemReader or ItemsPerDayReader and need no change for it. FlowMetricsModuleLayoutArchUnitTest names ItemListReader in the same commit.
```

```text
Schema. Unit.flowMetricsOn(day): FlowMetricsOnDay!, UnitRead, Cost(10), SafeToCompress; there is no range to refuse. On FlowMetricsOnDay: itemsInProgress: [FlowItem!]!, totalWorkItemAge: Int!. On FlowMetrics: workInProgress: ItemsPerDay!, wipComparison: MetricTotal-like SnapshotComparison { count Int!, comparison }, totalWorkItemAgeComparison: SnapshotComparison!, predictability(view): PredictabilityScore! { score Float!, percentiles [PercentileDays!]!, results [OccurrenceCount!]! }, predictabilityComparison { score Float!, comparison }. FlowItem gains blockedSince DateTime and staleness { reasons, since what REST gives }, reasons a closed enum. All exist on every level.
```

```text
Forecasts. IFlowItemKey { int? FeatureId } sits in Flow metrics' Contracts; FlowItem implements it: the Feature's id, or null for a Work Item. In Forecasting, FlowItemForecastField extends the type FlowItem by its name in text and adds forecasts: ItemForecastAnswer { dates [ForecastDate!]!, unitsWithoutForecast [String!]!, outlookReasons [OutlookReason!]! { kind OutlookReasonKind!, count, names, level } }, nullable, null without a Feature or for one no longer stored. Its batch resolver answers all rows of one list at once and takes everything but the caller from the field's own services, one scope per batch: IFeatureWorkReader.FeaturesWithTheirWork (Work Items' Contracts, published already) gives the Features of the asked ids with their work and the units that hold them, read once; those Features go to IFeatureForecastContext.OfFeatures (completions only), to IUnitsOpenToReaderQuery.AmongTheUnitsOf and to ItemOutlook.Of; ILighthouseClock gives today. No Feature travels through FlowItem, and Flow metrics names nothing of Forecasting. ForecastDate (Forecasting's Application, public record: percentile, expectedDate, beyondHorizon, horizonYears, filterApplied, excludedSummary) has Of(forecast, percentile, today, blackoutPeriods) and the four usual percentiles 50, 70, 85 and 95. The API's WhenForecastDto keeps its constructor and its properties and fills them from ForecastDate; FeatureDto and FeatureListRowDto take the percentiles from it in place of their own two lists. As over REST, dates are empty when a leaf unit of the Feature has no forecast, never dates of the others alone. The resolver carries Cost(10) and SafeToCompress; everything below it is a plain property. Forecasting's schema part is joined in Program after Flow metrics. Words of the kinds: the schema says UNIT_HAS_NO_FORECAST, ITEM_HAS_NO_WORK_ITEMS and ITEM_HAS_NO_CHILDREN. The frontend's model keeps the words it has, and flowItemFields.ts alone translates, with one total record typed by the generated enum as stateCategories is there, so a new kind does not compile until it has a word; UNIT_HAS_NO_FORECAST becomes TeamHasNoForecast. OutlookReason.ts, cannotForecast.ts and outlookReasonLines.ts do not change. On the REST side OutlookReasonDto alone translates.
```

```text
The view of predictability is the same enum as for throughput. A leaf unit is scored through IThroughputViewQuery, an upper one through IUnitMetrics, where the view changes nothing. useFilteredView goes with this slice.
```

```text
Charts: WIP over time, total Work Item Age over time, flow diagram (throughput and arrivals reads of S1 plus workInProgress), total Work Item Age tile, stale items tile, predictability tile and its large chart, WIP tile, aging chart. Each hook asks through useMetricRead and returns a ChartView; each is a row { useChart, reads } in movedWidgets. The total age tile draws TotalBody; useTotalTile is not for it, because that one rates started against closed. metricRead gains the question for one day: flowMetricsOn with the last day of the range, keyed by that day instead of from and to; lastAnswers and KeptReads serve it unchanged. WorkInProgressChart is the chart that stands outside the tab, as ThroughputChart is in S1. The rating of total age over time still takes the first and last points of its process behaviour chart from the old hook until S4. WIP tile and aging chart take SLE risk from the old hook until part B; the aging chart also takes percentiles and age per state from it until S3. The tab hands those to the hook as extras through MovedWidget; outside the tab they are absent and the chart cannot be placed, which promise 6 excepts.
```

```text
Items in progress is one read asked by five widgets. Work distribution and load balance do not move here and take it through the bridge, which rebuilds Feature rows with forecasts for the item list. Fetch keys. Gone with this slice, with their REST calls: wipOverviewInfo, totalWorkItemAgeInfo, predictability, predictabilityScoreInfo. Kept as bridge over the new reads: inProgressItems, wipOverTime and totalWorkItemAge, because load balance and the process behaviour charts ask them until S4 and the item lookup until part B; throughput and arrivals stay as S1 left them. In categoryMetadata the moved widgets keep only their extras: wipOverview sleRisk; aging sleRisk, cycleTimePercentiles, ageInStatePercentiles, workItemAgePercentiles; totalWorkItemAgeOverTime pbcCore; the others nothing.
```

```text
Slow tests. Slice01ServerMarksStale: its rows go to the port on FlowItemReader and its two lines leave the list of host users. Slice01StaleSignal tests the signal a refresh raises and reads no metric, so FlowItemReader cannot carry it; it is not moved in this slice. StaleWorkItemsAcceptanceTest keeps what it asserts through the port.
```

```text
MetricsPage's hold already covers posted questions by from; it also holds those whose variables carry the window's end as day only where a scenario needs it. No spec waits for a REST address of this slice; PredictabilityOverTime.spec waits for the over-time address and changes in S4.
```

```text
Words a reader may see. Access: UnitsOpenToReader (Contracts, public sealed class) holds the readable upper units and the names of the readable leaf units, so an answer built from it cannot name another; its members are UpperUnitIds, HoldsUpperUnit, NameOf(leafUnitId) in place of Team, NamesOf(leafUnitIds) and CountOfUnnamed(leafUnitIds). IUnitsOpenToReaderQuery (Contracts, public) has the one question another context asks, AmongTheUnitsOf(user, items, cancellation). UnitsOpenToReaderLookup (Application, public) implements it and keeps its other two questions, For and AmongStoredTeamNames, for API, which goes on asking the class. AccessModule registers the class per scope and the interface as that same instance. Forecasting: OutlookReason (Application, public record of kind, count, names, level) has Of(reasons or outlook, openToReader, levelOfItem), OfUnits and OfStoredUnitNames with today's counting; it is no contract, because only API and Forecasting's own schema field use it. OutlookReasonDto stays in API with its name and four properties, filled from OutlookReason; its kind keeps the words TeamHasNoForecast, ItemHasNoWorkItems, ItemHasNoChildren, so REST answers and openapi/v1.json stay the same. FlowItemForecastField takes the caller from RequestCaller of the request's services, because its own services do not know who asks; IUnitsOpenToReaderQuery and IFeatureForecastContext come from the field's own services, so two lists asked in one request share no database context. It asks AmongTheUnitsOf once per list. A name the reader may not know is counted and not named, as today. S3 asks the same field and adds nothing.
```

```text
Edge Access to Forecasting (choice X6) stands, in Contracts only: RequestCaller, IUnitsOpenToReaderQuery and UnitsOpenToReader. Forecasting depends on Access; Access names nothing of Forecasting. Rule files: OtherOutsideTypesReachingTheApplication in AccessModuleBoundariesArchUnitTest gains Forecasting.Application.OutlookReason, Forecasting.Adapters.GraphQl.FlowItemForecastField and FlowMetrics.Adapters.GraphQl.UnitFlowMetricsOnDayField, and its comment says that Forecasting asks who the caller is and which unit names they may see; AccessAndLicensingMembership gains UnitsOpenToReaderLookup under AccessApplication and IUnitsOpenToReaderQuery and UnitsOpenToReader under AccessContracts; ContextContractsMembership gains, in the commit with the field and not before, IUnitsOpenToReaderQuery and IFlowItemKey as Seed and UnitsOpenToReader as Closure in PublishedInPlace, and RequestCaller in ReachedButNotPublished, because it holds behaviour. The rule counts a class as published only when a published signature names it, and IUnitsOpenToReaderQuery is reached by nobody before the field; from commit 2 to there UnitsOpenToReader therefore stands in ReachedButNotPublished, and the field's commit takes that row out. FlowMetricsAndForecastingPublishTheirContractsArchUnitTest and LicensingAndAccessPublishTheirContractsArchUnitTest read only types that moved into Contracts from a listed old place and do not change. ADR-270: a line under the diagram, 'Access to Forecasting: who asks and which unit names they may see, Access's Contracts only (Story 6963)', and the same edge in the mermaid map; the row Access to every context says it too; the row of Access in the table of contexts owns which unit names a reader may see; the row R-A4 names the callers from Forecasting; Flow metrics to Forecasting gains the field on the row through IFlowItemKey. ARCHITECTURE.md section 4: Forecasting adds the forecast to a row of Flow metrics in the schema, asks Access's Contracts for the caller and the readable unit names, and the module graph gains Forecasting to RBAC.
```

```text
Reuse rows of removed files. At every close the tool checks that the file and symbol of each reuse row exist, also in finished slices, so a slice that deletes a file stops the next revision of the design. S1's ten rows of removed files are therefore CreateNew with the path and no line, and their reason says that the file is gone and where it went; a row whose symbol alone is gone names one that is there. S2, S3 and S4 remove files too: the next revision after each of them does the same to that slice's rows and changes nothing else of it.
```

##### Constraints

None.

##### Reuse

IFlowItemKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IFlowItemKey\.cs

CreateNew

```text
The Feature's id or none, for other contexts that add a field to the row
```

UnitFlowMetricsOnDayField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsOnDayField\.cs

CreateNew

```text
Unit.flowMetricsOn
```

FlowMetricsOfDay

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfDay\.cs

CreateNew

```text
Unit key and day
```

FlowMetricsOnDayType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOnDayType\.cs

CreateNew

```text
Names the type and says what null means
```

ItemsInProgressFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsInProgressFields\.cs

CreateNew

```text
itemsInProgress and totalWorkItemAge
```

WorkInProgressFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WorkInProgressFields\.cs

CreateNew

```text
workInProgress, wipComparison, totalWorkItemAgeComparison
```

PredictabilityFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityFields\.cs

CreateNew

```text
predictability and its comparison
```

SnapshotComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/SnapshotComparison\.cs

CreateNew

```text
Count and comparison of two days
```

PredictabilityScore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityScore\.cs

CreateNew

```text
Score, percentiles and results without a dictionary
```

FlowItemStaleness

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemStaleness\.cs

CreateNew

```text
Reasons as a closed enum
```

FlowItemForecastField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastField\.cs

CreateNew

```text
FlowItem.forecasts, loaded for all rows at once from the Features IFeatureWorkReader gives; asks Access who asks and which unit names they may see
```

ItemForecastAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

CreateNew

```text
Dates, units without forecast, reasons
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:12

Extend

```text
AddForecastingToSchema
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
Joins Forecasting's schema part; no longer registers UnitsOpenToReaderLookup
```

WorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs\:9

Extend

```text
Staleness, blocked since and state on a day from the row
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:9

Extend

```text
Takes the row for the common part; reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

FlowItemForecastFieldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastFieldTest\.cs

CreateNew

```text
One load for many rows, null for a Work Item, a hidden unit is counted and not named
```

Slice01ServerMarksStaleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleScenarios\.cs\:15

Extend

```text
Rows move to the port
```

Slice01ServerMarksStaleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleSpecifications\.cs\:5

Extend

```text
Rows move to the port
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The moved class leaves the list
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Lists UnitFlowMetricsOnDayField, FlowItemForecastField and OutlookReason; the comment covers them
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
UnitsOpenToReader reached but not published until the field; with the field IFlowItemKey, IUnitsOpenToReaderQuery and UnitsOpenToReader published in place and RequestCaller reached but not published
```

itemsInProgressRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts

CreateNew

```text
Items in progress on a day
```

totalWorkItemAgeRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/totalWorkItemAgeRead\.ts

CreateNew

```text
Total age on a day
```

workInProgressRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workInProgressRead\.ts

CreateNew

```text
Work in progress per day
```

snapshotComparisonRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/snapshotComparisonRead\.ts

CreateNew

```text
WIP and total age against the day before the range
```

predictabilityRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityRead\.ts

CreateNew

```text
Score by view
```

predictabilityComparisonRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityComparisonRead\.ts

CreateNew

```text
Score against the range before
```

useWorkInProgressChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressChart\.tsx

CreateNew

```text
WIP over time
```

useTotalAgeOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

CreateNew

```text
Total age over time
```

useFlowDiagram

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useFlowDiagram\.tsx

CreateNew

```text
Flow diagram from three reads
```

useWipTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx

CreateNew

```text
WIP tile; SLE risk from outside until part B
```

useStaleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useStaleTile\.tsx

CreateNew

```text
Stale items tile
```

useTotalAgeTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeTile\.tsx

CreateNew

```text
Total age tile
```

useAgingChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

CreateNew

```text
Aging chart; SLE risk, percentiles and age per state from outside
```

usePredictabilityTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityTile\.tsx

CreateNew

```text
Score tile
```

usePredictabilityChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx

CreateNew

```text
Score chart; filter setting from outside
```

PredictabilityBody

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/PredictabilityBody\.tsx

CreateNew

```text
Body, from PredictabilityScoreDetailsWidget without its request
```

useWorkInProgressCharts\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressCharts\.test\.ts

CreateNew

```text
Status, trend, rating and View Data rows from the tab's tests
```

usePredictabilityChart\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.test\.ts

CreateNew

```text
Same for predictability
```

PredictabilityScoreDetailsWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.tsx\:22

Extend

```text
Removed: became PredictabilityBody
```

mockCanUsePremiumFeatures

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.test\.tsx\:22

Extend

```text
Removed: rows go to the hook's tests
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.loading\.test\.tsx\:37

Extend

```text
Removed: rows go to the hook's tests
```

useFilteredView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useFilteredView\.ts\:20

Extend

```text
Removed: both users have moved
```

Bounded

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
Edge Access to Forecasting, Access owns which unit names a reader may see, Forecasting adds a field to the row through Flow metrics' Contracts
```

Lighthouse

ARCHITECTURE\.md\:1

Extend

```text
Section 4: Forecasting's schema part and its edge to Access's Contracts
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Rewritten by the committed-schema test's switch: flowMetricsOn, work in progress, age, predictability, forecasts
```

buildPbcNode

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:76

Extend

```text
Drops the moved widgets
```

categoryMetadata

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:212

Extend

```text
Drops what the moved widgets fetch
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts\:16

Extend

```text
The moved widgets fetch nothing through the old hook
```

ViewDataInputs

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:27

Extend

```text
Drops the moved widgets
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts\:12

Extend

```text
Rows of the moved widgets leave
```

RagFooter

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts\:41

Extend

```text
Drops the ratings of the moved widgets
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:89

Extend

```text
Drops the state and data only the moved widgets used
```

render

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:750

Extend

```text
Rows of the moved widgets leave
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:309

Extend

```text
Rows of the moved widgets leave
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Rows for new Application and Contracts types
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers ItemListReader; adds the fields of this slice to the schema
```

FlowItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Staleness and the Feature key; blocked since, OnDay and InState are there since S1
```

FlowItemReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Hands each row the staleness policy of its unit; constructor unchanged
```

ItemsPerDayReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Work in progress per day for every level, over the InProgress it has since S1
```

FlowItemType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. blockedSince and staleness
```

FlowItemReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Staleness rows from the host tests; builds the reader as before
```

flowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Staleness, blocked since, forecasts, as a second fragment so S1's reads stay as small; the one place that turns a kind of the schema into the model's word
```

chartUnit

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. WIP limit, SLE, doing states, stale limits
```

index

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Exports the charts of this slice
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows for the widgets of this slice; useChart takes the extras of the tab
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Four keys and their REST calls leave; three answers come from the new reads
```

useMetricsData\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows of the moved answers go to the charts' hooks
```

UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs

CreateNew

```text
Moved from API/DTO: the readable upper units and the names of the readable leaf units
```

IUnitsOpenToReaderQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IUnitsOpenToReaderQuery\.cs

CreateNew

```text
The one question another context asks; Access's IRbacAdministrationService answers ids and no names
```

UnitsOpenToReaderLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitsOpenToReaderLookup\.cs

CreateNew

```text
Moved from API; implements the query
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:11

Extend

```text
Registers the lookup and the query as one instance per scope
```

UnitsOpenToReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs\:9

Extend

```text
Removed: moved to Access
```

UnitsOpenToReaderLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs\:14

Extend

```text
Removed: moved to Access
```

OutlookReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReason\.cs

CreateNew

```text
The rule of OutlookReasonDto: kind, count, readable names and level of a reason without a forecast
```

OutlookReasonKind

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReasonKind\.cs

CreateNew

```text
Closed kinds: UnitHasNoForecast, ItemHasNoWorkItems, ItemHasNoChildren; NoForecastReason carries ids and is no enum
```

OutlookReasonDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs\:10

Extend

```text
Only the REST shape, filled from OutlookReason; keeps the words of the kind
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:9

Extend

```text
Reasons filled from OutlookReason; import of UnitsOpenToReader
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:13

Extend

```text
Reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

ArchivedDeliveryProjection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs\:12

Extend

```text
Reasons filled from OutlookReason
```

DtoExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs\:6

Extend

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:7

Extend

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:8

Extend

```text
Import of UnitsOpenToReader
```

TeamFeaturesDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs\:10

Extend

```text
Import of UnitsOpenToReader
```

UpperItemFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs\:12

Extend

```text
Import of UnitsOpenToReader
```

FeatureDtoReadings

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs\:8

Extend

```text
Import of UnitsOpenToReader
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Extend

```text
Import of UnitsOpenToReader
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:9

Extend

```text
Import of UnitsOpenToReader
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:24

Extend

```text
Import of the lookup
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:24

Extend

```text
Import of the lookup
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:27

Extend

```text
Import of the lookup
```

UnitsOpenToReaderLookupTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/UnitsOpenToReaderLookupTest\.cs

CreateNew

```text
Moved from API beside its subject
```

UnitsOpenToReaderLookupTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitsOpenToReaderLookupTest\.cs\:15

Extend

```text
Removed: moved to Modules/Access
```

OutlookReasonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OutlookReasonTest\.cs

CreateNew

```text
The rows of OutlookReasonDtoTest on the type that holds the rule
```

OutlookReasonDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/OutlookReasonDtoTest\.cs\:9

Extend

```text
Removed: its rows go to OutlookReasonTest
```

OpenToTheReader

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OpenToTheReader\.cs\:13

Extend

```text
Import of the moved types
```

UnitSettingsForms

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs\:15

Extend

```text
Import of UnitsOpenToReader
```

FeatureDtoStartForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:18

Extend

```text
Import of UnitsOpenToReader
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:14

Extend

```text
Import of UnitsOpenToReader
```

PortfolioDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:8

Extend

```text
Import of UnitsOpenToReader
```

UpperItemRowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/UpperItemRowTest\.cs\:12

Extend

```text
Import of UnitsOpenToReader
```

AccessAndLicensingMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:11

Extend

```text
Names the three types of Access
```

metricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts\:57

Extend

```text
The question for one day beside the one for a range
```

describe

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.test\.ts\:1

Extend

```text
Key and variables of the question for one day
```

WorkInProgressChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/WorkInProgressChart\.tsx

CreateNew

```text
WIP over time outside the tab, as ThroughputChart
```

MovedWidget

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx\:19

Extend

```text
Hands the extras of the tab to the chart hook
```

metricsFetchKeys

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts\:8

Extend

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

applicabilityFor

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts\:54

Extend

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts\:1

Extend

```text
Rows of the keys that leave
```

ItemListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

CreateNew

```text
The items in progress of a unit on a day as rows; ItemsPerDayReader answers days and FlowItemReader has no ports to find items
```

ItemListReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

CreateNew

```text
Items in progress on a day for both kinds of unit: state, age and blocked on that day
```

ForecastDate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastDate\.cs

CreateNew

```text
A percentile of a forecast as a date, for REST and the schema; the rule sits in WhenForecastDto today, which Forecasting may not name
```

WhenForecastDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WhenForecastDto\.cs\:6

Extend

```text
Filled from ForecastDate; constructor and properties unchanged
```

FlowMetricsWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs\:29

Extend

```text
Registers ItemListReader beside ItemsPerDayReader
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Builds the controller by hand: one more argument
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Builds the controller by hand: one more argument
```

UnitMetricsRouteHandOnTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs\:20

Extend

```text
Builds both controllers by hand at four places: one more argument each
```

flowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts

CreateNew

```text
Each kind of the schema gives the word the forecast texts test for
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Changed

```text
Staleness and the Feature key; blocked since, OnDay and InState are there since S1
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItemReader\.cs

Changed

```text
Hands each row the staleness policy of its unit; constructor unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemsPerDayReader\.cs

Changed

```text
Work in progress per day for every level, over the InProgress it has since S1
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IFlowItemKey\.cs

Changed

```text
The Feature's id or none, for other contexts that add a field to the row
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/UnitFlowMetricsOnDayField\.cs

Changed

```text
Unit.flowMetricsOn
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOfDay\.cs

Changed

```text
Unit key and day
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowMetricsOnDayType\.cs

Changed

```text
Names the type and says what null means
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ItemsInProgressFields\.cs

Changed

```text
itemsInProgress and totalWorkItemAge
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WorkInProgressFields\.cs

Changed

```text
workInProgress, wipComparison, totalWorkItemAgeComparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityFields\.cs

Changed

```text
predictability and its comparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/SnapshotComparison\.cs

Changed

```text
Count and comparison of two days
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PredictabilityScore\.cs

Changed

```text
Score, percentiles and results without a dictionary
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Changed

```text
blockedSince and staleness
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemStaleness\.cs

Changed

```text
Reasons as a closed enum
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastField\.cs

Changed

```text
FlowItem.forecasts, loaded for all rows at once from the Features IFeatureWorkReader gives; asks Access who asks and which unit names they may see
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

Changed

```text
Dates, units without forecast, reasons
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Changed

```text
AddForecastingToSchema
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Joins Forecasting's schema part; no longer registers UnitsOpenToReaderLookup
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Changed

```text
Staleness, blocked since and state on a day from the row
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Changed

```text
Takes the row for the common part; reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/FlowItemReaderTest\.cs

Changed

```text
Staleness rows from the host tests; builds the reader as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastFieldTest\.cs

Changed

```text
One load for many rows, null for a Work Item, a hidden unit is counted and not named
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleScenarios\.cs

Changed

```text
Rows move to the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/Slice01ServerMarksStaleSpecifications\.cs

Changed

```text
Rows move to the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
The moved class leaves the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
Lists UnitFlowMetricsOnDayField, FlowItemForecastField and OutlookReason; the comment covers them
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
UnitsOpenToReader reached but not published until the field; with the field IFlowItemKey, IUnitsOpenToReaderQuery and UnitsOpenToReader published in place and RequestCaller reached but not published
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Changed

```text
Staleness, blocked since, forecasts, as a second fragment so S1's reads stay as small; the one place that turns a kind of the schema into the model's word
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/itemsInProgressRead\.ts

Changed

```text
Items in progress on a day
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/totalWorkItemAgeRead\.ts

Changed

```text
Total age on a day
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workInProgressRead\.ts

Changed

```text
Work in progress per day
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/snapshotComparisonRead\.ts

Changed

```text
WIP and total age against the day before the range
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityRead\.ts

Changed

```text
Score by view
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/predictabilityComparisonRead\.ts

Changed

```text
Score against the range before
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Changed

```text
WIP limit, SLE, doing states, stale limits
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressChart\.tsx

Changed

```text
WIP over time
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

Changed

```text
Total age over time
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useFlowDiagram\.tsx

Changed

```text
Flow diagram from three reads
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWipTile\.tsx

Changed

```text
WIP tile; SLE risk from outside until part B
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useStaleTile\.tsx

Changed

```text
Stale items tile
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeTile\.tsx

Changed

```text
Total age tile
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Changed

```text
Aging chart; SLE risk, percentiles and age per state from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityTile\.tsx

Changed

```text
Score tile
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.tsx

Changed

```text
Score chart; filter setting from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/PredictabilityBody\.tsx

Changed

```text
Body, from PredictabilityScoreDetailsWidget without its request
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useWorkInProgressCharts\.test\.ts

Changed

```text
Status, trend, rating and View Data rows from the tab's tests
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/predictability\/usePredictabilityChart\.test\.ts

Changed

```text
Same for predictability
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.tsx

Changed

```text
Removed: became PredictabilityBody
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PredictabilityScoreDetailsWidget\.loading\.test\.tsx

Changed

```text
Removed: rows go to the hook's tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useFilteredView\.ts

Changed

```text
Removed: both users have moved
```

document

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Changed

```text
Edge Access to Forecasting, Access owns which unit names a reader may see, Forecasting adds a field to the row through Flow metrics' Contracts
```

document

ARCHITECTURE\.md

Changed

```text
Section 4: Forecasting's schema part and its edge to Access's Contracts
```

contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Rewritten by the committed-schema test's switch: flowMetricsOn, work in progress, age, predictability, forecasts
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
Exports the charts of this slice
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
Rows for the widgets of this slice; useChart takes the extras of the tab
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
Four keys and their REST calls leave; three answers come from the new reads
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Changed

```text
Rows of the moved answers go to the charts' hooks
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
Drops the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
Drops what the moved widgets fetch
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Changed

```text
The moved widgets fetch nothing through the old hook
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Changed

```text
Drops the moved widgets
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Changed

```text
Drops the ratings of the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
Drops the state and data only the moved widgets used
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
Items in progress from ItemListReader, one more constructor parameter; import of the lookup; answers unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
Rows for new Application and Contracts types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Registers ItemListReader; adds the fields of this slice to the schema
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitsOpenToReader\.cs

Changed

```text
Moved from API/DTO: the readable upper units and the names of the readable leaf units
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IUnitsOpenToReaderQuery\.cs

Changed

```text
The one question another context asks; Access's IRbacAdministrationService answers ids and no names
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitsOpenToReaderLookup\.cs

Changed

```text
Moved from API; implements the query
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Changed

```text
Registers the lookup and the query as one instance per scope
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UnitsOpenToReader\.cs

Changed

```text
Removed: moved to Access
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsOpenToReaderLookup\.cs

Changed

```text
Removed: moved to Access
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReason\.cs

Changed

```text
The rule of OutlookReasonDto: kind, count, readable names and level of a reason without a forecast
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/OutlookReasonKind\.cs

Changed

```text
Closed kinds: UnitHasNoForecast, ItemHasNoWorkItems, ItemHasNoChildren; NoForecastReason carries ids and is no enum
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

Changed

```text
Only the REST shape, filled from OutlookReason; keeps the words of the kind
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Changed

```text
Reasons filled from OutlookReason; import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Changed

```text
Reasons filled from OutlookReason, percentiles from ForecastDate; import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/Archived\/ArchivedDeliveryProjection\.cs

Changed

```text
Reasons filled from OutlookReason
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Changed

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Changed

```text
Builds the EntityReferenceDto from the name; import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamFeaturesDto\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpperItemFacts\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureDtoReadings\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Changed

```text
Import of UnitsOpenToReader
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Changed

```text
Import of the lookup
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Changed

```text
Import of the lookup
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Changed

```text
Import of the lookup
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/UnitsOpenToReaderLookupTest\.cs

Changed

```text
Moved from API beside its subject
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitsOpenToReaderLookupTest\.cs

Changed

```text
Removed: moved to Modules/Access
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OutlookReasonTest\.cs

Changed

```text
The rows of OutlookReasonDtoTest on the type that holds the rule
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/OutlookReasonDtoTest\.cs

Changed

```text
Removed: its rows go to OutlookReasonTest
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OpenToTheReader\.cs

Changed

```text
Import of the moved types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitSettingsForms\.cs

Changed

```text
Import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs

Changed

```text
Import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Changed

```text
Import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Changed

```text
Import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/UpperItemRowTest\.cs

Changed

```text
Import of UnitsOpenToReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
Names the three types of Access
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.ts

Changed

```text
The question for one day beside the one for a range
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/metricRead\.test\.ts

Changed

```text
Key and variables of the question for one day
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/WorkInProgressChart\.tsx

Changed

```text
WIP over time outside the tab, as ThroughputChart
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/MovedWidget\.tsx

Changed

```text
Hands the extras of the tab to the chart hook
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Changed

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Changed

```text
wipOverviewInfo, totalWorkItemAgeInfo, predictability and predictabilityScoreInfo leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Changed

```text
Rows of the keys that leave
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Changed

```text
The items in progress of a unit on a day as rows; ItemsPerDayReader answers days and FlowItemReader has no ports to find items
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

Changed

```text
Items in progress on a day for both kinds of unit: state, age and blocked on that day
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastDate\.cs

Changed

```text
A percentile of a forecast as a date, for REST and the schema; the rule sits in WhenForecastDto today, which Forecasting may not name
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WhenForecastDto\.cs

Changed

```text
Filled from ForecastDate; constructor and properties unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Changed

```text
Registers ItemListReader beside ItemsPerDayReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Changed

```text
Builds the controller by hand: one more argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Changed

```text
Builds the controller by hand: one more argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs

Changed

```text
Builds both controllers by hand at four places: one more argument each
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts

Changed

```text
Each kind of the schema gives the word the forecast texts test for
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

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

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Extend

```text
Named Cycle Times
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeFields\.cs

Create

```text
cycleTimes and the four fields below it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimesOfDefinition\.cs

Create

```text
Unit key, range and definition
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeOutliers\.cs

Create

```text
Limit and ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileDays\.cs

Create

```text
Percentile and days, without a dictionary
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs

Create

```text
Percentiles and comparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleFields\.cs

Create

```text
withinSle
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleShare\.cs

Create

```text
Share, verdict and comparison
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AgePercentileFields\.cs

Create

```text
ageInStatePercentiles and, on a day, workItemAgePercentiles
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/StateAgePercentiles\.cs

Create

```text
One state with its percentiles
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Extend

```text
namedCycleTimes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Extend

```text
Named Cycle Times from the row
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Extend

```text
Named Cycle Times
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts

Create

```text
Closed items
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimePercentilesRead\.ts

Create

```text
Percentiles by definition
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeComparisonRead\.ts

Create

```text
Percentiles against the range before
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeOutliersRead\.ts

Create

```text
Outliers by definition
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleRead\.ts

Create

```text
Share within the SLE
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workItemAgePercentilesRead\.ts

Create

```text
Age percentiles on a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/ageInStateRead\.ts

Create

```text
Age per state
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Extend

```text
Named Cycle Times of the unit
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx

Create

```text
Scatterplot; definition and outlier view from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimePercentilesTile\.tsx

Create

```text
Percentiles tile
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useWithinSleTile\.tsx

Create

```text
Share within the SLE
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useWorkItemAgePercentilesTile\.tsx

Create

```text
Age percentiles tile
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Extend

```text
Percentiles and age per state from the new reads
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts

Create

```text
Status, trend, rating and View Data rows from the tab's tests
```

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts

Extend

```text
Waits for ready instead of the two REST answers
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Rewritten by the committed-schema test's switch: Cycle Times, share within the SLE, age percentiles
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
Exports the charts of this slice
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
Rows for the widgets of this slice
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Extend

```text
Six keys and their REST calls leave; closed items come from the new read
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Extend

```text
Rows of the moved answers go to the charts' hooks
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
Drops what the moved widgets fetch
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Extend

```text
The moved widgets fetch nothing through the old hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Extend

```text
Drops the ratings of the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
Drops the state and data only the moved widgets used
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Closed items from ItemListReader; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Closed items from ItemListReader; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Rows for new Application and Contracts types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Adds the fields of this slice to the schema
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts

Create

```text
Blackout periods for a chart without the tab; today only useMetricsData asks for them
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx

Create

```text
The scatterplot outside the tab, as ThroughputChart
```

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Extend

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Extend

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Extend

```text
Rows of the keys that leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Extend

```text
Closed items with named Cycle Times; takes ILeafUnitItems in addition
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

Extend

```text
Closed items with named Cycle Times on both kinds of unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Builds ItemListReader by hand: one more argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Builds ItemListReader by hand: one more argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/CycleTimesAndAgesOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~CycleTimesAndAgesOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics/CycleTimesOutsideTheTab.test.tsx src/pages/Common/MetricsView/MetricsTabCycleTimes.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/cycle\-times\-answers\.json

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/CycleTimesOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

None.

None.

#### Public oracle

```text
Ask flowMetrics { cycleTimes { items percentiles comparison outliers } cycleTimes(definitionId) withinSle ageInStatePercentiles } and flowMetricsOn { workItemAgePercentiles } for a leaf and an upper unit, also with a definition the unit does not have; render the scatterplot from a unit key and a range; on the tab choose a named Cycle Time, change the range while an answer is held, let one read fail.
```

```text
Same answers as REST in the same scope and the committed sample, outlier ids and named values included; the unknown definition is refused as over REST; the chart marks the same outliers; choosing a definition asks only the answers that depend on it; each answer asked once and not over REST.
```

```text
The definition is ignored; outliers are worked out of another range; ages count to today; the bridge asks the closed items a second time
```

##### Promises

P1

P4

P5

P6

P9

#### Prefactoring

```text
L3, commits 1 and 2 before the schema: the closed rows with named Cycle Times leave both controllers for ItemListReader; no touched production file holds several types to split.
```

```text
JSON of cycleTimeData on every level and what the tab shows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~NamedCycleTimePopulationTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Order of commits. (1) ItemListReader.Closed(unit, from, to) answers the closed items with their named Cycle Times on every level; both cycleTimeData answers read it. ItemListReader takes ILeafUnitItems in addition; it is built by hand in ItemListReaderTest, TeamMetricsControllerTest and PortfolioMetricsControllerTests, which change with it, and by the container elsewhere. The controllers have it since S2, so their constructors do not change. (2) Frontend views move. (3) Schema. (4) Reads, charts, bridge.
```

```text
Schema on FlowMetrics. cycleTimes(definitionId: Int): CycleTimes!, which holds only unit key, range and definition; its fields each ask for themselves, Cost(10), SafeToCompress: items [FlowItem!]!, percentiles [PercentileDays!]!, comparison { percentiles, comparison }, outliers { limit, itemIds, what the REST verdict gives }. withinSle: WithinSleShare! (share, verdict enum, comparison and what WithinSleInfoDto gives; an SLE that is not set is said in the answer as today, it is not null for the level). ageInStatePercentiles [{ state String!, percentiles }]. On FlowMetricsOnDay: workItemAgePercentiles [PercentileDays!]!. FlowItem gains namedCycleTimes [{ definitionId, days }]. All exist on every level.
```

```text
A definition the unit does not have is refused as REST refuses it: the not-found answer of REST becomes not-found, a bad definition invalid-request; the field asks the same check, ICycleTimeOutlierDefinition and IUnitMetrics stay the owners.
```

```text
Sources: IUnitMetrics for items, percentiles, comparison and age per state; IWithinSleInfoQuery for the share; the outlier answer from the same calls both controllers make. The forecasts of closed Features, with the unit names their reader may see, come through FlowItem.forecasts of S2 and are asked only by the read whose item list shows them.
```

```text
Charts: Cycle Time scatterplot with percentiles, outliers and named Cycle Times (chosen definition and outlier view are settings from outside), Cycle Time percentiles tile, share within the SLE, Work Item Age percentiles tile; hooks, reads and rows in movedWidgets as in S1. CycleTimeScatterplot is the chart that stands outside the tab. S1 built no read of blackout periods, because its answers carry the blackout days; blackoutPeriodsRead asks the existing blackout period service, shared by every chart that needs it, and a failed read marks no day, as today. The aging chart now takes percentiles and age per state from the new reads; only SLE risk stays from outside. Work distribution stays on the old hook. Fetch keys. Gone with this slice, with their REST calls: cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles, blackoutPeriods. cycleTimeData stays as bridge over the closed items read, for the item lookup of the process behaviour charts until S4 and for work distribution and the estimation chart until part B. In categoryMetadata aging keeps only sleRisk and the other moved widgets nothing.
```

```text
E2E. MetricsPage waits for workItemAgePercentiles and cycleTimePercentiles over REST in two places; both wait for the widget's status ready after the control changed, and the hold covers the posted question.
```

```text
Slow tests: CycleTimeDefinitionValidityIntegrationTest no longer exists, and no other class that starts a host reads the answers of this slice, so none moves here.
```

##### Constraints

None.

##### Reuse

CycleTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeFields\.cs

CreateNew

```text
cycleTimes and the four fields below it
```

CycleTimesOfDefinition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimesOfDefinition\.cs

CreateNew

```text
Unit key, range and definition
```

CycleTimeOutliers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeOutliers\.cs

CreateNew

```text
Limit and ids
```

PercentileDays

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileDays\.cs

CreateNew

```text
Percentile and days, without a dictionary
```

PercentileComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs

CreateNew

```text
Percentiles and comparison
```

WithinSleFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleFields\.cs

CreateNew

```text
withinSle
```

WithinSleShare

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleShare\.cs

CreateNew

```text
Share, verdict and comparison
```

AgePercentileFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AgePercentileFields\.cs

CreateNew

```text
ageInStatePercentiles and, on a day, workItemAgePercentiles
```

StateAgePercentiles

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/StateAgePercentiles\.cs

CreateNew

```text
One state with its percentiles
```

WorkItemDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs\:9

Extend

```text
Named Cycle Times from the row
```

closedItemsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts

CreateNew

```text
Closed items
```

cycleTimePercentilesRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimePercentilesRead\.ts

CreateNew

```text
Percentiles by definition
```

cycleTimeComparisonRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeComparisonRead\.ts

CreateNew

```text
Percentiles against the range before
```

cycleTimeOutliersRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeOutliersRead\.ts

CreateNew

```text
Outliers by definition
```

withinSleRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleRead\.ts

CreateNew

```text
Share within the SLE
```

workItemAgePercentilesRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workItemAgePercentilesRead\.ts

CreateNew

```text
Age percentiles on a day
```

ageInStateRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/ageInStateRead\.ts

CreateNew

```text
Age per state
```

useCycleTimeScatterplot

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx

CreateNew

```text
Scatterplot; definition and outlier view from outside
```

useCycleTimePercentilesTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimePercentilesTile\.tsx

CreateNew

```text
Percentiles tile
```

useWithinSleTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useWithinSleTile\.tsx

CreateNew

```text
Share within the SLE
```

useWorkItemAgePercentilesTile

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useWorkItemAgePercentilesTile\.tsx

CreateNew

```text
Age percentiles tile
```

useCycleTimeCharts\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts

CreateNew

```text
Status, trend, rating and View Data rows from the tab's tests
```

MetricsPage

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts\:932

Extend

```text
Waits for ready instead of the two REST answers
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Rewritten by the committed-schema test's switch: Cycle Times, share within the SLE, age percentiles
```

buildPbcNode

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:76

Extend

```text
Drops the moved widgets
```

categoryMetadata

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:212

Extend

```text
Drops what the moved widgets fetch
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts\:16

Extend

```text
The moved widgets fetch nothing through the old hook
```

ViewDataInputs

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:27

Extend

```text
Drops the moved widgets
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts\:12

Extend

```text
Rows of the moved widgets leave
```

RagFooter

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts\:41

Extend

```text
Drops the ratings of the moved widgets
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:89

Extend

```text
Drops the state and data only the moved widgets used
```

render

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:750

Extend

```text
Rows of the moved widgets leave
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:309

Extend

```text
Rows of the moved widgets leave
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
Closed items from ItemListReader; answers unchanged
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Closed items from ItemListReader; answers unchanged
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Rows for new Application and Contracts types
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Adds the fields of this slice to the schema
```

FlowItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Named Cycle Times
```

FlowItemType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. namedCycleTimes
```

flowItemFields

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Named Cycle Times
```

chartUnit

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Named Cycle Times of the unit
```

useAgingChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

CreateNew

```text
New in this feature: S2 creates the file, this slice extends that one and makes no second. Percentiles and age per state from the new reads
```

index

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Exports the charts of this slice
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows for the widgets of this slice
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Six keys and their REST calls leave; closed items come from the new read
```

useMetricsData\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows of the moved answers go to the charts' hooks
```

blackoutPeriodsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts

CreateNew

```text
Blackout periods for a chart without the tab; today only useMetricsData asks for them
```

CycleTimeScatterplot

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx

CreateNew

```text
The scatterplot outside the tab, as ThroughputChart
```

metricsFetchKeys

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts\:8

Extend

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

applicabilityFor

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts\:54

Extend

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts\:1

Extend

```text
Rows of the keys that leave
```

ItemListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

CreateNew

```text
New in this feature: S2 creates the file, this slice extends that one and makes no second. Closed items with named Cycle Times; takes ILeafUnitItems in addition
```

ItemListReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

CreateNew

```text
New in this feature: S2 creates the file, this slice extends that one and makes no second. Closed items with named Cycle Times on both kinds of unit
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Builds ItemListReader by hand: one more argument
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Builds ItemListReader by hand: one more argument
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/FlowItem\.cs

Changed

```text
Named Cycle Times
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeFields\.cs

Changed

```text
cycleTimes and the four fields below it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimesOfDefinition\.cs

Changed

```text
Unit key, range and definition
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/CycleTimeOutliers\.cs

Changed

```text
Limit and ids
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileDays\.cs

Changed

```text
Percentile and days, without a dictionary
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentileComparison\.cs

Changed

```text
Percentiles and comparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleFields\.cs

Changed

```text
withinSle
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleShare\.cs

Changed

```text
Share, verdict and comparison
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/AgePercentileFields\.cs

Changed

```text
ageInStatePercentiles and, on a day, workItemAgePercentiles
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/StateAgePercentiles\.cs

Changed

```text
One state with its percentiles
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/FlowItemType\.cs

Changed

```text
namedCycleTimes
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemDto\.cs

Changed

```text
Named Cycle Times from the row
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Changed

```text
Named Cycle Times
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/closedItemsRead\.ts

Changed

```text
Closed items
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimePercentilesRead\.ts

Changed

```text
Percentiles by definition
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeComparisonRead\.ts

Changed

```text
Percentiles against the range before
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/cycleTimeOutliersRead\.ts

Changed

```text
Outliers by definition
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleRead\.ts

Changed

```text
Share within the SLE
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/workItemAgePercentilesRead\.ts

Changed

```text
Age percentiles on a day
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/ageInStateRead\.ts

Changed

```text
Age per state
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartUnit\.ts

Changed

```text
Named Cycle Times of the unit
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx

Changed

```text
Scatterplot; definition and outlier view from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimePercentilesTile\.tsx

Changed

```text
Percentiles tile
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useWithinSleTile\.tsx

Changed

```text
Share within the SLE
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useWorkItemAgePercentilesTile\.tsx

Changed

```text
Age percentiles tile
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/aging\/useAgingChart\.tsx

Changed

```text
Percentiles and age per state from the new reads
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts

Changed

```text
Status, trend, rating and View Data rows from the tab's tests
```

implementation

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/MetricsPage\.ts

Changed

```text
Waits for ready instead of the two REST answers
```

contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Rewritten by the committed-schema test's switch: Cycle Times, share within the SLE, age percentiles
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
Exports the charts of this slice
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
Rows for the widgets of this slice
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
Six keys and their REST calls leave; closed items come from the new read
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Changed

```text
Rows of the moved answers go to the charts' hooks
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
Drops the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
Drops what the moved widgets fetch
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Changed

```text
The moved widgets fetch nothing through the old hook
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Changed

```text
Drops the moved widgets
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Changed

```text
Drops the ratings of the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
Drops the state and data only the moved widgets used
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
Closed items from ItemListReader; answers unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
Closed items from ItemListReader; answers unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
Rows for new Application and Contracts types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Adds the fields of this slice to the schema
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts

Changed

```text
Blackout periods for a chart without the tab; today only useMetricsData asks for them
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/CycleTimeScatterplot\.tsx

Changed

```text
The scatterplot outside the tab, as ThroughputChart
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Changed

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Changed

```text
cycleTimePercentiles, cycleTimePercentilesInfo, withinSleInfo, workItemAgePercentiles, ageInStatePercentiles and blackoutPeriods leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Changed

```text
Rows of the keys that leave
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemListReader\.cs

Changed

```text
Closed items with named Cycle Times; takes ILeafUnitItems in addition
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemListReaderTest\.cs

Changed

```text
Closed items with named Cycle Times on both kinds of unit
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Changed

```text
Builds ItemListReader by hand: one more argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Changed

```text
Builds ItemListReader by hand: one more argument
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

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

None.

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReader\.cs

Create

```text
Chart by metric, view and unit with blackout days, or none; the choice sits in both controllers today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourMetric\.cs

Create

```text
Schema enum over the existing ProcessBehaviorMetricType, which names the same six; that type is stored as a number and stays as it is
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourFields\.cs

Create

```text
processBehaviour and its items
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourType\.cs

Create

```text
Schema type over ProcessBehaviourChart with closed enums
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimeFields\.cs

Create

```text
The three histories
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimePercentileMetric\.cs

Create

```text
Closed enum with the mapping to MetricType
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentilesOfDay\.cs

Create

```text
One recorded day
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/LimitsOfDay\.cs

Create

```text
One recorded day of limits
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleOverTime\.cs

Create

```text
Shares per day
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReaderTest\.cs

Create

```text
One row per metric and kind of unit; none for feature size on a leaf unit; view only for throughput
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Constructor parameters
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Constructor parameters
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Extend

```text
Registers the new reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeScenarios\.cs

Extend

```text
Rows move to the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeSpecifications\.cs

Extend

```text
Rows move to the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
The moved class leaves the list
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourRead\.ts

Create

```text
Points by metric and view
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts

Create

```text
The items behind the points
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/percentilesOverTimeRead\.ts

Create

```text
By metric and horizon
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourOverTimeRead\.ts

Create

```text
By metric
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleOverTimeRead\.ts

Create

```text
By horizon
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx

Create

```text
One hook for six charts; says not on this level when the answer is null
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/loadBalance\/useLoadBalanceChart\.tsx

Create

```text
Load balance
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx

Create

```text
Metric and horizon from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx

Create

```text
Metric from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx

Create

```text
Horizon from outside
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

Extend

```text
Rating from the new read
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.test\.ts

Create

```text
Null against empty, items of a point, rating rows
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useOverTimeCharts\.test\.ts

Create

```text
Rows of the three widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx

Extend

```text
Takes its data and choice from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx

Extend

```text
Data from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx

Extend

```text
Takes its data and choice from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx

Extend

```text
Data from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx

Extend

```text
Takes its data and choice from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx

Extend

```text
Data from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx

Extend

```text
Data from outside
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/OverTimeWidgets\.loading\.test\.tsx

Extend

```text
Rows go to the hooks' tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.ts

Extend

```text
Removed: became a read
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.test\.ts

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.ts

Extend

```text
Removed: became a read
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.test\.ts

Extend

```text
Removed: rows go to the hook's tests
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useWithinSleOverTime\.ts

Extend

```text
Removed: became a read
```

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PercentilesOverTime\.spec\.ts

Extend

```text
Waits for ready
```

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PredictabilityOverTime\.spec\.ts

Extend

```text
Waits for ready
```

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/PercentilesOverTimeWidget\.ts

Extend

```text
Waits for ready after a choice
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Rewritten by the committed-schema test's switch: process behaviour and the three histories
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
Exports the charts of this slice
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Extend

```text
Rows for the widgets of this slice
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Extend

```text
Six keys leave, four with their REST calls; four stay as bridge until part B
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Extend

```text
Rows of the moved answers go to the charts' hooks
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Extend

```text
Drops what the moved widgets fetch
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Extend

```text
The moved widgets fetch nothing through the old hook
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Extend

```text
Drops the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Extend

```text
Drops the ratings of the moved widgets
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
Drops the state and data only the moved widgets used
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

```text
Rows of the moved widgets leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Rows for new Application and Contracts types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Adds the fields of this slice to the schema
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/ProcessBehaviourChart\.tsx

Create

```text
One process behaviour chart outside the tab, as ThroughputChart
```

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Extend

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Extend

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Extend

```text
Rows of the keys that leave
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx

Extend

```text
Rows of the keys that leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs

Extend

```text
Builds both controllers by hand at four places: one more argument each
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

```text
Its container gets IUnitSizeMetrics, which the new reader asks for
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ProcessBehaviourAndHistoryOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/flow-metrics/ProcessBehaviourOutsideTheTab.test.tsx src/pages/Common/MetricsView/MetricsTabProcessBehaviour.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/process\-behaviour\-answers\.json

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

None.

None.

#### Public oracle

```text
Ask processBehaviour for all six metrics with items, THROUGHPUT also FILTERED, and the three histories, for a leaf and an upper unit, a range without items and a horizon REST refuses; render one process behaviour chart from a unit key and a range; open the tab on a leaf and an upper unit, click a point, switch the metric of a history while an answer is held, let one read fail.
```

```text
Same answers as REST in the same scope and the committed sample; FEATURE_SIZE is null on a leaf unit and an empty chart with its status on an upper unit without sizes; every stored id of a point has its row, on both levels; the tab of a leaf unit asks nothing for feature size; the refused horizon is invalid-request; the item list opens with the same items as before.
```

```text
The leaf unit answers an empty chart; the items come from another population than the points; the view changes arrivals; blackout days are lost; an earlier choice's answer is shown as ready
```

##### Promises

P1

P4

P5

P6

P7

P9

#### Prefactoring

```text
L3, commits 1 and 2 before the schema: the choice of the calculation and the blackout marks of the six process behaviour answers leave both controllers for ProcessBehaviourReader. No touched production file is split: ProcessBehaviourChart.cs holds several types but is only read.
```

```text
JSON of the six answers on every level and what the tab shows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourChartsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ProcessBehaviourChartsTest|FullyQualifiedName~UnitSizeMetricsProcessBehaviourTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Order of commits. (1) ProcessBehaviourReader in Application chooses the calculation for ProcessBehaviorMetricType, view and unit and marks blackout days; the six process behaviour answers of the two controllers read it. The controllers take it as one more constructor parameter: TeamMetricsControllerTest, PortfolioMetricsControllerTests and UnitMetricsRouteHandOnTest build them by hand and change with them; FlowMetricsWiring registers it, and AUnitKnowsItsConnectionByIdTest, which gives its container each port by itself, adds IUnitSizeMetrics. (2) Frontend views move. (3) Schema. (4) Reads, charts, bridge.
```

```text
Schema on FlowMetrics. processBehaviour(metric: ProcessBehaviourMetric!, view: ThroughputView! = UNFILTERED): ProcessBehaviour, nullable. Metrics: THROUGHPUT, ARRIVALS, WORK_IN_PROGRESS, TOTAL_WORK_ITEM_AGE, CYCLE_TIME, FEATURE_SIZE. The view counts for THROUGHPUT only, as over REST. ProcessBehaviour: status, xAxisKind and specialCauses are enums; average, limits, baseline facts, points { xValue, yValue, specialCauses, itemIds, isBlackout } and items: [FlowItem!]!. Null only for FEATURE_SIZE on a leaf unit; a unit without a baseline answers with its status, as today.
```

```text
Items behind the points. ProcessBehaviourReader returns the points with their ids and the items behind them from the metric's own population, and FlowItemReader.Rows turns those items into rows; no reader of S1 or S2 changes its constructor: throughput and Cycle Time from closed items, arrivals from started ones, work in progress and total age from the items open in the range, feature size from the sized Features. An id no longer stored gives no row and the point still draws. The ids and the items come from one answer, so workItemLookup and its other reads are no longer needed for these charts. items is a field of its own with Cost(10), because the load balance chart and the rating of total age over time need the points only.
```

```text
Load balance needs no field: work in progress and total age come from the reads of S2, the limits from processBehaviour WORK_IN_PROGRESS and TOTAL_WORK_ITEM_AGE without items. The rating of total age over time takes the same read, so its extra from the old hook goes.
```

```text
Over time. percentilesOverTime(metric: OverTimePercentileMetric!, horizon: Int): [PercentilesOfDay!]!, processBehaviourOverTime(metric: ProcessBehaviourMetric!): [LimitsOfDay!], null for FEATURE_SIZE on a leaf unit if REST has none there and else as REST, withinSleOverTime(horizon: Int!): WithinSleOverTime!. IOverTimeHistory stays the owner; its refusal is translated with OverTimeAnswer.Match: what REST answers with 400 becomes invalid-request with the same text. Asking still may start the fill of missing days, as over REST.
```

```text
Charts: six process behaviour charts through one hook with the metric as a parameter, load balance, percentiles over time, limits over time, share within the SLE over time; hooks, reads and rows in movedWidgets as in S1. ProcessBehaviourChart is the chart that stands outside the tab. The three over-time widgets keep their own selector state as settings from outside with a change callback; horizon and metric are part of the read's key. Fetch keys. Gone with this slice, with their REST calls: pbcCore, pbcCharts, throughputPbc, featureSizePbc; gone as bridge: totalWorkItemAge and arrivals. throughput, wipOverTime, cycleTimeData and inProgressItems stay as bridge until part B, for the item lookup of the Portfolio view's estimation chart and for work distribution. In categoryMetadata the moved widgets, totalWorkItemAgeOverTime included, keep nothing.
```

```text
E2E. PercentilesOverTime.spec and PredictabilityOverTime.spec count or await over-time answers over REST; they wait for the widget's status ready. A count of requests is made on posted questions by operation name.
```

```text
Slow tests: Slice03bDateRange goes to the port IOverTimeHistory and its line leaves the list of host users. What it proves about the address alone is the range refusal, which the schema's oracle and the REST controller's unit test hold.
```

##### Constraints

None.

##### Reuse

ProcessBehaviourReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReader\.cs

CreateNew

```text
Chart by metric, view and unit with blackout days, or none; the choice sits in both controllers today
```

ProcessBehaviourMetric

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourMetric\.cs

CreateNew

```text
Schema enum over the existing ProcessBehaviorMetricType, which names the same six; that type is stored as a number and stays as it is
```

ProcessBehaviourFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourFields\.cs

CreateNew

```text
processBehaviour and its items
```

ProcessBehaviourType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourType\.cs

CreateNew

```text
Schema type over ProcessBehaviourChart with closed enums
```

OverTimeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimeFields\.cs

CreateNew

```text
The three histories
```

OverTimePercentileMetric

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimePercentileMetric\.cs

CreateNew

```text
Closed enum with the mapping to MetricType
```

PercentilesOfDay

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentilesOfDay\.cs

CreateNew

```text
One recorded day
```

LimitsOfDay

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/LimitsOfDay\.cs

CreateNew

```text
One recorded day of limits
```

WithinSleOverTime

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleOverTime\.cs

CreateNew

```text
Shares per day
```

ProcessBehaviourReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReaderTest\.cs

CreateNew

```text
One row per metric and kind of unit; none for feature size on a leaf unit; view only for throughput
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Constructor parameters
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Constructor parameters
```

FlowMetricsWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs\:29

Extend

```text
Registers the new reader
```

Slice03bDateRangeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeScenarios\.cs\:16

Extend

```text
Rows move to the port
```

Slice03bDateRangeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeSpecifications\.cs\:23

Extend

```text
Rows move to the port
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The moved class leaves the list
```

processBehaviourRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourRead\.ts

CreateNew

```text
Points by metric and view
```

processBehaviourItemsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts

CreateNew

```text
The items behind the points
```

percentilesOverTimeRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/percentilesOverTimeRead\.ts

CreateNew

```text
By metric and horizon
```

processBehaviourOverTimeRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourOverTimeRead\.ts

CreateNew

```text
By metric
```

withinSleOverTimeRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleOverTimeRead\.ts

CreateNew

```text
By horizon
```

useProcessBehaviourChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx

CreateNew

```text
One hook for six charts; says not on this level when the answer is null
```

useLoadBalanceChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/loadBalance\/useLoadBalanceChart\.tsx

CreateNew

```text
Load balance
```

usePercentilesOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx

CreateNew

```text
Metric and horizon from outside
```

useProcessBehaviourOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx

CreateNew

```text
Metric from outside
```

useWithinSleOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx

CreateNew

```text
Horizon from outside
```

useProcessBehaviourChart\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.test\.ts

CreateNew

```text
Null against empty, items of a point, rating rows
```

useOverTimeCharts\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useOverTimeCharts\.test\.ts

CreateNew

```text
Rows of the three widgets
```

PercentilesOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx\:92

Extend

```text
Takes its data and choice from outside
```

OWNER\_ID

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx\:66

Extend

```text
Data from outside
```

PbcOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx\:138

Extend

```text
Takes its data and choice from outside
```

OWNER\_ID

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx\:57

Extend

```text
Data from outside
```

WithinSleOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx\:37

Extend

```text
Takes its data and choice from outside
```

dayOf

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx\:84

Extend

```text
Data from outside
```

day

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx\:27

Extend

```text
Data from outside
```

EMPTY\_COPY

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/OverTimeWidgets\.loading\.test\.tsx\:27

Extend

```text
Rows go to the hooks' tests
```

usePercentilesOverTime

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.ts\:51

Extend

```text
Removed: became a read
```

OWNER\_ID

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.test\.ts\:18

Extend

```text
Removed: rows go to the hook's tests
```

usePbcOverTime

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.ts\:51

Extend

```text
Removed: became a read
```

OWNER\_ID

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.test\.ts\:18

Extend

```text
Removed: rows go to the hook's tests
```

useWithinSleOverTime

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useWithinSleOverTime\.ts\:23

Extend

```text
Removed: became a read
```

DEMO\_SCENARIO\_ID

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PercentilesOverTime\.spec\.ts\:9

Extend

```text
Waits for ready
```

daysBeforeToday

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PredictabilityOverTime\.spec\.ts\:33

Extend

```text
Waits for ready
```

PercentilesOverTimeWidget

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/PercentilesOverTimeWidget\.ts\:29

Extend

```text
Waits for ready after a choice
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Rewritten by the committed-schema test's switch: process behaviour and the three histories
```

buildPbcNode

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx\:76

Extend

```text
Drops the moved widgets
```

categoryMetadata

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts\:212

Extend

```text
Drops what the moved widgets fetch
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts\:16

Extend

```text
The moved widgets fetch nothing through the old hook
```

ViewDataInputs

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts\:27

Extend

```text
Drops the moved widgets
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts\:12

Extend

```text
Rows of the moved widgets leave
```

RagFooter

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts\:41

Extend

```text
Drops the ratings of the moved widgets
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:89

Extend

```text
Drops the state and data only the moved widgets used
```

render

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:750

Extend

```text
Rows of the moved widgets leave
```

LAST\_30\_DAYS

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:309

Extend

```text
Rows of the moved widgets leave
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Rows for new Application and Contracts types
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Adds the fields of this slice to the schema
```

useTotalAgeOverTimeChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

CreateNew

```text
New in this feature: S2 creates the file, this slice extends that one and makes no second. Rating from the new read
```

index

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Exports the charts of this slice
```

movedWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows for the widgets of this slice
```

useMetricsData

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Six keys leave, four with their REST calls; four stay as bridge until part B
```

useMetricsData\.test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

CreateNew

```text
New in this feature: S1 creates the file, this slice extends that one and makes no second. Rows of the moved answers go to the charts' hooks
```

ProcessBehaviourChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/ProcessBehaviourChart\.tsx

CreateNew

```text
One process behaviour chart outside the tab, as ThroughputChart
```

metricsFetchKeys

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts\:8

Extend

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

applicabilityFor

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts\:54

Extend

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

describe

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts\:1

Extend

```text
Rows of the keys that leave
```

describe

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx\:1

Extend

```text
Rows of the keys that leave
```

UnitMetricsRouteHandOnTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs\:20

Extend

```text
Builds both controllers by hand at four places: one more argument each
```

AUnitKnowsItsConnectionByIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:69

Extend

```text
Its container gets IUnitSizeMetrics, which the new reader asks for
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReader\.cs

Changed

```text
Chart by metric, view and unit with blackout days, or none; the choice sits in both controllers today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourMetric\.cs

Changed

```text
Schema enum over the existing ProcessBehaviorMetricType, which names the same six; that type is stored as a number and stays as it is
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourFields\.cs

Changed

```text
processBehaviour and its items
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/ProcessBehaviourType\.cs

Changed

```text
Schema type over ProcessBehaviourChart with closed enums
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimeFields\.cs

Changed

```text
The three histories
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/OverTimePercentileMetric\.cs

Changed

```text
Closed enum with the mapping to MetricType
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/PercentilesOfDay\.cs

Changed

```text
One recorded day
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/LimitsOfDay\.cs

Changed

```text
One recorded day of limits
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/GraphQl\/WithinSleOverTime\.cs

Changed

```text
Shares per day
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReaderTest\.cs

Changed

```text
One row per metric and kind of unit; none for feature size on a leaf unit; view only for throughput
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Changed

```text
Constructor parameters
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Changed

```text
Constructor parameters
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FlowMetricsWiring\.cs

Changed

```text
Registers the new reader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeScenarios\.cs

Changed

```text
Rows move to the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/Slice03bDateRangeSpecifications\.cs

Changed

```text
Rows move to the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
The moved class leaves the list
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourRead\.ts

Changed

```text
Points by metric and view
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourItemsRead\.ts

Changed

```text
The items behind the points
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/percentilesOverTimeRead\.ts

Changed

```text
By metric and horizon
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/processBehaviourOverTimeRead\.ts

Changed

```text
By metric
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/withinSleOverTimeRead\.ts

Changed

```text
By horizon
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.tsx

Changed

```text
One hook for six charts; says not on this level when the answer is null
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/loadBalance\/useLoadBalanceChart\.tsx

Changed

```text
Load balance
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/usePercentilesOverTimeChart\.tsx

Changed

```text
Metric and horizon from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useProcessBehaviourOverTimeChart\.tsx

Changed

```text
Metric from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useWithinSleOverTimeChart\.tsx

Changed

```text
Horizon from outside
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/workInProgress\/useTotalAgeOverTimeChart\.tsx

Changed

```text
Rating from the new read
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/useProcessBehaviourChart\.test\.ts

Changed

```text
Null against empty, items of a point, rating rows
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useOverTimeCharts\.test\.ts

Changed

```text
Rows of the three widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.tsx

Changed

```text
Takes its data and choice from outside
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx

Changed

```text
Data from outside
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.tsx

Changed

```text
Takes its data and choice from outside
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx

Changed

```text
Data from outside
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.tsx

Changed

```text
Takes its data and choice from outside
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx

Changed

```text
Data from outside
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx

Changed

```text
Data from outside
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/OverTimeWidgets\.loading\.test\.tsx

Changed

```text
Rows go to the hooks' tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.ts

Changed

```text
Removed: became a read
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePercentilesOverTime\.test\.ts

Changed

```text
Removed: rows go to the hook's tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.ts

Changed

```text
Removed: became a read
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/usePbcOverTime\.test\.ts

Changed

```text
Removed: rows go to the hook's tests
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/useWithinSleOverTime\.ts

Changed

```text
Removed: became a read
```

implementation

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PercentilesOverTime\.spec\.ts

Changed

```text
Waits for ready
```

implementation

Lighthouse\.EndToEndTests\/tests\/specs\/flow\/PredictabilityOverTime\.spec\.ts

Changed

```text
Waits for ready
```

implementation

Lighthouse\.EndToEndTests\/tests\/models\/metrics\/PercentilesOverTimeWidget\.ts

Changed

```text
Waits for ready after a choice
```

contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Rewritten by the committed-schema test's switch: process behaviour and the three histories
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
Exports the charts of this slice
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/movedWidgets\.ts

Changed

```text
Rows for the widgets of this slice
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.ts

Changed

```text
Six keys leave, four with their REST calls; four stay as bridge until part B
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useMetricsData\.test\.ts

Changed

```text
Rows of the moved answers go to the charts' hooks
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetNodes\.tsx

Changed

```text
Drops the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.ts

Changed

```text
Drops what the moved widgets fetch
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/categoryMetadata\.test\.ts

Changed

```text
The moved widgets fetch nothing through the old hook
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.ts

Changed

```text
Drops the moved widgets
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetViewData\.test\.ts

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetFooters\.ts

Changed

```text
Drops the ratings of the moved widgets
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
Drops the state and data only the moved widgets used
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Changed

```text
Rows of the moved widgets leave
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Changed

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Changed

```text
Process behaviour answers from ProcessBehaviourReader, one more constructor parameter; answers unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
Rows for new Application and Contracts types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Adds the fields of this slice to the schema
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/processBehaviour\/ProcessBehaviourChart\.tsx

Changed

```text
One process behaviour chart outside the tab, as ThroughputChart
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsFetchKeys\.ts

Changed

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

implementation

Lighthouse\.Frontend\/src\/hooks\/metricsApplicability\.ts

Changed

```text
pbcCore, pbcCharts, throughputPbc, featureSizePbc, totalWorkItemAge and arrivals leave
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/widgetStatus\.test\.ts

Changed

```text
Rows of the keys that leave
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/metricsDataModules\.test\.tsx

Changed

```text
Rows of the keys that leave
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs

Changed

```text
Builds both controllers by hand at four places: one more argument each
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Changed

```text
Its container gets IUnitSizeMetrics, which the new reader asks for
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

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

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
