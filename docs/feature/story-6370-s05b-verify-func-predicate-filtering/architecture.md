# Architecture brief: story\-6370\-s05b\-verify\-func\-predicate\-filtering

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs

Extend

```text
GetByPredicate and Exists(condition) take Expression<Func<T,bool>>
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs

Extend

```text
Both members build one Queryable so the provider translates the condition
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Override filters in the query and keeps its includes, so only the matching Feature's graph is read
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~RepositoryConditionLookupOnBothProvidersTests
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~RepositoryConditionsAreExpressionsArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Call IRepository<T>.GetByPredicate and Exists(condition) with an inline condition on a SQLite database file and on the shared Postgres container: Feature, snapshot and blocked-transition rows, a duplicate match, no match, an unsaved edit of the condition column in the same scope. Run the architecture rule over IRepository<T> and its implementers.
```

```text
A snapshot or blocked-transition lookup sends exactly one statement with a WHERE and tracks exactly the matching row; the Feature lookup's statements each filter by the looked-up reference and track only that Feature's graph (its Feature, Portfolio, FeatureWork, Team and forecasts). No match returns null, Exists answers true or false, two matches throw InvalidOperationException, identically on both providers; after an unsaved edit of the condition column in the same scope, the lookup answers from the stored value on both providers; the rule finds no public member taking System.Func.
```

```text
The Func form reads and tracks the whole table (no WHERE, all rows tracked), a provider returns a different row or error, the lookup answers from the unsaved edited value, or a Func-taking public member is added and the rule stays green.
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
Layers: Domain unchanged. Application and ports: IRepository<T> lookup takes Expression, outcomes T?, bool or InvalidOperationException. Adapter: RepositoryBase and FeatureRepository build one Queryable; Feature keeps its includes. Infrastructure: SQLite and Postgres translate to WHERE. Paradigm object_oriented: the decision stays in the repository that owns the table, no service decides it. Fix F1 of the DESIGN record is confirmed; F2 and F3 are not taken.
```

```text
Checker mapping: no state-machine, temporal or proof claim exists, so Quint, TLA+ and Agda are not used; each claim is covered by the provider test (finite cases) and the architecture rule. Liveness is not applicable. quint exists on PATH, tlc does not; neither is needed. Type strength: C# compiler rejects a Func argument at the port; invalid state is a Func-taking public member, excluded by the rule.
```

```text
A lookup by condition answers from the stored rows. An unsaved in-memory edit of a condition column in the same scope is not seen; a caller that needs it saves first. The database filters, and this difference was accepted when F1 was chosen. WorkItemBlockedTransitionCloseHandler looks the open transition up first, then sets LeftAt and saves at once, so no production site is affected.
```

##### Constraints

```text
No bound on condition shape or row count is stated by the authority; the lookup keeps the single-row contract (more than one match throws). Scope out: other callers moving to ports (S05c, S05e), making GetAllByPredicate protected (S05g), and a shared statement-recording helper.
```

##### Reuse

GetAllByPredicate

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:61

Reuse

```text
Already filters with Where(Expression); GetByPredicate and Exists follow the same shape, no new owner
```

GetFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:191

Reuse

```text
Existing graph-include query over Features; the GetByPredicate override filters it with the expression instead of AsEnumerable, as GetById already does
```

GetByPredicate

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:56

Extend

```text
Owner of the single-row lookup; its parameter type changes, behaviour (SingleOrDefault, throws on two matches) stays
```

SharedPostgresContainer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/SharedPostgresContainer\.cs\:12

Reuse

```text
Provider test uses the shared Postgres container, no second container
```

RepositoryLeakRatchetArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs\:25

CreateNew

```text
Its rules are by-name ratchets over call sites; a no-Func signature rule is a different law with no list, so it gets a sibling file
```

IRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:16

Extend

```text
The one port for the lookup; two members change parameter type, no new interface
```

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IRepository\.cs\:16

Changed

```text
GetByPredicate and Exists(condition) change parameter type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:41

Changed

