# Acceptance brief: story\-6375\-s05g\-b\-roles\-without\-irepository

## Slices

### S1

##### Covers

P1

```text
The four Flow metrics snapshot ports are inspected for the generic repository contract
```

```text
None of the four ports is assignable to any generic repository, whether directly, through another interface or through several bases
```

```text
Code outside persistence can only call the members a snapshot port names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

No\_flow\_metrics\_snapshot\_port\_inherits\_the\_generic\_repository

```text
A rule that drops the walk over inherited interfaces, or the generic-constraint branch, or a stale contract name, would name no snapshot port and pass this check on an empty result; the fixture ways test and the contract name guard fail on each of those breaks
```

###### Obligations


##### Covers

P1

```text
The rule is run over ports that inherit the contract in each way and over a clean port
```

```text
The rule names the direct base, the base through another interface, the two bases and the generic constraint ports, and does not name the clean port
```

```text
A later port cannot hide the generic repository in any of these ways
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_rule\_names\_every\_way\_a\_port\_can\_inherit\_the\_repository\_and\_leaves\_a\_clean\_port\_alone

```text
A rule that drops the walk over inherited interfaces, or drops the generic-constraint branch, leaves fixture ports unnamed and fails this check. Observed red for the interface walk break (log /tmp/claude-1000/s/108109609684/scratchpad/b1r2-walk.log): test The_rule_names_every_way_a_port_can_inherit_the_repository_and_leaves_a_clean_port_alone, Expected the direct base, through-interface, two-base and constraint ports but was only IGenericConstraintPort; file restored, diff empty. Observed red for the constraint break too
```

###### Obligations


##### Covers

P3

```text
The members of the four snapshot ports are inspected for filter and query types
```

```text
No member takes or returns a query, expression, function or action
```

```text
Snapshot reads stay named for what the caller asks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_flow\_metrics\_snapshot\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
A port that declares a member taking an expression-typed filter on its own would pass if only inherited members were scanned
```

###### Obligations


##### Covers

P1

```text
The rule looks up the generic repository contract by name in the backend assembly
```

```text
The name resolves to a generic interface, even once that interface is no longer public
```

```text
A renamed or moved repository contract cannot make every port look clean
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_generic\_repository\_contract\_the\_rule\_looks\_for\_still\_exists\_as\_a\_generic\_interface

```text
A stale contract name passes the snapshot port check on an empty result, because nothing then matches any port (observed red with a wrong name)
```

###### Obligations


##### Covers

P3

```text
The rule is run over ports that take or return a filter or query in each way and over a clean port
```

```text
The rule names the generic, plain and lambda expression members, the queryable, function and action members and a member of a base interface, and names nothing on the clean port
```

```text
A later port cannot hand its callers a filter or query in any of these ways
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_rule\_names\_every\_way\_a\_port\_can\_take\_or\_return\_a\_filter\_or\_a\_query\_and\_leaves\_a\_clean\_port\_alone

```text
A rule that ignores plain and lambda expressions, or does not scan the interfaces a port extends, leaves fixture members unnamed and fails (both observed red)
```

###### Obligations


### S2

##### Covers

P1

```text
The five Work Items ports (work items, two state-transition, two blocked-transition) are inspected for any inheritance of the generic repository contract
```

```text
None of the five is assignable to any generic repository contract, directly, through another interface or through several bases
```

```text
A caller of a Work Items port can reach only the members the port names; the generic repository stays private to persistence
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/WorkItemPortsAreNotTheGenericRepositoryArchUnitTest\.cs

No\_work\_item\_port\_inherits\_the\_generic\_repository

```text
Only some of the five drop the base, or a port drops the base but re-declares every contract member under another interface
```

###### Obligations


##### Covers

P3

```text
The members of the five Work Items ports and of every interface they extend are inspected for filter or query types
```

```text
No member takes or returns an expression, queryable, function or action
```

```text
Work Items ports keep reads named for what a caller asks, with plain values in and materialised results out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/WorkItemPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_work\_item\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
A member exposing a filter is added through a new nested interface the rule does not follow
```

###### Obligations


##### Covers

P3

```text
The four signature checks of the repository calls scan the compiled assembly while the Work Items ports no longer extend the generic repository
```

```text
A role port that a repository class implements counts as a repository type, so the demo backfill check still sees the members it calls and every guard and assertion keeps its meaning
```

```text
Behaviour stays unchanged: calls through a narrowed port still take and return no filter or query type
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

Every\_repository\_member\_the\_demo\_backfill\_handlers\_call\_takes\_and\_returns\_no\_filter\_or\_query\_type

```text
Removing the role port match from the demo backfill check makes its non-empty guard fail; the three sibling checks widen the same way
```

###### Obligations


### S3

##### Covers

P1

```text
Check that the Feature port and the Portfolio port inherit no generic repository contract
```

```text
Neither port is a generic repository, and the Feature port is still a Feature list reader
```

