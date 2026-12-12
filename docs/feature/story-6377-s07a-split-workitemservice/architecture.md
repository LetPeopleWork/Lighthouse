# Architecture brief: story\-6377\-s07a\-split\-workitemservice

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Split WorkItemService into use-case classes: thirteen of its 21 dependencies belong to one cluster, so the split follows the data and every class stays at 6 constructor parameters or fewer without a parameter object or an S107 suppression
```

#### D2

```text
Two public ports replace IWorkItemService: ITeamWorkItemRefresh.UpdateWorkItemsForTeam and IPortfolioFeatureRefresh.UpdateFeaturesForPortfolio keep today's signatures, so TeamDataService and PortfolioUpdater only change the type they ask for; a facade would be a pass-through layer
```

#### D3

```text
Keep WorkItemService as shrinking owner until slice 4: each slice stays green and releasable, WorkItemService delegates to the extracted classes, and it is deleted with IWorkItemService and its S107 pragma in slice 4
```

#### D4

```text
Add FetchShapeStore for the A2 fingerprint store: A2 added IUnitFetchStateStore to both entries, which would give PortfolioFeatureRefresh 7 parameters; FetchShapeStore (IUnitFetchStateStore, clock) owns FetchShape, reads the last fingerprint and records a completed fetch, for a Portfolio RefreshUpdateTime then the fingerprint, in today's order
```

#### D5

```text
Rename successor ParentPlacement to ParentPlacementPolicy: Lighthouse.Backend.Models.ParentPlacement already exists and RecordPlacement holds one, so a Work Items class of that name would shadow it
```

#### D6

```text
PortfoliosFedByTeam reads IFeatureWorkReader, not IPortfolioRepository: A2 moved GetPortfolioIdsForTeam to Work Items' own contract IFeatureWorkReader
```

#### D7

```text
Default-size caches live in DefaultFeatureSize: it is the only shared mutable state; the Feature half builds PortfolioFeatures with false, which models/refresh_caches.qnt shows changes no answer while one scope runs one entry point
```

#### D8

```text
Register every successor AddScoped in one place: WorkItemsModule.AddWorkItemRefresh() is called by AddWorkItems and by the eight acceptance harnesses that register the refresh by hand, so later slices change registrations once
```

#### D9

```text
Each sole writer holds its transition repository alone: WorkItemTransitionWriter is the only successor depending on IWorkItemStateTransitionRepository and FeatureTransitionWriter on IFeatureStateTransitionRepository, readers and the adapter excepted, pinned by one IL rule each
```

#### D10

```text
Re-key the Flow metrics edges to DefaultFeatureSize: it alone holds IPortfolioMetricsService and PercentileCalculator; removing the edge needs a Flow metrics contract member and stays with Epic 6474 slice 10
```

#### D11

```text
Moves separate from edits: a refactor(workitems) move commit cuts methods verbatim with their comments, Stryker lines and log text, and a separate edit commit wires, registers and renames
```

#### D12

```text
Checkers per claim: Quint checks the cache claim C1 (refresh_caches.qnt); the effect order and failure path have no model because the move adds no concurrency, retry or catch and runs in one scope, so the existing refresh tests pin them; sole writers, arity and acyclicity are IL ArchUnit rules; no Agda: no type-level proof is claimed
```

#### D13

```text
Layers after the split: Application holds the 18 classes and 2 ports (states none, operations the two refresh commands, observations SyncOutcome, saved rows, transitions, published events); Domain, adapters and infrastructure are unchanged; failures propagate unchanged with no new catch
```

#### D14

```text
Successors sit flat in Modules/WorkItems/Application: the existing layout and membership rules list Application types by top-level name in that namespace, one type per file, nested records travel with their owner
```

### Constraints

#### K1

```text
Behaviour-free: routes, DTOs, serialized responses, sync outcomes, saves, remaining work, default sizes and published domain events and their order stay unchanged; existing tests change only at construction sites and by file moves
```

#### K2

```text
Every successor class takes at most 6 constructor parameters, with no parameter object and no S107 suppression; if a dependency would make 7, split off a small class first
```

#### K3

```text
Rule lists are inline, two-way and never loosened; an old WorkItemService key leaves in the commit that adds its successor key
```

#### K4

```text
Log message text stays unchanged, including 'for Project ...'; tests assert it by fragment
```

#### K5

```text
Deviation from P2/E4 numbers: production files with disable S107 are 20 today (RefinementViewQuery.cs added one after the count), so the inline list goes 20 to 19; the promise of exactly one fewer, the Work Items file, is kept
```

#### K6

```text
No input bound is stored or validated by this change: it moves code and adds no field, range or parser
```

### Reuse

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Replace

```text
Its two entries and five clusters move into use-case classes; no other type owns these refresh steps
```

IUnitFetchStateStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IUnitFetchStateStore\.cs\:6

Reuse

```text
The A2 fingerprint store is reused by FetchShapeStore unchanged
```

IFeatureWorkReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs\:6

Reuse

```text
Answers GetPortfolioIdsForTeam for PortfoliosFedByTeam
```

AddWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:16

Extend

```text
Gains AddWorkItemRefresh, the one place the successors are registered
```

ParentPlacement

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/ParentPlacement\.cs\:9

Reuse

```text
The placement value stays; the extracted policy takes another name to avoid shadowing it
```

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
IWorkItemService and the two ports live in one deployable and every caller changes in the same commit; no persisted or wire data changes
```

