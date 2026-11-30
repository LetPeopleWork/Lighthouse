# Architecture brief: story\-6735\-s05h\-b\-small\-table\-ports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, unchanged: ports-and-adapters with classes. Each table gets one persistence role named after what its callers do: a Reader when callers only read, a Store when a caller also writes. A port holds exactly the members its callers use today: no IQueryable, Expression, Func, no GetAllByPredicate, no GetById, no Exists. Context map: Work items (RefreshLog) and Access (UserProfile, ApiKeyPermission); no new context, edge, term or domain event; ADR-270 unchanged.
```

#### D2

```text
Ports. S1: IRefreshLogStore in Modules/WorkItems/Application with Add(RefreshLog), Remove(RefreshLog), Task Save(), IReadOnlyList<RefreshLog> GetAll(), IReadOnlyList<RefreshLog> HistoryOf(RefreshType type, int entityId) newest first (ExecutedAt descending, then Id descending), IReadOnlyList<RefreshLog> AllOf(RefreshType type, int entityId); caller RefreshLogService only. S2: IUserProfileReader in Modules/Access/Application with IReadOnlyList<UserProfile> GetAll(); callers ApiKeyService and ApiKeyOwnerReconciliationSeeder. IApiKeyPermissionStore in Modules/Access/Application with IReadOnlyList<ApiKeyPermission> GetAll(), void Add(ApiKeyPermission), Task Save(); caller ApiKeyService only. RefreshLogSeeder is not a caller: it reaches the table only through IRefreshLogService.
```

#### D3

```text
Adapters are plain sealed classes over LighthouseAppContext, in Modules/WorkItems/Adapters/Persistence (RefreshLogStore, next to DefaultSizeGuessStore) and in a new Modules/Access/Adapters/Persistence (UserProfileReader, ApiKeyPermissionStore). They do not inherit RepositoryBase, so GetByPredicate(Func) does not return on the adapter. Reads stay tracked (no AsNoTracking) because RefreshLogService removes the rows it read and ApiKeyService reads profiles tracked today. Each Save is SaveChangesAsync on the request scoped LighthouseAppContext, never a per-table save. Registration moves into AddWorkItems and AddAccess; Program.cs loses the three IRepository<X> lines, one per table, in the slice that moves the table.
```

#### D4

```text
Order has one owner. The old RefreshLogService ordered the history itself (ExecutedAt descending, then Id descending) and relied on that order to keep the newest row that recorded findings. That order moves into IRefreshLogStore.HistoryOf and the service stops ordering the history, so no second decider exists. GetRefreshLogs keeps its own OrderByDescending(ExecutedAt) over GetAll as today. GetAll and AllOf promise no order.
```

#### D5

```text
All-or-nothing creation of a restricted API key stays as it is. ApiKeyService keeps the transaction, the execution strategy and the forget-what-failed step on its own LighthouseAppContext; the permission store is registered scoped over the same LighthouseAppContext instance, so its Save joins that transaction and the Entry(permission) detach still reaches the rows the store tracked. The store has no transaction and no rule. The slice proves it by running the real failure on SQLite and on Postgres (the retrying strategy of Postgres is where a second context would break it).
```

#### D6

```text
IUserProfileLookup (FindBySubjectAsync, one row, AsNoTracking) is a different question and stays; it is not extended, because the reader answers a tracked whole-table read. ICurrentUserProfileService owns creating and updating profiles and is not a caller of the generic repository. IApiKeyRepository (which inherits IRepository<ApiKey>) stays in ApiKeyService and the seeder; narrowing it belongs to the later role-interface Story. The old RefreshLogRepository, UserProfileRepository and ApiKeyPermissionRepository classes and their IRepository<X> registrations are deleted, each in a move commit separate from the edit commit of its slice.
```

#### D7

```text
Ratchet: one rule class per slice under Lighthouse.Backend.Tests/Architecture/SmallTablePorts, each with an EMPTY allow-list from its own slice on, one rule test per table. Rule: no production type outside the composition root (Program) and Services.Implementation.Repositories depends on IRepository<X> for the slice table, through a constructor parameter, a field or a generic argument of a call in a method body. The shared engine SmallTablePortsRule and SmallTablePortsFixtures from feature A are reused unchanged. The only existing list that shrinks is RepositoryLeakRatchetArchUnitTest.FilesThatCallGetAllByPredicate (S1: 13 to 12). After S2 the three tables are guarded; TerminologyEntry stays outside until its own later feature.
```

#### D8

```text
Layer algebra. Domain: RefreshLog (generated Id, Type, EntityId, ExecutedAt, Findings), UserProfile, ApiKeyPermission (generated Id, ApiKeyId): unchanged, no new state or transition. Application: a port call returns a list or completes (Save); no new refusal or retry outcome; refusals from the database still surface as the exception they surface as today. Adapter: a filtering read sends WHERE on type and entity id (and ORDER BY for HistoryOf) to SQLite and Postgres and returns the rows a filter over GetAll gives; GetAll returns every stored row; Save is one SaveChangesAsync unit of work. Infrastructure: no new timeout, partial-failure or recovery path; the one failure window (permission rows refused after the key is saved) is the existing transaction in ApiKeyService.
```

#### D9

```text
Claim-to-checker. No formal model (Quint 0.33.1 and java are present; TLC is not installed and none is needed). No model for the moved reads and writes: no shared state between actors, no multi-step protocol and no crash window is added by the move. No model for the all-or-nothing create: the transaction protocol is unchanged and sits in ApiKeyService; the move adds one hop whose only obligation is to use the same context instance, a wiring fact that an executable run of the real failure on both providers falsifies. Each claim is checked by an executable test: filter, order and Save by the provider parity class per slice, the dependency law by the per-slice ArchUnit class, the create by the existing all-or-nothing test plus its Postgres twin. Liveness: not applicable, synchronous bounded request code. Nothing is claimed as model-checked.
```

#### D10

```text
Types. Strength is the C# compiler plus ArchUnit IL rules, no proof assistant. Construction safety: a caller can only be built with the port, whose members cannot express a whole-table predicate. Representable but not excluded by type: a caller that injects the concrete adapter (adapters are not registered under their class and the rule counts any type outside Adapters/Persistence), and a raw LighthouseAppContext in a caller (ApiKeyService still holds one for its transaction, unchanged and out of scope). Property-based testing: not applicable; every read is on a finite domain of written-out rows, and a generator would add no case the examples lack.
```

### Constraints

#### K1

```text
Behaviour-free: same answers, same rows written, same refresh-log order, same API responses; routes, DTOs, UI, schema, migrations and usage-data events unchanged. Existing tests keep their assertions; only lines that name the old repository type (a mock, a registration) change. A test that cannot keep its assertion signals a behaviour change: stop and report.
```

#### K2

```text
Scope out: TerminologyEntry and TerminologyService (later feature, after Epic 6474 feature C); everything feature A moved; Team, Portfolio and connection repositories (RefreshLogService keeps IRepository<Team> and IRepository<Portfolio>); IApiKeyRepository and other role interfaces that inherit IRepository<T>; changing GetByPredicate or Exists; compare-and-set; any API, DTO, UI or usage-data change.
```

#### K3

```text
Input bounds: no key bound is added or narrowed. RefreshLog lookups take a RefreshType and an entity id (int) with no declared range beyond the column types; entity ids of removed entities are legal and match no row. GetAll and AllOf promise no order; HistoryOf promises ExecutedAt descending then Id descending. UserProfile and ApiKeyPermission are read whole as today. No input is generated: every case is a written-out row set.
```

#### K4

```text
Test time: default budgets, no derogation. Each slice adds one ArchUnit class (IL read, run with env DOTNET_GCHeapHardLimit=0x300000000, never two heavy architecture runs at once, dotnet build-server shutdown afterwards) and one provider parity class (SQLite plus SharedPostgresContainer, Docker needed). Fast loop inside a slice: Test-Fast.ps1 plus the slice oracle by name. No scenario tags. A scenario at an application-service port uses ServicePortHarness; a host starts only as a named skeleton or wire contract. Every law case an oracle must discharge has a positive observable case in the slice that lists it; no case is listed that the port has no path for.
```

#### K5

```text
Commit shape: moves (registrations, harness lines, deleting the old repository class) separate from edits (port, adapter, caller). Comments are rare and say the reason in plain words.
```

#### K6

```text
Consequential edits outside the oracle and its supports, made by the crafter in the same commit and checked by the candidate review (the host decisions of feature A apply): set-up lines of existing tests that name the old repository (RefreshLogServiceTest, ApiKeyServiceTest, ApiKeyOwnerReconciliationSeederTests, ApiKeyServiceCreatesAllOrNothingTest harness, UnitServicesAsTheProductBuildsThem, TeamMetricsFollowTheTeamRefreshTest, ForecastRoundsKeepTheirRefreshLogEntryTest including its read through GetRequiredService<IRepository<RefreshLog>>); the deleted repository lines in PlatformLaneUnitTestPlacementTest; the new port and adapter type names in the membership maps (WorkItemsMembershipArchUnitTest, AccessAndLicensingMembership with a persistence list for Access, and the Access layout and published-contract tests that fail on an unlisted type); PortGivensGuardTest finds every I*Store port by name; and, in S2 only if the architecture class reports it stale, the ApiKeyService edge to IRepository`1 in AccessModuleBoundariesArchUnitTest (calls on IApiKeyRepository may keep that edge alive). Ruling on the seeder: S2 adds Lighthouse.Backend.Services.Implementation.Seeding.ApiKeyOwnerReconciliationSeeder to OtherOutsideTypesReachingTheApplication in AccessModuleBoundariesArchUnitTest, with an inline plain-language reason (the start-up seeder reads user profiles through Access until it moves into Access itself). Why: the seeder lives outside Access and needs the new IUserProfileReader; moving the reader to Access Contracts does not avoid the edge, because the Access boundary rule covers both Application and Contracts. This follows the existing entries FeatureListService and VoterIdentityResolver. The list grows by one for this reason only; remove the entry when the seeder moves into Access itself, which is outside this Story.
```

