# Architecture brief: story\-6371\-s05c\-unit\-ports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
D-1 Two ports in Organisation set-up Contracts, IUnitReader (reads) and IUnitStore (writes), with adapters UnitReader and UnitStore in Modules/OrganisationSetup/Adapters/Persistence, scoped, registered in OrganisationSetupModule. Members are typed by role where the entity is needed (FindTeam, FindPortfolio) and take a UnitId where it is not (Exists, NameOf, Remove), so a Team id, a Portfolio id and a Feature id cannot be confused. Synchronous like the repository members. Rejected: per-role pairs (built only to be merged), async members (rewrites 47 call chains), a generic IUnitRepository of T (a renamed IRepository of T).
```

#### D2

```text
D-2 The ports grow by consumer need, slice by slice: S1 creates them with only what Organisation set-up needs; each later slice adds only the members its group needs.
```

#### D3

```text
D-3 Port public members carry no IQueryable, Expression, Func or Action. Condition lookups live inside the adapter and call the Expression members of the repositories, so they translate to a WHERE; the ports expose named members (TeamsStoredOnConnection, PortfoliosStoredOnConnection, AnyOnConnection) instead of conditions.
```

#### D4

```text
D-4 Target members: IUnitReader FindTeam(int), FindPortfolio(int) tracked as GetById; AllTeams(), AllPortfolios() as GetAll().ToList(); TeamIds(), PortfolioIds() id projections; Exists(UnitId); NameOf(UnitId) name projection; Summaries() id, name and DoneItemsCutoffDays projection; TeamsStoredOnConnection(int) and PortfoliosStoredOnConnection(int) untracked, materialised, with the connection AdditionalFieldDefinitions; AnyOnConnection(int); TeamCountsByConnection(), PortfolioCountsByConnection() column-level group counts; AllUnits() bare rows of both levels. IUnitStore Add(Team), Add(Portfolio), Remove(UnitId), SaveChanges(), ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity, Guid). Each is a delegation to the repository member it replaces with the loading shape its caller had.
```

#### D5

```text
D-5 The port rule: no production type reads or writes a Team or a Portfolio through IRepository<Team>, IRepository<Portfolio>, TeamRepository or PortfolioRepository, including through an inherited member of IPortfolioRepository. Only Program.cs, the repositories folder and the two adapters may. The four Forecasting files that use only the own named reads of IPortfolioRepository (TeamIdsOf, OneWithoutForecasts, AllIds, GetPortfolioIdsForTeam) stay; they are looked at in S05g. The IL scan must count a call to an inherited member as a dependency; the S1 oracle includes a fixture for it.
```

#### D6

```text
D-6 Concurrency and save scope are kept by delegation: UnitStore.ApplyConcurrencyTokenForEdit calls the same repository member, the token advances only on the human-edit path, LighthouseAppContext.SaveWithRetry is untouched, SaveChanges() is the scoped context save as Save() is today, and a queued delete resolves IUnitStore from the queue own scope. Ports key units by UnitId; no adapter or consumer adds a cache keyed by a bare id.
```

#### D7

```text
D-7 AnyOnConnection is an existence query (Any), and the connection delete check uses it. Deleting a connection that two or more Teams or Portfolios use answers the documented 409 instead of throwing from SingleOrDefault. This is the only intended behaviour difference; it ships in S1 as its own commit with its own test, separate from the move (maintainer answered yes).
```

#### D8

```text
D-8 IUnitDirectory stays and is re-implemented over IUnitReader in S1 with the same signature; removing it is not in scope.
```

#### D9

```text
D-9 Updater removal: callers of ITeamUpdater and IPortfolioUpdater call IUnitRefresh.TriggerUpdate(UnitId); both interfaces are deleted; TeamUpdater and PortfolioUpdater stay as the IUnitRefreshSteps implementations and are registered by their class in Program.cs and WorkItemsModule.
```

#### D10

```text
D-10 Moves separate from edits: in every slice, commit one adds port members and adapter code with adapter tests, commit two moves the consumers (injected type and call names only) and rewires their unit tests, commit three tidies. Existing unit-test classes of the moved consumers change with them (Mock of IRepository<Team|Portfolio> becomes Mock of IUnitReader or IUnitStore); rows a slice rewrites on a class listed in HostUsersStillToMove move to the service port or unit level where cheap.
```

#### D11

```text
D-11 Layers. Domain: Team, Portfolio, UnitId and WorkTrackingSystemOptionsOwner are unchanged and keep every decision about one unit data. Application and ports: IUnitReader answers found, absent (null) or empty list and never throws for an absent unit; IUnitStore.Remove of an absent unit is as the repository today; refusals stay in the existing services. Adapter: UnitReader and UnitStore hold the two repositories and translate UnitId to the level table; no business decision lives in them. Infrastructure: one scoped LighthouseAppContext, a failed save surfaces as the repository save does today; no new timeout, retry or recovery path.
```

#### D12

```text
D-12 Claim-to-checker. Port member equals the repository member it delegates to: no model (no shared state, protocol, concurrency or crash window is added); adapter tests with independent expectations and a seeded broad generator. Dependency law: IL-scan architecture tests, one fixture per way of depending (constructor, generic argument, lambda, async, inherited member). Token and save scope: unchanged code, existing tests. Liveness: no liveness claim, the refresh trigger is the same enqueue on the same instance. No Quint, TLA+ or Agda model is needed; nothing here was executed by DESIGN.
```

#### D13

```text
D-13 Test substrate: runner dotnet test (NUnit, ArchUnitNET 0.13.5, Mono.Cecil through IlDependencies, Moq, Microsoft.EntityFrameworkCore sqlite in memory as FeaturesWithReferenceIdsRelationalTest); no new package. Default per-test budgets apply; no derogation requested. No property-testing library exists in the test project: the broad law uses a seeded System.Random generator with the seed in the failure message; shrinking is not available and is not simulated.
```

### Constraints

#### K1

```text
Behaviour-free: same rows, order, loaded data, tracked or untracked state, concurrency-token checks and save scope for every caller. The one exception is the connection delete answering 409 instead of a server error when two or more units use the connection.
```

#### K2

```text
Input bounds: unit ids are integers per level; UnitId.Level is only Team or Portfolio (any other level makes UnitId.Role throw); there is no bound on the number of units and none is introduced; no schema change, no migration, no route or response change.
```

#### K3

```text
Port public members take and return no IQueryable, Expression, Func or Action; returned collections are materialised (IReadOnlyList or IReadOnlyDictionary).
```

#### K4

```text
Ratchet lists (RepositoryLeakRatchetArchUnitTest, PlatformLaneBoundariesArchUnitTest TheLanesEdgesIntoServices, PlatformLaneMembership, per-module boundary lists) only shrink; the GetAllByPredicate allow-list goes from 12 to 9 entries.
```

#### K5

```text
Out of scope: the four Forecasting files that use only IPortfolioRepository own named reads, Delivery repositories, RecordableDeliveries, connection ports and making GetAllByPredicate protected.
```

#### K6

```text
Tests: new scenarios start at the application-service port or are architecture and adapter tests; no host test is added; no nWave scenario tags; time is FakeLighthouseClock where a clock is used.
```

### Reuse

IUnitRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IUnitRefresh\.cs\:1

Reuse

```text
Already offers TriggerUpdate(UnitId) with the same effect as the two updater interfaces
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Reuse