agreement

```text
Shared records hold no contract change; the one shared contract, IWorkItemService, is analysed in slice 4 where it changes
```

impact

```text
Impact is recorded per slice with its targets
```

### Boundaries

```text
ITeamWorkItemRefresh.UpdateWorkItemsForTeam(TeamOnItsConnection) and IPortfolioFeatureRefresh.UpdateFeaturesForPortfolio(PortfolioOnItsConnection), both returning Task<SyncOutcome>; until slice 4 the same calls on IWorkItemService
```

#### Driven ports

```text
IWorkTrackingConnectorFactory
```

```text
IFeatureRepository, IWorkItemRepository, IFeatureWorkReader
```

```text
IWorkItemStateTransitionRepository, IFeatureStateTransitionRepository, IFeatureBlockedTransitionRepository
```

```text
IUnitReader, IUnitStore, IConnectionReader, IUnitFetchStateStore, IDefaultSizeGuessStore
```

```text
IPortfolioMetricsService (Flow metrics), IFeatureOrdering (Organisation setup), IDomainEventDispatcher
```

```text
Ports to use-case steps to downloads, writers, event policies and shared policies; nothing points back up; all inward to driven ports, no adapter referenced
```

#### Failures

##### B1

```text
A connector, repository or dispatcher throws during a refresh
```

Indeterminate

```text
The exception propagates to the update loop exactly as today; the split adds no catch, retry or translation
```

### Observations

```text
Sync outcome of a refresh: mode, records scanned, records fetched, reason
```

SyncOutcome

```text
which class produced it
```

```text
Rows saved by a refresh: Work Items, Features, their state transitions, blocked periods, remaining work per team, default-size use, fetch fingerprint and update time
```

database rows

```text
the order of saves inside one SaveChanges
```

```text
Domain events published by a refresh, in order
```

IDomainEvent sequence

```text
the dispatcher call that published each
```

### Equality

refresh\-observations

```text
Two builds of the refresh are equal when, for the same fixture, clock and upload, they give the same SyncOutcome, the same saved rows and the same published events in the same order
```

### Constructors

None.

### Laws

#### L1

```text
A Team refresh and a Portfolio refresh give the same outcome, saved rows and published events in order before and after the split
```

Refinement

Application

TeamWorkItemRefresh

##### Treatment

Finite

###### Cases

```text
Team first refresh (RefreshesStayTheSameTest)
```

```text
Team next refresh
```

```text
Portfolio first refresh
```

```text
Portfolio next refresh
```

```text
remaining work and default size (WorkItemServiceTest, DefaultFeatureSizing*)
```

```text
fetch fingerprint (WorkItemServiceFetchDecisionTest)
```

```text
The existing tests already enumerate the fixtures that pin each observation; a generated property would compare the new code with itself
```

##### Evidence

None.

#### L2

```text
Moving the default-size caches into DefaultFeatureSize changes no answer while one scope runs one entry point
```