#### K7

```text
Before S2 starts, re-check origin/main for Epic 6474 changes to ApiKeyService, ApiKeyServiceCreatesAllOrNothingTest, the seeder and Program.cs registration lines, and re-read them; S2 changes constructor parameters and the registration lines only.
```

#### K8

```text
Two slices only, by maintainer decision on 2026-11-30: S1 is the design's B1 (refresh log, Work items context), S2 is the design's B3 (user-profile reader and API-key-permission store, Access context)
```

#### K9

```text
Ports are named after what the caller does; a port that only reads is a Reader, one that also writes is a Store. Reads stay tracked and run in the database
```

#### K10

```text
Context map: Work items (RefreshLog) and Access (UserProfile, ApiKeyPermission); no new term, concept, edge or domain event; no UI surface; ADR-270 unchanged, ARCHITECTURE.md section 4 and 8 change at finalize
```

#### K11

```text
DEVOPS: no material platform risk; usage-data event N/A because behaviour-free; rollback is a revert of the slice commits
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producers and consumers of the new ports sit in one deployable and change in the same commit as their callers; no wire format, schema, persisted data or release schedule changes, so the primary oracle covers them.
```

### Boundaries

```text
Existing public ports: IRefreshLogService (S1), IApiKeyService and the seeder Seed (S2); the new ports for the provider tests
```

