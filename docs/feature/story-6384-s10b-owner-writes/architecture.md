# Architecture brief: story\-6384\-s10b\-owner\-writes

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, ports and adapters, as the repository has it. S1 to S4 are slices B1 to B4 of docs/feature/story-6384-s10-data-ownership/design/feature-b-recut.md; feature C is out, and no slice here prepares or assumes its answer.
```

#### D2

```text
Each slice goes port or parameter first, then the callers, then the list lines leave, all in the slice. No new event, no schema change, no new ADR: ADR-292 (one owner per table) and ADR-268 (inline lists compared both ways) already decide it.
```

#### D3

```text
No model for the manual order: one database transaction and one fill-only-where-empty check move unchanged to another class, so no new protocol, concurrency or crash window appears. No model for the blocked history, the Team delete, the test helper and the parameters: none shares state across actors or has more than one step. The checks are the IL rules, the relational SQLite rows and the unchanged behaviour tests. No generated property is added, because no law here ranges over a new input domain.
```

#### D4

```text
Carriers: FeatureMovePlacement (Organisation set-up) holds the outcome of a move; the ids in their new sequence are a plain list; blocked spells are plain (id, entered at) pairs. No error type and no per-process state is added.
```

### Constraints

#### K1

```text
S1 to S4 are behaviour-free: no API route, DTO, response, event, snapshot value, foreign key, cascade or schema change; NoPendingModelChangesTest stays green and unmodified on both providers. No rule or list is loosened; a list line leaves in the slice that stops the write. No stored or validated input changes, so no input bound applies. S5 changes one thing a user sees, the estimate of a Feature's child items whose Team inherits its estimation field; no route, DTO shape or schema change.
```

#### K2

```text
Tests: one new oracle file per slice, no support file, and no edit of an earlier slice's oracle. New tests start no web host and no container. Every row must fail for a real defect. Commands run under the shared dotnet lock; the live-connector categories never run. code-fact is not used.
```

#### K3

```text
In S1 to S4 reads per round stay as they are: no inner reader gains an IConnectionReader call, and no call sits in a loop over rows, items, Deliveries or Teams. S5 adds one read of each Team that has a child item of the Feature, never one per item.
```

#### K4

```text
Feature B is cut into B1 to B4 and feature C into C1 to C3 (re-cut by DESIGN, 2026-12-10, measured on HEAD ec226f303). Feature C is out of this feature.
```

#### K5

```text
Rigor is standard for all four slices (maintainer, 2026-12-05): acceptance designer and crafter sonnet, reviewers haiku.
```

#### K6

```text
Deleting a Team needs no new reaction in Work Items: the database cascade already removes the Feature work before a reaction to the delete event could run, so the explicit delete in the Team repository goes (re-cut B2).
```

#### K7

```text
Order: B1 and B2 stand alone in either order; B3 (tests only) lands before B4 so no test is edited twice. The entry point still takes the connection from the unit and hands it down, so nothing reads by id yet (re-cut, Order section).
```

#### K8

```text
Logical ownership only, no physical separation; database foreign keys and cascades stay (Epic decision D-6264-13). The ratchet lists only shrink, and each ratchet lands in the slice that shrinks its list (ADR-268).
```

#### K9

```text
Work Items' port for the manual order sits in its Contracts, next to set-up's existing unit-refresh port, and covers both writers; the adapter owns the transaction (re-cut B1).
```

#### K10

```text
Maintainer, 2026-12-10: M1 is option a (a unit together with its connection answers an inherited setting), so feature C runs later and S3 and S4 stay in this feature. M2 is fixed inside this Story as S5, without an ADO Bug.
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
Every party is in one deployable and changes in the same commit; no wire or stored shape changes
```

agreement

```text
No wire, stored or config contract changes; the changed members are in-process and every caller is a target of its slice
```

### Boundaries

```text
IFeatureRankingService, IFeatureRankSeeder, the refresh events, Team deletion, and the IL rules over the compiled backend and test assembly
```

#### Driven ports

```text
IManualFeatureOrder (Work Items Contracts)
```

```text
IBackdatedBlockedSpells (Work Items Contracts)
```

```text
LighthouseAppContext on SQLite and Postgres
```

```text
Organisation set-up and Flow metrics depend on Work Items' Contracts only; Work Items' adapter depends on the database; Contracts name only shared models and other Contracts
```

#### Failures

##### B1

```text
A move names a Feature or target that does not exist
```

Refusal

```text
FeatureNotFound or TargetNotFound, nothing written, no event, as today
```

### Observations

```text
Which compiled production type writes which table owned by another context
```

NUnit outcome naming writer and table

```text
raw SQL text, and an entity method that changes its own fields
```

```text
Stored Feature places, blocked spells and Feature work after a move, a demo refresh and a Team delete
```

rows read back in a fresh scope on relational SQLite

```text
Postgres-only behaviour, seen by the Postgres E2E run
```

### Equality

behaviour

```text
Two candidates are equal when every existing behaviour test gives the same result and NoPendingModelChangesTest reports no change on either provider
```

### Constructors

None.

### Laws

#### L1

```text
A move writes only the places that change, and either all of them or none
```

Invariant

Infrastructure

ManualFeatureOrder

##### Treatment

Finite

###### Cases

```text
a move among Features that already hold places 1..n updates only the rows between the two positions
```

```text
a write that fails after the first changed row leaves every place as it was
```

```text
two cases cover the changed-only check and the transaction
```

##### Evidence

None.

#### L2

```text
Seeding never overwrites a place somebody chose
```

Invariant

Infrastructure

ManualFeatureOrder

##### Treatment

Finite

###### Cases

```text
a place written between the seeder's read and its write stays
```

```text
Features with no place are appended after the last one in the tracker's sequence
```

```text
the race has one window, between the two reads
```

##### Evidence

None.

#### L3

```text
Deleting a Team leaves no Feature work of that Team
```

Invariant

Infrastructure

LighthouseAppContext

##### Treatment

Finite

###### Cases

```text
Team with Feature work, deleted in a scope that has not loaded the work
```

```text
one cascade; the in-memory provider would not show it, so relational SQLite
```

##### Evidence

None.

#### L4

```text
An inner reader gives the same answer for the connection handed in as it gave for the unit's own
```

Invariant

Application

the readers listed in S4

##### Treatment

Finite

###### Cases

```text
unit on a connection with additional fields and mappings
```

```text
unit without a connection, where three readers leave rules as stored
```

```text
pinned by the unchanged behaviour rows
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
Organisation set-up, the demo handler and TeamRepository no longer write Feature places, blocked spells and Feature work; Work Items does
```

```text
A second writer changes another context's rows behind its rules
```

Work Items

```text
a sequence of Feature ids; backdated spells per item
```

IManualFeatureOrder and IBackdatedBlockedSpells

FeatureRankingService\, FeatureRankSeeder\, DemoBlockedHistoryBackfillHandler

```text
OnlyTheOwnerWritesItsTablesArchUnitTest names no such writer and its list holds no such line
```

```text
raw SQL; the other listed writers (OrphanedFeatureCleanupService, Tracker integration, Flow metrics services) stay listed as today
```

### States

Admitted

```text
A Feature with or without a manual place; repeated places and gaps
```

Work Items

Excluded

```text
Feature work of a Team that no longer exists (cascade)
```

LighthouseAppContext

### Models

None.

### Closure

```text
owner writes
```

Safety

Pass

DesignedNotBuilt

```text
the IL rule and its list, compared both ways
```

##### Evidence

None.

```text
owner writes
```

Inhabitation

Pass

DesignedNotBuilt

```text
both ports are registered in WorkItemsModule and built from services that exist
```

##### Evidence

None.

```text
owner writes
```

PublicReachability

Pass

DesignedNotBuilt

```text
reorder route -> FeatureRankingService -> IManualFeatureOrder; refresh event -> DemoBlockedHistoryBackfillHandler -> IBackdatedBlockedSpells
```

##### Evidence

None.

```text
owner writes
```

Liveness

Pass

DesignedNotBuilt

```text
not applicable: no waiting, scheduling or new retry step; the database retry strategy is moved as it is
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Postgres repeats the whole transaction, so the sequence question runs twice
```

```text
one final order and one answer
```

```text
the question is asked again
```

```text
an answer kept from the abandoned attempt
```

```text
the question must be a pure function of the places it is handed
```

crafter S1

#### Y2

Stressor

```text
A write fails in the middle of a reorder
```

```text
the order before the move
```

```text
the request fails
```

```text
a half-written order
```

```text
none, the transaction rolls back
```

crafter S1

#### Y3

Stressor

```text
A Team is deleted while its Feature work is loaded in the same context
```

```text
no Feature work left
```

```text
EF deletes the loaded rows itself
```

```text
a foreign-key error
```

```text
none, EF and the database both cascade
```

crafter S2

#### Y4

Stressor

```text
Data that came with an object is now asked for
```

```text
the same number of reads
```

```text
a parameter handed down
```

```text
a read inside a loop
```

```text
the oracle bans the connection reader in the inner types; reviewers count calls
```

reviewer S4

#### Y5

Bypass

```text
A test sets the connection by reflection or through a production method
```

```text
the rule on tests
```

```text
such a call
```

```text
a setter call outside the helper
```

```text
only tests are affected, never the product
```

crafter S3

### Architectural tests

#### T1

```text
Only the owner writes its tables; the list of other writers, CrossContextWriters in WritesIntoAnotherContextsTable.cs, loses two Feature lines in S1 and three lines in S2
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IManualFeatureOrder\.cs

