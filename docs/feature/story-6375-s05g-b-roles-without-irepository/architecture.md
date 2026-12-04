# Architecture brief: story\-6375\-s05g\-b\-roles\-without\-irepository

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
IRepository<T> becomes internal, not deleted, at S5, keeping its nine members (Add, ApplyConcurrencyTokenForEdit, GetAll, GetById, Remove(int), Remove(T?), Update, Save, Exists(int)). It stays the contract of RepositoryBase<T>, the persistence adapters and the composition root; tests reach it through the existing InternalsVisibleTo Lighthouse.Backend.Tests, and one csproj item InternalsVisibleTo DynamicProxyGenAssembly2 lets Moq proxy it. Guarantee ceiling: internal is visible to the whole assembly (ADR-289 keeps one assembly), so who may hold it inside the assembly is enforced by the S5 architecture test, not the compiler; outside the assembly it cannot be named. Rejected: delete it (forces several hundred container-seeding tests onto another route with no consumer benefit); keep it public (the end state would hold only by a test).
```
Governed slices: S5

#### D2

```text
Consequence of the delivered feature A for S5: UnitReader already takes TeamRepository and PortfolioRepository as concrete classes and Program.cs registers both by type with forwards of IRepository<Team>, IRepository<Portfolio> and IPortfolioRepository to the same scoped instance. UnitReader therefore names no IRepository<T> and stays public sealed; S5 changes it only for the two counts. UnitStore, ConnectionReader and ConnectionStore take IRepository<T> in a public constructor and become internal sealed at S5 (a public type cannot expose an internal parameter type). Rejected: an ITeamRepository port (an interface with one caller).
```
Governed slices: S5

#### D3

```text
The generic users move onto IUnitReader. UpdateServiceBase<TEntity> gets protected abstract IReadOnlyList<TEntity> StoredEntities(IServiceScope scope); UpdateAll keeps creating its own scope and iterates StoredEntities(scope) where it iterated repository.GetAll().ToList(); TeamUpdater returns IUnitReader.AllTeams(), PortfolioUpdater and ForecastUpdater return IUnitReader.AllPortfolios(), each resolved from the scope handed in. The base class then holds no repository. LicenseGuardAttribute reads two new IUnitReader members, TeamCount() and PortfolioCount(), counted in the database, where it did GetAll().Count(). ApiHelpers loses its two generic IRepository overloads (no caller); the IConnectionReader overload stays. AllTeams() and AllPortfolios() delegate to the same TeamRepository.GetAll and PortfolioRepository.GetAll overrides that IRepository<Team> and IRepository<Portfolio> resolve to today, so the refresh scan loads the same graph and no narrower read is added. Rejected: AllTeams().Count for the guard (loads a graph to count); TeamCountsByConnection sum (drops units with no connection).
```
Governed slices: S5

#### D4

```text
The four Forecasting readers of IPortfolioRepository stay on it: they use only its named reads, so removing the IRepository<Portfolio> base narrows them with no edit. A Forecasting-owned portfolio read port is a follow-up improvement item, not this Story.
```
Governed slices: S3

#### D5

```text
ADR-290 (Proposed) and ADR-163 (Proposed) move to Accepted at S5 finalize with the maintainer's yes, ADR-163 gaining one line pointing to ADR-290. Durable SSOT edits at S5: ARCHITECTURE.md section 8 states IRepository<T> is internal to the persistence layer; ADR-270 updates the line that lists IRepository<T> and RepositoryBase<T> outside the modules and every listed-edge row naming IRepository that the slices remove.
```
Governed slices: S5

#### D6

```text
Carried from feature A: the A5 check that repository members called by UnitReader take and return no filter or query type scopes to members declared on repository types. Once the role ports stop extending IRepository<T>, the S5 oracle also asserts that every member declared on the fourteen role ports takes and returns no IQueryable, Expression, Func or Action, by reflection over the ports.
```
Governed slices: S5

#### D7

```text
Each role port declares only the members its production consumers call, by the same signature as IRepository<T>, and inherits nothing from it. Target, decided by the compiler when the base is removed: IFeatureRepository GetAll, GetById, Save, Add (keeps IFeatureListReader); IWorkItemRepository GetAll, Add, Update, Remove(int), Save; the two state-transition ports Remove(T), Save; the two blocked-transition ports Add, Update, Save; IDeliveryRepository GetById, Add, Remove(int), Save, ApplyConcurrencyTokenForEdit; IDeliveryMetricSnapshotRepository Save; IApiKeyRepository GetAll, GetById, Add, Remove(int), Exists(int), Save; the four Flow metrics snapshot ports Add, Save; IPortfolioRepository none. A member a consumer calls that the list misses is declared where it is used, never inherited. Repository classes keep their public RepositoryBase<T> members, which implement the declared ones implicitly. Rejected: re-declaring all nine members on every port (a renamed IRepository<T>).
```
Governed slices: S1, S2, S3, S4

#### D8

```text
Ratchet shape for this feature: one shared test-owned rule, RolePortRule.InheritsTheGenericRepository(type), true when a type is assignable to any constructed IRepository<> directly, through another interface or through several bases; one oracle class per slice under Lighthouse.Backend.Tests/Architecture/RolePorts/ naming its ports; fixtures per way of inheriting (direct base, base through another interface, two bases, generic constraint) plus a clean port as negative control, in RolePortFixtures. RolePortRule and its fixtures are created at S1 and owned by the acceptance designer; S2 to S5 reuse them, never copy. The S5 oracle adds the assembly-wide IL scan (IlDependencies) for any T. ApiTypesThatDependOnARepository stays (controllers on role ports are out of scope) and only shrinks.
```
Governed slices: S1, S2, S3, S4, S5

#### D9

```text
Improve the tests you touch: a touched unit-test class mocks the narrowed port, not IRepository<T>; a touched HostUsersStillToMove row moves to the application-service port (ServicePortHarness) or unit level in the same commit. Test files the compile breaks when a base is removed are re-wired mechanically in the slice that breaks them (a type name or a registration), never changing what a test asserts; they are found by the compile, so they are not enumerated here beyond the files already known.
```
Governed slices: S1, S2, S3, S4, S5

#### D10

```text
Test seeding after a port narrows: a test that needs a member its role port no longer declares resolves the same scoped instance as IRepository<T> (internal, reachable through InternalsVisibleTo). Where the entity has no IRepository<T> registration (WorkItem, the four transitions, Delivery, DeliveryMetricSnapshot, ApiKey, the four snapshots), Program.cs or FlowMetricsModule registers the repository class by type and forwards both the role port and IRepository<T> to it, one instance per scope, as Program.cs already does for TeamRepository and PortfolioRepository; added only when a compile error asks for it. The existing IRepository<Feature> forward resolves IFeatureRepository and stops compiling at S3, so FeatureRepository is registered by type there and IFeatureRepository, IFeatureListReader and IRepository<Feature> forward to it. ServicePortHarness mirrors module registrations; each slice checks the harness reaches a forward it adds. Rejected: a seeding helper over LighthouseAppContext; declaring test-only members on a port.
```
Governed slices: S1, S2, S3, S4, S5

#### D11

```text
Formal verification: no model. Every claim is a structural law over compiled types or IL, or an equality of one call delegated to the same scoped repository; no shared state, multi-step protocol, concurrency or crash window is added. Checkers per claim: the C# compiler (a public interface cannot extend an internal one; a public type cannot expose an internal type), RolePortRule by reflection, the Mono.Cecil IL scan through IlDependencies, and the existing GREEN tests plus the UnitReader count tests for behaviour.
```
Governed slices: S1, S2, S3, S4, S5

#### D12

```text
One push after S5. Program.cs is edited across S2 to S5, which forces the full backend integration suite; S1 to S4 are committed locally after their oracle and the fast loop are GREEN, and the full gates run once before the push.
```
Governed slices: S1, S2, S3, S4, S5

#### D13

```text
Carriers and owners. Decision carrier: each role port interface owns its declared member set (Services/Interfaces/Repositories and Modules/FlowMetrics/Application); IRepository<T> is owned by the persistence layer (Services/Interfaces/Repositories, internal). Effects: the repository classes on the scoped LighthouseAppContext, unchanged. Errors: no new error type; the existing exceptions of RepositoryBase<T> pass through unchanged. Per-process state: one repository instance per DI scope, owned by the composition root (Program.cs, FlowMetricsModule). Cross-layer algebra: domain unchanged (no entity or rule changes); application states are the declared member sets of the ports, operations are the same calls, observation is which members compile; adapter states are the repository classes implementing the declared members through RepositoryBase<T>; infrastructure states are the registrations, observation one instance per scope. Paradigm object_oriented: interface segregation by role; no new production class.
```
Governed slices: S1, S2, S3, S4, S5

### Constraints

#### K1

```text
Order: S1 to S4 precede S5, because a public role port cannot extend an internal interface (compile error CS0061).
```
Governed slices: S5

#### K2

```text
Behaviour-free: no schema, migration, route, response, status code, copy or UI change; no frontend file changes.
```
Governed slices: S1, S2, S3, S4, S5

#### K3

```text
Role port members take and return no IQueryable, Expression, Func or Action.
```
Governed slices: S1, S2, S3, S4, S5

#### K4

```text
IRepository<T> keeps its nine members with unchanged signatures; no stored or validated input changes, so no input bound applies (stated absence of a bound).
```
Governed slices: S1, S2, S3, S4, S5

#### K5

```text
A forward added to Program.cs or a module resolves the registered class, giving one repository instance per scope; no forward is added unless a compile error asks for it.
```
Governed slices: S1, S2, S3, S4, S5

#### K6

```text
Boundary and ratchet lists only shrink: an IRepository listed-edge row leaves in the commit that removes the edge, never earlier or later; ApiTypesThatDependOnARepository goes from 11 to 10 at S5 (ApiHelpers leaves).
```
Governed slices: S4, S5

#### K7

```text
Test runs: single-term dotnet test filters; architecture classes run one at a time as background jobs; code-fact is not used (memory).
```
Governed slices: S1, S2, S3, S4, S5

### Reuse

IlDependencies

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs\:30

Reuse

```text
Reads the compiled production module once per class; the S5 assembly-wide scan uses it instead of a second IL reader.
```

RolePortRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:15

CreateNew

```text
SmallTablePortsRule decides which types reach a table through IL; no existing rule decides whether an interface is assignable to a constructed IRepository<>. RolePortRule is the one owner of that check, shaped like SmallTablePortsRule.
```

RepositoryBase

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:9

Reuse

```text
Its public members implement the members each role port declares, by the same signature, so no repository class changes.
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:18