```text
Code outside persistence can reach only the Feature and Portfolio reads and writes the ports name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest\.cs

Neither\_the\_feature\_port\_nor\_the\_portfolio\_port\_inherits\_the\_generic\_repository

```text
Only the Feature port drops the base while the Portfolio port keeps it (both are named, so it fails)
```

###### Obligations



##### Covers

P1

```text
Check that the Feature port is still a Feature list reader
```

```text
The Feature port is assignable to the Feature list reader
```

```text
Feature list readers are still served by the Feature port
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_feature\_port\_is\_still\_a\_feature\_list\_reader

```text
The Feature port drops the generic base and the list reader together (it would fail)
```

###### Obligations


##### Covers

P3

```text
Check the members of the Feature port and the Portfolio port
```

```text
No member takes or returns a filter, query, expression or delegate
```

```text
Callers cannot decide how a table is read through these ports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_feature\_and\_portfolio\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
A filter-typed member (a Func parameter or an IQueryable return) declared on either port; observed red when an IQueryable-returning member was added to the Portfolio port and then removed
```

###### Obligations


##### Covers

P3

```text
Within one request scope, ask for the generic Feature repository and for the Feature port
```

```text
Both answers are the same repository instance
```

```text
Reads and writes through either route share one unit of work, so behaviour is unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRegistrationTest\.cs

Within\_one\_scope\_the\_generic\_repository\_and\_the\_feature\_repository\_are\_one\_instance

```text
The generic Feature repository registered separately as its own scoped instance; observed red when so registered, then restored
```

###### Obligations


### S4

##### Covers

P1

```text
The architecture rule inspects the Delivery, delivery metric snapshot and API key ports for the generic repository contract
```

```text
None of the three ports is assignable to the generic repository, directly or through another interface or base
```

```text
Code outside persistence cannot reach a repository member that these three ports never named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

None\_of\_the\_delivery\_snapshot\_and\_api\_key\_ports\_inherits\_the\_generic\_repository

```text
Only one of the three ports drops the base while another keeps it; the rule names every port still inheriting, so the oracle still fails
```

###### Obligations


##### Covers

P3

```text
The architecture rule inspects the declared members of the three ports for filter or query types
```

```text
No declared member takes or returns a queryable, expression, function or action
```

```text
Each port still offers reads named for what the caller asks, so consumers keep their behaviour
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_delivery\_snapshot\_and\_api\_key\_ports\_take\_and\_return\_no\_filter\_or\_query

```text
a filter-typed member, a Func parameter or an IQueryable return, declared on any of the three ports; observed red when an IQueryable-returning member was added to IApiKeyRepository and removed
```

###### Obligations


### S5

##### Covers

P2

```text
The architecture check reads the accessibility of the generic repository contract in the built backend.
```

```text
The contract exists and is not public.
```

```text
Code outside the backend cannot name the generic repository; every caller goes through a port that names what it reads.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

The\_generic\_repository\_contract\_is\_not\_public

```text
The contract is internal but a public type still exposes it; the public-member check catches that.
```

###### Obligations



##### Covers

P2

```text
The architecture check scans every compiled type of the backend for members that reference the generic repository.
```

```text
No member is named outside the composition root, the repository classes and the persistence adapters; a failure names the type and the member.
```

```text
The updaters, the licence guard and the API helpers read through the unit reader or a role port, never the generic repository.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

No\_type\_outside\_the\_composition\_root\_the\_repository\_classes\_and\_the\_persistence\_adapters\_holds\_the\_generic\_repository

```text
A holder reaches the contract only through reflection by name, which the IL scan cannot see.
```

###### Obligations


##### Covers

P2

```text
The architecture check reads the signatures of every public member of every public backend type.
```

```text
No public member takes, returns or exposes the generic repository.
```

```text
No public entry point hands the generic repository to a caller.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

No\_public\_member\_of\_a\_public\_type\_names\_the\_generic\_repository

```text
A protected member of a public type names the contract; the compiler refuses that once the contract is internal.
```

###### Obligations


##### Covers

P1

P3

```text
The architecture check reads every member declared on the fourteen role ports.
```

```text
No member takes or returns a queryable, an expression, a function or an action.
```

```text
Each port answers named questions with materialised results; callers cannot shape the database read.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

None\_of\_the\_fourteen\_role\_ports\_takes\_or\_returns\_a\_filter\_or\_a\_query

```text
A port returns a lazily evaluated sequence that is not a queryable.
```

###### Obligations



##### Covers

P2

```text
The holder scan runs over made-up holders (a field, a constructor parameter, a resolve inside a generic class, a generic helper parameter, a type beside a module registration) and over made-up homes.
```

```text
Exactly the five holders are named, each with its holding member; the module registration, the persistence adapter, the repository base and a repository class are not named.
```

```text
The guard names a new holder however it holds the contract and leaves the legitimate homes alone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest\.cs

The\_scan\_names\_every\_way\_a\_type\_can\_hold\_the\_repository\_with\_its\_member\_and\_leaves\_the\_homes\_alone

```text
A holder in a namespace the scan pattern excludes; the production scan reads every namespace.
```

###### Obligations







##### Covers

P3

```text
The unit reader counts Teams and Portfolios over stored units: none; two Teams (one without a connection) and one Portfolio.
```