Create

```text
The port; no Work Items contract writes Features by order, and IFeatureRepository would hand set-up whole Features to save
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/ManualFeatureOrder\.cs

Create

```text
The adapter; owns transaction, retry and the writes; no existing Work Items store touches Feature places
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Registers the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankingService\.cs

Extend

```text
Asks the port; keeps the placement rule and the event
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankSeeder\.cs

Extend

```text
Asks the port; keeps the sequence rule
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
The two Organisation set-up -> Feature lines leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

```text
The 13 lines leave, with the test that has no entry left to run on
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Lists the new port as published in place
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs

Extend

```text
Lists the new port as published
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Lists the new port and its implementation as Work Items types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/FeatureRankSeederTest\.cs

Extend

```text
Builds the seeder on the port, on SQLite without a host; assertion unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
FeatureRankSeederTest leaves the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesTheManualFeatureOrderArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkItemsWritesTheManualFeatureOrderArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the IL write rule over the compiled backend, and on ServicePortHarness (SQLite, set-up and Work Items registered, no host) move Features through IFeatureRankingService and seed through IFeatureRankSeeder
```

```text
Organisation set-up writes no Feature row. A move updates only the places that change; a write refused halfway (for example by a SQLite trigger) leaves all places as they were; a place chosen while the seeder works (an IFeatureOrdering stand-in writes it from a second context) is kept. Each type that opens a transaction on the database context also takes its retry strategy
```

```text
RED today: the write rule names FeatureRankingService -> Feature and FeatureRankSeeder -> Feature. The other rows are green today and must each fail on a deliberate break: no changed-only check, no transaction, no still-empty check, no strategy
```

##### Promises

