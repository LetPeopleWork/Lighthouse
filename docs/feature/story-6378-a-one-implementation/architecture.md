# Architecture brief: story\-6378\-a\-one\-implementation

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
ADR-302 (docs/product/architecture/adr-302-one-metrics-service-serves-every-unit.md) and the accepted design in docs/feature/story-6378-s07b-metrics-composition/feature-delta.md are the authority. Part A keeps ITeamMetricsService and IUpperUnitMetricsService and puts them on top of one implementation; part B moves the callers and deletes them.
```

#### D2

```text
Pure rules go to the module's Domain as static calculators (StateHistory, AgeInStateCalculator, CumulativeStateTimeCalculator, NamedCycleTimeCalculator, PeriodComparison), because they need no collaborator and Domain may reach only Models, the module's Contracts and the BCL.
```

#### D3

```text
Rules that need the instance's calendar go to Application (DailyCounts, ProcessBehaviourCharts, CycleTimeSamples, EstimationCharts), because ILighthouseClock is not allowed in Domain. The service that uses them builds them from its clock; they are not injected and get no interface. EstimationCharts is in Application also because EstimateNormalizer is not in Models.
```

#### D4

```text
MetricsCache replaces the two cache members of the base class; its key names the unit by level and number through UnitId. UnitMetricsCaches is injected and gives a unit the cache with the lifetime of its level. This comes before any method takes a Unit, because the key of today is built from the compile-time type name.
```

#### D5

```text
IHowManyForecaster is injected into the metrics services and the service provider goes. The late lookup inside ForecastingAnswersToFlowMetrics stays (maintainer decision M4).
```

#### D6

```text
UnitItems answers for any unit what the charts need and picks LeafUnitItems or UpperUnitItems by level. Lists of the items themselves stay typed on those two.
```

#### D7

```text
The refresh reaction drops the cached metrics, sets the update time and saves through IUnitStore.SaveChanges, in that order; the metrics service no longer saves (maintainer decision M3).
```

#### D8

```text
IUnitMetrics and IUnitThroughput live in Application during part A and move to Contracts in part B. Reason: ContextContractsMembershipArchUnitTest compares the published set both ways with what another context really reaches, and no other context uses the two in part A.
```

#### D9

```text
Checker per claim. Quint: the order of the refresh reaction (drop, update time, save) on the existing model, module c1; the claim is a finite state sequence. The compiled IL (architecture tests over Mono.Cecil and ArchUnitNET): placement, absence of the base class, one walk over the transitions, who takes a service provider. Native unit tests: cache ownership and lifetime, the calculators, the level differences; each is a finite rule or a table. The answers comparison (Scripts/examine/bin/metrics-answers-compare): every API answer unchanged. No TLA+, because no claim needs fairness; no Agda, because no unbounded proof obligation exists. No new model is needed.
```

#### D10

```text
Names: nothing new is named after Team or Portfolio. Code and tests a slice touches are renamed to unit, leaf unit, upper unit and level; published routes, DTO fields, database names, the event TeamDataRefreshed and untouched code stay (maintainer decision M8).
```

#### D11

```text
Rigor (maintainer decision M10): S1, S4 and S5 thorough; S2 and S3 standard.
```

#### D12

```text
Rejected: one injected calculations facade (the base class under another name); an interface per calculator (one implementation each, forbidden by ADR-021 and ADR-024); one service per kind of unit that shares only the calculators; one service with the leaf-only metrics included (more than 7 parameters and methods that refuse a level); a generic UnitMetrics of an item type; merging both contracts in one step.
```

#### D13

```text
Decided by the host 2026-12-24, an engineering choice: UpperUnitItems takes ItemSizes until slice B1, and the list of members left on the base class is empty after S4, not after S3.
```

#### D14

```text
Differences L3, L10 and L11 are gone: commits 87e4ebe44 and ed0d4b561 fixed them before S1 under maintainer decision M5. Every level leaves blackout days out of the predictability score and measures time in state on the whole item, with its created date and state. The answers of S1 to S5 are compared with ed0d4b561.
```

### Constraints

#### K1

```text
Behaviour-free. Routes, DTO shapes, answers, cache lifetimes and event reactions stay the same. A cache key may change its spelling, never whose entry is whose.
```

#### K2

```text
SonarAnalyzer S107 allows 7 constructor parameters and does not count those passed to a base constructor. No new suppression. UpperUnitMetricsService has at most 7 when the base class goes in S4. TeamMetricsService keeps its existing suppression until part B.
```

#### K3

```text
Maintainer decision M5: a difference between levels is an error until a reason is shown. A difference found while merging is never merged away silently and never changed here: it is pinned by a test, added to the difference table and put to the maintainer.
```

#### K4

```text
Open, for the maintainer (L9): Cycle Time percentiles with nothing closed answer four zeros on a leaf unit and an empty list on an upper unit, so the comparison with the previous period differs too. Part A keeps each answer in one named place and pins it.
```

#### K7

```text
Ratchets: every architecture list is written inline, compared both ways and never loosened. An entry moves to the type that now holds the code and the old key leaves in the same commit.
```

#### K8

```text
Moves are commits of their own (refactor(metrics): move ...), separate from edits.
```

#### K9

```text
Domain may reach only Models, the module's Contracts and the BCL; ILighthouseClock and Services are not allowed there.
```

#### K10

```text
A compile failure is not a RED. An oracle that needs a type that does not exist yet looks it up by name, or the empty type is committed first, so the RED is the oracle's own assertion.
```

#### K11

```text
No code-fact on this machine; structural facts in this design are text matches from git grep and full reads.
```

#### K12

```text
One type per new file. Every collaborator a metrics service gains is registered in FlowMetricsModule and in the one shared test wiring, never by hand in each port test.
```

#### K13

```text
Maintainer 2026-12-24: there is no metrics service per kind of unit; one serves any unit.
```

#### K14

```text
Maintainer 2026-12-24: all levels answer alike; a difference counts as an error until a reason for it is shown.
```

#### K15

```text
Maintainer 2026-12-24: Team and Portfolio are not the names any more; code and tests a slice touches are renamed to unit, leaf unit, upper unit and level, what it does not touch stays.
```

#### K16

```text
Maintainer 2026-12-24: a cached metric is keyed by level and id.
```

#### K17

```text
Maintainer 2026-12-24: rigor thorough for S1, S4 and S5, standard for S2 and S3.
```

### Reuse

None.

### Impact

None.

### Agreement

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Producer

Migrated

```text
UpdateTeamMetrics leaves the contract in S4; from S5 on the shared metrics are forwarded.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

Consumer

Migrated

```text
The only production caller of UpdateTeamMetrics; it stores the update time itself from S4 on.
```

IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Producer

Migrated

