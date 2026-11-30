# Architecture brief: story\-6735\-s05h\-a\-small\-table\-ports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, unchanged: ports-and-adapters with classes. Each table gets one persistence role named after what its callers do: a Reader when callers only read, a Store when a caller also writes. A port holds exactly the members its callers use today and nothing else: no IQueryable, Expression, Func, no GetAllByPredicate, and no GetById for tables keyed on Key.
```

#### D2

```text
Ports: IOptionalFeatureReader (OrganisationSetup Contracts: GetAll, FindByKey) and IOptionalFeatureStore (OrganisationSetup Application/OptionalFeatures: Save(changed)); IAppSettingStore, IBlackoutPeriodStore, IRecurringBlackoutRuleStore (OrganisationSetup Application); IOAuthCredentialReader (TrackerIntegration Contracts: FindForConnection, AllByConnection) and IOAuthCredentialStore (TrackerIntegration Application/OAuth: FindForConnection, Add, Update, Save); ILicenseStore (Licensing Application: Current, Add, Remove, Save). The generic Feature callers (FeatureRankChangedForecastTriggerHandler, OverTimeFillTarget, WriteBackService) inject the existing IFeatureRepository, which is the same instance as IRepository<Feature>; narrowing its inheritance stays with a later Story.
```

#### D3

```text
Adapters are plain classes over LighthouseAppContext in Modules/<Context>/Adapters/Persistence (new folders for TrackerIntegration and Licensing). They do not inherit RepositoryBase, so GetByPredicate(Func) does not return on the adapter. Reads use Where(key == value).SingleOrDefault(), so a duplicate still throws as today. Registrations move into each module Add method; Program.cs loses the old IRepository<X> registrations of a slice when that slice empties its rule.
```

#### D4

```text
Reads stay tracked (no AsNoTracking): callers update the row they read and rely on the change tracker. Every store Save is SaveChangesAsync on the request scoped LighthouseAppContext, never a per-table save, so one Save still persists every pending change of every table.
```

#### D5

```text
IAppSettingService and ILicenseService stay the only owners of what a setting and a licence mean; IAppSettingStore and ILicenseStore are persistence roles behind them with no rules. AppSetting keeps read, then Add or Update, then Save: no compare-and-set. LicenseInformation Current() adds no ordering.
```

#### D6

```text
UsageDataMasterSwitch and UsageDataGate read one optional feature through IOptionalFeatureReader from OrganisationSetup Contracts; the platform lane already reads that Contracts folder, so no new kind of edge. UsageDataGate resolves the reader from its scope instead of a repository.
```

#### D7

```text
Ratchet: one oracle file per slice under Architecture/SmallTablePorts, each with an EMPTY allow-list from its own slice on. Rule: no production type outside the composition root (Program) and Services.Implementation.Repositories depends on IRepository<X> for the slice tables, through a constructor parameter, a field, or a generic argument of a call in a method body (GetRequiredService<IRepository<X>>); implementing or inheriting the interface is not a dependency. Shared rule engine and positive-control fixture types are supports created in S1 and left unchanged by S2 to S5; no slice edits another slice oracle or support. The only existing lists that shrink: RepositoryLeakRatchetArchUnitTest ApiTypesThatDependOnARepository (S1 only), PlatformLaneBoundariesArchUnitTest (S1 only), TrackerIntegrationModuleBoundariesArchUnitTest (S4 only), LicensingModuleBoundariesArchUnitTest (S5 only); each is a support of exactly one slice, so no existing list is edited by two slices.
```

#### D8

```text
Layer algebra. Domain: entities OptionalFeature (key Key, Id always 0), AppSetting (key Key), BlackoutPeriod and RecurringBlackoutRule (generated Id), OAuthCredential (one per connection id), LicenseInformation: unchanged, no new state or transition. Application: a port call returns the entity or null (Find*), a list (GetAll), or completes (Save); no new refusal or retry outcome. Adapter: a named read sends WHERE on the key to SQLite and Postgres and returns the same row as a filter over GetAll; an absent key answers null; Remove of an absent id leaves the table unchanged. Infrastructure: no new timeout, partial-failure or recovery path; one Save is one SaveChangesAsync unit of work as today.
```

#### D9

```text
Claim-to-checker: no formal model. Quint, TLA+ and Agda are not used because the moved code has no shared state between actors, no multi-step protocol, no concurrency and no crash window: it is the same tracked read then save inside one request scope. Each claim is checked by an executable test instead: filter parity and Save unit-of-work by the provider parity class per slice (SQLite and SharedPostgresContainer), the dependency law by the per-slice ArchUnit class. Liveness is not applicable: every call is a synchronous bounded request with no waiting or retry. Nothing is claimed as model-checked; runtime is DESIGNED_NOT_BUILT.
```

#### D10

```text
Types: strength is the C# compiler plus ArchUnit IL rules, no proof assistant. Construction safety: a caller can only be built with the port, whose member set cannot express a whole-table predicate; the dependency law is checked on the IL of the whole production assembly, newcomers included. Representable but not excluded by type: a caller that injects the concrete adapter class (the adapters are internal to Adapters/Persistence and the rule counts any type outside them); a raw LighthouseAppContext in a caller (covered by the existing DbContext-from-a-scope guard, not by this rule). Property-based testing: not applicable; every read is on a finite key domain and uses written-out example rows.
```

### Constraints

#### K1

```text
Behaviour-free: same answers, same rows written, same API responses; routes, DTOs, UI, schema and migrations unchanged. Existing tests stay unmodified except lines that only name the old repository type (a mock or a registration); assertions never change. A test that cannot keep its assertion signals a behaviour change: stop and report.
```

#### K2

```text
Scope out: UserProfile, ApiKeyPermission, RefreshLog, TerminologyEntry (feature B); Team, Portfolio and connection repositories; narrowing IFeatureRepository or any role interface inheriting IRepository<T>; changing GetByPredicate or Exists; compare-and-set for app settings.
```

#### K3

```text
Input bounds: the lookup keys are stored values with no declared upper bound beyond the column type (Key string, connection id int, blackout id int); no bound is added or narrowed. AppSetting and OptionalFeature are keyed on Key (primary key, so at most one row per key); OAuthCredential lookups are by WorkTrackingSystemConnectionId and the crafter confirms its uniqueness in the model, keeping SingleOrDefault either way. LicenseInformation has no key promise and no order promise.
```

#### K4

```text
Test time: default budgets apply, no derogation. Each slice adds one ArchUnit class (IL read, run with a 14 GB memory cap) and one provider parity class (SQLite plus SharedPostgresContainer, Docker needed). Fast loop inside a slice: Test-Fast.ps1 plus the slice oracle by name. No scenario tags in test names, titles, categories or comments. A scenario at an application-service port uses ServicePortHarness; a host starts only as a named skeleton or wire contract.
```

#### K5

```text
Commit shape: moves (registrations, harness lines, deleting the old repository class and its test) separate from edits (port, adapter, caller). Comments are rare and say the reason in plain words.
```

#### K6

```text
LicenseInformation has no key promise and no order promise and only one row is ever stored, so the licence store discharges no several-row Current observation: the L1 case of a key present among several rows is not applicable to it. The licence store has Add, Remove and Save only and no change path, so the L3 case of a field changed after a tracked read is not applicable to it.
```
Governed slices: S5

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producers and consumers of the new ports sit in one deployable and change in the same commit as their callers; no wire format, schema, persisted data or release schedule changes, so the primary oracle covers them
```

