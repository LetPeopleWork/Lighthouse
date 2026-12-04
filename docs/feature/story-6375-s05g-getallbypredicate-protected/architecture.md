# Architecture brief: story\-6375\-s05g\-getallbypredicate\-protected

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, ports and adapters. Role ports (interfaces in Services/Interfaces/Repositories and Modules/FlowMetrics/Application) are driven ports; repository classes deriving RepositoryBase<T> are the driven adapters and own every query on their table. A named read is a data-access question and lives on the repository of the entity it returns; no decision moves into an application service.
```
Governed slices: S1, S2, S3, S4, S5

#### D2

```text
D-1 split: this nwdes feature (A) ends when no caller outside a repository asks for a condition and the three condition members are protected on RepositoryBase<T>. Role ports stop extending IRepository<T> and IRepository<T> becomes internal in the separate feature story-6375-s05g-b-roles-without-irepository, which depends on A; A needs nothing from it.
```
Governed slices: S1, S2, S3, S4, S5

#### D3

```text
D-2 named read: a public method on the owning repository, declared on its role port, that calls the protected condition member inside the class, so an override (FeatureRepository, WorkItemRepository) and its includes answer. It returns what the caller used: a materialised IReadOnlyList<T>, T? (keeps SingleOrDefault where GetByPredicate was used), bool or a scalar. Its public signature takes and returns no IQueryable, Expression, Func or Action. Whatever the caller chained on the query stays in the database: the ordering of BlockedCountSeriesBuilder (RecordedAt then Id ascending), the Select-then-Min of the two OverTimeFillTarget reads, and the Any of the demo backfill existence reads. Names come from the owner words, chosen by the crafter at the call site. Existing named reads are reused after checking includes, order and tracking: IWorkItemRepository.ItemsOfTeam, IFeatureRepository.FeaturesWithReferenceIds, IFeatureBlockedTransitionRepository.GetOpenSpell, the snapshot GetSeries and GetLatestAtOrBefore. Rejected: a Specification or query object (brings Expression back to the port); one read per call site without reuse (duplicates ItemsOfTeam).
```
Governed slices: S1, S2, S3, S4, S5

#### D4

```text
D-3 end state: GetAllByPredicate, GetByPredicate and Exists(Expression) are removed from IRepository<T> and are protected on RepositoryBase<T>; the two FeatureRepository overrides and the WorkItemRepository override become protected override. Guarantee ceiling: protected is enforced by the C# compiler for every type that does not derive from RepositoryBase<T>, in the same assembly; that is the one compile-enforced law of this feature. Rejected: deleting the members (the repositories use them); leaving GetByPredicate public (a second door to the table).
```
Governed slices: S5

#### D5

```text
D-6 ratchet shape: one shared IL rule, RepositoryConditionCallRule (test support, written at S1 and never edited after), finds a call, callvirt or ldftn whose operand is GetAllByPredicate, GetByPredicate or Exists(Expression) declared on IRepository<> or RepositoryBase<>, in any type that is not a RepositoryBase<> subclass; it reads the compiled assembly through the existing IlDependencies.ReadModule. Each slice has its own oracle file that runs the rule over that slice types and asserts none. The S05a source scan FilesThatCallGetAllByPredicate loses its entries in the slice that moves each file (9 to 8 at S1, 4 at S2, 2 at S3, 0 at S4) and is deleted with its scan tests and helpers at S5, because the compiler enforces the law from then on. ApiTypesThatDependOnARepository stays. The S1 to S4 oracles stay as approved history and are named removal candidates at the Epic wrap-up.
```
Governed slices: S1, S2, S3, S4, S5

#### D6

```text
D-7 UnitReader reads teams and portfolios through named public reads on TeamRepository and PortfolioRepository, taken as the concrete classes (no ITeamRepository: an interface with one caller). Program.cs registers both classes by type and forwards IRepository<Team>, IRepository<Portfolio> and IPortfolioRepository to the same scoped instance, the pattern used for ConnectionHealthVerdictRepository at Program.cs:1289. UnitStore is unchanged. Rejected: plain LighthouseAppContext queries in the adapter (copies the include shape, two owners).
```
Governed slices: S5

#### D7

```text
D-10 improve the tests you touch: a touched unit-test class mocks the named read on the narrowed role port instead of a condition member; a touched HostUsersStillToMove row moves down to the service port (ServicePortHarness) or unit level in the same commit. Repository tests that call a condition member directly (RepositoryBaseTest, FeatureRepositoryTest, the container parity tests, RepositoryConditionLookupOnBothProvidersTests) become tests of the named reads, plus one test-owned RepositoryBase subclass exposing the protected member where the base behaviour itself is the subject. Parity and adapter tests use LINQ over the seeded set or over LighthouseAppContext as the independent oracle, never the repository member under test.
```
Governed slices: S1, S2, S3, S4, S5

#### D8

```text
D-12 ADR: ADR-290 (docs/product/architecture/adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md) is confirmed Proposed by this design; it states the rule (condition members protected, ports declare what they use, the generic interface is a persistence detail) and moves to Accepted with ADR-163 (Proposed to Accepted, one line pointing to ADR-290) at the finalize of feature B, with the maintainer yes. Feature A edits ARCHITECTURE.md section 6 and ADR-270 at S5 (condition members protected; the GetAllByPredicate allow-list sentence goes).
```
Governed slices: S1, S2, S3, S4, S5

#### D9

```text
D-13 formal verification, per claim. No model for named-read equality: no shared state, multi-step protocol, concurrency or crash window is added; each named read is one call to the same protected member on the same scoped context, checked by adapter tests with a seeded generator and an in-memory oracle. No model for the no-caller law: it is a structural law over compiled IL, checked by the Mono.Cecil IL rule, and from S5 by the C# compiler plus a reflection check of member accessibility. No liveness claim: no scheduling, queue, retry or background work is added. No Quint, TLA+ or Agda checker is needed or run.
```
Governed slices: S1, S2, S3, S4, S5

#### D10

```text
D-14 pushes and gates: commits stay local per slice; one push after S5. Program.cs is edited at S5, which forces the full backend integration suite once before that push. Slice level runs the fast loop (Lighthouse.Backend/Test-Fast.ps1) plus the slice oracle and the slice adapter tests.
```
Governed slices: S1, S2, S3, S4, S5

#### D11

```text
Carriers and owners. Decision carrier: none new; every read decision stays in the owning repository class (Services/Implementation/Repositories, Modules/FlowMetrics/Adapters/Persistence). Effects: database reads through the scoped LighthouseAppContext held by RepositoryBase<T>; no new write, event or external call. Errors: the existing InvalidOperationException of SingleOrDefault on two matches and the unique-index refusal of the snapshot tables, unchanged; no new error type. Per-process state: none added; repositories stay scoped, one instance per scope through the forwards. Cross-layer algebra: domain layer unchanged (entities and transitions untouched); application layer states are the callers before and after the move, with the same success, null and exception outcomes; adapter layer gains named reads whose observations are rows, order, includes, tracking and single-or-none; infrastructure unchanged (no timeout, retry, replay or partial failure is introduced).
```
Governed slices: S1, S2, S3, S4, S5

### Constraints

#### K1

```text
Behaviour-free: same rows, order (including any order a caller composed on the query), loaded includes, tracked state, SingleOrDefault failure on two matches, and the same work done in the database (an Any, a Min or an OrderBy the caller put on the query stays in the database query). No route, DTO, status code, schema, migration, configuration key, copy, UI or frontend file changes; no new usage-data event.
```
Governed slices: S1, S2, S3, S4, S5

#### K2

```text
No input bound is added or changed: the authority states none, and the named reads take the same ids, owner types and dates the condition reads took, with no new range or validation.
```
Governed slices: S1, S2, S3, S4, S5

#### K3

```text
Frozen oracle support: RepositoryConditionCallRule and its fixtures are written at S1 and never edited by a later slice (an edit makes every earlier approval stale). A later slice that needs another fixture adds it in its own new file. Because the members leave IRepository<T> at S5, no oracle or support file may name a condition member in compiled C# (no call, no nameof, no method group on IRepository<T>, a role port or RepositoryBase<T>): the rule names the members and declaring types by full name through Mono.Cecil, and its fixtures demonstrate each way of calling (role port, generic interface, lambda, async method, GetRequiredService result, method group, concrete class) against test-owned mirror types the rule is parameterised with, so the support still compiles after S5. The real member matcher is witnessed by each oracle RED on the production callers.
```
Governed slices: S1, S2, S3, S4, S5

#### K4

```text
Ratchet lists only shrink (ADR-268): each slice oracle fails while a listed type still calls a condition member; an S05a list entry leaves in the commit that moves its file; the boundary list rows that name IRepository`1 for a type are edited in the slice whose move removes that edge (RefinementModuleBoundariesArchUnitTest for RefinementList at S2 if its only use was GetAllByPredicate).
```
Governed slices: S1, S2, S3, S4, S5

