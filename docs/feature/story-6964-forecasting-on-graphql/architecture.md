# Architecture brief: story\-6964\-forecasting\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Record E1 to E10 as accepted, against the merged code; no accepted decision failed there. GraphQL fields and one mutation by type extension in Modules/Forecasting/Adapters/GraphQl, one calculation class each in Modules/Forecasting/Application, REST and GraphQL both on it. In the web app src/modules/forecasting (reads, manual, new-items, backtest, reality-check, one public entry index.ts); pages/Teams/Detail/TeamForecastView.tsx stays where it is and only composes the parts of that entry. Searches: code-fact: not used (memory); typesafe: jev unauthorized.
```

#### D2

```text
Point 1, ForecastDate.expectedDate: S1 changes it from DateTime to LocalDate. Found by search: one schema type (ItemForecastDate, GraphQL name ForecastDate) and one production reader (modules/flow-metrics/reads/flowItemFields.ts). Its test, three samples, SizeAndEstimatesOutsideTheTab.test.tsx, LeafUnitMetricsOutsideTheTab.test.tsx, ProcessBehaviourOutsideTheTab.test.tsx and the helper tests/flowMetricsFromService.ts give or expect the value. All of them change to a day in S1; one that still answers a point in time gives the reader no date. The value is midnight UTC of a day of the instance, so DateOnly.FromDateTime loses nothing. The reader parses it with parseLocalDate; new Date of the day shows the day before west of UTC. Application record ForecastDate and the REST answers keep their DateTime. Effect: Feature lists fed by GraphQL now show the right day west of UTC. An already open old browser tab still reads the new spelling.
```

#### D3

```text
Point 2, REST takes points in time, Application takes days. The controller converts, and Application never sees a time of day. Target of a manual forecast: no input changes the answer, because CountWorkingDays and the blackout days already read only the day; a target today or in the past gives no item counts, with and without a time. Target of new items: (target - today).Days cuts the time off, so today and later days give the same count; in the past it is 0 or less either way and both simulate no day. REST echoes targetDate as it was sent and remainingItems as 0 when none was sent.
```

#### D4

```text
Point 2, history range of new items: the only input where a plain conversion changes a REST answer. REST counts (end - start).Days + 1, so 1 Jan 23:00 to 30 Jan 01:00 is 29 days and plain days are 30; an end less than 24 hours before the start on the day before counts 1 day, plain days 0. REST keeps its answer: the controller passes from = day of start and to = from + (end - start).Days. That gives today's number of days and today's first day for every input, an inverted range included. The browser sends days over GraphQL, so there both ends count. The backtest already takes days in REST and changes nothing.
```

#### D5

```text
Who refuses, in this order, over GraphQL. 1 access: UnitAccessCheck by [UnitRead] or [UnitWrite], before any look-up, so a missing and a stored unit answer alike to somebody without the right (not-allowed). 2 existence: Query.unit answers not-found; a field looks its unit up again through IUnitReader in LeafUnitAsked and answers not-found if it went away meanwhile. 3 level: LeafUnitAsked gives no leaf unit for an upper unit and the field answers null. 4 dates: BacktestPeriods.Of gives the reason in the payload; an inverted history of new items is the error invalid-request. REST keeps its own order: RbacGuard, the dates of a backtest (400), existence (404).
```

#### D6

```text
Cost: [Cost(200)] on each of the four calculations. The library allows 1000 of field cost for a request and counts 10 for a resolver (HotChocolate 16.8.3; CostOptions printed MaxFieldCost=1000 and DefaultResolverCost=10; Platform/Host/GraphQlApi.cs sets EnforceCostLimits and no other limit). Unit 10 + four calculations 800 passes, a fifth makes 1010 and is refused before anything runs. The nested fields are plain properties and cost nothing. updateForecasts keeps the default cost of a resolver: it only puts requests in the queue.
```

#### D7

```text
Checkers: no formal model. The answers are read-only, the mutation keeps today's queue and order, and the late-answer rule stays one counter. C# records and enums, the committed schema and the generated TypeScript types carry the shapes. Date rules and conversions have few borders, so example rows at each border test them; no property test and no nine-run timing, as the test-writing skill of the project says.
```

#### D8

```text
Tests: backend oracles run the schema in process on ServicePortHarness with the real access rules, no web host. The simulation draws from a fixed stream through IDrawStreamFactory, the throughput is uneven and a blackout day lies in the range. New fixtures live below Tests/Acceptance/ForecastingOverGraphQl; none below Tests/Contracts. An existing test that a slice edits, moves or deletes is a target. Tests a slice changes move down: the rows of the slow tests go to the Application class they are about. REST and GraphQL ask the same class, so comparing the two cannot see a calculation that broke while it moved. The oracles of S1 and S2 therefore also hold written-out figures for fixed draws, taken from REST before the move. V7: each slice summary names which slow tests moved and which did not, with the reason.
```

#### D9

```text
Behaviour-free moves open each slice, in commits of their own. S1: manual and new item calculation out of ForecastController into ManualForecasts and NewItemForecasts; ManualForecaster and NewItemForecaster into the frontend module. S2: backtest into Backtests and its four date checks into BacktestPeriods; capacity, filter status and log line of the reality check into ForecastRealityCheckService; the backtest and reality check components, copy and grading into the frontend module. S3: the two update requests into ForecastRequests. Types of the frontend: S1 creates modules/forecasting/ManualForecast.ts; S2 creates backtest/BacktestResult.ts and reality-check/RealityCheckResult.ts in the module and models/Forecasts/ForecastGrade.ts. The slice that creates a type points all its readers there, except ForecastService.ts, forecastSchemas.ts and their tests, which keep the old files until S3 deletes them together. The app and its tests build after every slice.
```

#### D10

```text
Types go one per file. Exception, as the module does today in ItemForecastAnswer.cs: the records of the reality check answer stand together in RealityCheckAnswer.cs and its six enums in RealityCheckReadings.cs. The schema has types and enums of its own; the records in Models/Forecast are the REST answer until Story 6978. No name in the schema says Team or Portfolio. The mappings between enums are total switches, so a new member breaks the build.
```

### Constraints

#### K1

```text
No change for the user except E4: a forecast counts to exactly the day picked. No permission, migration, setting, usage event, external call or edge between contexts is added.
```

#### K2

```text
REST answers, status codes and their order stay as they are until Story 6969; openapi/v1.json changes only in S3 and only by the deprecation marks.
```

#### K3

```text
Bounds as today: remaining items of zero or less give no dates; no upper bound on remaining items or on the target date exists and none is added. A backtest starts at least 14 days ago, covers at least 14 days, and its history starts before it ends and ends no later than the backtest starts.
```

#### K4

```text
The three slices, their promises and rigor, and V1 to V7 in feature-delta.md bind. New names say unit, level, leaf unit, upper unit, never Team or Portfolio; existing names stay as they are. No constructor passes seven parameters.
```

#### K5

```text
The day in every heading and every picked day is a day of the calendar, never a point in time. Any day the browser sends has the form yyyy-MM-dd with a year of four digits.
```

#### K6

```text
Nothing changes for the user, except that a forecast counts to exactly the day picked (maintainer, 2026-12-27)
```

#### K7

```text
The forecasts of Deliveries move with Story 6961 and the forecasts shown on items with Story 6962 (maintainer, 2026-12-27)
```

#### K8

```text
The list of fields for the forecast filter is a setting and moves with Story 6966 (maintainer, 2026-12-27)
```

#### K9

```text
One nwdes feature with three slices (maintainer, 2026-12-27)
```

#### K10

```text
The rules of the design, E1 to E10 in feature-delta.md of the Story, are accepted (maintainer, 2026-12-27)
```

### Reuse

None.

### Impact

None.

### Agreement

schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Producer

Migrated

```text
Adds four fields and one mutation; changes ForecastDate.expectedDate to a day in S1.
```

schema\.graphql

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Consumer

Migrated

```text
The only production reader of expectedDate; reads a calendar day from S1 on.
```

forecast REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Producer

UnchangedCompatible

```text
Same answers from the shared Application classes; marked deprecated in S3.
```

forecast REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Producer

UnchangedCompatible

```text
Same answer; marked deprecated in S3.
```

forecast REST

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts

Consumer

UnchangedCompatible

```text
Keeps starting a forecast over REST until Story 6969.
```

forecast REST

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.ts

Consumer

Migrated

```text
The web app moves off it slice by slice; S3 deletes it.
```

### Not applicable

None.

### Boundaries

```text
GraphQL Query.unit(unit) with four forecast fields, and Mutation.updateForecasts(unit); REST stays beside it
```

#### Driven ports

```text
IUnitReader and IBlackoutPeriodService (Organisation set-up Contracts)
```

```text
IUnitThroughput (Flow metrics Contracts)
```

```text
IFeatureWorkReader (Work Items Contracts)
```

```text
IForecastUpdater and IForecastInputFingerprintStore (update queue and stored fingerprints, as today)
```

```text
Adapters.GraphQl and API -> Forecasting.Application -> Domain and the Contracts of other contexts; pages use only the entry of modules/forecasting
```

#### Failures

##### B1

```text
The caller may not read or change the unit, stored or not
```

Refusal

```text
error code not-allowed, no data, nothing queued, no fingerprint forgotten, no log line
```

##### B2

```text
The caller may, and the unit does not exist
```

Refusal

```text
error code not-found, nothing queued, no log line
```

##### B3

```text
The dates of a backtest break a rule
```

Refusal

```text
backtest is null and refusal.reason is START_TOO_RECENT, PERIOD_TOO_SHORT, HISTORY_ENDS_AFTER_START or HISTORY_START_NOT_BEFORE_ITS_END; the browser shows today's sentence
```

##### B4

```text
The history of a new item forecast ends before it starts
```

Refusal

```text
error code invalid-request; REST answers 500 as today
```

##### B5

```text
One request asks for five calculations
```

Refusal

```text
refused by the cost before any calculation runs
```

### Observations

```text
The answer of a forecast field or of updateForecasts: values, null, a refusal reason or an error code
```

GraphQL response

```text
which class calculated it, or how long it took
```

```text
What the Forecast tab shows, and which requests it sends and when
```

rendered DOM and captured requests

```text
two runs of the same random forecast that give the same figures
```

```text
What a request for a new forecast leaves behind: queued forecasts, stored fingerprints, and the log lines of a check
```

queue\, store and log entries

```text
a request that was refused from one that was never sent
```

### Equality

GraphQL answer against REST answer

```text
With the same draws and the same days: the same percentiles, dates, counts, likelihood, filter notice and too-little-data mark. Names, enum spelling and the day form of a date may differ.
```

### Constructors

BacktestPeriods\.Of

\(DateOnly start\, DateOnly end\, DateOnly historyStart\, DateOnly historyEnd\, DateOnly today\) \-\> BacktestPeriods or BacktestRefusalReason

LeafUnitAsked

\(IUnitReader\, UnitKey\) \-\> leaf unit\, nothing for an upper unit\, or the not\-found error

### Laws

#### L1

```text
With fixed draws, a GraphQL calculation gives the written-out figures that REST gave before the calculation moved, and equals the REST calculation for the same days.
```

Refinement

Adapter

Modules\.Forecasting\.Adapters\.GraphQl

##### Treatment

Finite

###### Cases

```text
manual forecast with items, with a target, with both
```

```text
new items over a range with a blackout day
```

```text
backtest at an allowed period
```

```text
reality check with each filter choice
```

```text
a unit with too little data
```

```text
Both ways ask one class, so only written-out figures show a calculation that broke while it moved; the comparison shows a field that is wired or mapped wrongly. A row per field and choice.
```

##### Evidence

None.

#### L2

```text
The day range REST hands over has as many days and the same first day as REST counts today.
```

RoundTrip

Adapter

ForecastController

##### Treatment

Finite

###### Cases

```text
start later in the day than the end
```

```text
start earlier in the day than the end
```

```text
both at midnight
```

```text
end before start by less than 24 hours
```

```text
Only the order of the two times of day matters, so these cases cover it.
```

##### Evidence

None.

#### L3

```text
BacktestPeriods.Of names the first rule that is broken, in the order of today, and accepts dates exactly on each border.
```

Invariant

Domain

BacktestPeriods

##### Treatment

Finite

###### Cases

```text
start 14 days ago, and 13
```

```text
end 14 days after the start, and 13
```

```text
history end on the start, and a day later
```

```text
history start on its end, and a day earlier
```

```text
all four broken at once
```

```text
Four comparisons of days; each border and the order are listed.
```

##### Evidence

None.

#### L4

```text
Of several runs only the newest input shows its result; clearing the input counts as newer; a failed run changes nothing but the message.
```

Invariant

Application

useForecastRun

##### Treatment

Finite

###### Cases

```text
the older answer comes last
```

```text
the input is cleared while a run is out
```

```text
the newer run fails
```

```text
the unit changes while a run is out
```

```text
One counter orders the runs.
```

##### Evidence

None.

#### L5

```text
updateForecasts forgets the fingerprints first, then asks once per upper unit, and answers with that number.
```

Invariant

Application

ForecastRequests

##### Treatment

Finite

###### Cases

```text
an upper unit
```

```text
a leaf unit working for two
```

```text
a leaf unit working for none
```

```text
a missing unit
```

```text
asked again with nothing changed
```

```text
The number of units is the only variable.
```

##### Evidence

None.

### Refuted

```text
REST can hand the day of start and the day of end to the calculation.
```

```text
REST cuts the difference of two points in time to whole days, a day range does not know the time.
```

```text
1 Jan 23:00 to 30 Jan 01:00 answers 29 days today and would answer 30.
```

```text
Reading the new expectedDate with new Date shows the same day as before.
```

```text
A day without a time is read as midnight UTC.
```

```text
2027-01-10 shows as 9 January in New York.
```

```text
The late-answer counter needs to move only when a run starts.
```

```text
Clearing the input starts no run, so an answer still out counts as the newest.
```

```text
Type 12, clear the field, and the forecast for 12 appears under an empty input.
```

```text
A cost of 250 lets one request ask for all four calculations.
```

```text
The unit field costs 10 itself.
```

```text
10 + 4 x 250 = 1010 is above 1000 and is refused.
```

### Claims

#### C1

```text
A backtest runs only on periods that keep the four date rules
```

```text
A forecast is compared with days it already used, or with the future
```

BacktestPeriods

```text
four days and today
```

BacktestPeriods\.Of

Backtests

```text
backtest answers a reason and no backtest
```

```text
A second way to build BacktestPeriods; its constructor is private and Backtests takes nothing else
```

#### C2

```text
No calculation field gives a number to somebody who may not read the unit
```

```text
Forecasts of a unit leak
```

UnitAccessCheck

```text
a caller, a level and a number
```

\[UnitRead\] on each Unit field

the four field classes

```text
error not-allowed and null, alike for a stored and a missing unit
```

```text
A new Unit field without [UnitRead]; AccessModuleBoundariesArchUnitTest lists the guarded fields and the read-right test fails on it
```

### States

Excluded

```text
A backtest payload with both a backtest and a refusal, or with neither
```

BacktestPayload

Excluded

```text
A result shown under the input of another run
```

useForecastRun

Admitted

```text
The last result still on screen while a new run is out or after it failed, as today
```

useForecastRun

### Models

None.

### Closure

```text
the four calculations
```

Safety

Pass

DesignedNotBuilt

```text
[UnitRead] refuses before the look-up; BacktestPeriods refuses wrong dates; the cost refuses a fifth calculation.
```

##### Evidence

None.

```text
the four calculations
```

Inhabitation

Pass

DesignedNotBuilt

```text
A readable leaf unit reaches the same calculation that REST answers from today.
```

##### Evidence

None.

```text
the four calculations and the update request
```

PublicReachability

Pass

DesignedNotBuilt

```text
Query.unit or Mutation.updateForecasts -> read or change in modules/forecasting -> hook -> Forecast tab or quick settings.
```

##### Evidence

None.

```text
asking for a new forecast
```

Liveness

Pass

Indeterminate

```text
Not applicable: the mutation puts a request into the queue of today and waits for nothing.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
GraphQL ends a request after a time limit of the library (30 s by its documentation, not measured here); REST has none
```

```text
The figures of a forecast that finishes
```

```text
A very slow forecast shows the could-not message and keeps the last result
```

```text
A wrong or half figure
```

```text
A target very far away makes a long simulation; no bound exists today. Probe the slowest usual question in S1
```

crafter

#### Y2

Stressor

```text
The server is updated while an old browser tab is open
```

```text
The tab keeps working over REST and still reads expectedDate
```

```text
The tab shows days as before until it is loaded again
```

```text
A tab that cannot read a forecast
```

```text
REST stays until Story 6969
```

crafter

#### Y3

Bypass

```text
A new Unit field without [UnitRead] or [SafeToCompress]
```

```text
No number for a unit one may not read
```

```text
An unmarked answer is sent uncompressed
```

```text
An unguarded Unit field
```

```text
AccessModuleBoundariesArchUnitTest and AFieldWithTheReadRightNamesItsUnitTest
```

crafter

#### Y4

Stressor

```text
The computer of the reader stands west of UTC, or it is late in the evening
```

```text
The picked day is the day sent, and the shown day is the day answered
```

```text
None
```

```text
A day more or less
```

```text
Tests in the project that runs west of UTC
```

acceptance designer

### Architectural tests

#### T1

```text
Every new forecast field and the mutation are listed among the types that carry the access rule, and no other type of the module reaches Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~AccessModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
The Application and Domain of Forecasting reach other contexts only through their Contracts, and only the listed callers reach them
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T3