### Boundaries

```text
Existing public ports: controllers and application services of the slice callers; per-slice ports for the provider tests
```

#### Driven ports

```text
Named reader and store ports with plain adapters over LighthouseAppContext; IFeatureRepository (existing)
```

```text
Callers depend inward on Contracts and Application ports; adapters in Adapters/Persistence depend on the context; no production type outside the composition root and the persistence adapters depends on IRepository<X> for the slice tables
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
Rows a named port read returns for a key or for all rows, on SQLite and on Postgres
```

entity\-or\-null\-or\-list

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

entity\-or\-null

```text
Whether one or several SQL statements were issued
```

### Equality

named\-port\-read

```text
A named read equals the old generic read when it returns the same entity (same key and field values) or null for the same stored rows; list reads compare as sets unless the old read promised an order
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

#### L1

```text
For every stored key set, FindByKey(k) equals the single element of GetAll() with that key, or null when none, on SQLite and Postgres
```

Refinement

Adapter

Modules\/\<Context\>\/Adapters\/Persistence adapters

##### Treatment

Finite

###### Cases

```text
key present among several rows (OptionalFeature rows all with Id 0)
```

```text
key absent returns null
```

```text
connection id present and absent (OAuthCredential)
```

```text
finite key domain, written-out example rows
```

##### Evidence

Integration\/Containers parity classes

#### L2

```text
A store Save persists every pending change of the scoped context, including changes to other tables
```

Invariant

Adapter

Modules\/\<Context\>\/Adapters\/Persistence adapters

##### Treatment

Finite

###### Cases

```text
one pending change of another table is saved by the store Save
```

```text
finite, one example per store
```

##### Evidence

Integration\/Containers parity classes

#### L3

```text
Read then change then Save through a store, read again in a second scope, shows the change (tracked read)
```

RoundTrip

Adapter

Modules\/\<Context\>\/Adapters\/Persistence adapters

##### Treatment

Finite

###### Cases

```text
optional feature field changed
```

```text
OAuth credential token strings round-trip byte for byte
```

```text
finite, written-out rows
```

##### Evidence

Integration\/Containers parity classes

#### L4

```text
No production type outside the composition root and the persistence adapters depends on IRepository<X> for the slice tables, with an empty allow-list
```

Invariant

Application

Architecture\/SmallTablePorts rule classes

##### Treatment

Finite

###### Cases

```text
constructor parameter, field and GetRequiredService generic argument each name a fixture type
```

```text
production assembly names no type
```

```text
finite IL scan of one assembly
```

##### Evidence

Architecture\/SmallTablePorts

#### L5

```text
Remove(id) of an id that no stored row holds changes no stored row and fails nothing, so the table read afterwards equals the table read before, on SQLite and Postgres
```

Invariant

Adapter

Modules\/\<Context\>\/Adapters\/Persistence adapters

##### Treatment

Finite

###### Cases

```text
table with neighbour rows, Remove of an id nobody holds, rows read afterwards equal rows read before (blackout period store and recurring blackout rule store)
```

```text
finite, one absent id per store
```

##### Evidence

Integration\/Containers parity classes

### Refuted

```text
A named read may use AsNoTracking
```

```text
Callers Update the row they read; a detached copy makes Update attach and mark every column modified, so a stale column could overwrite a concurrent change
```

```text
OptionalFeaturesController reads a row then DefaultOptionalFeatureApplier calls Update and Save
```

```text
A rule that reads only constructors finds every dependent
```

```text
UsageDataGate and OverTimeFillTarget take the repository through GetRequiredService<IRepository<X>>(), a generic argument in a method body
```

```text
Positive-control fixture type resolving IRepository<OptionalFeature> through GetRequiredService must be named by the rule
```

```text
FirstOrDefault may replace the old lookup
```

```text
GetByPredicate with SingleOrDefault throws on two matching rows; FirstOrDefault would hide that
```

```text
Two credentials for one connection id: old code throws, FirstOrDefault returns one
```

### Claims

#### C1

```text
Callers of the six tables and the three Feature callers cannot read a whole table by accident
```

```text
A whole-table Func read hides in a new caller and scales with the table
```

Architecture\/SmallTablePorts rule classes

```text
Any production type in the assembly
```

Port members with key\-only parameters

Callers listed in the slice targets

```text
Empty list of dependent types per slice rule
```

```text
Reflection or a variable of another type; a raw LighthouseAppContext in a caller
```

#### C2

```text
Behaviour is unchanged per table
```

```text
A different row, a split unit of work or a different SQL shape reaches users
```

Modules\/\<Context\>\/Adapters\/Persistence adapters

```text
Stored rows of the six tables
```

Adapter classes over LighthouseAppContext

Existing services and controllers

```text
Parity classes plus unmodified existing tests
```

```text
A harness that still registers only the old repository fails at resolve time, loudly
```

### States

Admitted

```text
Port call with an existing key, an absent key (null), a duplicate where the old code threw (still throws)
```

Persistence adapters

Excluded

```text
A port member taking a predicate or exposing IQueryable
```

Port interfaces

Unknown

```text
Whether WorkTrackingSystemConnectionId is unique in the model; callers constructing the concrete adapter by hand in tests
```

Crafter\, confirmed in S4 before the first run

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
ArchUnit IL rule per slice with an empty allow-list and a positive-control fixture; runs in the architecture suite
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
Each port member is built from admitted rows by its adapter and used by a listed caller; provider parity class builds each from stored rows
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
Module Add methods register adapter and port; the service or controller that is the public driving port resolves the port from the same scope; existing API and service tests drive it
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
Resolve-time error in a harness the slice did not touch; caught by the full backend suite before the push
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
Adapters are internal and named in the rule; raw context use is the existing DbContext-from-a-scope guard
```