#### Driven ports

```text
IRefreshLogStore (RefreshLogStore), IUserProfileReader (UserProfileReader), IApiKeyPermissionStore (ApiKeyPermissionStore), each a plain adapter over LighthouseAppContext
```

```text
Callers depend inward on Application ports; adapters in Adapters/Persistence depend on the context; no production type outside the composition root and the persistence adapters depends on IRepository<X> for the slice tables
```

#### Failures

##### B1

```text
A new production type injects IRepository<X> for a slice table
```

Refusal

```text
The slice ArchUnit class fails and names the full type name
```

##### B2

```text
A provider cannot translate a named read
```

Refusal

```text
The parity class fails on that provider with the recorded statement
```

### Observations

```text
Rows a named port read returns, in order where the port promises one, on SQLite and on Postgres, and the statement recorded for a filtering read
```

list\-of\-rows

```text
Which SQL text produced it unless the recorded statement is read; the order of an unordered read
```

```text
Which production types depend on IRepository<X> for the slice tables, read from IL of the production assembly
```

list\-of\-full\-type\-names

```text
A repository obtained through a variable of another type or by reflection
```

```text
Rows present after Save in a second scope, including pending changes of other tables
```

list\-of\-rows

```text
Whether one or several SQL statements were issued
```

### Equality

named\-port\-read

```text
A named read equals the old generic read when it returns the same rows (same key and field values) for the same stored data; GetAll and AllOf compare as sets, HistoryOf compares as the sequence ExecutedAt descending then Id descending
```

ratchet\-rule

```text
Two production type sets are equal when they contain the same full type names; nested types count under their declaring type
```

### Constructors

PortAdapterOverContext

Adapter\(LighthouseAppContext context\) \: Port

RuleEngineForTables

TypesDependingOnRepository\(ModuleDefinition production\, params Type\[\] tableTypes\) \: IReadOnlyList\<string\>

### Laws

None.

### Refuted

```text
A named read may use AsNoTracking
```

```text
RefreshLogService removes the rows it read and ApiKeyService relies on the tracked profile entities; a detached copy changes which entity the change tracker deletes or links
```

```text
LogRefreshAsync reads the history, removes the excess rows and saves: with detached rows Remove would attach and delete by key, a different path from today
```

```text
A rule that reads only constructors finds every dependent
```

```text
A repository can be taken through GetRequiredService<IRepository<X>>(), a generic argument in a method body
```

```text
ForecastRoundsKeepTheirRefreshLogEntryTest does this in test code today; the engine of feature A counts method-body generic arguments and its control fixture is named by the rule
```

```text
A permission store may hold its own context instance
```

```text
The transaction of ApiKeyService is on its own context; a second context saves outside it
```

```text
Permission rows refused after the key is saved: the key stays stored with no rows and answers with full owner access
```

```text
HistoryOf may leave the order to the caller because the service sorts anyway
```

```text
Two deciders of one fact; a store without an order lets the service pick the newest row with findings from an arbitrary first row
```

```text
Two rows of one entity with equal ExecutedAt: only Id descending tells which is newer
```

### Claims

#### C1

```text
Callers of the refresh log, user profiles and API-key permissions cannot read a whole table by accident or hold the generic repository
```

```text
A whole-table Func read or a wide repository hides in a new caller and scales with the table
```

Architecture\/SmallTablePorts rule classes

```text
Any production type in the assembly
```

Port members with type and entity id parameters or none

Callers listed in the slice targets

```text
Empty list of dependent types per slice rule
```

```text
Reflection or a variable of another type; a raw LighthouseAppContext in a caller
```

#### C2

```text
Behaviour is unchanged per table: same rows, same order, same unit of work
```