```text
Same members; from S5 on the shared metrics are forwarded.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SleYardstickResolver\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/LeafUnitReportMetricSeries\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitBlockedHistory\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

IUpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/UpperUnitReportMetricSeries\.cs

Consumer

UnchangedCompatible

```text
Uses members that stay; it moves to the new contract in part B.
```

### Not applicable

contract_tests

```text
Every producer and consumer of the changed contracts is in one deployable and changes in the same commit. The HTTP answers do not change and are compared by metrics-answers-compare.
```

### Boundaries

```text
ITeamMetricsService and IUpperUnitMetricsService, reached by the Flow metrics API controllers; both unchanged except that UpdateTeamMetrics leaves in S4
```

#### Driven ports

```text
IWorkItemRepository and IFeatureRepository with their two transition repositories, read-only
```

```text
IUnitStore.SaveChanges, used by the refresh reaction from S4 on
```

```text
IHowManyForecaster, IBlackoutPeriodService, IThroughputFilter, ITeamForecastWindow, IAppSettingService, ILighthouseClock
```

```text
the process-wide Cache of string and object, reached only through MetricsCache
```

```text
Application reaches Domain, Contracts and Models; Domain reaches Models, Contracts and the BCL only; no Flow metrics type reaches Forecasting's Application.
```

#### Failures

##### B1

```text
The save of the update time fails in the refresh reaction
```

Retry

```text
O3
```

### Observations

```text
Every Flow metrics API answer for a unit, captured on two revisions from the same backup database
```

HTTP response body and snapshot rows

```text
Which class computed the answer, and cases the backup database does not hold
```

```text
What the cache hands back for a unit, a metric name and a moment
```

stored metric or a fresh calculation

```text
How the key is spelled
```

```text
The stored update time of a leaf unit, the refresh result and the throughput read after a refresh
```

stored row\, refresh outcome\, throughput

```text
Which class saved
```

```text
The types of the Flow metrics module, their members, constructors and calls in the compiled assembly
```

list of names

```text
Whether a rule computes the right number
```

### Equality

API answers

```text
Two revisions are equal when metrics-answers-compare prints identical: every captured response body and every snapshot table matches for the same database and day.
```

cache ownership

```text
Two cache entries have the same owner exactly when their UnitId values are equal: same level and same number. The class of the unit object does not matter.
```

### Constructors

MetricsCache

MetricsCache\(Cache\<string\, object\> cache\, TimeSpan lifetime\)

UnitMetricsCaches

UnitMetricsCaches\(Cache\<string\, object\> cache\, IAppSettingService settings\)

LeafUnitItems

LeafUnitItems\(IWorkItemRepository items\, IWorkItemStateTransitionRepository transitions\, ILighthouseClock clock\)

UpperUnitItems

UpperUnitItems\(IFeatureRepository features\, IFeatureStateTransitionRepository transitions\, ILighthouseClock clock\, ItemSizes sizes\)

UnitItems

UnitItems\(LeafUnitItems leafUnits\, UpperUnitItems upperUnits\)

UnitThroughput

UnitThroughput\(UnitItems items\, UnitMetricsCaches caches\, IBlackoutPeriodService blackouts\, IThroughputFilter filter\, ILighthouseClock clock\)

UnitMetrics

UnitMetrics\(ILogger\<UnitMetrics\> logger\, UnitItems items\, UnitMetricsCaches caches\, UnitThroughput throughput\, IHowManyForecaster forecaster\, ILighthouseClock clock\, outlier definition\)

### Laws

None.

### Refuted

```text
A cache key built from the type the caller passes names one owner.
```

```text
MetricsCacheKey uses the compile-time type name, so a parameter of type Unit gives the same key for every level.
```

```text
Leaf unit 3 and upper unit 3, both passed as Unit, both give Unit_3_; the second reader is served the first one's numbers. Installations upgraded from before Epic 6455 can hold such a pair.
```

```text
With UnitThroughput extracted, UpperUnitMetricsService has at most 7 constructor parameters in S4.
```

```text
Without a base class the analyzer counts every parameter: logger, UpperUnitItems, UnitMetricsCaches, UnitThroughput, IHowManyForecaster, clock, ItemSizes and the outlier definition.
```

```text
That is 8. UpperUnitItems therefore takes ItemSizes and answers the sizes of its Features until part B gives them to UnitSizeMetrics.
```

```text
The list of members left on the base class is empty after S3.
```

```text
Parameters passed to a base constructor are not counted by S107, so an empty base would make the upper service count more than 7 before S4 regroups them.
```

```text
The caches, the clock and the predictability score with its forecaster stay on the base until S4 deletes it; the list after S3 names exactly those.
```

### Claims

#### C1

```text
No unit is served another unit's cached metric.
```

```text
A user would read another unit's numbers.
```

MetricsCacheKey

```text
Any stored Unit and a metric name
```

MetricsCacheKey\.For\(UnitId\, string\)

MetricsCache\, reached through UnitMetricsCaches

```text
The metric answers of a leaf unit and an upper unit with the same number
```

```text
Code that takes the process-wide cache itself; the rule that only MetricsCache touches it closes this inside the module
```

#### C2

```text
Each metric is computed by one implementation for a unit on any level.
```

```text
A change is made on one level and forgotten on the other.
```

UnitMetrics

```text
Any stored Unit
```

UnitMetrics registered by FlowMetricsModule

TeamMetricsService and UpperUnitMetricsService as forwarders

```text
The Flow metrics API answers on both kinds of unit
```

```text
A rule written again in a forwarder; the reviewer and the level tests look for it
```

### States

Admitted

```text
A leaf unit and an upper unit with the same number exist together
```

MetricsCacheKey

Admitted

```text
The metrics save fails after a refresh: the refresh stays successful and the unit stays due
```

the refresh reaction and DomainEventDispatcher

Excluded

```text
A cached metric whose owner is known only by a type name
```

MetricsCacheKey takes a UnitId

Excluded

```text
A metrics service that looks up a collaborator through the service provider
```

architecture rule of S1

Unknown

```text
Whether difference L9 is an error
```

the maintainer

### Models

Quint

docs\/feature\/story\-6360\-s03b\-c\-edge\-and\-rules\/models\/team\_refresh\_reactions\.qnt

##### Properties

ReadersNeverSeeStaleMetrics

Invariant

```text
No reaction after the metrics step reads metrics cached before the refresh.
```

ReadersNeverSeeStaleMetrics

docs\/feature\/story\-6360\-s03b\-c\-edge\-and\-rules\/models\/team\_refresh\_reactions\.qnt

SuccessfulSaveIsKept

Invariant

```text
When the metrics save succeeds, the pass ends with the metrics saved.
```

SuccessfulSaveIsKept

docs\/feature\/story\-6360\-s03b\-c\-edge\-and\-rules\/models\/team\_refresh\_reactions\.qnt

MetricsFailureLeavesRefreshOkAndSaveUndone

Invariant

```text
When the metrics save fails, the refresh ends well and nothing was saved.
```

MetricsFailureLeavesRefreshOkAndSaveUndone

docs\/feature\/story\-6360\-s03b\-c\-edge\-and\-rules\/models\/team\_refresh\_reactions\.qnt

##### Atoms

State

metrics dropped from the cache

invalidated

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

None.

State

update time stored

metricsSaved

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

None.

Action

next reaction runs

dispatchNext

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

None.

Constant

the metrics save fails

metricsFails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitStore\.cs

None.

##### Assumptions

```text
The dispatcher runs the reactions one after the other and logs a failing one without stopping the refresh, as DomainEventDispatcher does today.
```

```text
The metrics step is one step of the model; drop, update time and save inside it are ordered by the code and bound by TeamMetricsFollowTheTeamRefreshTest.
```

##### Mutants

###### N1

```text
c1Swapped: another reaction runs before the metrics step
```

###### Kills

ReadersNeverSeeStaleMetrics

###### N2

```text
c1Dropped: the metrics step does not run
```

###### Kills

SuccessfulSaveIsKept

###### N3

```text
c1Rethrow: the metrics failure ends the refresh
```

###### Kills

MetricsFailureLeavesRefreshOkAndSaveUndone

### Closure

```text
No unit is served another unit's metrics
```

Safety

Pass

DesignedNotBuilt

```text
The key is built from UnitId, which holds level and number, so the two owners cannot share a key. Checked by the oracle of S1.
```

##### Evidence

None.

```text
Every metric can be computed for a stored unit on any level
```

Inhabitation

Pass

DesignedNotBuilt

```text
FlowMetricsModule registers each collaborator with an existing implementation; both repositories, the settings, the clock and the forecaster are registered today.
```

##### Evidence

None.

```text
One implementation answers the public API
```

PublicReachability

Pass

DesignedNotBuilt

```text
Controller to old contract to forwarder to UnitMetrics; the controllers and both contracts exist and stay in part A.
```

##### Evidence

None.

```text
The refresh pass ends
```

Liveness

Pass

Indeterminate

```text
Not a claim of this change: a refresh is a finite sequence of awaited calls with no retry or waiting, and scheduling is not touched.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Negated assumption: the backup database holds every case the levels differ in
```

```text
Every answer unchanged
```

```text
None
```

```text
A rare difference merged away
```

```text
The unit tests that pin differences L1, L2, L5, L6b and L9 on both levels, written before the merge
```

acceptance designer of S5

#### Y2

Stressor

```text
Negated assumption: every test wiring registers what a metrics service needs
```

```text
The services can be built in every port test
```

```text
None
```

```text
A constructor failure in a port test that hides a real result
```

```text
20 test files register the services by hand; S1 moves them to one shared wiring
```

crafter of S1

#### Y3

Stressor

```text
Negated assumption: a cached list is a copy. S5 caches the named Cycle Time list of an upper unit, which holds Features tracked by the scope that read them
```

```text
The same answer until the next refresh
```

```text
None
```

```text
An answer that changes because a later scope edited a cached Feature
```

```text
The same already holds for the cached work in progress of upper units; the list is only read
```

crafter of S5

#### Y4

SinglePointOfFailure

```text
One cache serves every unit
```

```text
Dropping one unit leaves the others
```

```text
A miss is recomputed
```

```text
Dropping unit 1 also drops unit 11
```

```text
The key part ends with a separator after the number
```

MetricsCacheKey

#### Y5

Bypass

```text
A new caller takes one of the two old contracts during part A
```

```text
The way to one contract stays short
```

```text
The listed files
```

```text
A new file on the list
```

```text
The list of files that use the old contracts, compared both ways
```

architecture rule of S5

### Architectural tests

#### T1

```text
The members left on the base class are listed by name and the list only shrinks; S4 turns it into: the type does not exist. No type in Flow metrics Application takes IServiceProvider except OverTimeFillTarget, and only MetricsCache reads or writes the process-wide cache.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsServicesAreComposedArchUnitTest
```

#### T2

```text
The production files that use ITeamMetricsService or IUpperUnitMetricsService are listed and compared both ways, so a new use fails.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OldMetricsContractsAreNotSpreadArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OldMetricsContractsAreNotSpreadArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCache\.cs