Architecture suite

#### Y3

SinglePointOfFailure

```text
Assumption: one scoped LighthouseAppContext per request makes Save one unit of work
```

```text
One SaveChangesAsync persists all pending tables
```

```text
None
```

```text
A per-table save splitting the unit of work
```

```text
Pinned by the provider parity Save test; a future change of context lifetime would amend this design
```

Persistence adapters

#### Y4

Stressor

```text
Second set: Epic 6474 pushes first and edits Program.cs registration lines
```

```text
Behaviour and the ratchets
```

```text
Small registration merge conflicts
```

```text
Taking a feature B table in feature A
```

```text
A rebase onto origin/main is authorised for this Story; no file of feature B tables is touched
```

Host

### Architectural tests

#### T1

```text
Each slice rule class holds with an empty allow-list for its tables; the shared engine is unchanged after S1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Architecture.SmallTablePorts"
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOptionalFeatureReader\.cs

Create

```text
Read port: GetAll and FindByKey(key)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/IOptionalFeatureStore\.cs

Create

```text
Write port: Save(changed)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureReader\.cs

Create

```text
Tracked Where(key==value).SingleOrDefault over the context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureStore\.cs

Create

```text
Marks the entity modified then SaveChangesAsync on the scoped context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/DefaultOptionalFeatureApplier\.cs

Extend

```text
Inject the named port instead of IRepository<OptionalFeature>; registration of the new adapters in the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/FeatureOrderingApplier\.cs

Extend

```text
Inject the named port instead of IRepository<OptionalFeature>; registration of the new adapters in the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureOrderingPolicyProvider\.cs

Extend

```text
Inject the named port instead of IRepository<OptionalFeature>; registration of the new adapters in the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs

Extend

```text
Inject the named port instead of IRepository<OptionalFeature>; registration of the new adapters in the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Inject the named port instead of IRepository<OptionalFeature>; registration of the new adapters in the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs

Extend

```text
Inject IOptionalFeatureReader; routes, attributes and responses unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataMasterSwitch\.cs

Extend