Extend

```text
Already published by Organisation set-up with AllTeams and AllPortfolios; the updaters reuse those, and the licence guard needs two counts it lacks. IOrganisationStructureQuery is the fallback if the Licensing boundary test lists edges by type.
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:31

Extend

```text
Its ApiTypesThatDependOnARepository list loses ApiHelpers when the generic overloads go.
```

### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:5

Changed

```text
Becomes internal at S5; members unchanged.
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:71

Changed

```text
One InternalsVisibleTo DynamicProxyGenAssembly2 item at S5; no package, project reference, manifest or lock change.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1272

Changed

```text
Repository classes registered by type with role port and IRepository<T> forwards where the compile asks (S2 to S4); FeatureRepository by type at S3.
```

public\-api

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:11

Changed

```text
Two generic overloads with no caller are deleted at S5; the IConnectionReader overload used by WizardsController and WorkTrackingSystemConnectionController is unchanged.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

UnchangedCompatible

```text
Role-port consumers that call only declared members compile without edits; the compiler is the exact check.
```

export

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:1

UnchangedCompatible

```text
Routes, DTOs and payloads unchanged; IRepository<T> leaves the public surface of the assembly, which no other assembly references (Lighthouse.Clients uses the HTTP API).
```

### Agreement

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:5

Producer