#### K5

```text
Test commands run from the checkout root as dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~<one term>", one term per command, never a bare TestCategory=Integration. Architecture classes load a very large test host (about 13 GB): run one at a time as a background job per the long-command rule, then dotnet build-server shutdown. Default per-test budgets; no derogation requested.
```
Governed slices: S1, S2, S3, S4, S5

#### K6

```text
Moves are separate from edits, per slice: one commit adds the named reads and their adapter tests, a second moves the callers (injected type and call names only), a third tidies. Test files the compile or a run shows re-wired are edited in the slice that breaks them, with the same assertions; a touched test file that holds several top-level types is split in a separate commit first.
```
Governed slices: S1, S2, S3, S4, S5

### Reuse

IlDependencies

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs\:30

Reuse

```text
ReadModule and DependentsIn already read the compiled production assembly with Mono.Cecil; RepositoryConditionCallRule reads member references through the same module read instead of a second IL reader.
```

SmallTablePortsRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/SmallTablePortsRule\.cs\:15

Reuse

```text
Shape followed, not edited: one internal static rule class plus one oracle file per slice and a fixture per way of depending. It keys on table types; the condition rule keys on members, so it is a separate rule, not an extension.
```

RepositoryBase

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:61

Extend

```text
Sole owner of the condition members; every named read delegates to its protected GetAllByPredicate or GetByPredicate so the include shape keeps one owner. Extended at S5 (protected).
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:33

Extend

```text
The S05a list FilesThatCallGetAllByPredicate shrinks per slice and its source scan is deleted at S5; ApiTypesThatDependOnARepository is kept unchanged.
```

### Impact

None.

### Agreement

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:16

Producer

Migrated

```text
S5 removes the three members from the interface; all production consumers have moved to named reads in S1 to S4 first.
```

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:56

Producer

Migrated

```text
S5 makes the three members protected; the virtual dispatch to overrides is kept.
```

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:41

Consumer

Migrated

```text
Overrides become protected override at S5; its named reads call them inside the class.
```

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:18

Consumer

Migrated

```text
Override becomes protected override at S5.
```

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:8

Consumer

Migrated

```text
Moves its 11 condition calls to named reads on TeamRepository and PortfolioRepository at S5 (D-7).
```

Condition members GetAllByPredicate\, GetByPredicate\, Exists\(Expression\) of IRepository\<T\> and RepositoryBase\<T\>

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:164

Consumer

Migrated

```text
The 17 production callers outside the repositories move to named reads, one consumer group per slice S1 to S4; same deployable, same commits.
```

Role ports gaining named reads \(IWorkItemRepository\, IFeatureRepository\, transition ports\, snapshot ports\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:22

Producer

Migrated

```text
Ports gain members only; existing members and their consumers are unchanged. Test doubles that implement a port (found by compile) are migrated in the same slice.
```

### Not applicable

contract_tests

```text
Producer and every consumer of the condition members and the role ports sit in the one Lighthouse.Backend deployable and change in the same commits; no persisted or wire data changes. The primary oracles and the compile cover them.
```

### Boundaries

```text
dotnet test on Lighthouse.Backend.Tests: the RepositoryConditions architecture oracles read the compiled production assembly through IlDependencies.ReadModule(typeof(Team).Assembly) and reflection; the named reads are driven through their repository on LighthouseAppContext over SQLite in memory (ServicePortHarness or the existing repository test fixtures).
```

#### Driven ports

```text
Role ports IWorkItemRepository, IFeatureRepository, IWorkItemStateTransitionRepository, IFeatureStateTransitionRepository, IWorkItemBlockedTransitionRepository, IFeatureBlockedTransitionRepository and the four Flow metrics snapshot ports, implemented by the repository classes over LighthouseAppContext
```

```text
ConnectionHealthVerdictRepository, TeamRepository and PortfolioRepository as concrete classes for their single adapter or service consumers
```

```text
Application services, policies and controllers depend inward on role ports; repository classes implement them and depend on RepositoryBase<T> and LighthouseAppContext; only repository classes (RepositoryBase<T> subclasses) call a condition member; persistence adapters (UnitReader) hold repositories and call named reads only.
```

#### Failures

##### B1

```text
A single named read (replacing GetByPredicate) meets two matching rows
```

Refusal

```text
The same InvalidOperationException SingleOrDefault throws today, asserted by an adapter test that seeds two matches
```

##### B2

```text
A second blocked-count snapshot for the same owner, owner type and day is inserted
```

Refusal

```text
The unique index on (OwnerId, OwnerType, RecordedAt) refuses the save, asserted by the S3 adapter test
```

### Observations

```text
Result of a named read on its repository over a seeded set: rows, their order, loaded navigations, tracked state, null for no match, the exception for two matches on a single read, bool for an existence read, DateTime? for an earliest-closed read
```

IReadOnlyList\<T\>\; T or null\; bool\; DateTime\?\; thrown InvalidOperationException

```text
The SQL text sent and how many statements ran; that the work ran in the database rather than in memory is seen only through the out-of-order and duplicate cases and the provider parity tests
```

```text
Call sites found by RepositoryConditionCallRule in a set of types of the compiled assembly
```

IReadOnlyList\<string\> of offending type and member names

```text
Calls through reflection, dynamic, raw SQL or direct LighthouseAppContext use; calls in other assemblies
```

```text
Accessibility of the three condition members on RepositoryBase<> and their presence on IRepository<>, by reflection
```

MethodInfo\.IsFamily per member\; list of IRepository\<\> members

```text
Whether a subclass re-exposes a condition through a public wrapper with an Expression parameter (that is caught by the existing RepositoryConditionsAreExpressionsArchUnitTest and the named-read signature rule)
```

### Equality

named read versus the condition read it replaces

```text
Equal when, for every seeded set, they give the same rows in the same order (including any order the caller composed), the same loaded navigations and tracked state, the same null or exception for zero or two matches on a single read, and the same bool or minimum, computed in the database where the caller kept it there.
```

### Constructors

None.

### Laws

#### L1

```text
Each named read equals the condition read it replaces over any seeded set of its entity: same rows, same order, same loaded navigations and tracked state, null for no match and the same InvalidOperationException for two matches on a single read.
```

Refinement

Adapter

RepositoryBase

##### Treatment

Broad

###### Generator

```text
Entities of the read type seeded on SQLite in memory, with owner keys (team, portfolio, work item, feature, owner and owner type, day) drawn from a small pool so keys collide across owners
```

0 to 30 rows per test case

seeded System\.Random\, seed printed on failure for replay

###### Must include

```text
an empty table
```

```text
rows of another owner with the same day or state
```

```text
two rows matching a single read
```

one level of navigations\: the includes the override loads

```text
no property library in the test project: a halving loop written in the test removes rows while the failure holds (not executed at DESIGN)
```

```text
LINQ over the in-memory seed (or over LighthouseAppContext in parity tests) applying the same filter, never the repository member under test
```

```text
A named read written with FirstOrDefault, with Where over GetAll that bypasses the override includes, or without the caller ordering returns a different row set, order, navigation or no exception on two matches
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

