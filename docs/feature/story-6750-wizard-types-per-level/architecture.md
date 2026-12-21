# Architecture brief: story\-6750\-wizard\-types\-per\-level

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Checker per claim: Quint (quint run plus quint verify) covers the fixed proposal table shape and the one-shot starting-types write against an admin edit (model docs/feature/story-6750-wizard-types-per-level/design/models/starting_types.qnt). Agda not used: no proof over types beyond the finite table. TLA+/TLC not used: no fairness or progress claim, every call is a synchronous request. Liveness is not applicable. Type strength: C# sealed records and enums, so a proposal is a value that cannot name a level or tracker outside the closed sets; item type names stay free strings checked by ItemTypeName at the boundary.
```

#### D2

```text
Wire, three additive routes and no change to an existing payload: GET connection-mappings/proposals?tracker=X (signed in) answers the proposed lists for the levels the tracker fills; PUT connection-mappings/{connectionId}/starting-types (System Admin) stores the chosen lists of a connection with nothing stored yet; GET levels/mapped-on (signed in) answers, per held level, the names of the connections that map it. Deviation from the Epic design, which put levelTypes on POST worktrackingsystemconnections: the OAuth path of the wizard saves its connection earlier and finishes with an update, so only a separate call after the save covers every path, and old clients are untouched. Second deviation: the Epic design put mappedOn on GET levels; the approved sketch must keep the Levels table visible while the mapping read fails, so the mapping is its own read.
```

#### D3

```text
Origin of the lists the wizard stores is the existing WrittenByAdmin, not a new enum value: the admin chose them, so a unit may not widen them silently (deviation from the Epic design naming Wizard). No persistence change, no migration.
```

#### D4

```text
Rows follow the reach of the tracker, the levels Connection mapping offers for it (LevelsInReach). Jira and Azure DevOps fill every held level, so the wizard shows one row per level; ServiceNow fills only the leaf level, so its step shows that one row, because a type on a level the tracker cannot fill is refused on Connection mapping too. This narrows the wording of promise P1 (a row for every level) for ServiceNow only; owner: the maintainer, to confirm.
```

#### D5

```text
Layers. Domain: ProposedItemTypes (value object, pure table of tracker and level place to type names, owner of the fixed list) and ConnectionMapping.IsMappedOn (the mapped rule: the connector uses no item types, or the level lists at least one). Application: IConnectionMappingAdministration.Proposals and SetStartingTypes (outcomes reuse MappingWriteOutcome) and IOrganisationStructureQuery.ConnectionsMappingEachLevel (read side, reach from LevelsInReach). Adapters: ConnectionMappingsController and LevelsController routes with request and response DTOs; frontend step ItemTypesPerLevelStep and the Mapped column of LevelsBox. Infrastructure: none, the existing mapping store and its version check are reused, no EF change.
```

#### D6

```text
Loading and failure looks. Wizard step: lone spinner while the proposals and the levels load (keyed by tracker); on failure the text Could not read the levels. Try again. with a Try again action and Next disabled. Levels table: the table shows at once; the Mapped cell shows no marker while the mapping loads, Could not read with Try again when it fails, never not set up yet by mistake. A refused or failed starting-types call after the connection is saved shows the existing save error alert and leaves the connection with its create defaults, to be edited on Connection mapping.
```

#### D7

```text
Expensive tests of the area: the only host-starting class on HostUsersStillToMove near the subject is ServiceNowConnectionAcceptanceTest (6 tests, 0.6 s in CI), which tests the wizard catalogue and validation, not the mapping, so it stays. No host-starting class tests the mapping, the levels read or the create route; the new scenarios drive IConnectionMappingAdministration and IOrganisationStructureQuery on the in-process SQLite harness and start no host. No derogation requested.
```

#### D8

```text
Examine probe: a public command starting-types-show, declared in .nwave/examine.json and built by Scripts/examine/build-examine-commands into Scripts/examine/bin, runs the checkout backend in process on a fresh database through the public API only: it prints the proposed types per tracker and level (Jira, Azure DevOps, ServiceNow, Linear, CSV), stores a chosen list for a new connection and prints Connection mapping after it, and prints the mapped-on answer before and after, ending with a VERDICT line. Small: one driver file reusing the existing probe pieces.
```

#### D9

```text
Usage data: no new event (the connection event and the first Team event already count it). Comments: plain language, no feature ids. Terms: level names come from the terminology hook, tracker type names in the proposal are literal tracker values.
```

#### D10

```text
Ruling, maintainer to confirm: the ServiceNow wizard step shows the leaf row only, because Connection mapping lists only the levels a mapping holds and ServiceNow holds only the leaf level; a row the mapping would refuse is wrong. This departs from the wording of P1 and sketch U5 (one row per level) for ServiceNow only; Jira and Azure DevOps keep one row per held level. Status: ruled by the orchestrator, awaiting the maintainer; if the maintainer overrules, the proposals answer and the step add the upper rows read-only.
```

### Constraints

#### K1

```text
Authority: M17 fixed list (leaf: ServiceNow Incident, Jira Story and Bug, Azure DevOps User Story and Bug; right above: Jira Epic, Azure DevOps Feature; ServiceNow none; higher levels none), M24 marker, M30 ServiceNow level above the leaf empty, M33 added levels start empty, M42 sketch U5 as approved. No bound on the number of levels or types per level is stated; the write accepts any number of held levels and types the existing ItemTypeName accepts, and an empty list is a valid list.
```

#### K2

```text
Copy is pinned as approved: step title Item types per level; hint (proposed for TRACKER; change them now or later on Connection mapping); failure Could not read the levels. Try again.; Levels table column Mapped, marker not set up yet, link Set up in Connection mapping with a chevron, Could not read with Try again. Linear and CSV skip the step.
```

#### K3

```text
The committed OpenAPI document is regenerated with the new routes; lighthouse-clients (CLI and MCP) read none of them and stay compatible; EF migrations: none.
```

### Reuse

None.

### Impact

None.

### Agreement

GET connection\-mappings\/proposals and PUT connection\-mappings\/\{id\}\/starting\-types \(new\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Producer

Migrated

```text
New routes on the controller that already owns the mapping API; additive.
```

GET connection\-mappings\/proposals and PUT connection\-mappings\/\{id\}\/starting\-types \(new\)

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Consumer

Migrated

```text
Gains getProposals and setStartingTypes with zod-parsed answers; the wizard is the only caller.
```

GET levels\/mapped\-on \(new\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Producer

Migrated

```text
New route beside GET levels; the levels answer and LevelDto are unchanged.
```

GET levels\/mapped\-on \(new\)

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Consumer

Migrated

```text
Gains getLevelsMappedOn; LevelsBox is the only caller.
```

Committed OpenAPI document

Lighthouse\.Backend\/openapi\/v1\.json\:1

Consumer

Migrated

```text
Regenerated with every wire change; the contract gate compares it with the running API.
```

lighthouse\-clients CLI and MCP

Lighthouse\.Backend\/openapi\/v1\.json\:1

Consumer

UnchangedCompatible

```text
They read connection names and options and team cycle-time settings only; the change adds routes and changes none.
```

### Not applicable

None.

### Boundaries

```text
ConnectionMappingsController (proposals, starting-types), LevelsController (mapped-on), CreateConnectionWizard step, LevelsBox Mapped column
```

#### Driven ports

```text
IConnectionMappingStore
```

```text
IOrganisationStructureStore
```

```text
IConnectionReader
```

```text
Controllers call the application services IConnectionMappingAdministration and IOrganisationStructureQuery; both use the domain (ProposedItemTypes, ConnectionMapping, LevelsInReach) and the driven ports; the domain depends on nothing outside Models and the OrganisationSetup domain.
```

#### Failures

##### B1

```text
The levels or proposals cannot be read in the wizard step
```

Retry

```text
Could not read the levels. Try again. with Try again; Next disabled; nothing saved.
```

##### B2

```text
The mapping cannot be read for the Levels table
```

Retry

```text
The table shows; the Mapped cell reads Could not read with Try again; no marker.
```

##### B3

```text
The starting-types call is refused after the connection is saved (a level added or removed meanwhile, mapping already stored)
```

Refusal

```text
The existing save error alert names the refusal; the connection exists with its create defaults and is edited on Connection mapping.
```

### Observations

```text
Domain: the proposed type names for a tracker and a level place; whether a connection maps a level.
```

IReadOnlyList\<string\>\; bool

```text
Which tracker order the names came from beyond their list order; why a level is unmapped (no types or out of reach).
```

```text
Application: the outcome of SetStartingTypes (Done, ConnectionNotFound, LevelNotFound, TypeMissing, ChangedMeanwhile, ConnectorUsesNoItemTypes, LevelNotFilledByConnector) and the mapping Read after it.
```

MappingWriteOutcome\; MappingRead

```text
A write that stored the lists from one whose lists equal the create defaults.
```

```text
Adapter: HTTP status and JSON of the three routes; the wizard step and the Mapped cell as rendered text and controls.
```

HTTP response\; DOM

```text
Two connections with the same name in the mapped-on answer.
```

### Equality

Proposals and mapped\-on answers

```text
Two answers are equal when they list the same levels in place order with the same type names in order, or the same connection names per level in name order.
```

### Constructors

ProposedItemTypes\.For

For\(WorkTrackingSystems tracker\, LevelPosition position\) \-\> IReadOnlyList\<string\>

ConnectionMapping\.IsMappedOn

IsMappedOn\(LevelId level\, bool connectorUsesItemTypes\) \-\> bool

IConnectionMappingAdministration\.SetStartingTypes

SetStartingTypes\(int connectionId\, IReadOnlyList\<LevelTypes\> levels\) \-\> Task\<MappingWriteOutcome\>

### Laws

None.

### Refuted

None.

### Claims

None.

### States

Admitted

```text
A connection with nothing stored receives lists for any levels its tracker fills, each list empty or of valid type names.
```

ConnectionMappingAdministrationService

Excluded

```text
Lists written for a level the tracker cannot fill, a blank type name, or a second wizard write over stored lists: refused with the existing outcomes.
```

ConnectionMappingAdministrationService

Excluded

```text
A level shown as not set up yet while the mapping is loading or unreadable: the cell has no marker then.
```

LevelsBox

Unknown

```text
Whether a stored connection without level rows (create defaults only) should count as mapping its levels: counted as mapped on the levels its create defaults list, as Connection mapping shows them; maintainer may overrule.
```

maintainer

### Models

Quint

docs\/feature\/story\-6750\-wizard\-types\-per\-level\/design\/models\/starting\_types\.qnt

##### Properties

AdminEditsSurvive

Invariant

```text
A starting-types write never replaces lists an admin stored.
```

ConnectionMappingAdministrationService\.SetStartingTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

WizardWritesAtMostOnce

Invariant

```text
The wizard stores the lists of one connection at most once.
```

ConnectionMappingStore\.TakeIfUnchanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:1

ProposalShape

Invariant

```text
Above the level right above the leaf the proposal is empty for every tracker; ServiceNow proposes nothing above the leaf; Linear and CSV propose nothing; the leaf of Jira, Azure DevOps and ServiceNow is never empty.
```

ProposedItemTypes\.For

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs\:1

##### Atoms

Action

wizardWrite

ConnectionMappingAdministrationService\.SetStartingTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

None.

Action

adminEdit

ConnectionMappingAdministrationService\.Add

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

None.

State

stored

MappingForChange\.Version

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingForChange\.cs\:1

None.

Constant

proposed

ProposedItemTypes\.For

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs\:1

None.

##### Assumptions

```text
Places above 4 behave as place 3 and higher
```

##### Mutants

###### N1

```text
The guard that the write is taken only while nothing is stored is removed, so a write after an admin edit replaces the admin lists.
```

###### Kills

None.

### Closure

```text
Starting types: proposal and one-shot write
```

Safety

Pass

DesignedNotBuilt

```text
quint verify of AdminEditsSurvive, WizardWritesAtMostOnce and ProposalShape passed; the mutant without the guard violates the invariant under quint run.
```

##### Evidence

docs\/feature\/story\-6750\-wizard\-types\-per\-level\/design\/models\/starting\_types\.qnt

```text
Starting types: proposal and one-shot write
```

Inhabitation

Pass

DesignedNotBuilt

```text
A Jira connection with a stored lists of Story and Bug on the leaf and Epic above is constructible from the proposal through SetStartingTypes and readable through Read.
```

##### Evidence

None.

```text
Starting types and mapped-on markers
```

PublicReachability

Pass

DesignedNotBuilt

```text
Wizard Next on Configuration reaches the step, Create stores through PUT starting-types, Connection mapping reads it; Levels table reads GET levels/mapped-on; every route is on a controller with a named guard.
```

##### Evidence

None.

```text
Starting types and mapped-on markers
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: every call is a synchronous request and response with no background progress or fairness assumption; failures end in a visible retry.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: the connection is created by one POST. Negated: the OAuth path saves a draft first and finishes by update.
```

```text
The chosen types are stored for the connection on every path.
```

```text
Two calls instead of one; a failed second call leaves create defaults.
```

```text
Types dropped silently on the OAuth path.
```

```text
Second call can fail after the first succeeded; the admin sees the error and edits on Connection mapping.
```

CreateConnectionWizard

#### Y2

Stressor

```text
Assumption: nothing else writes the new mapping meanwhile. Negated: an admin edits Connection mapping between the save and the write.
```

```text
An admin edit is never lost.
```

```text
The wizard write is refused as changed meanwhile.
```

```text
The wizard replaces the admin lists.
```

```text
None: the version check takes the rows with nothing stored; covered by the model and the broad law.
```

ConnectionMappingAdministrationService

#### Y3

Stressor

```text
Assumption: the held levels do not change during the wizard. Negated: a level is added or removed after the proposals were read.
```

```text
No list is stored for a level that is not held.
```

```text
LevelNotFound refusal; shown in the alert.
```

```text
A list stored under a missing level.
```

```text
A level added meanwhile has no row and reads as not set up yet, which is the intended marker (M33).
```

ConnectionMappingAdministrationService

#### Y4

Stressor

```text
Assumption: one tracker name maps to one proposal table. Negated: a new tracker kind is added to WorkTrackingSystems.
```

```text
Every tracker has a declared proposal.
```

```text
Compile-time or construction refusal naming the tracker.
```

```text
A silent empty proposal for an unknown tracker.
```

```text
ProposedItemTypes.For throws for an undeclared tracker as LevelReach.For does; the model covers the five declared trackers.
```

ProposedItemTypes

#### Y5

Bypass

```text
Outside writers: a client calling PUT connection-mappings/{id}/levels/{l}/types directly, or an old client creating without the new call.
```

```text
The mapping stays valid under the existing version check.
```

```text
Old clients get the create defaults as today.
```

```text
Bypass of the System Admin guard or of ItemTypeName.
```

```text
Old clients on ServiceNow still need Incident added by hand; no change from today.
```

ConnectionMappingsController

#### Y6

SinglePointOfFailure

```text
Second stressor walk: the Levels read fails while the wizard is open; the licence limits the levels; the browser is slow.
```

```text
The wizard never shows a stale proposal as current and never blanks to look empty.
```

```text
Lone spinner then the failure text; the keyed query keeps a late answer for another tracker out.
```

```text
Rows from another tracker; Next enabled over a failed read.
```

```text
Walkthrough only, not executed against a browser.
```

ItemTypesPerLevelStep

### Architectural tests

#### T1

```text
No new test starts a web host except a named wire contract; the starting-types and mapped-on scenarios drive the application services on the in-process harness, and ServiceNowConnectionAcceptanceTest stays the only host user near the subject.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~TestHostUseGuardTest
```

### Contract tests

#### T2

```text
The new routes answer the promised shapes and refusals to the real consumer, signed in or System Admin as designed.
```

connection\-mappings proposals and starting\-types\, levels mapped\-on

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs and LevelsController\.cs

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts and LevelService\.ts

```text
The wire contract test reads each new route through the host as a signed-in viewer and as an admin and checks status and JSON member names
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ConnectionMappingWireContractTest
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelTypes\.cs