```text
A different row, a different history order, a split unit of work or a different SQL shape reaches users
```

Modules\/\<Context\>\/Adapters\/Persistence adapters

```text
Stored rows of the three tables
```

Adapter classes over LighthouseAppContext

RefreshLogService\, ApiKeyService\, ApiKeyOwnerReconciliationSeeder

```text
Parity classes plus unmodified existing tests
```

```text
A harness that still registers only the old repository fails at resolve time, loudly
```

#### C3

```text
A restricted API key is created with all its permission rows or not at all, through the store
```

```text
A key stored without its rows answers with its owner full access
```

ApiKeyService with IApiKeyPermissionStore on the same scoped context

```text
A create with zero, one or several scope entries, and a permission save that fails once
```

AddAccess registers the store scoped over the one LighthouseAppContext

IApiKeyService\.CreateApiKeyAsync

```text
Stored keys and their rows after a successful and a failed create, on SQLite and Postgres
```

```text
A store built over another context instance, or a caller of the store outside the service transaction
```

### States

Admitted

```text
Port call over an existing entity id, an entity id nobody holds (empty list), an empty table (empty list); ties of ExecutedAt told apart by Id
```

Persistence adapters

Excluded

```text
A port member taking a predicate or exposing IQueryable; a store with its own context or its own transaction
```

Port interfaces

Unknown

```text
Whether a boundary rule rejects Access Application as the home of IUserProfileReader for the seeder, which sits in Services.Implementation.Seeding but is classed Access; decided by running the module and lane rule classes in S2, home moves to Access Contracts if refused
```

Crafter of S2\, reported to the design owner

### Models

None.

### Closure

```text
Dependency law per slice
```

Safety

Pass

DesignedNotBuilt

```text
ArchUnit IL rule per slice with an empty allow-list, positive-control fixtures of feature A reused; runs in the architecture suite
```

##### Evidence

None.

```text
Named reads and writes per slice
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each port member is built from stored rows by its adapter and used by a listed caller; the provider parity class builds each from stored rows
```

##### Evidence

None.

```text
Callers reach ports in production
```

PublicReachability

Pass

DesignedNotBuilt

```text
AddWorkItems and AddAccess register adapter and port; IRefreshLogService, IApiKeyService and the seeder Seed resolve the port from the same scope; existing service and API tests drive them
```

##### Evidence

None.

```text
Moved code progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: synchronous bounded request code with no waiting, retry or background progress; no temporal claim is made
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: harnesses register the new adapter for every consumer they resolve
```

```text
Existing tests keep their assertions
```

```text
A harness line changes
```

```text
A silent missing registration passing
```

```text
Resolve-time error in a harness the slice did not touch; caught by the full filtered backend suite before the push
```

Crafter of each slice

#### Y2

Bypass

```text
A caller injecting the concrete adapter class or LighthouseAppContext
```

```text
Same rows and answers
```

```text
None outside Adapters/Persistence
```

```text
A whole-table read in a caller
```

```text
The rule counts any type outside the adapters; ApiKeyService keeps its raw LighthouseAppContext for the transaction (existing, unchanged, out of scope); the existing DbContext-from-a-scope guard covers other raw use
```

Architecture suite

#### Y3

SinglePointOfFailure

```text
Assumption: one scoped LighthouseAppContext per request makes Save one unit of work and puts the store inside the service transaction
```

```text
One SaveChangesAsync persists all pending tables; the key and its rows stay all-or-nothing
```

```text
None
```

```text
A per-table save, or a store on another context, splitting the unit of work
```

```text
Pinned by the Save parity law and the real-failure create on both providers; a future change of context lifetime would amend this design
```

Persistence adapters

#### Y4

Stressor

```text
Second set: Epic 6474 pushes first and edits ApiKeyService, its tests or Program.cs registration lines; a store resolved in a different scope than its service
```

```text
Behaviour and the ratchet rules
```

```text
Small registration merge conflicts; a rebase onto origin/main
```

```text
Taking terminology or any feature A table in this feature
```

```text
Re-check origin/main before S2; scoped registration gives each scope its own context and store
```

Host

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IRefreshLogStore\.cs

Create

```text
Persistence role: Add, Remove, Save, GetAll, HistoryOf (newest first), AllOf
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore\.cs

Create

```text
Tracked reads over LighthouseAppContext; filters and order sent to the database; Save is SaveChangesAsync on the scoped context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs

Extend