```text
Exists and GetByPredicate become Queryable
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:51

Changed

```text
Override drops AsEnumerable
```

production\-callers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:168

UnchangedCompatible

```text
Callers pass inline lambdas, which compile unchanged to Expression; a caller that does not compile is added as a target
```

test\-setups

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Migrated

```text
About 30 test files naming It.IsAny<Func<T,bool>>() move to Expression and stubs call Compile(); mechanical, found by grep GetByPredicate
```

docs

ARCHITECTURE\.md\:1

Changed

```text
Section 8 (Persistence) gets one bullet saying the members filter in the database; written at finalize
```

##### Agreement

IRepository\<T\>\.GetByPredicate and Exists\(condition\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/RepositoryBase\.cs\:56

Producer

Migrated

```text
Now takes an expression tree
```

IRepository\<T\>\.GetByPredicate and Exists\(condition\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:51

Producer

Migrated

```text
Override matches the new signature
```

IRepository\<T\>\.GetByPredicate and Exists\(condition\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:168

Consumer

UnchangedCompatible

```text
Inline lambda compiles to the expression
```

IRepository\<T\>\.GetByPredicate and Exists\(condition\)

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Consumer

Migrated

```text
Mock matchers and stubs retyped
```

##### Not applicable

contract_tests

```text
Producer and every consumer ship in one deployable and change in the same commit; the provider test already runs the real repository against real providers.
```

prefactoring

```text
IRepository.cs, RepositoryBase.cs and FeatureRepository.cs each hold one type (new test files hold one type); nothing moves, and the change is the signature itself.
```

##### Boundaries

```text
IRepository<T>.GetByPredicate(Expression<Func<T,bool>>) and Exists(Expression<Func<T,bool>>), called by application services and controllers
```

###### Driven ports

```text
LighthouseAppContext DbSet<T> through EF Core (SQLite, Npgsql)
```

```text
Callers depend on IRepository<T>; repositories depend on EF Core; the condition crosses the port as an expression tree, never a delegate
```

###### Failures

####### B1

```text
A condition EF cannot translate
```

Refusal

```text
The provider throws InvalidOperationException when the query runs; no silent whole-table read
```

##### Observations

```text
Recorded SQL statements and the number and kind of tracked entities after a lookup, plus the returned row, Exists answer or thrown exception
```

statement list\, tracked entity count\, T\?\, bool\, exception type

```text
Row-level locking, query plan, and timing
```

##### Equality

lookup

```text
Two repositories are equal when, for the same condition and data, they return the same row or null, the same Exists answer and the same exception type
```

##### Constructors

None.

##### Laws

###### L1

```text
For a condition c and a table, GetByPredicate(c) returns the single row matching c, null when none, and throws InvalidOperationException when two match; Exists(c) is GetByPredicate(c) != null; the result is unchanged from the Func form and equal on SQLite and Postgres.
```

Invariant

Adapter

RepositoryBase

###### Treatment

Finite

###### Cases

```text
one match
```

```text
no match
```

```text
two matches
```

```text
Feature with graph
```

```text
snapshot table
```

```text
blocked-transition table
```

```text
Finite domain of seeded rows per provider; no property test
```

###### Evidence

None.

###### L2

```text
A lookup by condition sends a statement with a WHERE and tracks only the matching row; for Feature, only the matching Feature's graph.
```

Invariant

Adapter

RepositoryBase

###### Treatment

Finite

###### Cases

```text
SQLite statement and tracked count
```

```text
Postgres statement and tracked count
```

```text
control: a Func-free read still shows a WHERE
```

```text
Observed by recording statements and the change tracker
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
A shared repository member cannot take a delegate condition
```

```text
A Func condition silently reads and tracks the whole table
```

IRepository

```text
Expression<Func<T,bool>> from inline lambdas
```

IRepository\.GetByPredicate

application services and controllers

```text
Compile error for a non-expression argument; architecture rule for any new Func member
```

```text
A Func hidden in a new public member of an implementer is caught by the rule; a lambda calling a non-translatable method fails at runtime on the provider, not at compile time
```

##### States

Excluded

```text
A public repository member with a Func condition parameter
```

RepositoryConditionsAreExpressionsArchUnitTest

##### Models

None.

##### Closure

```text
Expression conditions on shared repository members
```

Safety

Pass

DesignedNotBuilt

```text
Type signature plus architecture rule exclude Func; no state model, so no formal checker claim
```

###### Evidence

None.

```text
Lookup by condition
```

PublicReachability

Pass

DesignedNotBuilt

```text
Caller inline lambda to IRepository to RepositoryBase to DbSet in the oracle
```

###### Evidence

None.

```text
Lookup by condition
```

Inhabitation

Pass

DesignedNotBuilt

```text
Seeded row is returned through RepositoryBase.GetByPredicate
```

###### Evidence

None.

```text
Lookup by condition
```

Liveness

Pass

Observed

```text
Not applicable: synchronous single query, no progress or fairness claim
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption: every caller condition translates to SQL
```

```text
Same row, same exists answer, same duplicate error
```

```text
A caller adjusts its condition
```

```text
Silent client-side evaluation or changed answer
```

```text
Untranslatable condition throws at run time on first call
```

crafter \(compile and caller tests\)

###### Y2

Stressor

```text
Assumption: provider semantics match (string case, null)
```

```text
Same answers on SQLite and Postgres
```

```text
None
```

```text
Different row per provider
```

```text
Collation differences on string conditions
```

acceptance designer \(parity cases\)

###### Y3

Bypass

```text
A new Func member added on an implementer
```

```text
No Func condition on shared members
```

```text
Private or protected Func use (the constructor)
```

```text
Public Func parameter
```

```text
Non-repository code is out of the rule
```

RepositoryConditionsAreExpressionsArchUnitTest

##### Architectural tests

###### T1

```text
No public member of IRepository<T> or of any type implementing it takes a System.Func<,> parameter; a member added later is caught.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~RepositoryConditionsAreExpressionsArchUnitTest
```

##### Contract tests

None.

## ADRs

None.