Create

```text
Record of a level and its lists, the input of SetStartingTypes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ProposedLevel\.cs

Create

```text
Record of a level and its proposed types, the answer of Proposals.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ProposedLevelDto\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/StartingTypesRequest\.cs

Create

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated, not hand edited.
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Mapping\/ProposedLevel\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Extend

None.

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemCreateWizard\.ts

Extend

None.

Scripts\/examine\/starting\-types\-show\.cs

Create

```text
Probe driver.
```

Scripts\/examine\/build\-examine\-commands

Extend

None.

\.nwave\/examine\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~StartingTypesAtTheServicePortTest
pnpm --dir Lighthouse.Frontend test CreateConnectionWizard.itemTypesStep
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

None.

None.

#### Public oracle

```text
Through IConnectionMappingAdministration on the in-process harness: Proposals for each tracker, then SetStartingTypes for a new connection with the admin lists, then Read; in the wizard, choose ServiceNow and reach the step.
```

```text
Proposals: ServiceNow Incident on level 1 and no row above, Jira Story and Bug then Epic then none, Azure DevOps User Story and Bug then Feature then none, Linear and CSV none; Read after the write shows exactly the lists kept or changed; the step shows the title, hint, a lone spinner while loading and Could not read the levels. Try again. with Next disabled on failure.
```

