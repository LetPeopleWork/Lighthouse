# Architecture brief: epic\-6455\-b\-units\-on\-any\-level

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, ports and adapters (CLAUDE.md, ARCHITECTURE.md). Owners and carriers: OrganisationStructure (OrganisationSetup domain aggregate) owns the level list, ids, order and count; LevelPosition (OrganisationSetup Contracts value object: leaf, place two, higher) is the one comparer of positions; LevelAllowance carries the licence answer into the aggregate; LevelAddOutcome and LevelWriteOutcome are the result types (no exceptions for domain outcomes); LevelIntroduced (OrganisationSetup Contracts) is the event; CompletionOutlook (Forecasting Contracts, published language, closed choice NothingLeft | Forecast rows | NoForecast reasons) owns the date rule; ItemProgress (Work Items domain, done and total) owns progress; ItemsWithoutParent is decided by Feature against the references held on the next level up. No new per-process state.
```

#### D2

```text
Cross-layer algebra. Domain: structure states are ordered level-id lists with the Teams first; operations AddLevelAbove(below, names), RemoveLevelAbove; observations: ids by position, version. Outlook states NothingLeft, Forecast, NoForecast; operations Blend, Combine (display only). Application: add answers Added, NeedsPremium, NotFound, NameMissing, ChangedMeanwhile; nothing is saved or published on a refusal. Adapter: POST levels maps them to 201, 403 level-needs-premium, 404, 400, 409; trackers (Jira, Azure DevOps) are read by the existing refresh; an unreadable tracker keeps today's refresh failure. Infrastructure: one compare-and-set save of the structure; the event is dispatched after the save; the clean-up handlers are idempotent deletes; a refresh of a unit off place 2 deletes the same rows, which heals a refresh that ran during the change.
```

#### D3

```text
Checkers: levels_b1.qnt (Quint) covers the two-admin version check, the Premium allowance, id assignment and the clean-up race; completion_outlook.qnt (Quint) covers the Blend algebra and what an item counts as. models/check_models.sh runs both by seeded simulation (quint run) and by bounded model checking on Apalache (quint verify, levels_b1 to 6 steps, completion_outlook to 1 step, which covers its whole bounded domain; --server-endpoint 127.0.0.1:8822 because Node resolves localhost to IPv6 while Apalache listens on IPv4). No violation was found, and each invariant's mutant is violated under both checks. The claims hold within those bounds, not beyond. Each law also gets a fast projection in the default suite: CompletionOutlookLawsTest (generated inputs with a fixed printed seed) and the S1 domain and service tests. Liveness does not apply: every operation is one bounded request, and healing is stated as a safety property after the unit's own refresh.
```

#### D4

```text
Rights on a third level (DL10): RbacGuardAttribute.RequirementAt maps every level above 1 to the upper-unit rights; C2 replaces it with rules per level and unit.
```

#### D5

```text
Reuse summary (design section 15): CREATE_NEW only for CompletionOutlook, LevelPosition, ItemProgress (and the B1 carriers LevelAllowance, LevelIntroduced, UsageDataLevelPlace); everything else is Reuse or Extend of the existing owner. Level words follow DL7: leaf unit and upper unit in every touched or new name.
```

#### D6

```text
Contract tests apply only to the levels wire, which a separately released client uses. The usage-data batch, the unit routes, the feature DTOs and the mapping wire are produced and consumed inside one deployable and change in the same commit, so their primary oracles cover them. The connection mapping's stored rows outlive the version and are covered by S5's migration of today's values into levels 1 and 2.
```

#### D7

```text
S3 needs no new level (design section 8: B3 can be built at any time after feature A). Its product dependency on S1 is the product owner's to change; the design adds nothing to S3 that S1 provides.
```

### Constraints

#### K1

```text
Level names: unit and item, singular and plural, non-blank (NameMissing); no length bound beyond today's rename rules.
```

#### K2

```text
Number of levels: no upper bound with Premium (the authority states none); at most two without Premium. The formal model bounds the list at four levels; that bound is the checker's, not the product's.
```

#### K3

```text
Level id: highest held id plus one; never the position; a held id is never given again.
```

#### K4

```text
Usage data: levelPlace is a closed enum of four values (Second, Third, Fourth, FifthOrHigher); never a name, id or count.
```

#### K5

```text
No safeguards while a structure is reconfigured (DD8); wrong numbers for a short time are accepted.
```

#### K6

```text
No new test starts a web host or container; oracles drive the application-service ports on the in-process SQLite harness, plus Vitest and one E2E on demo data for S2.
```

#### K7

```text
Default size only on place 2; no forecast for an open item on place 3 or higher without children (DD9).
```

### Reuse

None.

### Impact

None.

### Agreement

POST api\/latest\/levels optional body

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:19

Producer

Migrated

```text
Bodiless POST stays the add-back; the body selects AddLevelAbove
```

POST api\/latest\/levels optional body

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:31

Consumer

Migrated

```text
addLevelAbove(below, names) sends the body
```

POST api\/latest\/levels optional body

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs\:1

Consumer

UnchangedCompatible

```text
Stands for the separately released client; it sends no body and keeps today's answers
```

LevelIntroduced domain event

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:10

Producer

Migrated

```text
Publishes after a saved add only
```

LevelIntroduced domain event

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs\:1

Consumer

Migrated

```text
Deletes FeatureWork off place 2; idempotent
```

LevelIntroduced domain event

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/LevelIntroducedUpperItemForecastCleanupHandler\.cs\:1

Consumer

Migrated

```text
Deletes forecast rows off place 2; idempotent
```

Usage\-data batch levelPlace

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:1

Producer

Migrated

```text
Sends levelPlace on LevelAdded and LevelRemoved
```

Usage\-data batch levelPlace

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs\:10

Consumer

Migrated

```text
Optional field; a batch holding LevelAdded or LevelRemoved without it does not fit UsageDataEventShapes, so the whole batch answers 400 and is not counted
```

Unit routes \/levels\/\{level\}\/units for any level

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs\:19

Producer

Migrated

```text
Answers every held upper level
```

Unit routes \/levels\/\{level\}\/units for any level

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:94

Consumer

Migrated

```text
Asks any level number
```

Feature DTO progress and outlook reason

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:13

Producer

Migrated

```text
Additive fields; per-Team dictionaries kept, so CLI and MCP clients stay compatible
```

Feature DTO progress and outlook reason

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx\:31

Consumer

Migrated

```text
Reads the progress pair and reason
```

Usage\-data batch levelPlace

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UsageDataController\.cs\:29

Consumer

Migrated

```text
AsTakenIn carries levelPlace into UsageDataEventReported; batch rule unchanged
```

PostHog message levelPlace property

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/PostHogUsageDataPublisher\.cs\:21

Producer

Migrated

```text
Sends levelPlace on LevelAdded and LevelRemoved; collector accepts any property, so nothing else changes
```

### Not applicable

None.

### Boundaries

```text
ILevelAdministration, IUnitLifecycle, the unit refresh port, the unit and item read services, the Delivery read, ConnectionMappingAdministrationService; HTTP controllers and the React pages adapt to them
```

#### Driven ports

```text
IOrganisationStructureStore
```

```text
ILicenseService
```

```text
IFeatureWorkReader
```

```text
IItemForecastReader
```

```text
tracker connectors (Jira, Azure DevOps)
```

```text
domain event dispatcher
```

```text
API and React adapters to application services to domain; modules meet only through Contracts and domain events
```

#### Failures

##### B1

```text
Add above the second level without Premium
```

Refusal

```text
403 level-needs-premium naming Premium; levels unchanged
```

##### B2

```text
Two admins add against one version
```

Refusal

```text
409 level-changed-meanwhile for one of them
```

##### B3

```text
below is not a held level
```

Refusal

```text
404 level-not-found
```

##### B4

```text
A list of one level fails to load on the Overview
```

Indeterminate

```text
That table says it could not load; never an empty list
```

### Observations

```text
Levels read back: ids by position with their words
```

IReadOnlyList\<Level\>

```text
Which admin saved first when both read one version
```

```text
A Delivery or item date: likely-by dates, or the named reasons there is none
```

CompletionOutlook

```text
The order items were blended in
```

### Equality

CompletionOutlook

```text
Equal when both are NothingLeft, or both Forecast with the same set of (item, Team, distribution) rows, or both NoForecast with the same set of reasons
```

### Constructors

CompletionOutlook\.Forecast

Forecast\(NonEmpty\<ForecastRow\> rows\)\: CompletionOutlook

CompletionOutlook\.NoForecast

NoForecast\(NonEmpty\<NoForecastReason\> reasons\)\: CompletionOutlook

OrganisationStructure\.AddLevelAbove

AddLevelAbove\(LevelId below\, LevelNames names\, LevelAllowance allowance\)\: LevelAddOutcome

### Laws

#### L1

```text
Blend is commutative, associative and idempotent, and NothingLeft is its identity
```

Algebraic

Domain

CompletionOutlook

##### Treatment

Broad

###### Generator

```text
outlooks of all three states over 1 to 3 items and Teams
```

up to 6 outlooks

fixed seed printed on failure

###### Must include

None.

3

```text
seeded generation with shrinking of the outlook list
```

```text
order and grouping of a list of outlooks
```

```text
A blend that keeps the first forecast or merges reasons by size
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

#### L2

```text
Blend never loses a reason and any reason wins
```

Invariant

Domain

CompletionOutlook

##### Treatment

Broad

###### Generator

```text
pairs of outlooks with reasons
```

up to 6 outlooks

fixed seed printed on failure

###### Must include

None.

3

```text
seeded generation with shrinking of the outlook list
```

```text
reasons of the inputs against reasons of the result
```

```text
A blend where a forecast beats a reason
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

#### L3

```text
Never nothing left while a Work Item beneath remains; an open level-2 item without Work Items and without default size has no forecast; an open upper item without children has no forecast
```

Invariant

Domain

CompletionOutlook

##### Treatment

Broad

###### Generator

```text
items of each row of the counts-as table
```

up to 4 Teams per item

fixed seed printed on failure

###### Must include

None.

3

```text
seeded generation with shrinking of the outlook list
```

```text
kind of the outlook against the item's remaining Work Items
```

```text
Empty forecast rows read as finished, or an empty Feature ignored
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

#### L4

```text
More items never give an earlier date
```

Invariant

Domain

CompletionOutlook

##### Treatment

Broad

###### Generator

```text
a Delivery and the same Delivery plus one item
```

up to 6 items

fixed seed printed on failure

###### Must include

None.

3

```text
seeded generation with shrinking of the outlook list
```

```text
likely-by date at 85 percent
```

```text
A blend that averages rows
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

#### L5

```text
Of two adds against one version, exactly one is saved and the other answers ChangedMeanwhile; level ids stay unique, Teams stay first, ids never follow the position, and without Premium there are at most two levels
```

Invariant

Application

OrganisationStructure

##### Treatment

Finite

###### Cases

```text
two admins add at once
```

```text
add above the Portfolios then above the Teams
```

```text
no Premium
```

```text
A finite set of interleavings: two admins, one refresh; the formal model explores them and the S1 oracle replays each case
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/levels\_b1\.qnt

#### L6

```text
After its unit's refresh, an item not on place 2 has no FeatureWork and no forecast row; with no stale refresh, the LevelIntroduced handlers leave none either
```

Invariant

Infrastructure

UpperUnitRefresh

##### Treatment

Finite

###### Cases

```text
insert above the Teams with no refresh running
```

```text
insert while a refresh of the moved unit is running, then refresh again
```

