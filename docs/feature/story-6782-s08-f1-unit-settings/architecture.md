# Architecture brief: story\-6782\-s08\-f1\-unit\-settings

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Three setting rules move from API/Helpers into Models as sealed value objects: StalenessThresholds, StateMappings, CycleTimeDefinitions. Each has a private constructor, Taking(...) that refuses a bad value, and Stored(...) that never refuses. The unit takes only a built value. Owner of each rule: the value object. The three validators go; their cases move to value tests.
```

#### D2

```text
Order of refusals stays decided in one place: TeamSettingsChecks and PortfolioSettingsChecks (the sequencer). Each step is either build a value (throws) or ask a connection policy (returns an ObjectResult), in today order. Team: baseline (unchanged, controller) -> StateMappings.Taking -> refinement -> throughput -> StalenessThresholds.Taking -> OwnerSettingRefusals -> rule sets -> CycleTimeDefinitions.Taking (premium only). Portfolio: baseline -> StateMappings.Taking -> StalenessThresholds.Taking -> blocked rule set -> OwnerSettingRefusals. The validate route checks none of the three. The sequencer cannot go because policies sit between value steps.
```

#### D3

```text
The sequencer returns a named outcome: the refusal ObjectResult, or the built values (TeamSettingsBuilt, PortfolioSettingsBuilt) that the unit then takes. Nothing is built twice. The built values carry only what the slice that adds them needs; a later slice extends the record.
```

#### D4

```text
Refusal carriers: InvalidValueException (one text) and InvalidValuesException (list of texts, today order) in Models, both thrown by Taking. InvalidValueExceptionFilter in API/Filters, registered beside DeliveryArchivedExceptionFilter, answers BadRequest with the plain text or the list: byte for byte today body. Slice 1 creates the pair and the filter; slices 2 and 3 reuse them. A throw escapes the controller action, so the wire answer is observed through the filter, and existing controller-level rows that read a returned BadRequest move to read the thrown exception or the filter answer.
```

#### D5

```text
Forgiveness is a named input, not hidden state. StateMappings.Taking(sent, listsAsSent, waitStates, held) and CycleTimeDefinitions.Taking(sent, listsAsSent, held) take held = the stored unit values (null on create), and judge only what this save adds or changes, as today. Lists with several errors collect every error in today order and throw once. Stored(...) builds a value from a stored row without any refusal; loading, listing and charting never refuse.
```

#### D6

```text
EF and schema: columns, JSON converters and DTOs unchanged; the value objects are not mapped by EF. The unit keeps its stored members and gains read members (Staleness, Mappings, CycleTimes) built with Stored, plus TakeStaleness, TakeStateMappings, TakeCycleTimes. StalenessPolicy.For(owner) reads owner.Staleness. No migration.
```

#### D7

```text
Out of this Story and left as they are: RuleSetValidation, OwnerSettingRefusals, ThroughputHistoryValidator, RefinementSettingsValidator, the baseline check. Whether rule sets and the throughput window leave the Story for good is an open question to the maintainer; this design takes no decision on it.
```

#### D8

```text
Formal checking: Quint covers the order claim (first failing step answers, no later step runs) on design/refusal-order.qnt. No model for the value rules themselves: they are stateless total functions with no protocol, concurrency or crash window, covered by finite boundary rows in the oracles. Liveness: no claim, every step is a bounded synchronous function. TLA+ and Agda not needed. Property-based testing: not used, finite boundary rows per the repository test rule.
```

#### D9

```text
Paradigm object_oriented (nw-code-design-oo): each rule has one cohesive owner (the value object), the unit is told the value (TakeX), no decision about one value data sits in a controller or an application service. The sequencer is connection policy plus ordering, not a decision about one value. Stated break: Taking takes the sent DTO lists as boundary input, and the values expose read-only lists because the unit and the charts read them.
```

### Constraints

#### K1

```text
Staleness bounds: each of the two fields is an int, inclusive 0 to 365 days; outside is refused; the time-in-state field is judged first, then the blocked field. Stored rows are not bounded: Stored accepts any int. Same as today, neither narrower nor wider.
```

#### K2

```text
Every route, status, text, body shape (plain text or list of texts), order of refusals, stored row, column and DTO stays. A stored bad unit keeps being forgiven where it is today. A free license ignores the sent cycle times and keeps the stored list, and cycle times are not checked without a premium license.
```

#### K3

```text
No new input bound: the DTO lists (mappings, states, cycle times, wait states) have no length bound today and none is added. A Portfolio gets no refinement, throughput or cycle-time check; POST Teams/validate checks none of the three.
```

#### K4

```text
Slice order S1, S2, S3 as in the product graph: S1 brings the exception pair, the filter and the built-values carrier; S2 and S3 extend them. Not run beside Story 6783: both edit TeamSettingsChecks.cs.
```

#### K5

```text
Test substrate: NUnit 4.6 on Lighthouse.Backend.Tests, in-process controller and filter calls, no host, no container, finite boundary rows. The oracle author reads .claude/skills/test-writing/SKILL.md and references/backend.md first.
```

### Reuse

DeliveryArchivedExceptionFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/DeliveryArchivedExceptionFilter\.cs\:13

Reuse

```text
Pattern and registration site (Program.cs:299) for the new filter; not extended: it answers a different exception with a different body.
```

StateCategoryLists

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateCategoryLists\.cs\:1

Reuse

```text
Already the one owner of reading category lists and mappings; StateMappings and CycleTimeDefinitions read lists through it, no second reader.
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:1