Create

```text
Holds the read, store and drop of one lifetime. The process-wide cache knows neither owners nor lifetimes per level.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetricsCaches\.cs

Create

```text
Picks the lifetime by level from the two refresh settings; no existing type does this.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Extend

```text
The key is built from UnitId instead of a type parameter; it stays the one place that spells a key.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

```text
Takes the caches, the forecaster and the clock instead of an interval and the service provider; the cache members go. The constructor parameters stay on the base so S107 does not count them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers UnitMetricsCaches.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Create

```text
The one builder for the 17 construction sites in 12 test files; none exists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Create

```text
The one registration of the metrics services and their collaborators for port tests; 20 files repeat it by hand today.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Create

```text
The new ratchet: members left on the base class, no service provider in Application, one user of the process-wide cache. Later slices shrink it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsCacheKeyTest\.cs

Extend

```text
Restated on UnitId.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs

Extend

```text
Its test subclass passes the new base constructor arguments.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs

Extend

```text
Its test subclass passes the new base constructor arguments.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
The module's list of implementations gains the new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsCachesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitMetricsCachesTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsServicesAreComposedArchUnitTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsCacheKeyTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Take a leaf unit and an upper unit with the same number, both held as Unit. Ask UnitMetricsCaches for the cache of each, store a metric of the same name for each, read both back before and after the lifetime of each level, and drop one unit.
```

```text
Each unit gets its own value back. Each value expires after the refresh interval set for its own level. Dropping one unit leaves the other unit and a unit whose number starts with the same digit.
```

```text
A key built from the compile-time type hands the leaf unit's value to the upper unit; one lifetime for both levels keeps an entry too long; a prefix without a separator drops unit 11 with unit 1.
```

##### Promises

P1

P2

#### Prefactoring

```text
Preparatory commit, tests only (L4, one owner for construction): the 17 construction sites in 12 files go through MetricsServiceBuilder, and the 20 hand-written registrations through MetricsServicesWiring. It makes the constructor change of this slice one edit. Per production file: BaseMetricsService.cs holds the class and three nested records, TeamMetricsService.cs one private nested class; no split now, because S2 to S4 empty the base class and a split would move the same code twice. UpperUnitMetricsService.cs, MetricsCacheKey.cs and FlowMetricsModule.cs hold one type each.
```

```text
Every existing metrics service test passes with the same assertions.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsServiceTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperUnitMetricsServiceTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

MetricsCache

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCache\.cs

CreateNew

```text
Holds the read, store and drop of one lifetime. The process-wide cache knows neither owners nor lifetimes per level.
```

UnitMetricsCaches

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetricsCaches\.cs

CreateNew

```text
Picks the lifetime by level from the two refresh settings; no existing type does this.
```

MetricsCacheKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs\:12

Extend

```text
The key is built from UnitId instead of a type parameter; it stays the one place that spells a key.
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Extend

```text
Takes the caches, the forecaster and the clock instead of an interval and the service provider; the cache members go. The constructor parameters stay on the base so S107 does not count them.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:15

Extend

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers UnitMetricsCaches.
```

MetricsServiceBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

CreateNew

```text
The one builder for the 17 construction sites in 12 test files; none exists.
```

MetricsServicesWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

CreateNew

```text
The one registration of the metrics services and their collaborators for port tests; 20 files repeat it by hand today.
```

MetricsServicesAreComposedArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

CreateNew

```text
The new ratchet: members left on the base class, no service provider in Application, one user of the process-wide cache. Later slices shrink it.
```

MetricsCacheKeyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsCacheKeyTest\.cs\:22

Extend

```text
Restated on UnitId.
```

BaseMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs\:9

Extend

```text
Its test subclass passes the new base constructor arguments.
```

BaseMetricsServiceNamedCycleTimeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs\:8

Extend

```text
Its test subclass passes the new base constructor arguments.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
The module's list of implementations gains the new types.
```

RealityCheckQueryCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs\:46

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:52

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

InstantsUnaffectedByZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:35

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

ClosedInRangeCharacterisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs\:33

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

InstanceDayItemBucketingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs\:21

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

MetricsAsOfGroupNameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs\:21

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

NamedCycleTimeAnswerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs\:24

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

TeamMetricsServiceSnapshotTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:21

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:20

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

UpperUnitMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs\:21

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

TeamWorkItemAgeAsOfDateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs\:30

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

ForecastFilterFeatureForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:25

Extend

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

RealityCheckAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:42

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

RefinementAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:48

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:46

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

CycleTimeOutliersAtTheEdgeOfTheirLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs\:30

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

CycleTimeOutliersFollowTheProcessBehaviourChartTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:34

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

CycleTimeOutliersWithoutProcessLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:32

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

FeatureWipIsANumberTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs\:30

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

SeededForecastsStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs\:46

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

NamedCycleTimePopulationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs\:41

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

OneHolderPerItemTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs\:71

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:56

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:84

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:63

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:66

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

WithinSleDailyRecordAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs\:45

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

WithinSleInfoAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs\:39

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

WithinSleInfoVerdictsAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs\:38

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

WithinSleTrendFlatAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs\:38

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:58

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:65

Extend

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCache\.cs

Changed

```text
Holds the read, store and drop of one lifetime. The process-wide cache knows neither owners nor lifetimes per level.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetricsCaches\.cs