```text
Take IOptionalFeatureReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataGate\.cs

Extend

```text
Resolve IOptionalFeatureReader from the scope
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<OptionalFeature> registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OptionalFeaturePortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OptionalFeaturePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OptionalFeatureReadsParityOnBothProvidersTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OptionalFeatureReadsParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Run the optional-feature ArchUnit class over the production assembly IL; run OptionalFeatureReadsParityOnBothProvidersTests, which seeds optional-feature rows (several with Id 0) on SQLite and SharedPostgresContainer and calls IOptionalFeatureReader.FindByKey and GetAll, and IOptionalFeatureStore.Save then reads again in a second scope
```

```text
The rule names no production type depending on IRepository<OptionalFeature> (it names each positive-control fixture); FindByKey returns the same single row as a filter over GetAll, null for a missing key, rows with Id 0 told apart by key, the recorded statement carries a WHERE on Key, and a changed field is read back after Save
```

```text
Re-adding IRepository<OptionalFeature> to any caller (constructor, field or GetRequiredService) turns the rule red naming that type; a FindByKey that reads the whole table drops the WHERE and fails the statement check
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S1 delta: IOptionalFeatureReader and IOptionalFeatureStore with plain adapters over LighthouseAppContext; six callers (two appliers, policy provider, OptionalFeaturesController, UsageDataMasterSwitch, UsageDataGate) and the optional-feature read of AppSettingService move off IRepository<OptionalFeature>; the shared rule engine and positive-control fixtures are created here; OptionalFeaturesController leaves ApiTypesThatDependOnARepository (23 to 22), UsageDataGate and UsageDataMasterSwitch leave the platform-lane boundary list; the old OptionalFeatureRepository, its registration and its test are deleted in a move commit after the callers have moved.
```

##### Constraints

None.

##### Reuse

IOptionalFeatureReader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:15

CreateNew

```text
No existing owner offers a key lookup on OptionalFeature; Contracts folder because the API, the platform lane and two Application services all read it
```

IOptionalFeatureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/DefaultOptionalFeatureApplier\.cs\:11

CreateNew

```text
Two appliers write one changed row; no existing owner has a one-member write port
```

OrganisationStructureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:8

Reuse

```text
Pattern reused: plain adapter class over LighthouseAppContext, not RepositoryBase
```

OptionalFeature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/OptionalFeatures\/OptionalFeature\.cs\:3

Reuse

```text
The entity stays the data owner; it keeps its behaviour and the controller still returns it, so the JSON is unchanged
```

OptionalFeatureReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureReader\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

OptionalFeatureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

FeatureOrderingPolicyProvider

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureOrderingPolicyProvider\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

FeatureOrderingApplier

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/FeatureOrderingApplier\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

IOptionalFeatureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/IOptionalFeatureStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

IOptionalFeatureReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOptionalFeatureReader\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

UsageDataGate

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataGate\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

UsageDataMasterSwitch

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataMasterSwitch\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

AppSettingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:12

Extend

```text
The service stays the caller of the optional-feature reader for the ordering key; only its constructor dependency changes
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOptionalFeatureReader\.cs\:1

Changed

```text
New contract
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/IOptionalFeatureStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureReader\.cs\:1

Changed

```text
New adapter
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/DefaultOptionalFeatureApplier\.cs\:11

Migrated

```text
Ctor takes IOptionalFeatureStore
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/FeatureOrderingApplier\.cs\:16

Migrated

```text
Ctor takes IOptionalFeatureStore
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureOrderingPolicyProvider\.cs\:14

Migrated

```text
Ctor takes IOptionalFeatureReader
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:14

Migrated

```text
Takes IOptionalFeatureReader for its one optional-feature read; the AppSetting repository stays until S2
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:15

Migrated

```text
Takes IOptionalFeatureReader; leaves ApiTypesThatDependOnARepository
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataMasterSwitch\.cs\:7

Migrated

```text
Takes IOptionalFeatureReader; edge leaves the platform-lane boundary list
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataGate\.cs\:23

Migrated

```text
Resolves IOptionalFeatureReader; edge leaves the platform-lane boundary list
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:13

Changed

```text
Registers the two ports with their adapters
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1288

Changed

```text
IRepository<OptionalFeature> registration removed in the move commit
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:69

Changed

```text
OptionalFeaturesController entry removed from ApiTypesThatDependOnARepository
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:45

Changed

```text
UsageDataGate and UsageDataMasterSwitch repository edges removed
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
Test sources are globbed; no project metadata change. Existing test classes that only name IRepository<OptionalFeature> in a mock or a harness registration are edited in set-up lines only, assertions unchanged
```

##### Agreement

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/DefaultOptionalFeatureApplier\.cs\:11

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/FeatureOrderingApplier\.cs\:16

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureOrderingPolicyProvider\.cs\:14

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:14

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:15

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataMasterSwitch\.cs\:7

Consumer

Migrated

```text
Same commit as the port, one deployable
```

IRepository\<OptionalFeature\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataGate\.cs\:23

Consumer

Migrated

```text
Resolved through GetRequiredService in a method body; the rule counts it
```

IOptionalFeatureReader and IOptionalFeatureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OptionalFeatureReader\.cs\:1

