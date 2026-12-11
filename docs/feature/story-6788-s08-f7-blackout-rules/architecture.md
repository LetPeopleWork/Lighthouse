# Architecture brief: story\-6788\-s08\-f7\-blackout\-rules

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Entity owns its rule. BlackoutPeriod gets a public constructor (DateOnly start, DateOnly end, string description) that throws ArgumentException "Start date must be on or before end date." when start is after end. RecurringBlackoutRule gets a public constructor (IEnumerable<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description) that checks, first failure wins, in this order: no weekday -> "Select at least one weekday for the rule to repeat on."; interval below 1 -> "Repeat interval must be at least 1 week."; end set and before start -> "End date must be on or after the start date." Texts byte for byte as today. Both types stay in Lighthouse.Backend.Models; no new type, no new file, no shared DateRange or WeeklyRecurrence value object (the two date texts differ on purpose; WeeklyRecurrence stays the static class Refinement also uses).
```

#### D2

```text
Change method Become(replacement) on each entity copies the replacement values into the existing instance (the rule copies the weekday list into a new list). Services keep orchestration only. Create: build the entity through the constructor, add, save, publish. Update: build the replacement through the constructor FIRST, then find the id, then Become, save, publish. So an invalid body for an unknown id stays 400 (ArgumentException), never 404 (KeyNotFoundException). ValidateDateRange and Validate leave the services. RecurringBlackoutRuleDto.ToEntity calls the constructor, so Create refuses in the same order as today. ExpandToBlackoutDays builds its one-day periods through the constructor (start equals end, always valid).
```

#### D3

```text
Error carrier: the constructors throw ArgumentException; BlackoutPeriodsController and RecurringBlackoutRulesController already catch ArgumentException and return BadRequest(ex.Message); KeyNotFoundException stays 404. No controller, route, DTO, response shape, status or message changes. Domain event BlackoutConfigurationChanged, stores, TableOwnership and KernelCatalogue rows stay.
```

#### D4

```text
Persistence carrier: EF materialises both entities through a private parameterless constructor and private setters, so a stored row that breaks a rule (written before the check or restored from a backup) still loads; no load path refuses it. Weekdays stays List<DayOfWeek> because of the JSON value converter, so Add on the list after build stays an open bypass, as in the code today. Id keeps its public setter (IEntity, stores and tests use it). No property, owned type or column is added or renamed: the model snapshot and migrations stay unchanged.
```

#### D5

```text
Sequencing so each slice stays releasable and compiles: slices 1 and 2 keep a public parameterless constructor and public setters, so no existing test needs an edit. Slice 3 makes the parameterless constructor private and every setter except Id private, and migrates the object-initializer sites in the tests to the constructors. Slice 3 runs after Story 6384 (now done; its test files are free).
```

#### D6

```text
Checker mapping. No formal model (Quint, TLA+, Agda not used): the claims are total pure functions of their arguments with no shared state, no multi-step protocol, no concurrency or crash window and no progress claim, so a state checker has no state to explore; liveness is not applicable for the same reason. Each claim is checked by a seeded generated property test (broad laws) or native examples (finite laws) in NUnit, with an independent expected value. Type strength: C# constructor refusal centralises construction; it is not a proof. Representable invalid states after slice 3: reflection, a Weekdays list mutated after build, and EF materialisation of stored rows. Code-fact was not run (instruction); facts come from grep and file reads.
```

#### D7

```text
Context map: Organisation set-up; blackout calendars are instance-wide, not Team or Portfolio scoped; no new term, context, edge or domain event; no UI surface; no usage-data event (nothing user-facing is added). Rejected: shared DateRange value object (texts differ, owned type risks column names); WeeklyRecurrence value object (clashes with the static class); Result/Try return (controllers already map the exception); a validator class (the thing being removed).
```

### Constraints

#### K1

```text
Behaviour-free: same route, status, message bytes, order of checks, DTO, table and column. No schema change, no migration. No rule or list is loosened.
```

#### K2

```text
Bounds of the validated inputs, unchanged: a period is valid when Start <= End (same day allowed; no minimum or maximum date beyond DateOnly). A rule is valid with at least one weekday (any order, duplicates not refused, no upper bound on the count), IntervalWeeks >= 1 with no upper bound (an int), End null (open ended) or End >= Start (same day allowed). Description has no length bound and is not checked. The constructors take non-null arguments; a null weekdays value is a caller error as today (the DTO marks Weekdays JsonRequired).
```

#### K3

```text
Out of scope and unchanged: a stored rule with IntervalWeeks 0 still divides by zero in WeeklyRecurrence when a weekday matches; the frontend, CLI and MCP; where the entities live. The brief names three rule checks, the code has four (end before start is the fourth); all four stay.
```

#### K4

```text
Test rules: oracles resolve not-yet-existing constructors and Become through reflection so they compile before the craft and fail on an assertion; no nWave tags; no host started by a new test; shared files this story must not edit: ADR-291, brief.md, ARCHITECTURE.md (host edits at finalize), KernelCatalogue, TableOwnership, OrganisationSetupMembership, ModelsPatternRoles, HostUsersStillToMove.
```

### Reuse

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:8

Reuse

```text
Precedent in this module for an entity whose constructor refuses an invalid value; the pattern is copied, no code is shared.
```

WeeklyRecurrence

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/WeeklyRecurrence\.cs\:7

Reuse

```text
Static matcher used by ExpandToBlackoutDays and by Refinement; stays as it is. It decides matching, not validity.
```

ArgumentException

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs\:36

Reuse

```text
Both controllers already catch ArgumentException and return BadRequest(ex.Message); the constructors throw into this path, so no controller edit.
```

### Impact

None.

### Agreement

Refusal contract\: ArgumentException with the exact message becomes HTTP 400 with that message as body

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:44

Producer

Migrated

```text
The throw moves from the service into the BlackoutPeriod constructor; same type, same text, same position in the Create and Update flow.
```

Refusal contract\: ArgumentException with the exact message becomes HTTP 400 with that message as body

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:69

Producer

Migrated

```text
The three checks move from the service into the RecurringBlackoutRule constructor, reached through RecurringBlackoutRuleDto.ToEntity on Create and through the replacement on Update; order weekday, interval, end kept.
```

Refusal contract\: ArgumentException with the exact message becomes HTTP 400 with that message as body

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs\:36

Consumer

UnchangedCompatible

```text
Catches ArgumentException on Create (line 36) and Update (line 56) and returns BadRequest(ex.Message); KeyNotFoundException stays 404.
```

Refusal contract\: ArgumentException with the exact message becomes HTTP 400 with that message as body

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RecurringBlackoutRulesController\.cs\:36

Consumer

UnchangedCompatible

```text
Same catch on Create (line 36) and Update (line 56); no edit.
```

Persistence contract\: LighthouseAppContext maps BlackoutPeriod and RecurringBlackoutRule to plain columns\, Weekdays as JSON text

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:688

Consumer

UnchangedCompatible

```text
Mapping is by property; private setters and a private parameterless constructor need no mapping change. Risk: EF could pick the public constructor for BlackoutPeriod because its parameters match property names; the slice 3 stored-row load test falsifies it, and the existing persistence test runs in slices 1 and 2.
```

Wire shape\: GET and POST responses serialise the public getters of both entities and DTOs

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRuleDto\.cs\:53

Producer

UnchangedCompatible

```text
Getters unchanged; ToEntity changes its body only. No consumer deserialises into the entities (grep finds none).
```

Test construction contract\: tests build entities with object initializers

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs\:121

Consumer

Migrated

```text
Slice 3 migrates 102 object-initializer sites in 27 test files to the constructors. One row, ExpandToBlackoutDays_EmptyWeekdays_YieldsNoDays, builds a state the constructor refuses; it must build that stored state through a route that does not widen the production API (a row loaded through the SQLite harness, or reflection inside the test).
```

### Not applicable

None.

### Boundaries

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs

Extend

```text
Add the public constructor (DateOnly start, DateOnly end, string description) that refuses start after end, and Become(replacement). Keep the public parameterless constructor and public setters until slice 3.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs

Extend

```text
Create builds through the constructor; Update builds the replacement first, then finds the id, then Become. Remove ValidateDateRange.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensions\.cs

Extend

```text
ExpandToBlackoutDays builds its one-day periods through the new constructor.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutPeriodRefusesInvalidRangeTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutPeriodRefusesInvalidRangeTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutPeriodServiceTest|FullyQualifiedName~BlackoutPeriodsControllerTest|FullyQualifiedName~RecurringBlackoutRuleExtensionsTest|FullyQualifiedName~BlackoutDaysExtensionsTest|FullyQualifiedName~RecurringBlackoutRulePersistenceTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Build a BlackoutPeriod through its public constructor (DateOnly, DateOnly, string), found by reflection so the file compiles before the craft: generated pairs, a start one day after the end, the same day, and the extremes; then call BlackoutPeriodService.Create and Update (stores mocked) with a start after the end, and Update with that body for an id no store holds.
```

```text
Start after End throws ArgumentException whose Message is exactly "Start date must be on or before end date."; the same day and Start before End return a period holding the given Start, End and Description. Service Create and Update with a bad range throw that same ArgumentException, save nothing and publish nothing; Update with a bad body for an unknown id throws that ArgumentException (400), not KeyNotFoundException, and never asks the store for the id.
```

```text
Change > to >= in the constructor and the same-day row fails; look the id up before building the replacement and the unknown-id row fails; edit the message text and the text rows fail. Today the constructor rows fail on the assertion that the constructor exists; the service text and order rows pass today and guard the move.
```

##### Promises

P1

P3

#### Prefactoring

```text
No structural move; each touched file (BlackoutPeriod.cs, BlackoutPeriodService.cs, RecurringBlackoutRuleExtensions.cs) holds one type. Follow-up change it would make easier: none.
```

```text
Existing period service, controller and extension tests stay green and unedited
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutPeriodServiceTest"
```

#### Records

##### Decisions

```text
Delivers: a blackout period refuses a start after its end when it is built; Create and Update delegate to it and answer the same 400 text as today. RED today: the constructor rows fail on an assertion (the reflection lookup finds no such constructor), no compile error. The service rows (exact text, and unknown id with a bad body is 400) pass today on purpose: the existing period service tests pin only the exception type, not the text or the check-before-lookup order, so these rows pin what the move must keep. Order of checks, stated exactly: Create refuses before the store is touched; Update refuses before the id is looked up. Existing service and controller refusal tests stay unchanged and green. Layers: domain BlackoutPeriod (legal states Start <= End; operations construct, Become), application service (success, ArgumentException refusal, KeyNotFoundException), adapter controller (200/201, 400 text, 404), persistence (rows load as stored).
```

##### Constraints

None.

##### Reuse

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs\:3

Extend

```text
The entity is the one owner of the range rule; a validator class or a DateRange value object would be a second owner.
```

BlackoutPeriodService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:8

Extend

```text
Keeps orchestration (find, save, publish); loses ValidateDateRange.
```

ExpandToBlackoutDays

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensions\.cs\:22

Extend

```text
Only the construction of the one-day period changes.
```

##### Impact

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs\:3

Changed

```text
New constructor and Become.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:44