#### L2

```text
No type that is not a RepositoryBase<> subclass calls, callvirts or loads a function pointer to GetAllByPredicate, GetByPredicate or Exists(Expression) declared on IRepository<> or RepositoryBase<>; the slice oracle checks its consumer group, and from S5 the compiler checks every type.
```

Invariant

Application

RepositoryConditionCallRule

##### Treatment

Finite

###### Cases

```text
call on a role port variable
```

```text
call on IRepository<T>
```

```text
call inside a lambda
```

```text
call inside an async method
```

```text
call on a GetRequiredService result with no named variable
```

```text
method group (ldftn)
```

```text
call on a concrete repository class
```

```text
The ways of calling a member in IL are a closed set of instruction forms; one fixture per form plus the RED on the real production callers covers it.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

#### L3

```text
After S5 the three condition members are protected (IsFamily) on RepositoryBase<>, no public one remains, and IRepository<> declares none of them.
```

Invariant

Adapter

RepositoryBase

##### Treatment

Finite

###### Cases

```text
GetAllByPredicate IsFamily
```

```text
GetByPredicate IsFamily
```

```text
Exists(Expression) IsFamily
```

```text
IRepository<> declares none of the three
```

```text
Three members and one interface: an exhaustive reflection check.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

#### L4

```text
The between-two-days read of IBlockedCountSnapshotRepository returns only the given owner and owner type snapshots within the two days, ordered in the database by RecordedAt then Id ascending.
```