Producer

Migrated

```text
New producer registered in the module Add method
```

OptionalFeature JSON returned by OptionalFeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:15

Producer

UnchangedCompatible

```text
The controller still returns the entity; fields and names unchanged
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/OptionalFeatures/DefaultOptionalFeatureApplier.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/OptionalFeatures/FeatureOrderingApplier.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/FeatureOrderingPolicyProvider.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/AppSettingService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/OrganisationSetupModule.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/OptionalFeaturesController.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Platform/UsageData/UsageDataMasterSwitch.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Platform/UsageData/UsageDataGate.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

##### Boundaries

```text
OptionalFeaturesController routes and the IOptionalFeatureApplier registry (existing public ports); IOptionalFeatureReader.GetAll and FindByKey for the provider test
```

###### Driven ports

```text
IOptionalFeatureReader, IOptionalFeatureStore (OptionalFeatureReader and OptionalFeatureStore over LighthouseAppContext)
```

```text
API, Platform lane and Application services depend on Contracts/Application ports; adapters in Adapters/Persistence depend on the context; nothing outside the adapters depends on IRepository<OptionalFeature>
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

None.

##### Architectural tests

###### T2

```text
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<OptionalFeature> (constructor, field, method-body generic argument); empty allow-list; fixtures prove each of the three forms is named
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OptionalFeaturePortsArchUnitTest\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OptionalFeaturePortsArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs

Create

```text
Persistence role: FindByKey, Add, Update, Save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs

Create

```text
Tracked Where(Key==key).SingleOrDefault; Save is SaveChangesAsync on the scoped context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs

Extend

```text
Inject IAppSettingStore; GetByPredicate sites become FindByKey
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Register the store
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<AppSetting> registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AppSettingPortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AppSettingPortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AppSettingStoreParityOnBothProvidersTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

None.

None.

#### Public oracle

```text
Run the app-setting ArchUnit class; run AppSettingStoreParityOnBothProvidersTests on SQLite and SharedPostgresContainer: FindByKey, then Add, then Update, then Save, read back in a second scope, with a pending change of another table saved by the same Save
```

```text
No production type depends on IRepository<AppSetting>; FindByKey returns the same row as a filter over GetAll and null for an absent key; the recorded statement carries a WHERE on Key; the written value is read back; the other table pending change is saved too
```

```text
Re-adding IRepository<AppSetting> to AppSettingService turns the rule red; a Save that saves only its own table leaves the other change unsaved and fails; a FindByKey over the whole table drops the WHERE and fails
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S2 delta: IAppSettingStore (FindByKey, Add, Update, Save) and its adapter; AppSettingService, the only caller, drops IRepository<AppSetting>; its 7 key lookups become FindByKey; read, then Add or Update, then Save is kept (no compare-and-set); the old AppSettingRepository and registration are deleted in a move commit. Engine and fixtures from S1 are reused unchanged.
```

##### Constraints

None.

##### Reuse

IAppSettingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IAppSettingService\.cs\:6

Reuse

```text
Stays the single owner of what a setting means; a second service would duplicate it, so the new port is a persistence role with no rules
```

IAppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:14

CreateNew

```text
No existing owner offers a keyed read and write of AppSetting without the generic repository
```

AppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

IAppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:14

Migrated

```text
Ctor takes IAppSettingStore; AppSettingService leaves the repository dependency entirely
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:13

Changed

```text
Registers IAppSettingStore
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1287

Changed

```text
IRepository<AppSetting> registration removed in the move commit
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
Two test files name IRepository<AppSetting>; set-up lines only, assertions unchanged; no project metadata change
```

##### Agreement

IRepository\<AppSetting\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AppSettingService\.cs\:14

Consumer

Migrated

```text
Only caller; same commit as the store
```

IAppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/AppSettingStore\.cs\:1

Producer

Migrated

```text
New producer registered in the module Add method
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/AppSettingService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/OrganisationSetupModule.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

##### Boundaries

```text
IAppSettingService (existing owner of what a setting means) and IAppSettingStore for the provider test
```

###### Driven ports

```text
IAppSettingStore (AppSettingStore over LighthouseAppContext)
```

```text
AppSettingService depends on IAppSettingStore in Application; the adapter depends on the context; no rule lives in the store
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

None.

##### Architectural tests

###### T3

```text
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<AppSetting>; empty allow-list; the shared fixture for AppSetting is named
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AppSettingPortsArchUnitTest\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AppSettingPortsArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IBlackoutPeriodStore\.cs

Create

```text
Persistence role for blackout periods
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleStore\.cs

Create

```text
Persistence role for recurring rules; shared by two services
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/BlackoutPeriodStore\.cs

Create

```text
Adapter over the context; Exists(id) and Remove(id) of an absent id change nothing
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/RecurringBlackoutRuleStore\.cs

Create

```text
Adapter over the context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs

Extend

```text
Inject both stores
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs

Extend

```text
Inject IRecurringBlackoutRuleStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Register the stores
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the two IRepository registrations
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/BlackoutPortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutPortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutStoresParityOnBothProvidersTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/BlackoutForecastShiftSeamArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Run the blackout ArchUnit class; run BlackoutStoresParityOnBothProvidersTests on SQLite and SharedPostgresContainer: GetAll, FindById, Exists(id), Remove(id) of a present and of an absent id, Add then Save, for both stores
```