P1

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
IManualFeatureOrder in Modules/WorkItems/Contracts, ManualFeatureOrder in Modules/WorkItems/Adapters/Persistence on LighthouseAppContext, scoped in WorkItemsModule.AddWorkItems. Two members. Task<TOutcome> Rearrange<TOutcome>(Func<IReadOnlyList<FeatureOrderKey>, (TOutcome Outcome, IReadOnlyList<int> Sequence)> arrange, CancellationToken cancellationToken): inside execution strategy and transaction it reads the order keys untracked and calls arrange. An empty sequence writes nothing; otherwise it writes one set-based UPDATE per place that differs and commits. It returns the Outcome of the attempt that finished. TOutcome is generic so that Contracts name no set-up type. Task FillEmptyPlaces(Func<IReadOnlyList<FeatureOrderKey>, IReadOnlyList<int>> placing): reads the keys, asks for the ids to place, re-reads those still empty, appends after the highest place and saves once, as today.
```

```text
The rules stay with Organisation set-up, the owner of the ordering policy. FeatureRankingService passes a static function of the order keys and the request: an unknown Feature gives (FeatureNotFound, []), an unknown target gives (TargetNotFound, []), a move gives (Placed, the whole new sequence). It changes nothing outside itself, so a retry may call it again; the answer travels only as Rearrange's return value, never through a captured variable. PlaceAsync returns that FeatureMovePlacement and publishes FeatureRankChanged only when it is Placed, after the commit. A refusal writes nothing and publishes nothing. FeatureRankSeeder keeps the tracker-sequence choice and its stop when nothing is unplaced. The public interfaces of both do not change.
```

```text
OrganisationSetupModuleBoundariesArchUnitTest: all 13 lines of EdgesOfTheApplicationBelowItOrIntoDownstreamContexts leave. EveryListedEntry then yields nothing, and a test over an empty source runs nothing, so AnEntryDeletedFromAListedRule and its source go too; the shared ModuleRulesCatchANewOffenderArchUnitTest still proves the rule names an unlisted edge, and AnEntryWithNoCompiledEdge stays.
```

```text
Reads and writes per call, before and after: a move 1 read and one UPDATE per moved place; a seed 3 reads and 1 save (1 read when nothing is unplaced). FeatureRankSeederTest moves from the web host to ServicePortHarness and leaves HostUsersStillToMove.
```

##### Constraints

None.

##### Reuse

IManualFeatureOrder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IManualFeatureOrder\.cs\:1

CreateNew

```text
The port; no Work Items contract writes Features by order, and IFeatureRepository would hand set-up whole Features to save
```

ManualFeatureOrder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/ManualFeatureOrder\.cs\:1

CreateNew

```text
The adapter; owns transaction, retry and the writes; no existing Work Items store touches Feature places
```

WorkItemsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Registers the port
```

FeatureRankingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankingService\.cs\:1

Extend

```text
Asks the port; keeps the placement rule and the event
```

FeatureRankSeeder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankSeeder\.cs\:1

Extend

```text
Asks the port; keeps the sequence rule
```

WritesIntoAnotherContextsTable

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Extend

```text
The two Organisation set-up -> Feature lines leave
```

OrganisationSetupModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
The 13 lines leave, with the test that has no entry left to run on
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Extend

```text
Lists the new port as published in place
```

WorkItemsPublishesItsContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs\:1

Extend

```text
Lists the new port as published
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Lists the new port and its implementation as Work Items types
```

FeatureRankSeederTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/FeatureRankSeederTest\.cs\:1

Extend

```text
Builds the seeder on the port, on SQLite without a host; assertion unchanged
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Extend

```text
FeatureRankSeederTest leaves the list
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IManualFeatureOrder\.cs\:1

Changed

```text
The port; no Work Items contract writes Features by order, and IFeatureRepository would hand set-up whole Features to save
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/ManualFeatureOrder\.cs\:1

Changed

```text
The adapter; owns transaction, retry and the writes; no existing Work Items store touches Feature places
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Changed

```text
Registers the port
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankingService\.cs\:1

Changed

```text
Asks the port; keeps the placement rule and the event
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/FeatureRankSeeder\.cs\:1

Changed

```text
Asks the port; keeps the sequence rule
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Changed

```text
The two Organisation set-up -> Feature lines leave
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
The 13 lines leave, with the test that has no entry left to run on
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Changed

```text
Lists the new port as published in place
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs\:1

Changed

```text
Lists the new port as published
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Changed

```text
Lists the new port and its implementation as Work Items types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/FeatureRankSeederTest\.cs\:1

Changed

```text
Builds the seeder on the port, on SQLite without a host; assertion unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Changed

```text
FeatureRankSeederTest leaves the list
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: FeatureRankingService.cs, FeatureRankSeeder.cs and WorkItemsModule.cs hold one type each, so nothing moves; the port and its adapter are new files; the rule and catalogue test files change by lines only, and FeatureRankSeederTest.cs holds one type.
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
Set-up's Application reaches no database type; its list is empty
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBackdatedBlockedSpells\.cs

Create

```text
The port; the blocked events record a spell from now only, so no existing contract can backdate one
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs

Create

```text
The service; the capture handlers stamp the current time and run on events, so they cannot hold it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Registers the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

```text
Asks the port instead of writing the two tables
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

```text
Loses its own Remove; the cascade deletes the Feature work
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
The two demo handler lines and the TeamRepository line leave
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Lists the new port as published in place
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs

Extend

```text
Lists the new port as published
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Lists the new port and its implementation as Work Items types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs

Extend

```text
Hands the handler the real service; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~WorkItemsWritesBlockedSpellsAndFeatureWorkArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the IL write rule over the compiled backend, and on ServicePortHarness (SQLite) delete a Team that has Feature work through TeamRepository, in a scope that has not loaded that work
```