Algebraic

Adapter

BlockedCountSnapshotRepository

##### Treatment

Finite

###### Cases

```text
rows inserted out of day order come back in day order
```

```text
rows of another owner and of another owner type on the same days are absent
```

```text
days outside the window are absent
```

```text
a second row for the same owner and day is refused by the unique index
```

```text
The ordering observation needs only the out-of-order, foreign-owner and duplicate cases; broad equality is the refinement law; the expected order is built from the seeded days, not from the repository.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

#### L5

```text
The earliest-closed reads return the minimum ClosedDate of a team work items, or of a portfolio features, computed as MIN in the database, null when none is closed, ignoring items of another team or portfolio.
```

Algebraic

Adapter

WorkItemRepository

##### Treatment

Finite

###### Cases

```text
no closed item gives null
```

```text
items of another team or portfolio are excluded
```

```text
minimum equals Min computed in memory over the seed
```

```text
A minimum over a filtered set has three distinguishing cases; the seed-based in-memory Min is the independent oracle.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

#### L6

```text
Each demo-backfill existence read is answered by Any in the database: it returns true when two or more snapshots match and never throws.
```

Algebraic

Adapter

BlockedCountSnapshotRepository

##### Treatment

Finite

###### Cases

```text
no matching snapshot gives false
```

```text
one matching snapshot gives true
```

```text
two matching snapshots give true without an exception
```

```text
The only plausible wrong implementation is a SingleOrDefault lookup, which the two-match case separates.
```

##### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

### Refuted

```text
No caller composes anything on the IQueryable a condition member returns, so a materialised list is always equivalent.
```

```text
Law scope: the IQueryable carrier lets a caller push an OrderBy, Select-then-Min or Any into the database; replacing the carrier with a list is equivalent only where the caller materialised at once. Six call sites compose; their named reads carry that work into the database query.
```

```text
BlockedCountSeriesBuilder.cs line 24 orders the query by RecordedAt in the database before ToDictionary; OverTimeFillTarget lines 65 and 92 Select then Min in the database; the demo backfill handlers call Any on it.
```

### Claims

#### C1

```text
After S5 no type outside a RepositoryBase<T> subclass can call GetAllByPredicate, GetByPredicate or Exists(Expression).
```

```text
A caller builds an ad-hoc condition against a table, so a query cannot change behind one repository and include or SingleOrDefault semantics drift per call site.
```

RepositoryBase

```text
C# source of the Lighthouse.Backend assembly
```

protected modifier on RepositoryBase\<T\> members\; members removed from IRepository\<T\>

every production type and test type

```text
dotnet build fails with CS0122 or CS1061 on an outside call; the S5 reflection oracle sees IsFamily and no interface member
```

```text
reflection; a subclass re-exposing a condition through a public wrapper (caught by RepositoryConditionsAreExpressionsArchUnitTest and the named-read signature rule); direct LighthouseAppContext queries in services (guarded by DbContextComesFromAScopeGuardTest, out of scope); raw SQL
```

#### C2

```text
Every named read added by this feature has a public signature that takes and returns no IQueryable, Expression, Func or Action.
```

```text
A named read that returns IQueryable or takes an Expression reopens the ad-hoc condition through a new door.
```

RepositoryConditionCallRule

```text
Public members of the role ports and repository classes
```

named read methods on the repository classes\, declared on their ports

application services\, policies\, controllers and UnitReader

```text
The existing RepositoryConditionsAreExpressionsArchUnitTest and the reviewer read of each new signature
```

```text
A named read returning IEnumerable<T> lazily would still run in memory; signatures return IReadOnlyList<T>, T?, bool or a scalar by D-2
```

### States

Admitted

```text
A named read on the owning repository that calls the protected condition member inside the class and returns a materialised result
```

RepositoryBase