```text
Giving every tracker the create defaults, or storing the proposal instead of the admin chosen lists, or a write over an admin edit, fails it.
```

##### Promises

P1

#### Prefactoring

```text
Per touched file. ConnectionMappingLevels.tsx: holds one component, one helper and a private LevelRow, no several types: export LevelRow unchanged so the wizard step reuses it (L1), in a separate commit before the step. Every other touched file holds one type or is new: not applicable for it, nothing moves.
```

```text
Connection mapping renders the same chips and Add type buttons.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.test\.ts

##### Verification

```text
pnpm test --changed
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

LevelsInReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:14

Reuse

```text
Already owns which held levels a tracker fills; proposals and the write use it.
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:15

Extend

```text
Owns mapping writes with the version check (Committed); gains Proposals and SetStartingTypes beside Add and Remove.
```

ProposedItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs\:1

CreateNew

```text
No owner of a per-tracker proposal exists; WithCreateDefaults gives the same types to every tracker and is the cause of the ServiceNow block, and it stays for old clients.
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:15

Extend

```text
Owns every connection-mapping route and its refusal mapping (Answer).
```

LevelRow

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:46

Extend

```text
The type chips and Add type button of Connection mapping; exported so the wizard step shows the same chips.
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:77

Extend

```text
Owns the steps and the save; gains the step and the call after save.
```

ItemTypesPerLevelStep

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx\:1

CreateNew

```text
The wizard file is already 657 lines; the step with its keyed queries, loading and failure looks is its own component.
```

From

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:57

Reuse

```text
Builds a mapping from lists with an origin per level; used with WrittenByAdmin.
```

LevelTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelTypes\.cs\:1

CreateNew

```text
No record carries a level and its lists as input; MappedLevel carries units and flags and is an answer.
```

ProposedLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ProposedLevel\.cs\:1

CreateNew

```text
Answer record of Proposals; no existing record pairs a level with proposed types.
```

IConnectionMappingAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs\:5

Extend

```text
The port of every mapping write and read; gains two members.
```

ProposedLevelDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ProposedLevelDto\.cs\:1

CreateNew

```text
Wire shape of the proposals; ConnectionMappingDto is the mapping with units and versions and does not fit.
```

StartingTypesRequest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/StartingTypesRequest\.cs\:1

CreateNew

```text
Request body next to ItemTypeAddRequest, which carries one type and a version.
```

paths

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
Generated contract document, regenerated by the existing writer.
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:41

Extend

```text
Owns the mapping calls of the frontend.
```

ProposedLevel\.ts

Lighthouse\.Frontend\/src\/models\/Mapping\/ProposedLevel\.ts\:1

CreateNew

```text
Zod schema of the proposals answer beside ConnectionMapping.ts.
```

BOARD\_NAME

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts\:11

Extend

```text
The existing ServiceNow end-to-end test; the API work-around goes.
```

WorkTrackingSystemCreateWizard

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemCreateWizard\.ts\:26

Extend

```text
The page object of the wizard; gains the step.
```

starting\-types\-show

Scripts\/examine\/starting\-types\-show\.cs\:1

CreateNew

```text
No existing probe shows proposals and mapping; it reuses the probe project header and runner of the other drivers.
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1046

