# Architecture brief: story\-6373\-s05e\-connection\-ports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
D-1 Two ports in Tracker integration Contracts: IConnectionReader and IConnectionStore (reader for read-only callers, store for callers that also write). Adapters ConnectionReader and ConnectionStore in Modules/TrackerIntegration/Adapters/Persistence, scoped, registered in TrackerIntegrationModule. Members are named reads and writes, no id-keyed generic access. Rejected: placement in Organisation set-up Contracts (Tracker integration would reach set-up beyond its single allowed edge), one IConnectionRepository (a renamed IRepository<T>), a generic ISmallTableStore<T>. Fallback if a module rule forbids the new set-up to Tracker integration Contracts edge: move both ports to Organisation set-up Contracts, consumers change only by a using.
```
Governed slices: S1, S2, S3

#### D2

```text
D-2 Adapters delegate to the existing IRepository<WorkTrackingSystemConnection> (allowed: a persistence adapter), so the include shape (Options, AdditionalFieldDefinitions, WriteBackMappingDefinitions), tracking and the save path keep one owner and every port member equals the repository member by construction. The repository class and its registration stay. Rejected: plain adapters over LighthouseAppContext (would copy the include shape and force the later repository-narrowing Story to reconcile two owners).
```
Governed slices: S1, S2, S3

#### D3

```text
D-3 Ports hand out answers only: no IQueryable, Expression, Func, Action or delegate in any public member of either port. Pinned by the S1 oracle and re-checked at S2 and S3.
```
Governed slices: S1, S2, S3

#### D4

```text
D-4 Members grow by consumer need. IConnectionReader: Find(int connectionId) returning WorkTrackingSystemConnection or null (tracked, three includes), Exists(int connectionId) (S1); All() returning IReadOnlyList (tracked, same includes, materialised; S2). IConnectionStore: Update(WorkTrackingSystemConnection), Remove(int connectionId), ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity, Guid), SaveChanges() (S1); Add(WorkTrackingSystemConnection) (S3). No Remove(entity), no condition member. Reads stay tracked and SaveChanges awaits the scoped context SaveChangesAsync through the repository Save(), because secret encryption and the token check act on tracked Added/Modified entries. Rejected: an untracked All(), the synchronous SaveChanges, all members up front.
```
Governed slices: S1, S2, S3

#### D5

```text
D-5 Secrets and token path unchanged: nothing in LighthouseAppContext (PreprocessDataBeforeSave, EncryptSecrets, SaveWithRetry, ApplyConcurrencyTokenForEdit) or RepositoryBase changes. The token advances only on the human-edit path (ConnectionSaveService.Commit with a client token); ConnectionHealthService and OAuthService never apply one.
```
Governed slices: S1, S3

#### D6

```text
D-6 Ratchet: one oracle file per slice under Lighthouse.Backend.Tests/Architecture/ConnectionPorts, all reusing SmallTablePortsRule.TypesDependingOnRepository(production module, typeof(WorkTrackingSystemConnection)). S1 and S2 scan their consumer groups; S3 scans the whole production assembly with an empty allow-list (only Program and Modules.TrackerIntegration.Adapters.Persistence may depend on the repository). A fixture per way of depending (constructor, field, generic argument in a method body) proves the rule names them. The S05a list ApiTypesThatDependOnARepository only shrinks (15 to 14 at S1, to 11 at S3).
```
Governed slices: S1, S2, S3

#### D7

```text
D-7 IRepository<WorkTrackingSystemConnection> registration (Program.cs), WorkTrackingSystemConnectionRepository and its test stay: the adapters and 35 seeding test files use them. Narrowing role interfaces and removing the repository belong to a later Story.
```
Governed slices: S1, S2, S3

#### D8

```text
D-8 No new ADR. Story-scale decisions live here and in the ARCHITECTURE.md and ADR-270 edits at S3.
```
Governed slices: S3

#### D9

```text
D-9 Improve the tests you touch: a touched unit-test class swaps Mock<IRepository<WorkTrackingSystemConnection>> for Mock<IConnectionReader> or Mock<IConnectionStore>; a touched HostUsersStillToMove row moves to the service port or unit level in the same commit. The 35 container-seeding files stay.
```
Governed slices: S1, S2, S3

#### D10

```text
D-10 Formal verification: no model, per claim. (a) Port member equals repository member: no shared state, protocol, concurrency or crash window is added, each member is one call to the same method on the same scoped context; covered by adapter tests with independently built expectations and a seeded generator law. (b) Dependency law: a structural property of compiled IL, checked by the IL scan (Mono.Cecil via SmallTablePortsRule) with fixtures, not a state model. (c) Secrets encrypted and token applied: unchanged code, covered by the port-level scenario. (d) Liveness: no liveness claim, no scheduling, queue or background work is added. No checker was run; none is needed. Agda, Quint and TLA+ are not applicable. Jev: unavailable (unauthorized by configuration). code-fact: not used (it crashed under load); counts are lexical, noisy grade, the IL ratchet is the exact check.
```
Governed slices: S1, S2, S3

#### D11

```text
D-11 OO ownership: decisions about one connection data stay on WorkTrackingSystemConnection and its options; adapters hold no domain decision and only delegate. Carriers: decisions and per-process state none new; effects and errors are those of the repository (EF exceptions, concurrency-token refusal raised by the context) unchanged, owner Tracker integration adapters. No anemic entity or service-held decision is introduced. OO smell catalogue applied: feature envy (a consumer deciding from the repository query shape) is removed by named members; no new class holds data.
```
Governed slices: S1, S2, S3

### Constraints

#### K1

```text
Behaviour-free: same rows, order, loaded options, additional fields and write-back mappings, tracked state, concurrency-token checks, save scope and secrets stored encrypted on save, for every caller. No route, DTO, status code, schema, migration, configuration key, UI or frontend file changes. Authority bounds: no numeric bound on connection count or options is stated; the seeded law generator range (0 to 15 connections, 0 to 6 options) is a test choice, not a product bound.
```
Governed slices: S1, S2, S3

#### K2

```text
Both ports are scoped and share the scope DbContext exactly as the repository does; nothing is cached in a singleton; a new scope (ConnectionHealthService per connection, ForecastUpdater, demo handlers) resolves its own reader and store.
```
Governed slices: S1, S2, S3

#### K3

```text
Public members of IConnectionReader and IConnectionStore carry no IQueryable, Expression, Func, Action or delegate type in any parameter or return type; All() returns a materialised IReadOnlyList.
```
Governed slices: S1, S2, S3

#### K4

```text
Out of scope: narrowing role interfaces that inherit IRepository<T>, making GetAllByPredicate protected, removing the connection repository or its Program.cs registration, the connector capability split, any schema, route, response or UI change.
```
Governed slices: S1, S2, S3

#### K5

```text
Test substrate: NUnit through dotnet test on Lighthouse.Backend.Tests; architecture oracles read the compiled production assembly through IlDependencies.ReadModule and SmallTablePortsRule (Mono.Cecil, ArchUnitNET: declared and present); adapter and scenario tests use ServicePortHarness (LighthouseAppContext on SQLite in memory). No new package. Default per-test budgets, no derogation requested. Architecture classes load a very large test host: run plainly (no memory cap), one FullyQualifiedName~ term, as a background job. Property law without a property library: seeded System.Random generator with a halving shrink loop written in the test; shrinking not executed at design time.
```
Governed slices: S1, S2, S3

### Reuse

WorkTrackingSystemConnectionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkTrackingSystemConnectionRepository\.cs\:7

Reuse

```text
Sole owner of the connection include shape (GetAll, GetById load Options, AdditionalFieldDefinitions, WriteBackMappingDefinitions, tracked). The new adapters delegate to it.
```

ApplyConcurrencyTokenForEdit

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:30

Reuse

```text
Token handling reached through the same call; no second owner of the token rule.
```

OAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs\:7

Reuse

```text
Pattern and home: a Reader and Store pair in Tracker integration Adapters/Persistence behind a Contracts interface, registered in TrackerIntegrationModule. Not a duplicate: it owns another table.
```

TypesDependingOnRepository

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:29

Reuse

```text
Already names IRepository<T> for any table type (constructor, field, property, signature, generic argument in a method body). One decider of repository dependence; no new rule.
```

IConnectionMappingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs\:7

Reuse

```text
Mapping already has its own narrowed port in Organisation set-up; untouched. The new ports cover connection rows only, so no overlapping authority.
```

### Impact

program\-registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1286

UnchangedCompatible

```text
Keeps IRepository<WorkTrackingSystemConnection>; the adapters and 35 seeding test files resolve it. The new ports are registered in TrackerIntegrationModule.
```

repository\-and\-context

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:6

UnchangedCompatible

```text
IRepository<T>, WorkTrackingSystemConnectionRepository, RepositoryBase and LighthouseAppContext (PreprocessDataBeforeSave, SaveWithRetry) are untouched; other entities use them.
```

public\-api\-and\-wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:28

UnchangedCompatible

```text
Routes, DTOs, payloads and status codes unchanged; the new ports are public interfaces with no consumer outside the 15 files; no frontend, Clients, docs asset or migration change.
```

build\-and\-package\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:1

UnchangedCompatible

```text
No project reference, package, manifest, lock or EF migration change; no schema change.
```

test\-files\-mocking\-repository

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Migrated

```text
19 test files build a consumer on a mock of the repository and move to a mock of the port in the slice that moves the type (found by the compile); 35 files that only seed through the container do not change.
```

architecture\-lists

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:52

Changed

```text
ApiTypesThatDependOnARepository shrinks 15 to 14 (S1) to 11 (S3); FilesThatCallGetAllByPredicate unchanged. TrackerIntegrationModuleBoundariesArchUnitTest lines naming OAuthService or ConnectionHealthService to IRepository`1 leave at S2 only if the type no longer reaches a repository. Module-membership and context-contract lists gain the new ports. The boundaries test stops counting an edge into either port (they are Tracker integration's published contracts), so no list gains a row for the set-up to Tracker integration edge, and every list only shrinks.
```