Excluded

```text
A call to a condition member from a type that is not a RepositoryBase<> subclass: by the slice IL oracle in S1 to S4, by the compiler from S5
```

RepositoryConditionCallRule

Excluded

```text
A named read whose public signature carries IQueryable, Expression, Func or Action
```

RepositoryBase

Unknown

```text
Calls through reflection, dynamic or raw SQL, and direct LighthouseAppContext use by services: not observed by the IL rule or the compiler
```

solution\-architect

### Models

None.

### Closure

```text
named reads replace every outside condition call; condition members protected
```

Safety

Pass

DesignedNotBuilt

```text
Outside calls excluded by the protected modifier from S5 (compiler) and per consumer group by the IL rule before; checkers: C# compiler and the Mono.Cecil IL rule, no formal model (D-13).
```

##### Evidence

None.

```text
named reads replace every outside condition call; condition members protected
```

Inhabitation

Pass

DesignedNotBuilt

```text
Every caller need has a constructible named read: each of the 33 call sites was read and mapped to a list, single, bool or minimum read on its owning repository, reusing ItemsOfTeam, FeaturesWithReferenceIds, GetOpenSpell, GetSeries and GetLatestAtOrBefore where they match.
```

##### Evidence

None.

```text
named reads replace every outside condition call; condition members protected
```

PublicReachability

Pass

DesignedNotBuilt

```text
Input caller -> role port named read -> repository class -> protected member -> LighthouseAppContext; each read is reached from the existing public routes and handlers of its caller, unchanged, and observed by the adapter tests and the existing caller tests.
```

##### Evidence

None.

```text
named reads replace every outside condition call; condition members protected
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: no scheduling, queue, retry or background work is added; each named read is one awaited or synchronous call to an existing repository member.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: a single read may return one row loosely. A named read is written with FirstOrDefault instead of SingleOrDefault (R-1).
```

```text
Same exception on two matches as GetByPredicate today
```

```text
none
```

```text
A duplicate silently hidden by FirstOrDefault
```

```text
Adapter test seeds two matches and asserts the exception; S1 runs on the thorough profile
```

crafter

#### Y2

Stressor

```text
Assumption negated: a named read always passes through the override. A read calls Where on the context or on GetAll and loses FeatureRepository or WorkItemRepository includes or tracking (R-2).
```

```text
Loaded navigations and tracked state for later Save
```

```text
none
```

```text
A lazy-null navigation or an untracked entity where today it is tracked
```

```text
Adapter test asserts a navigation is loaded and the entity is tracked
```

crafter

#### Y3

Stressor

```text
Assumption negated: callers materialise at once. A caller composed an ordering, a minimum or an existence test on the query (six sites).
```

```text
The same work done in the database: ORDER BY, MIN, EXISTS
```

```text
A materialised list where the caller already called ToList or AsEnumerable
```

```text
Loading a whole table to order, minimise or test existence in memory
```

```text
S3 and S4 adapter tests on out-of-order and duplicate rows; reviewer reads the read body
```

crafter

#### Y4

Stressor

```text
Assumption negated: the lexical count found every caller. A call through GetRequiredService<Port>() or a method group was missed (R-10).
```

```text
No outside caller at S5
```

```text
A missed caller found at the S5 compile is moved in S5
```

```text
Making a member public again to compile
```

```text
The S5 compile is the exact check; IL fixtures cover the GetRequiredService and method-group forms
```

crafter

#### Y5

SinglePointOfFailure

```text
The shared RepositoryConditionCallRule support frozen at S1: a defect in it hides offenders in every later slice.
```

```text
Each slice oracle RED on its real production callers
```

```text
A missing fixture form added in a new support file by the later slice
```

```text
Editing the S1 support after its approval
```

```text
Each oracle must observe RED on its listed types before any move; the S5 compile is an independent second axis
```

acceptance\-designer

#### Y6

Bypass

```text
Reflection, dynamic, raw SQL or a direct LighthouseAppContext query in a service reaches the table without a condition member.
```

```text
Repository consumers use named reads
```

```text
These paths exist outside this feature
```

```text
Reporting them as covered by the IL rule or the compiler
```

```text
DbContextComesFromAScopeGuardTest guards context use; no other guard; out of scope
```

solution\-architect

#### Y7

Stressor

```text
Second stressor set, walkthrough over the finished design (not executed): the S5 member removal breaks test files that still mock or call a condition member, and the frozen S1 fixtures.
```

```text
All existing assertions unchanged
```

```text
Mechanical test re-wiring to named reads or a test-owned subclass in S5
```

```text
Editing S1 to S4 oracle or support bytes; weakening an assertion
```

```text
Constraint: oracle and support name condition members only through Mono.Cecil by full name and test-owned mirror types, so they compile after S5
```

acceptance\-designer

#### Y8

Stressor

```text
Second stressor set, walkthrough: Program.cs registers TeamRepository and PortfolioRepository by type and forwards three interfaces; a wrong forward creates two instances and two units of work per scope.
```

```text
One scoped instance per repository class
```

```text
none
```

```text
Two FeatureRepository-style instances in one scope
```

```text
Forward pattern of Program.cs:1289; PortFixtureLifetimesTest follows the registration; full integration suite before the push
```

crafter

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureHandler\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCloseHandler\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemStateTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureStateTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/CapturedWorkItemWrites\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepositoryTest\.cs