Reuse

```text
Connection policy; stays in its place in the order.
```

RuleSetValidation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs\:20

Reuse

```text
Asks the connection; not a fact about the value; unchanged.
```

ThroughputHistoryValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs\:9

Reuse

```text
Out of the Story; unchanged.
```

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producer and consumer of the 400 body change in the same deployable and the same commit; the body is unchanged and each slice primary oracle observes it. No persisted data changes shape: reading the existing columns with Stored is observed by each slice.
```

### Boundaries

```text
Create and edit actions of the four controllers (TeamsController.CreateTeam, TeamController.UpdateTeam, PortfoliosController.CreatePortfolio, PortfolioController.UpdatePortfolio), plus InvalidValueExceptionFilter.OnException for the wire answer
```

#### Driven ports

```text
IUnitReader (stored unit), license service, OwnerSettingRefusals, RuleSetValidation: unchanged
```

```text
API/Helpers sequencer -> Models value objects and exceptions; API/Filters filter -> Models exceptions; Models depends on nothing in API. The unit and StalenessPolicy depend on the value objects only.
```

#### Failures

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

Admitted

```text
A staleness pair with both fields 0 to 365; mappings and cycle times the rules accept; any stored row, built with Stored
```

Models value objects

Excluded

```text
A staleness pair outside 0 to 365, mappings the rules refuse, cycle times the rules refuse, built with Taking
```

Models value objects

Unknown

```text
Writers of the unit settings beyond the four controllers and DemoDataFactory: grep found none (no import, restore or sync writer); the ints keep public setters for EF and DemoDataFactory
```

crafter\: grep the writers again before craft closes

### Models

Quint

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

##### Properties

firstRefusalWins

Invariant

```text
The answer is the lowest failing step, or accepted when none fails
```

TeamSettingsChecks\.RefusalOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:19

noStepAfterTheAnswer

Invariant

```text
No step after the answering step has run
```

TeamSettingsChecks\.RefusalOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:19

##### Atoms

Action

step

TeamSettingsChecks\.RefusalOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:19

```text
one check of the sequencer
```

Constant

order

TeamSettingsChecks\.RefusalOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:19

None.

##### Assumptions

```text
Seven fixed steps in the Team order; each step independently fails or not; a failing step answers and no later step runs
```

##### Mutants

###### N1

```text
Order [3,0,1,2,4,5,6]: staleness runs before the state mappings
```

###### Kills

firstRefusalWins

### Closure

None.

### Risks

#### Y1

Bypass

```text
The ints on Team and Portfolio stay settable (EF, DemoDataFactory) and Stored never refuses, so a bad value can still enter through a stored row or a direct setter
```

```text
Stored bad rows load, list and chart; a save of them is forgiven as today
```

```text
A stored bad value stays readable
```

```text
A controller save that builds a refused value without refusing
```

```text
Direct setter writes are not blocked by types; only the four controllers and DemoDataFactory write, checked by grep
```

crafter\: grep writers of the settings at craft close

#### Y2

SinglePointOfFailure

```text
The sequencer decides the order; moving one step changes which refusal wins
```

```text
First refusal as today
```

```text
None
```

```text
A different first refusal when several settings are wrong
```

```text
Order is modelled in refusal-order.qnt and observed by oracle rows that pair two errors
```

acceptance designer\: pairing rows

#### Y3

Stressor

```text
Negated assumption: the stored unit exists on edit. An edit of an unknown Team has a null stored unit
```

```text
Checks run with nothing forgiven, the 404 follows them
```

```text
None
```

```text
A 404 before a value refusal
```

```text
None: held is null and the 404 stays after the checks
```

acceptance designer

#### Y4

Stressor

```text
Second stressor set: a stored row holds a value the rules now refuse (400 days, repeated mapping name, end before start), or the same bad value is sent back unchanged
```

```text
Load, list and chart; unchanged save passes where forgiven today
```

```text
None
```

```text
A refusal of an unchanged stored mapping or cycle time, or a throw while loading
```

```text
Staleness has no forgiveness today, so a stored 400 is refused on save and stays loadable
```

acceptance designer

### Architectural tests

#### T1

```text
Every Models type this Story adds has a catalogue row owned by OrganisationSetup; the catalogue list is compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StalenessThresholds\.cs

Create

```text
New value object: two day counts, Taking refuses outside 0 to 365 with today two texts in today order, Stored never refuses.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValueException\.cs

Create

```text
New refusal carrier with the one text.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValuesException\.cs

Create

```text
New refusal carrier with the list of texts; used by S2 and S3.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs

Create

```text
New filter: BadRequest with the plain text or the list, byte for byte today body.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs

Create

```text
New outcome record carrying the built values the sequencer returns for a Team; S2 and S3 add members.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs

Create

```text
New outcome record for a Portfolio; S2 adds the mappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs

Extend