Changed

```text
Picks the lifetime by level from the two refresh settings; no existing type does this.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Changed

```text
The key is built from UnitId instead of a type parameter; it stays the one place that spells a key.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Changed

```text
Takes the caches, the forecaster and the clock instead of an interval and the service provider; the cache members go. The constructor parameters stay on the base so S107 does not count them.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Changed

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Changed

```text
Passes the injected caches and forecaster on; settings service and service provider leave the constructor.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Registers UnitMetricsCaches.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Changed

```text
The one builder for the 17 construction sites in 12 test files; none exists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Changed

```text
The one registration of the metrics services and their collaborators for port tests; 20 files repeat it by hand today.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Changed

```text
The new ratchet: members left on the base class, no service provider in Application, one user of the process-wide cache. Later slices shrink it.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsCacheKeyTest\.cs

Changed

```text
Restated on UnitId.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs

Changed

```text
Its test subclass passes the new base constructor arguments.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs

Changed

```text
Its test subclass passes the new base constructor arguments.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
The module's list of implementations gains the new types.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ClosedInRangeCharacterisationTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/InstanceDayItemBucketingTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/MetricsAsOfGroupNameTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/NamedCycleTimeAnswerTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/WorkItemAgeAsOfDateTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Changed

```text
Builds its metrics service through the shared builder; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneKindOfUnit\/OneHolderPerItemTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Changed

```text
Registers the metrics services through the shared wiring, which includes the forecaster; assertions unchanged.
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

###### L5

```text
A cached metric belongs to exactly one unit: level and number.
```

Invariant

Application

MetricsCacheKey

###### Treatment

Finite

###### Cases

```text
leaf unit 3 and upper unit 3, both passed as Unit
```

```text
unit 1 dropped, unit 11 kept
```

```text
two levels above the leaf with the same number
```

```text
The rule is a pair compared for equality; the three cases are the ways two owners can collide.
```

###### Evidence

None.

###### L6

```text
The lifetime of an entry is the refresh interval of the unit's own level.
```

Invariant

Application

UnitMetricsCaches

###### Treatment

Finite

###### Cases

```text
leaf unit: read just before and just after the leaf interval
```

```text
upper unit: read just before and just after the upper interval
```

```text
There are two settings, so two cases at their edges cover the rule.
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

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StateHistory\.cs

Create

```text
Moved from the base class: grouping by item, the ordered walk and the state on a day.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculator\.cs

Create

```text
Moved from the base class: percentiles of age at exit that never fall along the workflow.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculator\.cs

Create

```text
Moved from the base class with the flow-efficiency fold; holds the two window checks both services copy today.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculator\.cs

Create

```text
Moved from the base class: boundaries, window and days of a named Cycle Time.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

```text
The state and named Cycle Time members leave.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
Calls the calculators; its copies of the window checks go.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

```text
Calls the calculators; its copies of the window checks go.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Extend

```text
Takes over the key part for a selection of items.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculatorTest\.cs

Create

```text
The age in state tests of BaseMetricsServiceTests, moved with git mv and calling the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculatorTest\.cs

Create

```text
The cumulative and flow-efficiency tests of the two base-class test files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculatorTest\.cs

Create

```text
The named Cycle Time tests of BaseMetricsServiceNamedCycleTimeTest.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs

Extend

```text
Deleted: its tests moved to the Domain test files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs

Extend

```text
Deleted: its tests moved to the Domain test files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Extend

```text
The list of members left on the base class shrinks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs

Extend

```text
Restated on the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs

Extend

```text
Restated on the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs

Extend

```text
The age in state rule restated on the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

Extend

```text
Names a test of MetricsArchitectureTests that is renamed here.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Extend

```text
Restated: no second walk outside StateHistory.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CategoryListOwnershipGuardTest\.cs

Extend

```text
The entry moves from the base class to NamedCycleTimeCalculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Extend

```text
The entries of the two base-class test files move to the Domain tests.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
A message that names the base class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
The list of implementations gains the new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StateTimeRulesStandInTheDomainArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~StateTimeRulesStandInTheDomainArchUnitTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~AgeInStateCalculatorTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~CumulativeStateTimeCalculatorTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~NamedCycleTimeCalculatorTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled Lighthouse assembly: where the rules for age in state, time per state, flow efficiency and named Cycle Time are declared, who walks an item's state changes in order, and which of the calculators call each other.
```

```text
Each rule is declared once, on its own calculator in the module's Domain, and on no interface. Only StateHistory orders the transitions. The window checks IntersectsWindow and IsInFlightAtWindowEnd exist once. CumulativeStateTimeCalculator and AgeInStateCalculator do not depend on each other.
```

```text
A second walk over the transitions in a service, a window check left in both services, or a calculator still declared on the base class turns it red. A made-up offender in the test shows the rule can fail.
```

##### Promises

P1

P3

#### Prefactoring

```text
Preparatory commit: the private copies of IntersectsWindow and IsInFlightAtWindowEnd in both services become one, so the move that follows has one source. Per file: TeamMetricsService.cs, UpperUnitMetricsService.cs and MetricsCacheKey.cs need no split. BaseMetricsService.cs is not split, because its nested records leave with their rules and S4 deletes it.
```

```text
Cumulative state time and flow efficiency answers of both services stay the same.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperUnitMetricsServiceTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsServiceTests
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

StateHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StateHistory\.cs

CreateNew

```text
Moved from the base class: grouping by item, the ordered walk and the state on a day.
```

AgeInStateCalculator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculator\.cs

CreateNew

```text
Moved from the base class: percentiles of age at exit that never fall along the workflow.
```

CumulativeStateTimeCalculator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculator\.cs

CreateNew

```text
Moved from the base class with the flow-efficiency fold; holds the two window checks both services copy today.
```

NamedCycleTimeCalculator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculator\.cs

CreateNew

```text
Moved from the base class: boundaries, window and days of a named Cycle Time.
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Extend

```text
The state and named Cycle Time members leave.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:15

Extend

```text
Calls the calculators; its copies of the window checks go.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
Calls the calculators; its copies of the window checks go.
```

MetricsCacheKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs\:12

Extend

```text
Takes over the key part for a selection of items.
```

AgeInStateCalculatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculatorTest\.cs

CreateNew

```text
The age in state tests of BaseMetricsServiceTests, moved with git mv and calling the calculator.
```

CumulativeStateTimeCalculatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculatorTest\.cs

CreateNew

```text
The cumulative and flow-efficiency tests of the two base-class test files.
```

NamedCycleTimeCalculatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculatorTest\.cs

CreateNew

```text
The named Cycle Time tests of BaseMetricsServiceNamedCycleTimeTest.
```

BaseMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs\:9

Replace

```text
Deleted: its tests moved to the Domain test files.
```

BaseMetricsServiceNamedCycleTimeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs\:8

Replace

```text
Deleted: its tests moved to the Domain test files.
```

MetricsServicesAreComposedArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. The list of members left on the base class shrinks.
```

CumulativeStateTimeSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs\:10

Extend

```text
Restated on the calculator.
```

FlowEfficiencySeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs\:9

Extend

```text
Restated on the calculator.
```

MetricsArchitectureTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs\:9

Extend

```text
The age in state rule restated on the calculator.
```

FlowMetricsApplicationOutboundArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs\:29

Extend

```text
Names a test of MetricsArchitectureTests that is renamed here.
```

NamedCycleTimeSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs\:11

Extend

```text
Restated: no second walk outside StateHistory.
```

CategoryListOwnershipGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CategoryListOwnershipGuardTest\.cs\:12

Extend

```text
The entry moves from the base class to NamedCycleTimeCalculator.
```

FlowMetricsUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Extend

```text
The entries of the two base-class test files move to the Domain tests.
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Extend

```text
A message that names the base class.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
The list of implementations gains the new types.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StateHistory\.cs

Changed

```text
Moved from the base class: grouping by item, the ordered walk and the state on a day.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculator\.cs

Changed

```text
Moved from the base class: percentiles of age at exit that never fall along the workflow.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculator\.cs

Changed

```text
Moved from the base class with the flow-efficiency fold; holds the two window checks both services copy today.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculator\.cs

Changed

```text
Moved from the base class: boundaries, window and days of a named Cycle Time.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Changed

```text
The state and named Cycle Time members leave.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Changed

```text
Calls the calculators; its copies of the window checks go.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Changed

```text
Calls the calculators; its copies of the window checks go.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Changed

```text
Takes over the key part for a selection of items.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/AgeInStateCalculatorTest\.cs

Changed

```text
The age in state tests of BaseMetricsServiceTests, moved with git mv and calling the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/CumulativeStateTimeCalculatorTest\.cs

Changed

```text
The cumulative and flow-efficiency tests of the two base-class test files.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Domain\/NamedCycleTimeCalculatorTest\.cs

Changed

```text
The named Cycle Time tests of BaseMetricsServiceNamedCycleTimeTest.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceTests\.cs

Migrated

```text
Deleted: its tests moved to the Domain test files.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BaseMetricsServiceNamedCycleTimeTest\.cs

Migrated

```text
Deleted: its tests moved to the Domain test files.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Changed

```text
The list of members left on the base class shrinks.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs

Changed

```text
Restated on the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs

Changed

```text
Restated on the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs

Changed

```text
The age in state rule restated on the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

Changed

```text
Names a test of MetricsArchitectureTests that is renamed here.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Changed

```text
Restated: no second walk outside StateHistory.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CategoryListOwnershipGuardTest\.cs

Changed

```text
The entry moves from the base class to NamedCycleTimeCalculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Changed

```text
The entries of the two base-class test files move to the Domain tests.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Changed

```text
A message that names the base class.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
The list of implementations gains the new types.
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

###### L1

```text
Percentiles of age in state never fall along the workflow, and the rows of a state's items add up to its bar.
```

Algebraic

Domain

AgeInStateCalculator and CumulativeStateTimeCalculator

###### Treatment

Finite

###### Cases

```text
the moved monotonic case with 20 items over three states
```

```text
the moved case that sums the item rows to the bar total
```

```text
an item that enters its state after the window end adds nothing
```

```text
The laws hold today and the code moves unchanged; the existing cases move with it and are no weaker than before.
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

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/DailyCounts\.cs

Create

```text
Moved from the base class: throughput, arrivals, started, work in progress and age per day, closed in a range. Needs the instance's calendar.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs

Create

```text
Moved from the base class: the eight comparisons with the previous period. Pure.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StandardPercentiles\.cs

Create

```text
The four percentiles every Cycle Time and size answer uses. PercentileCalculator computes one percentile and stays as it is.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourCharts\.cs

Create

```text
Moved from the base class: baseline and the chart builders; reuses XmRCalculator and BaselineValidationService.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ResolvedBaseline\.cs

Create

```text
A nested record of the base class in a file of its own.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeSamples\.cs

Create

```text
Moved from the base class: the plain and named samples and the outliers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeItemSource\.cs

Create

```text
A nested record of the base class in a file of its own.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/NamedCycleTimeItem\.cs

Create

```text
A nested record of the base class in a file of its own.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/EstimationCharts\.cs

Create

```text
Moved from the base class; reuses EstimateNormalizer, which Domain may not reach.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

```text
Only the caches, the clock and the predictability score stay, until S4.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
Builds the four calendar classes from its clock and calls them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

```text
Builds the four calendar classes from its clock and calls them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Extend

```text
Takes over the key parts for a past day and for a Cycle Time measure.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkItemBase\.cs

Extend

```text
A comment names the base class; it says the reason instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Extend

```text
The list of members left shrinks to the caches, the clock and the predictability score.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs

Extend

```text
The same rule, on EstimationCharts.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkItemBaseAgeOnDayTest\.cs

Extend

```text
A comment that names the base class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
The list of implementations gains the new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/CountsAndChartsWithoutAMetricsServiceTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~CountsAndChartsWithoutAMetricsServiceTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~EstimateNormalizationSeamArchUnitTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsServicesAreComposedArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call DailyCounts, PeriodComparison, ProcessBehaviourCharts, CycleTimeSamples and EstimationCharts directly, with hand-written items around midnight of the instance's time zone, an empty previous period, and a baseline that is not valid.
```

```text
The counts stand on the instance's day. A comparison without a previous period reports no trend. An invalid baseline gives the chart with its reason. The samples and the estimation charts give the hand-written values.
```

```text
A count on the UTC day, a trend invented from an empty period, or a baseline that is silently ignored turns it red.
```

##### Promises

P1

P3

#### Prefactoring

```text
Preparatory commit, split-now for BaseMetricsService.cs: NamedCycleTimeItem goes to NamedCycleTimeItem.cs, CycleTimeItemSource to CycleTimeItemSource.cs and ResolvedBaseline to ResolvedBaseline.cs, so the samples and charts can leave the base class. InfoMetric goes with the comparisons. TeamMetricsService.cs, UpperUnitMetricsService.cs, MetricsCacheKey.cs and WorkItemBase.cs: nothing to split for this change.
```