Create

```text
Adapter test of the named reads of a repository that has no test class yet, with an in-memory oracle over the seed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemsAskTheirRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemBlockedTransitionCaptureTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemStateTransitionRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureStateTransitionRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemBlockedTransitionRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemsAskTheirRepositoriesByNameArchUnitTest"
```

```text
RepositoryConditionCallRule lists no call from the Work Items Application types (WorkItemService and the two blocked-transition handlers); every fixture type is named by the rule. RED before: WorkItemService and both handlers are listed.
```

```text
Re-adding workItemRepository.GetAllByPredicate(...) to WorkItemService fails the scan naming it; replacing a named read with Where over GetAll is caught by the adapter tests (rows or includes differ).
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

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemBlockedTransitionCaptureHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureHandler\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemBlockedTransitionCloseHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCloseHandler\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWorkItemRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWorkItemStateTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemStateTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IFeatureStateTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureStateTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWorkItemBlockedTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemStateTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeatureStateTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemBlockedTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ItemsOfTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:22

Reuse

```text
IWorkItemRepository.ItemsOfTeam replaces WorkItemService line 164 when its includes, order and tracking match the GetAllByPredicate(TeamId) path; otherwise a new read is added beside it.
```

FeaturesWithReferenceIds

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:27

Reuse

```text
IFeatureRepository.FeaturesWithReferenceIds is reused for a Features-by-reference-id read only if its includes and order equal the override path; it is read whole in forecast order.
```

GetOpenSpell

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureBlockedTransitionRepository\.cs\:13

Reuse

```text
IFeatureBlockedTransitionRepository.GetOpenSpell is the model for the open-spell read the Work Items blocked-transition handlers need on IWorkItemBlockedTransitionRepository (same SingleOrDefault shape).
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemBlockedTransitionCaptureTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

Slice02ParentFromLinkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:33

Extend

```text
Existing test class; its repository mocks follow the named reads, assertions unchanged.
```

FeatureRepositoryDoubles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

CapturedWorkItemWrites

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/CapturedWorkItemWrites\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

InstantsUnaffectedByZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemStateTransitionRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemBlockedTransitionRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureStateTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepository\.cs\:1

CreateNew

```text
No test class exists for this repository; the new adapter test owns the named-read checks, following WorkItemStateTransitionRepositoryTest.
```

FeatureStateTransitionRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepositoryTest\.cs\:1

CreateNew

```text
No test class exists for FeatureStateTransitionRepository; the new adapter test owns its named-read checks.
```

##### Impact

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureHandler\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCloseHandler\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemStateTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureStateTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/WorkItemBlockedTransitionCaptureTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/CapturedWorkItemWrites\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/InstantsUnaffectedByZoneTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureStateTransitionRepositoryTest\.cs\:1

Changed

```text
New adapter test file.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: WorkItemService.cs holds one top-level type (its eight records are nested private sync records) - not-applicable; the two handlers, five ports and five repository classes each hold one top-level type - not-applicable; RepositoryLeakRatchetArchUnitTest.cs holds one type (fixtures already in RepositoryLeakRatchetFixtures.cs) - not-applicable; each re-wired test file is checked by the crafter at the touch and split-now in its own commit only if it holds several top-level types; new files are one type each. No move and no existing oracle selected.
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
No type in the Work Items Application namespace calls a condition member; each fixture form (role port, generic interface, lambda, async method, GetRequiredService result, method group, concrete class) is detected.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemsAskTheirRepositoriesByNameArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementList\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementListTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepositoryTest\.cs

Create

```text
Adapter test of the named reads of a repository that has no test class yet, with an in-memory oracle over the seed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeaturesControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TeamMetricsControllerTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortfolioMetricsControllerTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WriteBackTriggerServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefinementListTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionHealthServiceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConnectionHealthVerdictRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RefinementModuleBoundariesArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest"
```

```text
The rule over the six types lists no call. RED before: all six are listed.
```

```text
Re-adding a GetByPredicate call to ConnectionHealthService fails the oracle naming it.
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

RefinementList

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementList\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ConnectionHealthService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ConnectionHealthVerdictRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IBlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

BlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ItemsOfTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:22

Reuse

```text
RefinementList, WriteBackTriggerService and TeamMetricsController line 669 read a team work items then materialise; IWorkItemRepository.ItemsOfTeam is reused when includes, order and tracking match.
```

GetLatestAtOrBefore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:8

Reuse

```text
Checked first for the two metrics controllers; they need the snapshot of an owner at exactly a date (SingleOrDefault), so a new at-date read is added beside it unless the rows match.
```

RefinementModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

RefinementListTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementListTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ConnectionHealthServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

BlockedCountSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ConnectionHealthVerdictRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepository\.cs\:1

CreateNew

```text
No test class exists for this repository; the new adapter test owns the verdict-by-connection read check.
```

ConnectionHealthVerdictRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepositoryTest\.cs\:1

CreateNew

```text
No test class exists for ConnectionHealthVerdictRepository; the new adapter test owns the verdict-by-connection read check.
```

ItemsWithParent

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:25

Reuse

```text
Named read added by S1 (implemented in WorkItemRepository.cs:42); FeaturesController line 125 reads work items by parent reference id through it, so S2 needs no new target for that read
```