```text
Gains Staleness read member (Stored) and TakeStaleness; the two int columns and the Team and Portfolio overrides stay.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Staleness\/StalenessPolicy\.cs

Extend

```text
For(owner) reads owner.Staleness instead of the two ints.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs

Extend

```text
The staleness step builds the value in the same position and returns the built values or the refusal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs

Extend

```text
Same for a Portfolio.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
The sync takes the built staleness instead of the two DTO ints.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
Same for a Portfolio.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
Passes the built values from the sequencer to the sync.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
Same on create.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
Same for a Portfolio edit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
Same for a Portfolio create.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registers InvalidValueExceptionFilter beside DeliveryArchivedExceptionFilter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs

Extend

```text
File is deleted: the rule lives in StalenessThresholds.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Catalogue rows for the new Models types (owner OrganisationSetup).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsPatternRoles\.cs

Extend

```text
Only if an ArchUnit pattern names Models types by name; otherwise unchanged compatible.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

Extend

```text
Staleness rows that read a returned BadRequest now read the thrown exception or the filter answer; same observation, same texts.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

Extend

```text
Same for a Portfolio.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs

Extend

```text
Calls the sync with the built values.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
Calls the sync with the built values.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StalenessThresholdsRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~StalenessThresholdsRefusalTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~TeamCreateChecksSettingsTest|FullyQualifiedName~PortfolioCreateChecksSettingsTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call UpdateTeam, CreateTeam, UpdatePortfolio and CreatePortfolio with a DTO whose staleness is 366, -1, or whose blocked staleness is 366, -1; with both fields bad; with a bad staleness and a refused state mapping; with 0 and 365; then pass the thrown exception to InvalidValueExceptionFilter. Separately load a stored Team and Portfolio holding 400 days and read StalenessPolicy.For(unit).
```

```text
BadRequest 400 with the plain text Staleness threshold must be between 0 and 365 days. (or Blocked staleness threshold must be between 0 and 365 days.), time-in-state first when both are bad; the state mapping list answers when a mapping is also refused; 0 and 365 are accepted; the stored 400 loads and the policy reads 400.
```

```text
Build the staleness value before the state mapping step: a body with both errors answers the staleness text. Or let Taking accept 366: the 366 row is accepted. Or make Stored refuse: the stored 400 row throws on load.
```

##### Promises

P1

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

StalenessThresholdValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs\:5

Replace

```text
The rule (0 to 365, two texts, time-in-state first) moves into StalenessThresholds; no second decider remains.
```

StalenessPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Staleness\/StalenessPolicy\.cs\:26

Extend

```text
Reads the unit staleness; the only reader, now reads the value.
```

TeamSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:19

Extend

```text
The one place that decides the order; extended, not replaced.
```

WorkTrackingSystemOptionsOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:91

Extend

```text
Owner of the staleness data; told the value through TakeStaleness.
```

InvalidValueException

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValueException\.cs\:1

CreateNew

```text
Grep found no type that carries a value refusal to a filter; Story 6784 designs the same pair, whichever lands first owns it.
```

StalenessThresholds

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StalenessThresholds\.cs\:1

CreateNew

```text
New file for a new type with one responsibility; no existing owner for it.
```

InvalidValuesException

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValuesException\.cs\:1

CreateNew

```text
New file for a new type with one responsibility; no existing owner for it.
```

InvalidValueExceptionFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:1

CreateNew

```text
New file for a new type with one responsibility; no existing owner for it.
```

TeamSettingsBuilt

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

CreateNew

```text
New file for a new type with one responsibility; no existing owner for it.
```

PortfolioSettingsBuilt

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs\:1

CreateNew

```text
New file for a new type with one responsibility; no existing owner for it.
```

PortfolioSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

ModelsPatternRoles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsPatternRoles\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

##### Impact

value\-object

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StalenessThresholds\.cs\:1

Changed

```text
New value object: two day counts, Taking refuses outside 0 to 365 with today two texts in today order, Stored never refuses.
```

exception

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValueException\.cs\:1

Changed

```text
New refusal carrier with the one text.
```

exception

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/InvalidValuesException\.cs\:1

Changed

```text
New refusal carrier with the list of texts; used by S2 and S3.
```

filter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:1

Changed

```text
New filter: BadRequest with the plain text or the list, byte for byte today body.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

Changed

```text
New outcome record carrying the built values the sequencer returns for a Team; S2 and S3 add members.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs\:1

Changed

```text
New outcome record for a Portfolio; S2 adds the mappings.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:1

Changed

```text
Gains Staleness read member (Stored) and TakeStaleness; the two int columns and the Team and Portfolio overrides stay.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Staleness\/StalenessPolicy\.cs\:1

Changed

```text
For(owner) reads owner.Staleness instead of the two ints.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Changed

```text
The staleness step builds the value in the same position and returns the built values or the refusal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

Changed

```text
Same for a Portfolio.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
The sync takes the built staleness instead of the two DTO ints.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Changed

```text
Same for a Portfolio.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Migrated

```text
Passes the built values from the sequencer to the sync.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Migrated

```text
Same on create.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Migrated

```text
Same for a Portfolio edit.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Migrated

```text
Same for a Portfolio create.
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:1

Changed

