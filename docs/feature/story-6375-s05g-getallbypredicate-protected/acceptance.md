# Acceptance brief: story\-6375\-s05g\-getallbypredicate\-protected

## Slices

### S1

##### Covers

P1

```text
The maintainer runs the Work Items repository-condition architecture check over the compiled backend
```

```text
No Work Items application type is listed as asking a repository for a condition; today the work item service (all-by-condition and single-by-condition) and both blocked-transition handlers (single-by-condition) are listed
```

```text
The maintainer sees that the Work Items module reads its work items, features and transitions only through reads its repositories name
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\.Tests\.Architecture\.RepositoryConditions\.WorkItemsAskTheirRepositoriesByNameArchUnitTest\.No\_work\_items\_application\_type\_asks\_a\_repository\_for\_a\_condition

```text
A Work Items application type asks for a condition through reflection or dynamic dispatch, which compiled code does not show as a call or function pointer (outside the declared observation)
```

###### Obligations



##### Covers

P1

```text
The same check runs the rule over made-up callers that ask a made-up repository for a condition in each way compiled code can
```

```text
Each way is named with the member it asks: on a role port, on the generic contract, inside a lambda, inside an async method, on a resolved service, a method group on the contract, a method group on a repository class, and a call on a repository class
```

```text
The maintainer can trust that an empty list means no caller asks for a condition, whichever way it was written
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\.Tests\.Architecture\.RepositoryConditions\.WorkItemsAskTheirRepositoriesByNameArchUnitTest\.The\_rule\_names\_every\_way\_a\_caller\_can\_ask\_a\_repository\_for\_a\_condition

```text
The rule recognises the members only on the made-up types and misses the real declaring types; the production check witnesses the real names and types by listing the current callers
```

###### Obligations



##### Covers

P1

```text
The same check runs the rule over made-up bystanders: a caller of other repository members including the existence check by id, a caller of a look-alike type with a same-named member, a repository class with a lambda inside it, and the repository base class
```

```text
None of the bystanders is named
```

```text
The maintainer is never told to change a caller that keeps the rule, nor a repository that owns its own queries
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

Lighthouse\.Backend\.Tests\.Architecture\.RepositoryConditions\.WorkItemsAskTheirRepositoriesByNameArchUnitTest\.The\_rule\_leaves\_other\_members\_look\_alikes\_and\_the\_repositories\_themselves\_alone

```text
A repository whose base class chain passes through a type defined in another assembly would not be recognised as a repository; every repository derives from the base class in the same assembly
```

###### Obligations



##### Covers

P3

```text
The Work Items service and both blocked-transition handlers read work items, features and transitions through the new named reads instead of a condition
```

```text
Each named read returns the same rows, order, loaded navigations and tracked state as the condition read it replaces, no row for no match and the same failure for two matches on a single read
```

```text
Teams and portfolios see the same work items, features and blocked history after a refresh as before
```

##### Disposition

NotTested

```text
This oracle and its supports observe only which callers ask for a condition. The DESIGN assigns the answer-equality law (L1, failure B1) to adapter tests of each new named read with an in-memory oracle over a seeded set, at the repository test files listed as craft targets (work item, feature, work item transition, feature transition and work item blocked transition repository tests), plus the re-wired service and handler tests with unchanged assertions; those files are targets, not oracle supports, and the named reads they drive do not exist until craft names them
```

nw\-software\-crafter

### S2

##### Covers

P1

```text
The compiled production code is checked for the refinement list, write-back trigger, connection health check and the feature, team metrics and portfolio metrics controllers asking a repository for a condition, and for the filter or query types in the signatures of the repository members they call
```

```text
The rule lists no call and no repository member they call takes or returns a filter, query or delegate type; before the move both lists name the current calls
```

```text
These readers and controllers ask their repositories for named reads with plain values, so each table has one owning repository
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

Every\_repository\_member\_these\_types\_call\_takes\_and\_returns\_no\_filter\_or\_query\_type

```text
A type outside the six keeps handing a condition to a repository
```

###### Obligations


##### Covers

P3

```text
A caller reads through a named repository member after the move
```

```text
Same rows, order, includes, single-or-none and in-database work as before
```

```text
Every caller gets the same answers as before
```

##### Disposition

NotTested