```text
Nothing of the reality check, its GraphQL field included, reaches a repository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RealityCheckReadOnlyArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~RealityCheckReadOnlyArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T4

```text
No test type starts a web host that the list does not name, and a class that stopped doing so leaves the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TestHostUseGuardTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T5

```text
The committed schema, from which the browser's types are generated, is the schema the code builds
```

Lighthouse\.Frontend\/schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

```text
The built schema equals the committed file
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T6

```text
The REST address of the reality check and of the single backtest answer as before
```

POST forecast\/reality\-check and forecast\/backtest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

API clients until Story 6969

```text
Names, enum words, dates and status codes of the REST answers stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~RealityCheckWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecasts\.cs

Create

```text
The manual forecast of a leaf unit; nothing answers it outside HTTP
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecast\.cs

Create

```text
Its answer: dates, item counts, likelihood, filter notice, enough data or not
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ItemCountForecast\.cs

Create

```text
A percentile of a how-many forecast read as a count; beside ForecastDate, shared by manual, new item, backtest
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/NewItemForecasts\.cs

Create

```text
The new item forecast of a leaf unit, with the or-less reading
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/LeafUnitAsked\.cs

Create

```text
Looks the unit up, answers not-found, and tells a leaf from an upper unit; the helpers of Flow metrics belong to that module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ForecastFilterChoice\.cs

Create

```text
The filter choice as an enum of the schema and its mapping
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitManualForecastField\.cs

Create

```text
manualForecast on Unit; follows UnitSleRiskField
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitNewItemForecastField\.cs

Create

```text
newItemForecast on Unit; follows UnitSleRiskField
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ManualForecastAnswer\.cs

Create

```text
Schema type ManualForecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/NewItemForecastAnswer\.cs

Create

```text
Schema type NewItemForecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemCountForecastAnswer\.cs

Create

```text
Schema type ItemCountForecast
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Create

```text
The one public entry of the module; follows modules/flow-metrics/index.ts
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/useForecastRun\.ts

Create

```text
Waiting, late answers, kept input and result; the rule three forecasts share
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/manualForecastRead\.ts

Create

```text
Document of manualForecast and its mapping to the view models
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/newItemForecastRead\.ts

Create

```text
Document of newItemForecast and its mapping
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.ts

Create

```text
State of the manual forecast
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.tsx

Create

```text
The form, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.test\.tsx

Create

```text
Its tests, moved; rows about rules go to the hook test
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.beyondTheHorizon\.test\.tsx

Create

```text
Its tests, moved
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.ts

Create

```text
State of the new item forecast
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.tsx

Create

```text
The form, moved; its heading reads the kept input
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.test\.tsx

Create

```text
Its tests, moved
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ManualForecastsTest\.cs

Create

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/NewItemForecastsTest\.cs

Create

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/PinnedTimeZoneTest\.cs

Create

```text
The row that proves the pinned time zone, without a host
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
Manual and new item actions become thin; the day range of REST is built here
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Registers the two classes and the two fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

Extend

```text
ForecastDate.expectedDate becomes a day
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Two fields, their types, and the day of ForecastDate
```

Lighthouse\.Frontend\/biome\.json

Extend

```text
The entry of ManualForecaster.tsx goes; a hook takes its complexity, so no new entry
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Extend

```text
Reads expectedDate as a calendar day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts

Extend

```text
Same, with a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/leaf\-unit\-metrics\-answers\.json

Extend

```text
expectedDate as a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/size\-and\-estimates\-answers\.json

Extend

```text
expectedDate as a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/work\-in\-progress\-answers\.json

Extend

```text
expectedDate as a day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

Extend

```text
Expects the day
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

Extend

```text
Expects the day; stands in for the forms at their new place
```

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.ts

Extend

```text
A year of four digits in formatLocalDate
```

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.test\.ts

Extend

```text
Row for a year below 1000
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Extend

```text
Composes the two parts from the module; keeps the backtest until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx

Extend

```text
Answers GraphQL for the two forecasts; rules go to the hook tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx

Extend

```text
Its rules go to the hook tests; what is left proves the wiring
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx

Extend

```text
Answers GraphQL for the two forecasts
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.tsx

Extend

```text
Moved to modules/forecasting/manual
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.tsx

Extend

```text
Moved to modules/forecasting/new-items
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.test\.tsx

Extend

```text
Moved to modules/forecasting/manual
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.beyondTheHorizon\.test\.tsx

Extend

```text
Moved to modules/forecasting/manual
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.test\.tsx

Extend

```text
Moved to modules/forecasting/new-items
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
New constructor; rows about the calculation go to the two class tests, the rows for the REST history range stay here
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
New constructor of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

```text
New constructor of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

```text
New constructor of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Extend

```text
expectedDate as a day
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Extend

```text
expectedDate as a day
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Extend

```text
expectedDate as a day
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesIntervalRuleIntegrationTest\.cs

Extend

```text
Slow test: to the service port, on ManualForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs

Extend

```text
Slow test: to the service port, on ManualForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDownstreamParityIntegrationTest\.cs

Extend

```text
Slow test: to the service port, on ManualForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWeekendsForeverIntegrationTest\.cs

Extend

```text
Slow test: to the service port, on ManualForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs

Extend

```text
Takes a save-and-list row that nothing else proves
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs

Extend

```text
Slow test: rows to ManualForecastsTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTeamForecastIntegrationTest\.cs

Extend

```text
Slow test: rows to ManualForecastsTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

```text
Goes with its last user
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

```text
Loses what only the moved classes used
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs

Extend

```text
Deleted; its row is one of ManualForecastsTest with a fixed clock
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Extend

```text
Deleted; its rows go to the two class tests and PinnedTimeZoneTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/lighthouse\.runsettings

Extend

```text
Its comment names the class that proves the pin
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Lines of the moved classes go
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SharedHostsDrainTheUpdateQueueGuardTest\.cs

Extend

```text
Entries of the two deleted classes go
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
The two new Unit fields join the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Extend