```text
A finite set of interleavings: two admins, one refresh; the formal model explores them and the S1 oracle replays each case
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/levels\_b1\.qnt

### Refuted

None.

### Claims

#### C1

```text
No code reads an item without rows as finished
```

```text
A Delivery shows done today while work remains
```

CompletionOutlook

```text
Work per Team, item state, children
```

CompletionOutlook\.Forecast \/ NoForecast \/ NothingLeft

Delivery\, DeliveryCompletionForecast\, upper item read

```text
Likely-by date or named reason
```

```text
Direct readers of FeatureWork outside Work Items, Forecasting and Team metrics; closed by OnlyOwnersReadFeatureWorkArchUnitTest with its shrinking exception list
```

### States

Admitted

```text
Any number of levels with Premium, Teams first, unique ids
```

OrganisationStructure

Excluded

```text
More than two levels without Premium; a level below the Teams; a reused held id
```

OrganisationStructure

Unknown

```text
Reading all outlooks beneath a large unit fast enough (design 16); measured in S4
```

nw\-solution\-architect

### Models

Quint

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/levels\_b1\.qnt

##### Properties

IdsUnique

Invariant

```text
Level ids are unique
```

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

TeamsStayFirst

Invariant

```text
The Teams stay at position 1
```

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

NoLostAdd

Invariant

```text
Every saved add is in the list
```

OrganisationStructureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs

FreeAtMostTwo

Invariant

```text
Without Premium at most two levels
```

LevelAllowance

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAllowance\.cs

HealedAfterFreshRefresh

Invariant

```text
After a refresh that read the current structure, a unit off place 2 holds no work
```

UpperUnitRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

HandlerCleans

Invariant

```text
With the event handled and no stale refresh write, a unit off place 2 holds no work
```

LevelIntroducedUpperItemWorkCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs

##### Atoms

State

levels

Level\.Position

OrganisationStructure\.cs

None.

State

version

structure version

OrganisationStructureStore\.cs

None.

State

work

FeatureWork rows

UpperUnitRefresh\.cs

None.

Action

commitAdd

LevelAdministrationService\.AddLevelAbove

LevelAdministrationService\.cs

None.

Action

handleLevelIntroduced

LevelIntroducedUpperItemWorkCleanupHandler\.Handle

LevelIntroducedUpperItemWorkCleanupHandler\.cs

None.

Action

refreshWrite

UpperUnitRefresh

UpperUnitRefresh\.cs

None.

##### Assumptions

```text
At most four levels, two admins, one upper unit on level id 2, one refresh at a time
```

##### Mutants

###### N31

```text
No version check: the second admin overwrites the first. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N1. Simulation argv: quint run m_N1.qnt --main=levels_b1 --invariant=NoLostAdd --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N1.qnt --main=levels_b1 --invariant=NoLostAdd --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

NoLostAdd

###### N32

```text
Level id follows the position. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N2. Simulation argv: quint run m_N2.qnt --main=levels_b1 --invariant=IdsUnique --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N2.qnt --main=levels_b1 --invariant=IdsUnique --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

IdsUnique

###### N33

```text
No Premium allowance. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N3. Simulation argv: quint run m_N3.qnt --main=levels_b1 --invariant=FreeAtMostTwo --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N3.qnt --main=levels_b1 --invariant=FreeAtMostTwo --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

FreeAtMostTwo

###### N34

```text
A refresh of a unit off place 2 keeps its rows. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N4. Simulation argv: quint run m_N4.qnt --main=levels_b1 --invariant=HealedAfterFreshRefresh --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N4.qnt --main=levels_b1 --invariant=HealedAfterFreshRefresh --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

HealedAfterFreshRefresh

###### N35

```text
The LevelIntroduced handler deletes nothing. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N5. Simulation argv: quint run m_N5.qnt --main=levels_b1 --invariant=HandlerCleans --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N5.qnt --main=levels_b1 --invariant=HandlerCleans --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

HandlerCleans

###### N36

```text
A level may be inserted below the Teams. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N6. Simulation argv: quint run m_N6.qnt --main=levels_b1 --invariant=TeamsStayFirst --max-samples=20000 --max-steps=12 --seed=0x6851 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N6.qnt --main=levels_b1 --invariant=TeamsStayFirst --max-steps=6 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

TeamsStayFirst

Quint

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

##### Properties

OrderDoesNotMatter

Invariant

```text
OrderDoesNotMatter
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

GroupingDoesNotMatter

Invariant

```text
GroupingDoesNotMatter
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

BlendingTwiceChangesNothing

Invariant

```text
BlendingTwiceChangesNothing
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

NothingLeftChangesNothing

Invariant

```text
NothingLeftChangesNothing
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

ReasonsAreNeverLost

Invariant

```text
ReasonsAreNeverLost
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

AnyReasonWins

Invariant

```text
AnyReasonWins
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

OpenWithoutWorkItemsStops

Invariant

```text
OpenWithoutWorkItemsStops
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

NeverNothingLeftWhileWorkRemains

Invariant

```text
NeverNothingLeftWhileWorkRemains
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

UpperWithoutChildrenHasNoForecast

Invariant

```text
UpperWithoutChildrenHasNoForecast
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

##### Atoms

Action

blend

CompletionOutlook\.Blend

CompletionOutlook\.cs

None.

##### Assumptions

```text
Items and Teams drawn from three codes; distributions abstracted to row identity
```

##### Mutants

###### N46

```text
Blending two forecasts keeps the first. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N7. Simulation argv: quint run m_N7.qnt --main=completion_outlook --invariant=OrderDoesNotMatter --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N7.qnt --main=completion_outlook --invariant=OrderDoesNotMatter --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

OrderDoesNotMatter

###### N47

```text
Reasons merged by set size. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N8. Simulation argv: quint run m_N8.qnt --main=completion_outlook --invariant=GroupingDoesNotMatter --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N8.qnt --main=completion_outlook --invariant=GroupingDoesNotMatter --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

GroupingDoesNotMatter

###### N48

```text
Blend adds a row. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N9. Simulation argv: quint run m_N9.qnt --main=completion_outlook --invariant=BlendingTwiceChangesNothing --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N9.qnt --main=completion_outlook --invariant=BlendingTwiceChangesNothing --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

BlendingTwiceChangesNothing

###### N49

```text
NothingLeft absorbs the other side. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N10. Simulation argv: quint run m_N10.qnt --main=completion_outlook --invariant=NothingLeftChangesNothing --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N10.qnt --main=completion_outlook --invariant=NothingLeftChangesNothing --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

NothingLeftChangesNothing

###### N50

```text
Blending two reason lists keeps only the first. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N11. Simulation argv: quint run m_N11.qnt --main=completion_outlook --invariant=ReasonsAreNeverLost --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N11.qnt --main=completion_outlook --invariant=ReasonsAreNeverLost --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

ReasonsAreNeverLost

###### N51

```text
A forecast beats a reason. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N12. Simulation argv: quint run m_N12.qnt --main=completion_outlook --invariant=AnyReasonWins --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N12.qnt --main=completion_outlook --invariant=AnyReasonWins --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

AnyReasonWins

###### N52

```text
An open Feature without Work Items and default size counts as nothing left. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N13. Simulation argv: quint run m_N13.qnt --main=completion_outlook --invariant=OpenWithoutWorkItemsStops --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N13.qnt --main=completion_outlook --invariant=OpenWithoutWorkItemsStops --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

OpenWithoutWorkItemsStops

###### N53

```text
No Team rows read as finished. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N14. Simulation argv: quint run m_N14.qnt --main=completion_outlook --invariant=NeverNothingLeftWhileWorkRemains --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N14.qnt --main=completion_outlook --invariant=NeverNothingLeftWhileWorkRemains --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

NeverNothingLeftWhileWorkRemains

###### N54

```text
An open upper item without children counts as nothing left. Harness docs/feature/epic-6455-b-units-on-any-level/models/check_models.sh mutant N15. Simulation argv: quint run m_N15.qnt --main=completion_outlook --invariant=UpperWithoutChildrenHasNoForecast --max-samples=20000 --max-steps=3 --seed=0x6852 --verbosity=1, result [violation] Found an issue. Bounded check argv: quint verify m_N15.qnt --main=completion_outlook --invariant=UpperWithoutChildrenHasNoForecast --max-steps=1 --server-endpoint 127.0.0.1:8822 --verbosity=1, result "found a counterexample", [violation] Found an issue
```

###### Kills

UpperWithoutChildrenHasNoForecast

### Closure

```text
Adding a level (S1)
```

Safety

Pass

DesignedNotBuilt

```text
Bounded model checking to 6 steps: quint verify levels_b1.qnt --invariant=All --max-steps=6 --server-endpoint 127.0.0.1:8822 answered [ok] No violation found; seeded simulation (quint run, 20000 samples, 12 steps, seed 0x6851) found none either; each invariant's mutant is violated under both. Holds for at most four levels, two admins and one refresh, to 6 steps
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/check\_models\.sh

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/levels\_b1\.qnt

```text
Adding a level (S1)
```

Inhabitation

Pass

DesignedNotBuilt

```text
AddLevelAbove(below 2, names) with Premium yields level id 3 directly above place 2
```

##### Evidence

None.

```text
Adding a level (S1)
```

PublicReachability

Pass

DesignedNotBuilt

```text
ILevelAdministration to LevelsController POST levels to LevelService.addLevelAbove to LevelsBox
```

##### Evidence

None.

```text
CompletionOutlook (S3, S4)
```

Safety

Pass

DesignedNotBuilt

```text
Bounded model checking: quint verify completion_outlook.qnt --invariant=All --max-steps=1 --server-endpoint 127.0.0.1:8822 answered [ok] No violation found; one step covers every combination, because each state is drawn whole from the domain (three item and Team codes); seeded simulation (quint run, seed 0x6852) found none; each invariant's mutant is violated under both
```

##### Evidence

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/check\_models\.sh

docs\/feature\/epic\-6455\-b\-units\-on\-any\-level\/models\/completion\_outlook\.qnt

```text
CompletionOutlook (S3, S4)
```

Inhabitation

Pass

DesignedNotBuilt

```text
Level-2 item with Team rows yields Forecast; open empty Feature yields NoForecast
```

##### Evidence

None.

```text
CompletionOutlook (S3, S4)
```

PublicReachability

Pass

DesignedNotBuilt

```text
Delivery read and upper-unit item read to FeatureDto to UpperUnitFeatureList
```

##### Evidence

None.

```text
Units on any level (S2) and parents per level (S5)
```

PublicReachability

Pass

DesignedNotBuilt

```text
IUnitLifecycle and UnitsController for any held level to OverviewDashboard and UpperUnitDetail; ConnectionMappingsController to ParentSourceSelector to the unit page note
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Negates: one admin at a time
```

```text
Each saved add
```

```text
One concurrent add refused ChangedMeanwhile
```

```text
A lost or duplicated level
```

```text
None
```

OrganisationStructureStore

#### Y2

Stressor

```text
Negates: no refresh runs during an insert
```

```text
Rows removed by the handler
```

```text
Stale rows until the unit's next refresh (DD8)
```

```text
Stale rows after that refresh
```

```text
Short stale window
```

UpperUnitRefresh

#### Y3

Stressor

```text
Negates: every Team beneath has a forecast
```

```text
The named reason
```

```text
No date
```

```text
A date while a Team has no forecast
```

```text
None
```

CompletionOutlook

#### Y4

Stressor

```text
Negates: a browser runs the new bundle
```

```text
Batches from browsers on the new bundle
```

```text
A batch holding LevelAdded or LevelRemoved without a place answers 400 and none of its events is counted
```

```text
A place guessed, or the event counted without its place
```

```text
The events of that one batch are lost
```

UsageDataController

#### Y5

Bypass

```text
Raw FeatureWork reads outside the owners
```

```text
Outlook-based dates
```

```text
Listed exceptions while they shrink
```

```text
A new reader
```

```text
Exception list
```

OnlyOwnersReadFeatureWorkArchUnitTest

#### Y6

SinglePointOfFailure

```text
The structure row and its version
```

```text
Level reads
```

```text
Refusal on a stale write
```

```text
Silent overwrite
```

```text
None
```

OrganisationStructureStore

#### Y7

Stressor

```text
Second set, walkthrough only: negates a level is added empty; an inserted level above the Teams takes dates from the units above until filled (DD6)
```

```text
Named reason per item
```

```text
No date until filled
```

```text
A date from the old Work Items
```

```text
Visible gap, accepted (DD6, DD22)
```

CompletionOutlook

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelIntroduced\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/LevelIntroducedUpperItemForecastCleanupHandler\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAllowance\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataLevelPlace\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/Level\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Domain\/FreeTierLimits\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventShapes\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

None.

docs\/settings\/usagedata\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventReported\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/UsageData\/UsageData\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UsageDataController\.cs

Extend

```text
AsTakenIn must carry reported.LevelPlace into UsageDataEventReported
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/PostHogUsageDataPublisher\.cs

Extend