```text
Needs the named read to exist; adapter tests over a seeded context with a LINQ oracle are crafter targets, written with the named reads
```

nw\-software\-crafter

### S3

##### Covers

P1

```text
The compiled Flow metrics application, apart from the two demo backfill handlers, is checked for any call that hands a repository or role port a condition to run
```

```text
No type in that scope asks for a condition
```

```text
Flow metrics reads of snapshots, work items and features go through reads each repository names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs

No\_flow\_metrics\_application\_type\_asks\_a\_repository\_for\_a\_condition

```text
A snapshot writer swaps its condition call for a call on another look-alike type or a method group the rule would miss; the rule is witnessed against every way of calling by the frozen fixtures
```

###### Obligations


##### Covers

P1

```text
Every repository member the scoped Flow metrics types call is read from the compiled code
```

```text
None takes or returns an expression, a query, a function or an action, and at least one repository member call is seen
```

```text
A caller cannot decide how a table is read through a repository member
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest\.cs

Every\_repository\_member\_the\_flow\_metrics\_application\_calls\_takes\_and\_returns\_no\_filter\_or\_query\_type

```text
A named read that takes a Func or returns an IQueryable while no condition member is called; an empty scope that matches nothing
```

###### Obligations


##### Covers

P3

```text
A named read replaces a condition read in the blocked count series, the over-time fill target and the snapshot writers
```

```text
Same rows, order, single-or-none and database-side Min and Any as before
```

```text
Flow metrics numbers stay the same
```

##### Disposition

NotTested

```text
The named reads do not exist yet, so no public port observes them; the adapter tests the design names (between-two-days ordered read on SQLite with out-of-order rows, other owners and the unique-index refusal; the two earliest-closed Min reads against an in-memory Min over the seed incl. null and other team or portfolio excluded) are written with the reads
```

nw\-software\-crafter

### S4

##### Covers

P1

```text
Run the architecture rule over the two demo backfill handlers and the lambdas and async parts written inside them
```

```text
No call hands a repository a condition; a call to a condition member names the type and member in the failure
```

```text
The demo data backfill asks each repository for a named read, so each table has one owner of its queries
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

Neither\_demo\_backfill\_handler\_asks\_a\_repository\_for\_a\_condition

```text
A condition call hidden in a lambda or async part, or reached through a method group, would still be caught; only a call moved to an unscoped type would pass
```

###### Obligations


##### Covers

P1

```text
List every repository member the two demo backfill handlers call, by declaring type through the compiled assembly
```

```text
The list is not empty and no listed member takes or returns an Expression, IQueryable, Func or Action type
```

```text
The named reads take plain values and return rows, a single item, a flag or a scalar
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

Every\_repository\_member\_the\_demo\_backfill\_handlers\_call\_takes\_and\_returns\_no\_filter\_or\_query\_type

```text
A named read that wraps a filter in a differently named public member would be caught by its signature; an empty scope is refused by the guard
```

###### Obligations


##### Covers

P3

```text
Backfill reads move to named reads, each existence read answered by Any, with two matching snapshots seeded
```

```text
Each existence read returns true without an exception and the handler answers match those before the move
```

```text
Demo data backfill gives the same result as before
```

##### Disposition

NotTested

```text
Behaviour preservation is shown by the existing handler tests and a crafter-owned adapter test with two matching rows; the architecture rule cannot observe row results
```

nw\-software\-crafter

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Anyone reading the code of a service or role port outside the repositories sees only named, intention-revealing reads (for example 'by id' or 'active in team'); none takes a filter expression, and none hands back a deferred query.
```

```text
A scan for three method names does not see a caller that builds a query through another route, or a named member that still exposes a filter or query type in its signature.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A developer who writes new code outside a repository that tries to use a condition read on a repository or its interface gets a compile error; inside a repository the reads still work.
```

```text
A compile guard seen in one sample does not show that every role port or derived interface is closed, or that reflection, test doubles or inherited exposure are not an opening.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user of the application sees the same data as before the change: same items in the same order, same related data loaded, a single read still fails or returns nothing as it did, and existence checks and filtering stay in the database rather than loading everything into memory.
```

```text
Passing tests do not show row order for unordered cases, loaded includes on every caller, or that filtering still runs in the database rather than in memory, which only emitted queries or timing would reveal.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