```text
The new Application types join the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Extend

```text
The two new test classes join the list
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/ManualForecast\.ts

Create

```text
The type both forms show; the same members as models/Forecasts/ManualForecast.ts, which only ForecastService.ts reads after this slice
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

Extend

```text
Its answer gives expectedDate as a day, and the row expects that day
```

Lighthouse\.Frontend\/src\/tests\/flowMetricsFromService\.ts

Extend

```text
Answers expectedDate as a day instead of a point in time
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceCalendarTest\.cs

Extend

```text
Only its comment, which names the test of the pinned time zone at its old place
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ManualAndNewItemForecastsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/forecasting
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.test\.ts

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.test\.ts

Lighthouse\.Frontend\/src\/modules\/forecasting\/pickedDays\.westOfUtc\.test\.ts

None.

None.

#### Public oracle

```text
With fixed draws, ask Query.unit for manualForecast and newItemForecast with days, on a leaf and an upper unit, as readers and strangers, both in one request and five in one. In the browser hooks pick days, type on, clear, and let a run fail or answer late; one run west of UTC and one late in the evening.
```

```text
The written-out figures that REST gave before the move for the fixed draws, and the same as REST now; null on an upper unit; not-allowed alike for stored and missing units, not-found for a missing one; five calculations refused. The picked day is the day sent; only the newest input shows; a failed run keeps the last result with its own heading and says today's message, except the technical text of an unexpected server error.
```

```text
A figure other than the written-out one, also when REST and GraphQL agree on it; a swapped percentile, a lost inversion of new items, a day more or less, an empty answer instead of null, a leaked number, a late answer that replaces a newer one or returns after clearing, or a heading that reads the input of a failed run.
```

##### Promises

P1

P2

P3

P5

P6

P7

#### Prefactoring

```text
Move the manual and the new item calculation out of ForecastController into ManualForecasts and NewItemForecasts, and the two forms into modules/forecasting. Makes the two GraphQL fields possible without a second calculation.
```

```text
The REST answers of manual and itemprediction, the anchor day and the look of both forms
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastControllerCalendarDayAnchorTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BlackoutForecastShiftItemPredictionIntegrationTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastControllerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
ManualForecasts.Of(leaf unit, remainingItems, target day, filter mode) and NewItemForecasts.Of(leaf unit, from, to, target day, item types) hold what the controller does today: working days from the instance's today, blackout days, percentiles 50/70/85/95, for new items 50/30/15/5 turned into 100 - p and sorted high to low. The status fields come from the how-many run when there is a target, otherwise from the date run, as today. ManualForecast (record) carries dates as ForecastDate and counts as ItemCountForecast (percentile, count). The REST controller maps them to ManualForecastDto and keeps the echo of its input.
```

```text
IHowManySimulation.PredictWorkItemCreation keeps its DateTime parameters; NewItemForecasts passes midnights. Its stored created-items answer has only days as its key. Today a REST answer with one day less can be handed to a later question for the full range; with whole days in the calculation this no longer happens.
```

```text
Fields: UnitManualForecastField and UnitNewItemForecastField, each [ExtendObjectType("Unit")] with [UnitRead], [Cost(200)] and [SafeToCompress]. ForecastFilterChoice (AS_CONFIGURED, ON, OFF) maps to ThroughputFilterMode by a total switch. A history that ends before it starts is invalid-request, as flowMetrics answers a wrong range; REST behaves as today.
```

```text
Web: useForecastRun is the one rule for all three waiting forecasts. It builds on useDebouncedRevisionRun (300 ms), counts runs, drops every answer but the newest, keeps { input, result } together, keeps them when a run fails, and counts clearing the input or a change of the unit as newer. Nothing is asked before the reader touched an input. Every run asks the server again; no query cache. useManualForecast and useNewItemForecast hold the input and build the variables.
```

```text
Days: formatLocalDate gets a year of four digits, because typing a year passes through 0002 and 2-01-05 is no LocalDate. A half-typed target of a manual forecast counts as no target, as today; a half-typed day of a new item forecast fails with a message and keeps the last result. Headings read items, types and day from the kept input. TeamManualForecastRun is still reported once per answer that arrives, with a test.
```

```text
Failure text: the message of the error, else today's sentence (Failed to run manual forecast. Please try again. / Failed to run new item forecast. Please try again.). askGraphQl supplies the message, so an unexpected failure of the server reads differently from the REST words Request failed with status code 500. The maintainer accepted that on 2026-12-29 (V4); every other message stays as it is.
```

```text
Prefactoring per file. Split now: ForecastController.cs, two calculations to ManualForecasts.cs and NewItemForecasts.cs. Moved with only their imports changed: ManualForecaster.tsx, NewItemForecaster.tsx and their tests. They, and TeamForecastView.tsx, read ManualForecast from modules/forecasting/ManualForecast.ts. The six realityCheck tests stand in for both forms at the new place. Not applicable, one responsibility each: ForecastingModule.cs, FlowItemForecastLoader.cs, flowItemFields.ts, localDate.ts. ItemForecastAnswer.cs keeps its four small types: one answer, and a split helps nothing here.
```

```text
Slow tests: the four RecurringBlackoutRules classes and the two BlackoutForecastShift classes ask ManualForecasts at the service port or below; the rows that only save and list a rule are deleted where RecurringBlackoutRulesLifecycleIntegrationTest proves them, otherwise they go there. InstanceDayForecastWindow and ForecastControllerCalendarDayAnchor become rows of ManualForecastsTest and NewItemForecastsTest with a fixed clock; the row about the pinned time zone of the test host is kept in a small class without a host. Their lines leave HostUsersStillToMove.
```

##### Constraints

None.

##### Reuse

ManualForecasts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecasts\.cs

CreateNew

```text
The manual forecast of a leaf unit; nothing answers it outside HTTP
```

ManualForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecast\.cs

CreateNew

```text
Its answer: dates, item counts, likelihood, filter notice, enough data or not
```

ItemCountForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ItemCountForecast\.cs

CreateNew

```text
A percentile of a how-many forecast read as a count; beside ForecastDate, shared by manual, new item, backtest
```

NewItemForecasts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/NewItemForecasts\.cs

CreateNew

```text
The new item forecast of a leaf unit, with the or-less reading
```

LeafUnitAsked

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/LeafUnitAsked\.cs

CreateNew

```text
Looks the unit up, answers not-found, and tells a leaf from an upper unit; the helpers of Flow metrics belong to that module
```

ForecastFilterChoice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ForecastFilterChoice\.cs

CreateNew

```text
The filter choice as an enum of the schema and its mapping
```

UnitManualForecastField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitManualForecastField\.cs

CreateNew

```text
manualForecast on Unit; follows UnitSleRiskField
```

UnitNewItemForecastField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitNewItemForecastField\.cs

CreateNew

```text
newItemForecast on Unit; follows UnitSleRiskField
```

ManualForecastAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ManualForecastAnswer\.cs

CreateNew

```text
Schema type ManualForecast
```

NewItemForecastAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/NewItemForecastAnswer\.cs

CreateNew

```text
Schema type NewItemForecast
```

ItemCountForecastAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemCountForecastAnswer\.cs

CreateNew

```text
Schema type ItemCountForecast
```

index

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

CreateNew

```text
The one public entry of the module; follows modules/flow-metrics/index.ts
```

useForecastRun

Lighthouse\.Frontend\/src\/modules\/forecasting\/useForecastRun\.ts

CreateNew

```text
Waiting, late answers, kept input and result; the rule three forecasts share
```

manualForecastRead

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/manualForecastRead\.ts

CreateNew

```text
Document of manualForecast and its mapping to the view models
```

newItemForecastRead

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/newItemForecastRead\.ts

CreateNew

```text
Document of newItemForecast and its mapping
```

useManualForecast

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.ts

CreateNew

```text
State of the manual forecast
```

ManualForecaster

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.tsx

CreateNew

```text
The form, moved from pages/Teams/Detail
```

ManualForecaster\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.test\.tsx

CreateNew

```text
Its tests, moved; rows about rules go to the hook test
```

ManualForecaster\.beyondTheHorizon\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.beyondTheHorizon\.test\.tsx

CreateNew

```text
Its tests, moved
```

useNewItemForecast

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.ts

CreateNew

```text
State of the new item forecast
```

NewItemForecaster

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.tsx

CreateNew

```text
The form, moved; its heading reads the kept input
```

NewItemForecaster\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.test\.tsx

CreateNew

```text
Its tests, moved
```

ManualForecastsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ManualForecastsTest\.cs

CreateNew

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

NewItemForecastsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/NewItemForecastsTest\.cs

CreateNew

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

PinnedTimeZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/PinnedTimeZoneTest\.cs

CreateNew

```text
The row that proves the pinned time zone, without a host
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:25

Extend

```text
Manual and new item actions become thin; the day range of REST is built here
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:14

Extend

```text
Registers the two classes and the two fields
```

ItemForecastAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs\:7

Extend

```text
ForecastDate.expectedDate becomes a day
```

ForecastDate

Lighthouse\.Frontend\/schema\.graphql\:224

Extend

```text
Two fields, their types, and the day of ForecastDate
```

noExcessiveCognitiveComplexity

Lighthouse\.Frontend\/biome\.json\:67

Extend

```text
The entry of ManualForecaster.tsx goes; a hook takes its complexity, so no new entry
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts\:82

Extend

```text
Reads expectedDate as a calendar day
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts\:46

Extend

```text
Same, with a day
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/leaf\-unit\-metrics\-answers\.json\:52

Extend

```text
expectedDate as a day
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/size\-and\-estimates\-answers\.json\:32

Extend

```text
expectedDate as a day
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/work\-in\-progress\-answers\.json\:1080

Extend

```text
expectedDate as a day
```

server

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx\:30

Extend

```text
Expects the day
```

server

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx\:37

Extend

```text
Expects the day; stands in for the forms at their new place
```

formatLocalDate

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.ts\:15

Extend

```text
A year of four digits in formatLocalDate
```

formatLocalDate

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.test\.ts\:110

Extend

```text
Row for a year below 1000
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx\:40

Extend

```text
Composes the two parts from the module; keeps the backtest until S2
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx\:16

Extend

```text
Answers GraphQL for the two forecasts; rules go to the hook tests
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx\:8

Extend

```text
Its rules go to the hook tests; what is left proves the wiring
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx\:11

Extend

```text
Answers GraphQL for the two forecasts
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.tsx\:87

Replace

```text
Moved to modules/forecasting/manual
```

NewItemForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.tsx\:28

Replace

```text
Moved to modules/forecasting/new-items
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.test\.tsx\:13

Replace

```text
Moved to modules/forecasting/manual
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.beyondTheHorizon\.test\.tsx\:7

Replace

```text
Moved to modules/forecasting/manual
```

NewItemForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.test\.tsx\:10

Replace

```text
Moved to modules/forecasting/new-items
```

ForecastControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:22

Extend

```text
New constructor; rows about the calculation go to the two class tests, the rows for the REST history range stay here
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:44

Extend

```text
New constructor of the controller
```

ForecastFilterTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:21

Extend

```text
New constructor of the controller
```

ForecastFilterBacktestIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:24

Extend

```text
New constructor of the controller
```

LeafUnitMetricsOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs\:25

Extend

```text
expectedDate as a day
```

SizeAndEstimatesOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs\:21

Extend

```text
expectedDate as a day
```

WorkInProgressAndPredictabilityOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs\:29

Extend

```text
expectedDate as a day
```

RecurringBlackoutRulesIntervalRuleIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesIntervalRuleIntegrationTest\.cs\:11

Extend

```text
Slow test: to the service port, on ManualForecasts
```

RecurringBlackoutRulesByDateForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs\:19

Extend

```text
Slow test: to the service port, on ManualForecasts
```

RecurringBlackoutRulesDownstreamParityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDownstreamParityIntegrationTest\.cs\:13

Extend

```text
Slow test: to the service port, on ManualForecasts
```

RecurringBlackoutRulesWeekendsForeverIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWeekendsForeverIntegrationTest\.cs\:11

Extend

```text
Slow test: to the service port, on ManualForecasts
```

RecurringBlackoutRulesLifecycleIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs\:11

Extend

```text
Takes a save-and-list row that nothing else proves
```

BlackoutForecastShiftItemPredictionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs\:14

Extend

```text
Slow test: rows to ManualForecastsTest
```

BlackoutForecastShiftTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTeamForecastIntegrationTest\.cs\:10

Extend

```text
Slow test: rows to ManualForecastsTest
```

BlackoutForecastShiftTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:21

Extend

```text
Goes with its last user
```

RecurringBlackoutRulesTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:23

Extend

```text
Loses what only the moved classes used
```

InstanceDayForecastWindowIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs\:27

Replace

```text
Deleted; its row is one of ManualForecastsTest with a fixed clock
```

ForecastControllerCalendarDayAnchorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs\:27

Replace

```text
Deleted; its rows go to the two class tests and PinnedTimeZoneTest
```

ForecastControllerCalendarDayAnchorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/lighthouse\.runsettings\:12

Extend

```text
Its comment names the class that proves the pin
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
Lines of the moved classes go
```

SharedHostsDrainTheUpdateQueueGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SharedHostsDrainTheUpdateQueueGuardTest\.cs\:20

Extend

```text
Entries of the two deleted classes go
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
The two new Unit fields join the list
```

ForecastingApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs\:16

Extend

```text
The new Application types join the list
```

ForecastingUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs\:16

Extend

```text
The two new test classes join the list
```

ForecastDate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastDate\.cs\:7

Reuse

```text
Percentile to date stays in one place; its DateTime stays for REST
```

useDebouncedRevisionRun

Lighthouse\.Frontend\/src\/hooks\/useDebouncedRevisionRun\.ts\:10

Reuse

```text
The 300 ms wait, used by useForecastRun and useDateRange; not changed
```

askGraphQl

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts\:68

Reuse

```text
Refusals and failures as today for every module
```

UnitAccessCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs\:19

Reuse

```text
The rule behind [UnitRead] and [UnitWrite]
```

WhenForecast

Lighthouse\.Frontend\/src\/models\/Forecasts\/WhenForecast\.ts\:20

Reuse

```text
View models Deliveries and items show too; stay until Story 6961
```

ManualForecast

Lighthouse\.Frontend\/src\/modules\/forecasting\/ManualForecast\.ts

CreateNew

```text
The type both forms show; the same members as models/Forecasts/ManualForecast.ts, which only ForecastService.ts reads after this slice
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx\:91

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx\:84

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx\:67

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx\:102

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx\:88

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

ManualForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx\:103

Extend

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx\:330

Extend

```text
Its answer gives expectedDate as a day, and the row expects that day
```

expectedDate

Lighthouse\.Frontend\/src\/tests\/flowMetricsFromService\.ts\:698

Extend

```text
Answers expectedDate as a day instead of a point in time
```

InstanceCalendarTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceCalendarTest\.cs\:24

Extend

```text
Only its comment, which names the test of the pinned time zone at its old place
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecasts\.cs

Changed

```text
The manual forecast of a leaf unit; nothing answers it outside HTTP
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ManualForecast\.cs

Changed

```text
Its answer: dates, item counts, likelihood, filter notice, enough data or not
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ItemCountForecast\.cs

Changed

```text
A percentile of a how-many forecast read as a count; beside ForecastDate, shared by manual, new item, backtest
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/NewItemForecasts\.cs

Changed

```text
The new item forecast of a leaf unit, with the or-less reading
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/LeafUnitAsked\.cs

Changed

```text
Looks the unit up, answers not-found, and tells a leaf from an upper unit; the helpers of Flow metrics belong to that module
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ForecastFilterChoice\.cs

Changed

```text
The filter choice as an enum of the schema and its mapping
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitManualForecastField\.cs

Changed

```text
manualForecast on Unit; follows UnitSleRiskField
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitNewItemForecastField\.cs

Changed

```text
newItemForecast on Unit; follows UnitSleRiskField
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ManualForecastAnswer\.cs

Changed

```text
Schema type ManualForecast
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/NewItemForecastAnswer\.cs

Changed

```text
Schema type NewItemForecast
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemCountForecastAnswer\.cs

Changed

```text
Schema type ItemCountForecast
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Changed

```text
The one public entry of the module; follows modules/flow-metrics/index.ts
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/useForecastRun\.ts

Changed

```text
Waiting, late answers, kept input and result; the rule three forecasts share
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/manualForecastRead\.ts

Changed

```text
Document of manualForecast and its mapping to the view models
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/newItemForecastRead\.ts

Changed

```text
Document of newItemForecast and its mapping
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/useManualForecast\.ts

Changed

```text
State of the manual forecast
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.tsx

Changed

```text
The form, moved from pages/Teams/Detail
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.test\.tsx

Changed

```text
Its tests, moved; rows about rules go to the hook test
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/manual\/ManualForecaster\.beyondTheHorizon\.test\.tsx

Changed

```text
Its tests, moved
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/useNewItemForecast\.ts

Changed

```text
State of the new item forecast
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.tsx

Changed

```text
The form, moved; its heading reads the kept input
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/new\-items\/NewItemForecaster\.test\.tsx

Changed

```text
Its tests, moved
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ManualForecastsTest\.cs

Changed

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/NewItemForecastsTest\.cs

Changed

```text
Rows from the slow tests and from ForecastControllerTest, at the class they are about
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/PinnedTimeZoneTest\.cs

Changed

```text
The row that proves the pinned time zone, without a host
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Changed

```text
Manual and new item actions become thin; the day range of REST is built here
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Changed

```text
Registers the two classes and the two fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

Changed

```text
ForecastDate.expectedDate becomes a day
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Two fields, their types, and the day of ForecastDate
```

source

Lighthouse\.Frontend\/biome\.json

Changed

```text
The entry of ManualForecaster.tsx goes; a hook takes its complexity, so no new entry
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Changed

```text
Reads expectedDate as a calendar day
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.test\.ts

Changed

```text
Same, with a day
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/leaf\-unit\-metrics\-answers\.json

Changed

```text
expectedDate as a day
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/size\-and\-estimates\-answers\.json

Changed

```text
expectedDate as a day
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/samples\/work\-in\-progress\-answers\.json

Changed

```text
expectedDate as a day
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/SizeAndEstimatesOutsideTheTab\.test\.tsx

Changed

```text
Expects the day
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

Changed

```text
Expects the day; stands in for the forms at their new place
```

source

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.ts

Changed

```text
A year of four digits in formatLocalDate
```

test

Lighthouse\.Frontend\/src\/utils\/date\/localDate\.test\.ts

Changed

```text
Row for a year below 1000
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Changed

```text
Composes the two parts from the module; keeps the backtest until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx

Changed

```text
Answers GraphQL for the two forecasts; rules go to the hook tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx

Changed

```text
Its rules go to the hook tests; what is left proves the wiring
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx

Changed

```text
Answers GraphQL for the two forecasts
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.tsx

Migrated

```text
Moved to modules/forecasting/manual
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.tsx

Migrated

```text
Moved to modules/forecasting/new-items
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.test\.tsx

Migrated

```text
Moved to modules/forecasting/manual
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ManualForecaster\.beyondTheHorizon\.test\.tsx

Migrated

```text
Moved to modules/forecasting/manual
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/NewItemForecaster\.test\.tsx

Migrated

```text
Moved to modules/forecasting/new-items
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Changed

```text
New constructor; rows about the calculation go to the two class tests, the rows for the REST history range stay here
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Changed

```text
New constructor of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Changed

```text
New constructor of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Changed

```text
New constructor of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/LeafUnitMetricsOverGraphQlTest\.cs

Changed

```text
expectedDate as a day
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/SizeAndEstimatesOverGraphQlTest\.cs

Changed

```text
expectedDate as a day
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/WorkInProgressAndPredictabilityOverGraphQlTest\.cs

Changed

```text
expectedDate as a day
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesIntervalRuleIntegrationTest\.cs

Changed

```text
Slow test: to the service port, on ManualForecasts
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs

Changed

```text
Slow test: to the service port, on ManualForecasts
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDownstreamParityIntegrationTest\.cs

Changed

```text
Slow test: to the service port, on ManualForecasts
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWeekendsForeverIntegrationTest\.cs

Changed

```text
Slow test: to the service port, on ManualForecasts
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs

Changed

```text
Takes a save-and-list row that nothing else proves
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs

Changed

```text
Slow test: rows to ManualForecastsTest
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTeamForecastIntegrationTest\.cs

Changed

```text
Slow test: rows to ManualForecastsTest
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Changed

```text
Goes with its last user
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Changed

```text
Loses what only the moved classes used
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs

Changed

```text
Deleted; its row is one of ManualForecastsTest with a fixed clock
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Changed

```text
Deleted; its rows go to the two class tests and PinnedTimeZoneTest
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/lighthouse\.runsettings

Changed

```text
Its comment names the class that proves the pin
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
Lines of the moved classes go
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SharedHostsDrainTheUpdateQueueGuardTest\.cs

Changed

```text
Entries of the two deleted classes go
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
The two new Unit fields join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Changed

```text
The new Application types join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Changed

```text
The two new test classes join the list
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.ts

UnchangedCompatible

```text
Two calls lose their last user; the file goes as a whole in S3
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/FlowItemForecastLoader\.cs

UnchangedCompatible

```text
Hands the Application record over as before
```

test

Lighthouse\.EndToEndTests\/tests\/models\/teams\/TeamDetailPage\.ts

UnchangedCompatible

```text
Same screen; run the Forecast specs once, because an API and its form change
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/ManualForecast\.ts

Changed

```text
The type both forms show; the same members as models/Forecasts/ManualForecast.ts, which only ForecastService.ts reads after this slice
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx

Changed

```text
Stands in for the two forms at their new place; nothing else changes until S2
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

Changed

```text
Its answer gives expectedDate as a day, and the row expects that day
```

test

Lighthouse\.Frontend\/src\/tests\/flowMetricsFromService\.ts

Changed

```text
Answers expectedDate as a day instead of a point in time
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceCalendarTest\.cs

Changed

```text
Only its comment, which names the test of the pinned time zone at its old place
```

test

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

UnchangedCompatible

```text
Renders TeamForecastView, which keeps its place; the two forms are stood in for and ask nothing
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.ts

UnchangedCompatible

```text
Only ForecastService.ts and two tests read it from now on; S3 deletes it
```

##### Agreement

ForecastDate\.expectedDate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/ItemForecastAnswer\.cs

Producer

Migrated

```text
From a point in time to a day.
```

ForecastDate\.expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/flowItemFields\.ts

Consumer

Migrated

```text
Same release; reads a calendar day.
```

ForecastDate\.expectedDate

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/ProcessBehaviourOutsideTheTab\.test\.tsx

Producer

Migrated

```text
Its GraphQL answer gives a day.
```

ForecastDate\.expectedDate

Lighthouse\.Frontend\/src\/tests\/flowMetricsFromService\.ts

Producer

Migrated

```text
The answers it builds for GraphQL give a day.
```

##### Not applicable

None.

##### Boundaries

```text
Query.unit(...) { manualForecast newItemForecast }; the manual and new item part of the Forecast tab
```

###### Driven ports

```text
IForecastService, IHowManySimulation, IForecastThroughput
```

```text
IUnitReader, IBlackoutPeriodService, ILighthouseClock
```

```text
fields and ForecastController -> ManualForecasts, NewItemForecasts -> Contracts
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
A run fails after the reader changed the input
```

```text
The last result and the input it belongs to
```

```text
The message at the edge of the screen
```

```text
Figures under the wrong heading
```

```text
Hook tests of useManualForecast and useNewItemForecast
```

acceptance designer

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestPeriods\.cs

Create

```text
The four date rules and their order; today they are a private method of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestRefusalReason\.cs