```text
Registers InvalidValueExceptionFilter beside DeliveryArchivedExceptionFilter.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs\:1

Changed

```text
File is deleted: the rule lives in StalenessThresholds.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Catalogue rows for the new Models types (owner OrganisationSetup).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModelsPatternRoles\.cs\:1

Migrated

```text
Only if an ArchUnit pattern names Models types by name; otherwise unchanged compatible.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Migrated

```text
Staleness rows that read a returned BadRequest now read the thrown exception or the filter answer; same observation, same texts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs\:1

Migrated

```text
Same for a Portfolio.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Migrated

```text
Calls the sync with the built values.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Migrated

```text
Calls the sync with the built values.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs\:36

UnchangedCompatible

```text
Writes 5 and 5 to the ints, which stay settable; 5 is in range.
```

##### Agreement

Body of a refused staleness save\: one plain text

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:1

Producer

Migrated

```text
Was produced by the sequencer BadRequest, now by the filter; same text, same status.
```

Body of a refused staleness save\: one plain text

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:48

Producer

Migrated

```text
No longer returns it; throws.
```

Body of a refused staleness save\: one plain text

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:1

Consumer

UnchangedCompatible

```text
Reads the 400 body; body unchanged.
```

Body of a refused staleness save\: one plain text

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:144

Consumer

Migrated

```text
Reads the thrown exception or the filter answer, same text.
```

Stored staleness columns of Team and Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:27

Producer

UnchangedCompatible

```text
Columns and overrides unchanged.
```

Stored staleness columns of Team and Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Staleness\/StalenessPolicy\.cs\:26

Consumer

Migrated

```text
Reads owner.Staleness, built with Stored.
```

##### Not applicable

prefactoring

```text
StalenessPolicy.cs holds two types and is touched by one line; moving the second type does not make this change easier, nothing moves.
```

prefactoring

```text
KernelCatalogue.cs holds the row record family of one catalogue; it is a data file and its types are variants of one catalogue, they stay together.
```

prefactoring

```text
Every other touched file holds one type or none (WorkTrackingSystemOptionsOwner, TeamSettingsChecks, PortfolioSettingsChecks, TeamExtensions, PortfolioExtensions, the four controllers, Program.cs, ModelsPatternRoles, the four test classes) and the new files hold one type each; nothing moves.
```

##### Boundaries

```text
Create and edit actions of the four controllers plus InvalidValueExceptionFilter.OnException, as recorded for the whole feature
```

###### Driven ports

None.

```text
API/Helpers sequencer and API/Filters filter depend on Models value objects and exceptions; Models depends on nothing in API
```

###### Failures

####### B1

```text
A staleness field outside 0 to 365 in a save
```

Refusal

```text
BadRequest 400 with the plain text, same as before
```

##### Observations

```text
The answer to a Team or Portfolio save with a staleness pair: status and body
```

BadRequest\(string\) or accepted

```text
Which layer refused: value, sequencer or filter
```

```text
What StalenessPolicy reads for a stored unit
```

two ints

```text
Whether the value was built with Taking or Stored
```

##### Equality

Save answer

```text
Equal when status and body text agree; the refusing layer is not observed.
```

##### Constructors

StalenessThresholds\.Taking

StalenessThresholds Taking\(int timeInStateDays\, int blockedDays\) throws InvalidValueException

StalenessThresholds\.Stored

StalenessThresholds Stored\(int timeInStateDays\, int blockedDays\)

##### Laws

###### L1

```text
Taking builds a value exactly when both days are 0 to 365; otherwise it throws the time-in-state text when that field is bad, else the blocked text.
```

Invariant

Domain

StalenessThresholds

###### Treatment

Finite

###### Cases

```text
-1, 0, 365, 366 on each field alone
```

```text
both fields bad: time-in-state text
```

```text
Closed boundary rule; a few rows.
```

###### Evidence

None.

###### L2

```text
Stored never refuses and reads back the ints it was given.
```

Invariant

Domain

StalenessThresholds

###### Treatment

Finite

###### Cases

```text
400 and -3 stored
```

```text
Closed boundary rule.
```

###### Evidence

None.

###### L3

```text
Order: a state mapping refusal wins over staleness, staleness wins over the owner setting refusals, on both Team and Portfolio.
```

Algebraic

Application

TeamSettingsChecks\, PortfolioSettingsChecks

###### Treatment

Finite

###### Cases

```text
mapping and staleness both bad
```

```text
staleness bad and owner setting refused
```

```text
Pairing rows; the general order is modelled.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

###### L4

```text
The filter answers InvalidValueException with 400 and the plain text, InvalidValuesException with 400 and the list in order, and leaves every other exception unhandled.
```

Invariant

Adapter

InvalidValueExceptionFilter

###### Treatment

Finite

###### Cases

```text
one text
```

```text
list of two texts
```

```text
another exception
```

```text
Three outcomes.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
No staleness pair outside 0 to 365 reaches the unit from a save
```

```text
A bad threshold is stored and staleness charts misjudge items
```

StalenessThresholds

```text
Two ints from the DTO
```

StalenessThresholds\.Taking

WorkTrackingSystemOptionsOwner\.TakeStaleness

```text
Status and body of the four save actions
```

```text
Stored, settable ints, reflection, EF load
```

##### States

None.

##### Models

None.

##### Closure