##### Impact

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementList\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementListTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ConnectionHealthVerdictRepositoryTest\.cs\:1

Changed

```text
New adapter test file.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: RefinementList, WriteBackTriggerService, ConnectionHealthService, the three controllers, ConnectionHealthVerdictRepository, IBlockedCountSnapshotRepository, BlockedCountSnapshotRepository, IFeatureRepository and FeatureRepository each hold one top-level type - not-applicable; RepositoryLeakRatchetArchUnitTest and RefinementModuleBoundariesArchUnitTest hold one type each - not-applicable; re-wired test files are checked at the touch; new files are one type each.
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
None of RefinementList, WriteBackTriggerService, ConnectionHealthService, FeaturesController, TeamMetricsController and PortfolioMetricsController calls a condition member.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilder\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriter\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleSnapshotWriter\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilderTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriterTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepositoryTests\.cs

Create

```text
Adapter test of the named reads of a repository that has no test class yet, with an in-memory oracle over the seed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PercentilesOverTimeSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ProcessBehaviorSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WithinSleSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSeriesBuilderTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OverTimeFillTargetTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSnapshotRecordingHandlerTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PercentileSnapshotWriterTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ProcessBehaviorSnapshotWriterTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest"
```

```text
The rule over Flow metrics Application minus the two demo handlers lists no call. RED before: BlockedCountSeriesBuilder, OverTimeFillTarget, BlockedCountSnapshotRecordingHandler and the three snapshot writers are listed. The between-two-days adapter test returns the seeded days of the one owner in ascending order and the unique index refuses a same-day duplicate; the earliest-closed reads equal the in-memory Min, null with no closed item.
```

```text
A GetByPredicate call in a snapshot writer fails the oracle; dropping the ORDER BY from the between-two-days read fails the adapter test on the out-of-order rows; a Min done in memory over a loaded list is a reviewer finding against the read body.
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

BlockedCountSeriesBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilder\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

OverTimeFillTarget

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

BlockedCountSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

PercentileSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriter\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ProcessBehaviorSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WithinSleSnapshotWriter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleSnapshotWriter\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IBlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IPercentilesOverTimeSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IProcessBehaviorSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWithinSleSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

BlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

PercentilesOverTimeSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ProcessBehaviorSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WithinSleSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWorkItemRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

GetSeries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:14

Reuse

```text
The series reads of the snapshot ports already exist; a writer or the series builder reuses them where rows and order match, and a find-by-owner-and-day or between-two-days read is added only where they do not.
```

BlockedCountSeriesBuilderTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilderTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

OverTimeFillTargetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

BlockedCountSnapshotRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PercentileSnapshotWriterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriterTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ProcessBehaviorSnapshotWriterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

BlockedCountSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PercentilesOverTimeSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ProcessBehaviorSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WithinSleSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepository\.cs\:1

CreateNew

```text
No test class exists for this repository; the new adapter test follows BlockedCountSnapshotRepositoryTests.
```

WithinSleSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepositoryTests\.cs\:1

CreateNew

```text
No test class exists for WithinSleSnapshotRepository; the new adapter test follows BlockedCountSnapshotRepositoryTests.
```

##### Impact

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilder\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/OverTimeFillTarget\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandler\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriter\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriter\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/WithinSleSnapshotWriter\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IWithinSleSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/BlockedCountSeriesBuilderTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/OverTimeFillTargetTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PercentileSnapshotWriterTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviorSnapshotWriterTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/WithinSleSnapshotRepositoryTests\.cs\:1

Changed

```text
New adapter test file.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: PercentileSnapshotWriter.cs holds one top-level type (PercentileReadings is a nested private record) - not-applicable; BlockedCountSeriesBuilder, OverTimeFillTarget, BlockedCountSnapshotRecordingHandler, ProcessBehaviorSnapshotWriter, WithinSleSnapshotWriter, the four snapshot ports and four repositories, IWorkItemRepository, IFeatureRepository, WorkItemRepository and FeatureRepository each hold one top-level type - not-applicable; RepositoryLeakRatchetArchUnitTest one type - not-applicable; re-wired test files checked at the touch; new files one type each.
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

###### T6

```text
No type in the Flow metrics Application namespace, except the two demo backfill handlers, calls a condition member.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandlerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoBlockedHistoryBackfillHandlerTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoPercentilesBackfillHandlerTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlockedCountSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PercentilesOverTimeSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ProcessBehaviorSnapshotRepositoryTests"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest"
```

```text
The rule over the two handlers lists no call; the demo backfill tests stay green; each existence read returns true for two matching snapshots without an exception. RED before: both handlers are listed.
```

```text
Re-adding a condition call to either handler fails the oracle; an existence read written with SingleOrDefault throws on the two-match adapter case.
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

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

DemoPercentilesBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IBlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IPercentilesOverTimeSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IProcessBehaviorSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

BlockedCountSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

PercentilesOverTimeSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

ProcessBehaviorSnapshotRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

IWorkItemBlockedTransitionRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IWorkItemBlockedTransitionRepository\.cs\:1

Reuse

```text
The open-spell read added at S1 for the Work Items handlers answers DemoBlockedHistoryBackfillHandler line 212 with the same SingleOrDefault shape; no new transition read.
```

GetLatestAtOrBefore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:8

Reuse

```text
Reused for a single snapshot read where its rows match; the existence reads stay a separate bool read answered by Any.
```

DemoBlockedHistoryBackfillHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

DemoPercentilesBackfillHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandlerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

BlockedCountSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PercentilesOverTimeSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ProcessBehaviorSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

##### Impact

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandler\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IBlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IPercentilesOverTimeSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/IProcessBehaviorSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoPercentilesBackfillHandlerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/PercentilesOverTimeSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: the two demo handlers, three snapshot ports and three repositories each hold one top-level type - not-applicable; RepositoryLeakRatchetArchUnitTest one type - not-applicable; re-wired test files checked at the touch.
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
Neither DemoBlockedHistoryBackfillHandler nor DemoPercentilesBackfillHandler calls a condition member.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Gains named reads or moves its condition calls to named reads; behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortFixtureLifetimesTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsageTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice08BlockedDrilldownSpecifications\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

```text
Test re-wired to the named read (mock or seeding) with unchanged assertions, or adapter test of a new named read with an in-memory oracle.
```

ARCHITECTURE\.md

Extend

```text
Prose: the condition members are protected on RepositoryBase<T>; the GetAllByPredicate allow-list sentence goes (verified by review, no test pins the wording).
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Prose: the condition members are protected on RepositoryBase<T>; the GetAllByPredicate allow-list sentence goes (verified by review, no test pins the wording).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryConditionsAreExpressionsArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryBaseTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~WorkItemRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TeamRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortfolioRepositoryTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitReaderTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PortFixtureLifetimesTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryLeakRatchetArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallRule\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/RepositoryConditionCallFixtures\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/IlDependencies\.cs

None.

None.

#### Public oracle

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest"
```

```text
RepositoryBase<> members are IsFamily, IRepository<> declares none, the assembly-wide scan is empty, and dotnet build of the production project succeeds; UnitReader answers as before (UnitReaderTest green). RED before: the members are public on both types and UnitReader is listed.
```

```text
Making GetByPredicate public again or declaring it on IRepository<T> fails the oracle; UnitReader calling teams.GetAllByPredicate fails the build.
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

IRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

RepositoryBase

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

WorkItemRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

TeamRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Existing owner of this read or call site; extended in place, no new type.
```

RepositoryBaseTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FeatureRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

TeamRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

UnitReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PortFixtureLifetimesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortFixtureLifetimesTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

RepositoryConditionLookupOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

TeamMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PortfolioMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ConnectionSaveServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkTrackingSystemConnectionUsageTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsageTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

RefinementViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

SizingLogCommandsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

TeamMetricsServiceSnapshotTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

OverTimeHistoryFillerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

PercentilesOverTimeRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ProcessBehaviorSnapshotRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

FasterUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemServiceFeatureTransitionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

Slice08BlockedDrilldownTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice08BlockedDrilldownSpecifications\.cs\:1

Extend

```text
Existing test class; its condition-member call follows a named read or the context, assertions unchanged.
```

ParentPlacementAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemDomainEventsGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemServiceTransitionSyncIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemServiceTransitionFallbackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

WorkItemServiceCsvStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

DependencyVerdictIdentityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

DemoDataStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

OAuthCredentialConcurrentLoadTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

ReportsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

CumulativeStateTimeReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

OneRefreshPerUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Extend

```text
Existing test class or test helper; re-wired to the named reads with unchanged assertions, no new test type.
```

GetAllByPredicate

ARCHITECTURE\.md\:275

Extend

```text
Existing section 6 sentence on named reads is extended in place; no new document.
```

RepositoryBase

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:509

Extend

```text
Existing ADR-270 persistence line is extended in place; no new ADR section.
```

##### Impact

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/WorkItemRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Changed

```text
Condition call or condition member replaced by a named read; callers keep the same answers.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortFixtureLifetimesTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsageTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogCommandsTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceSnapshotTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Background\/OverTimeHistoryFillerTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/ProcessBehaviorSnapshotRepositoryTests\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice08BlockedDrilldownSpecifications\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OnlyFeaturesAsParentCandidates\/ParentPlacementAcceptanceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Migrated

```text
Follows the named read; assertions unchanged.
```

documentation

ARCHITECTURE\.md\:1

Changed

```text
Architecture prose follows the shipped end state.
```

documentation

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
Architecture prose follows the shipped end state.
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1273

Changed

```text
TeamRepository and PortfolioRepository registered by type; IRepository<Team>, IRepository<Portfolio> and IPortfolioRepository forwarded to the same scoped instance (D-7).
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per touched file: IRepository.cs, RepositoryBase.cs, FeatureRepository.cs, WorkItemRepository.cs, TeamRepository.cs, PortfolioRepository.cs, UnitReader.cs and Program.cs each hold one top-level type - not-applicable; RepositoryLeakRatchetArchUnitTest holds one type and shrinks by deleting its source-scan half - not-applicable; re-wired test files checked at the touch and split-now in their own commit only if they hold several top-level types.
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
RepositoryBase<> has GetAllByPredicate, GetByPredicate and Exists(Expression) as protected (IsFamily) with no public one; IRepository<> declares none; the IL rule over the whole assembly finds no call outside RepositoryBase<> subclasses.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest"
```

###### T3

```text
No repository class or port exposes a public member with a Func condition parameter (existing guard kept unweakened).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RepositoryConditionsAreExpressionsArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