Invariant

Application

DefaultFeatureSize

##### Treatment

Finite

###### Cases

```text
Feature half sees no cached guess in production order
```

```text
scoped lifetime: two resolutions in one scope give one DefaultFeatureSize
```

```text
Checked by Quint over every call sequence; the runtime projection is the scoped-lifetime test
```

##### Evidence

docs\/feature\/story\-6377\-s07a\-split\-workitemservice\/models\/refresh\_caches\.qnt

#### L3

```text
Only WorkItemTransitionWriter writes Work Item transitions and only FeatureTransitionWriter writes Feature transitions
```

Invariant

Application

WorkItemTransitionWriter

##### Treatment

Finite

###### Cases

```text
IL rule over every production type for each repository
```

```text
An IL dependency rule covers every type, including ones added later
```

##### Evidence

None.

#### L4

```text
Every class under Modules/WorkItems/Application has at most 6 constructor parameters, and the successors form an acyclic graph from the two ports down
```

Invariant

Application

TeamWorkItemRefresh

##### Treatment

Finite

###### Cases

```text
reflection over every constructor in the namespace
```

```text
a step depends on no port; a download, writer, event or policy class depends on no step
```

```text
Reflection over the closed set of types in the module
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
No successor class takes more than 6 constructor parameters
```

```text
an S107 suppression or a parameter object returns and hides the coupling
```

WorkItemRefreshShapeArchUnitTest

```text
every type in Lighthouse.Backend.Modules.WorkItems.Application
```

public constructors

dotnet build \(S107\) and the IL rule

```text
the rule names any class over 6
```

```text
reflection or Activator construction outside DI; a class moved out of the namespace
```

#### C2

```text
Exactly one class writes each transition table
```

```text
two writers diverge on CurrentStateEnteredAt and the time-in-state metrics
```

TimeInStateSeamArchUnitTest

```text
every production type
```

DI registration in AddWorkItemRefresh

IWorkItemStateTransitionRepository and IFeatureStateTransitionRepository

```text
the rule names any other type depending on the repository
```

```text
raw LighthouseAppContext writes to the transition DbSets
```

### States

Admitted

```text
One scope runs one entry point, Feature half before remaining work
```

DefaultFeatureSize

Excluded

```text
Remaining work for P then the Feature half for P on one instance: no production path produces it
```

UpdateServiceBase

Unknown

```text
Event order under concurrent refreshes of two units: not changed by the move and not observed
```

UnitUpdater

### Models

Quint

docs\/feature\/story\-6377\-s07a\-split\-workitemservice\/models\/refresh\_caches\.qnt

##### Properties

theSplitChangesNoAnswer

Invariant

```text
The Feature half never reads a cached guess that would flip infersDefaultFeatureSize
```

DefaultFeatureSize

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs

##### Atoms

State

guessCached

DefaultFeatureSize\.defaultSizeGuesses

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs

None.

Action

portfolioEntry

PortfolioFeatureRefresh\.UpdateFeaturesForPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/PortfolioFeatureRefresh\.cs

None.

Action

teamEntry

TeamWorkItemRefresh\.UpdateWorkItemsForTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamWorkItemRefresh\.cs

None.

Action

newScope

UpdateServiceBase\.CreateScope

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs

None.

Constant

inferring

DefaultSizeGuessValues\.InfersDefaultFeatureSize

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IDefaultSizeGuessStore\.cs

None.

##### Assumptions

```text
one DI scope runs one entry point (UpdateServiceBase creates the scope)
```

```text
the Portfolio entry runs the Feature half before the remaining-work pass
```

##### Mutants

###### N1

```text
Remove the one-entry-point-per-scope guard (entryRan == false becomes true): a Team entry then a Portfolio entry on one instance reads a cached guess
```

###### Kills

theSplitChangesNoAnswer

### Closure

```text
cache move (C1)
```

Safety

Pass

DesignedNotBuilt

```text
Quint run and verify find no violation; the mutant is killed
```

##### Evidence

\/tmp\/claude\-1000\/s\/000863566428\/scratchpad\/6377\/quint\/receipts\.txt

```text
two refresh ports
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each successor is built by DI from registered driven ports; the graph is acyclic by design and by rule
```