```text
StalenessThresholds
```

Safety

Pass

DesignedNotBuilt

```text
Private constructor: Taking is the only way to build from a sent value and refuses; Stored is the lenient reader of a stored row. C# compiler strength; reflection and the settable ints stay open bypasses.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

```text
StalenessThresholds
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each admitted DTO value (boundary rows at both ends of each rule) builds through Taking and reaches the unit through the sequencer built values.
```

###### Evidence

None.

```text
StalenessThresholds
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> controller action -> sequencer -> Taking -> built values -> TakeX on the unit; a refusal -> exception -> InvalidValueExceptionFilter -> 400. Acyclic, every symbol is a named file in the targets.
```

###### Evidence

None.

```text
StalenessThresholds
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous total function per rule, no wait, retry, fairness or scheduling.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T2

```text
StalenessThresholds, InvalidValueException and InvalidValuesException have catalogue rows owned by OrganisationSetup; the baseline list is compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateMappings\.cs

Create

```text
New value object: Taking(sent, lists, waitStates, held) collects every error in today order and throws InvalidValuesException once; Stored never refuses.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs

Extend

```text
Gains Mappings read member (Stored) and TakeStateMappings over the StateMappings list; the JSON column stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs

Extend

```text
The state mapping step builds the value in first position; held is the stored Team mappings, lists and waits.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs

Extend

```text
Same for a Portfolio.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs

Extend

```text
Carries the built StateMappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs

Extend

```text
Carries the built StateMappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
SyncStateMappings takes the built value.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
SyncStateMappings takes the built value.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StateMappingValidator\.cs

Extend

```text
File is deleted with its result record: the rules live in StateMappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Catalogue row for StateMappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorTest\.cs

Extend

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorRawListsTest\.cs

Extend

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorWaitStatesTest\.cs

Extend

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingRuleCasesTest\.cs

Extend

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

Extend

```text
Mapping rows read the thrown list or the filter answer; same lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

Extend

```text
Mapping rows read the thrown list or the filter answer; same lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs

Extend

```text
Calls the sync with the built mappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
Calls the sync with the built mappings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/StateMappingsRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~StateMappingsRefusalTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~StateMappingValidator|FullyQualifiedName~StateMappingRuleCasesTest|FullyQualifiedName~TeamCreateChecksSettingsTest|FullyQualifiedName~PortfolioCreateChecksSettingsTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call UpdateTeam, CreateTeam, UpdatePortfolio and CreatePortfolio with mappings the rules refuse: empty name, no state, repeated name, a state in two mappings, a mapping shadowing a listed state, a chain, mixed categories, a wait state naming a mapping; several at once; a mapping left unchanged from the stored unit; an edit of an unknown Team. Pass the thrown exception to InvalidValueExceptionFilter. Load a stored unit holding a refused mapping.
```

```text
BadRequest 400 whose body is the whole list of texts in today order (name and duplicates first, then shadowing, chain, category, wait states); an unchanged stored mapping saves; a changed one is judged; the unknown Team edit answers the refusal list first and 404 only when the mappings pass; the stored refused mapping loads and charts.
```

```text
Throw at the first error: a body with a repeated name and a shadowing shows one line. Or forget held: an unchanged stored mapping is refused. Or let Stored refuse: the stored row throws on load.
```

##### Promises

P2

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

StateMappingValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StateMappingValidator\.cs\:12

Replace

```text
ValidateSettings and Validate (name, states, duplicates, shadowing, chain, category, wait states) move into StateMappings; the same rules in the same order, no second decider.
```

StateCategoryLists

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateCategoryLists\.cs\:1

Reuse

```text
The lists-as-sent and stored lists are read through it.
```

StateMappingsAsSent

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/SettingsOwnerDtoBase\.cs\:152

Reuse

```text
The DTO boundary that turns the sent mappings and lists into model types; unchanged.
```

StateMappings

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateMappings\.cs\:1

CreateNew

```text
No Models type owns the mapping rules; they were in an API helper.
```

WorkTrackingSystemOptionsOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

StateMappingValidatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

StateMappingValidatorRawListsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorRawListsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

StateMappingValidatorWaitStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorWaitStatesTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

StateMappingRuleCasesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingRuleCasesTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamSettingsBuilt

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

CreateNew

```text
The file does not exist at HEAD: Slice 1 creates it and this slice adds a member; no other owner can hold what the sequencer built.
```

PortfolioSettingsBuilt

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs\:1

CreateNew

```text
The file does not exist at HEAD: Slice 1 creates it and this slice adds a member; no other owner can hold what the sequencer built.
```

##### Impact

value\-object

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateMappings\.cs\:1

Changed

```text
New value object: Taking(sent, lists, waitStates, held) collects every error in today order and throws InvalidValuesException once; Stored never refuses.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:1

Changed

```text
Gains Mappings read member (Stored) and TakeStateMappings over the StateMappings list; the JSON column stays.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Changed

```text
The state mapping step builds the value in first position; held is the stored Team mappings, lists and waits.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

Changed

```text
Same for a Portfolio.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

Changed

```text
Carries the built StateMappings.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsBuilt\.cs\:1

Changed

```text
Carries the built StateMappings.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
SyncStateMappings takes the built value.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Changed