```text
Every chart, sample and comparison answer stays the same.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsServiceTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperUnitMetricsServiceTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~NamedCycleTimeAnswerTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DailyCounts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/DailyCounts\.cs

CreateNew

```text
Moved from the base class: throughput, arrivals, started, work in progress and age per day, closed in a range. Needs the instance's calendar.
```

PeriodComparison

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs

CreateNew

```text
Moved from the base class: the eight comparisons with the previous period. Pure.
```

StandardPercentiles

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StandardPercentiles\.cs

CreateNew

```text
The four percentiles every Cycle Time and size answer uses. PercentileCalculator computes one percentile and stays as it is.
```

ProcessBehaviourCharts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourCharts\.cs

CreateNew

```text
Moved from the base class: baseline and the chart builders; reuses XmRCalculator and BaselineValidationService.
```

ResolvedBaseline

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ResolvedBaseline\.cs

CreateNew

```text
A nested record of the base class in a file of its own.
```

CycleTimeSamples

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeSamples\.cs

CreateNew

```text
Moved from the base class: the plain and named samples and the outliers.
```

CycleTimeItemSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeItemSource\.cs

CreateNew

```text
A nested record of the base class in a file of its own.
```

NamedCycleTimeItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/NamedCycleTimeItem\.cs

CreateNew

```text
A nested record of the base class in a file of its own.
```

EstimationCharts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/EstimationCharts\.cs

CreateNew

```text
Moved from the base class; reuses EstimateNormalizer, which Domain may not reach.
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Extend

```text
Only the caches, the clock and the predictability score stay, until S4.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:15

Extend

```text
Builds the four calendar classes from its clock and calls them.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
Builds the four calendar classes from its clock and calls them.
```

MetricsCacheKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs\:12

Extend

```text
Takes over the key parts for a past day and for a Cycle Time measure.
```

WorkItemBase

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkItemBase\.cs\:5

Extend

```text
A comment names the base class; it says the reason instead.
```

MetricsServicesAreComposedArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. The list of members left shrinks to the caches, the clock and the predictability score.
```

EstimateNormalizationSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs\:15

Extend

```text
The same rule, on EstimationCharts.
```

WorkItemBaseAgeOnDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkItemBaseAgeOnDayTest\.cs\:18

Extend

```text
A comment that names the base class.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
The list of implementations gains the new types.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/DailyCounts\.cs

Changed

```text
Moved from the base class: throughput, arrivals, started, work in progress and age per day, closed in a range. Needs the instance's calendar.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/PeriodComparison\.cs

Changed

```text
Moved from the base class: the eight comparisons with the previous period. Pure.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Domain\/StandardPercentiles\.cs

Changed

```text
The four percentiles every Cycle Time and size answer uses. PercentileCalculator computes one percentile and stays as it is.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviourCharts\.cs

Changed

```text
Moved from the base class: baseline and the chart builders; reuses XmRCalculator and BaselineValidationService.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ResolvedBaseline\.cs

Changed

```text
A nested record of the base class in a file of its own.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeSamples\.cs

Changed

```text
Moved from the base class: the plain and named samples and the outliers.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/CycleTimeItemSource\.cs

Changed

```text
A nested record of the base class in a file of its own.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/NamedCycleTimeItem\.cs

Changed

```text
A nested record of the base class in a file of its own.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/EstimationCharts\.cs

Changed

```text
Moved from the base class; reuses EstimateNormalizer, which Domain may not reach.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Changed

```text
Only the caches, the clock and the predictability score stay, until S4.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Changed

```text
Builds the four calendar classes from its clock and calls them.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Changed

```text
Builds the four calendar classes from its clock and calls them.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/MetricsCacheKey\.cs

Changed

```text
Takes over the key parts for a past day and for a Cycle Time measure.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkItemBase\.cs

Changed

```text
A comment names the base class; it says the reason instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Changed

```text
The list of members left shrinks to the caches, the clock and the predictability score.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs

Changed

```text
The same rule, on EstimationCharts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkItemBaseAgeOnDayTest\.cs

Changed

```text
A comment that names the base class.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
The list of implementations gains the new types.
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

###### L2

```text
An item counts on the day it falls on in the instance's time zone.
```

Invariant

Application

DailyCounts

###### Treatment

Finite

###### Cases

```text
closed one minute before and one minute after local midnight
```

```text
closed on the first and on the last day of the range
```

```text
The rule has two edges, the day and the range; the cases stand on both.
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

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs

Create

```text
Items and history of a leaf unit; today private code of the leaf service. The repositories each hold one half.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs

Create

```text
Items, history and, until part B, sizes of an upper unit's Features; today private code of the upper service. Its one copy of a Feature carries every field the measures read, the created date and the state included.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitItems\.cs

Create

```text
The one place that picks a reader by level.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitThroughput\.cs

Create

```text
The throughput answers for any unit, filter modes for a leaf unit; in Application until part B.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs

Create

```text
Takes the throughput, blackout and filter rules out of both services, so the upper service stays at 7 parameters.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandler\.cs

Create

```text
The refresh reaction under its new name, moved with git mv: drops the cached metrics, sets the update time, saves through IUnitStore.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

Extend

```text
Deleted: renamed to LeafUnitRefreshedMetricsUpdateHandler.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

```text
Deleted: the services hold their collaborators themselves.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
No base class; reads through LeafUnitItems and UnitThroughput; UpdateTeamMetrics goes. Keeps its S107 suppression until part B.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

```text
No base class; 7 parameters: logger, UpperUnitItems, UnitMetricsCaches, UnitThroughput, forecaster, clock, outlier definition.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Extend

```text
UpdateTeamMetrics leaves the contract.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers the item readers and UnitThroughput.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registers the reaction under its new name, at the same place in the order.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Extend

```text
Registers the new collaborators once for every port test.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Extend

```text
Builds the services from the new collaborators.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Extend

```text
The member list becomes: the base class does not exist.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandlerTest\.cs

Create

```text
The reaction's test under its new name; it now sees drop, update time and save in this order.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandlerTest\.cs

Extend

```text
Deleted: renamed with the reaction.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

```text
A comment that names the base class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Names the reaction by its new name; scenarios unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
The list of implementations: base class out, new types in.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApplicationCoreRulesReachModulesArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ArchivedDeliveryReadPathArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LighthouseArchitecture\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsDoNotDependOnTheUpdateQueueArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

Extend

```text
UpperUnitItems replaces the upper service on the list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

Extend

```text
LeafUnitItems replaces the leaf service on the list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs

Extend

```text
The entries move to the two item readers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
UpperUnitItems replaces the upper service.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
Three lines are re-keyed. Story 6870 edits the same file in another worktree.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Extend

```text
Only UnitThroughput applies the throughput filter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs

Extend

```text
UnitThroughput joins the list for the filter it takes over.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest\.cs

Extend

```text
The new name of the reaction.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs

Extend

```text
The new name of the reaction; the order stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs

Extend