```text
No production type depends on the two generic repositories; each read returns the same rows as the old generic read; Remove of an absent id leaves the table unchanged and Exists answers false; an added row is read back with its generated id in a second scope
```

```text
Re-adding either generic repository to a service turns the rule red; a Remove that deletes a neighbour row on an absent id fails the unchanged-table check
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S3 delta: IBlackoutPeriodStore and IRecurringBlackoutRuleStore (GetAll, FindById, Add, Exists(id), Remove(id), Save) with adapters; BlackoutPeriodService (periods, and GetAll of rules) and RecurringBlackoutRuleService move over; ids are generated and real, so id lookup stays; old repositories and registrations deleted in a move commit; the seam test BlackoutForecastShiftSeamArchUnitTest is a support because its text names IRepository<BlackoutPeriod>: the crafter checks the rule still reads true and corrects the wording.
```

##### Constraints

None.

##### Reuse

IBlackoutPeriodStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:10

CreateNew

```text
No existing owner of blackout persistence beyond the generic repository
```

IRecurringBlackoutRuleStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:9

CreateNew

```text
BlackoutPeriodService reads GetAll of rules too, so one store for both callers
```

BlackoutPeriodStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/BlackoutPeriodStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

RecurringBlackoutRuleStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/RecurringBlackoutRuleStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

IBlackoutPeriodStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IBlackoutPeriodStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

IRecurringBlackoutRuleStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IBlackoutPeriodStore\.cs\:1

Changed

```text
New port
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/BlackoutPeriodStore\.cs\:1

Changed

```text
New adapter
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/RecurringBlackoutRuleStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:10

Migrated

```text
Ctor takes the two stores
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:9

Migrated

```text
Ctor takes the rule store
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:13

Changed

```text
Registers the two stores
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1291

Changed

```text
IRepository<BlackoutPeriod> and IRepository<RecurringBlackoutRule> registrations removed in the move commit
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/BlackoutForecastShiftSeamArchUnitTest\.cs\:1

Changed

```text
Wording that names IRepository<BlackoutPeriod> is corrected if the rule no longer reads true
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
About 48 test files name the old repositories in set-up lines; assertions unchanged; no project metadata change
```

##### Agreement

IRepository\<BlackoutPeriod\> and IRepository\<RecurringBlackoutRule\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:10

Consumer

Migrated

```text
Same commit as the stores
```

IRepository\<BlackoutPeriod\> and IRepository\<RecurringBlackoutRule\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:9

Consumer

Migrated

```text
Same commit as the stores
```

IBlackoutPeriodStore and IRecurringBlackoutRuleStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/BlackoutPeriodStore\.cs\:1

Producer

Migrated

```text
New producers registered in the module Add method
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/BlackoutPeriodService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Application/RecurringBlackoutRuleService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/OrganisationSetupModule.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

##### Boundaries

```text
IBlackoutPeriodService and IRecurringBlackoutRuleService (existing); the two stores for the provider test
```

###### Driven ports

```text
IBlackoutPeriodStore, IRecurringBlackoutRuleStore (adapters over LighthouseAppContext)
```

```text
Services depend on Application stores; adapters depend on the context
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

None.

##### Architectural tests

###### T4

```text
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<BlackoutPeriod> or IRepository<RecurringBlackoutRule>; empty allow-list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/BlackoutPortsArchUnitTest\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutPortsArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOAuthCredentialReader\.cs

Create

```text
Read port: FindForConnection and AllByConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs

Create

```text
Write port: FindForConnection, Add, Update, Save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialReader\.cs

Create

```text
Tracked Where on connection id, SingleOrDefault; dictionary built in the adapter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs

Create

```text
Tracked-entity write path; Save is SaveChangesAsync on the scoped context; no decrypt or log member
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs

Extend

```text
Inject IOAuthCredentialReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs

Extend

```text
Inject IOAuthCredentialStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Inject IOAuthCredentialReader; drops its own ToDictionary; routes and responses unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackService\.cs

Extend

```text
Inject IOAuthCredentialReader and IFeatureRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandler\.cs

Extend