##### Evidence

None.

```text
two refresh ports
```

PublicReachability

Pass

DesignedNotBuilt

```text
TeamDataService and PortfolioUpdater call the ports; the existing service-port scenarios drive them
```

##### Evidence

None.

```text
refresh
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: the move adds no wait, loop, retry or concurrency; each refresh is a finite sequential call chain
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: one entry point per scope
```

```text
answers of each entry
```

```text
none
```

```text
a cached guess changing the Feature half's flag
```

```text
guarded by scoped registration and the lifetime test
```

DefaultFeatureSize

#### Y2

Stressor

```text
Assumption negated: A2 adds no further dependency
```

```text
6-parameter limit
```

```text
a new small class
```

```text
a suppression
```

```text
A3 adds holder logic; one concern per class
```

nw\-solution\-architect

#### Y3

SinglePointOfFailure

```text
AddWorkItemRefresh is the one registration owner
```

```text
every successor resolves
```

```text
none
```

```text
a missing registration found only at first refresh
```

```text
the service-port scenarios resolve both ports in every slice
```

WorkItemsModule

#### Y4

Bypass

```text
Raw LighthouseAppContext writes to transition tables
```

```text
sole writer
```

```text
repository adapters
```

```text
a successor writing the DbSet directly
```

```text
WorkItemPortsAreNotTheGenericRepository rule keeps Work Items off the context
```

TimeInStateSeamArchUnitTest

#### Y5

Stressor

```text
Second set: ILogger<T> category renames when code moves
```

```text
log text
```

```text
category name changes
```

```text
a test asserting by category silently matching nothing
```

```text
tests holding ILogger<WorkItemService> (ParentPlacementAcceptanceTest) move with the code
```

nw\-software\-crafter

#### Y6

Stressor

```text
Second set: a file-name string names WorkItemService.cs
```

```text
seam checks
```

```text
re-key
```

```text
a seam list matching no file
```

```text
CalendarDayAnchorSeam and placement fixtures re-key with the move
```

nw\-software\-crafter

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RemainingWorkRefresh\.cs

Create

```text
successor class of the remaining-work pass
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs

Create

```text
successor class of the remaining-work pass
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/PortfoliosFedByTeam\.cs

Create

```text
successor class of the remaining-work pass
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
remaining-work cluster and both caches leave; it calls RemainingWorkRefresh and PortfoliosFedByTeam
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
AddWorkItemRefresh registers the successors scoped
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
construction site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
construction site: registration becomes AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundApplicationArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundDomainAndAdaptersArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CalendarDayAnchorSeamArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
ratchet re-key: WorkItemService entry to DefaultFeatureSize or new type listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RemainingWorkRefreshSplitArchUnitTest|FullyQualifiedName~DefaultFeatureSizing|FullyQualifiedName~DefaultSizedWorkReadsThePortfolioOnceTest|FullyQualifiedName~ZeroDefaultFeatureSizeTest|FullyQualifiedName~WorkItemServiceTest|FullyQualifiedName~RefreshesStayTheSameTest|FullyQualifiedName~ContextContractsArchUnitTest|FullyQualifiedName~FlowMetricsInbound|FullyQualifiedName~CalendarDayAnchorSeamArchUnitTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~WorkItemsApplicationLayoutArchUnitTest|FullyQualifiedName~WorkItemsMembershipArchUnitTest"
pwsh /storage/repos/Lighthouse/Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
UpdateFeaturesForPortfolio and UpdateWorkItemsForTeam through the service-port harness (RefreshesStayTheSameTest, WorkItemServiceTest, DefaultFeatureSizing tests); IL rules read the production assembly
```

```text
Same outcomes, saved rows, remaining work, default sizes and events as before; DefaultFeatureSize is the only Work Items type reaching IPortfolioMetricsService and PercentileCalculator; RemainingWorkRefresh and DefaultFeatureSize resolve once per scope; no list names WorkItemService for these edges
```