Extend

```text
Builds every examine command; gains one block.
```

commands

\.nwave\/examine\.json\:2

Extend

```text
Declares every examine command; gains one entry.
```

##### Impact

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:15

Changed

```text
Two new routes.
```

wire

Lighthouse\.Backend\/openapi\/v1\.json\:1

Migrated

```text
Regenerated.
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs\:1

Changed

```text
Two members added; implemented only by ConnectionMappingAdministrationService; test doubles found by the compiler.
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Changed

```text
Two methods and their zod schemas; the mock service used by tests gains them.
```

consumer

Lighthouse\.EndToEndTests\/tests\/specs\/servicenow\/servicenow\.spec\.ts\:54

Migrated

```text
Drops the API work-around that adds Incident; accepts the proposal in the wizard step.
```

consumer

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemCreateWizard\.ts\:26

Migrated

```text
The page object gains the step; the Jira and Azure DevOps specs and the any-level unit spec that run the wizard pass it.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:1

Migrated

```text
Existing wizard tests walk the new step for typed trackers.
```

build

\.nwave\/examine\.json\:1

Changed

```text
Declares the starting-types-show probe.
```

build

Scripts\/examine\/build\-examine\-commands\:1812

Changed

```text
Builds the probe from its driver.
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs\:1

Changed