```text
Both counts are zero when nothing is stored; the counts are 2 and 1, the Team without a connection included, and Portfolios never count as Teams.
```

```text
The licence guard refuses and allows adding units at the same limits as before, counted in the database.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

UnitReaderTest

```text
The guard keeps loading every unit to count it; the holder scan names any guard still resolving the generic repository.
```

###### Obligations




##### Covers

P3

```text
The Team, Portfolio and Forecast updaters run their refresh scan over the units the unit reader returns.
```

```text
An update is triggered for exactly the stored units that are due, and none when no unit is stored, as before.
```

```text
Background refreshes update the same Teams and Portfolios as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

TeamUpdaterTest\, PortfolioUpdaterTest\, ForecastUpdaterTest

```text
An updater reads a narrower unit list than before; the existing due and not-due rows of each updater test catch a missing unit.
```

###### Obligations




##### Covers

P1

```text
The role port rule runs over made-up ports: a direct base, a base through another interface, two bases, a generic constraint, and a clean port declaring Add and Save.
```

```text
The four inheriting ports are named and the clean port is not.
```

```text
A port cannot hide the generic repository by any way of inheriting it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_rule\_names\_every\_way\_a\_port\_can\_inherit\_the\_repository\_and\_leaves\_a\_clean\_port\_alone

```text
A port reaches the contract through a member type rather than a base; the holder scan names that member.
```

###### Obligations





##### Covers

P3

```text
The filter rule runs over made-up ports returning a queryable, taking an expression, taking a function, and a clean port.
```

```text
Each filter member is named and the clean port is not.
```

```text
A port cannot hand its caller a filter or a query in any wrapping.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RolePorts\/FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest\.cs

The\_rule\_names\_every\_way\_a\_port\_can\_take\_or\_return\_a\_filter\_or\_a\_query\_and\_leaves\_a\_clean\_port\_alone

```text
A delegate type other than Func or Action in a port signature.
```

###### Obligations




##### Covers

P2

```text
The repository leak ratchet lists the API types that still depend on a repository.
```

```text
The list holds exactly the controllers still depending on a repository; the API helpers are no longer on it.
```

```text
API code reaches stored data only through role ports and published readers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

RepositoryLeakRatchetArchUnitTest

```text
A controller swaps one repository dependency for another; the ratchet only bounds the set.
```

###### Obligations


##### Covers

P2

```text
The licensing boundary check scans what the licensing module references in Organisation set-up.
```

```text
Licensing reaches Organisation set-up only through its published contracts, the unit reader included.
```

```text
The licence guard counts units through the published reader, not the persistence classes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs

LicensingModuleBoundariesArchUnitTest

```text
Licensing calls a published contract member that loads more than it needs.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A developer reading any role port sees only the operations its production consumers call, with the same signatures as before, and no role port can be used where a generic IRepository<T> is expected.
```

```text
The oracle cannot see members declared but unused, or conversions reachable only through a base chain the check did not walk.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A developer outside the composition root cannot reach IRepository<T> from any production type: it is not public, and no public member signature names it.
```

```text
The oracle sees only the types it inspects; a signature that names it indirectly (generic argument, nested type) may escape it.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user of the app sees the same behaviour: updaters update the same units, the licence guard counts the same teams and portfolios, and role ports accept and return no query or expression types.
```

```text
The oracle cannot see behaviour on data shapes or database providers it did not exercise, nor that the counting happens in the database.
```

None.

None.

None.

### Waivers

#### E3

```text
Benjamin Huser-Berta (maintainer), waiver given 2026-12-05 for feature B under the standing Epic 6507 waiver
```

```text
2026-12-05T08:54:33Z
```

```text
Behaviour-free re-wiring: the updaters and the licence guard read the same units through IUnitReader, and the counts are database COUNTs over the same rows. No admitted public probe shows per-class test results or emitted SQL; the backend-tests probe printed nothing.
```

```text
UnitReaderTest count tests (seen red), TeamUpdaterTest 33, PortfolioUpdaterTest 47, ForecastUpdaterTest 60, LicenseGuardAttribute* 14, full filtered suite 17810/0 at 03b3bbf5d, B5 mutation 9/9 on changed lines
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe architecture-rules (Architecture suite incl. the five S1-S5 oracles, run via declared console script): Test Run Successful, 2814/2814 passed, exit 0. Covers role ports not assignable to IRepository<T> (inheriting fixtures named), IRepository<T> internal, assembly-wide scan, no IQueryable/Expression/Func members.
```

### E2

met

#### Observations

```text
Probe architecture-rules (Architecture suite incl. the five S1-S5 oracles, run via declared console script): Test Run Successful, 2814/2814 passed, exit 0. Covers role ports not assignable to IRepository<T> (inheriting fixtures named), IRepository<T> internal, assembly-wide scan, no IQueryable/Expression/Func members.
```

### E3

not_examined

```text
No public observation of updater or licence-guard behaviour or database-side counting; backend-tests probe returned empty output. Prerequisite: behavioural run output; owner: evidence capture.
```