```text
The new architecture rules reuse its inline-list comparison and IL dependency scan instead of a second scanner
```

IUnitDirectory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitDirectory\.cs\:1

Reuse

```text
Kept as is (no consumer); IUnitReader is not merged into it because it answers views, not entities, and is async
```

### Impact

None.

### Agreement

IUnitReader and IUnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Producer

Migrated

```text
Producer is the new adapter pair over the existing repositories; the unit tables had no other port
```

IUnitReader and IUnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:1

Consumer

Migrated

```text
Consumer moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader in S2; the other 46 consumers are recorded in their slices
```

IRepository\<T\> for other entities

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:1

Producer

UnchangedCompatible

```text
Unchanged; used by the adapters and by other entity types
```

IUnitRefresh\.TriggerUpdate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Background\/UnitUpdater\.cs\:1

Producer

UnchangedCompatible

```text
Unchanged; becomes the only trigger for unit refreshes when the two updater interfaces are deleted in S5
```

### Not applicable

contract_tests

```text
Producer and every consumer sit in one deployable and change in the same commits, and no wire or persisted data changes; the architecture rules and consumer tests are the primary oracle
```

### Boundaries

```text
Architecture rules that read the compiled production assembly (Mono.Cecil IL scan, as RepositoryLeakRatchetArchUnitTest does) and adapter tests that call IUnitReader and IUnitStore directly on SQLite in memory; consumers are reached through their existing public ports, which do not change
```