```text
Flow metrics writes no blocked spell (WorkItemBlockedTransition, FeatureBlockedTransition) and TeamRepository writes no FeatureWork. After the delete the Team and its Feature work are gone, and another Team's Feature work on the same Feature stays
```

```text
RED today: the write rule names DemoBlockedHistoryBackfillHandler for both tables and TeamRepository -> FeatureWork. The delete row is green today and fails if the cascade is dropped
```

##### Promises

P2

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
IBackdatedBlockedSpells in Modules/WorkItems/Contracts, BackdatedBlockedSpells in Modules/WorkItems/Application on the two existing blocked-transition repository ports, scoped in WorkItemsModule.AddWorkItems. RecordForTeam(IReadOnlyList<(int WorkItemId, DateTime EnteredAt)>) and RecordForPortfolio(int portfolioId, IReadOnlyList<(int FeatureId, DateTime EnteredAt)>): for each pair move the open spell's start, or add an open spell, then save once, as today.
```

```text
The demo handler keeps the demo gate, the spread of dates, the snapshots and the order: Feature spells before the already-backfilled check, Team spells after it and before the snapshots. Reads stay one open-spell lookup per blocked demo item and one save per table.
```

```text
TeamRepository.Remove(int) is deleted; RepositoryBase.Remove finds and removes the Team, and the cascade removes its Feature work. The only visible difference is an Information log line that becomes the base's Debug line. No reaction to UnitDeleted is added.
```

##### Constraints

None.

##### Reuse

IBackdatedBlockedSpells

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBackdatedBlockedSpells\.cs\:1

CreateNew

```text
The port; the blocked events record a spell from now only, so no existing contract can backdate one
```

BackdatedBlockedSpells

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs\:1

CreateNew

```text
The service; the capture handlers stamp the current time and run on events, so they cannot hold it
```

WorkItemsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Extend

```text
Registers the port
```

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Extend

```text
Asks the port instead of writing the two tables
```

TeamRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Extend

```text
Loses its own Remove; the cascade deletes the Feature work
```

WritesIntoAnotherContextsTable

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Extend

```text
The two demo handler lines and the TeamRepository line leave
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Extend

```text
Lists the new port as published in place
```

WorkItemsPublishesItsContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs\:1

Extend

```text
Lists the new port as published
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Lists the new port and its implementation as Work Items types
```

DemoBlockedHistoryBackfillHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:1

Extend

```text
Hands the handler the real service; assertions unchanged
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBackdatedBlockedSpells\.cs\:1

Changed

```text
The port; the blocked events record a spell from now only, so no existing contract can backdate one
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs\:1

Changed

```text
The service; the capture handlers stamp the current time and run on events, so they cannot hold it
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:1

Changed

```text
Registers the port
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:1

Changed

```text
Asks the port instead of writing the two tables
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:1

Changed

```text
Loses its own Remove; the cascade deletes the Feature work
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:1

Changed

```text
The two demo handler lines and the TeamRepository line leave
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Changed

```text
Lists the new port as published in place
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs\:1

Changed

```text
Lists the new port as published
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Changed

```text
Lists the new port and its implementation as Work Items types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs\:1

Changed

```text
Hands the handler the real service; assertions unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Per file: DemoBlockedHistoryBackfillHandler.cs, TeamRepository.cs, WorkItemsModule.cs and DemoBlockedHistoryBackfillHandlerTests.cs hold one type each, so nothing moves; the port and its service are new files; the catalogue test files change by lines only.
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

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs

Create

```text
The one helper; no test helper sets a unit's connection today
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesNonLinearFlowReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesPortfolioReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedStalenessThresholdValidationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CategoryListsHoldRawStatesSettingsIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/NamedDependencyLinkAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimePortfolioReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionOverAMappingIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionSettingsIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionValidityIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricSnapshotCascadeDeleteIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricsHistoryReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourcesAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice04ForecastPublishingSpecifications\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FeatureMoveAuthOffIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyPortfolioReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamSettingsIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterThroughputChartIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeCumulativeScopeIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimePortfolioIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeTrendInfoApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/PercentilesOverTimeAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/ReconstructOverTimeHistoryAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioConcurrencyTokenIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioStalenessThresholdSettingsIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioTimeInStateReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ProjectsControllerAuthorizationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementPortGivens\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/SleRiskAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/StaleWorkItemsAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamConcurrencyTokenIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamStalenessThresholdSettingsIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamThroughputHistoryValidationIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamsControllerAuthorizationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TimeInStateReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesPortfolioReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesReadApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/CreateReportWithEqualNowScenarios\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/EqualLengthReportsScenarios\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/AdminOnAllAtThePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/SystemWideAccessScenario\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/UnitSystemWideRulesAtThePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleFillInAtTheServicePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/SystemWideRulesWireContractTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersNoLimitsWireContractTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportNotesWireContractTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputsCompareAndSetOnPostgresTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/TeamSizingUsageEventsTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/LighthouseAppContextConcurrencyTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereAPortfoliosWorkItemHangsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereATeamsWorkItemHangsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowBoardPickerTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DomainEvents\/DomainEventDispatcherGoldTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryMetricSnapshotRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/SizingLogRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTeamStateReadsTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/AzureDevOpsOrganisation\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JiraConnectorTestSetup\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JwtBearerAuth\/JwtBearerTestHost\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/McpInboundAuth\/McpInboundAuthTestHost\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled test assembly for calls of the setter WorkTrackingSystemConnection of a Team, a Portfolio or their base class; nested types, lambdas and async methods count for the type that wrote them
```

```text
Only the helper UnitOnAConnection calls it, and it does call it. A made-up offender in a fixture namespace is named
```

```text
RED today: about 240 test types are named and no helper is found. It fails again when one test sets the connection directly
```

##### Promises

P3

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
The helper is one C# extension block, UnitOnAConnection, with a settable property StoredOn on WorkTrackingSystemOptionsOwner: new Team { StoredOn = connection }. It sets the navigation and nothing else. Its file is TestHelpers/UnitOnAConnection.cs and its namespace Lighthouse.Backend.Tests, so every test namespace below sees it without a using line. There is no save hook in this slice: EF still stores the connection through the navigation.
```