```text
SyncStateMappings takes the built value.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StateMappingValidator\.cs\:1

Changed

```text
File is deleted with its result record: the rules live in StateMappings.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Catalogue row for StateMappings.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorTest\.cs\:1

Migrated

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorRawListsTest\.cs\:1

Migrated

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorWaitStatesTest\.cs\:1

Migrated

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingRuleCasesTest\.cs\:1

Migrated

```text
Cases move to StateMappings.Taking calls; same expected lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Migrated

```text
Mapping rows read the thrown list or the filter answer; same lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs\:1

Migrated

```text
Mapping rows read the thrown list or the filter answer; same lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Migrated

```text
Calls the sync with the built mappings.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Migrated

```text
Calls the sync with the built mappings.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:732

UnchangedCompatible

```text
JSON converter of the StateMappings column is unchanged; the value is not mapped.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateCategoryLists\.cs\:1

UnchangedCompatible

```text
Reads the stored mapping list as before.
```

##### Agreement

Body of a refused state mapping save\: list of texts in today order

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:1

Producer

Migrated

```text
Answers the thrown list; same texts and order.
```

Body of a refused state mapping save\: list of texts in today order

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:26

Producer

Migrated

```text
Throws the list instead of returning it.
```

Body of a refused state mapping save\: list of texts in today order

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:1

Consumer

UnchangedCompatible

```text
Reads the 400 list; body unchanged.
```

Body of a refused state mapping save\: list of texts in today order

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingValidatorTest\.cs\:1

Consumer

Migrated

```text
Cases move to the value.
```

##### Not applicable

prefactoring

```text
StateMappingValidator.cs holds the validator and its result record and is deleted whole; KernelCatalogue.cs holds one catalogue record family and stays; every other touched file holds one type; nothing moves.
```

##### Boundaries

```text
Create and edit actions of the four controllers plus InvalidValueExceptionFilter.OnException, as recorded for the whole feature
```

###### Driven ports

None.

```text
API/Helpers sequencer and API/Filters filter depend on Models value objects and exceptions; Models depends on nothing in API
```

###### Failures

####### B2

```text
A mapping rule is broken in a save
```

Refusal

```text
BadRequest 400 with today list of texts
```

##### Observations

```text
The answer to a save with state mappings: status and list body
```

BadRequest\(list of string\) or accepted

```text
Which layer refused
```

```text
The stored mappings of a unit as loaded
```

list of mapping

```text
Whether built with Taking or Stored
```

##### Equality

Save answer

```text
Equal when status and the list of texts agree, element by element, in order.
```

##### Constructors

StateMappings\.Taking

StateMappings Taking\(sentMappings\, listsAsSent\, waitStates\, held\) throws InvalidValuesException

StateMappings\.Stored

StateMappings Stored\(IReadOnlyList\<StateMapping\> stored\)

##### Laws

###### L5

```text
Taking throws exactly the list of texts of today: name and duplicates, then shadowing, chain, category, wait states, each in today order, every error once.
```

Invariant

Domain

StateMappings

###### Treatment

Finite

###### Cases

```text
each rule alone
```

```text
repeated name together with a shadowing
```

```text
all rules at once
```

```text
The cases of the four validator test files, moved.
```

###### Evidence

None.

###### L6

```text
Forgiveness: with held equal to the sent mapping, no shadowing, chain, category or wait state error is raised for it; a changed mapping is judged; held null forgives nothing.
```

Invariant

Domain

StateMappings

###### Treatment

Finite

###### Cases

```text
unchanged stored mapping that breaks a rule
```

```text
changed stored mapping
```

```text
create with held null
```

```text
Three states of held.
```

###### Evidence

None.

###### L7

```text
Stored never refuses.
```

Invariant

Domain

StateMappings

###### Treatment

Finite

###### Cases

```text
stored duplicate names
```

```text
One bad row.
```

###### Evidence

None.

###### L8

```text
Order and 404: the mapping step runs first among the value steps and before the 404 of an unknown Team.
```

Algebraic

Application

TeamSettingsChecks\, PortfolioSettingsChecks

###### Treatment

Finite

###### Cases

```text
mapping and staleness both bad
```

```text
unknown Team with a bad mapping
```

```text
Pairing rows; the general order is modelled.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

##### Refuted

None.

##### Claims

###### C2

```text
No mapping set the rules refuse reaches the unit from a save
```

```text
Charts and category reads misjudge states
```

StateMappings

```text
The sent mapping DTOs, the lists and wait states sent, the stored unit values
```

StateMappings\.Taking

WorkTrackingSystemOptionsOwner\.TakeStateMappings

```text
Status and list body of the four save actions
```

```text
Stored, settable list, reflection, EF load
```

##### States

None.

##### Models

None.

##### Closure

```text
StateMappings
```

Safety

Pass

DesignedNotBuilt

```text
Private constructor: Taking is the only way to build from a sent value and refuses; Stored is the lenient reader of a stored row. C# compiler strength; reflection and the settable stored members stay open bypasses.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

```text
StateMappings
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each admitted DTO value (boundary rows for each rule) builds through Taking and reaches the unit through the sequencer built values.
```

###### Evidence

None.