```text
Inject IRefreshLogStore instead of IRepository<RefreshLog>; the history comes from HistoryOf and is no longer sorted here; the two GetAllByPredicate sites become HistoryOf and AllOf
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Register the store in AddWorkItems
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<RefreshLog> registration; the RefreshLogRepository class is deleted in the move commit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest\.cs

#### Verification

```text
env DOTNET_GCHeapHardLimit=0x300000000 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefreshLogPortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefreshLogStoreParityOnBothProvidersTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefreshLogServiceTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Run the refresh-log ArchUnit class; run RefreshLogStoreParityOnBothProvidersTests on SQLite and SharedPostgresContainer: store several rows of two entities and two types with a tie of ExecutedAt, read HistoryOf, AllOf and GetAll, Add then Save and Remove then Save read back in a second scope, and drive IRefreshLogService.LogRefreshAsync with a retention that prunes
```

```text
No production type depends on IRepository<RefreshLog>; HistoryOf returns the rows of one type and entity id newest first with ties told apart by Id descending; AllOf returns the same rows as a set; the recorded statement carries the type and entity-id condition; GetAll returns every row; the service keeps the newest rows plus the newest row with findings and removes the rest of that entity only
```

```text
Re-adding IRepository<RefreshLog> to RefreshLogService turns the rule red; a HistoryOf that drops the Id tiebreak or the WHERE, or an AllOf over the whole table, fails the parity class on a provider; a service that stops keeping the newest row with findings fails the service case
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S1 delta: IRefreshLogStore and RefreshLogStore; RefreshLogService (the only caller; RefreshLogSeeder reaches the table through IRefreshLogService) drops IRepository<RefreshLog> and keeps IRepository<Team> and IRepository<Portfolio>; HistoryOf owns the order; RefreshLogService leaves FilesThatCallGetAllByPredicate (13 to 12); RefreshLogRepository, its registration and its PlatformLaneUnitTestPlacementTest line are deleted in a move commit. Walk of both Add-Save-read paths: LogRefreshAsync saves the new entry first, then reads HistoryOf, so the entry is part of the history it prunes, as today.
```

##### Constraints

None.

##### Reuse

IRefreshLogService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IRefreshLogService\.cs\:5

Reuse

```text
Stays the public driving port and the single owner of what the refresh log means; the store is a persistence role with no rules
```

IRefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:11

CreateNew

```text
No existing owner of refresh-log persistence beyond the generic repository, which exposes Func and IQueryable members the caller must not have
```

RefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:1

CreateNew

```text
DefaultSizeGuessStore is the sibling persistence adapter of the module but owns another table; a new adapter next to it follows its shape
```

RefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore\.cs\:8

Replace

```text
The generic repository for this table is replaced by the store and deleted whole in the move commit (moved here from the deleted RefreshLogRepository)
```

RefreshLogService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:10

Extend

```text
Existing owner of the refresh-log rules (retention, orphan removal); changed in place to take the store, no second owner
```

WorkItemsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:15

Extend

```text
Existing registration owner of the module; registers the store
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1290

Extend

```text
Composition root loses the old registration line
```

SmallTablePortsRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:26

Reuse

```text
The shared rule engine takes the table type as a parameter; used unchanged, so no second engine decides the same dependency law
```

IRefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IRefreshLogStore\.cs\:1

CreateNew

```text
New port file; no existing owner of refresh-log persistence beyond the generic repository
```

RefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore\.cs\:1

CreateNew

```text
New adapter file next to DefaultSizeGuessStore, which owns another table
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IRefreshLogStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:11

Migrated

```text
Ctor takes IRefreshLogStore; history ordering moves to the store
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:24

Changed

```text
Registers IRefreshLogStore
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1290

Changed

```text
IRepository<RefreshLog> registration removed in the move commit
```

repository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RefreshLogRepository\.cs\:6

Changed

```text
Deleted whole in the move commit; no other production reference
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:43

Changed

```text
RefreshLogService leaves FilesThatCallGetAllByPredicate; a stale entry fails
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs\:62

Changed

```text
Line of the deleted repository file leaves the list
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:37

Changed

```text
IRefreshLogStore and RefreshLogStore join the module membership map
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RefreshLogServiceTest\.cs\:23

Migrated

```text
Set-up mocks the store instead of the repository; assertions unchanged
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs\:57

Migrated

```text
Registration line names the store
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:446

Migrated

```text
Registration line names the store
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs\:296

Migrated

```text
Reads the rows through the store instead of the repository; assertion unchanged
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
No project metadata change; new test files are discovered by the existing globs
```

##### Agreement

IRepository\<RefreshLog\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:11

Consumer

Migrated

```text
Only production caller; same commit as the store
```

IRefreshLogStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore\.cs\:1

Producer

Migrated

```text
New producer registered in AddWorkItems
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/WorkItems/Application/RefreshLogService.cs holds one top-level type, so nothing splits and no move precedes the behaviour change; changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/WorkItems/WorkItemsModule.cs holds one top-level type, so nothing splits and no move precedes the behaviour change; changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (Program), so nothing splits and no move precedes the behaviour change; one registration line leaves in the move commit
```

##### Boundaries

```text
IRefreshLogService (existing owner of what the refresh log means); IRefreshLogStore for the provider test
```

###### Driven ports

```text
IRefreshLogStore (RefreshLogStore over LighthouseAppContext)
```