```text
New pure table.
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelTypes\.cs\:1

Changed

```text
New record.
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ProposedLevel\.cs\:1

Changed

```text
New record.
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:15

Changed

```text
Gains Proposals and SetStartingTypes; Add, Remove and Copy unchanged.
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ProposedLevelDto\.cs\:1

Changed

```text
New DTO.
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/StartingTypesRequest\.cs\:1

Changed

```text
New request DTO.
```

consumer

Lighthouse\.Frontend\/src\/models\/Mapping\/ProposedLevel\.ts\:1

Changed

```text
New schema.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx\:1

Changed

```text
New step component.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:77

Changed

```text
Gains the step and the call after the save; EditConnection passes the same props.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:46

Changed

```text
LevelRow exported; behaviour unchanged.
```

probe

Scripts\/examine\/starting\-types\-show\.cs\:1

Changed

```text
New probe driver.
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
IConnectionMappingAdministration (Proposals, SetStartingTypes, Read) on the in-process SQLite harness; ConnectionMappingsController routes; CreateConnectionWizard step
```

###### Driven ports

```text
IConnectionMappingStore
```

```text
IOrganisationStructureStore
```

```text
IConnectionReader
```

```text
Controller to application service to domain and driven ports; the wizard calls the route after the connection is saved.
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
The proposal for a tracker and level place is the fixed table: leaf ServiceNow Incident, Jira Story and Bug, Azure DevOps User Story and Bug; right above the leaf Jira Epic, Azure DevOps Feature; everything else empty.
```