Changed

```text
Create and Update delegate; ValidateDateRange removed.
```

domain\-extension

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensions\.cs\:22

Changed

```text
Builds one-day periods through the constructor.
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs\:36

UnchangedCompatible

```text
Catches ArgumentException as before.
```

store

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IBlackoutPeriodStore\.cs\:1

UnchangedCompatible

```text
Port signature unchanged; entities are still public-setter compatible in this slice.
```

persistence\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:688

UnchangedCompatible

```text
Mapping by property; no column change.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:169

UnchangedCompatible

```text
Object initializers still compile (public parameterless constructor kept); refusal tests stay unedited.
```

##### Agreement

None.

##### Not applicable

architectural_tests

```text
No dependency, boundary or ownership law is reachable: no type is added, moved or renamed, no ratchet, catalogue or module list changes, and the entity gains no dependency. The ownership move itself is checked by the oracle (the service rows fail if a check is left or reordered).
```

contract_tests

```text
Producer and consumer of the refusal ship in one deployable and change in one commit; the wire status and text are covered by the existing controller tests and the oracle service rows.
```

##### Boundaries

```text
BlackoutPeriod public constructor and Become (entity), IBlackoutPeriodService.Create/Update reached from BlackoutPeriodsController
```

###### Driven ports

```text
IBlackoutPeriodStore (FindById, Add, Save)
```

```text
IDomainEventDispatcher (BlackoutConfigurationChanged)
```

```text
Controller -> service -> entity and store ports; the entity depends on nothing; no entity knows a service or a controller.
```

###### Failures

####### B1

```text
Create or Update with Start after End
```

Refusal

```text
HTTP 400, body "Start date must be on or before end date.", nothing saved, no event
```

####### B2

```text
Update with a valid body for an unknown id
```

Refusal

```text
HTTP 404, KeyNotFoundException text "Blackout period with id {id} not found." unchanged
```

##### Observations

```text
Outcome of building a BlackoutPeriod from (start, end, description): the period holding the three values, or an ArgumentException with its message
```

BlackoutPeriod \| ArgumentException\(Message\)

```text
Id, and which caller built it (service, expansion, test)
```

```text
Outcome of service Create or Update for a bad range: exception type and message, whether the store was asked for the id, saved, or the event published
```

ArgumentException\(Message\) \| KeyNotFoundException \| BlackoutPeriod\, plus store and event call counts

```text
Whether the refusal came from the constructor or from a check left in the service
```

##### Equality

construction outcome

```text
Two outcomes are equal when both refuse with the same message, or both succeed with equal Start, End and Description; Id is ignored.
```

##### Constructors

BlackoutPeriod

\(DateOnly start\, DateOnly end\, string description\) \-\> BlackoutPeriod\; throws ArgumentException when start \> end

Become

void Become\(BlackoutPeriod replacement\)\; copies Start\, End\, Description\; never refuses

##### Laws

###### L1

```text
For every pair of dates and any description, building a BlackoutPeriod throws ArgumentException with message "Start date must be on or before end date." exactly when start is later than end, and otherwise returns a period whose Start, End and Description equal the arguments.
```

Invariant

Domain

BlackoutPeriod

###### Treatment

Broad

###### Generator

```text
DateOnly pairs: a case tag from {StartAfterEnd, SameDay, StartBeforeEnd} first, then dates built to satisfy it, over the whole DateOnly range; descriptions empty or short ASCII
```

200 cases per run

fixed seed in the test\, printed on failure so a failing pair replays

###### Must include

```text
same day; end one day before start; DateOnly.MinValue and DateOnly.MaxValue as either bound; empty description
```

single call\, no sequence

```text
seeded generator without a library: on a failure retry the same case with the gap between the dates halved until it stops failing and report the smallest failing pair
```

```text
Expected outcome follows from the case tag the generator chose, not from comparing the two dates with the production operator
```

```text
Replace > with >= (same-day row), < or an inverted test (every row), or a changed message text
```

###### Evidence

None.

###### L2

```text
Service Create and Update refuse a start after the end with the entity text, save nothing and publish nothing; Update checks the body before it looks the id up, so a bad body for an unknown id is ArgumentException, not KeyNotFoundException.
```

Refinement

Application

BlackoutPeriodService

###### Treatment

Finite

###### Cases

```text
Create with start after end: ArgumentException with the exact text, Save and PublishAsync never called
```

```text
Update with start after end for an existing id: ArgumentException with the exact text, stored period unchanged
```

```text
Update with start after end for an id no store holds: ArgumentException with the exact text, FindById never called
```

```text
Finite: three inputs decide the outcome; the domain range is covered by the broad law.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:169

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:243

###### L3

```text
ExpandToBlackoutDays yields one period per matching day, each with Start equal to End equal to that day and the rule description, exactly as before.
```

Algebraic

Domain

RecurringBlackoutRuleExtensions

###### Treatment

Finite

###### Cases

```text
existing rows of RecurringBlackoutRuleExtensionsTest and BlackoutDaysExtensionsTest stay green and unedited
```

```text
Finite: the existing 37 rows already pin it; this slice changes only how the one-day periods are built.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs\:1

##### Refuted

None.

##### Claims

###### C1

```text
No BlackoutPeriod built through its public constructor has Start after End
```

```text
An inverted range would reach the calendar and the forecast shift as a blackout
```

BlackoutPeriod

```text
Any two DateOnly values and a string
```

BlackoutPeriod\(DateOnly\, DateOnly\, string\)