```text
The rename rule: in the listed files, where the owner is a Team or Portfolio, 'WorkTrackingSystemConnection =' becomes 'StoredOn =' (initializer and assignment). It leaves reads, comparisons, WorkTrackingSystemConnectionId, and the same-named member of options, additional fields and write-back mappings. The compiler refuses a rename on those, the oracle names a missed one, and the full filtered test run shows the same counts. No assertion changes. The rename is mechanical, so touched host tests do not move down here.
```

##### Constraints

None.

##### Reuse

UnitOnAConnection

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:1

CreateNew

```text
The one helper; no test helper sets a unit's connection today
```

DataRetrievalSchemaDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastControllerCalendarDayAnchorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

OwnerSettingRefusalsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AgeInStatePercentilesNonLinearFlowReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesNonLinearFlowReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AgeInStatePercentilesPortfolioReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesPortfolioReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AgeInStatePercentilesReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ArchivedDeliveryWriteRefusalIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BehaviourSettingsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlackoutForecastShiftTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedItemsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedStalenessThresholdValidationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedStalenessThresholdValidationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioBlockedHistoryAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CategoryListsHoldRawStatesSettingsIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CategoryListsHoldRawStatesSettingsIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ConnectionDefaultsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedDependencyLinkAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/NamedDependencyLinkAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ConnectionFieldChangeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CumulativeStateTimePortfolioReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimePortfolioReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CumulativeStateTimeReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeDefinitionOverAMappingIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionOverAMappingIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeDefinitionSettingsIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionSettingsIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeDefinitionValidityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionValidityIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveriesControllerIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryArchiveClosurePinIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryFeatureSelectionScopeIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryMetricSnapshotCascadeDeleteIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricSnapshotCascadeDeleteIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryMetricsHistoryReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricsHistoryReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliverySourcesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourcesAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Slice04ForecastPublishingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice04ForecastPublishingSpecifications\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DependenciesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Slice00OneForecastPerBatchScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FastWithManyFeaturesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FasterUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureMoveAuthOffIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FeatureMoveAuthOffIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FlowEfficiencyPortfolioReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyPortfolioReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FlowEfficiencyReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastFilterTeamSettingsIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamSettingsIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastFilterThroughputChartIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterThroughputChartIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastedStartDateAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

InstanceDayForecastWindowIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ManualSortingAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedCycleTimeCumulativeScopeIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeCumulativeScopeIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedCycleTimePortfolioIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimePortfolioIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedCycleTimeReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedCycleTimeTrendInfoApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeTrendInfoApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesSettingsApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PercentilesOverTimeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/PercentilesOverTimeAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ReconstructOverTimeHistoryAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/ReconstructOverTimeHistoryAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioConcurrencyTokenIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioConcurrencyTokenIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioOwningTeamSaveIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioStalenessThresholdSettingsIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioStalenessThresholdSettingsIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioTimeInStateReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioTimeInStateReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ProjectsControllerAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ProjectsControllerAuthorizationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

QuietWriteBackAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RbacExceptionEndpointsAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RecurringBlackoutRulesChartOverlayIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RecurringBlackoutRulesDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RecurringBlackoutRulesTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RefinementAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RefinementPortGivens

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementPortGivens\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ReportsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ReportsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RunChartPayloadContractIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowTeamSyncAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SleRiskAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/SleRiskAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Slice01SleRiskReadTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

StaleWorkItemsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/StaleWorkItemsAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TaskManagerHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamConcurrencyTokenIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamConcurrencyTokenIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamFeatureSizeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamStalenessThresholdSettingsIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamStalenessThresholdSettingsIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamThroughputHistoryValidationIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamThroughputHistoryValidationIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamsControllerAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamsControllerAuthorizationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TimeInStateReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TimeInStateReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemAgePercentilesPortfolioReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesPortfolioReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemAgePercentilesReadApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesReadApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemEstimateApiIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

S16\_ValidateEndpointAccessTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CreateReportWithEqualNowScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/CreateReportWithEqualNowScenarios\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

EqualLengthReportsScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/EqualLengthReportsScenarios\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeOutliersAtTheEdgeOfTheirLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeOutliersFollowTheProcessBehaviourChartTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeOutliersWithoutProcessLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

NamedCycleTimePopulationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

OwnersThroughTheUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AdminOnAllAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/AdminOnAllAtThePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SystemWideAccessScenario

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/SystemWideAccessScenario\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

UnitSystemWideRulesAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/UnitSystemWideRulesAtThePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WithinSleDailyRecordAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WithinSleFillInAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleFillInAtTheServicePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WithinSleInfoAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WithinSleInfoVerdictsAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WithinSleTrendFlatAtTheServicePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureSourceCapabilityArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SystemWideRulesWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/SystemWideRulesWireContractTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeOutliersNoLimitsWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersNoLimitsWireContractTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CycleTimeOutliersWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ReportNotesWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportNotesWireContractTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DemoDataFactoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DemoDataReferenceIdUniquenessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedDurationMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedRuleSetMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedStalenessThresholdMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CategoryListNormalisationSeederIsolationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CategoryListNormalisationSeederOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ConnectionDefaultsUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryMetricSnapshotDayKeyMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureListParityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastInputsCompareAndSetOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputsCompareAndSetOnPostgresTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesColumnConversionTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RepositoryConditionLookupOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamSizingUsageEventsTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/TeamSizingUsageEventsTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LighthouseAppContextConcurrencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/LighthouseAppContextConcurrencyTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

EffectiveSettingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

EstimationBundleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesBridgeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesOnTheRecordAndOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ParentSourcesOwnerWriteThroughTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WhereAPortfoliosWorkItemHangsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereAPortfoliosWorkItemHangsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WhereATeamsWorkItemHangsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereATeamsWorkItemHangsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

EmergencyAdminsCloseBootstrapTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedCountSnapshotRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PercentilesOverTimeRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastRowsAreNotLoadedUnlessAskedRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ItemForecastStoreMaterialisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastFilterFeatureForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastFilterRuleServiceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ConnectionSaveServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

OwnersWhoseFetchMovedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliverySourceResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AzureDevOpsDependencyRelationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AzureDevOpsNamedRelationEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AzureDevOpsWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AzureDevOpsWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ConnectorsWithoutDependenciesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CsvCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CsvDemoJourneyWithStateMappingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

CsvWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraDependencyDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraIncrementalSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraOriginalNamesLiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraParentLinkDirectionDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraParentLinkDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraScopedTokenIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearDependencyDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearDependencyRelationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearFetchRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearWorkTrackingConnectorHistoryParsingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

LinearWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowBoardPickerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowBoardPickerTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowRecordClassTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowTeamSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowTransitionHistoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ServiceNowWorkTrackingConnectorIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

IncrementalSourceCapabilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TrackedWorkItemCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

BlockedItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DefaultSizedWorkReadsThePortfolioOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DemoDataStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DependencyVerdictIdentityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamDataServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceCsvStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceFeatureTransitionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceTransitionFallbackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemServiceTransitionSyncIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FetchFingerprintPinnedDigestTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraReadingVersionFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DomainEventDispatcherGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DomainEvents\/DomainEventDispatcherGoldTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RefreshLogKeepsTheSyncModeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

Slice01SkippedEntityLogTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamUpdaterLogsTheTrackedItemCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamDataRefreshedGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemDomainEventsGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeletionTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryMetricSnapshotRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryMetricSnapshotRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

DeliveryReadTracksNoForecastRowsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureBlockedTransitionRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureGraphReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeatureRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

FeaturesWithReferenceIdsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastConfirmationRepositoryRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

ForecastGatherReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

RepositoryBaseTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

SizingLogRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/SizingLogRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TeamRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemBlockedTransitionRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemRepositoryTeamStateReadsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTeamStateReadsTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

WorkItemStateTransitionRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

AzureDevOpsOrganisation

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/AzureDevOpsOrganisation\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JiraConnectorTestSetup

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JiraConnectorTestSetup\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

JwtBearerTestHost

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JwtBearerAuth\/JwtBearerTestHost\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

McpInboundAuthTestHost

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/McpInboundAuth\/McpInboundAuthTestHost\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

TrackerPayloadSources

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs\:1

Extend

```text
Puts its unit on the connection through the helper; assertions unchanged
```

##### Impact

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:1

Changed

```text
The one helper; no test helper sets a unit's connection today
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesNonLinearFlowReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesPortfolioReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/AgeInStatePercentilesReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedItemsAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/BlockedStalenessThresholdValidationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CategoryListsHoldRawStatesSettingsIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/NamedDependencyLinkAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimePortfolioReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CumulativeStateTimeReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionOverAMappingIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionSettingsIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/CycleTimeDefinitionValidityIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricSnapshotCascadeDeleteIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryMetricsHistoryReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourcesAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice04ForecastPublishingSpecifications\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FeatureMoveAuthOffIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyPortfolioReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FlowEfficiencyReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamSettingsIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterThroughputChartIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/InstanceDayForecastWindowIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeCumulativeScopeIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimePortfolioIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/NamedCycleTimeTrendInfoApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/PercentilesOverTimeAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PercentilesOverTime\/ReconstructOverTimeHistoryAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioConcurrencyTokenIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioStalenessThresholdSettingsIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioTimeInStateReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ProjectsControllerAuthorizationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementPortGivens\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RunChartPayloadContractIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/SleRiskAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Staleness\/StaleWorkItemsAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamConcurrencyTokenIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamFeatureSize\/TeamFeatureSizeAcceptanceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamStalenessThresholdSettingsIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamThroughputHistoryValidationIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamsControllerAuthorizationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TimeInStateReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesPortfolioReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemAgePercentilesReadApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WorkItemEstimateApiIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/CreateReportWithEqualNowScenarios\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/EqualLengthReportsScenarios\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersAtTheEdgeOfTheirLimitsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/NamedCycleTime\/NamedCycleTimePopulationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OwnersThroughTheUnitTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/AdminOnAllAtThePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/SystemWideAccessScenario\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/UnitSystemWideRulesAtThePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleDailyRecordAtTheServicePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleFillInAtTheServicePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoAtTheServicePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleInfoVerdictsAtTheServicePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WithinSle\/WithinSleTrendFlatAtTheServicePortTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/SystemWideRulesWireContractTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersNoLimitsWireContractTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/ReportNotesWireContractTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputsCompareAndSetOnPostgresTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/TeamSizingUsageEventsTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/LighthouseAppContextConcurrencyTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereAPortfoliosWorkItemHangsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WhereATeamsWorkItemHangsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterFeatureForecastIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowBoardPickerTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/TrackedWorkItemCountTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DomainEvents\/DomainEventDispatcherGoldTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryMetricSnapshotRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/SizingLogRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemBlockedTransitionRepositoryTests\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTeamStateReadsTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/WorkItemStateTransitionRepositoryTest\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/AzureDevOpsOrganisation\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JiraConnectorTestSetup\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/JwtBearerAuth\/JwtBearerTestHost\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/McpInboundAuth\/McpInboundAuthTestHost\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs\:1

Changed

```text
Puts its unit on the connection through the helper; assertions unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No production file is touched, and each listed test file changes only one member name, so no file moves or splits; a split would hide the rename in the diff.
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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBlockedItemService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BlockedItemService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleHealing\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceSyncService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryForecastPublishingService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Extend