Create

```text
Why the periods do not fit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtests\.cs

Create

```text
The backtest of a leaf unit; nothing answers it outside HTTP
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtest\.cs

Create

```text
Its answer: periods, percentiles, what was finished, filter notice
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitBacktestField\.cs

Create

```text
backtest on Unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestInput\.cs

Create

```text
Schema input BacktestInput
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestPayload\.cs

Create

```text
A backtest or a refusal; follows ReportPayload
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestAnswer\.cs

Create

```text
Schema type Backtest
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestRefusal\.cs

Create

```text
Schema type with the reason as an enum
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitRealityCheckField\.cs

Create

```text
realityCheck on Unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckAnswer\.cs

Create

```text
Schema types of the reality check
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckReadings\.cs

Create

```text
The six enums of the reality check and their mappings
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/backtestRead\.ts

Create

```text
Document of backtest and its mapping
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/realityCheckRead\.ts

Create

```text
Document of realityCheck and its mapping
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/useBacktest\.ts

Create

```text
State of the backtest
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/backtestRefusalSentence\.ts

Create

```text
The four sentences
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.tsx

Create

```text
The form, moved
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.tsx

Create

```text
The result, moved
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.test\.tsx

Create

```text
Its tests, moved
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.test\.tsx

Create

```text
Its tests, moved
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/useRealityCheck\.ts

Create

```text
Runs the check once at a time and reports its use
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWiring\.test\.tsx

Create

```text
What is left of the six slow files: button, dialog, message
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/ForecastGrade\.ts

Create

```text
The grade that colors.ts and the module share
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/BacktestPeriodsTest\.cs

Create

```text
Both sides of each border and the order
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/BacktestsTest\.cs

Create

```text
Rows of ForecastControllerTest about the calculation
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/ForecastRealityCheck\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ForecastRealityCheck\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckDialog\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckDialog\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckGradedCell\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckGradedCell\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckHeadline\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckHeadline\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLegend\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLegend\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelLabel\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelLabel\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelRow\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelRow\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckPeriodGroup\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckPeriodGroup\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckSummary\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckSummary\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckTable\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckTable\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWindowBadge\.tsx

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckWindowBadge\.tsx

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.ts

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.ts

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.ts

Create

```text
The reality check, moved from pages/Teams/Detail
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.ts

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.test\.ts

Create

```text
Its tests, moved; takes the rows of the slow component tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.test\.ts

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.test\.ts

Create

```text
Its tests, moved; takes the rows of the slow component tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.test\.ts

Extend

```text
Moved to modules/forecasting/reality-check
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
The backtest action becomes thin; keeps dates before existence
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Extend

```text
Loses capacity, filter status and log line
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Extend

```text
Reads the capacity, adds the filter status, writes the log line
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs

Extend

```text
Run without the capacity
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Registers Backtests and the two fields
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Two fields with their types and enums
```

Lighthouse\.Frontend\/biome\.json

Extend

```text
Entries of BacktestForecaster.tsx and TeamForecastView.tsx go when their state is in hooks
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Extend

```text
Exports the backtest and the reality check
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.ts

Extend

```text
Takes day ranges instead of BacktestResult
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.test\.ts

Extend

```text
Same
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

Extend

```text
The backtest at its new place
```

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.ts

Extend

```text
Imports ForecastGrade from its own file
```

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.test\.ts

Extend

```text
Same
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts

Extend

```text
ForecastGrade leaves; the rest goes in S3
```

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

Extend

```text
Answers GraphQL; loses what only the deleted files used
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Extend

```text
Only composes the module; no forecast state left
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx

Extend

```text
Answers GraphQL for the backtest
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx

Extend

```text
Moved to modules/forecasting/backtest
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.tsx

Extend

```text
Moved to modules/forecasting/backtest
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.test\.tsx

Extend

```text
Moved to modules/forecasting/backtest
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.test\.tsx

Extend

```text
Moved to modules/forecasting/backtest
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx

Extend

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
New constructor; rows about the backtest calculation leave, status and sentences stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
New constructor of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

```text
New constructor of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

```text
Asks Backtests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowScenarios\.cs

Extend

```text
Slow test: rules to unit level, few rows stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowSpecifications\.cs

Extend

```text
Loses the steps of the moved rows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckScenarios\.cs

Extend

```text
Slow test: to the service port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckSpecifications\.cs

Extend

```text
Starts no host
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Extend

```text
Calls the new Run and registers what it needs
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

```text
Calls the new Run
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs

Extend

```text
Loses what only Slice06 used
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs

Extend

```text
Keeps the wire rows; rows about rules move
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

```text
New Run, filter status, log line, rows about windows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/RealityCheckVerdictPolicyTest\.cs

Extend

```text
Takes the rows about grading
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

Extend

```text
Registers what the check now asks for
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
The line of Slice06 goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
The two new Unit fields join the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Extend

```text
The new Application types join the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs

Extend

```text
The new Domain types join the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Extend

```text
The two new test classes join the list
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx

Extend

```text
Its backtest rules go to useBacktest.test.ts; the stand-in for BacktestForecaster and the forecastService mock go
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx

Extend

```text
Loses its forecastService mock; the backtest asks GraphQL
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResult\.ts

Create

```text
The type of the backtest result in the module; the same members as models/Forecasts/BacktestResult.ts
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckResult\.ts

Create

```text
The types and closed word lists of the check in the module, without ForecastGrade
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BacktestAndRealityCheckOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/forecasting
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/useBacktest\.test\.ts

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/backtestRefusalSentence\.test\.ts

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/useRealityCheck\.test\.ts

None.

None.

#### Public oracle

```text
With fixed draws, ask Query.unit for backtest and realityCheck on a leaf and an upper unit, as readers and strangers, at both sides of each date rule and with each filter choice, and for all four calculations in one request. In the browser hooks pick wrong dates, let answers come late or fail, and run the check twice.
```

```text
The written-out figures that REST gave before the move for the fixed draws, and the same as REST now; one reason per broken date rule, shown in today's sentence; null on an upper unit, even with wrong dates; not-allowed and not-found as in S1; four calculations in one request are answered. Each check that runs writes today's log line once, a refused one writes none.
```

```text
A figure other than the written-out one, also when REST and GraphQL agree on it; a wrong or missing reason at a border, a reason on an upper unit, a figure or reading other than REST, a request for four refused, a log line missing, doubled or written for a refused request, or a second check started while one runs.
```

##### Promises

P1

P2

P3

P4

P5

P6

P7

P10

#### Prefactoring

```text
Move the backtest and its date rules out of ForecastController, and capacity, filter status and log line of the reality check into its service; move their components, copy and grading into modules/forecasting. Makes the two GraphQL fields possible on the same classes.
```

```text
The REST answers of backtest and reality-check, the order of refusals, the words of the log line, and the look of both parts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~RealityCheckWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Slice06AnOperatorSeesEveryRealityCheckTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastControllerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
BacktestPeriods (Domain) owns the four date rules and their order: START_TOO_RECENT, PERIOD_TOO_SHORT, HISTORY_ENDS_AFTER_START, HISTORY_START_NOT_BEFORE_ITS_END. Backtests.Of(leaf unit, periods, filter mode) takes only checked periods. BacktestPayload holds a backtest or a refusal, never both, as ReportPayload does. REST maps a reason to today's English sentence with status 400; the browser holds the same four sentences in backtestRefusalSentence.ts.
```

```text
The backtest field finds the level first and answers null on an upper unit; only then it reads the dates. REST checks the dates before the unit exists, as today. The payload is an answer, so a refusal is no GraphQL error; useBacktest turns it into the failure of a run: the message, and the last result stays.
```

```text
IForecastRealityCheckService.Run(leaf unit, filter mode) loses its capacity parameter. The service reads the capacity, adds the filter status and writes the log line before the run, with the same words and the same values on, off, none. It gets seven dependencies, the limit; one more means a split. Only the category of the line changes, from the controller to the service. ForecastFilterChoice AS_CONFIGURED is none in the line.
```

```text
realityCheck answers types of its own: RealityCheck with periods, checks per window and horizon, counts, levels and the sound window; enums Determination, CellOutcome, LevelReading, SufficiencyReason, CurrentSettingStanding, NotTestedReason. It leaves out the id and name of the leaf unit, because the question names the unit. Days are LocalDate.
```

```text
Web: useBacktest uses useForecastRun with the four days and the filter; useRealityCheck has no wait and no late answer, its button is blocked while it runs. useThroughputOfBacktest of Flow metrics takes the two day ranges of the kept input instead of BacktestResult. ForecastGrade gets a file of its own in models/Forecasts, because utils/theme/colors.ts reads it and must not reach into a module. The usage event of the check is sent only when its dialog is still open, as today, with a test.
```

```text
Failure text as in S1, with today's fallbacks Failed to run backtest. Please try again. and The reality check could not be run. Please try again. The technical text of an unexpected server error may differ here too (V4).
```

```text
Prefactoring per file. Split now: ForecastController.cs, backtest to Backtests.cs, Backtest.cs, BacktestPeriods.cs, BacktestRefusalReason.cs; RealityCheckResult.ts, ForecastGrade to ForecastGrade.ts. Moved with only their imports changed: BacktestForecaster.tsx, BacktestResultDisplay.tsx, ForecastRealityCheck.tsx, the ten RealityCheck components, realityCheckCopy.ts, realityCheckGrading.ts. The moved files, their tests, useForecastReads.test.ts and TeamForecastView.tsx read BacktestResult and RealityCheckResult from the module; ForecastGrade is read from its own file. Not applicable, one responsibility each: ForecastRealityCheckService.cs, its interface, ForecastingModule.cs, useForecastReads.ts, colors.ts.
```

```text
Slow tests. Read Slice01OneSentenceAboutYourSamplingWindow first: a row about grading, coverage or the sound window goes to RealityCheckVerdictPolicyTest, a row about windows and periods to ForecastRealityCheckServiceTest, a repeat is deleted; a few rows stay at the port. Slice06 goes to the service port without a host: one row per filter choice for the line, one for a missing unit. RealityCheckWireContractTest keeps names, enum words, null members, dates, status codes and the single backtest; rows about rules move or go. The six frontend files shrink to one wiring test; their copy and grading rows go to realityCheckCopy.test.ts and realityCheckGrading.test.ts. The backtest rows of TeamForecastView.autorun.test.tsx go to useBacktest.test.ts; the file goes when no wiring row is left. After this slice no test but those of ForecastService.ts and the shared mocks names forecastService.
```

##### Constraints

None.

##### Reuse

BacktestPeriods

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestPeriods\.cs

CreateNew

```text
The four date rules and their order; today they are a private method of the controller
```

BacktestRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestRefusalReason\.cs

CreateNew

```text
Why the periods do not fit
```

Backtests

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtests\.cs

CreateNew

```text
The backtest of a leaf unit; nothing answers it outside HTTP
```

Backtest

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtest\.cs

CreateNew

```text
Its answer: periods, percentiles, what was finished, filter notice
```

UnitBacktestField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitBacktestField\.cs

CreateNew

```text
backtest on Unit
```

BacktestInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestInput\.cs

CreateNew

```text
Schema input BacktestInput
```

BacktestPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestPayload\.cs

CreateNew

```text
A backtest or a refusal; follows ReportPayload
```

BacktestAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestAnswer\.cs

CreateNew

```text
Schema type Backtest
```

BacktestRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestRefusal\.cs