```text
The publisher must send LevelPlace as the levelPlace property
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~AddLevelAnywhereTest"
pnpm --dir Lighthouse.Frontend test src/pages/Settings/Organization/LevelsBox.addLevel.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureWithoutLevelsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAboveBeforeTheUpgradeTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataEventShapesTests\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UsageDataControllerTests\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataPublishedMessageTests\.cs

None.

None.

#### Public oracle

```text
Through ILevelAdministration.AddLevelAbove(LevelId below, LevelNames names) on the in-process SQLite harness, with ILicenseService standing in as Premium (PortDoubles.PremiumLicence) as a System Admin: add a named level above the Portfolios (below 2), then insert a named one above the Teams (below 1); then, with a licence double answering no Premium, add a level above the highest; two admins add a level at once against one version. In the browser (LevelsBox.addLevel.test.tsx): press + on a row
```

```text
Each added level gets the next level id (3, then 4), sits directly above the given level with the given names and no ticked types; positions are renumbered in one save and the Portfolios keep their id 2, settings and history; LevelIntroduced(Level, RightAboveTheLeaf) is published once per saved add; items held by units no longer on place 2 have no FeatureWork (IFeatureWorkReader.FeaturesWithTheirWork) and no forecast rows (IItemForecastReader.ForecastsOf); the set-up sentence lists every level; without Premium the add answers LevelWriteOutcome.NeedsPremium, nothing is published and the levels read back unchanged; of two concurrent adds against one version, one answers ChangedMeanwhile. In the browser, LevelAdded is reported with levelPlace Third, then Second, and LevelRemoved with the place of the removed top level; UsageDataEventShapes fits both only with a place
```

```text
The structure keeps its limit of two, a level id is reused while held or follows the position, an inserted level changes a unit's key or settings, the add succeeds without Premium or publishes on a refusal, an item no longer on place 2 still has per-Team work or forecast rows after the add or its unit's refresh, or a usage event carries a name, id or count, or LevelAdded or LevelRemoved fits without its place
```

##### Promises

P1

P2

P3

#### Prefactoring

```text
Stub the B1 signatures so the oracle compiles and goes RED, not BROKEN: ILevelAdministration.AddLevelAbove(LevelId below, LevelNames names) answering levelAddBack.AddLevelAbove(); LevelWriteOutcome.NeedsPremium (returned by nobody, mapped to 403 level-needs-premium); Contracts/LevelIntroduced(LevelId Level, LevelId RightAboveTheLeaf) (published by nobody); UsageDataEventName.LevelAdded = 36, Models/UsageData/UsageDataLevelPlace {Second, Third, Fourth, FifthOrHigher}, LevelPlace as last optional parameter of UsageDataEventReported and on UsageDataEventBatchDto (UsageDataEventShapes unchanged); frontend UsageDataEventName.LevelAdded, UsageDataLevelPlace, LevelService.addLevelAbove(below?, names?) and the MockApiServiceProvider member. One refactor(levels) commit before the oracle's RED. See design.md section 4, B1 at the port. Per file: every touched backend file holds one type, except PostHogUsageDataPublisher.cs, which also holds the static UsageDataPublishing registration: not-applicable, because keeping the registration beside the collector address is a deliberate choice (one file names where this data goes). Frontend files: one component, hook or service each, with its own props and constants: not-applicable. New files need no move.
```

```text
Every existing level behaviour: add-back, removal, rename, the wire contract of POST and DELETE levels, and every usage event's shape
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RemoveLevelAboveTest|FullyQualifiedName~LevelRemovedWireContractTest|FullyQualifiedName~UsageDataEventShapesTests|FullyQualifiedName~LevelAdministrationServiceTest"
```

#### Records

##### Decisions

```text
B1 port: AddLevelAbove(LevelId below, LevelNames names) places the new level directly above below; its id is the highest held id plus one; the service reads ILicenseService and the structure refuses with NeedsPremium when more than two levels would result (service owns the rule; POST levels keeps no LicenseGuard because add-back stays free); LevelIntroduced(Level, RightAboveTheLeaf) drives the FeatureWork and WhenForecast clean-up, read back through IFeatureWorkReader and IItemForecastReader; LevelAdded and LevelRemoved carry levelPlace (closed enum), checked in the browser tests and UsageDataEventShapesTests. Reason and detail: design.md section 4, B1 at the port.
```

```text
New level's words (maintainer, 2026-12-13, DL12): + opens today's RenameLevelDialog fields (unit and item, singular and plural), empty; Add saves the level with those words through AddLevelAbove(LevelId below, LevelNames names); no placeholder is ever shown; a blank name answers NameMissing.
```

```text
Usage data on the server (host ruling): UsageDataController keeps today's batch rule. An event that does not fit its shape, now including LevelAdded or LevelRemoved without a place from a browser on the old bundle, makes the whole batch answer 400, and none of its events is counted; the controller has no change for that case. The only controller change is that AsTakenIn carries reported.LevelPlace into UsageDataEventReported, and PostHogUsageDataPublisher sends it as the levelPlace property. Observed in UsageDataControllerTests and UsageDataPublishedMessageTests.
```

##### Constraints

None.

##### Reuse

LevelPosition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs\:1

CreateNew

```text
No owner: LevelRole (Models/LevelRole.cs:4) has two values (Team, Portfolio) and cannot say place 2 versus higher; LevelPosition (leaf, place two, higher) becomes the one comparer of positions
```

LevelIntroduced

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelIntroduced\.cs\:1

CreateNew

```text
No owner: LevelRemoved and LevelRenamed (Contracts) carry one level; the add needs (Level, RightAboveTheLeaf) for the clean-up; same record pattern as theirs
```

LevelIntroducedUpperItemWorkCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs\:1

CreateNew

```text
Follows PortfolioDeletedOrphanedFeatureCleanupHandler in the same Policies folder; no handler deletes FeatureWork of items that left place 2
```

LevelIntroducedUpperItemForecastCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/LevelIntroducedUpperItemForecastCleanupHandler\.cs\:1

CreateNew

```text
Follows the Forecasting Policies handlers (TeamDeletedForecastRetriggerHandler); no handler deletes WhenForecast rows of items off place 2
```

OnlyLevelPositionComparesPositionsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs\:1

CreateNew

```text
Follows the existing ArchUnit tests in Tests/Architecture; no rule guards position comparisons today
```

LevelAllowance

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAllowance\.cs\:1

CreateNew

```text
FreeTierLimits owns unit counts, not level counts; the licence answer is turned into an allowance (two levels or any) the structure consumes, so the structure never reads Licensing
```

UsageDataLevelPlace

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataLevelPlace\.cs\:1

CreateNew

```text
No closed place enum exists; UsageDataEventName holds names only
```

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:10

Extend

```text
Owns the level list, its version and AddLevelAbove/RemoveLevelAbove; extended with insert above a held level, next id = highest held + 1 and the allowance
```

Level

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/Level\.cs\:5

Extend

```text
Level holds id, position and words; extended so position can move while id stays
```

LevelAddOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs\:5

Extend

```text
Existing result type of the structure add; gains NeedsPremium and NotFound for an unknown below
```

ILevelAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:5

Extend

```text
Existing port of level writes; gains AddLevelAbove(LevelId below, LevelNames names) beside the parameterless add-back
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:10

Extend

```text
Owns level writes and event publication; reads ILicenseService, builds LevelAllowance, publishes LevelIntroduced after the save
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:19

Extend

```text
Existing controller of POST/DELETE levels; optional body selects the new overload; maps NeedsPremium 403, NotFound 404
```

UpperUnitRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs\:6

Extend

```text
Owns the refresh of an upper unit; extended per slice: S1 deletes FeatureWork and forecast rows when its unit is not on place 2; S2 refreshes units of any upper level; S5 reads the parent source of the unit level
```

DependencyFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:11

Extend

```text
Owns dependency ordering; guarded to level-2 items through LevelPosition (order of work is level 2, DD10)
```

FreeTierLimits

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Domain\/FreeTierLimits\.cs\:7

Extend

```text
Owns free-tier counts; asked per level through LevelPosition so the free upper unit is the one on place 2
```

UsageDataEventName

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs\:8

Extend

```text
Existing catalog; append LevelAdded = 36, never renumber
```

UsageDataEventShapes

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventShapes\.cs\:24

Extend

```text
Owns which properties each event may carry; LevelAdded and LevelRemoved fit only with levelPlace
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:186

Extend

```text
Existing levels table (sketch B1): + on every row, reuses RenameLevelDialog fields for the new words (DL12)
```

AddLevelAboveButton

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx\:9

Extend

```text
Existing add button; extended to take the row it sits on as below
```

useLevelAboveChanges

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts\:24

Extend

```text
Existing hook for level writes; calls addLevelAbove(below, names) and reports LevelAdded with its place
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:31

Extend

```text
Existing client of /levels; addLevelAbove(below, names) sends the optional body
```

OnboardingStepper

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:70

Extend

```text
Existing set-up sentence; names every level, not two
```

What is sent

docs\/settings\/usagedata\.md\:33

Extend

```text
Existing usage-data catalog page; lists the new events and properties
```

LevelWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:3

Extend

```text
Existing write outcome; gains NeedsPremium
```

OrganisationStructureStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:10

Extend

```text
Existing compare-and-set store; saves renumbered positions and the new level in one save
```

UsageDataEventReported

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventReported\.cs\:23

Extend

```text
Existing record; LevelPlace as last optional parameter
```

UsageDataEventBatchDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs\:10

Extend

```text
Existing batch DTO; optional levelPlace
```

UsageDataEventName

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts\:8

Extend

```text
Mirror of the backend catalog; append LevelAdded
```

UsageDataWorkTrackingSystem

Lighthouse\.Frontend\/src\/models\/UsageData\/UsageData\.ts\:86

Extend

```text
Existing usage-data model with closed property enums; UsageDataLevelPlace follows UsageDataWorkTrackingSystem
```

UsageDataCapabilityUse

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:23

Extend

```text
Existing reporter and its event shape; the event carries levelPlace
```

UsageDataController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UsageDataController\.cs\:29

Extend

```text
Owns taking in browser usage-data batches; AsTakenIn already maps each reported field, so it maps LevelPlace too. The batch rule stays as it is
```

PostHogUsageDataPublisher

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/PostHogUsageDataPublisher\.cs\:21

Extend

```text
The one place that builds the collector message (WhatEachMessageCarries); it sends levelPlace beside workTrackingSystem
```

##### Impact

domain value object

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs\:1

Changed

```text
New contract type; every position rule (WIP, default size, free tier, tracker reach, /portfolios) asks it
```

domain event contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelIntroduced\.cs\:1

Changed

```text
New event in OrganisationSetup Contracts, published after the save like LevelRemoved
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/LevelIntroducedUpperItemWorkCleanupHandler\.cs\:1

Changed

```text
New subscriber; deletes FeatureWork of items held by units not on levels 1 and RightAboveTheLeaf
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/LevelIntroducedUpperItemForecastCleanupHandler\.cs\:1

Changed

```text
New subscriber; deletes forecast rows of items off place 2
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs\:1

Changed

```text
New rule over all modules
```

domain value object

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAllowance\.cs\:1

Changed

```text
New value handed to OrganisationStructure.AddLevelAbove
```

usage\-data enum

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataLevelPlace\.cs\:1

Changed

```text
New closed enum Second..FifthOrHigher
```

domain aggregate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:10

Changed

```text
Limit of two removed; positions renumbered in one save; existing add-back and removal unchanged
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/Level\.cs\:5

Changed

```text
Position no longer fixed by id
```

domain result type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/LevelAddOutcome\.cs\:5

Changed

```text
New cases; existing cases unchanged
```

application driving port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:5

Changed

```text
Additive overload; old callers unchanged
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:10

Changed

```text
New overload; add-back, rename, removal unchanged
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:19

Changed

```text
Bodiless POST unchanged (wire contract test stays green)
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs\:6

Changed

```text
Refresh path of every upper unit; level-2 behaviour unchanged
```

domain service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:11

Changed

```text
Upper items above place 2 no longer move the order
```

domain policy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Domain\/FreeTierLimits\.cs\:7

Changed

```text
Count per level; free-tier numbers unchanged for two levels
```

usage\-data enum

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataEventName\.cs\:8