BlackoutPeriodService\.Create and Update\; ExpandToBlackoutDays

```text
POST and PUT /api/v1/blackout-periods answer 400 with the text; the oracle observes the ArgumentException message
```

```text
Until slice 3 the public parameterless constructor and public setters still build any value; stored rows, reflection and EF materialisation build any value after slice 3 too
```

##### States

Admitted

```text
Start <= End, including the same day
```

BlackoutPeriod

Excluded

```text
Start > End through the public constructor
```

BlackoutPeriod

Admitted

```text
A stored row with Start > End (written before the check or restored from a backup) loads as stored
```

storage\; operator restore

Unknown

```text
Which constructor EF picks for BlackoutPeriod when a public one has parameters matching property names
```

crafter\; falsified by the existing persistence tests here and the stored\-row load row of slice 3

##### Models

None.

##### Closure

```text
BlackoutPeriod constructor refusal
```

Safety

Pass

DesignedNotBuilt

```text
Single decision point in the constructor; the broad law and its falsifier exercise it when the host runs the oracle; no formal model needed (pure total function).
```

###### Evidence

None.

```text
valid periods can be built
```

Inhabitation

Pass

DesignedNotBuilt

```text
Any Start <= End is admitted; same-day and extreme dates are generated.
```

###### Evidence

None.

```text
input to public observation
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> service Create/Update -> constructor -> ArgumentException -> BlackoutPeriodsController catch -> 400 body, all existing symbols; no new producer.
```

###### Evidence

None.

```text
progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: a synchronous total function with no waiting, retry or background step.
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption: only the API writes blackout rows. Negated: a backup restore brings an inverted range.
```

```text
The row loads and every read of the calendar answers
```

```text
The row is invalid in the calendar until an operator edits it
```

```text
Load, startup or the calendar read refuses or crashes
```

```text
Stored invalid rows stay possible; the load path never refuses them
```

BlackoutPeriod EF materialisation \(slice 3 row\)

###### Y2

Bypass

```text
Public parameterless constructor and public setters remain until slice 3
```

```text
Existing tests compile and stay green
```

```text
A caller can still build an inverted range in code
```

```text
The API path accepts an inverted range
```

```text
Closed by slice 3
```

slice 3

###### Y3

Stressor

```text
Second stressor set: the lookup is moved before the replacement is built (a tidy-up reorder)
```

```text
400 before 404
```

```text
none
```

```text
KeyNotFoundException for a bad body with an unknown id
```

```text
None once the unknown-id row exists; walked, not executed
```

BlackoutPeriodService\.Update

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs

Extend

```text
Add the public constructor (IEnumerable<DayOfWeek>, int, DateOnly, DateOnly?, string) with the three checks in order, and Become(replacement) that copies the weekday list. Keep the public parameterless constructor and public setters until slice 3.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRuleDto\.cs

Extend

```text
ToEntity builds through the constructor.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs

Extend

```text
Create uses ToEntity; Update builds the replacement from the DTO first, then finds the id, then Become. Remove Validate.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleRefusesInvalidRecurrenceTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RecurringBlackoutRuleRefusesInvalidRecurrenceTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RecurringBlackoutRuleServiceTest|FullyQualifiedName~RecurringBlackoutRulesControllerTest|FullyQualifiedName~RecurringBlackoutRuleDtoTest|FullyQualifiedName~RecurringBlackoutRulePersistenceTest|FullyQualifiedName~RecurringBlackoutRulesLifecycleIntegrationTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Build a RecurringBlackoutRule through its public constructor (IEnumerable<DayOfWeek>, int, DateOnly, DateOnly?, string), found by reflection: generated inputs built from a case tag (valid, no weekday, interval below one, end before start, and their combinations), the same-day end, an open end and interval one; then call RecurringBlackoutRuleService.Update (store mocked) with an end before the start for an id no store holds.
```

```text
The first failing check wins in this order and throws ArgumentException with its exact message: no weekday gives "Select at least one weekday for the rule to repeat on."; else interval below one gives "Repeat interval must be at least 1 week."; else an end before the start gives "End date must be on or after the start date."; no weekday together with interval 0 gives the weekday message. A valid input returns a rule holding the arguments, with the weekday list copied (changing the caller list later does not change the rule); end equal to start and a null end are accepted. Service Update with a bad body for an unknown id throws that ArgumentException (400), FindById never called, nothing saved or published.
```

```text
Swap two checks and the combination rows fail; use > for the end check and the same-day end row fails; keep the caller list by reference and the copy row fails; look the id up first and the unknown-id row fails. Today the constructor rows fail on the assertion that the constructor exists; the service Update end-before-start row passes today and guards the move.
```

##### Promises

P2

P3

#### Prefactoring

```text
No structural move; each touched file (RecurringBlackoutRule.cs, RecurringBlackoutRuleDto.cs, RecurringBlackoutRuleService.cs) holds one type. Follow-up change it would make easier: none.
```

```text
Existing rule service, controller and DTO tests stay green and unedited
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RecurringBlackoutRuleServiceTest"
```

#### Records

##### Decisions

```text
Delivers: a recurring blackout rule refuses no weekday, an interval below one week and an end before the start when it is built or changed; Create (through the DTO) and Update answer the same 400 text as today. RED today: constructor rows fail on an assertion (reflection finds no such constructor), not on a compile error. Order of checks, stated exactly: weekday, interval, end; the first failure wins; Create refuses before the store is touched; Update refuses before the id is looked up (400 before 404). The existing rule service tests already pin the single-defect texts on Create and the weekday text on Update; the oracle adds what they do not pin: the combinations (order), the end text on Update, the weekday copy, and the constructor itself. Existing service and controller tests stay unedited and green. Layers: domain RecurringBlackoutRule (legal states: at least one weekday, interval >= 1, end null or >= start; operations construct, Become), application service, adapter controller and DTO ToEntity, persistence (stored rows load as stored).
```