#### Driven ports

```text
IUnitReader (Modules/OrganisationSetup/Contracts)
```

```text
IUnitStore (Modules/OrganisationSetup/Contracts)
```

```text
IUnitRefresh (Modules/WorkItems/Contracts, existing)
```

```text
Every consumer in every module and in API depends on IUnitReader/IUnitStore in Organisation set-up Contracts; the adapters UnitReader and UnitStore in Organisation set-up Adapters/Persistence depend on the existing TeamRepository and PortfolioRepository (through IRepository<Team> and IPortfolioRepository), which depend on LighthouseAppContext; Models kernel (Team, Portfolio, UnitId) is at the bottom. Only Program.cs, the repositories folder and the two adapters may name a unit repository.
```

#### Failures

##### B1

```text
Delete of a connection used by two or more Teams or two or more Portfolios
```

Refusal

```text
HTTP 409 Conflict with the message that the connection is used by one or more teams or portfolios, instead of an unhandled exception
```

### Observations

```text
What a caller reads from IUnitReader or IUnitStore: the unit rows (same entities, order, loaded includes, tracked or untracked state as the repository member it replaces), the ids, names and counts, existence by UnitId, and the saved result
```

Team\, Portfolio\, IReadOnlyList\, IReadOnlyDictionary\, bool\, string\, Task

```text
Which repository member or SQL statement produced the rows; the observation cannot tell a delegation from a re-implementation that returns the same rows
```

### Equality

a port member and the repository member it replaces

```text
Two answers are equal when they hold the same units (same level and number), in the same order, with the same loaded connection data and the same tracked or untracked state, for the same stored rows; compared on a seeded set that includes a Team, a Portfolio and a Feature with the same number
```

### Constructors

UnitReader and UnitStore

UnitReader\(IRepository\<Team\>\, IPortfolioRepository\) \: IUnitReader\; UnitStore\(IRepository\<Team\>\, IPortfolioRepository\) \: IUnitStore\; both scoped\, registered in OrganisationSetupModule

### Laws

#### L1

```text
For every stored set of Teams and Portfolios, each IUnitReader member answers equal (as defined) to the repository member it delegates to, and Exists, NameOf and Remove address only the table of the UnitId level
```

Refinement

Adapter

Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

##### Treatment

Broad

###### Generator

```text
Seeded sets of 0 to 20 Teams and 0 to 20 Portfolios with ids drawn from an overlapping range, some on the same connection, plus 0 to 20 Features sharing those numbers
```

40 units and 20 Features per case\, at most 200 cases

System\.Random seeded per case from a printed base seed\; the seed is in the failure message for replay

###### Must include

```text
a Team and a Portfolio with the same number
```

```text
two Teams on one connection
```

```text
an empty store
```

None.

```text
Not available: the test project has no property-testing library; the failure prints the seed and the case index, shrinking is not simulated
```

```text
Expected answers built from the seed in a dictionary keyed by UnitId, not from the repositories
```

```text
An adapter that looks a Portfolio up in the Team table, or answers AnyOnConnection with SingleOrDefault, fails the overlapping-number and two-Teams cases
```

##### Evidence

None.

#### L2