Changed

```text
Additive value
```

usage\-data policy

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventShapes\.cs\:24

Changed

```text
LevelAdded and LevelRemoved fit only with a place; one without it makes its batch answer 400
```

react component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:186

Changed

```text
Row actions change; Remove stays on the empty top level only
```

react component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx\:9

Changed

```text
Button per row
```

react hook

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts\:24

Changed

```text
New call path; removal path reports place
```

frontend api client

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:31

Changed

```text
Additive method
```

react component

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:70

Changed

```text
Sentence built from the level list
```

user doc

docs\/settings\/usagedata\.md\:1

Changed

```text
Rows added
```

application result type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:3

Changed

```text
Additive case
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/OrganisationStructureStore\.cs\:10

Changed

```text
More than two level rows stored; version check unchanged
```

usage\-data event

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventReported\.cs\:23

Changed

```text
Additive optional field
```

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs\:10

Changed

```text
Additive optional wire field
```

frontend enum

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEventName\.ts\:8

Changed

```text
Additive
```

frontend model

Lighthouse\.Frontend\/src\/models\/UsageData\/UsageData\.ts\:1

Changed

```text
Additive
```

frontend service

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:1

Changed

```text
Additive
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UsageDataController\.cs\:29

Changed

```text
AsTakenIn carries LevelPlace; no other change: a batch holding an event that does not fit its shape still answers 400 and is not counted
```

usage\-data publisher

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/PostHogUsageDataPublisher\.cs\:21

Changed

```text
Message carries levelPlace on LevelAdded and LevelRemoved only; other events unchanged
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

###### T2

```text
Only LevelPosition compares level positions, in every module, including types added later
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyLevelPositionComparesPositionsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyLevelPositionComparesPositionsArchUnitTest"
```

###### T3

```text
LevelIntroduced lives with its publisher in OrganisationSetup Contracts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventsLiveWithTheirPublisherArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DomainEventsLiveWithTheirPublisherArchUnitTest"
```

##### Contract tests

###### T4

```text
A bodiless POST and the DELETE of api/latest/levels keep the shape a separately released client relies on
```

POST\/DELETE api\/latest\/levels wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:19

Lighthouse\-Clients level client \(separate repository and release\)

```text
Status codes and body of add-back and removal unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~LevelRemovedWireContractTest"
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts

Extend

None.

docs\/settings\/usagedata\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs

Extend

```text
The S2 oracle creates a level-3 unit through IUnitLifecycle, which today has only CreateTeam and CreatePortfolio
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx

Extend

```text
PortfolioDetail.tsx renamed by the S2 prefactoring (git mv, component name); the craft then makes it the page of every level above 1
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

```text
TeamDetail.tsx renamed by the S2 prefactoring (git mv, component name); no behavior change in S2
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs

Extend

```text
AtLevel and Items answer not found above level 2 today and must answer for every held upper level
```

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx

Extend

```text
it opens the create form on every held upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs

Extend

```text
the refresh queue reads it. It answers through LevelPosition (S1) instead, so a level-3 unit has a role
```

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts

Extend

```text
widened to any held level id
```

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts

Extend

```text
they build and read addresses of any level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/UnitLevelColumn\.cs

Extend

```text
gains the upper-unit form whose check is "<> 1" beside today's "= level" form
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
FeaturePortfolio.PortfoliosLevelId, Features.HolderLevelId, ForecastFingerprints, FeatureBlockedTransitions and Deliveries use the upper-unit form
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs

Extend

```text
uses the upper-unit form because place 2 can hold any level id after an insert
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
carries the relaxed checks
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs

Extend

```text
carries the relaxed checks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs

Extend

```text
it stages one only for a unit on place 2, asked through LevelPosition (DD9: no default size above place 2)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitDeletedMembershipCleanupHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitDeletedSnapshotCleanupHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/UnitRefreshRequestedForecastInputsInvalidationHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level (this line only; S5 keeps its target)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/TeamDeletedRefreshLogCleanupHandler\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
IsPortfolio becomes IsUpper / UnitId.Role for any upper level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs

Extend

```text
it writes the holding unit's own level instead of letting the column default to 2
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/FeatureBlockedTransitionCaptureHandler\.cs

Extend

```text
it writes the unit's own level from the event
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/FeatureBlocked\.cs

Extend

```text
it carries the unit (level and number) so the capture handler can write the level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureBlockedEvents\.cs

Extend

```text
fills the unit's level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureBlockedTransition\.cs

Extend

```text
gains the level so writers set it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs

Extend

```text
it writes the fingerprint of the unit on place 2 with that unit's own level, asked through LevelPosition
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs

Extend

```text
they stage only for a unit on place 2 (LevelPosition, DD9) and write its own level
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx

Extend

```text
it uses the unitSingular word of the level in the address (DL13)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitOnALevelAboveTest"
pnpm --dir Lighthouse.Frontend test src/pages/Overview/OverviewDashboard.everyLevel.test.tsx src/pages/Units/Detail/UnitDetail.anyLevel.test.tsx
pnpm --dir Lighthouse.EndToEndTests exec cross-env TZ=Europe/Zurich playwright test tests/specs/units/UnitOnAnyLevel.spec.ts
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.anyLevel\.test\.tsx

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

Lighthouse\.EndToEndTests\/tests\/models\/overview\/OverviewPage\.ts

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/UnitPages\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/RbacGuardAttributeTest\.cs

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.reportsTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.involvedTeams\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.refinementTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.reportsTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.refreshFailure\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitAddress\.test\.tsx

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataEvents\.featuresHeld\.test\.tsx

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with three levels (Teams, Epics on level 2, Changes on level 3) and a Jira and an Azure DevOps connection whose mapping ticks the Change type on level 3: create a unit on level 3 through IUnitLifecycle, refresh it through the refresh port, read it and its items through the unit services, and ask the rights check for /levels/3/units/{unit} as a user with upper-unit rights and as one without
```

```text
The level-3 unit gets a number from the one counter, refreshes, and lists the Changes its query returns; the same works on a fourth level; the user with upper-unit rights opens it and the other one is refused, as for a level-2 unit; the Overview shows one table per level, highest first, each with its own Add button, and the unit page shows its items; while loading a spinner, on failure the message of the level whose list failed, never an empty list
```

```text
A unit on level 3 cannot be created, refreshed or listed, the level-3 route answers not found or ignores rights, a unit on level 3 is read as a Portfolio, or a failed level list shows as empty
```

##### Promises

P4

#### Prefactoring

```text
L1 rename, its own refactor(units) commit, behavior-free, before the stubs: git mv pages/Teams/Detail/TeamDetail.tsx to pages/Teams/Detail/LeafUnitDetail.tsx and pages/Portfolios/Detail/PortfolioDetail.tsx to pages/Portfolios/Detail/UpperUnitDetail.tsx; rename the components TeamDetail to LeafUnitDetail and PortfolioDetail to UpperUnitDetail; update the lazy imports in UnitDetail.tsx (leaf for level 1, upper for every other level) and the imports and vi.mock paths in the tests that name them (listed as S2 supports). Test file names stay; only their imports change. Folders stay until the frontend-modularization Epic. Then: L1 stubs, one refactor(units) commit before the oracle RED: IUnitLifecycle gains CreateUpperUnit(LevelId level, Unit unit, CancellationToken) that answers CreatePortfolio for level 2 and today's level-not-found refusal for any other level; UnitService.ts accepts any level number in its signatures. Follow-up it eases: S2 lets the stub create on every held upper level. Per file: UnitDetail.tsx not-applicable (one component, two lazy imports); TeamDetail.tsx and PortfolioDetail.tsx renamed, not split (each holds one page component with its own constants); OverviewDashboard.tsx and DataOverviewTable.tsx not-applicable (one component with its own props and constants); UnitService.ts not-applicable in this slice (its types are the wire shapes of IUnitService's own methods and moving them touches every importer outside S2, so it goes on the wrap-up list); every touched backend file not-applicable (one type each)
```

```text
Team and Portfolio creation, refusals, rights and the /levels/{level}/units wire for levels 1 and 2; every Team and Portfolio page tab, title and address as today
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UnitLifecycleServiceTest|FullyQualifiedName~RbacGuardAttributeTest"
pnpm --dir Lighthouse.Frontend test src/pages/Overview/OverviewDashboard.levels.test.tsx src/pages/Units/Detail/UnitAddress.test.tsx
pnpm --dir Lighthouse.Frontend test src/pages/Teams/Detail src/pages/Portfolios/Detail/PortfolioDetail src/hooks/unitListsOwnChanges.test.tsx src/services/UsageData/usageDataEvents.featuresHeld.test.tsx src/pages/Units/UnitPages.test.tsx
```

#### Records

##### Decisions

```text
The S2 E2E runs against a backend at LIGHTHOUSEURL (default http://localhost:5169/, started with Lighthouse.Backend/Start-DevServer.ps1) with a Premium licence, because a third level needs Premium. The spec seeds its own demo scenario through the testWithDemoData fixture (tests/fixutres/LighthouseFixture.ts, tests/helpers/api/demo.ts), as MultiTeamForecast.spec.ts does.
```

```text
Unit pages follow the level words (maintainer, 2026-12-14): LeafUnitDetail is the level-1 page, UpperUnitDetail the page of every level above 1, so level 2 and level 3 share one component; UnitDetail dispatches leaf or upper by level. Folders pages/Teams/Detail and pages/Portfolios/Detail stay until a later frontend-modularization Epic; renaming the test files that still say TeamDetail or PortfolioDetail goes on the wrap-up list.
```

```text
The oracle's Azure DevOps scenario ticks the Feature type on level 3, because the upgrade fixture holds no Change record on Azure DevOps; the Jira scenario ticks Change. Either shows a level-3 unit listing the items its query returns.
```

```text
LicenseGuardAttribute needs no change in S2: on POST /levels/{levelId}/units it counts only levels 1 and 2, and a level 3 exists only under Premium (S1), so no free-tier limit applies there. The free tier on many levels stays in feature C.
```

```text
Level check constraints for a unit on any level (design section 2, "never a Team ... checked not to be 1"). Become "<> 1": FeaturePortfolio.PortfoliosLevelId and Features.HolderLevelId (a level-3 unit holds its items), FeatureBlockedTransitions (its refresh records blocked items), ForecastFingerprints and DefaultSizeGuesses (both belong to place 2, and after an insert above the Teams place 2 holds a level id other than 2; the place-2 rule is owned in the domain by LevelPosition, not by a database check on an id), and Deliveries (no Delivery is created above place 2 before feature C, but the check is relaxed in the same migration so C3 needs no second one). Stay as they are: every leaf-unit check ("= 1") and Reports.PortfolioLevelId ("= 2"), which C2 decides. UnitLevelColumn gains an upper-unit form so the six declarations say what they mean.
```

```text
Migration: one migration made with Lighthouse.Backend/Create-Migration.ps1 (never dotnet ef directly), named RelaxUpperUnitLevelChecks; it writes <timestamp>_RelaxUpperUnitLevelChecks.cs and .Designer.cs into Lighthouse.Backend/Lighthouse.Migrations.Sqlite/Migrations and Lighthouse.Backend/Lighthouse.Migrations.Postgres/Migrations and regenerates both model snapshots (declared targets). The four migration files have script-chosen timestamps, so they are declared by folder here and the crafter commits exactly those. Relaxing a check constraint is expand-only: every row valid before stays valid, and an older binary never writes a level it does not know. SQLite rebuilds the table to change a check; the generated migration does that. No HistoricalSchemaPatch entry is needed: no column is added.
```

```text
A level-3 unit works like a level-2 one (DL13): every writer of an upper-unit level column writes the unit's own level, never the default 2. Checked writers: FeaturePortfolio join rows (declared in LighthouseAppContext), Features.HolderLevelId (ItemHolderStore already writes the unit's LevelId), FeatureBlockedTransitions (BackdatedBlockedSpells, FeatureBlockedTransitionCaptureHandler through FeatureBlocked), ForecastFingerprints (ForecastInputFingerprintStore) and DefaultSizeGuesses (DefaultSizeGuessStore). Deliveries (DeliveriesController) and the demo data (DemoDataService) still create only level-2 rows; Deliveries on upper units are feature C, so they stay out of S2.
```