##### Constraints

None.

##### Reuse

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs\:3

Extend

```text
The entity is the one owner of the recurrence rule; the service Validate is the duplicate that goes.
```

ToEntity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRuleDto\.cs\:53

Extend

```text
The one DTO-to-entity builder; it calls the constructor.
```

RecurringBlackoutRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:8

Extend

```text
Keeps orchestration; loses Validate.
```

##### Impact

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs\:3

Changed

```text
New constructor and Become.
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRuleDto\.cs\:53

Changed

```text
ToEntity builds through the constructor.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:69

Changed

```text
Create and Update delegate; Validate removed.
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RecurringBlackoutRulesController\.cs\:36

UnchangedCompatible

```text
Catches ArgumentException as before.
```

domain\-extension

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensions\.cs\:22

UnchangedCompatible

```text
Changed in slice 1; reads the rule values only.
```

persistence\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:693

UnchangedCompatible

```text
Mapping by property, Weekdays by JSON converter; no column change.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:77

UnchangedCompatible

```text
Object initializers still compile (public parameterless constructor kept); refusal tests stay unedited.
```

##### Agreement

None.

##### Not applicable

architectural_tests

```text
No dependency, boundary or ownership law is reachable: no type is added, moved or renamed, no ratchet, catalogue or module list changes, and the entity gains no dependency.
```

contract_tests

```text
Producer and consumer of the refusal ship in one deployable and change in one commit; the wire status and text are covered by the existing controller tests, the lifecycle integration test and the oracle service row.
```

##### Boundaries

```text
RecurringBlackoutRule public constructor and Become (entity), RecurringBlackoutRuleDto.ToEntity, IRecurringBlackoutRuleService.Create/Update reached from RecurringBlackoutRulesController
```

###### Driven ports

```text
IRecurringBlackoutRuleStore (FindById, Add, Save)
```

```text
IDomainEventDispatcher (BlackoutConfigurationChanged)
```

```text
Controller -> service -> DTO and entity, store ports; the entity depends on nothing; the DTO depends on the entity as today.
```

###### Failures

####### B3

```text
Create or Update with no weekday, interval below one, or end before start
```

Refusal

```text
HTTP 400 with the first failing check text; nothing saved, no event
```

####### B4

```text
Update with a valid body for an unknown id
```

Refusal

```text
HTTP 404, text "Recurring blackout rule with id {id} not found." unchanged
```

##### Observations

```text
Outcome of building a RecurringBlackoutRule from (weekdays, intervalWeeks, start, end, description): the rule holding the values, or an ArgumentException with its message
```

RecurringBlackoutRule \| ArgumentException\(Message\)

```text
Id; which of several simultaneous defects exist (only the first is reported); which caller built it
```

```text
Outcome of service Create or Update for an invalid body: exception type and message, whether the store was asked for the id, saved, or the event published
```

ArgumentException\(Message\) \| KeyNotFoundException \| RecurringBlackoutRuleDto\, plus store and event call counts

```text
Whether the refusal came from the constructor or from a check left in the service
```

##### Equality

construction outcome

```text
Two outcomes are equal when both refuse with the same message, or both succeed with the same weekday sequence, IntervalWeeks, Start, End and Description; Id is ignored; list identity is ignored.
```

##### Constructors

RecurringBlackoutRule

\(IEnumerable\<DayOfWeek\> weekdays\, int intervalWeeks\, DateOnly start\, DateOnly\? end\, string description\) \-\> RecurringBlackoutRule\; throws ArgumentException\: no weekday\, then interval \< 1\, then end \< start

Become

void Become\(RecurringBlackoutRule replacement\)\; copies Weekdays \(new list\)\, IntervalWeeks\, Start\, End\, Description\; never refuses

##### Laws

###### L4

```text
For every combination of weekdays (empty or non-empty), interval, start and end, building a RecurringBlackoutRule throws ArgumentException with the message of the FIRST failing check in the order weekday, interval, end, and otherwise returns a rule holding the arguments with a copied weekday list.
```

Invariant

Domain

RecurringBlackoutRule

###### Treatment

Broad

###### Generator

```text
A defect set from the closed sum {none, NoWeekday, BadInterval, EndBeforeStart} subsets chosen first; then weekdays (1 to 7 distinct days, any order, or empty), interval (1 to 520 when valid; 0 and negative down to -520 when bad), start over the DateOnly range, end null, equal to start, or after start when valid and before start when bad
```

300 cases per run

fixed seed in the test\, printed on failure so a failing input replays

###### Must include

```text
empty weekdays with interval 0; interval 0 with end before start; all three defects at once; interval exactly 1; end equal to start; null end; a list the caller mutates after the call
```

single call\, no sequence

```text
seeded generator without a library: on a failure drop defects one at a time, then weekdays and the interval magnitude toward their smallest, and report the smallest failing input
```

```text
The expected message follows from the defect subset the generator chose (first listed defect in the rule order), not from re-running the production checks
```

```text
Swap two checks; change >= to > on the interval; use > for the end check; store the caller list by reference
```

###### Evidence

None.

###### L5

```text
Service Create and Update refuse an invalid rule with the entity text, save nothing and publish nothing; Update checks the body before it looks the id up, so an invalid body for an unknown id is ArgumentException, not KeyNotFoundException.
```

Refinement

Application

RecurringBlackoutRuleService