```text
Takes the connection as a parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleMatcher\.cs

Extend

```text
Takes the connection as a parameter; StageMatches moves out first
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceResolver\.cs

Extend

```text
Takes the connection as a parameter; PortfolioSourcePreview moves out first
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
Looks the connection up by the id on the Portfolio and hands it down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Entry point, hands the connection down; the CSV check compares ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
Entry point, hands the connection down
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageMatches\.cs

Create

```text
The record moved out of StageRuleMatcher.cs, unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/PortfolioSourcePreview\.cs

Create

```text
The record moved out of IDeliverySourceResolver.cs, unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryRuleServiceApiPreservationTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

```text
Hands the connection in; results asserted as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~InnerCodeTakesTheConnectionAsAParameterArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled backend for types in a module's Application or Domain, or in API.Helpers, that read the connection of a Team or Portfolio, and check the inner readers for use of IConnectionReader
```

```text
The readers are exactly FetchFingerprint, WorkItemService, RefinementViewQuery and DeliveryForecastPublishingHandler: the first two are not part of this slice, the last two are entry points that load the unit and hand its connection down. The list is compared both ways and a made-up offender is named. WriteBackTriggerService, ForecastFilterRuleService, BlockedItemService, StageRuleHealing, StageRuleMatcher, DeliveryRuleService, DeliverySourceResolver, DeliverySourceSyncService and DeliveryForecastPublishingService use no IConnectionReader, so none can read the connection once per row
```

```text
RED today: the rule names WriteBackTriggerService, ForecastFilterRuleService, BlockedItemService, StageRuleHealing, DeliveryRuleService, DeliverySourceResolver, DeliveryForecastPublishingService and OwnerSettingRefusals, and reports the two entry points as not yet reading it
```

##### Promises

P4

P5

#### Prefactoring

```text
L3, pure move in its own commit before the parameter change. split-now: Modules/Refinement/Application/StageRuleMatcher.cs, the record StageMatches moves to StageMatches.cs. split-now: Modules/Promises/Application/IDeliverySourceResolver.cs, the record PortfolioSourcePreview moves to PortfolioSourcePreview.cs. not-applicable: every other production target holds one top-level type. not-applicable: the test targets, which change call arguments only. Makes easier: changing both signatures in files that hold one type.
```

```text
Namespaces and all results unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/StageRuleMatcherTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~StageRuleMatcherTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~DeliverySourceResolverTest
```

#### Records

##### Decisions

```text
Parameters, each a WorkTrackingSystemConnection handed in beside the unit, or instead of it where only fields are needed. IWriteBackTriggerService: all three Resolve members gain it. IForecastFilterRuleService: GetSchema(connection), ValidateRuleSet(ruleSet, connection), GetStoredRuleSetJsonForEditing(team, connection or null). IBlockedItemService: GetEffectiveRuleSetJson(owner, connection or null), ValidateRuleSet(ruleSet, owner, connection). IDeliveryRuleService: GetRuleSchema(connection), RecomputeRuleBasedDeliveries(portfolio, connection, deliveries). IDeliverySourceResolver: ResolveForPortfolio gains it, OffersSource(connection, sourceKey). IDeliverySourceSyncService and IDeliveryForecastPublishingService: gain it. StageRuleHealing and StageRuleMatcher.MatchFor(team, connection or null, items). RuleSetValidation and OwnerSettingRefusals.RefusalOf: gain it. A null connection means what an unloaded one means today.
```

```text
The entry points hand it down from the unit they loaded: the Team, Teams, Portfolio, Portfolios, Deliveries, Delivery rules and Delivery sources controllers, TeamUpdater, PortfolioUpdater, ForecastUpdater, DeliveryForecastPublishingHandler and RefinementViewQuery. Connection health already takes the connection as a parameter, so nothing changes there.
```

```text
Two become id-only. The one-CSV-Team check compares each Team's WorkTrackingSystemConnectionId with the set of CSV connection ids, read once. The forecast's write-back lookup asks IConnectionReader.Find with the Portfolio's WorkTrackingSystemConnectionId and hands the portfolio and that connection to the write-back, so the throwaway Portfolio copy goes.
```

```text
Calls per round, before and after: forecast round 1 Find per Portfolio, and 1; CSV check 1 All and 1 AllTeams, and the same; saving a unit, the same as today; write-back, delivery publishing and delivery sync 0 connection reads, and 0. Counted by: a Find-once row in ForecastUpdaterTest, an All-once and AllTeams-once check on the CSV row of TeamsControllerTest, the oracle's ban on IConnectionReader, and the unchanged FastWithManyFeatures classes, which the crafter runs once.
```

```text
Test edits are the extra argument in the call or mock set-up, plus the id in the arrange of ForecastUpdaterTest and TeamsControllerTest. DeliveryRuleServiceApiPreservationTest pins two of the changed signatures, so its expected parameter types change. The touched host classes change one call argument only and stay. Nothing here needs feature C's answer: the parameter is useful with the navigation kept.
```

##### Constraints

None.

##### Reuse

IWriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

IForecastFilterRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

ForecastFilterRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

IBlockedItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBlockedItemService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

BlockedItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BlockedItemService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

StageRuleHealing

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleHealing\.cs\:1

Extend

```text
Takes the connection as a parameter
```

RuleSetValidation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs\:1

Extend

```text
Takes the connection as a parameter
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:1