```text
No production type except Program.cs, the repositories folder and the two adapters depends on IRepository<Team>, IRepository<Portfolio>, TeamRepository or PortfolioRepository, an inherited-member call through IPortfolioRepository included; IUnitReader and IUnitStore public members name no IQueryable, Expression, Func or Action
```

Invariant

Application

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

##### Treatment

Finite

###### Cases

```text
constructor parameter
```

```text
generic argument of GetRequiredService
```

```text
lambda
```

```text
async method
```

```text
inherited member called through IPortfolioRepository
```

```text
A structural property of compiled IL over a finite set of ways of depending; one fixture per way, and the real assembly scan
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
After the change no consumer can read a unit table by an ad-hoc condition or write a unit except through IUnitStore
```

```text
A caller builds a query or a whole-table read on Team or Portfolio, or a second writer bypasses the token and save scope
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

```text
UnitId of level Team or Portfolio and integer ids; a UnitId of another level reaches Role and throws as today
```

UnitReader and UnitStore\, built by the container

the 47 production consumers named in the slices

```text
the architecture guard lists no dependent and the existing consumer tests stay green
```

```text
reflection, a service locator resolving the repository by a non-literal type, and a new generic IRepository<T> helper called with a unit repository; the guard names the concrete repositories and closed generic uses, the remaining bypass is owned by the crafter of any later change to Program.cs
```

### States

Admitted

```text
Team and Portfolio rows read and written through the ports with the repository semantics of today
```

Organisation set\-up

Excluded

```text
A production type outside Program.cs, the repositories folder and the two adapters holding a unit repository; a port member that takes a condition
```

Organisation set\-up

Unknown

```text
The four Forecasting files that use only IPortfolioRepository own named reads
```

S05g

### Models

None.

### Closure

```text
unit ports
```

Safety

Pass

DesignedNotBuilt

```text
The guard excludes the dependency by IL scan once built; port signatures exclude the banned types by test
```

##### Evidence

None.

```text
unit ports
```

Inhabitation

Pass

DesignedNotBuilt

```text
UnitReader and UnitStore are built from the two existing registered repositories; adapter tests build them on SQLite in memory
```

##### Evidence

None.

```text
unit ports
```

PublicReachability

Pass

DesignedNotBuilt

```text
Each consumer constructor receives the port from the container (OrganisationSetupModule registration) and reaches the adapter and the existing repositories; the architecture tests and the consumer test classes name the stimuli
```

##### Evidence

None.

```text
unit ports
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: the refresh trigger is the same enqueue call on the same registered instance and no scheduling, retry or fairness assumption is added
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: a Team id, a Portfolio id and a Feature id never need to be told apart; negated: they collide
```

```text
Each answer addresses the table of its level
```

```text
none
```

```text
A lookup answering from the wrong table
```

```text
FindTeam(int) and FindPortfolio(int) take a bare int, typed by name; a caller passing a Feature id still compiles
```

S05c crafter

#### Y2

Stressor

```text
Assumption: id-only callers are cheap; negated: they read whole unit graphs
```

```text
RefreshLogService and report owner rows keep their column-level reads
```

```text
none
```

```text
AllTeams() used where only ids or summaries are needed
```

```text
Cost is not visible to a behaviour test; the adapter test asserts the statement for TeamIds reads no included table
```

S05c crafter

#### Y3

Stressor

```text
Assumption: the token advances only on the human-edit path; negated: a system save advances it
```

```text
Concurrent human edits still answer 409
```

```text
none
```

```text
A token advanced by SaveChanges or a background save
```

```text
None added: ApplyConcurrencyTokenForEdit is a one-line delegation
```

Organisation set\-up

#### Y4

SinglePointOfFailure

```text
UnitReader and UnitStore are the single address of the unit tables
```

```text
Every consumer answer
```

```text
An adapter defect fails every consumer test that runs through it
```

```text
A silent wrong answer
```

```text
Adapter tests with independent expectations
```

Organisation set\-up

#### Y5

Bypass

```text
Generic helpers over IRepository<TUnit> and a scope-resolved IRepository<Team> hide the repository from a text search
```

```text
The guard result
```

```text
none
```

```text
A hidden generic path to the unit tables
```

```text
Generic helpers are replaced by UnitId dispatch in S1 and S5; the guard fixtures include a generic argument case
```

S05c crafter

#### Y6

Stressor

```text
Second stressor set: the change lands while a later Epic makes Team and Portfolio one Unit entity
```

```text
Consumer answers
```

```text
Adapters and typed finders change
```

```text
Consumers change
```

```text
None: consumers depend only on the ports
```

Organisation set\-up

#### Y7

Stressor

```text
Second stressor set: a queued delete runs in a separate scope
```

```text
Delete removes the unit and publishes UnitDeleted once
```

```text
none
```

```text
A store from another scope
```

```text
IUnitStore is scoped and resolved from the queue scope as the repository is today; walked, not executed
```

Organisation set\-up

### Architectural tests

#### T1

```text
No Organisation set-up Application type and not WorkTrackingSystemConnectionController depends on a unit repository; both ports exist with no IQueryable, Expression, Func or Action in a public signature; an inherited-member call counts as a dependency
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupReadsUnitsThroughThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OrganisationSetupReadsUnitsThroughThePortsArchUnitTest"
```

#### T2

```text
No Flow metrics type depends on a unit repository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsReadsUnitsThroughThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.FlowMetricsReadsUnitsThroughThePortsArchUnitTest"
```

#### T3

```text
No Reports, Refinement or Promises type, no Platform demo-data or update-queue naming type, no FeatureListOwners, seeder or Delivery controller depends on a unit repository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OtherModulesReadUnitsThroughThePortsArchUnitTest"
```

#### T4

```text
No API type depends on a unit repository
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApiReadsUnitsThroughThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.ApiReadsUnitsThroughThePortsArchUnitTest"
```

#### T5

```text
Over the whole production assembly only Program, the repositories folder and the two adapters depend on a unit repository; no type named ITeamUpdater or IPortfolioUpdater exists; only UnitUpdater triggers a refresh-steps type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.NoOneReachesTheUnitTablesExceptThePortsArchUnitTest"
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Create