```text
Today's code fails the oracle: DefaultFeatureSize does not exist and WorkItemService holds both Flow metrics edges; a singleton or transient registration, a cache left in WorkItemService, or a dropped remaining-work save turns it red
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

UpdateRemainingWorkForPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:754

Replace

```text
moves verbatim into RemainingWorkRefresh
```

GetDefaultRemainingWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:917

Replace

```text
moves into DefaultFeatureSize with both caches
```

OnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:741

Replace

```text
moves into PortfoliosFedByTeam with the loop after a Team refresh
```

RemainingWorkRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RemainingWorkRefresh\.cs\:1

CreateNew

```text
test
```

DefaultFeatureSize

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/DefaultFeatureSize\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

PortfoliosFedByTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/PortfoliosFedByTeam\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

AddWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

AUnitKnowsItsConnectionByIdTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

ConnectorsAreHandedAUnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

ContextContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

FlowMetricsInboundApplicationArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundApplicationArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

FlowMetricsInboundDomainAndAdaptersArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundDomainAndAdaptersArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

CalendarDayAnchorSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CalendarDayAnchorSeamArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Changed

```text
constructor loses the remaining-work dependencies and gains the new classes
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:27

Changed

```text
registration moves into AddWorkItemRefresh
```

test\-construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:545

Migrated

```text
registration line becomes AddWorkItemRefresh; assertions unchanged
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs\:59

Migrated

```text
PercentileCalculator edge re-keyed to DefaultFeatureSize
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundApplicationArchUnitTest\.cs\:56

Migrated

```text
re-keyed to DefaultFeatureSize
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsInboundDomainAndAdaptersArchUnitTest\.cs\:51

Migrated

```text
re-keyed to DefaultFeatureSize
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CalendarDayAnchorSeamArchUnitTest\.cs\:152

Migrated

```text
percentile cut-offs now in DefaultFeatureSize.cs
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: WorkItemService.cs holds one top-level type (nested private records travel with it), the slice itself is the split; WorkItemsModule.cs one static class; the builder and harness files change one registration line only, their extra nested test types are not touched; rule files change list entries only; new files hold one type each
```

agreement

```text
No shared contract changes: IWorkItemService stays as it is in this slice; the new classes are internal to Work Items Application and change with their only caller in the same commit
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
DefaultFeatureSize alone holds the Flow metrics edges (IPortfolioMetricsService, PercentileCalculator); RemainingWorkRefresh and DefaultFeatureSize are scoped
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RemainingWorkRefreshSplitArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~RemainingWorkRefreshSplitArchUnitTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/PortfolioFeatureRefresh\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IPortfolioFeatureRefresh\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureSync\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureTransitionWriter\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureBlockedEvents\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/StoredFeatureUpdate\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ParentFeatureRefresh\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ParentPlacementPolicy\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshFindingsReporter\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FetchShapeStore\.cs

Create

```text
successor of the Portfolio Feature half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Feature half, placement, findings and fetch shape leave; UpdateFeaturesForPortfolio delegates to PortfolioFeatureRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
registers the new classes in AddWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
construction site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs

Extend

```text
logger type follows the placement log to ParentPlacementPolicy
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupIsAnOpenHostArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupStringsTheMoveRenames\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
ratchet re-key to FeatureSync, ParentPlacementPolicy or the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureTransitionSoleWriterArchUnitTest|FullyQualifiedName~WorkItemServiceTest|FullyQualifiedName~WorkItemServiceFeatureTransitionIntegrationTest|FullyQualifiedName~WorkItemServiceFetchDecisionTest|FullyQualifiedName~RefreshesStayTheSameTest|FullyQualifiedName~ParentPlacementAcceptanceTest|FullyQualifiedName~PortfolioBlockedHistoryAcceptanceTest|FullyQualifiedName~ContextContractsArchUnitTest|FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~OrganisationSetup|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~WorkItemsApplicationLayoutArchUnitTest|FullyQualifiedName~WorkItemsMembershipArchUnitTest"
pwsh /storage/repos/Lighthouse/Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
UpdateFeaturesForPortfolio through the service-port harness (RefreshesStayTheSameTest Portfolio scenarios, WorkItemServiceFeatureTransitionIntegrationTest, WorkItemServiceFetchDecisionTest); IL rules over the production assembly
```

