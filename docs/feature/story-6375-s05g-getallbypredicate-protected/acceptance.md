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

### S5

##### Covers

P2

```text
The maintainer runs the architecture check that reads the repository base class
```

```text
The base class still declares the three members that take a condition, and each is protected, none public
```

```text
Only a repository class can hand its own table a condition; code elsewhere that tries does not compile
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

The\_repository\_base\_class\_keeps\_each\_condition\_member\_protected

```text
A condition member is internal or protected internal instead of protected; the check asks for protected only, so that fails it too
```

###### Obligations






##### Covers

P2

```text
The maintainer runs the architecture check that reads every interface of the backend
```

```text
No interface, the generic repository contract and every role port included, declares a member that takes a condition
```

```text
Holding a repository contract or a role port gives no way to hand the table a condition
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

No\_repository\_contract\_or\_role\_port\_declares\_a\_condition\_member

```text
A role port declares a condition member under another name; that is a renamed door the name match cannot see, left to review
```

###### Obligations




##### Covers

P2

P1

```text
The maintainer runs the architecture check that reads every repository class
```

```text
No class deriving from the repository base class declares a member taking a condition that is not protected; the feature and work item overrides are protected
```

```text
Holding a concrete repository class gives no public way to hand its table a condition
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

No\_repository\_class\_exposes\_a\_condition\_member\_publicly

```text
A repository class adds a public read that takes a Func instead of an Expression; the existing delegate-condition guard catches that
```

###### Obligations



##### Covers

P1

```text
The maintainer runs the architecture check that scans the compiled backend for calls
```

```text
No type outside the repository base class and its subclasses calls, or takes a pointer to, any of the three condition members; today the unit reader is named
```

```text
Every read of a table outside its repository goes through a read the repository names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

No\_production\_type\_outside\_a\_repository\_asks\_a\_repository\_for\_a\_condition

```text
A caller reaches a condition member through reflection or a dynamic call; the compiler and the protected access close that path in normal code
```

###### Obligations



##### Covers

P1

```text
The maintainer runs the architecture check that reads what the unit reader calls on its repositories
```

```text
The unit reader calls at least one repository member, and none of them takes or returns a filter, a query, an expression or a delegate
```

```text
The unit reader reads teams and portfolios through reads named for what it asks, with plain values in and materialised results out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest\.cs

Every\_repository\_member\_the\_unit\_reader\_calls\_takes\_and\_returns\_no\_filter\_or\_query\_type

```text
The unit reader queries the database context directly instead of a repository; the design rejects that, and review checks it
```

###### Obligations


##### Covers

P1

```text
The maintainer runs the existing architecture check of repository member parameters
```

```text
No repository class or port exposes a public member taking a delegate condition, unchanged and still green
```

```text
No repository offers an in-memory condition read as a way round the protected members
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

NoPublicMemberOfARepositoryTakesADelegateCondition

```text
A public member takes an Expression condition; the new check of repository classes covers that
```

###### Obligations


##### Covers

P3

```text
A caller, the unit reader included, asks its repository through the new named reads
```

```text
Same rows, order, loaded includes, tracking and single-or-none outcomes as the condition reads gave
```

```text
Teams, portfolios and every other read show the same data as before the change
```

##### Disposition

NotTested

```text
The named reads on the team and portfolio repositories do not exist yet; their adapter tests with an in-memory oracle over seeded rows are written with them, and the existing unit reader and repository tests stay green with unchanged assertions
```

nw\-software\-crafter

##### Covers

P1

```text
The maintainer runs the repository leak ratchet after this change
```

```text
The source scan for condition calls and its scan tests are gone; the controller dependency half is unchanged
```

```text
One check enforces the law, the compiler, with no second list to keep in step
```

##### Disposition

NotTested

```text
Deleting a test's own source scan changes test code that no public port observes; the compile and review confirm it
```

nw\-software\-crafter

##### Covers

P1

```text
The maintainer runs the existing rule check over made-up callers that ask a made-up repository for a condition in each way compiled code can
```

```text
Each way is named: on a role port, on the generic contract, inside a lambda, inside an async method, on a resolved service, a method group, and on a concrete repository class
```

```text
An empty list from the whole-backend scan means no caller asks for a condition, however it was written
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/WorkItemsAskTheirRepositoriesByNameArchUnitTest\.cs

The\_rule\_names\_every\_way\_a\_caller\_can\_ask\_a\_repository\_for\_a\_condition

```text
The rule recognises the members only on the made-up types; the whole-backend scan witnesses the real names by listing the unit reader today
```

###### Obligations








##### Covers

P3

```text
The existing adapter test seeds work items of two teams in several states and reads one team's items by name
```

```text
Exactly that team's items, whatever their state, each with its team loaded and tracked; the other team's items are absent
```

```text
A team sees the same work items as before the condition read was replaced
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

ItemsOfTeam\_ReadsEveryItemOfThatTeamWhateverItsState\_WithItsTeam\_Tracked

```text
A named read that returns the right rows in another order; the read promises no order here
```

###### Obligations



##### Covers

P3

```text
The existing adapter test stores two features with one reference id and reads the single feature holding it
```

```text
The read fails as a single-or-none lookup does on two matches
```

```text
A duplicated reference id still shows up as the same failure, not as a silently chosen feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

FeatureWithReferenceId\_TwoFeaturesHoldIt\_Throws

```text
The read throws for another reason on two matches; the exception type is pinned, not its message
```

###### Obligations


##### Covers

P3

```text
The existing adapter test inserts blocked-count snapshots of three owners over ten days in shuffled order and reads one owner between two days
```

```text
Only that owner's snapshots from the first to the last day inclusive, oldest day first; other owners, other owner types and days outside the window are absent
```

```text
The blocked-count chart shows the same days in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