```text
New read port; no existing type owns reads of both unit levels without IQueryable or Expression (IUnitDirectory returns views and is async)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitStore\.cs

Create

```text
New write port for Add, Remove, SaveChanges and the concurrency token; no existing port offers writes by role
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Create

```text
Adapter by delegation to TeamRepository and PortfolioRepository; keeps their includes, tracking and order; the only holder of the connection lookups
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

Create

```text
Adapter by delegation to the repositories for Add, Remove (cascade of Team FeatureWork kept), SaveChanges and ApplyConcurrencyTokenForEdit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsage\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Inline allow-list loses ConnectionSaveService, WorkTrackingSystemConnectionUsage and ReportOwnerLookup entries as their queries move into the adapter (12 to 9); lists only shrink
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupReadsUnitsThroughThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OrganisationSetupReadsUnitsThroughThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.WorkTrackingSystemConnectionControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.OneStructure"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitRepositoryRecognition\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStoreTest\.cs

None.

None.

#### Public oracle

```text
dotnet test the OrganisationSetupReadsUnitsThroughThePortsArchUnitTest class (an IL scan of the production assembly), then the UnitReaderTest and UnitStoreTest adapter classes on SQLite in memory, then the WorkTrackingSystemConnectionControllerTest delete rows
```

```text
The scan lists no Organisation set-up Application type and not WorkTrackingSystemConnectionController as dependent on a unit repository; IUnitReader and IUnitStore exist with no IQueryable, Expression, Func or Action in a public signature; each adapter member returns the seeded rows (a Team, a Portfolio and a Feature with number 7 stay apart); AnyOnConnection is true when two Teams use the connection and the delete answers 409
```