Invariant

Domain

ProposedItemTypes

###### Treatment

Finite

###### Cases

```text
ServiceNow places 1 and 2
```

```text
Jira places 1 2 3
```

```text
Azure DevOps places 1 2 3
```

```text
Linear and CSV place 1
```

```text
Closed finite domain of five trackers and three place classes; an exhaustive loop checks every member.
```

###### Evidence

docs\/feature\/story\-6750\-wizard\-types\-per\-level\/design\/models\/starting\_types\.qnt

###### L2

```text
For any sequence of starting-types writes and admin type edits on one connection, the stored lists after an admin edit are never replaced by a wizard write, and the wizard stores at most once.
```

Invariant

Application

ConnectionMappingAdministrationService

###### Treatment

Broad

###### Generator

```text
Sequences of WizardWrite(levels in reach, lists of valid type names), AdminAdd and AdminRemove on one new connection of any tracker
```

sequence length 1 to 8\, up to 4 held levels\, up to 4 types per list

seed printed on failure and replayable\; fixed seed in the default suite

###### Must include

```text
a wizard write first; a wizard write after an admin edit; two wizard writes in a row
```

length 8

```text
none: a failure is reproduced by replaying its printed seed; no shrinking is claimed
```

```text
A pure model of the stored lists (a dictionary updated only by the first wizard write and by admin edits) compared with Read after each step
```