```text
The new name of the reaction.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Extend

```text
The new name of the reaction's test file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitItemsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitItemsTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LeafUnitRefreshedMetricsUpdateHandlerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsFollowTheTeamRefreshTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~MetricsServicesAreComposedArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Store a leaf unit and an upper unit with the same number, each with its own items and state history, and ask UnitItems for the done items, the items in progress or done, and all items of each unit, passed as Unit.
```

```text
A leaf unit answers its Work Items with their history, an upper unit its Features with theirs, and neither answers the other's. Every item carries the fields the measures read, the created date and the state included.
```

```text
A reader that picks by number answers the wrong unit's items; a reader that loses the history gives items without state changes.
```

##### Promises

P1

P3

P5

#### Prefactoring

```text
Preparatory commit: git mv of the refresh reaction and its test to LeafUnitRefreshedMetricsUpdateHandler with its names in Program.cs and the four rule files, so the change of who saves is a small edit. Second commit: the 13 architecture files that use the base class to find the assembly name another type, so deleting it touches no rule. Per file: all production files touched hold one type, except TeamMetricsService.cs with its private nested StoredTwiceWarnings, which moves with the throughput code.
```

```text
The order of the reactions and their effects stay the same.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsFollowTheTeamRefreshTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~DomainEventHandlerOrderPinTest
```

#### Records

##### Decisions

```text
UpperUnitItems takes ItemSizes as a fourth parameter until part B gives sizes to UnitSizeMetrics. It departs from the accepted class table by one parameter and is the smallest way to stay at 7 without a suppression.
```

##### Constraints

None.

##### Reuse

LeafUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs

CreateNew

```text
Items and history of a leaf unit; today private code of the leaf service. The repositories each hold one half.
```

UpperUnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs

CreateNew

```text
Items, history and, until part B, sizes of an upper unit's Features; today private code of the upper service. Its one copy of a Feature carries every field the measures read, the created date and the state included.
```

UnitItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitItems\.cs

CreateNew

```text
The one place that picks a reader by level.
```

IUnitThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitThroughput\.cs

CreateNew

```text
The throughput answers for any unit, filter modes for a leaf unit; in Application until part B.
```

UnitThroughput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs

CreateNew

```text
Takes the throughput, blackout and filter rules out of both services, so the upper service stays at 7 parameters.
```

LeafUnitRefreshedMetricsUpdateHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandler\.cs

CreateNew

```text
The refresh reaction under its new name, moved with git mv: drops the cached metrics, sets the update time, saves through IUnitStore.
```

TeamDataRefreshedTeamMetricsUpdateHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs\:8

Replace

```text
Deleted: renamed to LeafUnitRefreshedMetricsUpdateHandler.
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Replace

```text
Deleted: the services hold their collaborators themselves.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:15

Extend

```text
No base class; reads through LeafUnitItems and UnitThroughput; UpdateTeamMetrics goes. Keeps its S107 suppression until part B.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
No base class; 7 parameters: logger, UpperUnitItems, UnitMetricsCaches, UnitThroughput, forecaster, clock, outlier definition.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Extend

```text
UpdateTeamMetrics leaves the contract.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers the item readers and UnitThroughput.
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
Registers the reaction under its new name, at the same place in the order.
```

MetricsServicesWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. Registers the new collaborators once for every port test.
```

MetricsServiceBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. Builds the services from the new collaborators.
```

MetricsServicesAreComposedArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. The member list becomes: the base class does not exist.
```

LeafUnitRefreshedMetricsUpdateHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandlerTest\.cs

CreateNew

```text
The reaction's test under its new name; it now sees drop, update time and save in this order.
```

TeamDataRefreshedTeamMetricsUpdateHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandlerTest\.cs\:11

Replace

```text
Deleted: renamed with the reaction.
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:25

Extend

```text
A comment that names the base class.
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:65

Extend

```text
Names the reaction by its new name; scenarios unchanged.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
The list of implementations: base class out, new types in.
```

TeamFeatureSizeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs\:33

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

FeaturesListReadsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs\:52

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

FeatureWipIsANumberTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs\:30

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

InstantsUnaffectedByZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:35

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

WorkItemsDoesNotCommandFlowMetricsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs\:16

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:20

Extend

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

AccessAndLicensingMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs\:21

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

ApplicationCoreRulesReachModulesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApplicationCoreRulesReachModulesArchUnitTest\.cs\:23

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

ArchivedDeliveryReadPathArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ArchivedDeliveryReadPathArchUnitTest\.cs\:7

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

LighthouseArchitecture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LighthouseArchitecture\.cs\:7

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

ModelsDoNotDependOnTheUpdateQueueArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsDoNotDependOnTheUpdateQueueArchUnitTest\.cs\:15

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

ModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:11

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

PlatformLaneMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembershipArchUnitTest\.cs\:19

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

PromisesMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs\:18

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

RefinementMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembershipArchUnitTest\.cs\:18

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

ReportsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs\:19

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

TrackerIntegrationMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs\:18

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:16

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

NamedCycleTimeSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs\:11

Extend

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

FeatureTransitionSoleWriterArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs\:19

Extend

```text
UpperUnitItems replaces the upper service on the list.
```

WorkItemTransitionSoleWriterArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs\:17

Extend

```text
LeafUnitItems replaces the leaf service on the list.
```

TimeInStateSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs\:10

Extend

```text
The entries move to the two item readers.
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:41

Extend

```text
UpperUnitItems replaces the upper service.
```

WritesIntoAnotherContextsTable

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:7

Extend

```text
Three lines are re-keyed. Story 6870 edits the same file in another worktree.
```

ForecastFilterSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs\:12

Extend

```text
Only UnitThroughput applies the throughput filter.
```

LicenseGateSingleSourceArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs\:11

Extend

```text
UnitThroughput joins the list for the filter it takes over.
```

CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest\.cs\:17

Extend

```text
The new name of the reaction.
```

DomainEventHandlerOrderPinTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs\:21

Extend

```text
The new name of the reaction; the order stays.
```

ProgramNamesModulesOnlyArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs\:17

Extend

```text
The new name of the reaction.
```

FlowMetricsUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs\:15

Extend

```text
The new name of the reaction's test file.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitItems\.cs

Changed

```text
Items and history of a leaf unit; today private code of the leaf service. The repositories each hold one half.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitItems\.cs

Changed

```text
Items, history and, until part B, sizes of an upper unit's Features; today private code of the upper service. Its one copy of a Feature carries every field the measures read, the created date and the state included.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitItems\.cs

Changed

```text
The one place that picks a reader by level.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitThroughput\.cs

Changed

```text
The throughput answers for any unit, filter modes for a leaf unit; in Application until part B.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitThroughput\.cs

Changed

```text
Takes the throughput, blackout and filter rules out of both services, so the upper service stays at 7 parameters.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandler\.cs

Changed

```text
The refresh reaction under its new name, moved with git mv: drops the cached metrics, sets the update time, saves through IUnitStore.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

Migrated

```text
Deleted: renamed to LeafUnitRefreshedMetricsUpdateHandler.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Migrated

```text
Deleted: the services hold their collaborators themselves.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Changed

```text
No base class; reads through LeafUnitItems and UnitThroughput; UpdateTeamMetrics goes. Keeps its S107 suppression until part B.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Changed

```text
No base class; 7 parameters: logger, UpperUnitItems, UnitMetricsCaches, UnitThroughput, forecaster, clock, outlier definition.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Changed

```text
UpdateTeamMetrics leaves the contract.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Registers the item readers and UnitThroughput.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Registers the reaction under its new name, at the same place in the order.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Changed

```text
Registers the new collaborators once for every port test.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Changed

```text
Builds the services from the new collaborators.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsServicesAreComposedArchUnitTest\.cs

Changed

```text
The member list becomes: the base class does not exist.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/LeafUnitRefreshedMetricsUpdateHandlerTest\.cs

Changed

```text
The reaction's test under its new name; it now sees drop, update time and save in this order.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandlerTest\.cs

Migrated

```text
Deleted: renamed with the reaction.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Changed

```text
A comment that names the base class.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Changed

```text
Names the reaction by its new name; scenarios unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
The list of implementations: base class out, new types in.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FastWithManyFeatures\/FeaturesListReadsTest\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsDoesNotCommandFlowMetricsArchUnitTest\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Changed

```text
Calls UpdateTeamMetrics today; it goes through the refresh reaction or drops the unit's cache instead.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApplicationCoreRulesReachModulesArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ArchivedDeliveryReadPathArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LighthouseArchitecture\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsDoNotDependOnTheUpdateQueueArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Changed