```text
Injecting IRepository<Team> back into UnitDirectory, calling GetById through IPortfolioRepository in UnitLifecycleService, answering AnyOnConnection with SingleOrDefault, or looking a Portfolio up in the Team table, each turns a named test red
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

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

CreateNew

```text
New read port; no existing type owns reads of both unit levels without IQueryable or Expression (IUnitDirectory returns views and is async)
```

IUnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitStore\.cs\:1

CreateNew

```text
New write port for Add, Remove, SaveChanges and the concurrency token; no existing port offers writes by role
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

CreateNew

```text
Adapter by delegation to TeamRepository and PortfolioRepository; keeps their includes, tracking and order; the only holder of the connection lookups
```

UnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:1

CreateNew

```text
Adapter by delegation to the repositories for Add, Remove (cascade of Team FeatureWork kept), SaveChanges and ApplyConcurrencyTokenForEdit
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

WorkTrackingSystemConnectionUsage

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsage\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

UnitDirectory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

UnitLifecycleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

UnitSettingsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Extend

```text
Inline allow-list loses ConnectionSaveService, WorkTrackingSystemConnectionUsage and ReportOwnerLookup entries as their queries move into the adapter (12 to 9); lists only shrink
```

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Changed

```text
New read port; no existing type owns reads of both unit levels without IQueryable or Expression (IUnitDirectory returns views and is async)
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitStore\.cs\:1

Changed

```text
New write port for Add, Remove, SaveChanges and the concurrency token; no existing port offers writes by role
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Changed

```text
Adapter by delegation to TeamRepository and PortfolioRepository; keeps their includes, tracking and order; the only holder of the connection lookups
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:1

Changed

```text
Adapter by delegation to the repositories for Add, Remove (cascade of Team FeatureWork kept), SaveChanges and ApplyConcurrencyTokenForEdit
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsage\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (module registration for OrganisationSetupModule); behaviour kept; the connection delete check also uses AnyOnConnection
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Changed

```text
Inline allow-list loses ConnectionSaveService, WorkTrackingSystemConnectionUsage and ReportOwnerLookup entries as their queries move into the adapter (12 to 9); lists only shrink
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file, each holds one top-level type: ConnectionSaveService, WorkTrackingSystemConnectionUsage (one private nested record, not a second type), UnitDirectory, UnitLifecycleService, UnitSettingsService, OrganisationSetupModule, WorkTrackingSystemConnectionController, RepositoryLeakRatchetArchUnitTest (fixtures live in a separate namespace block of the same file and are not touched); nothing to split. The new ports and adapters are new code, one type per file. The move-then-edit order is a commit order inside the slice, not a preserving prefactoring of existing code.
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

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleOverTimeSeriesQuery\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PortfolioFeaturesRefreshedMetricsInvalidationHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsReadsUnitsThroughThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.FlowMetricsReadsUnitsThroughThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.FlowMetrics"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitRepositoryRecognition\.cs

None.

None.

#### Public oracle

```text
dotnet test the FlowMetricsReadsUnitsThroughThePortsArchUnitTest class, then the Flow metrics unit-test namespace
```

```text
The scan lists no Flow metrics type dependent on a unit repository; the eleven handler and query test classes and the numbers-stay-the-same acceptance test pass unchanged in meaning
```

```text
Re-injecting IRepository<Team> into WithinSleRecordingHandler fails the scan and names it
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

OverTimeFillTarget

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

WithinSleOverTimeSeriesQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleOverTimeSeriesQuery\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

BlackoutConfigurationChangedMetricsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

BlockedCountSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

DemoPercentilesBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

PercentilesOverTimeRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

PortfolioFeaturesRefreshedMetricsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PortfolioFeaturesRefreshedMetricsInvalidationHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

ProcessBehaviorRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

TeamDataRefreshedTeamMetricsUpdateHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

WithinSleRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:1

Extend

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

##### Impact

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleOverTimeSeriesQuery\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlackoutConfigurationChangedMetricsInvalidationHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/PortfolioFeaturesRefreshedMetricsInvalidationHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/TeamDataRefreshedTeamMetricsUpdateHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/WithinSleRecordingHandler\.cs\:1

Migrated

```text
Moves from IRepository<Team> and IRepository<Portfolio> to IUnitReader (FindTeam, FindPortfolio, TeamIds, PortfolioIds); read-only, behaviour kept
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file, each of the 11 Flow metrics files holds one top-level type; nothing to split; no preserving move precedes the consumer move.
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

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/PortfolioReportMetricSeries\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SizingLogCommands\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UpdateQueue\/UpdateTaskNaming\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/CategoryListNormalisationSeeder\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