Extend

```text
Takes the connection as a parameter
```

IDeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

DeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

DeliverySourceResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:1

Extend

```text
Takes the connection as a parameter
```

IDeliverySourceSyncService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceSyncService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

DeliverySourceSyncService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

IDeliveryForecastPublishingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryForecastPublishingService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

DeliveryForecastPublishingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:1

Extend

```text
Takes the connection as a parameter
```

StageRuleMatcher

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleMatcher\.cs\:1

Extend

```text
Takes the connection as a parameter; StageMatches moves out first
```

IDeliverySourceResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceResolver\.cs\:1

Extend

```text
Takes the connection as a parameter; PortfolioSourcePreview moves out first
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
Looks the connection up by the id on the Portfolio and hands it down
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Entry point, hands the connection down; the CSV check compares ids
```

DeliveryForecastPublishingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Extend

```text
Entry point, hands the connection down
```

RefinementViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:1

Extend

```text
Entry point, hands the connection down
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Entry point, hands the connection down
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:1

Extend

```text
Entry point, hands the connection down
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Extend

```text
Entry point, hands the connection down
```

StageMatches

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageMatches\.cs\:1

CreateNew

```text
The record moved out of StageRuleMatcher.cs, unchanged
```

PortfolioSourcePreview

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/PortfolioSourcePreview\.cs\:1

CreateNew

```text
The record moved out of IDeliverySourceResolver.cs, unchanged
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

OwnerSettingRefusalsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

RuleSetValidationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

Slice01WriteBackCollectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

Slice01SleRiskReadTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveryRuleServiceApiPreservationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryRuleServiceApiPreservationTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

ForecastFilterRuleServiceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliverySourceResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliverySourceSyncServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

DeliveryForecastPublishingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

BlockedItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

TeamUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Extend

```text
Hands the connection in; results asserted as before
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastFilterRuleService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IBlockedItemService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BlockedItemService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleHealing\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceSyncService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryForecastPublishingService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:1

Changed

```text
Takes the connection as a parameter
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageRuleMatcher\.cs\:1

Changed

```text
Takes the connection as a parameter; StageMatches moves out first
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliverySourceResolver\.cs\:1

Changed

```text
Takes the connection as a parameter; PortfolioSourcePreview moves out first
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Changed

```text
Looks the connection up by the id on the Portfolio and hands it down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Changed

```text
Entry point, hands the connection down; the CSV check compares ids
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Changed

```text
Entry point, hands the connection down
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/StageMatches\.cs\:1

Changed

```text
The record moved out of StageRuleMatcher.cs, unchanged
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/PortfolioSourcePreview\.cs\:1

Changed

```text
The record moved out of IDeliverySourceResolver.cs, unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RuleSetValidationTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SleRisk\/Slice01SleRiskReadSpecifications\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryRuleServiceApiPreservationTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceIntegrationTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/BlockedItemServiceTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:1

Changed

```text
Hands the connection in; results asserted as before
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

None.

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
GetFeatureWorkItems reads each Team of the items once through its unit reader and takes the estimate from that Team
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureChildItemsShowTheInheritedEstimateTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On ServicePortHarness (SQLite, no host), call FeaturesController.GetFeatureWorkItems with the real work item repository and unit reader, for a Feature whose items belong to a Team that inherits its estimation field and unit from the connection, a Team with its own field and a Team with none; then again with several items of the inheriting Team, counting the statements that read the connection table
```

```text
The inheriting Team's item carries the value and unit written out in the test, as its own metrics show; an item of the Team with its own field carries that Team's; an item of the Team with none carries no estimate. Six items of one Team cause as many connection reads as one item
```

```text
RED today: the inheriting Team's item has no estimate (expected the written-out value and unit, but was null). The own-field and no-field rows are green today; the first fails if the connection's default wins over the Team's own choice, the second if an estimate is invented. The read count fails when the Team is found inside the loop over items
```

##### Promises

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
In GetFeatureWorkItems, find each distinct Team of the items that have one, once, with IUnitReader.FindTeam, and hand that Team to WorkItemEstimateDto.For for its items; a Team that is not found, or an item without a Team, gives no estimate. The Team's own metrics read the Team and the estimate the same way, so both show the same. The blocked flag keeps using the item's own Team. No constructor change.
```

```text
Not chosen: including the connection in WorkItemRepository.ItemsWithParent. Its other caller, the refresh of remaining work, runs it once per Feature and would carry the connection's columns on every row for nothing, and the include goes when the navigation to the connection goes. Reading once per Team stays right then: the same place hands the Team's connection beside it.
```

```text
Reads per request, before and after: 0, then one FindTeam (4 database reads, as on the Team's own page) per distinct Team among the items, whatever the number of items. A Feature usually has few Teams. Teams are not filtered by whether they inherit, to keep one path.
```

##### Constraints

None.

##### Reuse

GetFeatureWorkItems

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:118

Extend

```text
The one place that answers the child items; it already holds the unit reader
```

FindTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:13

Reuse

```text
The read the Team's own metrics use for the same estimate; it loads the connection with the Team
```

##### Impact

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:118

Changed

```text
One read per Team of the items; the estimate also follows the connection's default
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
FeaturesController.cs holds one type, so nothing moves.
```

architectural_tests

```text
No dependency, boundary or ownership changes: the controller already asks the unit reader.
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