###### Treatment

Finite

###### Cases

```text
Create with no weekday, with interval 0 and with end before start: the three texts, Add and Save never called
```

```text
Update with an invalid body: ArgumentException, FindById never called
```

```text
Update with end before start for an id no store holds: ArgumentException with the end text, not KeyNotFoundException
```

```text
Finite: the first two are pinned by the existing service tests; the third is the only new row and the domain combinations are covered by the broad law.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:77

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:153

###### L6

```text
RecurringBlackoutRuleDto.ToEntity copies every field into the rule and now refuses what the constructor refuses; the DTO round trip (entity to DTO to entity) keeps all fields.
```

RoundTrip

Adapter

RecurringBlackoutRuleDto

###### Treatment

Finite

###### Cases

```text
existing rows of RecurringBlackoutRuleDtoTest stay green and unedited
```

```text
Finite: existing rows pin the field copy; the refusal is covered by the broad law through the same constructor.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleDtoTest\.cs\:1

##### Refuted

None.

##### Claims

###### C2

```text
No RecurringBlackoutRule built through its public constructor has no weekday, an interval below one, or an end before its start
```

```text
An empty or non-advancing rule would reach the calendar; interval below one would divide by zero in WeeklyRecurrence
```

RecurringBlackoutRule

```text
Any weekday sequence, any int, two DateOnly values (end optional), a string
```

RecurringBlackoutRule\(IEnumerable\<DayOfWeek\>\, int\, DateOnly\, DateOnly\?\, string\)

RecurringBlackoutRuleDto\.ToEntity\; RecurringBlackoutRuleService\.Create and Update

```text
POST and PUT /api/v1/recurring-blackout-rules answer 400 with the text; the oracle observes the ArgumentException message
```

```text
Until slice 3 the public parameterless constructor and public setters still build any value; Weekdays list mutation after build, stored rows, reflection and EF materialisation build any value after slice 3 too
```

##### States

Admitted

```text
At least one weekday, IntervalWeeks >= 1, End null or >= Start
```

RecurringBlackoutRule

Excluded

```text
No weekday, interval below one, or end before start through the public constructor
```

RecurringBlackoutRule

Admitted

```text
A stored rule that breaks a check, including IntervalWeeks 0, loads as stored (zero interval stays out of scope)
```

storage\; operator restore

Unknown

```text
Which constructor EF picks for RecurringBlackoutRule (the IEnumerable weekdays parameter does not match the List property type, so the parameterless one is expected)
```

crafter\; existing persistence test and slice 3 stored\-row load row

##### Models

None.

##### Closure

```text
RecurringBlackoutRule constructor refusal
```

Safety

Pass

DesignedNotBuilt

```text
Single decision point in the constructor with the three checks in order; the broad law and its falsifiers exercise it when the host runs the oracle; no formal model needed.
```

###### Evidence

None.

```text
valid rules can be built
```

Inhabitation

Pass

DesignedNotBuilt

```text
Valid case tag generates all weekday subsets, interval one, open and same-day ends.
```

###### Evidence

None.

```text
input to public observation
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> ToEntity or replacement -> constructor -> ArgumentException -> RecurringBlackoutRulesController catch -> 400 body, all existing symbols.
```

###### Evidence

None.

```text
progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: a synchronous total function with no waiting, retry or background step.
```

###### Evidence

None.

##### Risks

###### Y4

Stressor

```text
Assumption: the three checks cannot all fail together. Negated: a body with empty weekdays, interval 0 and end before start.
```

```text
Exactly one message, the weekday one
```

```text
none
```

```text
A different message or a message list
```

```text
Only the first defect is reported, as today
```

RecurringBlackoutRule

###### Y5

Bypass

```text
Public parameterless constructor and public setters remain until slice 3; Weekdays is a mutable List
```

```text
Existing tests compile
```

```text
Code can still build or mutate an invalid rule
```

```text
The API path accepts an invalid rule
```

```text
Setters closed in slice 3; the Weekdays list stays mutable (converter needs List)
```

slice 3\; EF mapping

###### Y6

Stressor

```text
Second stressor set: a stored rule with IntervalWeeks 0 is expanded
```

```text
Behaviour as today
```

```text
Division by zero when a weekday matches
```

```text
Any change in this story
```

```text
Out of scope by the brief; no row known
```

maintainer \(separate fix\, not blocking\)

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs

Extend

```text
Start, End and Description get private setters; the parameterless constructor becomes private (EF only). Id keeps its public setter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs

Extend

```text
Weekdays, IntervalWeeks, Start, End and Description get private setters; the parameterless constructor becomes private (EF only). Id keeps its public setter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BlackoutDaysExtensionsTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementCalendarTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/RecurringBlackoutRulePersistenceTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleDtoTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreWithoutUnreadableCredentialsTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreStopsWhenNoStoredCredentialCanBeReadTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearWhileTheDatabaseIsOpenTest\.cs

Extend