```text
Remove the nothing-stored check in SetStartingTypes; a sequence admin edit then wizard write fails.
```

###### Evidence

docs\/feature\/story\-6750\-wizard\-types\-per\-level\/design\/models\/starting\_types\.qnt

##### Refuted

None.

##### Claims

###### C1

```text
A new ServiceNow, Jira or Azure DevOps connection starts with its tracker types on the levels the tracker fills and Connection mapping shows what the admin kept or changed.
```

```text
A ServiceNow board finds no Incident items and the first Team cannot be created without a visit to Connection mapping.
```

ProposedItemTypes

```text
a tracker kind and the admin chosen lists per held level
```

ProposedItemTypes\.For and IConnectionMappingAdministration\.SetStartingTypes

CreateConnectionWizard and Connection mapping read

```text
Read of the mapping after SetStartingTypes; the step rows in the wizard
```

```text
An old client creates without the call and keeps the create defaults; a direct type add on Connection mapping.
```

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

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelMappedOn\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelMappedOnDto\.cs

Create

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated, not hand edited.
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Levels\/LevelMappedOn\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsMappedOnTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~LevelsMappedOnTest
pnpm --dir Lighthouse.Frontend test LevelsBox.mappedOn
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

None.

None.

#### Public oracle

```text
Through IOrganisationStructureQuery.ConnectionsMappingEachLevel on the in-process harness with one Jira connection mapping level 1 only; in LevelsBox read the Levels table while the route is pending, failing and answered.
```

```text
Level 1 lists the connection name, level 2 lists none; the table shows at once; the Mapped cell has no marker while loading, shows Could not read with Try again on failure, shows not set up yet with the link Set up in Connection mapping for level 2 and no marker for level 1.
```

```text
Marking a mapped level, or marking any level while loading or failed, or counting an empty list as mapped, fails it.
```

##### Promises

P2

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

OrganisationStructureQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:8

Extend

```text
Read-side port of the structure and mappings (ADR-298); gains the per-level connection names.
```

LevelsInReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:14

Reuse

```text
Decides which levels a connection tracker fills.
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:20

Extend

```text
Owns every levels route.
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:139