```text
Inject IFeatureRepository
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Extend

```text
Resolve IFeatureRepository instead of IRepository<Feature> from the service provider
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Register reader and store
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<OAuthCredential> registration; the IRepository<Feature> alias stays for IFeatureRepository inheritance
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OAuthCredentialAndFeaturePortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OAuthCredentialAndFeaturePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OAuthCredentialReadsParityOnBothProvidersTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Run the OAuth-and-Feature ArchUnit class; run OAuthCredentialReadsParityOnBothProvidersTests on SQLite and SharedPostgresContainer: FindForConnection and AllByConnection over stored credentials, a write through the store read back by the reader in a second scope
```

```text
No production type depends on IRepository<OAuthCredential> or IRepository<Feature>, and the three Feature callers are not in the rule output; FindForConnection and AllByConnection equal the old filter over GetAll; the encrypted token strings round-trip byte for byte; the recorded statement carries a WHERE on the connection id
```

```text
Re-adding IRepository<Feature> to OverTimeFillTarget through GetRequiredService turns the rule red naming it; a store that re-encodes a token string fails the byte comparison; an AllByConnection that drops a credential fails the parity check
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
S4 delta: IOAuthCredentialReader (TrackerIntegration Contracts: FindForConnection, AllByConnection built in the adapter) and IOAuthCredentialStore (Application/OAuth: FindForConnection, Add, Update, Save); ConnectionHealthService, OAuthService, WorkTrackingSystemConnectionsController and WriteBackService move over, and the three generic Feature callers (FeatureRankChangedForecastTriggerHandler, OverTimeFillTarget, WriteBackService) inject the existing IFeatureRepository, a type swap only: it still inherits IRepository<Feature>, and narrowing it is a later Story. SecretCustodyService is untouched. The unique index on WorkTrackingSystemConnectionId is confirmed in the model and noted in the parity class; SingleOrDefault is kept. ConnectionHealthService and OAuthService edges leave the TrackerIntegration boundary list; the Forecasting boundary list may need the new Contracts edge to the reader, found by running the architecture classes.
```

##### Constraints

None.

##### Reuse

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:5

Reuse

```text
Already registered as the same instance as IRepository<Feature> (Program.cs 1277); the three generic Feature callers use it, which is a type swap that clears the rule and not a narrowing
```

IOAuthCredentialReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:13

CreateNew

```text
No existing owner: IWriteBackTarget serves write-back targets, not credential reads; Contracts because Forecasting and the API read it
```

IOAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:13

CreateNew

```text
OAuthService is the only writer; SecretCustodyService re-keys on the context directly and stays untouched
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

OverTimeFillTarget

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

FeatureRankChangedForecastTriggerHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandler\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

WriteBackService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackService\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

OAuthCredentialReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialReader\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

OAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

ConnectionHealthService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

IOAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

IOAuthCredentialReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOAuthCredentialReader\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOAuthCredentialReader\.cs\:1

Changed

```text
New contract
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthCredentialStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialReader\.cs\:1

Changed

```text
New adapter
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:14

Migrated

```text
Takes the reader; edge leaves the TrackerIntegration boundary list
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:13

Migrated

```text
Takes the store; edge leaves the TrackerIntegration boundary list
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:25

Migrated

```text
Takes the reader; stays on ApiTypesThatDependOnARepository because it still injects the connection repository
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackService\.cs\:11

Migrated

```text
Takes the reader and IFeatureRepository
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandler\.cs\:16

Migrated

```text
Takes IFeatureRepository
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:21

Migrated

```text
Resolves IFeatureRepository; stays on FilesThatCallGetAllByPredicate because it still calls GetAllByPredicate
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:1

Changed

```text
Registers reader and store
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1367

Changed

```text
IRepository<OAuthCredential> registration removed in the move commit
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:135

Changed

```text
ConnectionHealthService and OAuthService repository edges removed
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:69

UnchangedCompatible

```text
Not edited in S4: WorkTrackingSystemConnectionsController and OverTimeFillTarget stay on their lists, so S1 is the only slice that edits this file
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
Test files naming IRepository<OAuthCredential> or IRepository<Feature> change set-up lines only; assertions unchanged; no project metadata change
```

##### Agreement

IRepository\<OAuthCredential\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:14

Consumer

Migrated

```text
Same commit as the reader
```

IRepository\<OAuthCredential\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs\:13

Consumer

Migrated

```text
Same commit as the store
```

IRepository\<OAuthCredential\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:25

Consumer

Migrated

```text
Same commit as the reader
```

IRepository\<OAuthCredential\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackService\.cs\:11

Consumer

Migrated

```text
Same commit as the reader
```

IRepository\<Feature\> generic consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackService\.cs\:11

Consumer

Migrated

```text
Swaps to IFeatureRepository, the same instance
```

IRepository\<Feature\> generic consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandler\.cs\:16

Consumer

Migrated

```text
Swaps to IFeatureRepository, the same instance
```

IRepository\<Feature\> generic consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:21

Consumer

Migrated

```text
Swaps to IFeatureRepository resolved from the provider
```

IOAuthCredentialReader and IOAuthCredentialStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/OAuthCredentialReader\.cs\:1

Producer

Migrated

```text
New producers registered in the module Add method
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/TrackerIntegration/Application/OAuth/OAuthService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/API/WorkTrackingSystemConnectionsController.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Forecasting/Application/WriteBack/WriteBackService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Forecasting/Application/Policies/FeatureRankChangedForecastTriggerHandler.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/FlowMetrics/Application/OverTimeFillTarget.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/TrackerIntegration/TrackerIntegrationModule.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

##### Boundaries

```text
OAuthService, ConnectionHealthService, WorkTrackingSystemConnectionsController and WriteBackService (existing); the reader and store for the provider test
```

###### Driven ports

```text
IOAuthCredentialReader, IOAuthCredentialStore (adapters over LighthouseAppContext); IFeatureRepository (existing)
```