```text
RefreshLogService depends on IRefreshLogStore in Application; the adapter in Adapters/Persistence depends on the context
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

###### L1

```text
For every stored row set, HistoryOf(type, entityId) equals the rows of GetAll() with that type and entity id ordered by ExecutedAt descending then Id descending, and AllOf(type, entityId) equals the same rows as a set, on SQLite and Postgres
```

Refinement

Adapter

Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore

###### Treatment

Finite

###### Cases

```text
several entities and two types stored, one pair asked: its rows only, newest first, two rows with equal ExecutedAt told apart by Id descending
```

```text
an entity id and type nobody holds returns an empty list from both reads
```

```text
finite key domain of a type and an entity id, written-out example rows
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L2

```text
HistoryOf and AllOf send the type and entity-id condition to the database, and HistoryOf its order, instead of reading the whole table, on SQLite and Postgres
```

Invariant

Adapter

Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore

###### Treatment

Finite

###### Cases

```text
the statement recorded for each read carries a WHERE on EntityId and Type, and the one for HistoryOf an ORDER BY ExecutedAt DESC, Id DESC
```

```text
one recorded statement per read per provider
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L3

```text
GetAll returns every stored refresh-log row, on SQLite and Postgres
```

Invariant

Adapter

Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore

###### Treatment

Finite

###### Cases

```text
rows of several entities and types are all returned, as a set
```

```text
finite, written-out rows
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L4

```text
A store Save persists every pending change of the scoped context, including changes to other tables
```

Invariant

Adapter

Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore

###### Treatment

Finite

###### Cases

```text
one pending change of another table is saved by the store Save
```

```text
finite, one example
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L5

```text
Add then Save shows the row, with its findings, in a second scope; Remove of a row then Save removes exactly that row and no neighbour
```

RoundTrip

Adapter

Modules\/WorkItems\/Adapters\/Persistence\/RefreshLogStore

###### Treatment

Finite

###### Cases

```text
an added entry with findings is read back equal in a second scope
```

```text
a removed entry is gone after Save and the rows beside it remain
```

```text
finite, written-out rows
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L6

```text
Through IRefreshLogService.LogRefreshAsync on a real database, a retention of N keeps the newest N rows of that entity and type by ExecutedAt then Id plus the newest row that recorded findings, and removes only the rest of that entity and type
```

Invariant

Application

Modules\/WorkItems\/Application\/RefreshLogService

###### Treatment

Finite

###### Cases

```text
two rows with equal ExecutedAt: the one with the higher Id is kept as the newer
```

```text
a findings row older than the window is kept while the other rows beyond it are removed
```

```text
rows of another entity are untouched
```

```text
finite, written-out rows on both providers; the order authority moved from the service into the store, so the service case runs on a real database
```

###### Evidence

Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests

###### L7

```text
No production type outside the composition root and the persistence adapters depends on IRepository<RefreshLog>, with an empty allow-list
```

Invariant

Application

Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest

###### Treatment

Finite

###### Cases

```text
the production assembly names no dependent type
```

```text
asked about the refresh log, the rule leaves a bystander that holds another tables repository alone
```

```text
constructor parameter, field and GetRequiredService generic argument each name a made-up dependent of a control table
```

```text
finite IL scan of one assembly and of the made-up fixture types
```

###### Evidence

Architecture\/SmallTablePorts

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
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<RefreshLog>; empty allow-list; the rule finds the made-up dependents of a control table and leaves other tables alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest\.cs

```text
env DOTNET_GCHeapHardLimit=0x300000000 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefreshLogPortsArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IUserProfileReader\.cs

Create

```text
Persistence role: GetAll
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyPermissionStore\.cs

Create

```text
Persistence role: GetAll, Add, Save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/UserProfileReader\.cs

Create

```text
Tracked whole-table read over LighthouseAppContext
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore\.cs

Create

```text
Tracked read, Add, and Save as SaveChangesAsync on the scoped context, so it joins the service transaction
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

```text
Inject IUserProfileReader and IApiKeyPermissionStore instead of the two repositories; transaction, execution strategy and forget step stay as they are
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeeder\.cs

Extend

```text
Inject IUserProfileReader instead of IRepository<UserProfile>
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Register the reader and the store in AddAccess
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<UserProfile> and IRepository<ApiKeyPermission> registrations; the two repository classes are deleted in the move commit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AccessTablePortsArchUnitTest\.cs

#### Verification

```text
env DOTNET_GCHeapHardLimit=0x300000000 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AccessTablePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AccessTableStoresParityOnBothProvidersTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ApiKeyServiceCreatesAllOrNothingTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ApiKeyOwnerReconciliationSeederTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests\.cs

None.

None.

#### Public oracle

```text
Run the Access-table ArchUnit class; run AccessTableStoresParityOnBothProvidersTests on SQLite and SharedPostgresContainer: read GetAll of both ports, Add permission rows then Save read back in a second scope, Save with a pending key of another table, and drive IApiKeyService.CreateApiKeyAsync for a key restricted to two units, once with the permission rows saving and once with the permission save refused
```

```text
No production type depends on IRepository<UserProfile> or IRepository<ApiKeyPermission>; both GetAll reads return every stored row, the profile read tracked; added permission rows are read back with their key id; one Save writes the pending key too; a successful create stores the key with exactly its two rows and a refused permission save stores neither key nor rows and leaves the next create in the same scope clean, on both providers
```

