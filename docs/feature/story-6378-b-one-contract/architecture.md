# Architecture brief: story\-6378\-b\-one\-contract

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
ADR-302 (docs/product/architecture/adr-302-one-metrics-service-serves-every-unit.md) and docs/feature/story-6378-s07b-metrics-composition/feature-delta.md (maintainer decisions M1 to M11, the level differences, 'Resume here: part B') are the authority. Part B moves every caller off ITeamMetricsService and IUpperUnitMetricsService and deletes both with their forwarders.
```
Governed slices: S1, S2, S3, S4

#### D2

```text
Classes after part B, each with one subject and its constructor: UnitSizeMetrics (the sizes of a unit's items: logger, UpperUnitItems, ItemSizes, IFeatureRepository, UnitMetricsCaches, clock = 6), SleRisk (logger, LeafUnitItems, ITeamForecastWindow, UnitMetricsCaches, clock = 5), WorkOnFeatures (what a leaf unit works on and has left to do: logger, LeafUnitItems, IFeatureRepository, UnitMetricsCaches, clock = 5), LeafUnitCreatedItems (logger, LeafUnitItems, UnitMetricsCaches, clock = 4), LeafUnitThroughputMetrics (throughput chart and score under a filter mode: logger, IUnitThroughput, IHowManyForecaster, UnitMetricsCaches, clock = 5), LeafUnitItems (IWorkItemRepository, its transition repository, clock, UnitMetricsCaches, logger = 5), UpperUnitItems (IFeatureRepository, its transition repository, clock, UnitMetricsCaches, logger = 5). ThroughputViewQuery takes IUnitThroughput, IUnitMetrics and ILeafUnitThroughputMetrics. All take concrete collaborators from Flow metrics unless a test double is needed.
```
Governed slices: S1, S2, S3, S4

#### D3

```text
The lists of the items themselves (in progress on a day, closed, blocked-eligible, Cycle Time data, an upper unit's states on a day) are methods of LeafUnitItems and UpperUnitItems behind ILeafUnitItems and IUpperUnitItems, typed per level. ClosedBetween, ToDoOrInProgress and StatesOn already exist there; only the two remembered lists (in progress on a day under WipSnapshot_<day>, Cycle Time data under CycleTimeData_...) move in, with their cache keys unchanged.
```
Governed slices: S1, S2, S3, S4

#### D4

```text
Contracts gets only what another context reaches, because the membership rule compares that set both ways: IUnitMetrics, IUnitThroughput, ISleRisk, ILeafUnitItems, IUpperUnitItems and ILeafUnitCreatedItems move from Application to Contracts in S3, as a pure move in a commit of its own, when the first outside context asks them. IUnitSizeMetrics, IWorkOnFeatures and ILeafUnitThroughputMetrics stay in Application: only the API, the Feature list and Flow metrics ask them.
```
Governed slices: S1, S2, S3, S4

#### D5

```text
Checker per claim. Placement, absence of types, dependency direction, who calls the calculators, what each context publishes: the existing architecture rules over the compiled code, each compared both ways. Level rules, cache lifetimes and each moved rule: native NUnit tests that call the class or the application-service port; each is a finite table. Every API answer unchanged: Scripts/examine/bin/metrics-answers-compare against d5b62805f. No new Quint, TLA+ or Agda model: part B adds no state, transition, concurrency or unbounded proof obligation; the order of the refresh reaction is untouched and stays bound by TeamMetricsFollowTheTeamRefreshTest and DomainEventHandlerOrderPinTest.
```
Governed slices: S1, S2, S3, S4

#### D6

```text
Names: nothing new is named after Team or Portfolio, and members, parameters and tests a slice rewrites use unit, leaf unit, upper unit and level. Existing controller, event, repository and helper class names, published routes, DTO fields and database names stay: renaming them is not what this Story changes.
```
Governed slices: S1, S2, S3, S4

#### D7

```text
Rejected: the leaf-only answers on one class (no single subject); keeping the two filter-mode overloads on ITeamMetricsService (the forwarder would need 8 constructor parameters); the lists in classes of their own beside the item readers (the accepted design puts them on the readers); merging the two blocked histories (two spell stores, and merging would change answers); one Reports series class for both levels (two item list types until the GraphQL move).
```
Governed slices: S1, S2, S3, S4

#### D8

```text
Rigor (maintainer decision): standard for all four slices.
```
Governed slices: S1, S2, S3, S4

### Constraints

#### K1

```text
Behaviour-free. Every route, DTO shape, answer, cache key, cache lifetime and domain-event reaction stays as on d5b62805f, the three decided changes of part A included (no Cycle Time percentiles when nothing was closed, no trend with an empty period, days in the instance's time zone).
```
Governed slices: S1, S2, S3, S4

#### K2

```text
SonarAnalyzer S107 allows 7 constructor parameters. No new suppression. TeamMetricsService loses its suppression in S1.
```
Governed slices: S1, S2, S3, S4

#### K3

```text
Overload trap: every caller of the old GetBlackoutAwareThroughputForTeam without a mode must pass ThroughputFilterMode.RespectTeamSetting to IUnitThroughput.WithoutBlackoutDays. The call without a mode applies no filter and compiles for a leaf unit.
```
Governed slices: S1, S2, S3, S4

#### K4

```text
Level differences stay with their reason: the size percentiles of a leaf unit and their comparison are never remembered, those of an upper unit are; a leaf unit counts its own share of a Feature; upper-only size questions take Portfolio or PortfolioOnItsConnection, leaf-only questions take Team, and no method refuses a level. A newly found difference is pinned and put to the maintainer, never merged away or changed here.
```
Governed slices: S1, S2, S3, S4

#### K5

```text
Contract first: the crafter commits each new class or signature with an empty answer before the oracle runs, so that RED is a failing assertion and not a compile error. A pure move or rename is a commit of its own, apart from edits. No architecture rule or list is loosened; no rule against new uses of the old contracts is written.
```
Governed slices: S1, S2, S3, S4

#### K6

```text
Architecture lists are compared both ways and written inline; an entry moves to the type that now holds the code and the old key leaves in the same commit.
```
Governed slices: S1, S2, S3, S4

#### K7

```text
Tests: new classes are named after the class that holds the rule and listed in the unit test placement rule; no web host, no container, no sleep, FakeLighthouseClock or the test clock. A mock of an old contract that a caller no longer asks is replaced, never left: a loose mock that nothing calls passes without proving anything.
```
Governed slices: S1, S2, S3, S4

#### K8

```text
Slow host tests move after the GREEN commit of their slice, in commits of their own, with their line taken off HostUsersStillToMove: S1 Slice01TeamFeatureSize and Slice02TeamFeatureSizePercentiles to UnitSizeMetricsTest, Slice01SleRiskRead to SleRiskTest; S2 Slice05ReconstructCycleTimeHistory, Slice07BandPercentiles, Slice06EveryPercentileTabSpansTheSamePeriod and Slice01PercentilesOverTime to the service port, leaving one wire contract test for the percentiles-over-time route. At most one host test per route stays where the answer's shape is not pinned elsewhere.
```
Governed slices: S1, S2, S3, S4

#### K9

```text
The S3 move deletes the six Application interface files; using lines follow in every file that names a moved interface.
```
Governed slices: S1, S2, S3, S4

#### K10

```text
S4 also updates ARCHITECTURE.md, docs/product/architecture/brief.md, c4-diagrams.md and ADR-270 where they name the deleted types, and adds to docs/metrics/flow-overview.md that a widget says 'No data available' when nothing was closed. Prose is verified by review.
```
Governed slices: S1, S2, S3, S4

#### K11

```text
The host takes the S3 Reports commit last and only after reading what Story #6970 changed in the two report series classes; while #6970 still works on them, the Story holds and waits.
```
Governed slices: S1, S2, S3, S4

#### K12

```text
Maintainer 2026-12-24: there is no metrics service per kind of unit; one serves any unit.
```
Governed slices: S1, S2, S3, S4

#### K13

```text
Maintainer 2026-12-24: all levels answer alike; a difference counts as an error until a reason for it is shown.
```
Governed slices: S1, S2, S3, S4

#### K14

```text
Maintainer 2026-12-24: Team and Portfolio are not the names any more; code and tests a slice touches are renamed to unit, leaf unit, upper unit and level, what it does not touch stays.
```
Governed slices: S1, S2, S3, S4

#### K15

```text
Maintainer 2026-12-24: a cached metric is keyed by level and id.
```
Governed slices: S1, S2, S3, S4

#### K16

```text
Maintainer 2026-12-26: the old contracts and their forwarders are deleted in this Story, whatever happens to Story 6970; if Reports still works on them when S3 gets there, the Story holds and waits.
```
Governed slices: S1, S2, S3, S4

#### K17

```text
Maintainer 2026-12-24 and 2026-12-25: no Cycle Time percentiles when nothing was closed, no trend when one of the two periods is empty, days in the instance's time zone. Part A delivered these; part B keeps them.
```
Governed slices: S1, S2, S3, S4

#### K18

```text
Maintainer 2026-12-24: rigor standard for all four slices.
```
Governed slices: S1, S2, S3, S4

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
The Flow metrics API controllers, and the contracts of Flow metrics that Forecasting, Refinement, Reports, Work Items and the Feature list call
```

#### Driven ports

```text
IWorkItemRepository, IFeatureRepository and their two transition repositories, read-only
```

```text
IHowManyForecaster, IBlackoutPeriodService, IThroughputFilter, ITeamForecastWindow, IAppSettingService, ILighthouseClock
```

```text
The process-wide cache, reached only through MetricsCache
```

```text
Callers reach Flow metrics through its interfaces; Application reaches Domain, Contracts and Models; Domain reaches Models, Contracts and the BCL; no Flow metrics type reaches Forecasting's Application.
```

#### Failures

None.

### Observations

```text
Every Flow metrics API answer, and the answers of other modules built from a Flow metric, captured from the same backup database on two revisions
```

Json

```text
Cases the backup database does not hold, which class computed an answer, and whether it was remembered or read anew
```

```text
What a class of Flow metrics answers when a test calls it directly over chosen items, clock and unit
```

Answer

```text
Which route or module asked, and the wiring of the container
```

```text
The types and dependencies found in the compiled production code
```

TypeSet

```text
Services looked up by name at run time, and what a method answers
```

### Equality

O1

```text
Two revisions are equal when every captured response and table is identical
```

O2

```text
Two implementations are equal when each metric of each unit on each level answers the same values for the same items, dates and clock, and asks again or remembers at the same moments
```

### Constructors

UnitSizeMetrics

UnitSizeMetrics\(ILogger\<UnitSizeMetrics\>\, UpperUnitItems\, ItemSizes\, IFeatureRepository\, UnitMetricsCaches\, ILighthouseClock\) \: IUnitSizeMetrics with ForSizeChart\(Unit\,DateTime\,DateTime\)\, Percentiles\(Unit\,DateTime\,DateTime\)\, PercentilesComparison\(Unit\,DateTime\,DateTime\)\, ProcessBehaviour\(Portfolio\,DateTime\,DateTime\,DateOnly\?\)\, AgainstEstimate\(PortfolioOnItsConnection\,DateTime\,DateTime\)

SleRisk

SleRisk\(ILogger\<SleRisk\>\, LeafUnitItems\, ITeamForecastWindow\, UnitMetricsCaches\, ILighthouseClock\) \: ISleRisk with Of\(Team\)

WorkOnFeatures

WorkOnFeatures\(ILogger\<WorkOnFeatures\>\, LeafUnitItems\, IFeatureRepository\, UnitMetricsCaches\, ILighthouseClock\) \: IWorkOnFeatures with InProgressReferences\(Team\,DateTime\)\, InProgress\(Team\,DateTime\)\, Comparison\(Team\,DateTime\,DateTime\)\, WithOpenWork\(Team\)\, ForecastInputCandidates\(Team\,IReadOnlyCollection\<Feature\>\)

LeafUnitCreatedItems

LeafUnitCreatedItems\(ILogger\<LeafUnitCreatedItems\>\, LeafUnitItems\, UnitMetricsCaches\, ILighthouseClock\) \: ILeafUnitCreatedItems with Of\(Team\,IEnumerable\<string\>\,DateTime\,DateTime\)

LeafUnitThroughputMetrics

LeafUnitThroughputMetrics\(ILogger\<LeafUnitThroughputMetrics\>\, IUnitThroughput\, IHowManyForecaster\, UnitMetricsCaches\, ILighthouseClock\) \: ILeafUnitThroughputMetrics with ProcessBehaviour\(Team\,DateTime\,DateTime\,ThroughputFilterMode\,DateOnly\?\)\, PredictabilityScore\(Team\,DateTime\,DateTime\,ThroughputFilterMode\)

LeafUnitItems

LeafUnitItems\(IWorkItemRepository\, IWorkItemStateTransitionRepository\, ILighthouseClock\, UnitMetricsCaches\, ILogger\<LeafUnitItems\>\) \: ILeafUnitItems with InProgressOn\(Team\,DateTime\)\, ClosedBetween\(Team\,DateTime\,DateTime\)\, ToDoOrInProgress\(Team\)\, CycleTimeData\(Team\,DateTime\,DateTime\,int\?\)

UpperUnitItems

UpperUnitItems\(IFeatureRepository\, IFeatureStateTransitionRepository\, ILighthouseClock\, UnitMetricsCaches\, ILogger\<UpperUnitItems\>\) \: IUpperUnitItems with InProgressOn\(Portfolio\,DateTime\)\, ClosedBetween\(Portfolio\,DateTime\,DateTime\)\, ToDoOrInProgress\(Portfolio\)\, StatesOn\(DateTime\,Portfolio\,IReadOnlyCollection\<Feature\>\)\, CycleTimeData\(Portfolio\,DateTime\,DateTime\,int\?\)

### Laws

#### L1

```text
For every unit, metric and date range, the class that now holds a rule answers what the old contract answered on d5b62805f and remembers it under the same key for the same lifetime.
```

Refinement

Application

Flow metrics Application

##### Treatment

Finite

###### Cases

```text
a leaf unit and an upper unit of the same number
```

```text
each metric asked twice and for a second range of dates
```

```text
a named Cycle Time and the default one
```

```text
A finite table of levels, metrics and dates; the test-writing rules prefer written-out examples
```

##### Evidence

None.

#### L2

```text
The size percentiles of an upper unit and their comparison are remembered until the unit is dropped; those of a leaf unit are read anew on every call.
```

Invariant

Application

UnitSizeMetrics

##### Treatment

Finite

###### Cases

```text
upper unit, items added, same answer until dropped
```

```text
leaf unit, items added, new answer at once
```

```text
A finite table of levels, metrics and dates; the test-writing rules prefer written-out examples
```

##### Evidence

None.

#### L3

```text
A leaf unit's blackout-aware throughput asked by Forecasting follows the unit's throughput filter setting.
```

Invariant

Application

IUnitThroughput callers

##### Treatment

Finite

###### Cases

```text
filter set and RespectTeamSetting passed
```

```text
no filter set
```

```text
A finite table of levels, metrics and dates; the test-writing rules prefer written-out examples
```

##### Evidence

None.

#### L4

```text
For every unit the percentile, Within SLE and process behaviour families that are recorded are the ones recorded before: a leaf unit five process behaviour families, an upper unit the same five and feature size.
```

Invariant

Application

PercentileFamilies\, WithinSleFamilies\, ProcessBehaviorSnapshotWriter

##### Treatment

Finite

###### Cases

```text
leaf unit
```

```text
upper unit
```

```text
a day recorded live and the same day filled in later
```

```text
A finite table of levels, metrics and dates; the test-writing rules prefer written-out examples
```

##### Evidence

None.

#### L5

```text
After S4 no type named ITeamMetricsService, IUpperUnitMetricsService, TeamMetricsService or UpperUnitMetricsService exists in the production code.
```

Invariant

Application

MetricsServicesAreComposedArchUnitTest

##### Treatment

Finite

###### Cases

```text
each of the four names
```

```text
A finite table of levels, metrics and dates; the test-writing rules prefer written-out examples
```

##### Evidence

None.

### Refuted

```text
The old forwarder for leaf units can keep every method of its contract and still drop its S107 suppression.
```

```text
Carrier: the two overloads with a filter mode need a sixth collaborator beside the seven the other methods need.
```

```text
IUnitMetrics, IUnitThroughput, LeafUnitItems, sizes, SLE risk, work on Features and created items are 7; LeafUnitThroughputMetrics is the 8th.
```

```text
The new contracts can be published in Contracts as soon as they are created.
```

```text
Law scope: a context publishes exactly what another context reaches.
```

```text
In S1 only Flow metrics and the API ask them, so the both-ways membership rule names them as listed but unreached.
```

```text
Moving a caller to IUnitThroughput.WithoutBlackoutDays(leafUnit, start, end) keeps its answer.
```

```text
Carrier: the overload without a mode applies no filter, while the old method defaulted to the unit's setting.
```

```text
A leaf unit whose filter leaves out Bugs: the forecast would count them.
```

### Claims

#### C1

```text
A size question only an upper unit answers cannot be asked for a leaf unit, and a leaf-only question cannot be asked for an upper unit
```

```text
A route or module would get a runtime refusal or another level's numbers
```

Flow metrics

```text
A loaded Team or Portfolio
```

The signatures of UnitSizeMetrics\, SleRisk\, WorkOnFeatures\, LeafUnitCreatedItems\, LeafUnitThroughputMetrics and the two item readers

Controllers\, Forecasting\, Refinement\, Reports\, Work Items\, the Feature list

```text
The calls compile only with the unit type that answers
```

```text
A caller holding a plain Unit picks by cast; UnitSizeMetrics and UnitItems still switch on the level and throw for an unknown subclass
```

#### C2

```text
One contract per question is left for the metrics every unit has
```

```text
Two contracts drift apart and the levels answer differently
```

Flow metrics

```text
Any Unit
```

FlowMetricsModule

Every caller of the old contracts

```text
The old types do not exist and the solution builds
```

```text
A new per-level contract under another name; review holds this, no rule does
```

### States

Admitted

```text
A leaf unit or an upper unit asking any question its type is admitted to
```

None.

Excluded

```text
An upper unit asked for throughput under a filter mode, SLE risk, work on Features or created items; a leaf unit asked for the size process behaviour chart or size against estimate
```

None.

Unknown

```text
Whether Story #6970 still changes the two report series classes when S3 reaches them
```

Host\; the Story waits while it does

Unknown

```text
Whether the blocked history of the two levels should differ on a past day and in the blocked-since date
```

Maintainer

### Models

None.

### Closure

```text
Part B
```

Safety

Pass

DesignedNotBuilt

```text
The level rules are in the parameter types; the absence and placement rules are existing compiled-code rules; read in the current source, not yet built
```

##### Evidence

None.

```text
Part B
```

Inhabitation

Pass

DesignedNotBuilt

```text
Every new class is built by the container from registered types with at most 6 constructor parameters, read from the current source
```

##### Evidence

None.

```text
Part B
```

PublicReachability

Pass

DesignedNotBuilt

```text
Each class has a named caller: a route, a reaction, the fill-in or another module
```

##### Evidence

None.

```text
Part B
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: every call is synchronous and bounded, and no queue, retry or reaction order changes
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption 'a moved call means the same' is false: an overload without a mode compiles
```

```text
Forecast throughput follows the filter
```

```text
None
```

```text
An unfiltered forecast
```

```text
Constraint and law; the filter tests at the port; answers comparison
```

Crafter of S3

#### Y2

Stressor

```text
Assumption 'a green test proves the caller moved' is false: a loose mock of an old contract is no longer asked
```

```text
Each caller's test observes the new collaborator
```

```text
A test that fails until its mock moves
```

```text
A test that stays green while asserting a default
```

```text
Replace the mock in the same commit; break the line once to see red
```

Crafter and reviewer of S2 and S3

#### Y3

Stressor

```text
Assumption 'the two levels read blocked items alike' is false: a leaf unit reads all its items on a past day and takes blocked-since from the item, an upper unit only open Features and takes it from the spell
```

```text
Today's answers on both levels
```

```text
The two histories stay apart
```

```text
Merging them in this Story
```

```text
Open question for the maintainer
```

Maintainer

#### Y4

Stressor

```text
Story #6970 changes the report series at the same time
```

```text
Report numbers equal the metrics tab
```

```text
S3 waits
```

```text
Leaving Reports on the old contracts
```

```text
Reports is the last commit of S3
```

Host

#### Y5

Stressor

```text
Assumption 'finished slices stay recordable' is false: S3 moves and S4 deletes files an earlier slice names
```

```text
The record of what each slice did
```

```text
The design part of the record cannot be closed again after S3
```

```text
Editing the record by hand
```

```text
New files carry CreateNew rows, which are not resolved against the tree
```

Host

#### Y6

SinglePointOfFailure

```text
UnitMetricsCaches and MetricsCache hold every remembered metric of every unit
```

```text
Keys by level and number
```

```text
A cold cache after restart, computed again
```

```text
One unit served another's numbers
```

```text
Existing cache tests
```

Flow metrics

#### Y7

Bypass

```text
A service missing from a hand-written test registration or from FlowMetricsModule
```

```text
The container builds every caller
```

```text
A failure when the service is built
```

```text
A silent fallback
```

```text
The port wiring helper and the host start-up tests
```

Crafter

#### Y8

Stressor

```text
Second walk, not used to shape the design: restart during a fill-in, two requests for one list at once, a unit with no items, a unit deleted during the fill-in
```

```text
Today's behaviour: recompute, last write wins in the cache, empty answers, the fill target is dropped
```

```text
Unchanged
```

```text
A new exception or a new write
```

```text
Walked over the design by reading; not executed
```

Flow metrics

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitSizeMetrics\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitSizeMetrics\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ISleRisk\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/SleRisk\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWorkOnFeatures\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WorkOnFeatures\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitCreatedItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitThroughputMetrics\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetrics\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUpperUnitItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsOfAnUnknownLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~UnitSizeMetricsTest|FullyQualifiedName~SleRiskTest|FullyQualifiedName~WorkOnFeaturesTest|FullyQualifiedName~LeafUnitCreatedItemsTest|FullyQualifiedName~LeafUnitThroughputMetricsTest|FullyQualifiedName~LeafUnitItemsTest|FullyQualifiedName~UpperUnitItemsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~ThroughputViewQueryTest|FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~TeamMetricsServiceTests|FullyQualifiedName~TeamMetricsServiceSnapshotTests|FullyQualifiedName~UpperUnitMetricsServiceTests|FullyQualifiedName~LevelDifferencesStayAsTheyAreTest|FullyQualifiedName~UnitItemsTest|FullyQualifiedName~UnitMetricsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItemsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

None.

None.

#### Public oracle

```text
Call UnitSizeMetrics for a leaf unit and an upper unit of the same number with their own Features, add an item and ask again; call SleRisk, WorkOnFeatures, LeafUnitCreatedItems, LeafUnitThroughputMetrics and the two item readers for the units they admit.
```

```text
Each answers the written-out values the old contract gave: the leaf unit its own share read anew, the upper unit the whole size remembered until dropped, SLE risk and the lists under the same cache keys.
```

```text
A leaf size answer that stays after an item is added, an upper one that changes before a drop, a risk computed over another window, or a filtered score that ignores the mode.
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IUnitSizeMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitSizeMetrics\.cs

CreateNew

```text
Sizes for any unit, asked by controllers, the snapshot writer and test doubles.
```

UnitSizeMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitSizeMetrics\.cs

CreateNew

```text
The size rules of both services in one class; ItemSizes picks no caller any more than this one.
```

ISleRisk

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ISleRisk\.cs

CreateNew

```text
The contract of its class; S3 moves it to Contracts.
```

SleRisk

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/SleRisk\.cs

CreateNew

```text
The SLE risk rule, today only in the leaf forwarder; SleRiskCalculator is reused.
```

IWorkOnFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWorkOnFeatures\.cs

CreateNew

```text
Asked by the controller and the Feature list.
```

WorkOnFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WorkOnFeatures\.cs

CreateNew

```text
References, Features in progress and with open work, their comparison and the forecast input candidates; InProgressFeatureResolution is reused.
```

ILeafUnitCreatedItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitCreatedItems\.cs

CreateNew

```text
The contract of its class; S3 moves it to Contracts.
```

LeafUnitCreatedItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItems\.cs

CreateNew

```text
The created-items run chart, asked by the forecast of new items.
```

ILeafUnitThroughputMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitThroughputMetrics\.cs

CreateNew

```text
Test double for ThroughputViewQueryTest and TeamMetricsControllerTest.
```

LeafUnitThroughputMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetrics\.cs

CreateNew

```text
Chart and score under a filter mode; UnitThroughput and PredictabilityForecast are reused.
```

ILeafUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitItems\.cs

CreateNew

```text
The contract of its class; S3 moves it to Contracts.
```

IUpperUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUpperUnitItems\.cs

CreateNew

```text
The contract of its class; S3 moves it to Contracts.
```

LeafUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs\:11

Extend

```text
Takes the two remembered lists of a leaf unit.
```

UpperUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs\:12

Extend

```text
Takes the two remembered lists of an upper unit; ItemSizes moves to UnitSizeMetrics.
```

ThroughputViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs\:8

Extend

```text
Asks IUnitThroughput, IUnitMetrics and the throughput metrics of the leaf unit.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers the new classes.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:13

Extend

```text
Forwards or keeps its cases until S4 deletes it.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:10

Extend

```text
Forwards or keeps its cases until S4 deletes it.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Extend

```text
Forwards or keeps its cases until S4 deletes it.
```

MetricsServicesAreComposedArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs\:15

Extend

```text
The list of callers of the calculators follows the code.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Lists the new types.
```

FlowMetricsUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Extend

```text
Lists the new test classes.
```

WorkItemRefreshShapeArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs\:17

Extend

```text
TeamMetricsService leaves the S107 list.
```

LicenseGateSingleSourceArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs\:11

Extend

```text
Adds LeafUnitThroughputMetrics, which respects the filter.
```

MetricsServiceBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs\:22

Extend

```text
Builds the new classes and the smaller forwarders.
```

MetricsServicesWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs\:29

Extend

```text
Registers the new classes for port tests.
```

CountsPerDayComeFromTheOneImplementationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs\:15

Extend

```text
Builds an item reader whose constructor changes.
```

UnitItemsOfAnUnknownLevelTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsOfAnUnknownLevelTest\.cs\:7

Extend

```text
Builds an item reader whose constructor changes.
```

ThroughputViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs\:16

Extend

```text
Its doubles become the three interfaces the query asks.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Its filtered-view doubles move off the old contract.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:17

Extend

```text
Forwards or keeps its cases until S4 deletes it.
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The moved host classes leave the list.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitSizeMetrics\.cs

Changed

```text
Sizes for any unit, asked by controllers, the snapshot writer and test doubles.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitSizeMetrics\.cs

Changed

```text
The size rules of both services in one class; ItemSizes picks no caller any more than this one.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ISleRisk\.cs

Changed

```text
The contract of its class; S3 moves it to Contracts.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/SleRisk\.cs

Changed

```text
The SLE risk rule, today only in the leaf forwarder; SleRiskCalculator is reused.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWorkOnFeatures\.cs

Changed

```text
Asked by the controller and the Feature list.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WorkOnFeatures\.cs

Changed

```text
References, Features in progress and with open work, their comparison and the forecast input candidates; InProgressFeatureResolution is reused.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitCreatedItems\.cs

Changed

```text
The contract of its class; S3 moves it to Contracts.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItems\.cs

Changed

```text
The created-items run chart, asked by the forecast of new items.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitThroughputMetrics\.cs

Changed

```text
Test double for ThroughputViewQueryTest and TeamMetricsControllerTest.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetrics\.cs

Changed

```text
Chart and score under a filter mode; UnitThroughput and PredictabilityForecast are reused.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ILeafUnitItems\.cs

Changed

```text
The contract of its class; S3 moves it to Contracts.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUpperUnitItems\.cs

Changed

```text
The contract of its class; S3 moves it to Contracts.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs\:11

Migrated

```text
Takes the two remembered lists of a leaf unit.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs\:12

Migrated

```text
Takes the two remembered lists of an upper unit; ItemSizes moves to UnitSizeMetrics.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs\:8

Migrated

```text
Asks IUnitThroughput, IUnitMetrics and the throughput metrics of the leaf unit.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Migrated

```text
Registers the new classes.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:13

Migrated

```text
Forwards or keeps its cases until S4 deletes it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:10

Migrated

```text
Forwards or keeps its cases until S4 deletes it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Migrated

```text
Forwards or keeps its cases until S4 deletes it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs\:15

Migrated

```text
The list of callers of the calculators follows the code.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Migrated

```text
Lists the new types.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Migrated

```text
Lists the new test classes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs\:17

Migrated

```text
TeamMetricsService leaves the S107 list.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs\:11

Migrated

```text
Adds LeafUnitThroughputMetrics, which respects the filter.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs\:22

Migrated

```text
Builds the new classes and the smaller forwarders.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs\:29

Migrated

```text
Registers the new classes for port tests.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs\:15

Migrated

```text
Builds an item reader whose constructor changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsOfAnUnknownLevelTest\.cs\:7

Migrated

```text
Builds an item reader whose constructor changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs\:16

Migrated

```text
Its doubles become the three interfaces the query asks.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Migrated

```text
Its filtered-view doubles move off the old contract.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:17

Migrated

```text
Forwards or keeps its cases until S4 deletes it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Migrated

```text
The moved host classes leave the list.
```

##### Agreement

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Producer

Migrated

```text
The registration stays; the two overloads with a filter mode leave the contract.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ThroughputViewQuery\.cs

Consumer

Migrated

```text
The only caller of the removed overloads.
```

##### Not applicable

prefactoring

```text
No file S1 touches holds several types that are not variants of one sum type: the two forwarders, ITeamMetricsService.cs, LeafUnitItems.cs, UpperUnitItems.cs, ThroughputViewQuery.cs and FlowMetricsModule.cs each declare one top-level type (the warning set of the Features in progress is private and nested, and moves with its code); the test helpers and rule files each hold one; every other file is new.
```

contract_tests

```text
Every producer and consumer of the changed contracts is in one deployable and changes in the same commit; no wire or persisted shape changes, and the HTTP answers are compared by metrics-answers-compare.
```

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

###### T1

```text
Only the listed classes call the state-time calculators and the forecast score; only the metrics cache touches the process-wide cache; the module layout lists every type; the S107 list shrinks by one.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~MetricsServicesAreComposedArchUnitTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~FlowMetricsUnitTestPlacementTest|FullyQualifiedName~WorkItemRefreshShapeArchUnitTest|FullyQualifiedName~LicenseGateSingleSourceArchUnitTest|FullyQualifiedName~NamedCycleTimeSeamArchUnitTest|FullyQualifiedName~TimeInStateSeamArchUnitTest|FullyQualifiedName~ForecastFilterSeamArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorFamilyReader\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotWriter\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileFamilies\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleFamilies\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleInfoQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleInfoQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandlerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandlerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandlerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryReadingEdgesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WithinSleAnswersCarryTheMinimumTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileFamiliesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~PercentileFamiliesTest|FullyQualifiedName~OverTimeFillTargetTest|FullyQualifiedName~ProcessBehaviorSnapshotWriterTest|FullyQualifiedName~WithinSleAnswersCarryTheMinimumTest|FullyQualifiedName~BlockedHistoryQueryTest|FullyQualifiedName~BlockedHistoryReadingEdgesTest|FullyQualifiedName~TeamMetricsFollowTheTeamRefreshTest|FullyQualifiedName~SnapshotRecordedDayInstanceZoneTest|FullyQualifiedName~ReactionsFollowTheLevelOfTheirUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~BlackoutConfigurationChangedMetricsInvalidationHandlerTest|FullyQualifiedName~BlockedCountSnapshotRecordingHandlerTests|FullyQualifiedName~DemoBlockedHistoryBackfillHandlerTests|FullyQualifiedName~PercentilesOverTimeRecordingHandlerTests|FullyQualifiedName~ProcessBehaviorRecordingHandlerTests|FullyQualifiedName~UnitItemsRefreshedMetricsInvalidationHandlerTest|FullyQualifiedName~WithinSleRecordingHandlerTest|FullyQualifiedName~LeafUnitRefreshedMetricsUpdateHandlerTest|FullyQualifiedName~DomainEventHandlerOrderPinTest|FullyQualifiedName~AUnitKnowsItsConnectionByIdTest|FullyQualifiedName~InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest|FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

None.

None.

#### Public oracle

```text
Ask PercentileFamilies for a leaf unit and an upper unit through IUnitMetrics and read every family over one window.
```

```text
Both get the Cycle Time and Work Item Age families from the same one list; the handlers, writers and fill-in that use it record the same rows as before and drop the same units.
```

```text
A missing or doubled family, a window passed to the age reader, or a unit of one level whose metrics are not dropped or recorded.
```

##### Promises

P1

P4

#### Prefactoring

```text
IProcessBehaviorSnapshotWriter.cs holds two types: move ProcessBehaviorFamilyReader to its own file ProcessBehaviorFamilyReader.cs, so that FamiliesFor(Unit) changes one type. Every other production file S2 touches holds one type; nothing else moves.
```

```text
The record, its name and namespace
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~ProcessBehaviorSnapshotWriterTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ProcessBehaviorFamilyReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorFamilyReader\.cs

CreateNew

```text
Split out of IProcessBehaviorSnapshotWriter.cs.
```

IProcessBehaviorSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotWriter\.cs\:31

Extend

```text
One FamiliesFor(Unit) instead of one per level.
```

ProcessBehaviorSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:9

Extend

```text
One family list from IUnitMetrics, the lookback picked by level, feature size added for an upper unit from IUnitSizeMetrics.
```

PercentileFamilies

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileFamilies\.cs\:16

Extend

```text
One list: For(Unit, IUnitMetrics).
```

WithinSleFamilies

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleFamilies\.cs\:13

Extend

```text
One For(Unit, item readers, clock); each level keeps the list it reads, so the leaf list is still remembered.
```

IWithinSleInfoQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleInfoQuery\.cs\:6

Extend

```text
One GetFor(Unit).
```

WithinSleInfoQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleInfoQuery\.cs\:10

Extend

```text
Takes the two item readers and the clock.
```

OverTimeFillTarget

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:22

Extend

```text
Fetches IUnitMetrics, the item readers and the size metrics from its scope.
```

LeafUnitBlockedHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs\:10

Extend

```text
Asks the leaf item reader; stays typed, its spells and past-day rule differ.
```

UpperUnitBlockedHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs\:10

Extend

```text
Asks the upper item reader; stays typed.
```

BlackoutConfigurationChangedMetricsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs\:7

Extend

```text
Drops through IUnitMetrics on every level.
```

UnitItemsRefreshedMetricsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs\:13

Extend

```text
Drops through IUnitMetrics.
```

BlockedCountSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:13

Extend

```text
Asks the item readers.
```

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:25

Extend

```text
Asks the item readers.
```

PercentilesOverTimeRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:12

Extend

```text
One family list and one drop.
```

ProcessBehaviorRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:12

Extend

```text
One family list and one drop.
```

WithinSleRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:12

Extend

```text
One family and one drop.
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
Asks GetFor(Unit) for Within SLE.
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Asks GetFor(Unit) for Within SLE.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Lists ProcessBehaviorFamilyReader.cs.
```

BlackoutConfigurationChangedMetricsInvalidationHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandlerTest\.cs\:10

Extend

```text
Its doubles become the new contracts.
```

BlockedCountSnapshotRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:23

Extend

```text
Its doubles become the new contracts.
```

DemoBlockedHistoryBackfillHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:23

Extend

```text
Its doubles become the new contracts.
```

PercentilesOverTimeRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:24

Extend

```text
Its doubles become the new contracts.
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:25

Extend

```text
Its doubles become the new contracts.
```

UnitItemsRefreshedMetricsInvalidationHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandlerTest\.cs\:11

Extend

```text
Its doubles become the new contracts.
```

WithinSleRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandlerTest\.cs\:17

Extend

```text
Its doubles become the new contracts.
```

BlockedHistoryQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs\:23

Extend

```text
Follows the caller it builds.
```

BlockedHistoryReadingEdgesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryReadingEdgesTest\.cs\:17

Extend

```text
Follows the caller it builds.
```

OverTimeFillTargetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs\:20

Extend

```text
Follows the caller it builds.
```

ProcessBehaviorSnapshotWriterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs\:22

Extend

```text
Follows the caller it builds.
```

WithinSleAnswersCarryTheMinimumTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WithinSleAnswersCarryTheMinimumTest\.cs\:13

Extend

```text
Follows the caller it builds.
```

AUnitKnowsItsConnectionByIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:69

Extend

```text
Follows the callers it builds.
```

InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:40

Extend

```text
Follows the callers it builds.
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:62

Extend

```text
Follows the callers it builds.
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Follows the callers it builds.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Follows the callers it builds.
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Follows the callers it builds.
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
The moved host classes leave the list.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorFamilyReader\.cs

Changed

```text
Split out of IProcessBehaviorSnapshotWriter.cs.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotWriter\.cs\:31

Migrated

```text
One FamiliesFor(Unit) instead of one per level.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:9

Migrated

```text
One family list from IUnitMetrics, the lookback picked by level, feature size added for an upper unit from IUnitSizeMetrics.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileFamilies\.cs\:16

Migrated

```text
One list: For(Unit, IUnitMetrics).
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleFamilies\.cs\:13

Migrated

```text
One For(Unit, item readers, clock); each level keeps the list it reads, so the leaf list is still remembered.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleInfoQuery\.cs\:6

Migrated

```text
One GetFor(Unit).
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleInfoQuery\.cs\:10

Migrated

```text
Takes the two item readers and the clock.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:22

Migrated

```text
Fetches IUnitMetrics, the item readers and the size metrics from its scope.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs\:10

Migrated

```text
Asks the leaf item reader; stays typed, its spells and past-day rule differ.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs\:10

Migrated

```text
Asks the upper item reader; stays typed.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs\:7

Migrated

```text
Drops through IUnitMetrics on every level.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs\:13

Migrated

```text
Drops through IUnitMetrics.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:13

Migrated

```text
Asks the item readers.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:25

Migrated

```text
Asks the item readers.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:12

Migrated

```text
One family list and one drop.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:12

Migrated

```text
One family list and one drop.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:12

Migrated

```text
One family and one drop.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Migrated

```text
Asks GetFor(Unit) for Within SLE.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Migrated

```text
Asks GetFor(Unit) for Within SLE.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Migrated

```text
Lists ProcessBehaviorFamilyReader.cs.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandlerTest\.cs\:10

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:23

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:23

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:24

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:25

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandlerTest\.cs\:11

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandlerTest\.cs\:17

Migrated

```text
Its doubles become the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryQueryTest\.cs\:23

Migrated

```text
Follows the caller it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedHistoryReadingEdgesTest\.cs\:17

Migrated

```text
Follows the caller it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs\:20

Migrated

```text
Follows the caller it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs\:22

Migrated

```text
Follows the caller it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WithinSleAnswersCarryTheMinimumTest\.cs\:13

Migrated

```text
Follows the caller it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:69

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:40

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:62

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Migrated

```text
Follows the callers it builds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Migrated

```text
The moved host classes leave the list.
```

##### Agreement

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileFamilies\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleFamilies\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleInfoQuery\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics\, the item readers and the size metrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitItemsRefreshedMetricsInvalidationHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs

Consumer

Migrated

```text
Leaves the old contracts.
```

IUnitMetrics and the item readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Producer

UnchangedCompatible

```text
Registered since S1.
```

##### Not applicable

contract_tests

```text
Every producer and consumer of the changed contracts is in one deployable and changes in the same commit; no wire or persisted shape changes, and the HTTP answers are compared by metrics-answers-compare.
```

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

###### T2

```text
The module layout holds: one type per file and every type listed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~MetricsServicesAreComposedArchUnitTest|FullyQualifiedName~WorkItemRefreshShapeArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitMetrics\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitThroughput\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ISleRisk\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitCreatedItems\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/LeafUnitReportMetricSeries\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsPatternRoles\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/DrawStreamFactoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/LeafUnitReportMetricSeriesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/UpperUnitReportMetricSeriesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportMetricSeriesByOwnerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/PortfoliosFedByTeamTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshOffTheSecondPlaceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemRefreshTestBuilder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~SleYardstickResolverTest|FullyQualifiedName~ForecastServiceTest|FullyQualifiedName~ForecastServiceDependencyTest|FullyQualifiedName~ForecastThroughputTest|FullyQualifiedName~ForecastRealityCheckServiceTest|FullyQualifiedName~WriteBackTriggerServiceTest|FullyQualifiedName~BlackoutForecastShiftWriteBackTest|FullyQualifiedName~DefaultFeatureSizeTest|FullyQualifiedName~DefaultFeatureSizingTest|FullyQualifiedName~RemainingWorkRefreshTest|FullyQualifiedName~RemainingWorkRefreshOffTheSecondPlaceTest|FullyQualifiedName~PortfoliosFedByTeamTest|FullyQualifiedName~FeatureListServiceTest|FullyQualifiedName~ForecastControllerTest|FullyQualifiedName~TeamMetricsControllerTest|FullyQualifiedName~PortfolioMetricsControllerTests|FullyQualifiedName~UnitMetricsRouteHandOnTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~ActiveWorkOnAnyLevelTest|FullyQualifiedName~ItemsWithoutParentTest|FullyQualifiedName~UpperItemDatesAndProgressTest|FullyQualifiedName~UpperItemTeamsAndSizeTest|FullyQualifiedName~CsvItemsOnEveryLevelTest|FullyQualifiedName~UpperItemsReadTheirUnitsBelowTest|FullyQualifiedName~UpperUnitsWriteNothingTest|FullyQualifiedName~FeaturesListReadsTest|FullyQualifiedName~LeafUnitReportMetricSeriesTest|FullyQualifiedName~UpperUnitReportMetricSeriesTest|FullyQualifiedName~ReportMetricSeriesByOwnerTest|FullyQualifiedName~ReportsAtThePortTest|FullyQualifiedName~RefinementViewQueryTest|FullyQualifiedName~SizingLogCommandsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Ask SleYardstickResolver for a leaf unit without a Service Level Expectation, with a double of IUnitMetrics answering percentiles for the unit's throughput window.
```

```text
The yardstick is the 85th Cycle Time percentile of that window, or none when nothing finished; every other caller asks the new contract and every route answers as before.
```

```text
Another percentile or window, a yardstick from an old contract, or a changed captured answer.
```

##### Promises

P1

P2

#### Prefactoring

```text
Pure move in a commit of its own: IUnitMetrics, IUnitThroughput, ISleRisk, ILeafUnitItems, IUpperUnitItems and ILeafUnitCreatedItems from Application to Contracts, so that other contexts may ask them. One type per file stays. ContextContractsMembership.cs holds its own reason enum beside the map and is only given entries; no production file S3 touches holds several types that are not variants of one sum type.
```

```text
Names, members and registrations; only the namespace changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~UnitMetricsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IUnitMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitMetrics\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

IUnitThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitThroughput\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

ISleRisk

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ISleRisk\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

ILeafUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitItems\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

IUpperUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitItems\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

ILeafUnitCreatedItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitCreatedItems\.cs

CreateNew

```text
Moved from Application, because another context now asks it.
```

UnitMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs\:14

Extend

```text
Implements the moved IUnitMetrics.
```

UnitThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs\:9

Extend

```text
Implements the moved IUnitThroughput.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registrations name the moved interfaces.
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:24

Extend

```text
Asks IUnitThroughput; passes the unit's filter setting for the blackout-aware read.
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Extend

```text
Asks IUnitMetrics, ILeafUnitItems, ISleRisk and IWorkOnFeatures.
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Extend

```text
Asks IUnitMetrics, IUnitThroughput, IUnitSizeMetrics and IUpperUnitItems.
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:26

Extend

```text
Asks IUnitSizeMetrics.
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:17

Extend

```text
Asks ILeafUnitCreatedItems.
```

ForecastThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs\:11

Extend

```text
Asks IUnitThroughput with RespectTeamSetting.
```

ForecastRealityCheckService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:13

Extend

```text
Asks IUnitThroughput with the mode it passes today.
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:17

Extend

```text
Asks ISleRisk.
```

SleYardstickResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs\:10

Extend

```text
Asks IUnitMetrics.CycleTimePercentiles.
```

DefaultFeatureSize

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs\:10

Extend

```text
Asks IUpperUnitItems.ClosedBetween.
```

FeatureListActiveWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:23

Extend

```text
Asks IWorkOnFeatures.
```

LeafUnitReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/LeafUnitReportMetricSeries\.cs\:12

Extend

```text
Last commit: asks IUnitMetrics, IUnitThroughput and ILeafUnitItems.
```

UpperUnitReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs\:12

Extend

```text
Last commit: asks IUnitMetrics, IUnitThroughput and IUpperUnitItems.
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ContextContractsStringsTheMoveRenames

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs\:8

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ContextContractsPatternRoles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsPatternRoles\.cs\:9

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

FlowMetricsAndForecastingPublishTheirContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:15

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

WorkItemsDoesNotCommandFlowMetricsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs\:16

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

RemainingWorkRefreshSplitArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs\:18

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ReportsModuleArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs\:35

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ThroughputIsAValueOfItsOwnArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs\:46

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ForecastFilterSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:41

Extend

```text
Its published set, listed names or messages follow the new contracts.
```

ForecastControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:21

Extend

```text
Its doubles or wiring follow the callers.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Extend

```text
Its doubles or wiring follow the callers.
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Extend

```text
Its doubles or wiring follow the callers.
```

UnitMetricsRouteHandOnTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs\:20

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:33

Extend

```text
Its doubles or wiring follow the callers.
```

SharedClockBaselineFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:34

Extend

```text
Its doubles or wiring follow the callers.
```

RealityCheckQueryCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:43

Extend

```text
Its doubles or wiring follow the callers.
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastFilterTeamForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:21

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastFilterBacktestIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:23

Extend

```text
Its doubles or wiring follow the callers.
```

StartForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:37

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastWhileItUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:38

Extend

```text
Its doubles or wiring follow the callers.
```

SkipUnchangedForecastsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:47

Extend

```text
Its doubles or wiring follow the callers.
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:29

Extend

```text
Its doubles or wiring follow the callers.
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:44

Extend

```text
Its doubles or wiring follow the callers.
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:83

Extend

```text
Its doubles or wiring follow the callers.
```

CsvItemsOnEveryLevelTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs\:72

Extend

```text
Its doubles or wiring follow the callers.
```

UpperItemsReadTheirUnitsBelowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs\:57

Extend

```text
Its doubles or wiring follow the callers.
```

ActiveWorkOnAnyLevelTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs\:55

Extend

```text
Its doubles or wiring follow the callers.
```

ItemsWithoutParentTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs\:45

Extend

```text
Its doubles or wiring follow the callers.
```

UpperItemDatesAndProgressTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs\:46

Extend

```text
Its doubles or wiring follow the callers.
```

UpperItemTeamsAndSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs\:45

Extend

```text
Its doubles or wiring follow the callers.
```

FeaturesListReadsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs\:52

Extend

```text
Its doubles or wiring follow the callers.
```

UpperUnitsWriteNothingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs\:34

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Extend

```text
Its doubles or wiring follow the callers.
```

DrawStreamFactoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/DrawStreamFactoryTest\.cs\:21

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:31

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastFilterFeatureForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:23

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastRealityCheckServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:19

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastRoundReadsTheTeamsOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs\:21

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:56

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:31

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:30

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastServiceSchedulerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:22

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:30

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:21

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastThroughputTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs\:17

Extend

```text
Its doubles or wiring follow the callers.
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:22

Extend

```text
Its doubles or wiring follow the callers.
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:25

Extend

```text
Its doubles or wiring follow the callers.
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:22

Extend

```text
Its doubles or wiring follow the callers.
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:19

Extend

```text
Its doubles or wiring follow the callers.
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:31

Extend

```text
Its doubles or wiring follow the callers.
```

RefinementViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:25

Extend

```text
Its doubles or wiring follow the callers.
```

SizingLogCommandsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs\:15

Extend

```text
Its doubles or wiring follow the callers.
```

LeafUnitReportMetricSeriesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/LeafUnitReportMetricSeriesTest\.cs\:14

Extend

```text
Its doubles or wiring follow the callers.
```

UpperUnitReportMetricSeriesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/UpperUnitReportMetricSeriesTest\.cs\:14

Extend

```text
Its doubles or wiring follow the callers.
```

ReportMetricSeriesByOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportMetricSeriesByOwnerTest\.cs\:13

Extend

```text
Its doubles or wiring follow the callers.
```

DefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizeTest\.cs\:16

Extend

```text
Its doubles or wiring follow the callers.
```

PortfoliosFedByTeamTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/PortfoliosFedByTeamTest\.cs\:20

Extend

```text
Its doubles or wiring follow the callers.
```

RemainingWorkRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshTest\.cs\:28

Extend

```text
Its doubles or wiring follow the callers.
```

RemainingWorkRefreshOffTheSecondPlaceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshOffTheSecondPlaceTest\.cs\:19

Extend

```text
Its doubles or wiring follow the callers.
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:32

Extend

```text
Its doubles or wiring follow the callers.
```

WorkItemRefreshTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemRefreshTestBuilder\.cs\:31

Extend

```text
Its doubles or wiring follow the callers.
```

FeatureListServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:22

Extend

```text
Its doubles or wiring follow the callers.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitMetrics\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUnitThroughput\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ISleRisk\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitItems\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitItems\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ILeafUnitCreatedItems\.cs

Changed

```text
Moved from Application, because another context now asks it.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs\:14

Migrated

```text
Implements the moved IUnitMetrics.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs\:9

Migrated

```text
Implements the moved IUnitThroughput.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Migrated

```text
Registrations name the moved interfaces.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:24

Migrated

```text
Asks IUnitThroughput; passes the unit's filter setting for the blackout-aware read.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:29

Migrated

```text
Asks IUnitMetrics, ILeafUnitItems, ISleRisk and IWorkOnFeatures.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:28

Migrated

```text
Asks IUnitMetrics, IUnitThroughput, IUnitSizeMetrics and IUpperUnitItems.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:26

Migrated

```text
Asks IUnitSizeMetrics.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:17

Migrated

```text
Asks ILeafUnitCreatedItems.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs\:11

Migrated

```text
Asks IUnitThroughput with RespectTeamSetting.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs\:13

Migrated

```text
Asks IUnitThroughput with the mode it passes today.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:17

Migrated

```text
Asks ISleRisk.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs\:10

Migrated

```text
Asks IUnitMetrics.CycleTimePercentiles.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs\:10

Migrated

```text
Asks IUpperUnitItems.ClosedBetween.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:23

Migrated

```text
Asks IWorkOnFeatures.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/LeafUnitReportMetricSeries\.cs\:12

Migrated

```text
Last commit: asks IUnitMetrics, IUnitThroughput and ILeafUnitItems.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs\:12

Migrated

```text
Last commit: asks IUnitMetrics, IUnitThroughput and IUpperUnitItems.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs\:8

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsPatternRoles\.cs\:9

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:15

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs\:16

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs\:18

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs\:35

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs\:46

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:41

Migrated

```text
Its published set, listed names or messages follow the new contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:21

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:24

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:25

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UnitMetricsRouteHandOnTest\.cs\:20

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:33

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:34

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:43

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs\:21

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:23

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:37

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:38

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:47

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:29

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:44

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:83

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs\:72

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs\:57

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs\:55

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs\:45

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs\:46

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs\:45

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs\:52

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs\:34

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/DrawStreamFactoryTest\.cs\:21

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:31

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:23

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:19

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs\:21

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:56

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:31

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:30

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:22

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:30

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:21

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastThroughputTest\.cs\:17

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:22

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:25

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:22

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:19

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:31

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:25

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs\:15

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/LeafUnitReportMetricSeriesTest\.cs\:14

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/UpperUnitReportMetricSeriesTest\.cs\:14

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportMetricSeriesByOwnerTest\.cs\:13

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizeTest\.cs\:16

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/PortfoliosFedByTeamTest\.cs\:20

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshTest\.cs\:28

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshOffTheSecondPlaceTest\.cs\:19

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:32

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemRefreshTestBuilder\.cs\:31

Migrated

```text
Its doubles or wiring follow the callers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:22

Migrated

```text
Its doubles or wiring follow the callers.
```

##### Agreement

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Consumer

Migrated

```text
Asks IUnitThroughput; passes the unit's filter setting for the blackout-aware read.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Consumer

Migrated

```text
Asks IUnitMetrics, ILeafUnitItems, ISleRisk and IWorkOnFeatures.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Consumer

Migrated

```text
Asks IUnitMetrics, IUnitThroughput, IUnitSizeMetrics and IUpperUnitItems.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Consumer

Migrated

```text
Asks IUnitSizeMetrics.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Consumer

Migrated

```text
Asks ILeafUnitCreatedItems.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastThroughput\.cs

Consumer

Migrated

```text
Asks IUnitThroughput with RespectTeamSetting.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Consumer

Migrated

```text
Asks IUnitThroughput with the mode it passes today.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Consumer

Migrated

```text
Asks ISleRisk.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs

Consumer

Migrated

```text
Asks IUnitMetrics.CycleTimePercentiles.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs

Consumer

Migrated

```text
Asks IUpperUnitItems.ClosedBetween.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs

Consumer

Migrated

```text
Asks IWorkOnFeatures.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/LeafUnitReportMetricSeries\.cs

Consumer

Migrated

```text
Last commit: asks IUnitMetrics, IUnitThroughput and ILeafUnitItems.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs

Consumer

Migrated

```text
Last commit: asks IUnitMetrics, IUnitThroughput and IUpperUnitItems.
```

The contracts that replace ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Producer

Migrated

```text
Registers each.
```

##### Not applicable

contract_tests

```text
Every producer and consumer of the changed contracts is in one deployable and changes in the same commit; no wire or persisted shape changes, and the HTTP answers are compared by metrics-answers-compare.
```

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

###### T3

```text
Each context publishes exactly what another context reaches, compared both ways, and callers reach Flow metrics only through the listed edges.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~FlowMetricsAndForecastingPublishTheirContractsArchUnitTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~FlowMetricsInboundApplicationArchUnitTest|FullyQualifiedName~WorkItemsDoesNotCommandFlowMetricsArchUnitTest|FullyQualifiedName~RemainingWorkRefreshSplitArchUnitTest|FullyQualifiedName~ReportsModuleArchUnitTest|FullyQualifiedName~ReportsModuleBoundariesArchUnitTest|FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest|FullyQualifiedName~ForecastFilterSeamArchUnitTest|FullyQualifiedName~DependencySingleDecisionArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/ThenAndNowReportsAtThePortTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/TheThroughputOfALeafUnitFollowsItsForecastFilterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/TimeInState\/TimedUnit\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventDispatcherSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/PeriodComparisonTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemRefreshScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~MetricsServicesAreComposedArchUnitTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~FlowMetricsUnitTestPlacementTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~FlowMetricsAndForecastingPublishTheirContractsArchUnitTest|FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest|FullyQualifiedName~WorkItemsDoesNotCommandFlowMetricsArchUnitTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~LicenseGateSingleSourceArchUnitTest|FullyQualifiedName~ForecastFilterSeamArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~UnitMetricsCachesTest|FullyQualifiedName~UnitMetricsTest|FullyQualifiedName~UnitThroughputTest|FullyQualifiedName~PeriodComparisonTest|FullyQualifiedName~CountsAndChartsWithoutAMetricsServiceTest|FullyQualifiedName~LevelDifferencesStayAsTheyAreTest|FullyQualifiedName~UnitSizeMetricsTest|FullyQualifiedName~SleRiskTest|FullyQualifiedName~WorkOnFeaturesTest|FullyQualifiedName~LeafUnitCreatedItemsTest|FullyQualifiedName~LeafUnitThroughputMetricsTest|FullyQualifiedName~LeafUnitItemsTest|FullyQualifiedName~UpperUnitItemsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitThroughputTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/SleRiskTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkOnFeaturesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitCreatedItemsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitThroughputMetricsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LeafUnitItemsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitItemsTest\.cs

None.

None.

#### Public oracle

```text
Read the types of the compiled production code.
```

```text
No ITeamMetricsService, IUpperUnitMetricsService, TeamMetricsService or UpperUnitMetricsService exists; the rules their tests held pass on the classes that hold them.
```

```text
Any of the four types is still found, or a rule row of the deleted tests has no counterpart.
```

##### Promises

P1

P2

#### Prefactoring

```text
Before deleting, move each rule row of the three service tests to the test of the class that holds the rule, and let UnitMetricsCachesTest call the cache classes directly; a row that only repeats another is dropped. No production file holds several types.
```

```text
Each rule keeps a test that can fail
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~UnitMetricsTest|FullyQualifiedName~UnitMetricsCachesTest|FullyQualifiedName~TeamMetricsServiceTests|FullyQualifiedName~TeamMetricsServiceSnapshotTests|FullyQualifiedName~UpperUnitMetricsServiceTests)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:13

Replace

```text
Deleted: its last caller is gone.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:10

Replace

```text
Deleted: its last caller is gone.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Replace

```text
Deleted.
```

IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitMetricsService\.cs\:7

Replace

```text
Deleted.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Drops the two registrations.
```

PeriodComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs\:9

Extend

```text
The signature that takes two plain scores goes.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:17

Replace

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

TeamMetricsServiceSnapshotTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:17

Replace

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

UpperUnitMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs\:17

Replace

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

BlockedItemsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs\:30

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:26

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

RecurringBlackoutRulesChartOverlayIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:26

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

RecurringBlackoutRulesTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:23

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ReportsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:36

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

RunChartPayloadContractIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs\:23

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

WorkItemEstimateApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs\:21

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ThenAndNowReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/ThenAndNowReportsAtThePortTest\.cs\:29

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

CycleTimeOutliersAtTheEdgeOfTheirLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs\:28

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

CycleTimeOutliersFollowTheProcessBehaviourChartTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:32

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

CycleTimeOutliersWithoutProcessLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:30

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

AUnitKnowsItsConnectionByIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:69

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ConnectorsAreHandedAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs\:50

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:40

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

TheThroughputOfALeafUnitFollowsItsForecastFilterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/TheThroughputOfALeafUnitFollowsItsForecastFilterTest\.cs\:28

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

NamedCycleTimePopulationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs\:38

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

OneRefreshPerUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:46

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

RemoveLevelAboveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs\:36

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

TimedUnit

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/TimeInState\/TimedUnit\.cs\:42

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:62

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ContextContractsStringsTheMoveRenames

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs\:8

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

DomainEventDispatcherSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventDispatcherSeamArchUnitTest\.cs\:7

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

FlowMetricsAndForecastingPublishTheirContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:15

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

FlowMetricsUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ForecastFilterSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

LicenseGateSingleSourceArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs\:11

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ThroughputIsAValueOfItsOwnArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs\:46

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

WorkItemRefreshShapeArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs\:17

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

WorkItemsDoesNotCommandFlowMetricsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs\:16

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

WorkItemsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

OverTimeHistoryFillerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs\:25

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ClosedInRangeCharacterisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs\:29

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

CountsAndChartsWithoutAMetricsServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs\:16

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

CountsPerDayComeFromTheOneImplementationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs\:15

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

InstanceDayItemBucketingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs\:18

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

LevelDifferencesStayAsTheyAreTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs\:24

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

MetricsAsOfGroupNameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs\:16

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

NamedCycleTimeAnswerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs\:20

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ThroughputViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs\:16

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

TeamWorkItemAgeAsOfDateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs\:26

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

PeriodComparisonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/PeriodComparisonTest\.cs\:8

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

SleYardstickResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs\:13

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

DemoDataStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

WorkItemRefreshScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemRefreshScenarios\.cs\:25

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

MetricsServiceBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs\:22

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

MetricsServicesWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs\:29

Extend

```text
Stops naming a deleted type: asks the class that holds the rule.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:13

Changed

```text
Deleted: its last caller is gone.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:10

Changed

```text
Deleted: its last caller is gone.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Changed

```text
Deleted.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IUpperUnitMetricsService\.cs\:7

Changed

```text
Deleted.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Migrated

```text
Drops the two registrations.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs\:9

Migrated

```text
The signature that takes two plain scores goes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:17

Changed

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:17

Changed

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs\:17

Changed

```text
Deleted: each rule is first moved to the test of the class that holds it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs\:30

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:26

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:26

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:23

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:36

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs\:23

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs\:21

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/ThenAndNowReportsAtThePortTest\.cs\:29

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs\:28

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:32

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:30

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:69

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs\:50

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs\:40

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/TheThroughputOfALeafUnitFollowsItsForecastFilterTest\.cs\:28

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs\:38

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:46

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs\:36

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/TimeInState\/TimedUnit\.cs\:42

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:62

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsStringsTheMoveRenames\.cs\:8

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventDispatcherSeamArchUnitTest\.cs\:7

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:15

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs\:11

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs\:46

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs\:17

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs\:16

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:36

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs\:25

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs\:29

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs\:16

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsPerDayComeFromTheOneImplementationTest\.cs\:15

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs\:18

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs\:24

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs\:16

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs\:20

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ThroughputViewQueryTest\.cs\:16

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs\:26

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/PeriodComparisonTest\.cs\:8

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SleYardstickResolverTest\.cs\:13

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemRefreshScenarios\.cs\:25

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs\:22

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs\:29

Migrated

```text
Stops naming a deleted type: asks the class that holds the rule.
```

##### Agreement

ITeamMetricsService and IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Producer

Migrated

```text
Both contracts are withdrawn after the last consumer moved in S3.
```

##### Not applicable

contract_tests

```text
Every producer and consumer of the changed contracts is in one deployable and changes in the same commit; no wire or persisted shape changes, and the HTTP answers are compared by metrics-answers-compare.
```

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

###### T4

```text
Neither old contract nor forwarder exists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter '(FullyQualifiedName~MetricsServicesAreComposedArchUnitTest|FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~FlowMetricsUnitTestPlacementTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~FlowMetricsAndForecastingPublishTheirContractsArchUnitTest|FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest|FullyQualifiedName~WorkItemsDoesNotCommandFlowMetricsArchUnitTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~LicenseGateSingleSourceArchUnitTest|FullyQualifiedName~ForecastFilterSeamArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

## ADRs

None.