```text
Migrate the object-initializer sites of BlackoutPeriod and RecurringBlackoutRule to the public constructors (mechanical; same values; Id set by its public setter where a test needs it).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutEntitiesAreClosedTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~RecurringBlackoutRulePersistenceTest|FullyQualifiedName~BlackoutPeriodServiceTest|FullyQualifiedName~RecurringBlackoutRuleServiceTest|FullyQualifiedName~RecurringBlackoutRuleExtensionsTest|FullyQualifiedName~BlackoutDaysExtensionsTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

None.

None.

#### Public oracle

```text
Read the public surface of BlackoutPeriod and RecurringBlackoutRule by reflection (setters of Start, End, Description, Weekdays, IntervalWeeks; public constructors); then insert one stored period with Start after End and one stored rule with no weekday, IntervalWeeks 0 and End before Start straight into the SQLite database of a ServicePortHarness, and load both through a new scope of the same harness.
```

```text
No public setter exists for any of those properties and no public parameterless constructor exists on either type (each type has the one public constructor of its slice); both stored rows load without an exception and hold exactly the stored values. Id still has its public setter.
```

```text
Re-add a public setter or a public parameterless constructor and the surface rows fail; let EF choose the validating constructor, or add a check on load, and the stored-row row fails. The surface rows fail today (public setters); the stored-row row passes today and guards slices 1 and 2.
```

##### Promises

P1

P2

P3

#### Prefactoring

```text
No structural move. BlackoutPeriod.cs and RecurringBlackoutRule.cs each hold one type: not-applicable. Of the 27 test files, six hold more than one declared type (TeamControllerTest, the three Restore* acceptance tests, BlackoutStoresParityOnBothProvidersTests, RefinementCalendarTest); this slice edits only construction lines in them and moves no type, so a split is not in scope here. Follow-up change it would make easier: none.
```

```text
Every migrated row keeps its assertions and passes with the same values
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~RecurringBlackoutRuleExtensionsTest|FullyQualifiedName~BlackoutDaysExtensionsTest"
```

#### Records

##### Decisions

```text
Delivers: nothing can change the values of a stored blackout past the constructor checks: both entities close their setters and their parameterless constructor, and every test that built one with an object initializer builds it through the constructor. Counts, from grep on this worktree: 102 object-initializer sites (new BlackoutPeriod or new RecurringBlackoutRule followed by a brace or end of line) in 27 test files, all under Lighthouse.Backend.Tests; none in production beyond the three already migrated in slices 1 and 2; no other project. The compiler is the final census: a missed site fails the build. One test row builds a state the constructor refuses: RecurringBlackoutRuleExtensionsTest ExpandToBlackoutDays_EmptyWeekdays_YieldsNoDays (empty weekdays); it must build that stored state by loading a row (SQLite harness) or by reflection inside the test, never by widening the production API. RED today: the surface rows fail on an assertion (public setters exist). No column-shape row is added: NoPendingModelChangesTest and the examiner probe ef-model-unchanged already fail on any model difference, so a second check would repeat them. Nothing is loosened: the public constructors of slices 1 and 2 stay the only public way to build a value. Run after Story 6384 (finished); do not edit the oracle files of slices 1 and 2.
```

##### Constraints

None.

##### Reuse

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs\:3

Extend

```text
Same owner as slice 1; closes its setters.
```

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs\:3

Extend

```text
Same owner as slice 2; closes its setters.
```

ServicePortHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:28

Reuse

```text
In-process SQLite harness for the stored-row load rows; no host, no container.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BlackoutDaysExtensionsTest\.cs\:12

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs\:16

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:69

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:20

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs\:189

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementCalendarTest\.cs\:59

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1211

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs\:39

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:40

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/RecurringBlackoutRulePersistenceTest\.cs\:41

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:643

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:713

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs\:28

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:57

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:88

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

RecurringBlackoutRule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleDtoTest\.cs\:14

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:198

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:138

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:185

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:184

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:123

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:666

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:60

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:19

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreWithoutUnreadableCredentialsTest\.cs\:199

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreStopsWhenNoStoredCredentialCanBeReadTest\.cs\:152

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

BlackoutPeriod

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearWhileTheDatabaseIsOpenTest\.cs\:138

Extend

```text
Test that builds the entity: its construction sites move to the public constructor; assertions stay.
```

##### Impact

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/BlackoutPeriod\.cs\:3

Changed

```text
Setters and parameterless constructor closed.
```

entity

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRule\.cs\:3

Changed

```text
Setters and parameterless constructor closed.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:44

UnchangedCompatible

```text
Already builds through the constructor and calls Become after slice 1.
```

application\-service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:69

UnchangedCompatible

```text
Already builds through the constructor and calls Become after slice 2.
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RecurringBlackoutRuleDto\.cs\:53

UnchangedCompatible

```text
ToEntity already calls the constructor after slice 2; the DTO from-entity constructor only reads.
```

persistence\-mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:688

UnchangedCompatible

```text
EF sets private setters by reflection; no mapping change, no migration.
```

production\-readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensions\.cs\:22

UnchangedCompatible