```text
Uses the base class only to find the assembly; it uses another type of the module.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

Changed

```text
UpperUnitItems replaces the upper service on the list.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

Changed

```text
LeafUnitItems replaces the leaf service on the list.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs

Changed

```text
The entries move to the two item readers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Changed

```text
UpperUnitItems replaces the upper service.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Changed

```text
Three lines are re-keyed. Story 6870 edits the same file in another worktree.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastFilterSeamArchUnitTest\.cs

Changed

```text
Only UnitThroughput applies the throughput filter.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicenseGateSingleSourceArchUnitTest\.cs

Changed

```text
UnitThroughput joins the list for the filter it takes over.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest\.cs

Changed

```text
The new name of the reaction.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs

Changed

```text
The new name of the reaction; the order stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs

Changed

```text
The new name of the reaction.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsUnitTestPlacementTest\.cs

Changed

```text
The new name of the reaction's test file.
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

###### L3

```text
After a refresh the cached metrics are dropped, then the update time is set, then the unit is saved; when the save fails the refresh stays successful and the unit stays due.
```

Invariant

Application

LeafUnitRefreshedMetricsUpdateHandler

###### Treatment

Finite

###### Cases

```text
the save succeeds
```

```text
the save fails once
```

```text
the unit was deleted before the reaction
```

```text
The pass is a finite sequence with these three outcomes; the Quint module c1 explores the order of all reactions around it.
```

###### Evidence

docs\/feature\/story\-6360\-s03b\-c\-edge\-and\-rules\/models\/team\_refresh\_reactions\.qnt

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

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitMetrics\.cs

Create

```text
Each metric once, for any unit; in Application until part B.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs

Create

```text
The one implementation, 7 parameters. No existing type serves both levels.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
Forwards the shared metrics; keeps its sizes and leaf-only answers until part B.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Extend

```text
Forwards the shared metrics; keeps its sizes until part B.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers UnitMetrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Extend

```text
Registers UnitMetrics for the port tests.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Extend

```text
Builds the forwarders on top of UnitMetrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OldMetricsContractsAreNotSpreadArchUnitTest\.cs

Create

```text
The list of production files that use an old contract, compared both ways. No such list exists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs

Extend

```text
Only UnitMetrics calls the calculators.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs

Extend

```text
Only UnitMetrics calls the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs

Extend

```text
Only UnitMetrics calls the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Extend

```text
Only UnitMetrics calls the calculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
The list of implementations gains the two new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

Extend

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitMetricsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitMetricsTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~LevelDifferencesStayAsTheyAreTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OldMetricsContractsAreNotSpreadArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/LevelDifferencesStayAsTheyAreTest\.cs

None.

None.

#### Public oracle

```text
Give a leaf unit and an upper unit items with the same dates and state changes, and ask the one UnitMetrics for throughput, arrivals, work in progress, age, Cycle Time, state time, flow efficiency and predictability of each. Ask the arrivals chart and the named Cycle Time list of an upper unit twice.
```

```text
Both units get the same numbers for every metric, except for the listed differences. The second read of the arrivals chart and of the named Cycle Time list comes from the cache.
```

```text
A metric computed by a rule of its own on one level gives other numbers; a chart that is not cached reads the items a second time.
```

##### Promises

P1

P4

#### Prefactoring

```text
Preparatory commit: LevelDifferencesStayAsTheyAreTest pins differences L1, L2, L5, L6b and L9 on both levels through the two old contracts, green before any code moves. Per file: every production file touched holds one type; nothing to split.
```

```text
The listed differences between the levels stay as they are.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpperUnitMetricsServiceTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~TeamMetricsServiceTests
```

#### Records

##### Decisions

```text
The two old services forward every metric UnitMetrics answers. Sizes, throughput filter modes, forecast inputs, created items, Features worked on, open work and SLE risk stay in them until part B, slice B1.
```

##### Constraints

None.

##### Reuse

IUnitMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitMetrics\.cs

CreateNew

```text
Each metric once, for any unit; in Application until part B.
```

UnitMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs

CreateNew

```text
The one implementation, 7 parameters. No existing type serves both levels.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:15

Extend

```text
Forwards the shared metrics; keeps its sizes and leaf-only answers until part B.
```

UpperUnitMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs\:13

Extend

```text
Forwards the shared metrics; keeps its sizes until part B.
```

FlowMetricsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:10

Extend

```text
Registers UnitMetrics.
```

MetricsServicesWiring

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. Registers UnitMetrics for the port tests.
```

MetricsServiceBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

CreateNew

```text
Created by an earlier slice of this feature and extended here. Builds the forwarders on top of UnitMetrics.
```

OldMetricsContractsAreNotSpreadArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OldMetricsContractsAreNotSpreadArchUnitTest\.cs

CreateNew

```text
The list of production files that use an old contract, compared both ways. No such list exists.
```

MetricsArchitectureTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs\:9

Extend

```text
Only UnitMetrics calls the calculators.
```

CumulativeStateTimeSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs\:10

Extend

```text
Only UnitMetrics calls the calculator.
```

FlowEfficiencySeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs\:9

Extend

```text
Only UnitMetrics calls the calculator.
```

NamedCycleTimeSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs\:11

Extend

```text
Only UnitMetrics calls the calculator.
```

FlowMetricsModuleLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs\:23

Extend

```text
The list of implementations gains the two new types.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:20

Extend

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
```

UpperUnitMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs\:21

Extend

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IUnitMetrics\.cs

Changed

```text
Each metric once, for any unit; in Application until part B.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UnitMetrics\.cs

Changed

```text
The one implementation, 7 parameters. No existing type serves both levels.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Changed

```text
Forwards the shared metrics; keeps its sizes and leaf-only answers until part B.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsService\.cs

Changed

```text
Forwards the shared metrics; keeps its sizes until part B.
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Changed

```text
Registers UnitMetrics.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServicesWiring\.cs

Changed

```text
Registers UnitMetrics for the port tests.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/MetricsServiceBuilder\.cs

Changed

```text
Builds the forwarders on top of UnitMetrics.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OldMetricsContractsAreNotSpreadArchUnitTest\.cs

Changed

```text
The list of production files that use an old contract, compared both ways. No such list exists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/MetricsArchitectureTests\.cs

Changed

```text
Only UnitMetrics calls the calculators.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CumulativeStateTimeSeamArchUnitTest\.cs

Changed

```text
Only UnitMetrics calls the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowEfficiencySeamArchUnitTest\.cs

Changed

```text
Only UnitMetrics calls the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NamedCycleTimeSeamArchUnitTest\.cs

Changed

```text
Only UnitMetrics calls the calculator.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Changed

```text
The list of implementations gains the two new types.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Changed

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UpperUnitMetricsServiceTests\.cs

Changed

```text
Only where a test looks at a log line or a collaborator that moved; answers unchanged.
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

###### L4

```text
For the same dates and state changes a metric is the same number on every level, except for the listed differences.
```

Invariant

Application

UnitMetrics

###### Treatment

Finite

###### Cases

```text
each shared metric on a leaf unit and on an upper unit
```

```text
differences L1, L2, L5 and L6b, which have a reason
```

```text
difference L9, which waits for the maintainer
```

```text
The metrics and the differences are a closed list; each entry is one row on both levels.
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

None.

##### Contract tests

None.

## ADRs

None.