```text
Upper unit page read failure: a 403 or 404 shows the no-access alert; any other failure shows the could-not-load look, never an empty page. Both are pinned by existing approved tests, UnitAddress.test.tsx and UnitDetail.anyLevel.test.tsx.
```

##### Constraints

None.

##### Reuse

RbacGuardAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs\:12

Extend

```text
Owns route-to-right mapping (RequirementAt maps Team and Portfolio only); every level above 1 maps to the upper-unit rights (DL10)
```

UnitLifecycleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:18

Extend

```text
Owns unit creation and the compare-and-set with the structure; creates units on any held upper level
```

UnitDirectory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs\:10

Extend

```text
Owns reading units by level; lists units of any held level
```

UpperUnitRefresh

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs\:6

Extend

```text
Owns the refresh of an upper unit; extended per slice: S1 deletes FeatureWork and forecast rows when its unit is not on place 2; S2 refreshes units of any upper level; S5 reads the parent source of the unit level
```

UnitsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs\:19

Extend

```text
Owns /levels/{levelId}/units; POST accepts any held upper level
```

UpperUnitEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:29

Extend

```text
Owns the upper-unit routes; serve every upper level
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:53

Extend

```text
Existing Overview; one table per level, highest first (sketch B2)
```

DataOverviewTable

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:49

Extend

```text
Existing table; title row carries its own Add button
```

UnitDetail

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx\:13

Extend

```text
Existing dispatcher by level; levels above 1 go to UpperUnitDetail
```

UnitService

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:94

Extend

```text
Existing client of /levels/{level}/units; works for any level
```

What is sent

docs\/settings\/usagedata\.md\:33

Extend

```text
Existing usage-data catalog page; lists the event S2 emits, if DEVOPS names one
```

IUnitLifecycle

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs\:7

Extend

```text
Existing driving port of unit creation; gains a create for a unit on any held upper level beside CreateTeam and CreatePortfolio
```

UpperUnitDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:1

CreateNew

```text
The path is new: the S2 prefactoring creates it by renaming today's PortfolioDetail page (pages/Portfolios/Detail/PortfolioDetail.tsx:65), which is reused whole; the craft then extends it to serve every level above 1, so no second upper page exists
```

LeafUnitDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:1

CreateNew

```text
The path is new: the S2 prefactoring creates it by renaming today's TeamDetail page (pages/Teams/Detail/TeamDetail.tsx:91), reused whole with no behavior change
```

UnitController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:25

Extend

```text
Owns the single-unit routes under /levels/{levelId}/units/{unitId}; AtLevel and Items answer not found above level 2 today and must answer for every held upper level
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx\:11

Extend

```text
Owns /levels/{level}/units/new; today it sends any level other than 1 and 2 to the Overview; it opens the create form on every held upper level
```

Role

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:10

Extend

```text
UnitId.Role answers Leaf or FeatureLevel and throws for any other level; the refresh queue reads it. It answers through LevelPosition (S1) instead, so a level-3 unit has a role
```

UnitLevelSchema

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:15

Extend

```text
UnitLevel and its schema were typed to TEAM_LEVEL | PORTFOLIO_LEVEL; widened to any held level id (S2 made the schema accept any level from 1 and added UpperUnitLevel)
```

unitAddress

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:10

Extend

```text
unitAddress, newUnitAddress and levelOfAddress take UnitLevel; they build and read addresses of any level
```

UnitLevelColumn

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/UnitLevelColumn\.cs\:12

Extend

```text
Owns the level column and its check constraint for every unit foreign key; gains the upper-unit form whose check is "<> 1" beside today's "= level" form
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:29

Extend

```text
Declares the unit foreign keys; FeaturePortfolio.PortfoliosLevelId, Features.HolderLevelId, ForecastFingerprints, FeatureBlockedTransitions and Deliveries use the upper-unit form
```

DefaultSizeGuessConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs\:13

Extend

```text
Declares DefaultSizeGuesses' unit key; uses the upper-unit form because place 2 can hold any level id after an insert
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1 for SQLite; carries the relaxed checks
```

LighthouseAppContextModelSnapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Extend

```text
Generated by Create-Migration.ps1 for Postgres; carries the relaxed checks
```

UpperUnitCollectionEndpoints

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:23

Extend

```text
Create stages a default-size guess (StageForNewPortfolio); it stages one only for a unit on place 2, asked through LevelPosition (DD9: no default size above place 2)
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

Unit

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs\:5

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

UnitDeletedMembershipCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitDeletedMembershipCleanupHandler\.cs\:9

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

UnitDeletedSnapshotCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitDeletedSnapshotCleanupHandler\.cs\:11

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

TeamDeletedForecastRetriggerHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs\:7

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

UnitRefreshRequestedForecastInputsInvalidationHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/UnitRefreshRequestedForecastInputsInvalidationHandler\.cs\:13

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

UnitStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:7

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:16

Extend

```text
Existing owner of mapping writes; only its IsPortfolio check becomes IsUpper so a unit on any upper level is accepted. The parent source per level stays S5's change to this same file
```

UnitSettingsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:11

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

PortfolioDeletedOrphanedFeatureCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandler\.cs\:7

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

TeamDeletedRefreshLogCleanupHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/TeamDeletedRefreshLogCleanupHandler\.cs\:8

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

RefreshLogService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:9

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:9

Extend

```text
Existing owner; its test of a unit's level moves from IsPortfolio (level id 2) to IsUpper / UnitId.Role, so it treats a unit on any upper level as it treats a Portfolio today
```

BackdatedBlockedSpells

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs\:7

Extend

```text
Writes FeatureBlockedTransition rows for backdated spells; it writes the holding unit's own level instead of letting the column default to 2
```

FeatureBlockedTransitionCaptureHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/FeatureBlockedTransitionCaptureHandler\.cs\:8

Extend

```text
Writes the open blocked spell on FeatureBlocked; it writes the unit's own level from the event
```

FeatureBlocked

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/FeatureBlocked\.cs\:8

Extend

```text
The event names the holding unit by number only; it carries the unit (level and number) so the capture handler can write the level
```

FeatureBlockedEvents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureBlockedEvents\.cs\:9

Extend

```text
Publishes FeatureBlocked; fills the unit's level
```

FeatureBlockedTransition

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureBlockedTransition\.cs\:3

Extend

```text
Holds PortfolioId with the level as a shadow column defaulting to 2; gains the level so writers set it
```

ForecastInputFingerprintStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:11

Extend

```text
Its insert SQL selects units WHERE LevelId = 2 and lets the level column default; it writes the fingerprint of the unit on place 2 with that unit's own level, asked through LevelPosition
```

DefaultSizeGuessStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:11

Extend

```text
Stage and StageForNewPortfolio write a guess for any upper unit with the level defaulting to 2; they stage only for a unit on place 2 (LevelPosition, DD9) and write its own level
```

EditPortfolio

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:29

Extend

```text
Its title reads "Create <Portfolio term>" on every upper level; it uses the unitSingular word of the level in the address (DL13)
```

##### Impact

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs\:12

Changed

```text
Level 3+ addresses checked like level 2 instead of not found
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitLifecycleService\.cs\:18

Changed

```text
New create path; Team and Portfolio creation unchanged
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitDirectory\.cs\:10

Changed

```text
Upper levels beyond 2 readable
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/UpperUnitRefresh\.cs\:6

Changed

```text
Refresh path of every upper unit; level-2 behaviour unchanged
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitsController\.cs\:19

Changed

```text
Level 3+ no longer refused
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs\:29

Changed

```text
Level 3+ answered
```

react page

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:53

Changed

```text
Tables per level instead of two
```

react component

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DataOverviewTable\.tsx\:49

Changed

```text
Add button per table
```

react page

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UnitDetail\.tsx\:13

Changed

```text
Dispatch changes for level 2+
```

frontend api client

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:94

Changed

```text
Any level number accepted
```

user doc

docs\/settings\/usagedata\.md\:1

Changed

```text
Rows added
```

application driving port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitLifecycle\.cs\:7

Changed

```text
Additive member; existing members and callers unchanged
```

react page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:65

Changed

```text
Renamed from PortfolioDetail; then serves every upper level; the folder pages/Portfolios/Detail stays until the frontend-modularization Epic
```

react page

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:91

Migrated

```text
Renamed from TeamDetail; importers move to the new name; folder pages/Teams/Detail stays
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitController\.cs\:25

Changed

```text
Level 3+ units read and list their items; levels 1 and 2 unchanged
```

react page

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx\:11

Changed

```text
Create form reachable on level 3+
```

domain value object

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitId\.cs\:10

Changed

```text
No throw above level 2; levels 1 and 2 answer as today
```

frontend type

Lighthouse\.Frontend\/src\/models\/Mapping\/UnitLevel\.ts\:10

Changed

```text
Type and schema accept level 3+; importers keep compiling
```

frontend address helpers

Lighthouse\.Frontend\/src\/models\/Units\/unitAddress\.ts\:10

Changed

```text
Addresses of level 3+ built and read; old-link redirects unchanged
```

persistence mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/UnitLevelColumn\.cs\:12

Changed

```text
Six upper-unit tables get a "<> 1" check; leaf-unit and Reports checks unchanged
```

persistence mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:29

Changed

```text
Model changes only in those check constraints
```

persistence mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessConfiguration\.cs\:13

Changed

```text
Check constraint relaxed to "<> 1"
```

migration snapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Migrated

```text
Regenerated, never hand-edited
```

migration snapshot

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/LighthouseAppContextModelSnapshot\.cs\:1

Migrated

```text
Regenerated, never hand-edited
```

http adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitCollectionEndpoints\.cs\:23

Changed

```text
A unit created on place 3 or higher gets no size guess; place-2 creation unchanged
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Unit\.cs\:5

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/UnitDeletedMembershipCleanupHandler\.cs\:9

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/UnitDeletedSnapshotCleanupHandler\.cs\:11

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/TeamDeletedForecastRetriggerHandler\.cs\:7

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/Policies\/UnitRefreshRequestedForecastInputsInvalidationHandler\.cs\:13

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStore\.cs\:7

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:16

Changed

```text
S2 changes only the IsUpper line; S5 keeps its own target and impact row for the parent source per level
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:11

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandler\.cs\:7

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/TeamDeletedRefreshLogCleanupHandler\.cs\:8

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshLogService\.cs\:9

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

persistence repository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:9

Changed

```text
Units above level 2 handled as upper units; levels 1 and 2 behave as today
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/BackdatedBlockedSpells\.cs\:7

Changed

```text
Spells of level-3 items are stored under their unit
```

domain event handler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/FeatureBlockedTransitionCaptureHandler\.cs\:8

Changed

```text
Level-3 spells stored with level 3
```

domain event contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/FeatureBlocked\.cs\:8

Changed

```text
Additive field; subscribers that read the number unchanged
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureBlockedEvents\.cs\:9

Changed

```text
Publisher fills the new field
```

persistence entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureBlockedTransition\.cs\:3

Changed

```text
Writers set the level; reads unchanged
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:11

Changed

```text
Fingerprints follow place 2, whatever its level id
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/DefaultSizeGuessStore\.cs\:11

Changed

```text
No size guess above place 2; place-2 behavior unchanged
```

react page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:29

Changed

```text
Create and edit titles name the level's own unit word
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

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs

Create

```text
Forecasting owns the completion outlook and publishes it in its Contracts as published language for Promises and the Models kernel
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/AggregatedWhenForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
The crafter adds CompletionOutlook (Seed) and ForecastRow (Closure) to PublishedInPlace once S3's first reader outside Forecasting (DeliveryContents, DeliveryMetrics) exists, together with any other type the outlook's public signature names
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Extend

```text
Produces the Delivery's date and the named reasons the oracle reads; it builds them from CompletionOutlook
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Extend

```text
Computes the Delivery's date and likelihoods; it blends the items' outlooks so a part without a forecast means no date
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs

Extend