```text
Same Portfolio outcomes, saved Features, transitions, blocked periods and events in order; only FeatureTransitionWriter among non-adapter, non-reader types depends on IFeatureStateTransitionRepository; FeatureSync holds IFeatureOrdering and ParentPlacementPolicy holds ParentSourceSelector
```

```text
Today's code fails: FeatureTransitionWriter does not exist and WorkItemService depends on IFeatureStateTransitionRepository; a second writer, a reordered blocked-event publish or a dropped Feature save turns it red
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

RefreshFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:977

Replace

```text
moves into FeatureSync and FeatureDownload
```

RefreshParentFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1424

Replace

```text
moves into ParentFeatureRefresh
```

PlaceWhatTheLinksLeftOpen

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:242

Replace

```text
moves into ParentPlacementPolicy, shared by both halves
```

FetchShape

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:149

Replace

```text
moves into FetchShapeStore with the fingerprint reads and writes
```

ParentPlacementReport

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ParentPlacementReport\.cs\:12

Reuse

```text
unchanged; ParentPlacementPolicy calls it
```

PortfolioFeatureRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/PortfolioFeatureRefresh\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

IPortfolioFeatureRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IPortfolioFeatureRefresh\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

FeatureSync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureSync\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

FeatureDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

FeatureTransitionWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureTransitionWriter\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

FeatureBlockedEvents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureBlockedEvents\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

StoredFeatureUpdate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/StoredFeatureUpdate\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

ParentFeatureRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ParentFeatureRefresh\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

ParentPlacementPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ParentPlacementPolicy\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

RefreshFindingsReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshFindingsReporter\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

FetchShapeStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FetchShapeStore\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

AddWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

ParentPlacementAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

ContextContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

OrganisationSetupIsAnOpenHostArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupIsAnOpenHostArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

OrganisationSetupStringsTheMoveRenames

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupStringsTheMoveRenames\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:66

Changed

```text
Portfolio entry delegates
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs\:60

Migrated

```text
ParentSourceSelector edge re-keyed to ParentPlacementPolicy
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:124

Migrated

```text
re-keyed to ParentPlacementPolicy
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupIsAnOpenHostArchUnitTest\.cs\:71

Migrated

```text
IFeatureOrdering edge re-keyed to FeatureSync
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupStringsTheMoveRenames\.cs\:55

Migrated

```text
re-keyed to FeatureSync
```

test\-construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs\:105

Migrated

```text
logger category follows the moved code; log text unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: WorkItemService.cs one top-level type, the slice is the split; ParentPlacementAcceptanceTest.cs changes a logger type only; rule files change list entries only; WorkItemsModule.cs one static class; new files one type each
```

agreement

```text
No shared contract changes: IWorkItemService stays as it is in this slice; the new classes are internal to Work Items Application and change with their only caller in the same commit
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
Sole writer of Feature transitions: no type other than FeatureTransitionWriter, FeatureStateTransitionRepository, PortfolioMetricsService and Program depends on IFeatureStateTransitionRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureTransitionSoleWriterArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureTransitionSoleWriterArchUnitTest
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamWorkItemRefresh\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ITeamWorkItemRefresh\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamItemSync\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamItemDownload\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemTransitionWriter\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemRefreshEvents\.cs

Create

```text
successor of the Team Work Item half
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Team half leaves; UpdateWorkItemsForTeam delegates to TeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
registers the new classes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
construction site
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs

Extend

```text
sole-writer rule names WorkItemTransitionWriter and ITeamWorkItemRefresh.UpdateWorkItemsForTeam
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