Migrated

```text
Becomes internal; same members.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:9

Producer

UnchangedCompatible

```text
A public class may implement an internal interface; its public members stay.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:7

Consumer

Migrated

```text
Becomes internal sealed; a public constructor cannot take an internal type.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:7

Consumer

Migrated

```text
Becomes internal sealed for the same reason.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:7

Consumer

Migrated

```text
Becomes internal sealed for the same reason.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1274

Consumer

UnchangedCompatible

```text
The composition root may name internal types; registrations compile unchanged.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs\:321

Consumer

Migrated

```text
Stops resolving IRepository<TEntity>; reads StoredEntities through IUnitReader.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:63

Consumer

Migrated

```text
Stops resolving IRepository<TEntity>; reads TeamCount and PortfolioCount.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:11

Consumer

Migrated

```text
The two generic overloads are deleted.
```

IRepository\<T\> generic repository contract

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs\:92

Consumer

Migrated

```text
Two nested public test interfaces extend IRepository<T>; they become internal at S5 or the test project stops compiling.
```

The fourteen role ports \(Services\/Interfaces\/Repositories and Modules\/FlowMetrics\/Application\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:5

Producer

Migrated

```text
Each port drops its IRepository<T> base and declares only the members its consumers call.
```

The fourteen role ports \(Services\/Interfaces\/Repositories and Modules\/FlowMetrics\/Application\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:9

Producer

UnchangedCompatible

```text
Repository classes implement the declared members through their inherited public members.
```

The fourteen role ports \(Services\/Interfaces\/Repositories and Modules\/FlowMetrics\/Application\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Consumer

UnchangedCompatible

```text
Production consumers call declared members only; a missed member is declared on the port, not worked around in the consumer.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:18

Producer

Migrated

```text
Gains TeamCount and PortfolioCount; existing members unchanged.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Producer

Migrated

```text
Implements the two counts in the database.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:37

Consumer

Migrated

```text
Returns AllTeams from StoredEntities.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:71

Consumer

Migrated

```text
Returns AllPortfolios from StoredEntities.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:22

Consumer

Migrated

```text
Returns AllPortfolios from StoredEntities.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:63

Consumer

Migrated

```text
Reads TeamCount and PortfolioCount.
```

IUnitReader \(Organisation set\-up published contract\)

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Consumer

Migrated

```text
Test doubles implementing IUnitReader gain the two members where the compile asks.
```

### Not applicable

contract_tests

```text
Producers and consumers of every touched contract sit in one deployable and change in the same commits; no wire or persisted format changes, so the primary oracles and the compiler cover them.
```

### Boundaries

```text
The compiled production assembly, read by reflection and by Mono.Cecil through IlDependencies.ReadModule(typeof(Team).Assembly), driven by dotnet test on Lighthouse.Backend.Tests
```

#### Driven ports

```text
The fourteen role port interfaces
```

```text
IUnitReader (Organisation set-up Contracts)
```

```text
IRepository<T>, internal to the persistence layer
```

```text
Application services, policies, controllers and filters depend on role ports and published Contracts; only Program, RepositoryBase<T> subclasses and Modules.<module>.Adapters.Persistence types depend on IRepository<T>; nothing depends outward on a repository class except the composition root and the persistence adapters.
```

#### Failures

##### B1

```text
A role port is still assignable to a constructed IRepository<T>
```

Refusal

```text
The slice oracle fails naming the port and the way it inherits.
```

##### B2

```text
Moq cannot proxy the internal IRepository<T> after the DynamicProxyGenAssembly2 item
```

Refusal

```text
A fixture mocking IRepository<Team> fails at S5 start; S5 stops and returns to DESIGN (fallback: interface stays public, the S5 scan is the only law).
```

##### B3

```text
A production type outside the allowed homes references IRepository<T>
```

Refusal

```text
The S5 oracle fails naming the type and the referencing member.
```

### Observations

```text
Role ports assignable to any constructed IRepository<>, by name and way of inheriting
```

IReadOnlyList\<string\>

```text
Whether a declared member is actually called; the compiler decides that.
```

```text
Production types outside Program, RepositoryBase<> subclasses and Adapters.Persistence that reference IRepository<> in IL (field, parameter, local, generic argument, method reference)
```

IReadOnlyList\<string\>

```text
A lookup by type-name string through reflection.
```

```text
Accessibility of IRepository<> and public members of public types whose signature names it
```

bool IsNotPublic\; IReadOnlyList\<string\>

```text
Use inside the assembly, which internal does not stop.
```

```text
Members declared on the role ports whose parameters or return name IQueryable, Expression, Func or Action
```

IReadOnlyList\<string\>

```text
An IEnumerable that is a lazy query at runtime.
```

### Equality

role port before versus after narrowing

```text
Every production call site compiles against a member of the same signature and is answered by the same scoped repository instance; equal under the observations of the existing GREEN tests and the unit counts.
```

### Constructors

None.

### Laws

#### L1

```text
No role port is assignable to any constructed IRepository<T>, directly, through another interface or through several bases.
```

Invariant

Application

RolePortRule

##### Treatment

Finite

###### Cases

```text
a port with a direct IRepository<T> base is named
```

```text
a port extending an interface that extends IRepository<T> is named
```

```text
a port with two bases, one of them IRepository<T>, is named
```

```text
a port with a generic constraint to IRepository<T> is named
```

```text
a clean port declaring Add and Save is not named
```

```text
C# offers a finite set of ways for an interface to inherit; one fixture per way covers them.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

#### L2

```text
Outside Program, RepositoryBase<T> subclasses and Modules.<module>.Adapters.Persistence types, no production type references IRepository<T> for any T; IRepository<T> is not public; no public member of a public type names it in its signature.
```

Invariant

Infrastructure

IRepository

##### Treatment

Finite

###### Cases

```text
a field of IRepository<Team> outside the homes is named
```

```text
a constructor parameter of IRepository<T> outside the homes is named
```

```text
GetRequiredService<IRepository<TEntity>> in a generic class is named
```

```text
a generic helper parameter IRepository<TRepo> is named
```

```text
UnitStore in Adapters.Persistence is not named
```

```text
making IRepository public fails the accessibility row
```

```text
Finite set of IL reference kinds; the assembly scan covers every type in it, including types added later.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

#### L3

```text
Every member declared on a role port takes and returns no IQueryable, Expression, Func or Action.
```

Invariant

Application

RolePortRule

##### Treatment

Finite

###### Cases

```text
a fixture port returning IQueryable<T> is named
```

```text
a fixture port taking Expression<Func<T,bool>> is named
```

```text
a fixture port taking Func<T,bool> is named
```

```text
the fourteen real ports are not named
```

```text
Finite set of forbidden type families over a finite set of ports.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

#### L4

```text
TeamCount() equals the number of stored Teams and PortfolioCount() the number of stored Portfolios, counted in the database, including units with no connection.
```

Refinement

Adapter

UnitReader

##### Treatment

Finite

###### Cases

```text
no units: both zero
```

```text
two Teams and one Portfolio, one Team without a connection: 2 and 1
```

```text
Portfolios never count as Teams and the reverse
```

```text
The count has three distinct shapes (empty, mixed levels, missing connection); a generator adds no case the examples miss. Expected values are written out from the seed, not computed by the repository.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

#### L5

```text
UpdateAll triggers an update for exactly those entities returned by StoredEntities that ShouldUpdateEntity admits, as it did over IRepository<TEntity>.GetAll.
```

Refinement

Application

UpdateServiceBase

##### Treatment

Finite

###### Cases

```text
two Teams, one due: one update triggered for its id
```

```text
no units: no update
```

```text
Portfolio updater and Forecast updater read AllPortfolios
```

```text
Existing updater tests already enumerate the due and not-due shapes; the source changes, the rule does not.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

### Refuted

```text
UnitReader must become internal sealed at S5 because its constructor names IRepository<T>.
```

```text
Feature A moved UnitReader onto the concrete TeamRepository and PortfolioRepository; only UnitStore, ConnectionReader and ConnectionStore still take IRepository<T>.
```

```text
UnitReader.cs line 7: UnitReader(TeamRepository teams, PortfolioRepository portfolios).
```

```text
Swapping GetAll for IUnitReader.AllTeams in UpdateServiceBase may widen what each refresh scan loads.
```

```text
AllTeams and AllPortfolios delegate to the same GetAll overrides that IRepository<Team> and IRepository<Portfolio> resolve to.
```

```text
UnitReader.cs line 13: AllTeams() => [.. teams.GetAll()]; Program.cs line 1274 forwards IRepository<Team> to TeamRepository.
```

```text
The S5 accessibility change breaks the public nested fixtures of SmallTablePortsFixtures and the connection-port test.
```

```text
Those fixtures are already internal; the real compile break is two public nested interfaces extending IRepository<T> in RepositoryConditionsAreExpressionsArchUnitTest.
```

```text
SmallTablePortsFixtures.cs line 21 internal sealed class ConstructorParameterDependent; RepositoryConditionsAreExpressionsArchUnitTest.cs line 92 public interface IRepositoryWithADelegateLookup<T> : IRepository<T>.
```

### Claims

#### C1

```text
A holder of a role port can call only the members that port declares; no role port carries GetAll, Remove, Update or Save unless a consumer calls it.
```

```text
A read-only caller writes, or a caller removes rows it never removes, through an inherited generic member.
```

RolePortRule

```text
The compiled production assembly
```

Role port interfaces declaring members without an IRepository\<T\> base

Application services\, policies\, controllers and filters

```text
The slice oracle under Architecture/RolePorts and the production compile
```

```text
A cast of a role port to RepositoryBase<T> or IRepository<T> inside the assembly; reflection. Remaining obligation: review; owner: reviewer.
```

#### C2

```text
IRepository<T> is a persistence detail: it cannot be named outside the assembly and, inside it, only the composition root, repository classes and persistence adapters reference it.
```

```text
Code outside the persistence layer depends on the generic repository and regains whole-table access.
```

IRepository

```text
The compiled production assembly
```

internal modifier on IRepository\<T\> plus the S5 assembly\-wide IL scan

Every production type

```text
IsNotPublic and the empty scan in the S5 oracle
```

```text
Same-assembly internal visibility (ADR-289), guarded only by the S5 test; InternalsVisibleTo the test assembly and DynamicProxyGenAssembly2; reflection.
```

### States

Admitted

```text
A role port declaring a subset of the IRepository<T> members by the same signature, plus its named reads
```

None.

Admitted

```text
Test types holding IRepository<T> through InternalsVisibleTo for seeding
```

acceptance\-designer

Excluded

```text
A role port assignable to any IRepository<T>
```

None.

Excluded

```text
A production type outside Program, the repository classes and Adapters.Persistence referencing IRepository<T>
```

None.

Excluded

```text
A public IRepository<T> or a public member of a public type whose signature names it
```

None.

Unknown

```text
Reflection or type-name lookups of IRepository<T> inside the assembly
```

maintainer

### Models

None.

### Closure

```text
Role ports without the generic base and an internal IRepository<T>
```

Safety

Pass

DesignedNotBuilt

```text
The compiler refuses a public port extending the internal interface and a public type exposing it; RolePortRule and the S5 IL scan name the rest.
```

##### Evidence

None.

```text
Role ports without the generic base and an internal IRepository<T>
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each declared member is implemented by its repository class through RepositoryBase<T> public members; existing registrations construct every port.
```

##### Evidence

None.

```text
Role ports without the generic base and an internal IRepository<T>
```

PublicReachability

Pass

DesignedNotBuilt

```text
Each slice oracle reads the compiled assembly through the declared dotnet test argv.
```

##### Evidence

None.

```text
Role ports without the generic base and an internal IRepository<T>
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: no scheduling, queue or background progress is added; the UpdateServiceBase loop and its interval are unchanged.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: Moq can proxy an internal interface once DynamicProxyGenAssembly2 is visible
```

```text
Tests mocking IRepository<T> keep compiling and running
```

```text
S5 stops at its first step and returns to DESIGN
```

```text
Deleting or weakening the mocking tests to get green
```

```text
Fallback keeps IRepository<T> public with the S5 scan as the only law
```

solution\-architect

#### Y2

Stressor

```text
Assumption negated: the lexical member lists are complete (a method group or GetRequiredService result was missed)
```

```text
Consumers keep compiling
```

```text
The crafter declares the missed member on the port with the same signature
```

```text
Re-adding the IRepository<T> base or casting in the consumer
```

```text
None after the compile
```

software\-crafter

#### Y3

Stressor

```text
Assumption negated: boundary tests list only the IRepository rows named in the DESIGN record
```

```text
Two-way ratchets stay exact
```

```text
Deleting a listed row in the commit that removes its edge
```

```text
Adding a row or widening a pattern
```

```text
Licensing boundary may list IUnitReader by type; add it there or move the count behind IOrganisationStructureQuery
```

software\-crafter

#### Y4

SinglePointOfFailure

```text
Program.cs and FlowMetricsModule are the only place a forward decides instance identity
```

```text
One repository instance and one unit of work per scope
```

```text
A forward resolving the class registered by type
```

```text
A second AddScoped of the same class behind a port, giving two units of work
```

```text
Covered by PortFixtureLifetimesTest and the integration suite on the push
```

software\-crafter

#### Y5

Bypass

```text
Same-assembly internal visibility, reflection and casts
```

```text
No production type outside the homes names IRepository<T>
```

```text
Test types through InternalsVisibleTo
```

```text
A production cast of a role port to IRepository<T> or RepositoryBase<T>
```

```text
Guarded by the S5 IL scan only; casts to RepositoryBase<T> are visible to review, not to the scan
```

reviewer

#### Y6

Stressor

```text
Second walk, assumption negated: no new role port is added later
```

```text
A new public port cannot extend the internal interface (compile error)
```

```text
A new internal port extending it inside the persistence layer
```

```text
A new port outside the homes holding IRepository<T>
```

```text
The S5 scan covers types added later because it reads the whole assembly
```

reviewer

#### Y7

Stressor

```text
Second walk, assumption negated: the architecture test host fits in memory alongside other runs
```

```text
Oracles give a verdict
```

```text
Running one architecture class at a time as a background job, then dotnet build-server shutdown
```

```text
Two heavy runs at once, or reporting an exit 137 as a test result
```

```text
About 13 GB per architecture class run
```

host

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares Add and Save, the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares Add and Save, the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares Add and Save, the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleSnapshotRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares Add and Save, the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers a snapshot repository class by type and forwards the port and IRepository<T> to it, only where a test compile asks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PercentilesOverTimeSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ProcessBehaviorSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WithinSleSnapshotRepositoryTests"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortFixtures\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
```

```text
RolePortRule names none of IBlockedCountSnapshotRepository, IPercentilesOverTimeSnapshotRepository, IProcessBehaviorSnapshotRepository, IWithinSleSnapshotRepository; it names each inheriting fixture (direct base, base through another interface, two bases, generic constraint) and not the clean control; the ports declare no IQueryable, Expression, Func or Action member.
```

```text
Re-adding : IRepository<BlockedCountSnapshot> to IBlockedCountSnapshotRepository fails the oracle naming that port; a rule that checks only direct bases leaves the through-another-interface fixture unnamed and fails.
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

None.

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:6

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:6

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs\:6

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleSnapshotRepository\.cs\:6

Changed

```text
Base removed, used members declared by the same signature.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs\:12

Changed

```text
Forwards added only on a compile error; one instance per scope.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Migrated

```text
Test files that call an undeclared member resolve IRepository<T> instead; found by the compile.
```

##### Agreement

None.

##### Not applicable

reuse

```text
Every target is an existing role port declaration or registration owner, extended in place; the shared reuse records cover RepositoryBase<T> (implements the declared members), IlDependencies and RolePortRule (created at S1 by the acceptance designer).
```

agreement

```text
The shared agreement records cover every producer and consumer of the role ports, IRepository<T> and IUnitReader; this slice adds no other shared contract.
```

contract_tests

```text
Producer and consumers are in one deployable and change in the same commit; no wire or persisted data changes.
```

prefactoring

```text
Each touched file holds one top-level type (read): the four snapshot port interfaces and FlowMetricsModule. New files RolePortRule, RolePortFixtures and the oracle are one type per file by construction.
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
None of the four Flow metrics snapshot ports is assignable to any IRepository<T>; RolePortRule names each fixture way of inheriting and not the clean control.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemStateTransitionRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureStateTransitionRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureBlockedTransitionRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registers a repository class by type and forwards the port and IRepository<T>, only where a test compile asks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/WorkItemPortsAreNotTheGenericRepositoryArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemPortsAreNotTheGenericRepositoryArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemBlockedTransitionRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortFixtureLifetimesTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemPortsAreNotTheGenericRepositoryArchUnitTest"
```

```text
RolePortRule names none of the five Work Items family ports; their declared members take and return no IQueryable, Expression, Func or Action.
```

```text
Re-adding : IRepository<WorkItem> to IWorkItemRepository fails the oracle naming that port.
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
The acceptance designer widens, in all four feature A signature oracles at once (DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest, ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest, FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest, ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest), the private IsRepositoryType scope so that a role port (an interface a repository class implements, or one declared beside the ports) counts as a repository type, in addition to types deriving from IRepository<T> or RepositoryBase<T>. Reason: once a role port stops extending IRepository<T>, calls through it leave the old scope and the non-empty guard of the demo backfill oracle fails. Feature A is delivered; these are its oracle files, edited by B with the same meaning: the guard and every assertion stay unchanged. Owner: acceptance designer; the crafter does not edit them.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:5

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemStateTransitionRepository\.cs\:5

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureStateTransitionRepository\.cs\:5

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs\:5

Changed

```text
Base removed, used members declared by the same signature.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureBlockedTransitionRepository\.cs\:5

Changed

```text
Base removed, used members declared by the same signature.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1282

Changed

```text
Forwards for WorkItem and the four transition entities added only on a compile error; one instance per scope.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Migrated

```text
Test files that call an undeclared member resolve IRepository<T> or mock the narrowed port; found by the compile.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs\:1

Migrated

```text
Feature A oracle: its private IsRepositoryType scope is widened to count role ports as repository types; guard and assertions unchanged. Owner: acceptance designer.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs\:1

Migrated

```text
Feature A oracle: its private IsRepositoryType scope is widened to count role ports as repository types; guard and assertions unchanged. Owner: acceptance designer.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs\:1

Migrated

```text
Feature A oracle: its private IsRepositoryType scope is widened to count role ports as repository types; guard and assertions unchanged. Owner: acceptance designer.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs\:1

Migrated

```text
Feature A oracle: its private IsRepositoryType scope is widened to count role ports as repository types; guard and assertions unchanged. Owner: acceptance designer.
```

##### Agreement

None.

##### Not applicable

reuse

```text
Every target is an existing role port declaration or registration owner, extended in place; the shared reuse records cover RepositoryBase<T> (implements the declared members), IlDependencies and RolePortRule (created at S1 by the acceptance designer).
```

agreement

```text
The shared agreement records cover every producer and consumer of the role ports, IRepository<T> and IUnitReader; this slice adds no other shared contract.
```

contract_tests

```text
Producer and consumers are in one deployable and change in the same commit; no wire or persisted data changes.
```

prefactoring

```text
Each touched file holds one top-level type (read): the five port interfaces and Program.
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
None of IWorkItemRepository, IWorkItemStateTransitionRepository, IFeatureStateTransitionRepository, IWorkItemBlockedTransitionRepository, IFeatureBlockedTransitionRepository is assignable to any IRepository<T>.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/WorkItemPortsAreNotTheGenericRepositoryArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemPortsAreNotTheGenericRepositoryArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Drops the IRepository<Feature> base, keeps IFeatureListReader, declares GetAll, GetById, Save, Add.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs

Extend

```text
Drops the IRepository<Portfolio> base; declares no inherited member.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
FeatureRepository registered by type; IFeatureRepository, IFeatureListReader and IRepository<Feature> forward to it (the IRepository<Portfolio> forward already resolves PortfolioRepository).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortfolioRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortFixtureLifetimesTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortFixtures\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest"
```

```text
RolePortRule names neither IFeatureRepository nor IPortfolioRepository; IFeatureRepository remains assignable to IFeatureListReader; declared members take and return no IQueryable, Expression, Func or Action.
```

```text
Re-adding : IRepository<Portfolio> to IPortfolioRepository fails the oracle naming that port.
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

None.

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:5

Changed

```text
Base removed, used members declared.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs\:5

Changed

```text
Base removed; consumers use only its named reads.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1278

Changed

```text
The IRepository<Feature> forward through IFeatureRepository no longer compiles; FeatureRepository by type, one instance per scope.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandler\.cs\:1

UnchangedCompatible

```text
The four Forecasting readers use only named reads of IPortfolioRepository; no edit.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortFixtureLifetimesTest\.cs\:1

Migrated

```text
Mirrors the production registration of IRepository<Feature> if the compile or its run shows it; other test files follow the compile.
```

##### Agreement

None.

##### Not applicable

reuse

```text
Every target is an existing role port declaration or registration owner, extended in place; the shared reuse records cover RepositoryBase<T> (implements the declared members), IlDependencies and RolePortRule (created at S1 by the acceptance designer).
```

agreement

```text
The shared agreement records cover every producer and consumer of the role ports, IRepository<T> and IUnitReader; this slice adds no other shared contract.
```

contract_tests

```text
Producer and consumers are in one deployable and change in the same commit; no wire or persisted data changes.
```

prefactoring

```text
Each touched file holds one top-level type (read): IFeatureRepository, IPortfolioRepository, Program.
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
Neither IFeatureRepository nor IPortfolioRepository is assignable to any IRepository<T>; IFeatureRepository is still an IFeatureListReader.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryMetricSnapshotRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs

Extend

```text
Drops the IRepository<T> base; declares only the members its consumers call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Forwards for Delivery, DeliveryMetricSnapshot and ApiKey, only where a test compile asks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Its listed edge to IRepository`1 vanishes when the slice's ports stop extending it; the row leaves in the same commit (two-way ratchet).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

Extend

```text
Its listed edge to IRepository`1 vanishes when the slice's ports stop extending it; the row leaves in the same commit (two-way ratchet).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
Its listed edge to IRepository`1 vanishes when the slice's ports stop extending it; the row leaves in the same commit (two-way ratchet).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AccessModuleBoundariesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PlatformLaneBoundariesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PromisesModuleBoundariesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ApiKeyServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryMetricSnapshotRecordingHandlerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoDataServiceTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortFixtures\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
```

```text
RolePortRule names none of the three ports; their declared members take and return no IQueryable, Expression, Func or Action.
```

```text
Re-adding : IRepository<ApiKey> to IApiKeyRepository fails the oracle naming that port, and the Access boundary test then sees an unlisted edge.
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S4 P3 behavioural observation (oracle review F2): the P3 behaviour half of S4 is carried by three existing consumer tests, required GREEN at S4 completion: Lighthouse.Backend/Lighthouse.Backend.Tests/Modules/Access/Application/ApiKeyServiceTest.cs, Lighthouse.Backend/Lighthouse.Backend.Tests/Modules/Promises/Application/Policies/DeliveryMetricSnapshotRecordingHandlerTest.cs, Lighthouse.Backend/Lighthouse.Backend.Tests/Platform/DemoData/DemoDataServiceTest.cs. Their S4 verification commands (dotnet test ... --filter FullyQualifiedName~ApiKeyServiceTest, ~DeliveryMetricSnapshotRecordingHandlerTest, ~DemoDataServiceTest) are already recorded; no verification added.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:6

Changed

```text
Base removed; GetById, Add, Remove(int), Save, ApplyConcurrencyTokenForEdit declared.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryMetricSnapshotRepository\.cs\:5

Changed

```text
Base removed; Save declared.
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IApiKeyRepository\.cs\:6

Changed

```text
Base removed; GetAll, GetById, Add, Remove(int), Exists(int), Save declared.
```

composition\-root

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1289

Changed

```text
Forwards added only on a compile error; one instance per scope.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:134

Migrated

```text
ApiKeyService row leaves; ApiKeyService reaches only IApiKeyRepository.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs\:36

Migrated

```text
DemoDataService row leaves; it reaches only S4 ports and ISizingLogRepository, which does not extend IRepository<T>.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:158

Migrated

```text
DeliveryMetricSnapshotRecordingHandler row leaves; it reaches only IDeliveryRepository and IDeliveryMetricSnapshotRepository.
```

##### Agreement

None.

##### Not applicable

reuse

```text
Every target is an existing role port declaration or registration owner, extended in place; the shared reuse records cover RepositoryBase<T> (implements the declared members), IlDependencies and RolePortRule (created at S1 by the acceptance designer).
```

agreement

```text
The shared agreement records cover every producer and consumer of the role ports, IRepository<T> and IUnitReader; this slice adds no other shared contract.
```

contract_tests

```text
Producer and consumers are in one deployable and change in the same commit; no wire or persisted data changes.
```

prefactoring

```text
Each touched file holds one top-level type (read): the three port interfaces, Program and the three boundary test classes.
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
None of IDeliveryRepository, IDeliveryMetricSnapshotRepository, IApiKeyRepository is assignable to any IRepository<T>; the three boundary lists lose exactly their IRepository rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs

Extend

```text
Becomes internal; members unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs

Extend

```text
Gets protected abstract StoredEntities(IServiceScope); UpdateAll iterates it and no longer resolves IRepository<TEntity>.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

```text
StoredEntities returns IUnitReader.AllTeams() from the scope.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
StoredEntities returns IUnitReader.AllPortfolios() from the scope.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
StoredEntities returns IUnitReader.AllPortfolios() from the scope.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs

Extend

```text
Reads IUnitReader.TeamCount() and PortfolioCount() instead of IRepository<TEntity>.GetAll().Count().
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

```text
Gains TeamCount() and PortfolioCount().
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
Implements TeamCount and PortfolioCount as database counts on TeamRepository and PortfolioRepository; stays public sealed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

Extend

```text
Becomes internal sealed: its public constructor takes IRepository<Team> and IRepository<Portfolio>.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs

Extend

```text
Becomes internal sealed: its constructor takes IRepository<WorkTrackingSystemConnection>.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs

Extend

```text
Becomes internal sealed for the same reason.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs

Extend

```text
The two generic IRepository<TRepo> overloads are deleted; the IConnectionReader overload stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Extend

```text
One InternalsVisibleTo DynamicProxyGenAssembly2 item so Moq can proxy the internal interface.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
ApiHelpers leaves ApiTypesThatDependOnARepository (11 to 10).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

Extend

```text
Its two nested public interfaces extending IRepository<T> become internal (a public interface cannot extend an internal one).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttributeTest\.cs

Extend

```text
Arranges the unit counts through IUnitReader instead of IRepository<TEntity>.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

```text
Arranges stored Teams through IUnitReader.AllTeams.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
Arranges stored Portfolios through IUnitReader.AllPortfolios; drops its IRepository mocks.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Arranges stored Portfolios through IUnitReader.AllPortfolios.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Extend

```text
Pins TeamCount and PortfolioCount against written-out counts, including a unit with no connection.
```

ARCHITECTURE\.md

Extend

```text
Section 8 states IRepository<T> is internal to the persistence layer.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
The line listing IRepository<T> and RepositoryBase<T> outside the modules, and the listed-edge rows naming IRepository, follow the end state.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryConditionsAreExpressionsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicensingModuleBoundariesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicenseGuardAttributeTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TeamUpdaterTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortfolioUpdaterTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastUpdaterTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitReaderTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
dotnet build Lighthouse.Backend/Lighthouse.Backend/Lighthouse.Backend.csproj
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/RolePortFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest"
```

```text
The assembly-wide scan lists no type outside Program, the repository classes and Adapters.Persistence that references IRepository<T>; IRepository<T>.IsNotPublic is true; no public member of a public type names it; no role port member takes or returns IQueryable, Expression, Func or Action; fixtures for a field, a constructor parameter, a GetRequiredService<IRepository<TEntity>> in a generic class and a generic helper parameter are each named.
```

```text
A GetRequiredService<IRepository<TEntity>>() left in LicenseGuardAttribute or UpdateServiceBase, or making IRepository<T> public again, fails the oracle naming the type or the accessibility row.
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

UpdateServiceBase

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs\:14

Extend

```text
Owns the refresh scan; gains one abstract source method so the base holds no repository; its three subclasses already resolve services from the scope.
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Extend

```text
Already answers AllTeams and AllPortfolios over the same repository overrides; the counts belong with it.
```

LicenseGuardAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:59

Extend

```text
Keeps its limit rule (FreeTierLimits); only its count source changes.
```

IlDependencies

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs\:30

Reuse

```text
The assembly-wide scan reads IL through it.
```

IRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

UnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

ConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

ConnectionStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

Lighthouse\.Backend

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

RepositoryConditionsAreExpressionsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

LicenseGuardAttributeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttributeTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

TeamUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

UnitReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Extend

```text
Existing owner of this fact, extended in place; no other file decides it.
```

ApiHelpers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:9

Extend

```text
Existing static helper; two dead generic overloads are deleted, the used overload stays.
```

IRepository

ARCHITECTURE\.md\:275

Extend

```text
The durable architecture overview owns the persistence statement; extended in place.
```

IRepository

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:390

Extend

```text
ADR-270 owns the module layout and listed edges; extended in place.
```

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:5

Changed

```text
Becomes internal; members unchanged.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs\:321

Changed

```text
Gets protected abstract StoredEntities(IServiceScope); UpdateAll iterates it and no longer resolves IRepository<TEntity>.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:20

Changed

```text
StoredEntities returns IUnitReader.AllTeams() from the scope.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:24

Changed

```text
StoredEntities returns IUnitReader.AllPortfolios() from the scope.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:22

Changed

```text
StoredEntities returns IUnitReader.AllPortfolios() from the scope.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttribute\.cs\:63

Changed

```text
Reads IUnitReader.TeamCount() and PortfolioCount() instead of IRepository<TEntity>.GetAll().Count().
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:18

Changed

```text
Gains TeamCount() and PortfolioCount().
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Changed

```text
Implements TeamCount and PortfolioCount as database counts on TeamRepository and PortfolioRepository; stays public sealed.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:7

Changed

```text
Becomes internal sealed: its public constructor takes IRepository<Team> and IRepository<Portfolio>.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:7

Changed

```text
Becomes internal sealed: its constructor takes IRepository<WorkTrackingSystemConnection>.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStore\.cs\:7

Changed

```text
Becomes internal sealed for the same reason.
```

class

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:11

Changed

```text
The two generic IRepository<TRepo> overloads are deleted; the IConnectionReader overload stays.
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:71

Changed

```text
One InternalsVisibleTo DynamicProxyGenAssembly2 item so Moq can proxy the internal interface.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:33

Changed

```text
ApiHelpers leaves ApiTypesThatDependOnARepository (11 to 10).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs\:92

Changed

```text
Its two nested public interfaces extending IRepository<T> become internal (a public interface cannot extend an internal one).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Licensing\/Adapters\/Http\/LicenseGuardAttributeTest\.cs\:1

Changed

```text
Arranges the unit counts through IUnitReader instead of IRepository<TEntity>.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Changed

```text
Arranges stored Teams through IUnitReader.AllTeams.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Changed

```text
Arranges stored Portfolios through IUnitReader.AllPortfolios; drops its IRepository mocks.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Arranges stored Portfolios through IUnitReader.AllPortfolios.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Changed

```text
Pins TeamCount and PortfolioCount against written-out counts, including a unit with no connection.
```

doc

ARCHITECTURE\.md\:1

Changed

```text
Section 8 states IRepository<T> is internal to the persistence layer.
```

doc

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
The line listing IRepository<T> and RepositoryBase<T> outside the modules, and the listed-edge rows naming IRepository, follow the end state.
```

##### Agreement

None.

##### Not applicable

agreement

```text
The shared agreement records cover IRepository<T> and IUnitReader with every producer and consumer this slice migrates.
```

contract_tests

```text
One deployable, same commit, no wire or persisted data changes.
```

prefactoring

```text
Each touched production file holds one top-level type (read: IRepository, UpdateServiceBase, TeamUpdater, PortfolioUpdater, ForecastUpdater, LicenseGuardAttribute, IUnitReader, UnitReader, UnitStore, ConnectionReader, ConnectionStore, ApiHelpers). RepositoryLeakRatchetArchUnitTest and RepositoryConditionsAreExpressionsArchUnitTest hold one top-level class each (their nested fixtures belong to it). Other test files the compile touches are decided per file at the touch, default not-applicable.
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

###### T5

```text
For any T, only Program, RepositoryBase<T> subclasses and Modules.<module>.Adapters.Persistence types reference IRepository<T>; IRepository<T> is not public; no public member of a public type names it; every member declared on the fourteen role ports takes and returns no IQueryable, Expression, Func or Action.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest"
```

###### T6

```text
ApiTypesThatDependOnARepository holds exactly the controllers still depending on a repository (ApiHelpers gone).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

###### T7

```text
Licensing reaches Organisation set-up only through its published Contracts, now including IUnitReader.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LicensingModuleBoundariesArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