CreateNew

```text
Schema type with the reason as an enum
```

UnitRealityCheckField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitRealityCheckField\.cs

CreateNew

```text
realityCheck on Unit
```

RealityCheckAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckAnswer\.cs

CreateNew

```text
Schema types of the reality check
```

RealityCheckReadings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckReadings\.cs

CreateNew

```text
The six enums of the reality check and their mappings
```

backtestRead

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/backtestRead\.ts

CreateNew

```text
Document of backtest and its mapping
```

realityCheckRead

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/realityCheckRead\.ts

CreateNew

```text
Document of realityCheck and its mapping
```

useBacktest

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/useBacktest\.ts

CreateNew

```text
State of the backtest
```

backtestRefusalSentence

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/backtestRefusalSentence\.ts

CreateNew

```text
The four sentences
```

BacktestForecaster

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.tsx

CreateNew

```text
The form, moved
```

BacktestResultDisplay

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.tsx

CreateNew

```text
The result, moved
```

BacktestForecaster\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.test\.tsx

CreateNew

```text
Its tests, moved
```

BacktestResultDisplay\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.test\.tsx

CreateNew

```text
Its tests, moved
```

useRealityCheck

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/useRealityCheck\.ts

CreateNew

```text
Runs the check once at a time and reports its use
```

RealityCheckWiring\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWiring\.test\.tsx

CreateNew

```text
What is left of the six slow files: button, dialog, message
```

ForecastGrade

Lighthouse\.Frontend\/src\/models\/Forecasts\/ForecastGrade\.ts

CreateNew

```text
The grade that colors.ts and the module share
```

BacktestPeriodsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/BacktestPeriodsTest\.cs

CreateNew

```text
Both sides of each border and the order
```

BacktestsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/BacktestsTest\.cs

CreateNew

```text
Rows of ForecastControllerTest about the calculation
```

ForecastRealityCheck

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/ForecastRealityCheck\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

ForecastRealityCheck

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ForecastRealityCheck\.tsx\:28

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckDialog

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckDialog\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckDialog

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckDialog\.tsx\:57

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckGradedCell

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckGradedCell\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckGradedCell

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckGradedCell\.tsx\:47

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckHeadline

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckHeadline\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckHeadline

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckHeadline\.tsx\:28

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckLegend

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLegend\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckLegend

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLegend\.tsx\:69

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckLevelLabel

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelLabel\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckLevelLabel

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelLabel\.tsx\:12

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckLevelRow

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelRow\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckLevelRow

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelRow\.tsx\:51

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckPeriodGroup

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckPeriodGroup\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckPeriodGroup

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckPeriodGroup\.tsx\:106

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckSummary

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckSummary\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckSummary

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckSummary\.tsx\:13

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckTable

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckTable\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckTable

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckTable\.tsx\:22

Replace

```text
Moved to modules/forecasting/reality-check
```

RealityCheckWindowBadge

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWindowBadge\.tsx

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

RealityCheckWindowBadge

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckWindowBadge\.tsx\:26

Replace

```text
Moved to modules/forecasting/reality-check
```

realityCheckCopy

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.ts

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

countOf

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.ts\:15

Replace

```text
Moved to modules/forecasting/reality-check
```

realityCheckGrading

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.ts

CreateNew

```text
The reality check, moved from pages/Teams/Detail
```

gradedCheckAt

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.ts\:29

Replace

```text
Moved to modules/forecasting/reality-check
```

realityCheckCopy\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.test\.ts

CreateNew

```text
Its tests, moved; takes the rows of the slow component tests
```

realityCheckCopy

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.test\.ts\:39

Replace

```text
Moved to modules/forecasting/reality-check
```

realityCheckGrading\.test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.test\.ts

CreateNew

```text
Its tests, moved; takes the rows of the slow component tests
```

realityCheckGrading

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.test\.ts\:21

Replace

```text
Moved to modules/forecasting/reality-check
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:25

Extend

```text
The backtest action becomes thin; keeps dates before existence
```

ForecastRealityCheckController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:22

Extend

```text
Loses capacity, filter status and log line
```

ForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:13

Extend

```text
Reads the capacity, adds the filter status, writes the log line
```

IForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs\:8

Extend

```text
Run without the capacity
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:14

Extend

```text
Registers Backtests and the two fields
```

ForecastDate

Lighthouse\.Frontend\/schema\.graphql\:224

Extend

```text
Two fields with their types and enums
```

noExcessiveCognitiveComplexity

Lighthouse\.Frontend\/biome\.json\:67

Extend

```text
Entries of BacktestForecaster.tsx and TeamForecastView.tsx go when their state is in hooks
```

useThroughputOfBacktest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.ts\:48

Extend

```text
Takes day ranges instead of BacktestResult
```

useThroughputOfBacktest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.test\.ts\:7

Extend

```text
Same
```

server

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx\:37

Extend

```text
The backtest at its new place
```

ForecastGrade

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.ts\:15

Extend

```text
Imports ForecastGrade from its own file
```

ForecastGrade

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.test\.ts\:4

Extend

```text
Same
```

RealityCheckResult

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts\:133

Extend

```text
ForecastGrade leaves; the rest goes in S3
```

aRealityCheckAnswer

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx\:276

Extend

```text
Answers GraphQL; loses what only the deleted files used
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx\:40

Extend

```text
Only composes the module; no forecast state left
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx\:16

Extend

```text
Answers GraphQL for the backtest
```

BacktestForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx\:84

Replace

```text
Moved to modules/forecasting/backtest
```

BacktestResultDisplay

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.tsx\:70

Replace

```text
Moved to modules/forecasting/backtest
```

BacktestForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.test\.tsx\:19

Replace

```text
Moved to modules/forecasting/backtest
```

BacktestResultDisplay

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.test\.tsx\:7

Replace

```text
Moved to modules/forecasting/backtest
```

LOADING

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx\:46

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

MINUS

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx\:99

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

runRealityCheck

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx\:82

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

EXPLANATION\_ICON

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx\:35

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

TeamForecastView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx\:25

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

whenever

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx\:27

Replace

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

ForecastControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:22

Extend

```text
New constructor; rows about the backtest calculation leave, status and sentences stay
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:44

Extend

```text
New constructor of the controller
```

ForecastFilterTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:21

Extend

```text
New constructor of the controller
```

ForecastFilterBacktestIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:24

Extend

```text
Asks Backtests
```

Slice01OneSentenceAboutYourSamplingWindowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowScenarios\.cs\:17

Extend

```text
Slow test: rules to unit level, few rows stay
```

Slice01OneSentenceAboutYourSamplingWindowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowSpecifications\.cs\:13

Extend

```text
Loses the steps of the moved rows
```

Slice06AnOperatorSeesEveryRealityCheckTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckScenarios\.cs\:14

Extend

```text
Slow test: to the service port
```

Slice06AnOperatorSeesEveryRealityCheckTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckSpecifications\.cs\:14

Extend

```text
Starts no host
```

RealityCheckAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:40

Extend

```text
Calls the new Run and registers what it needs
```

RealityCheckQueryCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:43

Extend

```text
Calls the new Run
```

RealityCheckOnAWebHost

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs\:20

Extend

```text
Loses what only Slice06 used
```

RealityCheckWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs\:32

Extend

```text
Keeps the wire rows; rows about rules move
```

ForecastRealityCheckServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:19

Extend

```text
New Run, filter status, log line, rows about windows
```

RealityCheckVerdictPolicyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/RealityCheckVerdictPolicyTest\.cs\:7

Extend

```text
Takes the rows about grading
```

SettingsAreReadFromTheirOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs\:40

Extend

```text
Registers what the check now asks for
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The line of Slice06 goes
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
The two new Unit fields join the list
```

ForecastingApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs\:16

Extend

```text
The new Application types join the list
```

ForecastingDomainLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs\:20

Extend

```text
The new Domain types join the list
```

ForecastingUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs\:16

Extend

```text
The two new test classes join the list
```

useFocusTooltip

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/useFocusTooltip\.ts\:10

Reuse

```text
Also used by Refinement; stays and is imported
```

BacktestForecaster

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx\:76

Extend

```text
Its backtest rules go to useBacktest.test.ts; the stand-in for BacktestForecaster and the forecastService mock go
```

forecastService

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx\:45

Extend

```text
Loses its forecastService mock; the backtest asks GraphQL
```

BacktestResult

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResult\.ts

CreateNew

```text
The type of the backtest result in the module; the same members as models/Forecasts/BacktestResult.ts
```

RealityCheckResult

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckResult\.ts

CreateNew

```text
The types and closed word lists of the check in the module, without ForecastGrade
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestPeriods\.cs

Changed

```text
The four date rules and their order; today they are a private method of the controller
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/BacktestRefusalReason\.cs

Changed

```text
Why the periods do not fit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtests\.cs

Changed

```text
The backtest of a leaf unit; nothing answers it outside HTTP
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Backtest\.cs

Changed

```text
Its answer: periods, percentiles, what was finished, filter notice
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitBacktestField\.cs

Changed

```text
backtest on Unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestInput\.cs

Changed

```text
Schema input BacktestInput
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestPayload\.cs

Changed

```text
A backtest or a refusal; follows ReportPayload
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestAnswer\.cs

Changed

```text
Schema type Backtest
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/BacktestRefusal\.cs

Changed

```text
Schema type with the reason as an enum
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UnitRealityCheckField\.cs

Changed

```text
realityCheck on Unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckAnswer\.cs

Changed

```text
Schema types of the reality check
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/RealityCheckReadings\.cs

Changed

```text
The six enums of the reality check and their mappings
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/backtestRead\.ts

Changed

```text
Document of backtest and its mapping
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reads\/realityCheckRead\.ts

Changed

```text
Document of realityCheck and its mapping
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/useBacktest\.ts

Changed

```text
State of the backtest
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/backtestRefusalSentence\.ts

Changed

```text
The four sentences
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.tsx

Changed

```text
The form, moved
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.tsx

Changed

```text
The result, moved
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.test\.tsx

Changed

```text
Its tests, moved
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResultDisplay\.test\.tsx

Changed

```text
Its tests, moved
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/useRealityCheck\.ts

Changed

```text
Runs the check once at a time and reports its use
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWiring\.test\.tsx

Changed

```text
What is left of the six slow files: button, dialog, message
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/ForecastGrade\.ts

Changed

```text
The grade that colors.ts and the module share
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/BacktestPeriodsTest\.cs

Changed

```text
Both sides of each border and the order
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/BacktestsTest\.cs

Changed

```text
Rows of ForecastControllerTest about the calculation
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/ForecastRealityCheck\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/ForecastRealityCheck\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckDialog\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckDialog\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckGradedCell\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckGradedCell\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckHeadline\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckHeadline\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLegend\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLegend\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelLabel\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelLabel\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckLevelRow\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckLevelRow\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckPeriodGroup\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckPeriodGroup\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckSummary\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckSummary\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckTable\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckTable\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckWindowBadge\.tsx

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/RealityCheckWindowBadge\.tsx

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.ts

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.ts

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.ts

Changed

```text
The reality check, moved from pages/Teams/Detail
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.ts

Migrated

```text
Moved to modules/forecasting/reality-check
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckCopy\.test\.ts

Changed

```text
Its tests, moved; takes the rows of the slow component tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckCopy\.test\.ts

Migrated

```text
Moved to modules/forecasting/reality-check
```

test

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/realityCheckGrading\.test\.ts

Changed

```text
Its tests, moved; takes the rows of the slow component tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/realityCheckGrading\.test\.ts

Migrated

```text
Moved to modules/forecasting/reality-check
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Changed