```text
StateMappings
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> controller action -> sequencer -> Taking -> built values -> TakeX on the unit; a refusal -> InvalidValuesException -> InvalidValueExceptionFilter -> 400 list. Acyclic, every symbol is a named file in the targets.
```

###### Evidence

None.

```text
StateMappings
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous total function per rule, no wait, retry, fairness or scheduling.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T3

```text
StateMappings has a catalogue row owned by OrganisationSetup; the baseline list is compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/CycleTimeDefinitions\.cs

Create

```text
New value object: Taking(sent, lists, held) collects name, end-after-start (changed definitions only) then duplicate names, throws InvalidValuesException once; Stored never refuses.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs

Extend

```text
Gains CycleTimes read member (Stored) and TakeCycleTimes; IsCycleTimeDefinitionValid stays for its other callers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs

Extend

```text
The premium-only last step builds the value; a free license builds nothing and returns no cycle times.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs

Extend

```text
Carries the built CycleTimeDefinitions, absent without a premium license.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
SyncCycleTimeDefinitions takes the built value; the free-license replacement by the stored list stays in the controller.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/CycleTimeDefinitionValidator\.cs

Extend

```text
File is deleted with its result record: the rules live in CycleTimeDefinitions.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Catalogue row for CycleTimeDefinitions.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/CycleTimeDefinitionValidatorTest\.cs

Extend

```text
Cases move to CycleTimeDefinitions.Taking calls; same expected lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

Extend

```text
Cycle time rows read the thrown list or the filter answer; same lists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs

Extend

```text
Calls the sync with the built cycle times.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~CycleTimeDefinitionsRefusalTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~CycleTimeDefinitionValidatorTest|FullyQualifiedName~TeamCreateChecksSettingsTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Call UpdateTeam and CreateTeam on a Premium license with cycle times that have an empty name, an end before the start, an end equal to the start, a boundary naming no state, and duplicate names; unchanged stored definitions; several wrong at once. Call both on a free license with the same bad list. Pass the thrown exception to InvalidValueExceptionFilter. Load a stored Team with an unordered definition.
```

```text
BadRequest 400 with the list of texts in today order (name and end-after-start for changed definitions first, then duplicate names) on Premium; on a free license the sent list is ignored, the stored list is kept and the save is accepted; an unchanged stored definition saves; the stored unordered definition loads and charts.
```

```text
Build it before OwnerSettingRefusals: a body with a refused owner setting and a bad cycle time answers the cycle time list. Or check on a free license: the bad list answers 400. Or let Stored refuse: the stored row throws on load.
```

##### Promises

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

CycleTimeDefinitionValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/CycleTimeDefinitionValidator\.cs\:10

Replace

```text
ValidateSettings and its rules move into CycleTimeDefinitions; same rules, same order, no second decider.
```

StateCategoryLists

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/StateCategoryLists\.cs\:1

Reuse

```text
DisplayStatesInWorkflowOrder and WorkflowEntryFor answer where a boundary sits in the workflow.
```

IsCycleTimeDefinitionValid

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:252

Reuse

```text
Different question (do both boundaries name a state of the stored workflow), other callers; not merged.
```

CycleTimeDefinitions

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/CycleTimeDefinitions\.cs\:1

CreateNew

```text
No Models type owns the cycle time rules; they were in an API helper.
```

TeamSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

CycleTimeDefinitionValidatorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/CycleTimeDefinitionValidatorTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamCreateChecksSettingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Extend

```text
Extended in place as the slice target reason says; the file owns this responsibility today.
```

TeamSettingsBuilt

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

CreateNew

```text
The file does not exist at HEAD: Slice 1 creates it and this slice adds a member; no other owner can hold what the sequencer built.
```

##### Impact

value\-object

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/CycleTimeDefinitions\.cs\:1

Changed

```text
New value object: Taking(sent, lists, held) collects name, end-after-start (changed definitions only) then duplicate names, throws InvalidValuesException once; Stored never refuses.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:1

Changed

```text
Gains CycleTimes read member (Stored) and TakeCycleTimes; IsCycleTimeDefinitionValid stays for its other callers.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Changed

```text
The premium-only last step builds the value; a free license builds nothing and returns no cycle times.
```

record

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsBuilt\.cs\:1

Changed

```text
Carries the built CycleTimeDefinitions, absent without a premium license.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
SyncCycleTimeDefinitions takes the built value; the free-license replacement by the stored list stays in the controller.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/CycleTimeDefinitionValidator\.cs\:1

Changed

```text
File is deleted with its result record: the rules live in CycleTimeDefinitions.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Catalogue row for CycleTimeDefinitions.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/CycleTimeDefinitionValidatorTest\.cs\:1

Migrated

```text
Cases move to CycleTimeDefinitions.Taking calls; same expected lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs\:1

Migrated

```text
Cycle time rows read the thrown list or the filter answer; same lists.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:1

Migrated

```text
Calls the sync with the built cycle times.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:159

UnchangedCompatible

```text
Free-license replacement of the sent list by the stored list stays; it runs after the checks as today.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:98

UnchangedCompatible

```text
A Portfolio has no cycle time check today and gets none; its sync stays.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:756

UnchangedCompatible

```text
JSON converter of the cycle time column is unchanged; the value is not mapped.
```