```text
Reads values and builds through the constructor (slice 1).
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BlackoutDaysExtensionsTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/RecurringBlackoutRuleExtensionsTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementCalendarTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/RecurringBlackoutRulePersistenceTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/RecurringBlackoutRuleDtoTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesChartOverlayIntegrationTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreWithoutUnreadableCredentialsTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreStopsWhenNoStoredCredentialCanBeReadTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

test\-site

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearWhileTheDatabaseIsOpenTest\.cs\:1

Migrated

```text
Object initializers of the two entities become constructor calls.
```

##### Agreement

None.

##### Not applicable

contract_tests

```text
Producer and consumer ship in one deployable and change in one commit; the wire status and text are covered by the existing controller tests, and the stored-row load is an in-process adapter row of the oracle.
```

##### Boundaries

```text
Public surface of BlackoutPeriod and RecurringBlackoutRule (constructors, properties); IBlackoutPeriodStore and IRecurringBlackoutRuleStore load path through LighthouseAppContext
```

###### Driven ports

```text
SQLite database (EF Core materialisation)
```

```text
Entities depend on nothing; EF materialises them by reflection through the private parameterless constructor; services and tests reach them only through the public constructor and Become.
```

###### Failures

####### B5

```text
A stored row that breaks a rule is loaded
```

Refusal

```text
Not refused: the row loads with the stored values (same as today)
```

##### Observations

```text
Public settability and constructors of the two entities (reflection)
```

list of properties with a public setter\; list of public constructors with parameter types

```text
Setters reachable only by reflection or EF materialisation; whether a caller mutates the Weekdays list
```

```text
Result of loading a stored row that breaks a rule
```

entity holding the stored values \| exception

```text
Which constructor EF used, if the values are right
```

##### Equality

loaded row

```text
A loaded entity equals the stored row when every column value equals the property value (Weekdays by sequence); Id equal.
```

##### Constructors

None.

##### Laws

###### L7

```text
Neither entity has a public setter for any property except Id and no public parameterless constructor; the only public ways to build a value are the constructors of slices 1 and 2.
```

Invariant

Domain

BlackoutPeriod\; RecurringBlackoutRule

###### Treatment

Finite

###### Cases

```text
BlackoutPeriod: Start, End, Description have no public setter; no public parameterless constructor
```

```text
RecurringBlackoutRule: Weekdays, IntervalWeeks, Start, End, Description have no public setter; no public parameterless constructor
```

```text
Id keeps its public setter
```

```text
Finite: a closed list of five and three properties; reflection over the public surface is exhaustive for it.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

###### L8

```text
A stored row that breaks a rule loads as stored: the load path neither refuses it nor repairs it.
```

Refinement

Adapter

LighthouseAppContext mapping

###### Treatment

Finite

###### Cases

```text
Period with Start after End loads with both dates as stored
```

```text
Rule with empty weekdays, IntervalWeeks 0 and End before Start loads with all values as stored
```

```text
Finite: two stored shapes, one per entity; the broad laws of slices 1 and 2 cover the constructors.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

###### L9

```text
Migrated test sites build the same values as before: every migrated row keeps its assertions and passes unedited apart from construction.
```

Refinement

Application

tests that build blackouts

###### Treatment

NoTest

```text
No new test: the 27 migrated files are their own evidence; their existing assertions must pass on the same values. Falsifier: a migrated site that changes a value fails its own assertion.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
After slice 3 no code path except the constructors, Become, EF materialisation, reflection and list mutation of Weekdays can set a blackout value
```

```text
A caller could set an inverted range or a non-advancing rule after the check and so skip the refusal
```

BlackoutPeriod\; RecurringBlackoutRule

```text
Public constructors, Become, EF load of stored rows
```

BlackoutPeriod\(DateOnly\, DateOnly\, string\)\; RecurringBlackoutRule\(IEnumerable\<DayOfWeek\>\, int\, DateOnly\, DateOnly\?\, string\)

services\, DTO ToEntity\, ExpandToBlackoutDays\, stores\, tests

```text
The oracle reflection rows; POST and PUT on both routes still answer 400 with the same text
```

```text
Reflection; Weekdays.Add on the exposed List (converter needs List); EF materialisation of stored rows; Id setter
```

##### States

Admitted

```text
Only values built through the constructors or loaded from storage
```

BlackoutPeriod\; RecurringBlackoutRule

Excluded

```text
A public setter or a public parameterless constructor on either entity
```

BlackoutPeriod\; RecurringBlackoutRule

Unknown

```text
Weekdays list mutated after build (open bypass, as in the code today)
```

maintainer\; changing the carrier would touch the EF mapping

##### Models

None.

##### Closure

```text
setter closure
```

Safety

Pass

DesignedNotBuilt

```text
C# access modifiers enforced by the compiler on typed paths; the reflection rows fail if one is re-opened; bypasses listed in the claim stay open.
```

###### Evidence

None.

```text
valid values can still be built and stored rows loaded
```

Inhabitation

Pass

DesignedNotBuilt

```text
Public constructors of slices 1 and 2 build every valid value; EF load row covers stored values.
```

###### Evidence

None.

```text
input to public observation
```

PublicReachability

Pass

DesignedNotBuilt

```text
Same path as slices 1 and 2; Become is the only mutator the services call.
```

###### Evidence

None.

```text
progress
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: access modifiers and a synchronous load; no waiting or background step.
```

###### Evidence

None.

##### Risks

###### Y7

Stressor

```text
Assumption: EF uses the private parameterless constructor. Negated: EF binds the public constructor whose parameters match property names.
```

```text
A stored invalid row loads
```

```text
none
```

```text
A refusal or exception while loading
```

```text
The stored-row row fails if it happens; the crafter then names the parameterless constructor for EF in the model configuration (no schema change)
```

crafter\; LighthouseAppContext mapping

###### Y8

Bypass

```text
Reflection, Weekdays.Add, Id setter, EF materialisation
```

```text
The API path refuses invalid values
```

```text
In-process code with reflection can set values
```

```text
Any production code path doing so
```

```text
Open and unchanged; not hidden by this story
```

maintainer

###### Y9

Stressor

```text
Second stressor set: a migrated test site silently changes a value (default Description, IntervalWeeks default 1)
```

```text
Each migrated row asserts the same outcome
```

```text
none
```

```text
A weaker assertion to make a row pass
```

```text
Reviewer reads the diff of the 27 files; the rows are their own evidence
```

crafter\; whole\-candidate review

##### Architectural tests

###### T1

```text
Ownership law: only the constructors, Become and EF materialisation set a blackout value; no public setter and no public parameterless constructor on BlackoutPeriod or RecurringBlackoutRule.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/BlackoutEntitiesAreClosedTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~BlackoutEntitiesAreClosedTest"
```

##### Contract tests

None.

## ADRs

None.