```text
Owns DomainReachesOnlyTheKernelAndTheBaseLibrary and its kernel parameter, which FlowMetricsModuleLayoutArchUnitTest already widens with a Contracts pattern
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Extend

```text
ThePromisesDomain_ReachesOnlyTheSharedKernelAndTheBaseLibrary passes kernel: KernelRules.TheModels plus ForecastingsPublishedOutlook
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
Its same-named Domain test passes the same widened kernel
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/DeliveryDateFromCompletionOutlookTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryDateFromCompletionOutlookTest|FullyQualifiedName~CompletionOutlookLawsTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PromisesLayoutArchUnitTest|FullyQualifiedName~PromisesModuleBoundariesArchUnitTest|FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/CompletionOutlookLawsTest\.cs

None.

None.

#### Public oracle

```text
On the in-process SQLite harness, read the forecast of Deliveries through the Delivery service port: one whose Features all have Work Items and Team forecasts, one holding an open Feature with no Work Items and default size off, one holding a done Feature without children, one where a Team beneath has no forecast
```

```text
The first Delivery's date and likelihoods are the same as before; the second has no date and names the reason (a Feature has no Work Items); the done Feature without children counts as nothing left; the third keeps its date; the fourth has no date and names the Team without a forecast. The generated laws hold: grouping and order do not matter, blending twice changes nothing, nothing left changes nothing, reasons are never lost, more items never give an earlier date, never nothing left while a Work Item beneath remains
```

```text
A Feature without Work Items is still ignored, an item without per-Team work reads as finished, a reason is dropped when blending, a Team's histograms are combined before display, or an unchanged Delivery's date moves
```

##### Promises

P5

#### Prefactoring

```text
L1 stubs, one refactor(forecasting) commit before the oracle RED: Forecasting/Contracts/CompletionOutlook.cs, registered as published in ContextContractsMembership.PublishedInPlace (Seed, plus Closure entries for its row and reason types), with its public shape (NothingLeft, Forecast rows, NoForecast reasons, Blend, Combine) read by nobody, and the reason the Delivery read exposes, answering from today's LeafUnitsWithoutForecast. Follow-up it eases: S3 switches the readers of design section 5 to the outlook. Per file: Delivery.cs, DeliveryCompletionForecast.cs, ItemForecast.cs, AggregatedWhenForecast.cs, DeliveryMetricValuesProjector.cs not-applicable (one type each); CompletionOutlook.cs and the architecture test new; ContextContractsMembership.cs not-applicable (its ContractAdmission enum is the vocabulary of the membership table it sits beside, read by every context-contract rule; S3 adds entries only)
```

```text
Every Delivery date, likelihood and Team-without-forecast list as today; every architecture rule stays green with ForecastingModuleBoundariesArchUnitTest's lists unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryCompletionForecastTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryCompletionForecastTest|FullyQualifiedName~ItemForecastTest|FullyQualifiedName~DeliveryTest|FullyQualifiedName~DeliveryMetricValuesProjectorTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~ContextContractsArchUnitTest|FullyQualifiedName~CompletionOutlookUsesOnlyForecastingDomainArchUnitTest"
```

#### Records

##### Decisions

```text
Where the completion outlook lives (context map, ADR-270): Forecasting owns it, because Forecasting answers "when" at every level and composes upward; Promises compares a Delivery's target with it and is a customer (the Forecasting to Promises edge). It is published language: Modules/Forecasting/Contracts/CompletionOutlook.cs, a pure immutable value with no service, registered in ContextContractsMembership.PublishedInPlace as Seed with Closure entries for the types its signature names. ForecastingModuleBoundariesArchUnitTest's Application rule already exempts published types, so no list grows: OutsideTypesReachingTheDomain keeps only LighthouseAppContext and OtherOutsideTypesReachingTheApplication is unchanged. Rejected: an exception on the shrink-only Domain list (it would grow a list that only shrinks); placing it in Promises (S4 blends upper items with no Delivery, and Forecasting would then read Promises, the reverse of the map).
```

```text
Promises Domain may read Forecasting's published outlook (option a, narrowed). DeliveryMetrics and DeliveryCompletionForecast stay in Promises.Domain and keep the date calculation pure: they are handed outlooks and answer. ADR-270 makes Forecasting to Promises a customer/supplier edge, and CompletionOutlook is Forecasting's published language: an immutable value holding no service, so reading it keeps the Domain testable by handing it values, which is the reason the rule exists. The rule widens through its existing kernel parameter, as FlowMetricsModuleLayoutArchUnitTest already does with a Contracts pattern, but only by the named pattern ModuleRules.ForecastingsPublishedOutlook (CompletionOutlook, its nested cases and ForecastRow), never all of Forecasting.Contracts, whose ports (IItemForecastReader, IForecastService) stay out of reach of any Domain; a fixture row proves that. Both Promises Domain tests use it: PromisesLayoutArchUnitTest and PromisesModuleBoundariesArchUnitTest. Rejected: (b) moving the outlook into Promises.Application, because the date rule would leave the Domain for a service; whole-Contracts widening, because it would let a Domain type hold a port. S4 adds the upper-item blend inside Forecasting, so it needs no further rule change; if an S4 reader in another module's Domain reads the outlook, it uses the same named pattern.
```

##### Constraints

None.

##### Reuse

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs\:1

CreateNew

```text
No owner: the date rule lives in DeliveryCompletionForecast, ItemForecast.LeafUnitsWithoutForecast, AggregatedWhenForecast and Delivery; none can own it for items of every level (design 15). Placed in Forecasting Contracts because its readers (Promises, Models.Delivery, Models.Forecast.ItemForecast) sit outside Forecasting
```

CompletionOutlookUsesOnlyForecastingDomainArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs\:1

CreateNew

```text
Follows the Tests/Architecture rules; no rule guards the outlook today
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:7

Extend

```text
Owns Delivery state; HasRemainingWork, CalculateMetrics, LeafUnitsWithoutForecast read the outlook
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:7

Extend

```text
Existing forecast rows; CanBeForecast, LikelihoodOn, LeafUnitsWithoutForecast route through the outlook
```

AggregatedWhenForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/AggregatedWhenForecast\.cs\:3

Extend

```text
Existing aggregated forecast; built by Combine only for display
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:13

Extend

```text
Existing projector; asks the outlook instead of CanBeForecast
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:20

Extend

```text
The one list of what each context publishes; ForecastingModuleBoundariesArchUnitTest exempts its published types from the Application rule, so registering the outlook here is how other contexts may read it
```

DeliveryContents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:9

Extend

```text
Existing owner of what a Delivery holds and the reasons its forecast is missing (touched by the S3 prefactoring); it reads the outlook instead of LeafUnitsWithoutForecast
```

DeliveryMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:7

Extend

```text
Existing owner of a Delivery's date and likelihood from its items' forecasts; it reads CompletionOutlook (Blend, then Combine for display)
```

ModuleRules

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:15

Extend

```text
Owns DomainReachesOnlyTheKernelAndTheBaseLibrary and its kernel parameter, which FlowMetricsModuleLayoutArchUnitTest already widens with a Contracts pattern; it gains one named pattern, ForecastingsPublishedOutlook, matching exactly Lighthouse.Backend.Modules.Forecasting.Contracts.CompletionOutlook (with its nested cases) and ForecastRow
```

PromisesLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:18

Extend

```text
ThePromisesDomain_ReachesOnlyTheSharedKernelAndTheBaseLibrary passes kernel: KernelRules.TheModels plus ForecastingsPublishedOutlook; a made-up Promises Domain type reaching another Forecasting Contracts type (IItemForecastReader) still fails, as a new fixture row
```

PromisesModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Its same-named Domain test passes the same widened kernel
```

##### Impact

published value type

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs\:1

Changed

```text
New published type of Forecasting; registered in ContextContractsMembership.PublishedInPlace
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs\:1

Changed

```text
New transitive rule
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:7

Changed

```text
Date from the outlook; a Feature without Work Items now stops it
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:7

Changed

```text
Reasons named; day-0 row no longer read
```

domain value

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/AggregatedWhenForecast\.cs\:3

Changed

```text
Combine called on display only
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:13

Changed

```text
Same values except the DD16 change
```

architecture rule data

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:20

Changed

```text
PublishedInPlace gains InPlace("CompletionOutlook", "Forecasting", Seed) and a Closure entry for each type its public signature names (its row and reason types)
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs\:9

Changed

```text
Reasons come from the outlook: a Feature without Work Items and a Team without a forecast are both named; other Deliveries unchanged
```

domain service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:7

Changed

```text
Date and likelihoods unchanged where every part has a forecast; no date with named reasons otherwise; a done Feature without children counts as nothing left
```

architecture rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:15

Changed

```text
New named pattern; the rule and every other caller unchanged
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:18

Changed

```text
Promises Domain may read the outlook and nothing else from Forecasting
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:36

Changed

```text
Same rule as the layout test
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
CompletionOutlook and every type its signature names depend on nothing outside Forecasting's Contracts and Domain, the Models value types they name and the base library, transitively: no Application, Adapters, Entity Framework or other module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CompletionOutlookUsesOnlyForecastingDomainArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~CompletionOutlookUsesOnlyForecastingDomainArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/ItemProgress\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemOutlook\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/Feature\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Delivery\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/OutlookDates\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ComonotonicCompletionDistribution\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesUnitTestPlacementTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~UpperItemDatesAndProgressTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/UpperUnitFeatureList.datesAndProgress.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyOwnersReadFeatureWorkArchUnitTest|FullyQualifiedName~OnlyItemOutlookDecidesAnItemsDateArchUnitTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/UpperUnitFeatureList.test.tsx src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyOwnersReadFeatureWorkArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyItemOutlookDecidesAnItemsDateArchUnitTest\.cs

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with Changes on level 3 and Epics on level 2: refresh and forecast the Teams, then read the level-3 unit's items and the level-2 unit's items through the unit services, and a Delivery holding an Epic whose Team has no Throughput: CH-1 with 4 Epics (3 Done, the fourth with all Work Items finished but open), CH-2 with no Epics, CH-3 whose Epics sit with a Team that has no forecast
```

```text
CH-1 shows 3 of 4 Epics and the date today; CH-2 shows - progress and an outlookReasons entry ItemHasNoChildren with count 1; CH-3 shows 0 of 3 Epics and an outlookReasons entry TeamHasNoForecast with count 1 and the Team name, teamsWithoutForecast still holding that name; the same Epic gives the same reasons on its level-2 row and on the Delivery chip; a Change's date equals the date of blending all Epics beneath it directly; no default size appears above the place right above the Teams; level-2 progress still counts Work Items; on the unit page dates, reasons and progress arrive with the rows
```

```text
An upper item with no per-Team work shows finished or 100 %, progress counts Work Items above level 2, a reason is missing from outlookReasons, is not grouped, or names a unit the reader may not see, the Delivery chip and the item row give different reasons for one Epic, or a level-3 date differs from the directly blended one
```

##### Promises

P6

P7

#### Prefactoring

```text
L1 stubs, one refactor(work-items) commit before the oracle RED: WorkItems/Domain/ItemProgress.cs (done, total) and one progress pair on FeatureDto and FeatureListRowDto filled from today's FeatureWork sums, and the outlook reason field empty. Follow-up it eases: S4 fills them for upper items from the level below and the blended outlook. Per file: Feature.cs, FeatureDto.cs, FeatureListRowDto.cs not-applicable (one type each); UpperUnitFeatureList.tsx and FeatureProgressIndicator.tsx not-applicable (one component with its own props and constants); CompletionOutlook.cs created by S3; ItemProgress.cs and the architecture test new
```

```text
Level-2 progress per Team, the feature list columns and the progress bar as today
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureDtoTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/UpperUnitFeatureList.test.tsx src/components/Common/FeatureListDataGrid/FeatureProgressIndicator.test.tsx
```

#### Records

##### Decisions

```text
ONE item-level outlook builder: static pure ItemOutlook in Modules/Forecasting/Contracts (published language beside CompletionOutlook; reads only the kernel types Feature and ItemForecast). ItemOutlook.Of(feature, forecast) is today's DeliveryCompletionForecast.OutlookOf rule: a Team with remaining Work Items adds its row or, when ItemForecast.LeafUnitsWithoutForecast names it, its TeamHasNoForecast reason; a Team with nothing left adds nothing; an open Feature with no Work Items and no default size adds ItemHasNoWorkItems. ItemOutlook.OfAll blends the outlooks of many items (Delivery). ItemOutlook.OfUpper(itemId, isDone, childOutlooks) is the blend one level up: done without children is NothingLeft, open without children is NoForecast(ItemHasNoChildren), otherwise the Blend of the children's outlooks; there is no default size above the place right above the Teams.
```