##### Agreement

Body of a refused cycle time save\: list of texts in today order\, Premium only

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Filters\/InvalidValueExceptionFilter\.cs\:1

Producer

Migrated

```text
Answers the thrown list; same texts and order.
```

Body of a refused cycle time save\: list of texts in today order\, Premium only

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:65

Producer

Migrated

```text
Throws the list instead of returning it, still only when premium.
```

Body of a refused cycle time save\: list of texts in today order\, Premium only

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:1

Consumer

UnchangedCompatible

```text
Reads the 400 list; body unchanged.
```

Body of a refused cycle time save\: list of texts in today order\, Premium only

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/CycleTimeDefinitionValidatorTest\.cs\:1

Consumer

Migrated

```text
Cases move to the value.
```

##### Not applicable

prefactoring

```text
CycleTimeDefinitionValidator.cs holds the validator and its result record and is deleted whole; KernelCatalogue.cs holds one catalogue record family and stays; every other touched file holds one type; nothing moves.
```

##### Boundaries

```text
Create and edit actions of the four controllers plus InvalidValueExceptionFilter.OnException, as recorded for the whole feature
```

###### Driven ports

None.

```text
API/Helpers sequencer and API/Filters filter depend on Models value objects and exceptions; Models depends on nothing in API
```

###### Failures

####### B3

```text
A cycle time rule is broken in a Premium save
```

Refusal

```text
BadRequest 400 with today list of texts
```

##### Observations

```text
The answer to a Team save with cycle times: status and list body, per license
```

BadRequest\(list of string\) or accepted

```text
Which layer refused
```

```text
The stored cycle time definitions of a Team as loaded
```

list of definition

```text
Whether built with Taking or Stored
```

##### Equality

Save answer

```text
Equal when status and the list of texts agree, element by element, in order.
```

##### Constructors

CycleTimeDefinitions\.Taking

CycleTimeDefinitions Taking\(sentDefinitions\, listsAsSent\, held\) throws InvalidValuesException

CycleTimeDefinitions\.Stored

CycleTimeDefinitions Stored\(IReadOnlyList\<CycleTimeDefinition\> stored\)

##### Laws

###### L9

```text
Taking throws exactly today list: for each changed definition the name and end-after-start errors, then one text per duplicate name.
```

Invariant

Domain

CycleTimeDefinitions

###### Treatment

Finite

###### Cases

```text
empty name
```

```text
end before start
```

```text
end equal to start
```

```text
duplicate names listed after the order errors
```

```text
The cases of the validator test, moved.
```

###### Evidence

None.

###### L10

```text
Forgiveness: a definition equal by id and boundaries to the stored one is not judged for order; a changed one is; held null judges all.
```

Invariant

Domain

CycleTimeDefinitions

###### Treatment

Finite

###### Cases

```text
unchanged stored unordered definition
```

```text
changed definition
```

```text
create with held null
```

```text
Three states of held.
```

###### Evidence

None.

###### L11

```text
Premium only: without a premium license no cycle time value is built, the sent list is ignored and the save is accepted; with one it is the last step after OwnerSettingRefusals.
```

Algebraic

Application

TeamSettingsChecks

###### Treatment

Finite

###### Cases

```text
free license with a bad list
```

```text
premium with a bad list and a refused owner setting
```

```text
Two license states.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

###### L12

```text
Stored never refuses.
```

Invariant

Domain

CycleTimeDefinitions

###### Treatment

Finite

###### Cases

```text
stored unordered definition
```

```text
One bad row.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
On a Premium license no cycle time list the rules refuse reaches the Team from a save
```

```text
Cycle time charts misjudge items
```

CycleTimeDefinitions

```text
The sent definition DTOs, the lists sent, the stored definitions
```

CycleTimeDefinitions\.Taking

WorkTrackingSystemOptionsOwner\.TakeCycleTimes

```text
Status and list body of the Team save actions
```

```text
Stored, settable list, reflection, EF load, free license path that keeps the stored list
```

##### States

None.

##### Models

None.

##### Closure

```text
CycleTimeDefinitions
```

Safety

Pass

DesignedNotBuilt

```text
Private constructor: Taking is the only way to build from a sent value and refuses; Stored is the lenient reader of a stored row. C# compiler strength; reflection and the settable stored members stay open bypasses.
```

###### Evidence

docs\/feature\/story\-6782\-s08\-f1\-unit\-settings\/design\/refusal\-order\.qnt

```text
CycleTimeDefinitions
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each admitted DTO value (boundary rows for each rule) builds through Taking and reaches the unit through the sequencer built values.
```

###### Evidence

None.

```text
CycleTimeDefinitions
```

PublicReachability

Pass

DesignedNotBuilt

```text
DTO -> controller action -> sequencer -> Taking -> built values -> TakeX on the unit; a refusal -> InvalidValuesException -> InvalidValueExceptionFilter -> 400 list. Acyclic, every symbol is a named file in the targets.
```

###### Evidence

None.

```text
CycleTimeDefinitions
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: one synchronous total function per rule, no wait, retry, fairness or scheduling.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
CycleTimeDefinitions has a catalogue row owned by OrganisationSetup; the baseline list is compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~KernelCatalogueArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