```text
API and Forecasting read TrackerIntegration Contracts; OAuthService uses the Application store; adapters depend on the context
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

###### L6

```text
An OAuth credential added through the store is stored with its tokens protected exactly once and the reader returns the same tokens that were added; saving a changed credential leaves the stored token strings byte for byte as they were
```

Invariant

Adapter

Modules\/\<Context\>\/Adapters\/Persistence adapters

###### Treatment

Finite

###### Cases

```text
credential added on SQLite and on Postgres, read back in a second scope, stored text protected once
```

```text
changed credential saved, stored token strings equal the seed
```

```text
finite, written-out credential rows
```

###### Evidence

Integration\/Containers parity classes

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
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<OAuthCredential> or IRepository<Feature> (constructor, field, GetRequiredService argument); interface inheritance by IFeatureRepository is not a dependency; empty allow-list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OAuthCredentialAndFeaturePortsArchUnitTest\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OAuthCredentialAndFeaturePortsArchUnitTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/ILicenseStore\.cs

Create

```text
Persistence role: Current, Add, Remove(id), Save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Persistence\/LicenseStore\.cs

Create

```text
Current is the first row with no ordering; Save is SaveChangesAsync on the scoped context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/LicenseService\.cs

Extend

```text
Inject ILicenseStore
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/LicensingModule\.cs

Extend

```text
Register the store
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Remove the IRepository<LicenseInformation> registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/LicensePortsArchUnitTest\.cs

#### Verification

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicensePortsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicenseStoreParityOnBothProvidersTests"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LicenseStoreParityOnBothProvidersTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Run the licence ArchUnit class; run LicenseStoreParityOnBothProvidersTests on SQLite and SharedPostgresContainer: Current over one stored row and over none, Add then Save, Remove(id) then Save, read back in a second scope
```

```text
No production type depends on IRepository<LicenseInformation>; Current returns the same row as GetAll().FirstOrDefault() (no order promised, one row in the test) and null for an empty table; a removed row is gone after Save
```

```text
Re-adding IRepository<LicenseInformation> to LicenseService turns the rule red; a Current that returns a different row than the first or throws on an empty table fails
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S5 delta: ILicenseStore (Current, Add, Remove(id), Save) and its adapter; LicenseService, the only caller, drops IRepository<LicenseInformation>; Current() is the first row exactly as GetAll().FirstOrDefault() does, with no ordering added; the LicenseService edge leaves the Licensing boundary list; old LicenseInformationRepository, its registration and its test are deleted or moved in a move commit.
```

##### Constraints

None.

##### Reuse

ILicenseService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/LicenseService\.cs\:10

Reuse

```text
Stays the single owner of what the licence means; the store is a persistence role with no rules
```

ILicenseStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/LicenseService\.cs\:10

CreateNew

```text
No existing owner of licence persistence beyond the generic repository
```

LicenseStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Persistence\/LicenseStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

ILicenseStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/ILicenseStore\.cs\:1

CreateNew

```text
New file for the named port or its adapter; no existing type safely owns it (the generic repository is replaced, not extended)
```

LicensingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/LicensingModule\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this responsibility; changed in place to take the named port, no second owner is created
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/ILicenseStore\.cs\:1

Changed

```text
New port
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Persistence\/LicenseStore\.cs\:1

Changed

```text
New adapter
```

caller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/LicenseService\.cs\:10

Migrated

```text
Ctor takes ILicenseStore; edge leaves the Licensing boundary list
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/LicensingModule\.cs\:1

Changed

```text
Registers ILicenseStore
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1290

Changed

```text
IRepository<LicenseInformation> registration removed in the move commit
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs\:128

Changed

```text
LicenseService repository edge removed
```

test\-harness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Lighthouse\.Backend\.Tests\.csproj\:1

UnchangedCompatible

```text
LicenseInformationRepositoryTest moves with the repository; one test file names IRepository<LicenseInformation> in a set-up line; assertions unchanged; no project metadata change
```

##### Agreement

IRepository\<LicenseInformation\> consumers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Application\/LicenseService\.cs\:10

Consumer

Migrated

```text
Only caller; same commit as the store
```

ILicenseStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Persistence\/LicenseStore\.cs\:1

Producer

Migrated

```text
New producer registered in the module Add method
```

##### Not applicable

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Licensing/Application/LicenseService.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Modules/Licensing/LicensingModule.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

prefactoring

```text
Lighthouse.Backend/Lighthouse.Backend/Program.cs holds one top-level type (or is new), so nothing splits and no move precedes the behaviour change; the file is changed in the edit commit only
```

##### Boundaries

```text
ILicenseService (existing owner of what the licence means); ILicenseStore for the provider test
```

###### Driven ports

```text
ILicenseStore (LicenseStore over LighthouseAppContext)
```

```text
LicenseService depends on ILicenseStore in Application; the adapter depends on the context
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

None.

##### Architectural tests

###### T6

```text
No production type outside the composition root and Services.Implementation.Repositories depends on IRepository<LicenseInformation>; empty allow-list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/LicensePortsArchUnitTest\.cs

```text
systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicensePortsArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