Extend

```text
The Levels table; gains the Mapped column and its keyed query.
```

LevelMappedOn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelMappedOn\.cs\:1

CreateNew

```text
Read model of one level and its connection names; LevelView stays unchanged for its many callers.
```

IOrganisationStructureQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs\:3

Extend

```text
The read-side port; gains one member.
```

LevelMappedOnDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelMappedOnDto\.cs\:1

CreateNew

```text
Wire shape of the mapped-on answer; LevelDto stays unchanged.
```

paths

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
Generated contract document, regenerated by the existing writer.
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:28

Extend

```text
Owns the levels calls of the frontend.
```

LevelMappedOn\.ts

Lighthouse\.Frontend\/src\/models\/Levels\/LevelMappedOn\.ts\:1

CreateNew

```text
Zod schema of the mapped-on answer beside Level.ts.
```

ConnectionMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:11

Extend

```text
The mapping owns its lists and UsesItemTypes; the mapped rule belongs there, not in the query.
```

##### Impact

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:49

Changed

```text
One new route; GET levels and LevelDto unchanged.
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IOrganisationStructureQuery\.cs\:1

Changed

```text
One member added; one implementation; doubles found by the compiler.
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:18

Changed

```text
One method and schema; the LevelsBox tests mock it.
```

wire

Lighthouse\.Backend\/openapi\/v1\.json\:1

Migrated

```text
Regenerated.
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:31

Changed

```text
Gains IsMappedOn; existing members unchanged.
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelMappedOn\.cs\:1

Changed

```text
New read model.
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/OrganisationStructureQuery\.cs\:8

Changed

```text
Gains ConnectionsMappingEachLevel and takes IConnectionReader by constructor injection; registered by the module container.
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelMappedOnDto\.cs\:1

Changed

```text
New DTO.
```

consumer

Lighthouse\.Frontend\/src\/models\/Levels\/LevelMappedOn\.ts\:1

Changed

```text
New schema.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:139

Changed

```text
Gains the Mapped column; the other columns and tests unchanged.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
LevelsBox.tsx holds one table component with small private row components and no several types; no move makes the Mapped column easier. Every other touched file holds one type or is new.
```

##### Boundaries

```text
IOrganisationStructureQuery.ConnectionsMappingEachLevel on the in-process harness; LevelsController GET levels/mapped-on; LevelsBox
```

###### Driven ports

```text
IConnectionMappingStore
```

```text
IConnectionReader
```

```text
IOrganisationStructureStore
```

```text
Controller to read-side query to domain and driven ports.
```

###### Failures

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L3

```text
A level lists exactly the connections whose tracker fills it and whose connector uses no item types or whose mapping lists at least one type on it; a connection with no stored rows counts by its create defaults.
```

Invariant

Application

OrganisationStructureQuery

###### Treatment

Broad

###### Generator

```text
Sets of connections with tracker, optional stored lists per held level, over 1 to 4 held levels
```

up to 5 connections\, 4 levels\, 3 types per list

seed printed on failure and replayable\; fixed seed in the default suite

###### Must include

```text
a Linear connection; a ServiceNow connection; a level with only empty lists; a connection with nothing stored
```

one query per generated world

```text
none: a failure is reproduced by replaying its printed seed; no shrinking is claimed
```

```text
A reference function written from the rule in the statement over the generated world, not the production query
```

```text
Count a stored empty list as mapped; a generated world with an empty list fails.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
The Levels table marks not set up yet only for a level that no connection maps and never while the mapping is unread.
```

```text
An admin is told a level needs setting up when it is mapped, or is not told when units find no items.
```

OrganisationStructureQuery

```text
the held levels and every connection with its mapping
```

IOrganisationStructureQuery\.ConnectionsMappingEachLevel

LevelsBox Mapped column

```text
Connection names per level in the answer; the cell text
```

```text
None: the cell reads only the new route.
```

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
