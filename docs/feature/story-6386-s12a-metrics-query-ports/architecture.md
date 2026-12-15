# Architecture brief: story\-6386\-s12a\-metrics\-query\-ports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Read-side query ports per capability take a unit and return domain or kernel types; the two metrics controllers and the C1 unit metrics controller call them and keep only HTTP concerns (routing, guard, 404, parameter binding, response mapping). Identity-only reads take UnitId; reads that depend on the unit's own settings take the loaded Unit; a leaf-only capability takes Team. Query port composes metrics, series, history and calendar reads; I*MetricsService keeps computing and caching. Owner: Flow metrics Application, except the Feature gathering port in Forecasting.
```

#### D2

```text
Port homes: IChartBlackoutDays, IThroughputViewQuery, IOverTimeHistory, IBlockedHistoryQuery in Modules/FlowMetrics/Application (ThroughputView in Contracts); IFeatureForecastContext in Modules/Forecasting/Contracts with its class in Forecasting Application, because Flow metrics may not reach Forecasting (rule R5). No new context or edge; ADR-270 and ARCHITECTURE.md section 4 unchanged; section 6 amended in S6 with the text in feature-delta.md.
```

#### D3

```text
Route placement under DD28 is internal only, no route changes: forecastInputCandidates sits with a Forecasting controller; throughput, throughput view, process behaviour charts and multiitemforecastpredictabilityscore stay with metrics. Full 37 plus 39 route table in feature-delta.md.
```

#### D4

```text
Checkers: No model for any claim: every port is a pure function or a single stored read with no shared state, multi-step protocol, concurrency or crash window; liveness has no claim (synchronous reads). Laws are covered by finite examples and generated properties on the pure core. No Quint, TLA+ or Agda was run; this is not a waiver.
```

#### D5

```text
Paradigm object_oriented: each decision has a cohesive owner. ThroughputView is a value object; OverTimeAnswer and OverTimeRefusal are a closed choice type; blocked history is a strategy per unit kind behind one interface; ports are application query services that coordinate and decide nothing about one object's data.
```

#### D6

```text
Behaviour-free ordering kept: over-time checks run refusal first, then unit existence (FindTeam for leaf, FindPortfolio for upper, level-blind exactly as today), then the series read. The two S107 suppressions stay (DD28). Names: class names TeamMetricsController and PortfolioMetricsController stay (dated exception); everything else touched becomes leaf unit or upper unit with the two-level check.
```

### Constraints

#### K1

```text
Routes, DTO shapes, serialized responses, RbacGuards and screens do not change. Module Application types name no API type, no EF Core, no Forecasting type from Flow metrics. Architecture rules are tightened or left, never loosened. Mutation score of touched code 80 percent or more. Test budgets are the defaults; no derogation. No usage-data event (no user-visible capability).
```

#### K2

```text
Inputs: startDate and endDate for over-time reads are optional with no bound on range; a lone bound is a legal open window; a window is inverted only when both bounds are given and start date is later than end date. Horizon for within-SLE must be one of WithinSleSnapshotWriter.Horizons (30, 60, 90); percentile horizon is nullable and unchecked, as today. Process behaviour type must be a defined enum value.
```

#### K3

```text
The item is behaviour-free: routes, DTO shapes, serialized responses, RbacGuards and screens are unchanged (maintainer's request; DD28, 2026-12-12).
```

#### K4

```text
The leaf-only throughput port takes the leaf unit, as ILeafUnitRefresh and LeafUnitRefresh do: its parameter is named leafUnit and no member name contains Team. The codebase has no leaf unit type other than the concrete Team that ITeamMetricsService computes over, so that is the carrier; no new abstraction is created. This settles the earlier proposal and follows DL13 and DL14 (host ruling 1). ADR-059 Because text names the controllers and is amended in S6.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
TeamMetricsController and PortfolioMetricsController now, the C1 unit metrics controller later, through the five query ports
```

#### Driven ports

```text
IBlackoutPeriodService
```

```text
ITeamMetricsService, IThroughputFilter
```

```text
IPercentilesOverTimeSeriesQuery, IProcessBehaviorSeriesQuery, IWithinSleOverTimeSeriesQuery, IUnitReader
```

```text
IBlockedCountSnapshotRepository, IWorkItemBlockedTransitionRepository, IFeatureBlockedTransitionRepository, IWorkItemRepository, IBlockedItemService
```

```text
IItemForecastReader
```

```text
API depends on module Application and Contracts; Flow metrics Application depends on kernel, OrganisationSetup and WorkItems contracts and repository interfaces, never on API, EF Core, adapters or Forecasting; Forecasting Application depends on OrganisationSetup contracts
```

#### Failures

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

#### C1

```text
A refused over-time request is refused before the unit is looked up and before any series is read
```

```text
A bad window against a missing unit would answer 404 instead of 400, or a read for a missing unit would trigger the gap filler
```

IOverTimeHistory

```text
optional start and end dates, horizon, metric type, unit id
```

OverTimeHistory\.Percentiles\, ProcessBehavior\, WithinSle

TeamMetricsController and PortfolioMetricsController\, later the unit metrics controller

```text
HTTP 400 with the unchanged message, 404, or the series
```

```text
A caller reading the three series ports directly skips the checks; the new architecture rule forbids the controllers from holding them
```

### States

Excluded

```text
An upper unit passed to the leaf-only throughput view port
```

type\: the parameter is the leaf unit

Unknown

```text
Exact list of host test files calling a metrics route (42 or 44 of 50 by two counts); fixed per slice from the HostUsersStillToMove list when the slice touches them
```

acceptance designer of each slice

### Models

None.

### Closure

```text
query ports S6 to S10
```

Safety

Pass

DesignedNotBuilt

```text
Closed result types and a leaf-only port that takes the leaf unit make the wrong call not compile; checked by examples, not by a formal model
```

##### Evidence

None.

```text
query ports S6 to S10
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each result variant is built from admitted input by the named class
```

##### Evidence

None.

```text
query ports S6 to S10
```

PublicReachability

Pass

DesignedNotBuilt

```text
input -> controller parameter binding -> IChartBlackoutDays/IThroughputViewQuery/IOverTimeHistory/IBlockedHistoryQuery/IFeatureForecastContext -> existing route response; each controller action calls its port
```

##### Evidence

None.

```text
query ports S6 to S10
```

Liveness

Pass

Indeterminate

```text
No liveness claim: every port is a synchronous read that returns or throws; no fairness or progress property exists
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Negate: Team and Portfolio code only looks alike
```

```text
Every answer of every route
```

```text
Fewer constructor dependencies
```

```text
A forced common shape that changes a keyspace read
```

```text
Blocked history keeps one strategy per kind
```

S9 crafter and the unchanged HTTP tests

#### Y2

Bypass

```text
Negate: only the ports read the data
```

```text
One read layer
```

```text
Other controllers (S12b) keep their own reads until moved
```

```text
A metrics controller holding a repository, the blackout service or the forecast reader after its slice
```

```text
Reflection or a new controller copying logic
```

the new MetricsControllersHoldOnlyHttpConcerns architecture rule

#### Y3

SinglePointOfFailure

```text
Negate: the unit exists when the route is hit
```

```text
404 for a missing unit
```

```text
none
```

```text
A level-aware existence check that changes the answer for a unit above level 2 on the old route
```

```text
C1 may tighten existence
```

C1

### Architectural tests

None.

### Contract tests

None.

## Slices

### S6

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IChartBlackoutDays\.cs

Create

```text
Port for blackout day indices and process behaviour chart annotation
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ChartBlackoutDays\.cs

Create

```text
Implementation over IBlackoutPeriodService; replaces two identical private copies
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Register the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Call the port; delete private copies and the blackout dependency
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Same
```

ARCHITECTURE\.md

Extend

```text
Apply the section 6 amendment text from feature-delta.md
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ChartBlackoutDaysTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ChartBlackoutDaysTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RecurringBlackoutEventsSeamArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Ask the throughput run chart and the throughput process behaviour chart of a leaf unit and an upper unit for 2026-12-01 to 2026-12-31 with a blackout period 2026-12-24 to 2026-12-26 (at the port: IChartBlackoutDays.DayIndices and Annotate for that range)
```

```text
Day indices 23, 24 and 25 are marked on both charts of both kinds of unit; a range with no period marks none
```

```text
Delete the Annotate call or shift the index base by one: the indices differ and the test fails
```

##### Promises

P1

P2

P7

#### Prefactoring

```text
L2 extract: move the two identical private blackout helpers into IChartBlackoutDays, Team first then Portfolio, as separate commits before the edit that deletes the copies; follow-up change: S7 to S10 reuse the port skeleton
```

```text
Every route answer, DTO shape and RbacGuard
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IBlackoutPeriodService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IBlackoutPeriodService\.cs\:7

Reuse

```text
Owns the effective blackout days; the new port calls it and decides nothing about the calendar
```

GetBlackoutDayIndices

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutDaysExtensions\.cs\:8

Reuse

```text
The index rule already lives here; the port only composes it
```

Lighthouse

ARCHITECTURE\.md\:1

Extend

```text
Section 6 of the architecture document is amended with the convention text; no new document
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of PortfolioMetricsController, the owner of this part of the move
```

ChartBlackoutDays

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ChartBlackoutDays\.cs\:1

CreateNew

```text
Target of the slice: Create of ChartBlackoutDays, the owner of this part of the move
```

IChartBlackoutDays

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IChartBlackoutDays\.cs\:1

CreateNew

```text
Target of the slice: Create of IChartBlackoutDays, the owner of this part of the move
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Extend

```text
Target of the slice: Extend of FlowMetricsModule, the owner of this part of the move
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of TeamMetricsController, the private blackout helpers are deleted and the port is called
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:717

Changed

```text
Private helpers removed, 9 call sites call the port
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:402

Changed

```text
Private helpers removed, 11 call sites call the port
```

arch\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RecurringBlackoutEventsSeamArchUnitTest\.cs\:44

UnchangedCompatible

```text
Unchanged in S6: the controllers keep IBlackoutPeriodService for Feature forecast windows until S10, so the rule stays compatible; S10 retargets and tightens it to the port
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Blackout behaviour cases move to the port test; constructor gains the port
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Migrated

```text
Same
```

docs

ARCHITECTURE\.md\:270

Changed

```text
Section 6 read-path and two-ports bullets amended
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ChartBlackoutDays\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IChartBlackoutDays\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Changed

```text
Target file Extend for the slice; no other caller of the new code exists yet
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared wire or schema contract changes; both callers sit in one deployable and change in the same commit
```

contract_tests

```text
Callers are in one deployable and change together; the oracle covers them
```

##### Boundaries

None.

##### Observations

```text
Indices marked for a range: IChartBlackoutDays.DayIndices(DateTime start, DateTime end) and IChartBlackoutDays.Annotate(chart, DateTime start, DateTime end) both take the range as (start, end)
```

int\[\] ascending\; ProcessBehaviourChart with blackout days

```text
Which period or rule produced a day
```

##### Equality

indices observation

```text
Equal when the ordered index arrays are equal
```

##### Constructors

ChartBlackoutDays

ChartBlackoutDays\(IBlackoutPeriodService\)

##### Laws

###### L6

```text
For any range and any set of blackout periods, the indices are exactly the days of the range covered by a period, ordered ascending, and Annotate marks the same days on the chart
```

Invariant

Application

ChartBlackoutDays

###### Treatment

Broad

###### Generator

```text
ranges of 1 to 400 days, 0 to 5 periods anywhere around the range, including periods touching or outside it
```

400 days\, 5 periods

fixed seed printed on failure\, replayable

###### Must include

```text
period straddling the start
```

```text
period straddling the end
```

```text
no period
```

1

```text
framework shrinking of range length and period count
```

```text
a day-by-day loop over the range against the periods, not the production index arithmetic
```

```text
Off-by-one on the start index
```

###### Evidence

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

###### T6

```text
Neither TeamMetricsController nor PortfolioMetricsController declares a method that marks chart blackout days (GetBlackoutDayIndicesArray, AnnotateBlackoutDays); chart marking goes only through IChartBlackoutDays. Population of the rule: every class in the API namespace whose name ends MetricsController, with TeamFeatureSizeMetricsController explicitly excluded because it moves in the later item S12b; the checked list is compared both ways to that population. The controllers may still use IBlackoutPeriodService for Feature forecast windows until S10 moves them; S10 tightens this rule to forbid the dependency. Rule is RED today: both controllers declare both helpers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest|FullyQualifiedName~RecurringBlackoutEventsSeamArchUnitTest
```

##### Contract tests

None.

### S7

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IThroughputViewQuery\.cs

Create

```text
Port for the three view-dependent leaf unit reads
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs

Create

```text
Implementation over ITeamMetricsService
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ThroughputView\.cs

Create

```text
Value object: Filtered or Unfiltered, parsed once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Register the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Call the port; delete GetThroughputForView, GetPredictabilityScoreForView and GetPbcForView
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ThroughputViewQueryTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

None.

None.

#### Public oracle

```text
Ask throughput, its process behaviour chart and the predictability score of a leaf unit with a filter rule for 2026-12-01 to 2026-12-14 with view=filtered, view=Filtered and no view (at the port: ThroughputView.Named then IThroughputViewQuery over a mocked ITeamMetricsService)
```

```text
Any letter case of filtered calls the mode overload with ApplyFilter for all three; no view or another view calls the no-mode overload (the leaf unit's own setting) for throughput and process behaviour and the mode overload with SkipFilter for the predictability score
```

```text
Make the comparison case-sensitive, route unfiltered predictability to the no-mode overload, or route unfiltered throughput to SkipFilter: a row fails
```

##### Promises

P1

P3

P7

#### Prefactoring

```text
L2 extract: move the three private view methods to the port in their own commit before the edit; follow-up change: C1 reuses the port for the leaf level
```

```text
Throughput, process behaviour and predictability answers for every view value
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsControllerTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:25

Reuse

```text
Computes and caches the answers; the port only chooses the overload
```

ThroughputFilterMode

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Metrics\/ThroughputFilterMode\.cs\:3

Reuse

```text
The service's own mode; ThroughputView does not replace it, it picks it
```

IThroughputViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IThroughputViewQuery\.cs\:1

CreateNew

```text
Target of the slice: Create of IThroughputViewQuery, the owner of this part of the move
```

ThroughputViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs\:1

CreateNew

```text
Target of the slice: Create of ThroughputViewQuery, the owner of this part of the move
```

ThroughputView

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ThroughputView\.cs\:1

CreateNew

```text
Target of the slice: Create of ThroughputView, the owner of this part of the move
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Extend

```text
Target of the slice: Extend of FlowMetricsModule, the owner of this part of the move
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of TeamMetricsController; the private throughput view methods are deleted and the port is called
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:86

Changed

```text
Three private view methods removed
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
View cases move to the port test
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:49

UnchangedCompatible

```text
No view parameter on the upper unit routes
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IThroughputViewQuery\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ThroughputView\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Changed

```text
Target file Extend for the slice; no other caller of the new code exists yet
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes; the view query parameter and its values are unchanged
```

contract_tests

```text
One deployable; the oracle and the one HTTP test cover it
```

##### Boundaries

None.

##### Observations

```text
Which overload answers
```

Throughput\, ProcessBehaviourChart\, ForecastPredictabilityScore

```text
Cached versus freshly computed
```

##### Equality

view observation

```text
Two views are equal when both are Filtered or both Unfiltered
```

##### Constructors

ThroughputView\.Named

ThroughputView Named\(string\? view\)

##### Laws

###### L1

```text
ThroughputView.Named(v) is Filtered exactly when v equals filtered ignoring letter case; for every other string or none it is Unfiltered
```

Invariant

Domain

ThroughputView

###### Treatment

Broad

###### Generator

```text
random strings of 0 to 12 characters, null, case variants of filtered, strings that only contain filtered
```

12 characters

fixed seed printed on failure

###### Must include

```text
FILTERED
```

```text
filtered 
```

```text
null
```

1

```text
framework string shrinking
```

```text
an ordinal ignore-case comparison written in the test
```

```text
A culture-sensitive or trimmed comparison
```

###### Evidence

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

###### T1

```text
TeamMetricsController no longer decides the throughput filter mode: it depends on IThroughputViewQuery and names no ThroughputFilterMode
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

##### Contract tests

None.

### S8

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IOverTimeHistory\.cs

Create

```text
Port for the three over-time series with their checks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeHistory\.cs

Create

```text
Composes the three existing series ports and IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeAnswer\.cs

Create

```text
Closed result: Refused, NoSuchUnit, Series (variants in one file)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeRefusal\.cs

Create

```text
Closed refusal reasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Register the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Call the port, map the answer; delete IsInvertedWindow, AsRecordedDay and the three series dependencies
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Same
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OverTimeRefusalResponse\.cs

Create

```text
One mapping from refusal to the unchanged 400 message, shared by both controllers and C1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeHistoryTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OverTimeHistoryTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OverTimeRefusalResponseTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

None.

None.

#### Public oracle

```text
Ask percentiles, process behaviour and within-SLE over time of a leaf unit and an upper unit with an inverted window, an unsupported process behaviour type, a horizon of 45, a lone start date, and a valid window (at the port: IOverTimeHistory methods)
```

```text
Each bad request is Refused with its reason, which the controller maps to the same 400 message as before; a lone bound is an open window; a valid window returns the stored days; a refusal on a missing unit is still a refusal
```

```text
Check unit existence before the window, or compare dates with time of day: a row fails
```

##### Promises

P1

P4

P7

#### Prefactoring

```text
L2 extract: move the identical window and kind checks and the series calls into IOverTimeHistory, Team then Portfolio as separate commits; follow-up change: C1 serves every level from the same port
```

```text
Same 400 messages, same order of refusals, same series
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IPercentilesOverTimeSeriesQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSeriesQuery\.cs\:5

Reuse

```text
Owns the stored series; unchanged, called by the new port
```

IProcessBehaviorSeriesQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSeriesQuery\.cs\:5

Reuse

```text
Same
```

IWithinSleOverTimeSeriesQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleOverTimeSeriesQuery\.cs\:6

Reuse

```text
Same
```

Horizons

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleSnapshotWriter\.cs\:14

Reuse

```text
The kept horizons stay owned by the writer
```

OverTimeRefusalResponse

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OverTimeRefusalResponse\.cs\:1

CreateNew

```text
Target of the slice: Create of OverTimeRefusalResponse, the owner of this part of the move
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of PortfolioMetricsController, the owner of this part of the move
```

IOverTimeHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IOverTimeHistory\.cs\:1

CreateNew

```text
Target of the slice: Create of IOverTimeHistory, the owner of this part of the move
```

OverTimeAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeAnswer\.cs\:1

CreateNew

```text
Target of the slice: Create of OverTimeAnswer, the owner of this part of the move
```

OverTimeHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeHistory\.cs\:1

CreateNew

```text
Target of the slice: Create of OverTimeHistory, the owner of this part of the move
```

OverTimeRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeRefusal\.cs\:1

CreateNew

```text
Target of the slice: Create of OverTimeRefusal, the owner of this part of the move
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Extend

```text
Target of the slice: Extend of FlowMetricsModule, the owner of this part of the move
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of TeamMetricsController; the private window check is deleted and the port is called
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:595

Changed

```text
Three actions call the port
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:601

Changed

```text
Three actions call the port
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/GapAskingSeriesQueryTest\.cs\:1

UnchangedCompatible

```text
The three series ports do not change
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Window, horizon and kind cases move to the port test
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OverTimeRefusalResponse\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IOverTimeHistory\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeAnswer\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeHistory\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeRefusal\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Changed

```text
Target file Extend for the slice; no other caller of the new code exists yet
```

##### Agreement

None.

##### Not applicable

agreement

```text
400 messages and parameters unchanged; no shared contract changes
```

##### Boundaries

```text
IOverTimeHistory called by the metrics controllers
```

###### Driven ports

```text
IPercentilesOverTimeSeriesQuery, IProcessBehaviorSeriesQuery, IWithinSleOverTimeSeriesQuery, IUnitReader
```

```text
API to FlowMetrics Application; Application to existing series ports and OrganisationSetup contracts
```

###### Failures

####### B1

```text
Window inverted, horizon not kept or metric type undefined
```

Refusal

```text
Refused(reason) mapped to the unchanged 400 message
```

##### Observations

```text
Answer of an over-time request: OverTimeAnswer<T> is Refused (carries an OverTimeRefusal), NoSuchUnit or Series; the Series variant exposes the recorded days as one public property RecordedDays of type T. Refusals: the window is refused only when both bounds are given and start is later than end; the unsupported process behaviour type is refused on the process behaviour route only; the horizon is refused on the within-SLE route only (30, 60 or 90 kept). The percentiles route has NO horizon check (a horizon sent with Work Item Age is ignored, as today) and the process behaviour route has none either
```

OverTimeAnswer\<T\>

```text
Whether the gap filler was asked inside the series port
```

```text
Controller-side mapping of a refusal: public static class OverTimeRefusalResponse in the API namespace with public static ObjectResult RefusedWith(this ControllerBase controller, OverTimeRefusal refusal) (precedent API/Helpers/MappingRefusals.cs); OverTimeRefusal is a public enum with exactly WindowIsInverted, HorizonIsNotKept, MetricTypeIsUnsupported; the HTTP 400 body is the sentence unchanged from TeamMetricsController constants (lines 28 to 31): WindowIsInverted = Start date must be before end date.; HorizonIsNotKept = Horizon must be one of 30, 60 or 90 days.; MetricTypeIsUnsupported = Unsupported process behavior metric type.
```

ObjectResult with status 400 and the sentence as body

```text
Which route the refusal came from
```

##### Equality

answer observation

```text
Equal when variant and (reason or series contents in order) are equal
```

##### Constructors

OverTimeHistory

OverTimeHistory\(IPercentilesOverTimeSeriesQuery\, IProcessBehaviorSeriesQuery\, IWithinSleOverTimeSeriesQuery\, IUnitReader\)

OverTimeRefusalResponse\.RefusedWith

ObjectResult RefusedWith\(this ControllerBase controller\, OverTimeRefusal refusal\)

OverTimeRefusal

enum OverTimeRefusal \{ WindowIsInverted\, HorizonIsNotKept\, MetricTypeIsUnsupported \}

##### Laws

###### L2

```text
A window is refused exactly when both bounds are given and the start day is later than the end day; a lone bound or no bound is accepted
```

Invariant

Application

OverTimeHistory

###### Treatment

Broad

###### Generator

```text
pairs of nullable dates within 2020 to 2030 including equal days and same day with different times
```

200 cases

fixed seed printed on failure

###### Must include

```text
start null
```

```text
end null
```

```text
same day different time
```

1

```text
framework date shrinking
```

```text
date comparison on DateOnly written in the test
```

```text
Compare with time of day
```

###### Evidence

None.

###### L3

```text
Refusal precedes unit lookup: for any refused request against any unit the answer is Refused, never NoSuchUnit and no series port is called
```

Invariant

Application

OverTimeHistory

###### Treatment

Finite

###### Cases

```text
inverted window and missing unit
```

```text
unsupported type and missing unit
```

```text
horizon 45 and missing unit
```

```text
Three finite combinations cover the closed set of refusals
```

###### Evidence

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

###### T2

```text
Neither metrics controller depends on the three over-time series ports; only OverTimeHistory does
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest
```

##### Contract tests

###### T3

```text
The 400 message text is unchanged for each refusal
```

HTTP 400 body for over\-time refusals

OverTimeRefusalResponse

frontend and clients reading the message

```text
Body equals Start date must be before end date., Horizon must be one of 30, 60 or 90 days., or Unsupported process behavior metric type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OverTimeRefusalResponseTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OverTimeRefusalResponseTest
```

### S9

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedHistoryQuery\.cs

Create

```text
Port for blocked items at a date, in-progress as of a day, and the count history
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedHistoryQuery\.cs

Create

```text
Dispatches by kind of unit and carries the one reconciliation warning
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs

Create

```text
Work item keyspace strategy
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs

Create

```text
Feature keyspace strategy
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedItemReading\.cs

Create

```text
Reading: item, blocked flag, blocked-since
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountPoint\.cs

Create

```text
Reading: day and count
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Register the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Call the port, map readings to DTOs; delete reconcile helper and four repository and snapshot dependencies
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Same
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~BlockedHistoryQueryTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

None.

None.

#### Public oracle

```text
For a leaf unit and an upper unit with blocked spells and a captured blocked count of 3 for 2026-12-10 against 2 rebuilt, ask blocked items at 2026-12-10, at today, in-progress as of a past day, and the blocked count history (at the port: IBlockedHistoryQuery)
```

```text
Same items, blocked flags and blocked-since values as before; the rebuilt list for 2026-12-10 is still served; exactly one warning is logged for the disagreement and none when counts agree or no snapshot exists
```

```text
Return the snapshot count instead of the rebuilt list, log twice, or read an upper unit through the work item keyspace: a row fails
```

##### Promises

P1

P5

P7

#### Prefactoring

```text
L3 move method: relocate the reconciliation helper and the historic blocked reads into the strategies in their own commits, Team then Portfolio, before editing the controllers; follow-up change: S10 composes InProgressAsOf for the upper unit Feature list
```

```text
Items, flags, blocked-since dates and the single warning
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

BlockedCountSeriesBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilder\.cs\:6

Reuse

```text
Already builds the daily series; CountHistory calls it
```

IBlockedItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBlockedItemService\.cs\:1

Reuse

```text
Owns the live blocked rule; the strategies call it
```

IFeatureBlockedTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureBlockedTransitionRepository\.cs\:1

Reuse

```text
Named reads for the Feature keyspace
```

IWorkItemBlockedTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs\:1

Reuse

```text
Named reads for the work item keyspace
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of PortfolioMetricsController, the owner of this part of the move
```

BlockedCountPoint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountPoint\.cs\:1

CreateNew

```text
Target of the slice: Create of BlockedCountPoint, the owner of this part of the move
```

BlockedHistoryQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedHistoryQuery\.cs\:1

CreateNew

```text
Target of the slice: Create of BlockedHistoryQuery, the owner of this part of the move
```

BlockedItemReading

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedItemReading\.cs\:1

CreateNew

```text
Target of the slice: Create of BlockedItemReading, the owner of this part of the move
```

IBlockedHistoryQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedHistoryQuery\.cs\:1

CreateNew

```text
Target of the slice: Create of IBlockedHistoryQuery, the owner of this part of the move
```

LeafUnitBlockedHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs\:1

CreateNew

```text
Target of the slice: Create of LeafUnitBlockedHistory, the owner of this part of the move
```

UpperUnitBlockedHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs\:1

CreateNew

```text
Target of the slice: Create of UpperUnitBlockedHistory, the owner of this part of the move
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Extend

```text
Target of the slice: Extend of FlowMetricsModule, the owner of this part of the move
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of TeamMetricsController; the private reconciliation copy is deleted and the port is called
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:161

Changed

```text
wip, blockedItemsAtDate and blockedCountHistory call the port
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:132

Changed

```text
Same for wip, blockedItemsAtDate and blockedCountHistory
```

arch\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:32

Changed

```text
Both controllers leave ApiTypesThatDependOnARepository; list 9 to 7
```

host\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:26

Migrated

```text
Blocked history host rows the slice touches move to the port or unit level; the line comes off the list when the class no longer starts a host
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Blocked history cases move to the port test
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountPoint\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedHistoryQuery\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedItemReading\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedHistoryQuery\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:1

Changed

```text
Target file Extend for the slice; no other caller of the new code exists yet
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes; the captured blocked count and transition tables are read, never written
```

contract_tests

```text
One deployable; stored tables are read by the same version that writes them in this Story
```

##### Boundaries

None.

##### Observations

```text
Blocked readings and count points of a unit
```

IReadOnlyList\<BlockedItemReading\>\, IReadOnlyList\<BlockedCountPoint\>

```text
Which repository call produced a reading
```

##### Equality

readings observation

```text
Equal when the ordered readings agree on item id, blocked flag and blocked-since
```

##### Constructors

BlockedHistoryQuery

BlockedHistoryQuery\(LeafUnitBlockedHistory\, UpperUnitBlockedHistory\, IBlockedCountSnapshotRepository\, ILogger\<BlockedHistoryQuery\>\)

##### Laws

###### L5

```text
For a past day, a unit's blocked items are those with an open spell on that day in its own keyspace; the reconciliation logs one warning exactly when a snapshot exists and its count differs from the rebuilt count
```

Invariant

Application

BlockedHistoryQuery

###### Treatment

Broad

###### Generator

```text
sets of spells with enter and leave days around the target day, with and without a snapshot, count equal or different
```

20 items\, 30 days

fixed seed printed on failure

###### Must include

```text
spell open on the day
```

```text
spell ended the day before
```

```text
no snapshot
```

1

```text
framework list shrinking
```

```text
a per-day interval check written in the test
```

```text
Half-open overlap off by one day
```

###### Evidence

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

###### T5

```text
Neither metrics controller depends on a blocked transition repository, the snapshot repository or IWorkItemRepository; RepositoryLeakRatchet list shrinks to 7 and is compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RepositoryLeakRatchetArchUnitTest|FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest|FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest
```

##### Contract tests

None.

### S10

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IFeatureForecastContext\.cs

Create

```text
Port for the forecasts, blackout days and unit names a Feature row needs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs

Create

```text
Reading record
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs

Create

```text
Replaces four copies of the gathering in the two controllers
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Register the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Call the port in featuresInProgress; drop IItemForecastReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Call the port in wip, cycleTimeData and allFeaturesForSizeChart; drop IItemForecastReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/FeatureForecastContextReaderTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~FeatureForecastContextReaderTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RecurringBlackoutEventsSeamArchUnitTest\.cs

None.

None.

#### Public oracle

```text
For an upper unit with three Features in progress with forecasts and a blackout period inside the forecast window, ask the in-progress, cycle time data and size chart Feature lists, and the leaf unit's Features in progress (at the port: IFeatureForecastContext.OfFeatures with the same Features)
```

```text
Forecasts keyed by every asked Feature id, the effective blackout periods for today through the latest forecast end, and the leaf unit names, equal to what the four copies gathered
```

```text
Start the blackout window at the wrong day or drop a Feature without a stored forecast: a row fails
```

##### Promises

P1

P6

P7

#### Prefactoring

```text
L2 extract: move the Portfolio gathering copies, then the Team one, into FeatureForecastContextReader as separate commits before the edit that deletes them; follow-up change: S12b FeatureListRows adopts the port
```

```text
Forecast dates, blocked flag, blocked-since, estimate and unit names on each row
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IItemForecastReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IItemForecastReader\.cs\:6

Reuse

```text
Owns stored forecasts; the new class calls it
```

EndFor

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs\:9

Reuse

```text
Owns the window end
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:11

Reuse

```text
Same gathering with different ForecastParts; not touched here (another controller, S12b); the port takes the parts so it can adopt it
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of TeamMetricsController, the owner of this part of the move
```

FeatureForecastContextReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs\:1

CreateNew

```text
Target of the slice: Create of FeatureForecastContextReader, the owner of this part of the move
```

FeatureForecastContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs\:1

CreateNew

```text
Target of the slice: Create of FeatureForecastContext, the owner of this part of the move
```

IFeatureForecastContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IFeatureForecastContext\.cs\:1

CreateNew

```text
Target of the slice: Create of IFeatureForecastContext, the owner of this part of the move
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:1

Extend

```text
Target of the slice: Extend of ForecastingModule, the owner of this part of the move
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Target of the slice: Extend of PortfolioMetricsController; the private forecast gathering is deleted and the port is called
```

##### Impact

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:146

Changed

```text
featuresInProgress gathers through the port
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:133

Changed

```text
wip, cycleTimeData and allFeaturesForSizeChart gather through the port
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:11

UnchangedCompatible

```text
Another controller; S12b may adopt the port
```

arch\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsDoesNotReachForecastingArchUnitTest\.cs\:1

UnchangedCompatible

```text
The port lives in Forecasting, so Flow metrics still names no Forecasting type
```

unit\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Migrated

```text
Forecast and blackout cases move to the port test
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/FeatureForecastContextReader\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/FeatureForecastContext\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IFeatureForecastContext\.cs\:1

Changed

```text
Target file Create for the slice; no other caller of the new code exists yet
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:1

Changed

```text
Target file Extend for the slice; no other caller of the new code exists yet
```

arch\-test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RecurringBlackoutEventsSeamArchUnitTest\.cs\:44

Changed

```text
Retargeted in S10 so that only ChartBlackoutDays and FeatureForecastContextReader are the readers that must depend on the union blackout service; its test is now named ForecastAndChartBlackoutReaders_DependOnTheUnionService. The constructor and DI migrations in the other supports keep every expectation
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes; FeatureDto and ItemForecast are unchanged
```

contract_tests

```text
One deployable; callers change in the same commit
```

##### Boundaries

None.

##### Observations

```text
Forecast context of Features
```

FeatureForecastContext

```text
Whether a forecast was stored or empty
```

##### Equality

context observation

```text
Equal when forecasts, blackout periods and unit names agree per Feature id
```

##### Constructors

FeatureForecastContextReader

FeatureForecastContextReader\(IItemForecastReader\, IBlackoutPeriodService\, IUnitReader\, ILighthouseClock\)

##### Laws

###### L4

```text
The context holds a forecast for every asked Feature id, and the blackout periods are the effective ones from today (UTC midnight) to FeatureForecastWindow.EndFor of the forecasts
```

Invariant

Application

FeatureForecastContextReader

###### Treatment

Broad

###### Generator

```text
0 to 30 Features with or without stored forecasts and with forecast ends from none to 400 days ahead
```

30 Features

fixed seed printed on failure

###### Must include

```text
no Features
```

```text
Feature with no stored rows
```

1

```text
framework list shrinking
```

```text
keys compared with the asked ids and the window computed in the test from the clock
```

```text
Window start at now instead of UTC midnight
```

###### Evidence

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

###### T4

```text
Neither metrics controller depends on IItemForecastReader or IBlackoutPeriodService; Flow metrics Application still depends on no Forecasting type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsControllersHoldOnlyHttpConcernsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsControllersHoldOnlyHttpConcernsArchUnitTest|FullyQualifiedName~FlowMetricsDoesNotReachForecastingArchUnitTest|FullyQualifiedName~RecurringBlackoutEventsSeamArchUnitTest
```

##### Contract tests

None.

## ADRs

None.