```text
The backtest action becomes thin; keeps dates before existence
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Changed

```text
Loses capacity, filter status and log line
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Changed

```text
Reads the capacity, adds the filter status, writes the log line
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastRealityCheckService\.cs

Changed

```text
Run without the capacity
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Changed

```text
Registers Backtests and the two fields
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Two fields with their types and enums
```

source

Lighthouse\.Frontend\/biome\.json

Changed

```text
Entries of BacktestForecaster.tsx and TeamForecastView.tsx go when their state is in hooks
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Changed

```text
Exports the backtest and the reality check
```

source

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.ts

Changed

```text
Takes day ranges instead of BacktestResult
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.test\.ts

Changed

```text
Same
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/LeafUnitMetricsOutsideTheTab\.test\.tsx

Changed

```text
The backtest at its new place
```

source

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.ts

Changed

```text
Imports ForecastGrade from its own file
```

test

Lighthouse\.Frontend\/src\/utils\/theme\/colors\.test\.ts

Changed

```text
Same
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts

Changed

```text
ForecastGrade leaves; the rest goes in S3
```

test

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

Changed

```text
Answers GraphQL; loses what only the deleted files used
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.tsx

Changed

```text
Only composes the module; no forecast state left
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.test\.tsx

Changed

```text
Answers GraphQL for the backtest
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.tsx

Migrated

```text
Moved to modules/forecasting/backtest
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.tsx

Migrated

```text
Moved to modules/forecasting/backtest
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestForecaster\.test\.tsx

Migrated

```text
Moved to modules/forecasting/backtest
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/BacktestResultDisplay\.test\.tsx

Migrated

```text
Moved to modules/forecasting/backtest
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.compact\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.dialog\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.grading\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.summary\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.trigger\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.realityCheck\.usageData\.test\.tsx

Changed

```text
Deleted; rows go to the copy, grading, hook and wiring tests
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Changed

```text
New constructor; rows about the backtest calculation leave, status and sentences stay
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Changed

```text
New constructor of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Changed

```text
New constructor of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Changed

```text
Asks Backtests
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowScenarios\.cs

Changed

```text
Slow test: rules to unit level, few rows stay
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice01OneSentenceAboutYourSamplingWindowSpecifications\.cs

Changed

```text
Loses the steps of the moved rows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckScenarios\.cs

Changed

```text
Slow test: to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/Slice06AnOperatorSeesEveryRealityCheckSpecifications\.cs

Changed

```text
Starts no host
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Changed

```text
Calls the new Run and registers what it needs
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Changed

```text
Calls the new Run
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs

Changed

```text
Loses what only Slice06 used
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/RealityCheckWireContractTest\.cs

Changed

```text
Keeps the wire rows; rows about rules move
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Changed

```text
New Run, filter status, log line, rows about windows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/RealityCheckVerdictPolicyTest\.cs

Changed

```text
Takes the rows about grading
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

Changed

```text
Registers what the check now asks for
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
The line of Slice06 goes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
The two new Unit fields join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Changed

```text
The new Application types join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingDomainLayoutArchUnitTest\.cs

Changed

```text
The new Domain types join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Changed

```text
The two new test classes join the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/TeamForecastRealityCheckRunEventTests\.cs

UnchangedCompatible

```text
The name and the way of the usage event stay
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/RealityCheckResultDto\.cs

UnchangedCompatible

```text
REST answer; moves with Story 6978
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.autorun\.test\.tsx

Changed

```text
Its backtest rules go to useBacktest.test.ts; the stand-in for BacktestForecaster and the forecastService mock go
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamForecastView\.unitSettings\.test\.tsx

Changed

```text
Loses its forecastService mock; the backtest asks GraphQL
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestResult\.ts

Changed

```text
The type of the backtest result in the module; the same members as models/Forecasts/BacktestResult.ts
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/reality\-check\/RealityCheckResult\.ts

Changed

```text
The types and closed word lists of the check in the module, without ForecastGrade
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/forecastSchemas\.ts

UnchangedCompatible

```text
Only ForecastService.ts and its test read the REST shapes from now on; S3 removes them
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/BacktestResult\.ts

UnchangedCompatible

```text
Only ForecastService.ts and its test read the REST shapes from now on; S3 removes them
```

##### Agreement

useThroughputOfBacktest

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/forecast\/useForecastReads\.ts

Producer

Migrated

```text
Takes day ranges.
```

useThroughputOfBacktest

Lighthouse\.Frontend\/src\/modules\/forecasting\/backtest\/BacktestForecaster\.tsx

Consumer

Migrated

```text
Hands over the ranges of the kept input.
```

##### Not applicable

None.

##### Boundaries

```text
Query.unit(...) { backtest realityCheck }; the backtest and reality check part of the Forecast tab
```

###### Driven ports

```text
IUnitThroughput, IHowManySimulation, IForecastThroughput
```

```text
ILeafCapacityStore, IBlackoutPeriodService, ILighthouseClock, ILogger
```

```text
fields and the two controllers -> Backtests, ForecastRealityCheckService -> Domain and Contracts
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
REST and GraphQL both ask the reality check for its log line
```

```text
One line for each check that runs
```

```text
The category of the line changes
```

```text
Two lines, or one for a refused request
```

```text
Rows on the line in the S2 oracle
```

acceptance designer

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRequests\.cs

Create

```text
Forgets the fingerprints and asks for the forecasts of a unit; nothing does it outside HTTP
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsField\.cs

Create

```text
updateForecasts on Mutation; follows BulkReportChangeFields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsPayload\.cs

Create

```text
Schema type with requested
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/changes\/askForForecasts\.ts

Create

```text
The mutation document and its call
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRequestsTest\.cs

Create

```text
Order and number for each kind of unit; rows of ForecastControllerTest
```

Scripts\/examine\/graphql\-forecasts\-show\.py

Create

```text
Shows the promises over the real HTTP port; follows graphql-flow-metrics-show.py
```

Scripts\/examine\/forecast\-page\-requests\.mjs

Create

```text
Opens the Forecast tab in a browser and lists its requests; follows flow-metrics-page-requests.mjs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
The two update actions become thin; five actions are marked replaced
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Extend

```text
Marked replaced
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Registers ForecastRequests and the mutation
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Six deprecation marks
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The mutation and its payload
```

\.nwave\/examine\.json

Extend

```text
Declares graphql-forecasts-show
```

Scripts\/examine\/build\-examine\-commands

Extend

```text
Builds graphql-forecasts-show
```

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Extend

```text
Exports askForForecasts
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Extend

```text
Asks through the module
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

```text
Asks through the module
```

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts

Extend

```text
Loses refreshForecastsForPortfolio
```

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.test\.ts

Extend

```text
Loses its row
```

Lighthouse\.Frontend\/src\/services\/Api\/TeamService\.ts

Extend

```text
Loses updateForecastsForTeamPortfolios
```

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.ts

Extend

```text
Deleted; the module replaced it
```

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.test\.ts

Extend

```text
Deleted with the service
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Loses forecastService
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Loses the forecast service and the two calls
```

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

Extend

```text
Loses the last mention of the service
```

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx

Extend

```text
Mock without the service
```

Lighthouse\.Frontend\/src\/hooks\/useLicenseRestrictions\.test\.ts

Extend

```text
Mock without the service
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/forecastSchemas\.ts

Extend

```text
Loses the schemas only the REST service read; keeps what models/Feature.ts reads
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.ts

Extend

```text
Deleted; replaced by the module's type
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.test\.ts

Extend

```text
Deleted with the model
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/BacktestResult\.ts

Extend

```text
Deleted; replaced by the module's type
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts

Extend

```text
Deleted; replaced by the module's type
```

Lighthouse\.Frontend\/src\/models\/Forecasts\/WhenForecast\.beyondTheHorizon\.test\.ts

Extend

```text
Reads the model without the REST service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
New constructor; rows about order and number leave, status codes stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
Asks ForecastRequests
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

```text
New constructor of the controller, or asks ManualForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/RoundsThatMaySkipTheForecast\.cs

Extend

```text
Asks ForecastRequests instead of the controller
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastControllerAuthorizationTests\.cs

Extend

```text
Deleted; covered by the oracle and ForecastControllerTest
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/MetricsRoutesAreDeprecatedTest\.cs

Extend

```text
The number of deprecated addresses outside the metrics rises
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
The line of the deleted class goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
The mutation joins the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Extend

```text
ForecastRequests joins the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Extend

```text
ForecastRequestsTest joins the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/AskingForForecastsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~AskingForForecastsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastRoutesAreDeprecatedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/forecasting
bash .claude/scripts/heavy-run.sh pnpm --dir Lighthouse.Frontend build
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/ForecastRoutesAreDeprecatedTest\.cs

Lighthouse\.Frontend\/src\/modules\/forecasting\/changes\/askForForecasts\.test\.ts

None.

None.

#### Public oracle

```text
Call Mutation.updateForecasts for an upper unit, for leaf units that work for two units and for none, twice in a row, without write access, and for a missing unit. Read the API description. In the browser ask from the quick settings of both kinds of unit.
```

```text
requested is 1, 2, 0; the fingerprints are forgotten before the forecasts are asked for, and asking again asks again; not-allowed and not-found leave the queue and the fingerprints as they were. The six forecast addresses are marked deprecated and nothing else gains the mark; the browser sends no forecast request over REST.
```

```text
A forecast asked for or a fingerprint forgotten on a refused request, a second request that is skipped, a wrong number, a missing or additional deprecation mark, or a request to /forecast/ from the browser.
```

##### Promises

P8

P9

P11

P12

#### Prefactoring

```text
Move the two update requests out of ForecastController into ForecastRequests. Makes one mutation for every level possible on the same class.
```

```text
The status codes and numbers of both REST addresses, and that a request always leads to a new forecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/UnchangedRoundsSkipAtThePortTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~UnchangedRoundsSkipAtThePortTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ForecastControllerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
ForecastRequests.Ask(UnitId) answers how many forecasts it asked for, or nothing for a missing unit. An upper unit asks for its own, a leaf unit for each unit GetPortfolioIdsForTeam names. It forgets the fingerprints first and asks then; the other way round a quick run could skip. REST keeps 202 without a body for an upper unit, 202 with the number for a leaf unit, 404 for a missing one. REST knows only the number, so it finds the upper unit first and hands its UnitId over.
```

```text
UpdateForecastsField: [ExtendObjectType("Mutation")], [UnitWrite], argument unit: UnitKey, no [SafeToCompress], default cost. UpdateForecastsPayload has only requested. Order: write access, existence, then the request; there is no level refusal, because every level can ask.
```

```text
Web: askForForecasts(unit) in the module, exported by index.ts, replaces refreshForecastsForPortfolio and updateForecastsForTeamPortfolios in UpperUnitOnItsLevel.tsx and LeafUnitDetail.tsx. The words, the update signs and the way a failure shows stay. The file ForecastService.ts, its test, its place in ApiServiceContext and in the mocks, the models and schemas only it used go; forecastSchemas.ts keeps what models/Feature.ts reads. ManualForecast.ts, BacktestResult.ts and RealityCheckResult.ts in models/Forecasts have no reader left but ForecastService.ts, forecastSchemas.ts and their tests, because S1 and S2 pointed the others at the types of the module.
```

```text
[ReplacedByGraphQl] on the six actions; openapi/v1.json is written anew once. MetricsRoutesAreDeprecatedTest counts the deprecated addresses outside the metrics and says to raise the number on purpose; it rises by the forecast addresses. ForecastRoutesAreDeprecatedTest names the six.
```