```text
Callers, all through ItemOutlook and nothing else: FeatureDto, FeatureListRowDto and the Delivery chip (DeliveryWithLikelihoodDto, DeliveryMetrics) read reasons and the date from it; Promises.Domain reaches it through the named pattern ModuleRules.ForecastingsPublishedOutlook, which gains ItemOutlook; the upper-item blend runs inside Forecasting.Application (UpperItemOutlooks behind IUpperItemOutlookReader in Contracts), bottom-up level by level, reading children through IFeatureWorkReader (WorkItems Contracts, which Forecasting.Application already reads); the item DTO builders ask that reader for the outlook of upper items. ItemForecast.LeafUnitsWithoutForecast and CanBeForecast stay the single Team-level primitive in the kernel (used by LikelihoodOn, StartOf, DependencyFacts and by ItemOutlook itself); ItemOutlook adds no second copy of the Team rule. DeliveryCompletionForecast.OutlookOf (both overloads) and its Blended helper are deleted; DeliveryCompletionForecast keeps Build and the per-Team carrier and calls ItemOutlook. ContributingRows and RowsFor do not exist in the code today, so nothing is left to delete.
```

```text
Wire shape: FeatureDto, FeatureListRowDto and DeliveryWithLikelihoodDto gain outlookReasons: List<OutlookReasonDto> beside teamsWithoutForecast, which stays and is the TeamHasNoForecast subset by name. OutlookReasonDto is {kind: closed string TeamHasNoForecast | ItemHasNoWorkItems | ItemHasNoChildren, count: int, names: string[]}; one entry per kind; count is the number of distinct subjects; names holds the unit names the reader may read (UnitNames) for TeamHasNoForecast and is empty for the two item kinds; a unit the reader may not see counts but is not named. One mapper OutlookReasonDto.Of(reasons, unitNames) serves all three DTOs. The Cannot forecast chip (FeatureLikelihoodChip, DeliveriesChips) renders every group in its tooltip in the organization's terminology, on every level. Progress is ItemProgress (done, total) of the items one level below, shown as - when none; Features with Team work keep their Work Item sums.
```

```text
A Team with nothing left adds no reason. Craft changes ItemForecast.LeafUnitsWithoutForecast so a zero-run row of a Team with no remaining Work Items, beside a sibling Team with work, is not named: a Team is named only when it has remaining Work Items and no honest row. The invariant law stays unnarrowed and ItemOutlook keeps delegating to this one primitive. Rejected: narrowing the law to rows where work remains, because it would leave two answers to one question.
```

```text
Outlook to dates has one owner: OutlookDates (public static) in Forecasting.Contracts, with Build, DatesOf and the per-Team carrier moved from Promises.Domain DeliveryCompletionForecast, which is deleted, and ComonotonicCompletionDistribution moved beside it as an internal type. OutlookDates reads only the kernel (Feature, ItemForecast, WhenForecast, CompletionHistogram) and other Contracts, which the Contracts rule allows. Promises.Domain (DeliveryMetrics) and Forecasting.Application (UpperItemOutlooks) and API.DTO.UpperItemFacts call it; Promises reaches it through ModuleRules.ForecastingsPublishedOutlook, which gains typeof(OutlookDates). OutlookDates stays out of CompletionOutlookUsesOnlyForecastingDomain's signature list because it reads kernel types by design. API.DTO reaches no Promises or WorkItems Domain type: UpperItemOutlook carries done and total as plain integers and the DTO pair is filled from them, so the ItemProgress reachers list adds nothing.
```

```text
The place right above the Teams is asked of the structure, never of a level id: StructureRead.IsRightAboveTheLeaf(LevelId) answers through LevelPosition.IsRightAboveTheLeaf for a built structure, and NotMigrated, which already stands for the two-level world, answers it for the legacy upper level. UpperItemOutlooks and every other consumer call it and branch on no LevelId (no LevelId.Portfolio in Forecasting.Application or API.DTO); StructureRead.Of(null) stays NotMigrated.
```

##### Constraints

None.

##### Reuse

ItemProgress

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/ItemProgress\.cs\:1

CreateNew

```text
No owner: progress is read off FeatureWork in about ten places (design 15); ItemProgress (done, total) of the next level down
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:7

Extend

```text
Stays the one Team-level primitive; LeafUnitsWithoutForecast is corrected so a Team with nothing left is never named, then ItemOutlook calls it instead of repeating the Team rule
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:6

Extend

```text
Feature carries the item facts the outlook and progress read; extended as before
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:9

Extend

```text
Existing DTO; one progress pair and the outlook reason for upper items
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:13

Extend

```text
Existing row DTO; one progress pair without Teams for upper items
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx\:31

Extend

```text
Existing list of an upper unit; Progress and Likely by columns (sketch B2/B4/B5)
```

FeatureProgressIndicator

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:30

Extend

```text
Existing bar; same bar without Team rows, - when 0 of 0
```

CompletionOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs\:1

Reuse

```text
Its Blend already composes outlooks of any number of parts; the upper-item blend is built from it in ItemOutlook and adds no member
```

ItemOutlook

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemOutlook\.cs\:1

CreateNew

```text
Its rule lives in Promises.Domain DeliveryCompletionForecast.OutlookOf, which Forecasting may not read and the shared kernel cannot hold; ItemForecast (kernel, may not reach Forecasting Contracts) and CompletionOutlook (held to plain rows and reasons) cannot own it. The rule moves to Forecasting Contracts as the published pure builder
```

DeliveryMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:8

Extend

```text
Reads its outlook from ItemOutlook.OfAll instead of DeliveryCompletionForecast
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:86

Extend

```text
Gains outlookReasons next to teamsWithoutForecast, both from the delivery outlook
```

OutlookReasonDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs\:1

CreateNew

```text
No DTO carries grouped reasons; one mapper keeps the three DTOs identical
```

IFeatureWorkReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs\:6

Extend

```text
Already the batch read Forecasting.Application uses; gains the children of upper items by ids
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Extend

```text
The one builder of list rows; asks the upper-item outlook reader for upper rows
```

FeatureLikelihoodChip

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx\:1

Extend

```text
Already shows the Cannot forecast chip; its tooltip lists every reason group
```

ModuleRules

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:324

Extend

```text
ForecastingsPublishedOutlook gains ItemOutlook so Promises.Domain may call it
```

IUpperItemOutlookReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:1

CreateNew

```text
IItemForecastReader answers stored simulation rows only; upper items have none, so a separate read port answers their blended outlook
```

UpperItemOutlooks

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:1

CreateNew

```text
Walks children level by level and hands them to ItemOutlook.OfUpper; no existing Forecasting service reads item trees
```

FeatureWorkReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs\:8

Extend

```text
The one implementation of IFeatureWorkReader; gains the children read
```

DeliveriesChips

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx\:1

Extend

```text
Already renders the Delivery Cannot forecast chip from teamsWithoutForecast; renders every reason group
```

Feature

Lighthouse\.Frontend\/src\/models\/Feature\.ts\:1

Extend

```text
The TypeScript Feature model mirrors FeatureDto; gains outlookReasons
```

Delivery

Lighthouse\.Frontend\/src\/models\/Delivery\.ts\:1

Extend

```text
The TypeScript Delivery model mirrors DeliveryWithLikelihoodDto; gains outlookReasons
```

OutlookDates

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/OutlookDates\.cs\:1

CreateNew

```text
The step from an outlook to its dates lives in Promises.Domain, out of reach of Forecasting.Application and the DTOs; no Forecasting owner exists. It moves here from DeliveryCompletionForecast (Build, DatesOf, the per-Team carrier) so Delivery, upper items and the DTOs ask one place
```

ComonotonicCompletionDistribution

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ComonotonicCompletionDistribution\.cs\:1

CreateNew

```text
The combinator moves from Promises.Domain with unchanged behavior; the Promises file is deleted. OutlookDates is its only caller
```

StructureRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs\:1

Extend

```text
Gains IsRightAboveTheLeaf(LevelId): the structure answers through LevelPosition and NotMigrated, the one owner of the legacy two-level world, answers for it; consumers branch on no level id
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Extend

```text
Lists OutlookDates and every other new public Forecasting Contracts type as InPlace Forecasting Seed
```

PromisesMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs\:1

Extend

```text
Drops ComonotonicCompletionDistribution and DeliveryCompletionForecast, which leave Promises.Domain
```

PromisesLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:1

Extend

```text
Drops the two moved types from its Domain list
```

PromisesModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Drops the two moved types from its Domain list
```

PromisesUnitTestPlacementTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesUnitTestPlacementTest\.cs\:1

Extend

```text
Drops the ComonotonicCompletionDistributionTest placement row; the test moves to the Forecasting Contracts tests
```

DeliveryGrainSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs\:1

Extend

```text
Its combinator name points at Forecasting.Contracts.ComonotonicCompletionDistribution
```

DeliveryNamesNoForecastArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs\:1

Extend

```text
Its combinator type reference points at the moved type
```

KernelCatalogueArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs\:1

Extend

```text
The internal kernel type CompletionHistogram gains one reacher, Forecasting.Contracts.ComonotonicCompletionDistribution, replacing the Promises.Domain one; ItemProgress gains no API reacher
```

##### Impact

domain value object

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/ItemProgress\.cs\:1

Changed

```text
New; level 2 reads it from FeatureWork
```

domain value object

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CompletionOutlook\.cs\:1

UnchangedCompatible

```text
Blend and the three outlook cases serve the upper-item blend unchanged
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:6

Changed

```text
Level-2 members unchanged
```

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:9

Changed

```text
Additive fields; level-2 fields unchanged
```

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:13

Changed

```text
Additive; per-Team dictionaries kept for level 2
```

react component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx\:31

Changed

```text
Columns read the new fields
```

react component

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureProgressIndicator\.tsx\:30

Changed

```text
Upper rows show one bar
```

published pure builder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ItemOutlook\.cs\:1

Changed

```text
New; sole decider of an item's outlook
```

domain class

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs\:8

Changed

```text
Outlook read from ItemOutlook.OfAll
```

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:86

Changed

```text
Adds outlookReasons; teamsWithoutForecast unchanged
```

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/OutlookReasonDto\.cs\:1

Changed

```text
New wire type
```

contract port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs\:6

Changed

```text
New children read; its one implementation FeatureWorkReader changes with it, no other implementer
```

forecast kernel

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:7

Changed

```text
LeafUnitsWithoutForecast names only Teams with remaining work; LikelihoodOn, StartOf and DependencyFacts keep their results
```

list builder

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Changed

```text
Fills outlook and progress of upper rows
```

react component

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/FeatureLikelihoodChip\.tsx\:1

Changed

```text
Tooltip lists every reason group
```

react component

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx\:1

Changed

```text
Delivery chip tooltip lists every reason group
```

typescript model

Lighthouse\.Frontend\/src\/models\/Feature\.ts\:1

Changed

```text
Gains outlookReasons
```

typescript model

Lighthouse\.Frontend\/src\/models\/Delivery\.ts\:1

Changed

```text
Gains outlookReasons
```

architecture test rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:324

Changed

```text
Named pattern gains ItemOutlook; whole Contracts stays out of reach
```

contract port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IUpperItemOutlookReader\.cs\:1

Changed

```text
New read port; consumers are the item DTO builders
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs\:1

Changed

```text
New; implements the reader port, registered in the Forecasting module
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs\:8

Changed

```text
Implements the new children read
```

published pure builder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/OutlookDates\.cs\:1

Changed

```text
The step from an outlook to its dates lives in Promises.Domain, out of reach of Forecasting.Application and the DTOs; no Forecasting owner exists. It moves here from DeliveryCompletionForecast (Build, DatesOf, the per-Team carrier) so Delivery, upper items and the DTOs ask one place
```

pure combinator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ComonotonicCompletionDistribution\.cs\:1

Changed

```text
Moves with unchanged behavior from Promises.Domain; OutlookDates is its only caller, so it stays internal
```

contract value

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs\:1

Changed

```text
Gains IsRightAboveTheLeaf(LevelId): the structure answers through LevelPosition and NotMigrated, the one owner of the legacy two-level world, answers for it; consumers branch on no level id
```