GetBetween\_ReadsOneOwnersDaysFromStartToEndInclusive\_OldestDayFirst\_WhateverTheInsertOrder

```text
An order that happens to match the seed; the seed is shuffled with a fixed seed, so the insert order differs from the day order
```

###### Obligations




##### Covers

P3

```text
The existing adapter test stores a second blocked-count snapshot for one owner on one day
```

```text
The database refuses it
```

```text
Two snapshots of one day can never be stored, so the ordered read has no ties
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

A\_second\_snapshot\_of\_one\_owner\_on\_one\_day\_is\_refused\_by\_the\_database

```text
The refusal comes from another constraint; the test pins only that the save is refused
```

###### Obligations


##### Covers

P3

```text
The existing adapter test seeds closed and open work items of three teams and asks each team's earliest close
```

```text
The minimum close date computed in memory over that team's seeded items; nothing for a team with no closed item; other teams' items never count
```

```text
The history fill starts on the same day as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

EarliestClosedDateOfTeam\_IsTheEarliestCloseOfThatTeamsItems\_AndNullWhenNoneIsClosed

```text
A read that loads every row and takes the minimum in memory gives the same answer; whether the minimum runs in the database is left to review of the query
```

###### Obligations




##### Covers

P3

```text
The existing adapter test seeds closed and open features of portfolios and asks each portfolio's earliest close
```

```text
The minimum close date computed in memory over that portfolio's seeded features; nothing when none is closed; other portfolios' features never count
```

```text
The portfolio history fill starts on the same day as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

EarliestClosedDateOfPortfolio\_IsTheEarliestCloseOfThatPortfoliosFeatures\_AndNullWhenNoneIsClosed

```text
A read that takes the minimum in memory gives the same answer; whether it runs in the database is left to review of the query
```

###### Obligations




##### Covers

P3

```text
The existing adapter test stores snapshots only on the day itself, on later days and for other owners and owner types, then asks whether the owner has one before the day
```

```text
No
```

```text
The demo backfill still fills an owner that has no earlier snapshot
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

HasSnapshotBefore\_OnlyTheDayItselfLaterDaysOtherOwnersOrTypesExist\_AnswersFalse

```text
A read that answers no for every owner; the two-snapshot test answers yes
```

###### Obligations


##### Covers

P3

```text
The existing adapter test stores two snapshots of one owner before a day, then asks whether the owner has one before the day
```

```text
Yes, without an exception
```

```text
The demo backfill skips an owner with earlier history instead of failing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

HasSnapshotBefore\_TwoSnapshotsOfTheOwnerBeforeTheDay\_AnswersTrueWithoutThrowing

```text
A read that answers yes for every owner; the no-snapshot test answers no
```

###### Obligations


##### Covers

P3

```text
The adapter test stores one team and no work item at all, then reads that team's items by name
```

```text
Nothing, from a work item table that is confirmed empty
```

```text
A team with no work items yet sees an empty list, as before the condition read was replaced
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

ItemsOfTeam\_NoWorkItemIsStoredAtAll\_ReadsNothing

```text
A read that always answers empty; the seeded tests of the same read answer that team's items
```

###### Obligations


##### Covers

P3

```text
The adapter test stores one snapshot of an owner before a day, one on the day itself and one of another owner before it, then asks whether the owner has one before the day
```

```text
Yes
```

```text
The demo backfill skips an owner with a single earlier snapshot instead of filling it again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Adapters\/Persistence\/BlockedCountSnapshotRepositoryTests\.cs

HasSnapshotBefore\_ExactlyOneSnapshotOfTheOwnerBeforeTheDay\_AnswersTrue

```text
A read that answers yes for every owner; the no-earlier-snapshot test answers no
```

###### Obligations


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

#### E3

```text
Benjamin Huser-Berta (maintainer), standing waiver for the Stories of Epic 6507 (2026-12-02)
```

```text
2026-12-04T12:24:33Z
```

```text
Behaviour-free move: a named read replaces each predicate call with the same filter, order and includes. No admitted public probe shows emitted SQL, row order or loaded includes; the backend-tests probe printed nothing and metrics-answers-compare timed out.
```

```text
Adapter tests on a real database (RepositoryAdapterFixture) pin each named read's filter, order and includes: FeatureRepositoryTest 22/22, WorkItemRepositoryTeamStateReadsTest 2/2, the snapshot repository tests; the five RepositoryConditions architecture tests 17/17; host pre-push gate at 2814bc4e7: filtered dotnet test 17776 passed, 0 failed.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe architecture-rules (whole architecture suite, run once): 'Test Run Successful. Total tests: 2799 Passed: 2799', exit 0. Test names not shown in captured tail, so the five S05g rule classes are not individually named.
```

### E2

met

#### Observations

```text
Probe architecture-rules (whole architecture suite, run once): 'Test Run Successful. Total tests: 2799 Passed: 2799', exit 0. Test names not shown in captured tail, so the five S05g rule classes are not individually named.
```

### E3

unmet

#### Observations

```text
Probe backend-tests with a filter for the five S05g arch classes plus UnitReaderTest: exit 0 but empty output, so no pass count or test names observed. Probe workitems-edge-show: 100 tests, 100 passed. metrics-answers-compare timed out at 100s with no result. No emitted SQL or timing was captured for row order, includes or in-database filtering.
```

observation_gap

#### Waiver

None.