Extend

```text
TheLanesEdgesIntoServices loses or moves the entries of UpdateTaskNaming and DemoDataService as their edge goes to Organisation set-up Contracts; lists only shrink
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OtherModulesReadUnitsThroughThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.Reports"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.Refinement"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.Promises"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Platform"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Services.Implementation.Seeding"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.DeliveriesControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.DeliveryRulesControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.DeliverySourcesControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitRepositoryRecognition\.cs

None.

None.

#### Public oracle

```text
dotnet test the OtherModulesReadUnitsThroughThePortsArchUnitTest class, then the Reports, Refinement, Promises, Platform, Seeding and Delivery controller test classes
```

```text
The scan lists none of the 13 listed types as dependent on a unit repository; their test classes pass; the two Platform edges leave the lane edges list
```

```text
Re-injecting IRepository<Portfolio> into DeliveryRulesController or DemoDataService fails the scan and names the type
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

ReportOwnerLookup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

TeamReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

PortfolioReportMetricSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/PortfolioReportMetricSeries\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

RefinementViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

SizingLogCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SizingLogCommands\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

DeliveryForecastPublishingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

UpdateTaskNaming

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UpdateQueue\/UpdateTaskNaming\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

FeatureListOwners

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

CategoryListNormalisationSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/CategoryListNormalisationSeeder\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

PlatformLaneBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:1

Extend

```text
TheLanesEdgesIntoServices loses or moves the entries of UpdateTaskNaming and DemoDataService as their edge goes to Organisation set-up Contracts; lists only shrink
```

##### Impact

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportOwnerLookup\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/PortfolioReportMetricSeries\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SizingLogCommands\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UpdateQueue\/UpdateTaskNaming\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/CategoryListNormalisationSeeder\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader (and IUnitStore for demo data); behaviour kept; members added to the port only as this group needs them
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:1

Changed

```text
TheLanesEdgesIntoServices loses or moves the entries of UpdateTaskNaming and DemoDataService as their edge goes to Organisation set-up Contracts; lists only shrink
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: the 13 consumers and PlatformLaneBoundariesArchUnitTest each hold one top-level type (private nested records in DemoDataService, SizingLogCommands, DeliveriesController and CategoryListNormalisationSeeder are nested, not variants of a sum type); nothing to split.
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

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/SuggestionsController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
ApiTypesThatDependOnARepository loses the types that depend on no other repository after the move; lists only shrink
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApiReadsUnitsThroughThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.ApiReadsUnitsThroughThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.TeamControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.PortfolioControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.ForecastControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.SuggestionsControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.TeamMetricsControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.PortfolioMetricsControllerTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitRepositoryRecognition\.cs

None.

None.

#### Public oracle

```text
dotnet test the ApiReadsUnitsThroughThePortsArchUnitTest class, then the controller test classes of the touched controllers
```

```text
No API type depends on a unit repository; token handling rows of TeamControllerTest and PortfolioControllerTest and the controller tests pass; the ApiTypesThatDependOnARepository list lost exactly the types that depend on no other repository
```

```text
Re-injecting IRepository<Team> into TeamController or calling ApplyConcurrencyTokenForEdit on a repository from it fails the scan or the token row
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

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

DemoController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

ForecastController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

ForecastRealityCheckController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

SuggestionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/SuggestionsController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Extend

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Extend

```text
ApiTypesThatDependOnARepository loses the types that depend on no other repository after the move; lists only shrink
```

ApiHelpers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Extend