```text
Re-adding either repository to ApiKeyService or the seeder turns the rule red; a permission store on its own context or a Save of its own table only leaves a key without rows after a refused save and fails the create case on Postgres or SQLite; a GetAll that drops rows fails the parity class
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S2 delta: IUserProfileReader (GetAll) and IApiKeyPermissionStore (GetAll, Add, Save) with their adapters in a new Modules/Access/Adapters/Persistence; ApiKeyService (four GetAll sites on profiles today: create, list, delete, validate; one GetAll, the permission Add loop and one Save on permissions) and the seeder drop IRepository<UserProfile> and IRepository<ApiKeyPermission>; UserProfileRepository, ApiKeyPermissionRepository, their registrations and their PlatformLaneUnitTestPlacementTest lines are deleted in a move commit; the all-or-nothing create is kept by registering the store scoped over the one context the service already uses, and proven by its real failure on both providers.
```

##### Constraints

None.

##### Reuse

IApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyService\.cs\:1

Reuse

```text
Stays the public driving port and the single owner of what an API key means and of the create transaction
```

IUserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:14

CreateNew

```text
IUserProfileLookup (Services/Interfaces/Repositories/IUserProfileLookup.cs, FindBySubjectAsync, AsNoTracking, one row) answers a different question and has no whole-table read; ICurrentUserProfileService creates and updates profiles; neither safely owns a tracked whole-table read
```

IApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:15

CreateNew

```text
No existing owner of permission-row persistence beyond the generic repository; RbacAdministrationService owns UserPermission, a different table and meaning
```

UserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/UserProfileLookup\.cs\:7

CreateNew

```text
UserProfileLookup is the sibling adapter over the same table; a second adapter answers the whole-table tracked read so the lookup stays untracked and single-row
```

ApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyPermissionRepository\.cs\:6

CreateNew

```text
New adapter in the Access persistence folder; the generic repository is replaced, not extended
```

UserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/UserProfileReader\.cs\:7

Replace

```text
Replaced by the reader and deleted whole in the move commit (moved here from the deleted UserProfileRepository)
```

ApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore\.cs\:7

Replace

```text
Replaced by the store and deleted whole in the move commit (moved here from the deleted ApiKeyPermissionRepository)
```

ApiKeyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:12

Extend

```text
Existing owner of key creation, owner resolution and deletion; changed in place to take the ports, no second owner
```

ApiKeyOwnerReconciliationSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeeder\.cs\:7

Extend

```text
Existing owner of the owner reconciliation; changed in place to take the reader
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:10

Extend

```text
Existing registration owner; registers the reader and the store, which the all-or-nothing test harness also resolves through AddAccess
```

IApiKeyRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:1

Reuse

```text
Unchanged; still injected by ApiKeyService and the seeder; narrowing a role interface that inherits IRepository<T> is out of scope
```

SmallTablePortsRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:26

Reuse

```text
The shared rule engine takes table types as parameters; used unchanged for two tables
```

IUserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IUserProfileReader\.cs\:1

CreateNew

```text
New port file; IUserProfileLookup answers a different question (one row by subject, untracked)
```

IApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyPermissionStore\.cs\:1

CreateNew

```text
New port file; no existing owner of permission-row persistence beyond the generic repository
```

UserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/UserProfileReader\.cs\:1

CreateNew

```text
New adapter file in a new Access persistence folder; UserProfileLookup stays untracked and single-row
```

ApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore\.cs\:1

CreateNew

```text
New adapter file in the Access persistence folder; the generic repository is replaced, not extended
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1293

Extend

```text
Composition root loses the two old registration lines
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IUserProfileReader\.cs\:1

Changed

```text
New port
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyPermissionStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/UserProfileReader\.cs\:1

Changed

```text
New adapter in a new folder
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore\.cs\:1

Changed

```text
New adapter in a new folder
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:14

Migrated

```text
Ctor takes the reader and the store; LighthouseAppContext, IApiKeyRepository and the transaction stay
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeeder\.cs\:9

Migrated

```text
Ctor takes the reader
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:10

Changed

```text
Registers IUserProfileReader and IApiKeyPermissionStore
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1293

Changed

```text
IRepository<UserProfile> and IRepository<ApiKeyPermission> registrations removed in the move commit
```

repository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/UserProfileRepository\.cs\:6

Changed

```text
Deleted whole in the move commit; no other production reference
```

repository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ApiKeyPermissionRepository\.cs\:6

Changed

```text
Deleted whole in the move commit; no other production reference
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs\:52

Changed

```text
Lines of the two deleted repository files leave the list
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:23

Changed

```text
The two ports and the two adapters join the Access membership map, with a new persistence list
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:129

UnchangedCompatible

```text
The ApiKeyService edge to IRepository`1 may stay because calls on IApiKeyRepository resolve to IRepository`1 members; the crafter removes the entry only if the architecture class reports it stale
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceTest\.cs\:20

Migrated

```text
Set-up mocks the reader and the store; assertions unchanged
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeederTests\.cs\:12