```text
Probe for the last examination: Scripts/examine/graphql-forecasts-show.py, declared as graphql-forecasts-show with 600 s in .nwave/examine.json and wrapped by build-examine-commands, on a port of its own and a throwaway instance with demo data. Topics over the real HTTP port: same-results (REST beside GraphQL, two runs each, so the spread of the draws shows), picked-day (a REST time of day beside the GraphQL day), refusals, other-levels, backtest-reasons, too-little-data, new-forecast (number, asked twice, refused leaves the refresh history as it was), check-in-the-log, deprecated, many-at-once (four pass, five refused), page-requests (forecast-page-requests.mjs opens the tab in a browser, also west of UTC, fails and delays answers, and lists requests, messages and headings). The usage line of each topic says what it shows.
```

```text
Slow tests: Slice01UserPressScenarios is already at the port since Story 6380, as two rows of UnchangedRoundsSkipAtThePortTest; RoundsThatMaySkipTheForecast now asks ForecastRequests instead of the controller. ForecastControllerAuthorizationTests is deleted: the guard rows of the oracle and the not-found row of ForecastControllerTest cover it. Its line leaves HostUsersStillToMove.
```

```text
Prefactoring per file. Split now: ForecastController.cs, the two update requests to ForecastRequests.cs. Not applicable, one responsibility or only lines deleted: ForecastRealityCheckController.cs, ForecastingModule.cs, ApiServiceContext.ts, MockApiServiceProvider.ts, PortfolioService.ts, TeamService.ts, LeafUnitDetail.tsx, UpperUnitOnItsLevel.tsx.
```

##### Constraints

None.

##### Reuse

ForecastRequests

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRequests\.cs

CreateNew

```text
Forgets the fingerprints and asks for the forecasts of a unit; nothing does it outside HTTP
```

UpdateForecastsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsField\.cs

CreateNew

```text
updateForecasts on Mutation; follows BulkReportChangeFields
```

UpdateForecastsPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsPayload\.cs

CreateNew

```text
Schema type with requested
```

askForForecasts

Lighthouse\.Frontend\/src\/modules\/forecasting\/changes\/askForForecasts\.ts

CreateNew

```text
The mutation document and its call
```

ForecastRequestsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRequestsTest\.cs

CreateNew

```text
Order and number for each kind of unit; rows of ForecastControllerTest
```

graphql\-forecasts\-show

Scripts\/examine\/graphql\-forecasts\-show\.py

CreateNew

```text
Shows the promises over the real HTTP port; follows graphql-flow-metrics-show.py
```

forecast\-page\-requests

Scripts\/examine\/forecast\-page\-requests\.mjs

CreateNew

```text
Opens the Forecast tab in a browser and lists its requests; follows flow-metrics-page-requests.mjs
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:25

Extend

```text
The two update actions become thin; five actions are marked replaced
```

ForecastRealityCheckController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:22

Extend

```text
Marked replaced
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:14

Extend

```text
Registers ForecastRequests and the mutation
```

deprecated

Lighthouse\.Backend\/openapi\/v1\.json\:1768

Extend

```text
Six deprecation marks
```

ForecastDate

Lighthouse\.Frontend\/schema\.graphql\:224

Extend

```text
The mutation and its payload
```

graphql\-flow\-metrics\-show

\.nwave\/examine\.json\:152

Extend

```text
Declares graphql-forecasts-show
```

graphql\-flow\-metrics\-show

Scripts\/examine\/build\-examine\-commands\:2393

Extend

```text
Builds graphql-forecasts-show
```

UpperUnitOnItsLevel

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:73

Extend

```text
Asks through the module
```

LeafUnitDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:88

Extend

```text
Asks through the module
```

PortfolioService

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts\:17

Extend

```text
Loses refreshForecastsForPortfolio
```

PortfolioService

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.test\.ts\:6

Extend

```text
Loses its row
```

TeamService

Lighthouse\.Frontend\/src\/services\/Api\/TeamService\.ts\:18

Extend

```text
Loses updateForecastsForTeamPortfolios
```

ForecastService

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.ts\:45

Replace

```text
Deleted; the module replaced it
```

ForecastService

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.test\.ts\:14

Replace

```text
Deleted with the service
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:158

Extend

```text
Loses forecastService
```

unanswered

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:42

Extend

```text
Loses the forecast service and the two calls
```

aRealityCheckAnswer

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx\:276

Extend

```text
Loses the last mention of the service
```

TerminologyConfiguration

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx\:9

Extend

```text
Mock without the service
```

useLicenseRestrictions

Lighthouse\.Frontend\/src\/hooks\/useLicenseRestrictions\.test\.ts\:97

Extend

```text
Mock without the service
```

ManualForecastSchema

Lighthouse\.Frontend\/src\/models\/Forecasts\/forecastSchemas\.ts\:32

Extend

```text
Loses the schemas only the REST service read; keeps what models/Feature.ts reads
```

ManualForecast

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.ts\:16

Replace

```text
Deleted; replaced by the module's type
```

ManualForecast

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.test\.ts\:21

Replace

```text
Deleted with the model
```

BacktestResult

Lighthouse\.Frontend\/src\/models\/Forecasts\/BacktestResult\.ts\:25

Replace

```text
Deleted; replaced by the module's type
```

RealityCheckResult

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts\:133

Replace

```text
Deleted; replaced by the module's type
```

WhenForecast

Lighthouse\.Frontend\/src\/models\/Forecasts\/WhenForecast\.beyondTheHorizon\.test\.ts\:5

Extend

```text
Reads the model without the REST service
```

ForecastControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:22

Extend

```text
New constructor; rows about order and number leave, status codes stay
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:44

Extend

```text
Asks ForecastRequests
```

ForecastFilterTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:21

Extend

```text
New constructor of the controller, or asks ManualForecasts
```

RoundsThatMaySkipTheForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/RoundsThatMaySkipTheForecast\.cs\:52

Extend

```text
Asks ForecastRequests instead of the controller
```

ForecastControllerAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastControllerAuthorizationTests\.cs\:6

Replace

```text
Deleted; covered by the oracle and ForecastControllerTest
```

MetricsRoutesAreDeprecatedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/MetricsRoutesAreDeprecatedTest\.cs\:11

Extend

```text
The number of deprecated addresses outside the metrics rises
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The line of the deleted class goes
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
The mutation joins the list
```

ForecastingApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs\:16

Extend

```text
ForecastRequests joins the list
```

ForecastingUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs\:16

Extend

```text
ForecastRequestsTest joins the list
```

IForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IForecastUpdater\.cs\:5

Reuse

```text
The queue of forecasts, as today
```

ReplacedByGraphQlAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedByGraphQlAttribute\.cs\:8

Reuse

```text
The deprecation mark, as for the metrics
```

Lighthouse

Scripts\/examine\/throwaway\_lighthouse\.py\:49

Reuse

```text
Instance, keys, people and browser of the probe
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRequests\.cs

Changed

```text
Forgets the fingerprints and asks for the forecasts of a unit; nothing does it outside HTTP
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsField\.cs

Changed

```text
updateForecasts on Mutation; follows BulkReportChangeFields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/GraphQl\/UpdateForecastsPayload\.cs

Changed

```text
Schema type with requested
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/changes\/askForForecasts\.ts

Changed

```text
The mutation document and its call
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRequestsTest\.cs

Changed

```text
Order and number for each kind of unit; rows of ForecastControllerTest
```

source

Scripts\/examine\/graphql\-forecasts\-show\.py

Changed

```text
Shows the promises over the real HTTP port; follows graphql-flow-metrics-show.py
```

source

Scripts\/examine\/forecast\-page\-requests\.mjs

Changed

```text
Opens the Forecast tab in a browser and lists its requests; follows flow-metrics-page-requests.mjs
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Changed

```text
The two update actions become thin; five actions are marked replaced
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Changed

```text
Marked replaced
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Changed

```text
Registers ForecastRequests and the mutation
```

source

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
Six deprecation marks
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The mutation and its payload
```

source

\.nwave\/examine\.json

Changed

```text
Declares graphql-forecasts-show
```

source

Scripts\/examine\/build\-examine\-commands

Changed

```text
Builds graphql-forecasts-show
```

source

Lighthouse\.Frontend\/src\/modules\/forecasting\/index\.ts

Changed

```text
Exports askForForecasts
```

source

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Changed

```text
Asks through the module
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Changed

```text
Asks through the module
```

source

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts

Changed

```text
Loses refreshForecastsForPortfolio
```

test

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.test\.ts

Changed

```text
Loses its row
```

source

Lighthouse\.Frontend\/src\/services\/Api\/TeamService\.ts

Changed

```text
Loses updateForecastsForTeamPortfolios
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.ts

Changed

```text
Deleted; the module replaced it
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ForecastService\.test\.ts

Changed

```text
Deleted with the service
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
Loses forecastService
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Changed

```text
Loses the forecast service and the two calls
```

test

Lighthouse\.Frontend\/src\/tests\/RealityCheckFixture\.tsx

Changed

```text
Loses the last mention of the service
```

test

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx

Changed

```text
Mock without the service
```

test

Lighthouse\.Frontend\/src\/hooks\/useLicenseRestrictions\.test\.ts

Changed

```text
Mock without the service
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/forecastSchemas\.ts

Changed

```text
Loses the schemas only the REST service read; keeps what models/Feature.ts reads
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.ts

Changed

```text
Deleted; replaced by the module's type
```

test

Lighthouse\.Frontend\/src\/models\/Forecasts\/ManualForecast\.test\.ts

Changed

```text
Deleted with the model
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/BacktestResult\.ts

Changed

```text
Deleted; replaced by the module's type
```

source

Lighthouse\.Frontend\/src\/models\/Forecasts\/RealityCheckResult\.ts

Changed

```text
Deleted; replaced by the module's type
```

test

Lighthouse\.Frontend\/src\/models\/Forecasts\/WhenForecast\.beyondTheHorizon\.test\.ts

Changed

```text
Reads the model without the REST service
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Changed

```text
New constructor; rows about order and number leave, status codes stay
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Changed

```text
Asks ForecastRequests
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Changed

```text
New constructor of the controller, or asks ManualForecasts
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/RoundsThatMaySkipTheForecast\.cs

Changed

```text
Asks ForecastRequests instead of the controller
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastControllerAuthorizationTests\.cs

Changed

```text
Deleted; covered by the oracle and ForecastControllerTest
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/MetricsRoutesAreDeprecatedTest\.cs

Changed

```text
The number of deprecated addresses outside the metrics rises
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
The line of the deleted class goes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
The mutation joins the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Changed

```text
ForecastRequests joins the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingUnitTestPlacementTest\.cs

Changed

```text
ForecastRequestsTest joins the list
```

test

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts

UnchangedCompatible

```text
Starts a forecast over REST until Story 6969
```

source

Scripts\/examine\/additional\-fields\-edit\-show\.cs

UnchangedCompatible

```text
Uses the REST address, which stays
```

##### Agreement

openapi\/v1\.json

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Producer

UnchangedCompatible

```text
Only marks; no address, input or answer changes.
```

##### Not applicable

None.

##### Boundaries

```text
Mutation.updateForecasts(unit); the quick settings of a unit; the OpenAPI document
```

###### Driven ports

```text
IForecastUpdater
```

```text
IForecastInputFingerprintStore, IFeatureWorkReader, IUnitReader
```

```text
mutation and ForecastController -> ForecastRequests -> Contracts and the updater port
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

SinglePointOfFailure

```text
The process stops between forgetting the fingerprints and asking for the forecasts
```

```text
The next round forecasts in full, because nothing says it may skip
```

```text
The forecast comes with the next round instead of at once
```

```text
A forecast that is skipped although somebody asked for it
```

```text
Forget first, ask second; a row in ForecastRequestsTest
```

crafter

##### Architectural tests

None.

##### Contract tests

###### T7

```text
The committed API description equals the code and breaks no client
```

Lighthouse\.Backend\/openapi\/v1\.json

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

API clients until Story 6969

```text
The built description equals the committed file
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OpenApiExactDocumentTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## ADRs

None.