```text
new types listed; platform edges re-keyed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs

Extend

```text
new types listed; platform edges re-keyed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
new types listed; platform edges re-keyed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemTransitionSoleWriterArchUnitTest|FullyQualifiedName~TimeInStateSeamArchUnitTest|FullyQualifiedName~WorkItemServiceTest|FullyQualifiedName~WorkItemServiceTransitionSyncIntegrationTest|FullyQualifiedName~WorkItemServiceTransitionFallbackIntegrationTest|FullyQualifiedName~WorkItemServiceCsvStateEnteredSeamIntegrationTest|FullyQualifiedName~DemoDataStateEnteredSeamIntegrationTest|FullyQualifiedName~WorkItemDomainEventsGoldTest|FullyQualifiedName~ServiceNowTeamSync|FullyQualifiedName~RefreshesStayTheSameTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~WorkItemsApplicationLayoutArchUnitTest|FullyQualifiedName~WorkItemsMembershipArchUnitTest"
pwsh /storage/repos/Lighthouse/Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
UpdateWorkItemsForTeam through TeamDataService on the service-port harness (RefreshesStayTheSameTest Team scenarios) and the transition-sync, fallback and seam tests; IL rules over the production assembly
```

```text
Same Team outcomes, saved Work Items, transitions, CurrentStateEnteredAt, blocked periods and events in order; only WorkItemTransitionWriter among non-adapter, non-reader types depends on IWorkItemStateTransitionRepository
```

```text
Today's code fails: WorkItemTransitionWriter does not exist and WorkItemService holds the repository; a second writer, a dropped sync-delta transition or a reordered stale event turns it red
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

RefreshWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:166

Replace

```text
moves into TeamItemSync
```

SyncStateTransitions

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:652

Replace

```text
moves into WorkItemTransitionWriter
```

CollectDomainEvents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:473

Replace

```text
moves into WorkItemRefreshEvents
```

PlaceWhatTheLinksLeftOpen

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:242

Reuse

```text
moved to ParentPlacementPolicy in slice 2; TeamItemDownload calls it there
```

FetchShape

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:149

Reuse

```text
moved to FetchShapeStore in slice 2; TeamWorkItemRefresh calls it there
```

TeamWorkItemRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamWorkItemRefresh\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

ITeamWorkItemRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ITeamWorkItemRefresh\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

TeamItemSync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamItemSync\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

TeamItemDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamItemDownload\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

WorkItemTransitionWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemTransitionWriter\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

WorkItemRefreshEvents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemRefreshEvents\.cs\:1

CreateNew

```text
No existing type owns this refresh step; it takes over the cluster recorded as Replace in this slice
```

AddWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

TimeInStateSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsApplicationLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Existing owner kept: only its construction site, registration or rule-list entry changes
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:98

Changed

```text
Team entry delegates
```

rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TimeInStateSeamArchUnitTest\.cs\:48

Migrated

```text
sole writer re-keyed to WorkItemTransitionWriter
```

rule\-list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs\:162

Migrated

```text
cancellation and clock edges re-keyed to their holders
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: WorkItemService.cs one top-level type, the slice is the split; TimeInStateSeamArchUnitTest.cs one class, rule edited; other rule files list entries only; new files one type each
```

agreement

```text
No shared contract changes: IWorkItemService stays as it is in this slice; the new classes are internal to Work Items Application and change with their only caller in the same commit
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
Sole writer of Work Item transitions: no type other than WorkItemTransitionWriter, WorkItemStateTransitionRepository, TeamMetricsService and Program depends on IWorkItemStateTransitionRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemTransitionSoleWriterArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkItemTransitionSoleWriterArchUnitTest
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
deleted
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs

Extend

```text
deleted
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamDataService\.cs

Extend

```text
asks ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
asks IPortfolioFeatureRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
IWorkItemService registration removed; ports registered
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowReadException\.cs

Extend

```text
comment names the successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnector\.cs

Extend

```text
comment names the successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

Extend

```text
test file follows its class: moved or split, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamWorkItemRefreshTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/PortfolioFeatureRefreshTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RemainingWorkRefreshTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamWorkItemRefreshCsvStateEnteredSeamIntegrationTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/PortfolioFeatureRefreshFeatureTransitionIntegrationTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RefreshFetchDecisionTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamWorkItemRefreshTransitionFallbackIntegrationTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamWorkItemRefreshTransitionSyncIntegrationTest\.cs

Create

```text
file the moved tests land in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
moved to WorkItemRefreshTestBuilder.cs
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemRefreshTestBuilder\.cs

Create

```text
builder with one build method per port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice02FeatureBlockedCaptureScenarios\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourceRefreshAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintScenarios\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/SettingsAreReadFromTheirOwnerTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryCompletionForecastTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

Extend