architecture catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Changed

```text
Lists OutlookDates and every other new public Forecasting Contracts type as InPlace Forecasting Seed
```

architecture catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs\:1

Changed

```text
Drops ComonotonicCompletionDistribution and DeliveryCompletionForecast, which leave Promises.Domain
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:1

Changed

```text
Drops the two moved types from its Domain list
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
Drops the two moved types from its Domain list
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesUnitTestPlacementTest\.cs\:1

Changed

```text
Drops the ComonotonicCompletionDistributionTest placement row; the test moves to the Forecasting Contracts tests
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs\:1

Changed

```text
Its combinator name points at Forecasting.Contracts.ComonotonicCompletionDistribution
```

architecture test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs\:1

Changed

```text
Its combinator type reference points at the moved type
```

architecture catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs\:1

Changed

```text
The internal kernel type CompletionHistogram gains one reacher, Forecasting.Contracts.ComonotonicCompletionDistribution, replacing the Promises.Domain one; ItemProgress gains no API reacher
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

###### L7

```text
Blending is level independent: for any upper item, the outlook ItemOutlook.OfUpper gives equals the Blend of ItemOutlook.Of over all Features beneath it, for any tree depth, child order and grouping
```

Algebraic

Domain

ItemOutlook

###### Treatment

Broad

###### Generator

```text
Trees of upper items over Features with Team work; each Team with a forecast, a zero-trial row or no row; items open or done; with or without Work Items
```

depth 1\-5\, up to 6 children per item\, up to 4 Teams

seeded\, seed printed on failure

###### Must include

```text
done upper item without children
```

```text
open upper item without children
```

```text
Team without a row
```

5

```text
remove a child, then a level
```

```text
Blend of ItemOutlook.Of over the flattened Features, computed by a plain loop
```

```text
A level-3 item date differs from the date of blending its Features directly
```

###### Evidence

None.

###### L8

```text
The Team rule has one owner: the TeamHasNoForecast ids in ItemOutlook.Of equal ItemForecast.LeafUnitsWithoutForecast for the same work
```

Invariant

Domain

ItemOutlook

###### Treatment

Broad

###### Generator

```text
Features with 0-4 Teams, remaining 0..5, each Team with a forecast, a zero-trial row or no row
```

4 Teams\, remaining up to 5

seeded\, seed printed on failure

###### Must include

```text
Team with remaining work and no row
```

1

```text
drop Teams one at a time
```

```text
ItemForecast.LeafUnitsWithoutForecast on the same inputs
```

```text
a chip names a different Team than teamsWithoutForecast
```

###### Evidence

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
FeatureWork is read only by Work Items, Forecasting and Team metrics; every other reader asks ItemProgress or the outlook (shrinking exception list)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyOwnersReadFeatureWorkArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyOwnersReadFeatureWorkArchUnitTest"
```

###### T6

```text
Only ItemOutlook decides an item's outlook: the item DTOs, FeatureListRows and Promises.Domain build no CompletionOutlook case themselves and do not call ItemForecast.LeafUnitsWithoutForecast, and Promises.Domain reaches Forecasting only through the named published outlook pattern, ItemOutlook included, never IItemForecastReader or IForecastService
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyItemOutlookDecidesAnItemsDateArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyItemOutlookDecidesAnItemsDateArchUnitTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.tsx

Create

None.

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ItemsWithoutParentTest"
pnpm --dir Lighthouse.Frontend test src/pages/Units/Detail/ItemsWithoutParentNote.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.test\.tsx

None.

None.

#### Public oracle

```text
On the in-process SQLite harness with four levels, Epics on level 2, Changes on level 3 and Capabilities on level 4: the Checkout Initiative holds 5 Epics (2 under the Change Portal, 1 under a reference nobody holds, 1 under the Capability Growth only, 1 with no parent); the Digital Program holds the Changes Portal, under Growth, and Archive with no parent; Growth sits on the top level. Read each unit's Feature list through the list service
```

```text
The Initiative lists all 5 Epics with withoutParent 3 (nobody holds one reference, the Growth one is two levels up, one has none); the Program lists its 2 Changes with withoutParent 1 (Archive); the top-level unit carries no count; on the unit page the note reads the count in the organization's terms, shows nothing while the list loads, and one line with a Retry when it cannot load
```

```text
A count other than 3, 1 and none; an Epic missing from the list; the top-level unit shows a count; a parent held two levels up counts as a parent; the Program is counted against the level of the Initiatives instead of its own level above; the note shows 0 while loading or the failure has no Retry
```

##### Promises

P9

#### Prefactoring

```text
L1 stubs, one refactor(levels) commit before the oracle RED: FeatureListDto.WithoutParent (int, null when unknown) answered null, IFeatureList.withoutParent optional in the zod model, and Feature.HasParentIn(references) answering true, so the oracle RED is the semantic count and not a missing member. Follow-up it eases: S5 fills the count from the references held on the next level up. Per file: FeatureListDto.cs, FeatureListRead.cs, FeatureList.ts one type each, not-applicable; Feature.cs holds one type, not-applicable; ItemsWithoutParentNote.tsx is new.
```

```text
The Feature list answer, its rows and the held-elsewhere note as today
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureListServiceTest|FullyQualifiedName~FeatureListRowsTest"
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/ItemsHeldElsewhereNote.test.tsx
```

#### Records

##### Decisions

```text
Count rule: an item has a parent when its parent reference is non-empty and an item held by a unit on the level directly above the item's unit holds that reference. The level above is asked of StructureRead.LevelAbove (positions, no level id; none for the top level, then no count and no note). The count covers the readable items of the unit and hides none of them from the list. It rides the Feature list answer as withoutParent, so the note shares the list's loading and failure look: nothing while loading, never 0, one line with a Retry when the list cannot load. Levels 3 and above read the tracker's own parent and a unit keeps its own override as the refresh already does; levels 1 and 2 keep today's connection defaults. Nothing of the connection mapping changes: its per-level parent-source default is outside this slice.
```

```text
Rights: the count is of the unit's own readable items against every item held on the level above, by design. A parent exists whatever the reader may see of it, so an item whose parent sits in a unit the reader cannot read has a parent and is not counted. The count discloses only a number of the reader's own items; it names no holder and no parent. No readability filter belongs in ReferencesHeldOn.
```

```text
Placement: the level above is decided by the unit read, never by persistence of Features. IUnitReader (OrganisationSetup Contracts) gains LevelAboveUnit(upperUnitId) answering a named outcome, NoLevelAbove, UnitNotFound or Level(LevelId), never null. UnitReader takes IOrganisationStructureQuery as a required constructor argument and answers through the unit's level and StructureRead.LevelAbove (positions, none at the top); the ServicePortHarness registration passes it as test support. FeatureListOwners keeps its one-argument constructor and only delegates to the unit read; FeatureListService asks owners.LevelAboveUnit, passes the level to IFeatureListReader.ReferencesHeldOn(level, references), and counts through Feature.HasParentIn, with no new constructor parameter. The Feature adapter reads no structure. Cost: one structure read per upper-unit list read, a few level rows through a scoped query, not cached and not measured; accepted. Rejected: editing the three oracle files that construct FeatureListOwners; an eighth service parameter.
```

##### Constraints

None.

##### Reuse

FeatureListDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:9

Extend

```text
Gains withoutParent beside heldElsewhere: the count of the unit's readable items with no parent on the next level up, absent when the unit has no level above
```

FeatureListRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs\:8

Extend

```text
Carries the count from the service to the rows builder
```

FeatureListService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:1

Extend

```text
Asks FeatureListOwners for the level above the unit and the reader for the references held there, counts through Feature.HasParentIn; its constructor stays at its present parameters
```

IFeatureListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Extend

```text
Gains the references among the given ones that an item held by a unit on the given level holds; it takes the level, never a unit, and reads no structure
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Implements ReferencesHeldOn(level, references) as one query over Features and their holders next to ParentsOf; it takes no structure query in its constructor
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Extend

```text
Copies the count into the answer
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:6

Extend

```text
Owns the decision about its own data: HasParentIn(references) is true when its parent reference is non-empty and among the references held on the next level up
```

StructureRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs\:1

Extend

```text
Gains LevelAbove(LevelId), answered through LevelPosition and nothing when the level is the top; NotMigrated answers for the legacy two-level world
```

ItemsWithoutParentNote

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.tsx\:1

CreateNew

```text
Follows ItemsHeldElsewhereNote as an info note with the same look and retry props; it shows nothing while the list loads, never 0, one line with Retry when it cannot load, and the count in the organization's words otherwise
```

IFeatureList

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:45

Extend

```text
Gains withoutParent mirroring the DTO
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx\:31

Extend

```text
Mounts the note beside ItemsHeldElsewhereNote and passes the list's look and refetch
```

FeatureListOwners

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs\:6

Extend

```text
Keeps its one-argument constructor and gains LevelAboveUnit, which only delegates to the unit read
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Extend

```text
The one unit read the list owners already hold; the level above a unit is a fact about the unit and the structure, so it belongs here
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Extend

```text
Implements LevelAboveUnit with the structure query as a required constructor argument
```

##### Impact

wire dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:9

Changed

```text
Gains withoutParent beside heldElsewhere: the count of the unit's readable items with no parent on the next level up, absent when the unit has no level above
```

read model

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/FeatureListRead\.cs\:8

Changed

```text
Carries the count from the service to the rows builder
```

application service

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:1

Changed

```text
Asks FeatureListOwners for the level above the unit and the reader for the references held there, counts through Feature.HasParentIn
```

read port

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Changed

```text
Gains ReferencesHeldOn(level, references); the unit-taking variant the first craft added is removed
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Implements ReferencesHeldOn(level, references); the optional IOrganisationStructureQuery in its constructor goes
```

list builder

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:13

Changed

```text
Copies the count into the answer
```

domain entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:6

Changed

```text
Owns the decision about its own data: HasParentIn(references) is true when its parent reference is non-empty and among the references held on the next level up
```

contract value

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/StructureRead\.cs\:1

Changed

```text
Gains LevelAbove(LevelId), answered through LevelPosition and nothing when the level is the top; NotMigrated answers for the legacy two-level world
```

react component

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/ItemsWithoutParentNote\.tsx\:1

Changed

```text
Follows ItemsHeldElsewhereNote as an info note with the same look and retry props; it shows nothing while the list loads, never 0, one line with Retry when it cannot load, and the count in the organization's words otherwise
```

typescript model

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:45

Changed

```text
Gains withoutParent mirroring the DTO
```

react component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitFeatureList\.tsx\:31

Changed

```text
Mounts the note beside ItemsHeldElsewhereNote and passes the list's look and refetch
```

application collaborator

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListOwners\.cs\:6

Changed

```text
Gains LevelAboveUnit delegating to IUnitReader; every constructor call stays valid
```

contract port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Changed

```text
Gains LevelAboveUnit and its outcome type; its one implementation UnitReader changes with it, test doubles of IUnitReader gain the member
```

persistence adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:7

Changed

```text
Constructor gains the structure query; its registration and ServicePortHarness pass it
```

##### Agreement

Feature list answer withoutParent

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:9

Producer

Migrated

```text
Additive optional field; old readers ignore it
```

Feature list answer withoutParent

Lighthouse\.Frontend\/src\/models\/FeatureList\.ts\:45

Consumer

Migrated

```text
Zod model gains the optional field; absent reads as no note
```

##### Not applicable

architectural_tests

```text
Count rule is a Feature decision tested by its law and the oracle; no new dependency or ownership law: the note only reads the list answer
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

###### L9

```text
For any items and any set of references held on the next level up, the count without a parent equals the number of items whose parent reference is empty or not in that set; it never exceeds the item count and an item with a held parent is never counted
```

Invariant

Domain

Feature

###### Treatment

Broad

###### Generator

```text
Lists of items with parent reference empty, held on the next level, held on another level, or unheld; sets of held references
```

up to 40 items\, up to 10 held references

seeded\, seed printed on failure

###### Must include

```text
empty parent reference
```

```text
parent held two levels up only
```

1

```text
drop items one at a time
```

```text
Plain filter over the same items against the held set
```

```text
an item whose parent sits on the wrong level, or has none, is missing from the count
```

###### Evidence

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