```text
The generic helper keeps other entity types; Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

##### Impact

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastRealityCheckController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/SuggestionsController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Migrated

```text
Moves from the unit repositories to IUnitReader and IUnitStore (token handling by delegation); the generic helper keeps other entity types and Team and Portfolio call sites use IUnitReader variants; behaviour kept
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Changed

```text
ApiTypesThatDependOnARepository loses the types that depend on no other repository after the move; lists only shrink
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: the 12 API files each hold one top-level type (ForecastController nests two public input classes, which stay nested); nothing to split.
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

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Background\/UnitUpdater\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/ConnectionFetchShapeChangedUpdateTriggerHandler\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/ITeamUpdater\.cs

Extend

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/IPortfolioUpdater\.cs

Extend

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
The two interface names leave the membership list
```

ARCHITECTURE\.md

Extend

```text
Section 4 Organisation set-up row, section 6 allow-list count, section 7 and 8 lines record the ports
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Decision 1 Organisation set-up row and open-host edge record units reached through IUnitReader and IUnitStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.NoOneReachesTheUnitTablesExceptThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.WorkItems"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Services.Implementation.BackgroundServices.Update"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.Forecasting.Application.Policies"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.OneStructure"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UnitRepositoryRecognition\.cs

None.

None.

#### Public oracle

```text
dotnet test the NoOneReachesTheUnitTablesExceptThePortsArchUnitTest class, then the Work Items, update-pipeline, Forecasting policy, Organisation set-up unit and OneStructure acceptance tests
```

```text
Over the whole production assembly only Program, the repositories folder and the two adapters depend on a unit repository; no ITeamUpdater or IPortfolioUpdater type exists; callers verify TriggerUpdate(UnitId) on IUnitRefresh; existing refresh tests pass
```

```text
Adding GetRequiredService of IRepository<Team> anywhere, or restoring ITeamUpdater, fails the guard naming the type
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

UnitUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Background\/UnitUpdater\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

RefreshLogService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

ConnectionFetchShapeChangedUpdateTriggerHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/ConnectionFetchShapeChangedUpdateTriggerHandler\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

TeamDeletedForecastRetriggerHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

WorkItemsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

ITeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/ITeamUpdater\.cs\:1

Replace

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

IPortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/IPortfolioUpdater\.cs\:1

Replace

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

PlatformLaneMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs\:1

Extend

```text
The two interface names leave the membership list
```

UnitSettingsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

DemoController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs\:1

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

Persistence

ARCHITECTURE\.md\:1

Extend

```text
Section 4 Organisation set-up row, section 6 allow-list count, sections 7 and 8 lines record the ports
```

Organisation set\-up

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
Decision 1 Organisation set-up row and open-host edge record units reached through IUnitReader and IUnitStore
```

##### Impact

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Background\/UnitUpdater\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/ConnectionFetchShapeChangedUpdateTriggerHandler\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Migrated

```text
Moves the refresh pipeline from the unit repositories to IUnitReader and IUnitStore, and the updater callers and registrations from ITeamUpdater and IPortfolioUpdater to IUnitRefresh; behaviour kept
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/ITeamUpdater\.cs\:1

Changed

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Update\/IPortfolioUpdater\.cs\:1

Changed

```text
Interface deleted; its single member TriggerUpdate(int) is replaced by IUnitRefresh.TriggerUpdate(UnitId)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs\:1

Changed

```text
The two interface names leave the membership list
```

doc

ARCHITECTURE\.md\:1

Changed

```text
Section 4 Organisation set-up row, section 6 allow-list count, section 7 and 8 lines record the ports
```

doc

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
Decision 1 Organisation set-up row and open-host edge record units reached through IUnitReader and IUnitStore
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Migrated

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DemoController\.cs\:1

Migrated

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Migrated

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Migrated

```text
Only the updater line changes: ITeamUpdater and IPortfolioUpdater fields become one IUnitRefresh and TriggerUpdate(UnitId) is called; behaviour kept
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: each touched file holds one top-level type (WorkItemService has private nested records only); Program.cs is top-level statements; the two updater interfaces are deleted whole; ARCHITECTURE.md and the ADR are documents; nothing to split.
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