```text
construction site, mock or comment re-pointed to a port or successor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CalendarDayAnchorSeamArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EachCrossContextEdgeHasOneOwningRuleArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationUnitTestPlacementTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsApplicationLayoutArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsRulesSeeTheModuleArchUnitTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsUnitTestPlacementTest\.cs

Extend

```text
last WorkItemService or IWorkItemService key leaves; fixtures re-pointed to ITeamWorkItemRefresh
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkItemRefreshShapeArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
The whole filtered backend suite drives both ports through TeamDataService, PortfolioUpdater and the service-port harness; the IL rule reads the production assembly and the inline S107 list reads production files
```

```text
WorkItemService and IWorkItemService do not exist; every class in Modules/WorkItems/Application has at most 6 constructor parameters; a step depends on no port and a download, writer, event or policy class on no step; the inline list of production files with disable S107 holds 19 entries and none in Work Items; all existing tests green with only construction sites and moves changed
```

```text
Today's code fails: WorkItemService exists with 21 parameters and an S107 pragma, and the S107 list holds 20 files; a leftover facade, a 7-parameter class, a back edge or an old key turns it red
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs\:1

Changed

```text
deleted
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:124

Migrated

```text
service locator asks IPortfolioFeatureRefresh
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Migrated

```text
split by class, assertions unchanged
```

##### Agreement

IWorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs\:1

Producer

Migrated

```text
split into ITeamWorkItemRefresh and IPortfolioFeatureRefresh with the same method signatures
```

IWorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamDataService\.cs\:1

Consumer

Migrated

```text
asks ITeamWorkItemRefresh in the same commit
```

IWorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:124

Consumer

Migrated

```text
asks IPortfolioFeatureRefresh in the same commit
```

##### Not applicable

reuse

```text
Remaining targets need no owner search: each new class file is CreateNew for a cluster whose source method is recorded as Replace above (no other type owns that refresh step); test files, harness registrations and rule lists are construction sites or ratchet entries that keep their owner
```

prefactoring

```text
Per file: IWorkItemService.cs, TeamDataService.cs, PortfolioUpdater.cs, WorkItemsModule.cs hold one top-level type each; WorkItemService.cs is deleted; test files change construction lines, mocks or comments, and their nested fixtures are not touched; the WorkItemServiceTest split is the slice own move commit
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
At most 6 constructor parameters in Work Items Application; successors acyclic from the two ports down; no WorkItemService or IWorkItemService type; inline two-way list of production files carrying disable S107
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkItemRefreshShapeArchUnitTest
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

```text
moved by git mv
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackTargetCapabilityArchUnitTest\.cs

Extend

```text
moved by git mv
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/FeatureSourceCapabilityTest\.cs

Create

```text
new home, namespace line only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/WriteBackTargetCapabilityTest\.cs

Create

```text
new home, namespace line only
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Flow metrics edge row, refresh glossary and role-name example say the split
```

ARCHITECTURE\.md

Extend

```text
section 4 module map says the two ports and their classes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationUnitTestPlacementTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TrackerIntegrationUnitTestPlacementTest|FullyQualifiedName~FeatureSourceCapabilityTest|FullyQualifiedName~WriteBackTargetCapabilityTest|FullyQualifiedName~IncrementalSourceCapabilityTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the placement test and the three capability tests
```

```text
The placement list names FeatureSourceCapabilityTest.cs and WriteBackTargetCapabilityTest.cs under Modules/TrackerIntegration/Application beside IncrementalSourceCapabilityTest.cs, and all three pass with no assertion changed; ADR-270 and ARCHITECTURE.md prose is reviewed, not tested
```

```text
Today's tree fails: the two files sit under Architecture with ArchUnit in their names
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

test\-placement

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationUnitTestPlacementTest\.cs\:159

Changed

```text
two placement pairs added
```

##### Agreement

None.

##### Not applicable

architectural_tests

```text
The placement test is the slice oracle; the docs are prose, verified by review and EXAMINE
```

reuse

```text
Pure file moves and prose; no code owner is created or extended
```

agreement

```text
No contract changes
```

prefactoring

```text
Per file: the two capability files move with git mv and keep their types; docs have no types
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

None.

##### Contract tests

None.

## ADRs

None.