Migrated

```text
Set-up mocks the reader; assertions unchanged
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs\:136

Migrated

```text
The two repository registration lines leave; AddAccess supplies the reader and the store over the same context; the failing-save interceptor and every assertion stay
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs\:60

Migrated

```text
Registration lines name the reader and the store
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
No project metadata change; new test files are discovered by the existing globs
```

##### Agreement

IRepository\<UserProfile\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:14

Consumer

Migrated

```text
ApiKeyService and the seeder; same commit as the reader
```

IRepository\<UserProfile\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/ApiKeyOwnerReconciliationSeeder\.cs\:9

Consumer

Migrated

```text
Second caller; same commit as the reader
```

IRepository\<ApiKeyPermission\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs\:15

Consumer

Migrated

```text
Only production caller; same commit as the store
```

IUserProfileReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/UserProfileReader\.cs\:1

Producer

Migrated

```text
New producer registered in AddAccess
```

IApiKeyPermissionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore\.cs\:1

Producer

Migrated

```text
New producer registered in AddAccess over the one scoped context
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Access/Application/ApiKeyService.cs holds one top-level type, so nothing splits and no move precedes the behaviour change; changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Services/Implementation/Seeding/ApiKeyOwnerReconciliationSeeder.cs holds one top-level type, so nothing splits and no move precedes the behaviour change; changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Access/AccessModule.cs holds one top-level type, so nothing splits and no move precedes the behaviour change; changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (Program), so nothing splits and no move precedes the behaviour change; two registration lines leave in the move commit
```

##### Boundaries

```text
IApiKeyService and ISeeder.Seed of ApiKeyOwnerReconciliationSeeder (existing owners); the two new ports for the provider test
```

###### Driven ports

```text
IUserProfileReader (UserProfileReader) and IApiKeyPermissionStore (ApiKeyPermissionStore), both over LighthouseAppContext
```

```text
ApiKeyService and the seeder depend on Access Application ports; the adapters in Modules/Access/Adapters/Persistence depend on the context; the store shares the one scoped context of the service
```

###### Failures

####### B3

```text
The permission rows of a restricted key cannot be saved after the key is saved
```

Refusal

```text
CreateApiKeyAsync throws as today and no key and no permission row is stored; the next create in the same scope is clean
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L8

```text
GetAll of the user-profile reader and of the permission store returns every stored row, on SQLite and Postgres, and the profiles come back tracked by the scoped context as the old read returned them
```

Invariant

Adapter

Modules\/Access\/Adapters\/Persistence

###### Treatment

Finite

###### Cases

```text
several profiles stored: all returned as a set and each tracked by the context
```

```text
permission rows of two keys stored: all returned as a set
```

```text
finite, written-out rows
```

###### Evidence

Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests

###### L9

```text
Add of permission rows for a stored key then Save shows the rows, with generated ids and that key id, in a second scope
```

RoundTrip

Adapter

Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore

###### Treatment

Finite

###### Cases

```text
two permission rows added for one key are read back equal in a second scope
```

```text
finite, written-out rows
```

###### Evidence

Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests

###### L10

```text
A store Save persists every pending change of the scoped context, including changes to other tables
```

Invariant

Adapter

Modules\/Access\/Adapters\/Persistence\/ApiKeyPermissionStore

###### Treatment

Finite

###### Cases

```text
a pending API key added through the key repository is saved by the permission store Save
```

```text
finite, one example
```

###### Evidence

Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests

###### L11

```text
Through IApiKeyService.CreateApiKeyAsync on a real database, a key restricted to some units is stored with exactly its permission rows, and when the permission save is refused neither the key nor any row remains and the next create in the same scope stores cleanly, on SQLite and Postgres
```

Invariant

Application

Modules\/Access\/Application\/ApiKeyService

###### Treatment

Finite

###### Cases

```text
a key for two units is stored with exactly those two rows
```

```text
a refused permission save leaves no key and no row
```

```text
the next key created in the same request scope after a refused save is stored with its own rows
```

```text
finite, written-out scenarios; the second provider is where the retrying execution strategy applies, so the failure is run on both
```

###### Evidence

Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests

###### L12

```text
No production type outside the composition root and the persistence adapters depends on IRepository<UserProfile> or IRepository<ApiKeyPermission>, with empty allow-lists
```

Invariant

Application

Architecture\/SmallTablePorts\/AccessTablePortsArchUnitTest

###### Treatment

Finite

###### Cases

```text
the production assembly names no dependent type of the user-profile repository
```

```text
the production assembly names no dependent type of the permission repository
```

```text
asked about one of the two tables, the rule leaves a bystander that holds another tables repository alone
```

```text
finite IL scan of one assembly and of the made-up fixture types
```

###### Evidence

Architecture\/SmallTablePorts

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
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<UserProfile> or on IRepository<ApiKeyPermission>; one rule test per table; empty allow-lists
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AccessTablePortsArchUnitTest\.cs

```text
env DOTNET_GCHeapHardLimit=0x300000000 dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AccessTablePortsArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