test\-support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitPorts\.cs\:17

Changed

```text
The harness container registers the two ports through TrackerIntegrationModule own registration so a test mirrors production (owner: acceptance designer).
```

architecture\-docs

ARCHITECTURE\.md\:1

Changed

```text
At S3: ARCHITECTURE.md sections 4, 6, 7, 8 and ADR-270 (Tracker integration row, ratchet list, set-up to Tracker integration edge, repository Stories sentence) and the epic catalogue row for this Story, per the SSOT list of the record.
```

### Agreement

IConnectionReader and IConnectionStore \(connection persistence ports\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

Producer

Migrated

```text
New adapters ConnectionReader and ConnectionStore produce the ports by delegation to the repository (created in S1; All in S2, Add in S3).
```

IConnectionReader and IConnectionStore \(connection persistence ports\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:13

Consumer

Migrated

```text
Moves in S1 together with ConnectionMappingAdministrationService, UnitItemTypes and WorkTrackingSystemConnectionController.
```

IConnectionReader and IConnectionStore \(connection persistence ports\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:15

Consumer

Migrated

```text
Moves in S2 with OAuthService, ForecastUpdater and the two Flow metrics demo backfill handlers.
```

IConnectionReader and IConnectionStore \(connection persistence ports\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:73

Consumer

Migrated

```text
Moves in S3 with WorkTrackingSystemConnectionsController, WizardsController, OwnerSettingRefusals, TeamsController and PortfoliosController.
```

IRepository\<WorkTrackingSystemConnection\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:6

Consumer

UnchangedCompatible

```text
After S3 only Program (composition root) and the two persistence adapters consume it; the 35 seeding test files keep resolving it from the container.
```

### Not applicable

contract_tests

```text
Producer (adapters) and all 15 consumers sit in one deployable and change in the same commits; no wire or persisted data changes, no other owner or release schedule. The primary oracles cover them.
```

### Boundaries

```text
dotnet test on Lighthouse.Backend.Tests: ConnectionPorts architecture oracles over the compiled production assembly (IlDependencies.ReadModule); application-service port ConnectionSaveService.Open/Commit on ServicePortHarness; adapter tests ConnectionReader and ConnectionStore on ServicePortHarness
```

#### Driven ports

```text
IConnectionReader and IConnectionStore (Tracker integration Contracts), implemented by ConnectionReader and ConnectionStore delegating to IRepository<WorkTrackingSystemConnection> over LighthouseAppContext
```

```text
Consumers in API, Organisation set-up, Tracker integration, Flow metrics, Forecasting and Platform depend inward on Tracker integration Contracts; adapters depend on the repository; only Program and the persistence adapters may name IRepository<WorkTrackingSystemConnection>; Contracts depend on the WorkTrackingSystemConnection model only.
```

#### Failures

##### B1

```text
ConnectionSaveService.Commit with a stale client concurrency token
```

Refusal

```text
Commit is refused and the connection row is unchanged (read back through a second context)
```

##### B2

```text
SaveChanges interrupted by a database failure
```

Indeterminate

```text
The exception of the repository Save() reaches the caller unchanged; the port adds no retry or translation, and no adapter fault injection is added (no derogation requested)
```

### Observations

```text
Rows returned by Find, All and Exists for a seeded set: same ids, order, loaded Options, AdditionalFieldDefinitions and WriteBackMappingDefinitions, tracked state
```

WorkTrackingSystemConnection or null\; IReadOnlyList\<WorkTrackingSystemConnection\>\; bool

```text
Whether the port or the repository produced the row; query count; lazy versus materialised enumeration timing
```

```text
Persisted state after Update, Remove, Add then SaveChanges: raw secret column encrypted, token moved or refused, row set
```

raw database rows read through a second context\; thrown concurrency refusal

```text
Which adapter wrote; retries inside SaveWithRetry
```

```text
Set of production types depending on IRepository<WorkTrackingSystemConnection> (constructor, field, property, signature, generic argument in a method body), and the public member signatures of the two ports
```

IReadOnlyList\<string\> of type names\; signature type names

```text
Reflection or typeof use and runtime service location by string; whether a dependent type actually calls the repository
```

### Equality

port versus repository

```text
Two answers are equal when they agree on the observations above for the same seeded database: same connection ids in the same order, equal scalar fields, same option, field-definition and write-back-mapping sets, same tracked state, same raw encrypted columns after save. Query count and enumeration laziness are excluded.
```

### Constructors

ConnectionReader

ConnectionReader\(IRepository\<WorkTrackingSystemConnection\> repository\)

ConnectionStore

ConnectionStore\(IRepository\<WorkTrackingSystemConnection\> repository\)

### Laws

#### L1

```text
Each port member returns what the repository member it delegates to returns, over any seeded set of connections: Find equals GetById, All equals GetAll materialised in the same order, Exists equals Exists(int), all tracked with the three includes; Update, Add, Remove and ApplyConcurrencyTokenForEdit followed by SaveChanges leave the same persisted rows as the repository calls.
```

Refinement

Adapter

ConnectionReader

##### Treatment

Broad

###### Generator

```text
a seeded set of connections built through WorkTrackingSystemFactory, each with a generated name and type and a list of options with a mix of secret and plain options and optional additional fields and write-back mappings
```

0 to 15 connections\, 0 to 6 options each

seeded System\.Random\, seed printed on failure for replay

###### Must include

```text
a connection with a secret option
```

```text
a connection with no options
```

```text
an id absent from the set
```

one level\: connection with its options

```text
halving loop over the connection list then the option list written in the test; not executed at design time
```

```text
expected rows and options built from the seed itself and read back through a second context, never produced by the repository
```

```text
Reading untracked, dropping an include, a different order, or SaveChanges skipping SaveChangesAsync makes the comparison fail
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

#### L2

```text
After slice N no type of its consumer group depends on IRepository<WorkTrackingSystemConnection>; after S3 only Program and Modules.TrackerIntegration.Adapters.Persistence types do, over the whole production assembly.
```

Invariant

Application

SmallTablePortsRule

##### Treatment

Finite

###### Cases

```text
S1 group: Organisation set-up Application types and WorkTrackingSystemConnectionController
```

```text
S2 group: ConnectionHealthService, OAuthService, ForecastUpdater, the two demo backfill handlers
```

```text
S3: whole assembly, empty allow-list
```

```text
fixtures: constructor, field, generic argument in a method body each named by the rule
```

```text
Closed finite set of compiled types; a structural IL property, no generated input domain.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest\.cs

#### L3

```text
No public member of IConnectionReader or IConnectionStore has a parameter or return type that is IQueryable, an Expression, Func, Action or any delegate (including generic arguments).
```

Invariant

Application

IConnectionReader

##### Treatment

Finite

###### Cases

```text
every public method of IConnectionReader
```

```text
every public method of IConnectionStore
```

```text
Closed finite member list read from metadata.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

#### L4

```text
A changed secret option committed through ConnectionSaveService is stored encrypted (raw column differs from the plaintext and decrypts to it); a commit with a stale client token is refused and leaves the row unchanged; a commit with the current token succeeds and moves the token.
```

Invariant

Application

ConnectionSaveService

##### Treatment

Finite

###### Cases

```text
changed secret option stored encrypted
```

```text
stale token refused, row unchanged
```

```text
current token accepted, token advances
```

```text
Three singular observations at the application-service port; the encryption and token code is unchanged, so no generated domain.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

### Refuted

```text
An untracked All() is equivalent for the list endpoints and the demo reset
```

```text
Carrier distinction: EncryptSecrets looks only at tracked Added or Modified options; an untracked copy re-attached by Update marks the whole graph Modified and changes what is encrypted and written
```

```text
DemoDataService and WorkTrackingSystemConnectionsController mutate or remove what they read; an untracked read stores a plaintext secret
```

```text
A port SaveChanges calling the synchronous context SaveChanges is equivalent
```

```text
Boundary distinction: only SaveChangesAsync runs SaveWithRetry
```

```text
ConnectionStore.SaveChanges must await the repository Save(); the port-level scenario fails if a stale token is accepted or a secret stored plain
```

### Claims

#### C1

```text
Outside Program and the persistence adapters no production type reads or writes a connection through IRepository<WorkTrackingSystemConnection>
```

```text
A caller reads the connection table by an ad-hoc condition and the connection model cannot change behind one adapter
```

SmallTablePortsRule

```text
the compiled production assembly
```

IConnectionReader and IConnectionStore injected by TrackerIntegrationModule registrations

the 15 consumer types

```text
NoOneReachesTheConnectionTableExceptThePortsArchUnitTest lists no dependent
```

```text
The repository registration stays (resolvable by any code via the container, GetRequiredService by reflection, typeof); seeders using LighthouseAppContext directly; foreign assemblies. The IL scan sees constructor, field, property, signature and generic argument in method body, not string-based or reflective service location. Checker strength: IL scan in CI, no compiler-enforced exclusion.
```

#### C2

```text
Every caller gets the same answers as before through the ports
```

```text
Silent behaviour change: secrets stored in plaintext, token check skipped, other rows or order
```

ConnectionReader

```text
any seeded connection set within the generator bounds
```

ConnectionReader and ConnectionStore delegation to the repository

the 15 consumer types

```text
adapter tests, ConnectionSaveAtThePortTest and the existing slice proof tests
```

```text
Equality is by delegation, read not executed at design time; a consumer passing a wrong int id is not prevented (no ConnectionId type, no measured confusion).
```

### States

Admitted

```text
A consumer reads a connection through Find, Exists or All and writes through Add, Update, Remove, ApplyConcurrencyTokenForEdit, SaveChanges
```

IConnectionStore

Excluded

```text
A production type other than Program and the persistence adapters depends on IRepository<WorkTrackingSystemConnection> (after S3, ratchet-excluded, not type-excluded)
```

SmallTablePortsRule

Excluded

```text
A port member exposing IQueryable, Expression, Func, Action or a delegate (constructively excluded by the closed member list, pinned by the oracle)
```

IConnectionReader

Unknown

```text
Whether an existing module-boundary or membership rule forbids the new Organisation set-up to Tracker integration Contracts edge or the new Contracts types
```

solution\-architect

### Models

None.

### Closure

```text
connection ports and consumer moves
```

Safety

Pass

DesignedNotBuilt

```text
Closed member list without query or delegate types; repository dependence excluded outside Program and adapters by the IL ratchet (checker: IL scan, not a model). Reads tracked and save awaits SaveChangesAsync by delegation. Bypasses named in the claims.
```

##### Evidence

None.

```text
connection ports and consumer moves
```

Inhabitation

Pass

DesignedNotBuilt

```text
Every consumer need has a member: GetById is Find, GetAll is All, Exists(int) is Exists, Update, Remove(int), ApplyConcurrencyTokenForEdit, Save are on the store, Add at S3; measured over the 15 consumers (lexical, noisy grade).
```

##### Evidence

None.

```text
connection ports and consumer moves
```

PublicReachability

Pass

DesignedNotBuilt

```text
Seeded connection -> ConnectionReader/ConnectionStore (new, Modules/TrackerIntegration/Adapters/Persistence) -> consumer (for example ConnectionSaveService.Commit) -> dotnet test ConnectionSaveAtThePortTest and the ConnectionPorts architecture oracles; no cycle: adapters depend on the repository only.
```

##### Evidence

None.

```text
connection ports and consumer moves
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: no scheduling, queue, retry policy or background work is added; each port call is one synchronous-or-awaited delegation to an existing repository call.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: reads stay tracked
```

```text
Secrets stored encrypted; token check applied
```

```text
none
```

```text
An untracked read, a synchronous SaveChanges or a second context stores plaintext or skips the token check
```

```text
Tracked reads are read-by-design not type-excluded; guarded by the adapter tracked assertion and ConnectionSaveAtThePortTest
```

ConnectionReader

#### Y2

Stressor

```text
Assumption negated: the set-up to Tracker integration Contracts edge is allowed by module rules
```

```text
Behaviour and the ports in Tracker integration Contracts
```

```text
Adding one row to a module-boundary or membership list in S1
```

```text
Weakening a boundary rule to pass
```

```text
Unmeasured; the whole Architecture namespace runs after S1; fallback is moving the ports to Organisation set-up Contracts with the two Tracker integration edges added by ADR-270 amendment
```

solution\-architect

#### Y3

Stressor

```text
Assumption negated: Epic 6474 feature D S4 touches none of the target files
```

```text
Targets as listed
```

```text
Rebase over a changed target
```

```text
Copying a changed target
```

```text
Before S2 and S3 the host re-runs git diff --stat over the target list
```

host

#### Y4

Stressor

```text
Second stressor set walked over the finished design: a newcomer injects the repository later; a scope-per-connection pass resolves another context; All() materialisation changes query count; a seeder uses LighthouseAppContext directly
```

```text
Same answers and one dependency guard
```

```text
ConnectionHealthService reads once instead of twice on one path
```

```text
A new dependent passing silently; a port resolved as a singleton
```

```text
S3 guard fails on a newcomer; ports are scoped; seeders are not repository consumers and stay out of scope. Walked by reading, not executed.
```

SmallTablePortsRule

#### Y5

SinglePointOfFailure

```text
WorkTrackingSystemConnectionRepository is the one owner of the include shape and the save path
```

```text
Rows, includes, token and encryption behaviour
```

```text
A later Story replaces the delegation
```

```text
Two owners of the include shape
```

```text
Adapters must keep delegating; a copy would fork the shape
```

ConnectionReader

#### Y6

Bypass

```text
IRepository<WorkTrackingSystemConnection> stays registered in Program.cs and resolvable
```

```text
Dependency guard
```

```text
Container seeding in 35 test files; the persistence adapters
```

```text
A production type resolving it through GetRequiredService, reflection or a foreign process
```

```text
The IL scan sees a generic argument in a method body but not string-based or reflective lookup; accepted and named
```

SmallTablePortsRule

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs

Create

```text
Reader port: Find, Exists; no query or delegate types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs

Create

```text
Store port: Update, Remove(int), ApplyConcurrencyTokenForEdit, SaveChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs

Create

```text
Delegates to IRepository<WorkTrackingSystemConnection>
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs

Create

```text
Delegates to IRepository<WorkTrackingSystemConnection>; SaveChanges awaits Save()
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Two scoped registrations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs

Extend

```text
One GetEntityByIdAnExecuteAction variant over IConnectionReader; the generic one stays for other entities
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
Inject the two ports instead of the repository; call names only
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

```text
Inject the two ports; call names only
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

```text
Inject IConnectionReader; Find replaces GetById
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs

Extend

```text
Inject IConnectionReader; Find replaces GetById
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
ApiTypesThatDependOnARepository 15 to 14 (WorkTrackingSystemConnectionController leaves); the prefactoring move first places the fixture types in a file of their own beside it
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionSaveAtThePortTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionReaderTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionStoreTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionSaveServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkTrackingSystemConnectionControllerTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitPorts\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStoreTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest" (IL scan of the production assembly), and dotnet test ... --filter "FullyQualifiedName~ConnectionSaveAtThePortTest" (ConnectionSaveService.Open and Commit on ServicePortHarness)
```

```text
The scan lists no dependent among the set-up Application types and WorkTrackingSystemConnectionController; the port signatures hold no banned type; the raw secret column differs from the plaintext and decrypts to it; a stale token leaves the row unchanged; the current token succeeds and the token moves.
```

```text
Re-injecting IRepository<WorkTrackingSystemConnection> into UnitItemTypes fails the scan naming the type; ConnectionStore.SaveChanges skipping SaveChangesAsync, or reading untracked, fails the scenario.
```

##### Promises

P1

P3

#### Prefactoring

```text
RepositoryLeakRatchetArchUnitTest.cs holds the ratchet class and nine fixture types (ConstructorDependent, GenericArgumentDependent, ConcreteRepositoryDependent, LambdaDependent, AsyncDependent, ReadContractDependent, OuterWithAnInnerType, UnrelatedType, nested Inner): split-now, move the fixture types into one file of their own beside it, namespace and names unchanged, as a separate commit before the list edit; if the crafter finds the move changes what the ratchet scans, record not-applicable for this file with that reason. Follow-up change it makes easier: the ApiTypesThatDependOnARepository list edit. Other S1 files, one decision each: IConnectionReader.cs, IConnectionStore.cs, ConnectionReader.cs, ConnectionStore.cs new files, not-applicable; WorkTrackingSystemConnectionController.cs, ConnectionSaveService.cs, ConnectionMappingAdministrationService.cs, UnitItemTypes.cs, ApiHelpers (static class) and TrackerIntegrationModule (static class) each hold one top-level type, not-applicable.
```

```text
The ratchet scan and the lists compared both ways; behaviour unchanged, namespace and type names unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

UnitItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

IConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:1

CreateNew

```text
No candidate owns a named closed read surface over connections.
```

IConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:1

CreateNew

```text
No candidate owns a named closed connection surface; pattern from the OAuth credential pair.
```

ConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

CreateNew

```text
No candidate owns a named closed connection surface; pattern from the OAuth credential pair.
```

ConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

CreateNew

```text
No candidate owns a named closed connection surface; pattern from the OAuth credential pair.
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

ApiHelpers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

##### Impact

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:13

Migrated

```text
Constructor type and call names only: GetById to Find, Update, ApplyConcurrencyTokenForEdit and Save to the store.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:28

Migrated

```text
Constructor type and call names; Exists(int), Remove(int), Update, Save on the ports.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:18

Migrated

```text
Reader only.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:11

Migrated

```text
Reader only.
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:49

Changed

```text
Two scoped registrations added.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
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

###### T1

```text
No Organisation set-up Application type and not WorkTrackingSystemConnectionController depends on IRepository<WorkTrackingSystemConnection>; both ports exist and no public signature holds IQueryable, Expression, Func, Action or a delegate; the rule names constructor, field and generic-argument-in-method-body fixtures. Also: the whole Architecture namespace stays green (module-boundary and membership lists, RepositoryLeakRatchet 15 to 14).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs

Extend

```text
Adds All() returning IReadOnlyList
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs

Extend

```text
All() is GetAll().ToList(), tracked, same includes, materialised
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs

Extend

```text
Inject IConnectionReader; All and Find
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs

Extend

```text
Inject IConnectionReader in the field and both constructors; Find
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
Resolves IConnectionReader from its scope where it resolves the repository today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

```text
Inject IConnectionReader; Find
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs

Extend

```text
Inject IConnectionReader; Find
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
List lines for OAuthService or ConnectionHealthService to IRepository`1 leave only if the type no longer reaches a repository (ConnectionHealthService still holds ConnectionHealthVerdictRepository, so its entry may stay); the test at OnlyTheOAuthAndConnectionHealthServices_ReachARepository_AndBothAreListed follows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionReaderTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OAuthServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastUpdaterTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitPorts\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthRefreshSingleFlightTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/Bug5023JiraRefreshRotationTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandlerTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AdoOAuthWriteConsent\/AdoOAuthWriteConsentTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/JiraOAuthWriteConsent\/JiraOAuthWriteConsentTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackRoundBoundariesArchUnitTest\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest" (IL scan), plus the ConnectionReader All() adapter test row
```

```text
No dependent among the five types; All() returns every seeded connection with Options, AdditionalFieldDefinitions and WriteBackMappingDefinitions loaded, tracked, in the repository order, and a connection added after the call is absent from the earlier list.
```

```text
Resolving IRepository<WorkTrackingSystemConnection> in ForecastUpdater again fails the scan; an untracked or lazy All() fails the adapter row.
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

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

ConnectionHealthService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

OAuthService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

DemoPercentilesBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

IConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:1

CreateNew

```text
Type created in S1 (the file does not exist at DESIGN time, so Extend cannot resolve); this slice only adds one member to it, no second owner.
```

ConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

CreateNew

```text
Type created in S1 (the file does not exist at DESIGN time, so Extend cannot resolve); this slice only adds one member to it, no second owner.
```

##### Impact

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:15

Migrated

```text
Constructor type and call names; the one path that read twice now reads once (output equal).
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:19

Migrated

```text
Field and both constructors take the reader.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:327

Migrated

```text
GetRequiredService<IConnectionReader> from the same scope; a generic argument in a method body, seen by the IL rule.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:34

Migrated

```text
Reader only; the sibling handler likewise.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Migrated

```text
Constructor type and call names move to the connection ports; behaviour unchanged.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file, no move: ConnectionHealthService.cs, OAuthService.cs, ForecastUpdater.cs, DemoBlockedHistoryBackfillHandler.cs, DemoPercentilesBackfillHandler.cs each hold one top-level type (read); IConnectionReader.cs and ConnectionReader.cs hold one type each; TrackerIntegrationModuleBoundariesArchUnitTest.cs is a list-line edit of one test class.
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
None of ConnectionHealthService, OAuthService, ForecastUpdater, DemoBlockedHistoryBackfillHandler, DemoPercentilesBackfillHandler depends on IRepository<WorkTrackingSystemConnection> (ForecastUpdater is a generic argument in a method body); ports still free of banned types; whole Architecture namespace green.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs

Extend

```text
Adds Add(WorkTrackingSystemConnection)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs

Extend

```text
Add delegates to the repository Add
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Reader and store instead of the repository (field and constructor)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Extend

```text
Reader through the ApiHelpers IConnectionReader variant
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs

Extend

```text
Reader; SettingsOwnerKind first moves to API/Helpers/SettingsOwnerKind.cs (prefactoring)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Reader (Find, All); keeps IPortfolioRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Reader (Find); keeps IPortfolioRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

```text
All, Add, Remove, SaveChanges through the ports
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
ApiTypesThatDependOnARepository 14 to 11 (WorkTrackingSystemConnectionsController, WizardsController, OwnerSettingRefusals leave; TeamsController and PortfoliosController stay for IPortfolioRepository)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheConnectionTableExceptThePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionStoreTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoDataServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitPorts\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStoreTest\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheConnectionTableExceptThePortsArchUnitTest" (assembly-wide IL scan), plus the ConnectionStore Add adapter test row
```

```text
The assembly-wide scan equals the allowed homes (Program and the persistence adapters); Add then SaveChanges stores a new connection with its secrets encrypted and a generated id.
```

```text
Adding GetRequiredService<IRepository<WorkTrackingSystemConnection>>() anywhere in production fails the scan; a store Add that skips SaveChangesAsync stores nothing or plaintext and fails the adapter row.
```

##### Promises

P1

P2

P3

#### Prefactoring

```text
OwnerSettingRefusals.cs holds SettingsOwnerKind (a value record with its own codes) and OwnerSettingRefusals, not variants of one sum type: split-now, move SettingsOwnerKind to API/Helpers/SettingsOwnerKind.cs, same namespace, behaviour unchanged, as a separate commit before the type swap (the nested private record SourcedSetting stays with its owner). Follow-up change it makes easier: swapping the repository dependency of OwnerSettingRefusals. Other S3 files, one decision each: WorkTrackingSystemConnectionsController.cs, WizardsController.cs, TeamsController.cs, PortfoliosController.cs each hold one top-level type, not-applicable; DemoDataService.cs holds one top-level type (its two private records at the end are nested and unrelated), not-applicable; IConnectionStore.cs and ConnectionStore.cs one type each, not-applicable; RepositoryLeakRatchetArchUnitTest.cs follows the S1 decision.
```

```text
OwnerSettingRefusalsTest GREEN before and after the move with an unchanged oracle; namespace and member behaviour unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OwnerSettingRefusalsTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

WizardsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Existing owner of this responsibility; only its connection dependency or members change.
```

IConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:1

CreateNew

```text
Type created in S1 (the file does not exist at DESIGN time, so Extend cannot resolve); this slice only adds one member to it, no second owner.
```

ConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

CreateNew

```text
Type created in S1 (the file does not exist at DESIGN time, so Extend cannot resolve); this slice only adds one member to it, no second owner.
```

##### Impact

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:28

Migrated

```text
GetAll, Add, Save, GetById to the ports; list is materialised, same rows and order.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:73

Migrated

```text
Reset removes every connection; the materialised list makes removal while looping safe.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs\:19

Migrated

```text
Reader only through ApiHelpers variant.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:26

Migrated

```text
Reader only.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:30

Migrated

```text
Reader; filters All() in memory as before.
```

consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:33

Migrated

```text
Reader only.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionStore\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

Changed

```text
New or extended port member, adapter, registration or list edit.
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

###### T3

```text
Over the whole production assembly only Program and Modules.TrackerIntegration.Adapters.Persistence types depend on IRepository<WorkTrackingSystemConnection> (empty allow-list otherwise); ports free of banned types; ApiTypesThatDependOnARepository 14 to 11 only shrinks; whole Architecture namespace green.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheConnectionTableExceptThePortsArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
