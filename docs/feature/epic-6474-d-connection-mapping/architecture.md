# Architecture brief: epic\-6474\-d\-connection\-mapping

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
S3 server side: the existing feature A refusal (400 team-item-type-not-on-level or portfolio-item-type-not-on-level, every role) already refuses a type an admin-written level does not list, and IUnitItemTypes already resolves against the new connection after a connection change, so S3 adds no backend behaviour; it reads GET connection-mappings/{connectionId}. The forms offer only the mapped types as checkboxes, untick only, for everyone. Load from board ticks the board types the level lists, in the list spelling, and names each other one; a connection change keeps the ticked types the new connection lists on that level and names the dropped ones; with none left on a connector that uses types it shows Pick at least one type. with Save disabled. With one connection the field is picked and hidden. Linear (usesItemTypes false) reads Item types are not used by Linear. The pure rules live in components/Common/WorkItemTypes/mappedTypes.ts (CreateNew).
```
Governed slices: S3

#### D2

```text
S4 is frontend only: OnboardingStepper reads useLevels for the sentence ({Teams} work on {Work Items}, which roll up into {Features} of {Portfolios}. with two levels; {Teams} work on {Work Items}. with one) and shows Rename in Organization only when useRbac says System Admin and the licensing hook says Premium (the pair TerminologyConfiguration uses). The choice shows while level 2 exists and no Portfolio exists; Teams only calls the existing useLevelAboveChanges removal (DELETE levels/Portfolio, feature C), which reports LevelRemoved and refreshes levels, words and unit lists; the Portfolio step then leaves through the existing hasPortfolioLevel. Yes writes nothing.
```
Governed slices: S4

#### D3

```text
Paradigm: object_oriented, as CLAUDE.md and features A to C evidence it (ConnectionMapping and OrganisationStructure aggregates, outcome sum types, application services behind ports, controllers in API/ that only translate outcomes to HTTP). Every mapping decision lives on ConnectionMapping in Modules/OrganisationSetup/Domain/Mapping; the application service loads, asks the aggregate, saves and publishes.
```
Governed slices: S1, S2, S3

#### D4

```text
Domain carrier (Domain/Mapping/ConnectionMapping.cs, Extend): Add(LevelId, ItemTypeName) and Remove(LevelId, ItemTypeName) return MappingEditOutcome {Changed(ConnectionMapping), AlreadyOnLevel(spelling held), NotOnLevel} (Domain/Mapping/MappingEditOutcome.cs); S2 adds CopyFrom(ConnectionMapping source, IReadOnlyCollection<LevelId> levels) returning MappingCopy (Domain/Mapping/MappingCopy.cs: per level the new list and the types removed, IsAlreadyTheSame). Every change sets the edited levels to MappingOrigin.WrittenByAdmin, never back, so a level an admin wrote refuses unmapped types on every unit save (feature A). NarrowedSubset(LevelId, IReadOnlyList<string> subset) returns SubsetChange {Unchanged, Narrowed(types, dropped), Respelled(types)} (Domain/Mapping/SubsetChange.cs): the subset intersected with the level list ignoring case, in the list spelling. ItemTypeName (Domain/Mapping/ItemTypeName.cs, CreateNew value object) refuses an empty or blank name and holds it trimmed. A unit applies a SubsetChange through the existing WorkTrackingSystemOptionsOwner.ReadOnly with ConnectionMapping.NeedsItemTypes, so the needs-a-type mark keeps its one writer path.
```
Governed slices: S1, S2

#### D5

```text
Application port (Application/Mapping/IConnectionMappingAdministration.cs and ConnectionMappingAdministrationService.cs, CreateNew; scoped, no per-process state): Read(connectionId) -> MappingRead {Found(ConnectionMappingDetail), ConnectionNotFound}; ReadersOf(connectionId, level, type) -> the units that tick it; Add(connectionId, level, type, version); Remove(connectionId, level, type, version, confirmedUnits); S2 adds CopyPreview(targetId, sourceId) and Copy(targetId, sourceId, targetVersion, sourceVersion, confirmedUnits). Writes answer MappingWriteOutcome (Application/Mapping/MappingWriteOutcome.cs): Done, ConnectionNotFound, LevelNotFound, TypeMissing, AlreadyOnLevel(type), NotOnLevel(type), ChangedMeanwhile, ConnectorUsesNoItemTypes, and for S2 SameConnection, DifferentTrackerKind, AlreadyTheSame. Rejected: extending LevelAdministrationService (it writes the structure aggregate; the mapping is another aggregate with its own store and reasons to change).
```
Governed slices: S1, S2

#### D6

```text
Driving adapter API/ConnectionMappingsController.cs (CreateNew; controllers live in API/), routes under api/v1 and api/latest: GET connection-mappings/{connectionId} [SignedInOnly] answers ConnectionMappingDto {connectionId, usesItemTypes, version, levels: [{level, unitCount, types: [{name, onBothLevels}]}]} for the levels the structure holds (S1; read again by the unit forms in S3); GET connection-mappings/{connectionId}/levels/{level}/readers?type= [RbacGuard SystemAdmin] answers [{unitId, name}] (S1); POST connection-mappings/{connectionId}/levels/{level}/types {type, version} and POST connection-mappings/{connectionId}/levels/{level}/removals {type, version, confirmedUnitIds} [RbacGuard SystemAdmin, any licence] (S1); GET connection-mappings/{connectionId}/copy-preview?from= and POST connection-mappings/{connectionId}/copies {from, targetVersion, sourceVersion, confirmedUnitIds} [RbacGuard SystemAdmin, any licence] (S2). Refusals live in API/Helpers/MappingRefusals.cs (CreateNew) as problem bodies whose detail states what, why and how: 404 connection-not-found; 400 level-not-found; 400 item-type-missing; 409 item-type-already-on-level; 409 item-type-not-on-level; 400 connector-uses-no-item-types (Linear does not use types; nothing to map.); 409 mapping-changed-meanwhile (The mapping or the units reading it changed since you looked. Load the mapping again and confirm.); 400 same-connection; 400 different-tracker-kind (Copy a mapping only from a connection to the same kind of tracker.); 409 mapping-already-the-same (The mapping is already the same.). Rejected: one PUT of the whole mapping (it loses which units the admin confirmed).
```
Governed slices: S1, S2, S3

#### D7

```text
Concurrency (checked by the Quint model mapping_edit.qnt): every admin write is decided on what the admin saw. GET answers version, the ConcurrencyToken of each stored level row joined in level order. An admin write first takes each level row it changes by compare-and-set on the version sent (ExecuteUpdateAsync where ConnectionId and LevelKey match and ConcurrencyToken equals the sent one, setting a new token; one affected row per level or 409 mapping-changed-meanwhile), only then reads the units that tick a dropped type, narrows them and commits, all in one transaction run by the execution strategy. A removal or copy whose units found now differ from confirmedUnitIds answers 409 mapping-changed-meanwhile and rolls back. A unit save or create that resolves its types against a stored level row confirms that row unchanged in the same SaveChanges: UnitItemTypes stages the row with its read token as the original value (IConnectionMappingStore.ConfirmUnchanged), so EF updates it conditionally without changing it, and a concurrent admin edit fails the save as the existing unit save conflict (409). Two unit saves do not conflict with each other. A connection with no row yet gets the create defaults inside the admin write, as ForConnection does today; a concurrent insert loses on the key and answers 409 mapping-changed-meanwhile. Rejected: intersecting a subset with the mapping at fetch time (ADR-274 rule 5 as drafted; not built, and it moves a mapping read into Work Items and the fingerprint); a database-wide lock or serializable isolation (provider-specific); bumping the level token on every unit save (two Team saves would refuse each other).
```
Governed slices: S1, S2, S3

#### D8

```text
Domain events: no new event. After commit, a removal or copy that narrowed or respelled units publishes the existing ConnectionFetchShapeChanged(ConnectionId, TeamIds, PortfolioIds) from Modules/OrganisationSetup/Contracts with exactly those units; Work Items reacts through the existing ConnectionFetchShapeChangedUpdateTriggerHandler, which triggers a refresh of each, Teams first; the Team and Portfolio updaters keep a unit marked needs-item-types without fetching, as today. An add changes no unit and publishes nothing. ADR-274 rules 7 and 8 named a ConnectionItemTypesChanged event; the existing event replaces it, since it already means the fetch of these units changed and already has its one reactor. Rejected: a new ConnectionItemTypesChanged (no consumer reads Added or Removed; a second event and handler for the same refresh).
```
Governed slices: S1, S2

#### D9

```text
The count in {n} {Teams} on this connection could read it comes from IUnitReader.TeamCountsByConnection and PortfolioCountsByConnection (Reuse), answered per level as unitCount; the readers named before a removal come from IUnitReader.TeamsStoredOnConnection and PortfoliosStoredOnConnection filtered by ConnectionMapping.NarrowedSubset, the same decision the write applies, so the preview and the write name the same units.
```
Governed slices: S1, S2

#### D10

```text
Frontend: models/Mapping/ConnectionMapping.ts (zod schema), services/Api/ConnectionMappingService.ts registered in ApiServiceContext, hooks/useConnectionMapping.ts over usePageFreshQuery with key [connection-mapping, connectionId] (keyed, so a late answer for another connection never lands); every mapping write invalidates that key. Organization gets the tab slug connection-mapping, label Connection mapping, right after Structure & terms, whoMayOpen system-admin (SettingsTab.ts, settingsAreas.ts, settingsPanels.tsx). pages/Settings/Organization/ConnectionMappingTab.tsx lists the connections from the existing connections read as MUI sub-tabs and renders ConnectionMappingLevels per connection: a row of chips per level (warning icon when onBothLevels, one warning line under the rows per such type), + Add type opening AddItemTypeDialog, a chip delete opening RemoveItemTypeDialog, which reads the readers first. Level and unit words come from useLevels and useTerminology, never Epic or Story.
```
Governed slices: S1, S2, S3

#### D11

```text
Loading and failure looks, reusing existing ones: Connection mapping tab: a lone spinner (the WidgetBody lone-spinner look) until the connections and the selected mapping are loaded; on failure Could not load the mapping. with Try again calling askAgain, never an empty mapping. Add and remove dialogs: Save disabled while saving; a failed or refused write keeps the dialog open with the couldNotSave.ts sentence; a 409 mapping-changed-meanwhile reloads the mapping and the readers. Copy dialog (S2): lone spinner while the preview loads; Could not copy. Try again. on a failed preview or copy, dialog stays open. Unit forms (S3): while the mapping loads, the current types as read-only chips beside a small spinner; on failure Could not load the types. Your selection is kept. with the stored selection unchanged. Set-up (S4): while the levels load or when they fail, the steps show without the sentence and the choice (useLevels keeps two levels while unknown).
```
Governed slices: S1, S2, S3, S4

#### D12

```text
Usage data confirmed as DEVOPS answered: no new event for S1, S2 and S3; S4 removes level 2 through the existing useLevelAboveChanges path, which reports the existing LevelRemoved (35) after the 204. Nothing is added to UsageDataEventName or docs/settings/usagedata.md.
```
Governed slices: S1, S2, S3, S4

#### D13

```text
Context map (ADR-270 and ARCHITECTURE.md section 4 are updated at finalize): Organisation set-up owns mapping edits, copies and unit subsets; Work Items reacts to ConnectionFetchShapeChanged by refreshing the narrowed units; Tracker integration is used only through the existing board read for Load from board. New glossary terms in Organisation set-up: connection mapping, mapped type, copy mapping (replace a connection mapping per level with one of the same tracker kind), type on both levels (allowed, warned). UI surfaces (ADR-271): Organization, Connection mapping (new tab, a sub-tab per connection); Team and Portfolio settings and create wizards; the Overview first-run set-up.
```
Governed slices: S1, S2, S3, S4

#### D14

```text
Claim-to-checker map: the safety claim that no unit ticks a type its connection no longer maps to its level, under an admin edit (add, remove or copy, each a replacement of a level list) racing a unit save, is checked by Quint on docs/feature/epic-6474-d-connection-mapping/models/mapping_edit.qnt (quint run and quint verify with Apalache); Quint suffices because it is a state invariant over a two-writer protocol, so TLA+/TLC and Agda are not needed. Copy, narrowing, already-the-same, the two-level warning and the Load from board partition are pure functions: laws with seeded-generator tests on the backend (no PBT library there) and fast-check on the frontend, not a model. No liveness claim: every operation is one synchronous request that answers or refuses; the refresh after a narrowing is the existing queue, unchanged.
```
Governed slices: S1, S2

#### D15

```text
Open, owner Product (each built as the recommendation until Product answers, because each changes what a user sees and no walk-through settles it): (1) the sub-tab name of a connection without an address (CSV, any connector without a URL): recommended the connection name, and the host of its URL otherwise; (2) the Add type dialog for an empty name and for a type already on the level: recommended Needs a name and {type} is already on this level., both with Add disabled; (3) a failed or changed-meanwhile add or removal: recommended Could not save. Try again. in the open dialog, which reloads the units; (4) whether a level still on its create defaults keeps taking the types a unit names through the API (maintainer option 1 of 2026-11-29, stated until feature D): recommended keep, since the forms never add and API-created units on a fresh connection still work; ending it is a change in ConnectionMapping.Resolve; (5) the first-run Teams-only choice shows only to System Admins, because removing a level is System Admin only: recommended.
```
Governed slices: S1, S3, S4

### Constraints

#### K1

```text
An item type name is non-empty after trimming; the authority sets no maximum length and none is added (unit type lists store unbounded text today). Within one level of one connection a type appears once, ignoring case; across levels a type may repeat, with the warning, never blocked.
```

#### K2

```text
Mapping writes (add, remove, copy) are System Admin only on every licence; the mapping read is for any signed-in user; the readers preview is System Admin only. Unit forms never add a type, for anyone. A connector without item types (Linear) has nothing to map and refuses writes; a copy needs another connection of the same tracker kind.
```

#### K3

```text
New backend code lives in Modules/OrganisationSetup plus driving adapters in API/; no repository or DbContext outside module adapters; no migration is needed (ConnectionLevelMappings already carries ItemTypes, Origin and ConcurrencyToken); any migration is expand-only through Create-Migration.ps1. American spelling; configurable terms rendered from levels and Terminology; no code comment cites an internal id.
```

#### K5

```text
Maintainer, 2026-11-27: the sketches of slices 08, 09 and 11 as recorded in the walk-through; M4 stands (no Add in unit forms, for anyone); renaming levels stays Premium, so 'Rename in Organization' in the set-up shows only for System Admins with Premium; the first-run Teams-only choice moved from slice 15 to slice 11; Copy mapping from… is its own slice 08b.
```

#### K6

```text
Maintainer, 2026-12-02: slice 08b is a 'Copy mapping from…' button above the level rows opening a preview dialog; only a connection of the same tracker kind can be the source; the copy replaces the target's mapping.
```

#### K7

```text
Maintainer, 2026-11-27: a type may sit on several levels of one connection, with a non-blocking warning; each unit's query separates the items.
```

### Reuse

ConnectionMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:10

Extend

```text
The aggregate that already owns the level lists, their spelling, the origin and the two-level check; add, remove, copy and narrowing are decisions about its own data.
```

IConnectionMappingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs\:5

Extend

```text
The one store of mappings; gains LoadForChange with the row versions, the compare-and-set write and ConfirmUnchanged for unit saves.
```

ConnectionMappingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:9

Extend

```text
Its level rows already carry the ConcurrencyToken EF treats as a concurrency token; no new table.
```

UnitItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:9

Extend

```text
The one place every unit save and create resolves its types against the mapping; it is where the save confirms the level row it resolved against.
```

ConnectionFetchShapeChanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/ConnectionFetchShapeChanged\.cs\:5

Reuse

```text
Already the fact that these units now fetch differently, with Work Items as its reactor; a narrowing is that fact.
```

ConnectionFetchShapeChangedUpdateTriggerHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Policies\/ConnectionFetchShapeChangedUpdateTriggerHandler\.cs\:8

Reuse

```text
Triggers a refresh of each named Team and Portfolio, Teams first; nothing to add.
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:21

Reuse

```text
Already answers unit counts per connection and the units stored on a connection; the count and the readers come from it.
```

ReadOnly

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:39

Reuse

```text
The one writer of a unit subset, its old column and the needs-item-types mark; narrowing goes through it.
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:9

CreateNew

```text
LevelAdministrationService is the closest owner of admin writes but changes the structure aggregate under its own token; the mapping is another aggregate with its own store, versions and reasons to change.
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:17

CreateNew

```text
LevelsController serves the levels resource; mappings are a resource per connection with their own routes.
```

usePageFreshQuery

Lighthouse\.Frontend\/src\/hooks\/usePageFreshQuery\.ts\:1

Reuse

```text
The house keyed shared read with isFailed and askAgain; useConnectionMapping is one call to it, as useLevels is.
```

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
HTTP api/latest/connection-mappings (API/ConnectionMappingsController.cs) calling IConnectionMappingAdministration; unit saves and creates through IUnitSettings and IUnitLifecycle (unchanged ports); frontend components calling ConnectionMappingService, LevelService and the existing unit services
```

#### Driven ports

```text
IConnectionMappingStore (Adapters/Persistence/ConnectionMappingStore.cs)
```

```text
IUnitReader and IUnitStore (unit counts, readers, narrowing)
```

```text
IRepository<WorkTrackingSystemConnection> (tracker kind and name)
```

```text
IOrganisationStructureStore (levels the structure holds)
```

```text
IDomainEventDispatcher (ConnectionFetchShapeChanged)
```

```text
API controllers -> OrganisationSetup Application ports -> Domain/Mapping; adapters implement Application ports; Domain reaches only the shared kernel and Models; Work Items reaches OrganisationSetup only through Contracts (OrganisationSetupModuleBoundariesArchUnitTest).
```

#### Failures

##### B1

```text
An admin write whose sent version no longer matches a level row, or whose confirmed units differ from the units found after the row is taken
```

Refusal

```text
409 mapping-changed-meanwhile; nothing written, no event; the dialog reloads the mapping and readers
```

##### B2

```text
A unit save or create resolved against a level row that an admin edit changed before the save committed
```

Refusal

```text
The existing unit save conflict 409; nothing saved; the form reloads and offers the current types
```

##### B3

```text
The database is unreachable during a mapping write
```

Indeterminate

```text
500 from the host; the transaction rolls back; the dialog stays open with Could not save. Try again. (S1) or Could not copy. Try again. (S2)
```

##### B4

```text
The connection was deleted between the read and the write, or the copy source is gone
```

Refusal

```text
404 connection-not-found; the tab reloads the connections
```

### Observations

```text
GET connection-mappings/{connectionId}: per level the types in list order and spelling, onBothLevels per type, unitCount, usesItemTypes and version
```

ConnectionMappingDto

```text
MappingOrigin (CreateDefaults versus WrittenByAdmin) and who wrote a type
```

```text
A unit subset as the unit settings read answers it (workItemTypes, needsItemTypes)
```

TeamSettingDto

```text
Whether a type left the subset by a removal, a copy or a connection change
```

```text
The copy preview: per level the resulting list, removed types, units that stop reading a type, units left with none, alreadyTheSame
```

MappingCopyPreviewDto

```text
The order in which removals and adds are applied inside the one transaction
```

### Equality

ConnectionMappingDto

```text
Two mappings of one connection are equal when every level the structure holds lists the same types in the same order with the same spelling (ordinal); version is excluded. Already the same is this equality between the source and target lists per level.
```

### Constructors

ItemTypeName\.From

static ItemTypeNameOutcome From\(string raw\) \(Named\(ItemTypeName\) \| Missing\)

ConnectionMapping\.Add

MappingEditOutcome Add\(LevelId level\, ItemTypeName type\)

ConnectionMapping\.Remove

MappingEditOutcome Remove\(LevelId level\, ItemTypeName type\)

ConnectionMapping\.CopyFrom

MappingCopy CopyFrom\(ConnectionMapping source\, IReadOnlyCollection\<LevelId\> levels\)

ConnectionMapping\.NarrowedSubset

SubsetChange NarrowedSubset\(LevelId level\, IReadOnlyList\<string\> subset\)

### Laws

#### L1

```text
After any admin edit committed alongside or against unit saves, every unit subset is contained in its connection list for its level, ignoring case (noUnmappedTick).
```

Invariant

Application

ConnectionMappingAdministrationService

##### Treatment

Finite

###### Cases

```text
removal committed while a unit save resolved before it: the save is refused 409
```

```text
unit save committed before the removal takes the row: the removal narrows that unit too
```

```text
two unit saves on one level: both saved
```

```text
The interleavings are a finite protocol checked in Quint; the port tests pin the two race outcomes by staging the save between read and commit.
```

##### Evidence

docs\/feature\/epic\-6474\-d\-connection\-mapping\/models\/mapping\_edit\.qnt

#### L2

```text
Narrowing keeps every type still listed and drops only types no longer listed: NarrowedSubset(level, s) equals the level list filtered to members of s ignoring case, in list spelling and order, and a unit keeps its subset when nothing it ticks left the list.
```

Algebraic

Domain

ConnectionMapping

##### Treatment

Broad

###### Generator

```text
level lists and subsets drawn from a pool of 8 type names with random case variants
```

0 to 6 types per list

fixed seeds 1 to 200\, printed on failure

###### Must include

```text
a subset holding a case variant of a listed type
```

```text
an empty level list
```

None.

```text
drop one type at a time from the failing input and rerun
```

```text
a reference filter over plain string lists compared with OrdinalIgnoreCase
```

```text
an implementation that compares ordinally, or keeps the subset spelling
```

##### Evidence

None.

#### L3

```text
Adding a type ticks it for no unit: every unit subset and needs-item-types mark is unchanged by Add, and the type appears last on that level.
```

Invariant

Application

ConnectionMappingAdministrationService

##### Treatment

Finite

###### Cases

```text
add to a level whose units tick other types
```

```text
add a type already on the other level: accepted with onBothLevels on both
```

```text
add a case variant of a type on the level: 409 item-type-already-on-level
```

```text
A single transition with three distinct cases.
```

##### Evidence

None.

#### L4

```text
The readers previewed for a removal are exactly the units the removal narrows.
```

Invariant

Application

ConnectionMappingAdministrationService

##### Treatment

Finite

###### Cases

```text
two Teams tick Spike, one does not: preview and narrowed set are the two
```

```text
a Team whose only type is removed is named and marked needs-item-types
```

```text
Both use NarrowedSubset; examples pin the two outcomes.
```

##### Evidence

None.

#### L5

```text
A type is flagged onBothLevels exactly when both levels the structure holds list it, ignoring case.
```

Invariant

Domain

ConnectionMapping

##### Treatment

Finite

###### Cases

```text
Epic on both levels
```

```text
epic and Epic on the two levels
```

```text
level 2 removed: no flag
```

```text
Existing TypesOnBothLevelsIn decides it; three cases cover it.
```

##### Evidence

None.

### Refuted

```text
ADR-274 rule 5 as drafted: a race between a type removal and a unit save is harmless because what a unit reads is its subset intersected with the mapping.
```

```text
No read-time intersection exists: WorkItemService and FetchFingerprint read the stored WorkItemTypes, so the subset carrier itself must exclude the unmapped type; the cure is the commit protocol, not a new guard at fetch.
```

```text
A Team save resolves Spike against the list, the admin removal commits reading the Team without Spike, the save commits Spike: the Team fetches Spike forever (quint mutant m2 and m1 traces).
```

### Claims

#### C1

```text
No unit subset holds a type its connection no longer lists for its level after an admin edit commits.
```

```text
A unit keeps fetching and counting items of a type the admin removed, while the confirmation told them it stops.
```

ConnectionMappingAdministrationService

```text
An admin add, removal or copy request with its version and confirmed units; a unit save or create with its types
```

ConnectionMapping\.NarrowedSubset

WorkItemService and FetchFingerprint through WorkTrackingSystemOptionsOwner\.WorkItemTypes

```text
GET team or portfolio settings workItemTypes after the edit
```

```text
A previous release after rollback writes WorkItemTypes (handled by the existing start-up re-derivation); DemoDataFactory sets types through ReadOnly with create defaults; direct database edits; the CreateDefaults widening, which only adds to a list
```

### States

Admitted

```text
A type listed on both levels of one connection, flagged with the warning
```

None.

Admitted

```text
A unit with an empty subset on a connector that uses types, marked needs-item-types and not fetched
```

None.

Excluded

```text
A unit ticking a type its connection level does not list after an admin edit commits
```

None.

Excluded

```text
One type twice on one level, ignoring case
```

None.

Excluded

```text
A copy between connections of different tracker kinds, or onto itself
```

None.

Unknown

```text
A connection deleted while an admin edit holds its rows: the delete path is outside this feature
```

nw\-solution\-architect

### Models

Quint

docs\/feature\/epic\-6474\-d\-connection\-mapping\/models\/mapping\_edit\.qnt

##### Properties

noUnmappedTick

Invariant

```text
every unit subset is contained in the level list
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

##### Atoms

State

mapping

ConnectionLevelMappingRecord\.ItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionLevelMappingRecord\.cs\:11

None.

State

token

ConnectionLevelMappingRecord\.ConcurrencyToken

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionLevelMappingRecord\.cs\:17

None.

State

subsets

WorkTrackingSystemOptionsOwner\.ItemTypeSubset

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:27

None.

Action

adminTakesTheRow

ConnectionMappingStore\.TakeIfUnchanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:9

```text
one conditional UPDATE per level row
```

Action

adminReadsUnits

ConnectionMappingAdministrationService\.ReadersOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

None.

Action

adminCommits

ConnectionMappingAdministrationService\.Remove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

```text
one transaction
```

Action

unitCommits

IConnectionMappingStore\.ConfirmUnchanged

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:9

```text
inside the unit SaveChanges
```

##### Assumptions

```text
One connection, one level, two units, one admin edit and one unit save per behaviour
```

```text
Row locks are held until commit and reads after taking a row see committed data (Postgres read committed; SQLite single writer)
```

##### Mutants

###### N3

```text
m1: the admin reads the units that tick a dropped type before taking the row
```

###### Kills

noUnmappedTick

###### N4

```text
m2: the unit save commits without confirming the level row unchanged
```

###### Kills

noUnmappedTick

### Closure

```text
unit subsets after an admin edit
```

Safety

Pass

DesignedNotBuilt

```text
noUnmappedTick holds in quint run (20000 samples, 10 steps) and quint verify (8 steps); both mutants violate it
```

##### Evidence

docs\/feature\/epic\-6474\-d\-connection\-mapping\/models\/mapping\_edit\.qnt

```text
admin-written mapping
```

Inhabitation

Pass

DesignedNotBuilt

```text
An admin add on a stored or not yet stored connection produces a WrittenByAdmin level listing the type (S1 public oracle)
```

##### Evidence

None.

```text
mapping, copy, unit types and set-up
```

PublicReachability

Pass

DesignedNotBuilt

```text
S1 and S2 reach api/latest/connection-mappings through ConnectionMappingsController and the Organization tab; S3 reaches the unit forms through GET connection-mappings; S4 reaches the Overview stepper through GET and DELETE levels
```

##### Evidence

None.

```text
mapping edits
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: every operation is one synchronous request that answers or refuses; the refresh after a narrowing is the existing queue, unchanged by this feature
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: nobody saves a unit while an admin edits its level (negated)
```

```text
Every subset stays inside its list
```

```text
The later writer is refused 409 and re-reads
```

```text
A unit keeping a removed type
```

```text
None beyond the bypasses named in the claim
```

nw\-solution\-architect

#### Y2

Stressor

```text
Assumption: the admin screen is current when confirming (negated: another admin or a new tick in between)
```

```text
Only the confirmed units are narrowed
```

```text
409 mapping-changed-meanwhile and a reload
```

```text
Narrowing a unit the admin was not shown
```

```text
None
```

nw\-solution\-architect

#### Y3

Stressor

```text
Assumption: the copy source stays as previewed (negated)
```

```text
The copy applies what the preview showed
```

```text
409 via sourceVersion
```

```text
A copy different from its preview
```

```text
None
```

nw\-solution\-architect

#### Y4

Bypass

```text
A previous release after rollback writes WorkItemTypes outside the protocol
```

```text
The start-up re-derivation narrows such a unit to the list (feature A rule 13)
```

```text
Until the next start the old release reads its own column
```

```text
This release fetching an unmapped type
```

```text
Covered by the existing migrator check
```

nw\-solution\-architect

#### Y5

SinglePointOfFailure

```text
The database holding mapping rows and units
```

```text
A write commits whole or not at all
```

```text
500 and a retry by the admin
```

```text
A list changed without its narrowed units
```

```text
Availability of the database is out of scope
```

nw\-platform\-architect

#### Y6

Stressor

```text
Second set, walked against the finished design: level 2 removed while a connection holds Portfolio rows
```

```text
GET and copy cover only the levels the structure holds; stored Portfolio rows stay for an add-back (feature C)
```

```text
Rows of a removed level are neither shown nor copied
```

```text
Showing or editing a level that does not exist
```

```text
Walkthrough, not executed; the S1 oracle includes a one-level case
```

nw\-solution\-architect

#### Y7

Stressor

```text
Second set: a Linear connection, and a connection without a mapping row (walkthrough)
```

```text
Linear answers usesItemTypes false and refuses writes; a missing row reads as create defaults and is created by the first write
```

```text
None
```

```text
An empty mapping shown as a failure, or a write that creates two rows
```

```text
Concurrent first writes resolve on the key as 409
```

nw\-solution\-architect

### Architectural tests

#### T1

```text
New mapping types stay in their Organisation set-up layers: Domain reaches only the kernel and Models, Application reaches no API, adapter or EF Core; covers every later type of the module.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest
```

#### T2

```text
No repository or DbContext outside the module adapters (the compare-and-set and ConfirmUnchanged live in ConnectionMappingStore).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~RepositoryLeakRatchetArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ItemTypeName\.cs

Create

```text
value object: a trimmed non-empty type name
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/MappingEditOutcome\.cs

Create

```text
Changed, AlreadyOnLevel, NotOnLevel
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/SubsetChange\.cs

Create

```text
Unchanged, Narrowed, Respelled
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

```text
Add, Remove, NarrowedSubset; edited levels become WrittenByAdmin
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs

Create

```text
driving application port: Read, ReadersOf, Add, Remove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Create

```text
takes the rows, reads readers, narrows, commits, publishes ConnectionFetchShapeChanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs

Create

```text
closed write outcomes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingForChange\.cs

Create

```text
a mapping with the level row versions it was read at
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingDetail\.cs

Create

```text
read model: levels, types, onBothLevels, unit counts, version, usesItemTypes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs

Extend

```text
LoadForChange, TakeIfUnchanged, ConfirmUnchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs

Extend

```text
compare-and-set by ExecuteUpdateAsync; ConfirmUnchanged stages the row with its read token as original value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs

Extend

```text
a save confirms the level row it resolved against unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
registers IConnectionMappingAdministration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Create

```text
GET mapping, GET readers, POST types, POST removals
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs

Create

```text
problem bodies with what, why and how
```

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts

Create

```text
type and zod schema
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Create

```text
getMapping, getReaders, addType, removeType
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
registers connectionMappingService
```

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts

Create

```text
keyed shared read of one connection mapping
```

Lighthouse\.Frontend\/src\/models\/Settings\/SettingsTab\.ts

Extend

```text
slug connection-mapping
```

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts

Extend

```text
Connection mapping tab after Structure & terms, system-admin
```

Lighthouse\.Frontend\/src\/pages\/Settings\/settingsPanels\.tsx

Extend

```text
panel of the new tab
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Create

```text
sub-tab per connection, loading and failure looks, Linear line
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Create

```text
chip rows per level and the two-level warning line
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddItemTypeDialog\.tsx

Create

```text
add with the could-read count
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx

Create

```text
removal confirmation naming the readers
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingRead\.cs

Create

```text
sum type Found(ConnectionMappingDetail Mapping) or ConnectionNotFound
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedLevel\.cs

Create

```text
record of one level in a mapping read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedType\.cs

Create

```text
record of one type with its two-level flag
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ReadersRead\.cs

Create

```text
sum type Found(units), ConnectionNotFound, LevelNotFound
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/UnitReading\.cs

Create

```text
record of a unit that ticks a type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs

Extend

```text
a save whose level-row confirmation fails answers UnitSaveOutcome.ChangedMeanwhile
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
createMockConnectionMappingService and connectionMappingService in createMockApiServiceContext
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingEditTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/ConnectionMappingTab.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingWireContractTest
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

None.

None.

#### Public oracle

```text
Backend, through IConnectionMappingAdministration built as the product builds it: on a Jira connection whose Team level an upgrade filled with Story, Bug, Spike and whose Portfolio level lists Epic, with Teams A and B ticking Spike and Team C ticking Story only: Read; Add Team-level Task with the read version; Add Portfolio-level Story; ReadersOf Team-level Spike; Remove Team-level Spike with the version and units A and B confirmed; Remove Team-level Bug with an old version; a unit save of Team C staged between a removal reading the row and committing; a Linear connection Read and Add. Frontend: render Organization, Connection mapping with services answering two connections, never answering, and failing then succeeding on Try again.
```

```text
Read answers both levels with unitCount 3 on the Team level and usesItemTypes true. Task is added last on the Team level, ticked by no Team, the level becomes WrittenByAdmin, no event. Story on the Portfolio level is accepted and flagged onBothLevels on both levels. ReadersOf names A and B. The removal leaves Story, Bug, Task, narrows A and B, marks a Team left with none needs-item-types, and publishes one ConnectionFetchShapeChanged naming A and B; a later Team save naming Spike is refused 400. The stale removal answers ChangedMeanwhile and changes nothing; the racing save is refused as a conflict and Team C keeps Story. Linear answers usesItemTypes false and refuses the add. The tab shows a sub-tab per connection, chips per level, + Add type, the add text {n} Teams on this connection could read it. None reads it until it is ticked., the removal text naming A and B and To move it to another level, Teams must tick it again there., the warning icon on both Story chips and the line under the rows; a lone spinner while loading; Could not load the mapping. with Try again on failure; Linear does not use types; nothing to map.
```

```text
An add that ticks the type for a unit; a removal that narrows a unit not confirmed or leaves one ticking Spike; a stale version written; an event on add or none on removal; a duplicate type on one level; an empty mapping shown while loading or on failure; the tab shown to a non-admin.
```

##### Promises

P1

#### Prefactoring

```text
Signature step, one behaviour-free commit before the oracle RED. Per touched file, nothing moves: ConnectionMapping.cs, IConnectionMappingStore.cs, ConnectionMappingStore.cs, UnitItemTypes.cs, UnitSettingsService.cs, OrganisationSetupModule.cs hold one type; ApiServiceContext.ts one interface with its context; settingsPanels.tsx one interface with its table; settingsAreas.ts constants and functions; SettingsTab.ts SettingsTab with the unions typing its fields (kept together by feature C); MockApiServiceProvider.ts a test helper; every new file one type or one sum type. The step adds the S1 decision signatures: IConnectionMappingAdministration with ConnectionMappingAdministrationService answering ConnectionNotFound for Read, ReadersOf, Add and Remove; MappingRead, ReadersRead, MappingWriteOutcome, ConnectionMappingDetail, MappedLevel, MappedType, UnitReading, MappingForChange as declared; IConnectionMappingStore.LoadForChange answering the mapping with an empty version, TakeIfUnchanged answering false, ConfirmUnchanged doing nothing, InOneTransaction running nothing and answering false; OrganisationSetupModule registering IConnectionMappingAdministration scoped; ConnectionMappingsController with its four routes and guards mapping Found to 200, ConnectionNotFound to 404 connection-not-found, LevelNotFound to 400 level-not-found, TypeMissing to 400 item-type-missing, AlreadyOnLevel to 409 item-type-already-on-level, NotOnLevel to 409 item-type-not-on-level, ChangedMeanwhile to 409 mapping-changed-meanwhile, ConnectorUsesNoItemTypes to 400 connector-uses-no-item-types, Done to 204; the frontend model and schemas, the service with every call rejecting, useConnectionMapping, the context entry, ConnectionMappingTab rendering nothing, the tab slug and panel, and the mock. Follow-up: the oracle compiles and fails on the business value.
```

```text
Every existing unit save, create, refresh and settings route answers as before; no tab or route changes for existing screens
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UnitReadsItsSubsetTest
pnpm --dir Lighthouse.Frontend exec tsc -b
```

#### Records

##### Decisions

```text
Signatures the S1 oracle compiles against (production code owned by the crafter, never acceptance supports). Backend, namespace Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping, no CancellationToken on the port, as ILevelAdministration: IConnectionMappingAdministration { Task<MappingRead> Read(int connectionId); Task<ReadersRead> ReadersOf(int connectionId, string level, string type); Task<MappingWriteOutcome> Add(int connectionId, string level, string type, string version); Task<MappingWriteOutcome> Remove(int connectionId, string level, string type, string version, IReadOnlyList<UnitId> confirmedUnits); } where level is the stored level key (Team, Portfolio) as LevelView.Level carries it, type is the raw name (the service builds ItemTypeName and answers TypeMissing), version is the opaque string the read answered, and confirmedUnits are UnitId values (Models; they carry the level, since Team and Portfolio numbers overlap). MappingRead: abstract record, private constructor, nested sealed records Found(ConnectionMappingDetail Mapping) and ConnectionNotFound. ConnectionMappingDetail(int ConnectionId, bool UsesItemTypes, string Version, IReadOnlyList<MappedLevel> Levels), Levels in ordinal order of the levels the structure holds; MappedLevel(string Level, int UnitCount, IReadOnlyList<MappedType> Types), Types in list order and spelling; MappedType(string Name, bool OnBothLevels). ReadersRead: abstract record with Found(IReadOnlyList<UnitReading> Units), ConnectionNotFound, LevelNotFound; UnitReading(UnitId Unit, string Name), Teams before Portfolios, each by number. MappingWriteOutcome: abstract record with Done, ConnectionNotFound, LevelNotFound, TypeMissing, AlreadyOnLevel(string Type), NotOnLevel(string Type), ChangedMeanwhile, ConnectorUsesNoItemTypes (S2 adds SameConnection, DifferentTrackerKind, AlreadyTheSame), Type in the spelling the level holds. The raced unit save answers the existing UnitSaveOutcome.ChangedMeanwhile (409). IConnectionMappingStore gains: Task<MappingForChange> LoadForChange(int connectionId, CancellationToken cancellationToken) (the stored mapping, or the create defaults, with its version; MappingForChange(ConnectionMapping Mapping, string Version) in Application/Mapping); Task<bool> TakeIfUnchanged(int connectionId, IReadOnlyCollection<LevelId> levels, string version, CancellationToken cancellationToken) (inside the open transaction: one conditional update per level row, false and nothing taken when any row moved); Task ConfirmUnchanged(int connectionId, LevelId level, CancellationToken cancellationToken) (stages the tracked level row so the caller SaveChanges updates it only where its token is unchanged); Task<bool> InOneTransaction(Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken) (execution-strategy transaction, commits when work answers true, rolls back otherwise). Wire (camelCase): GET answers {connectionId, usesItemTypes, version, levels: [{level, unitCount, types: [{name, onBothLevels}]}]}; readers answer [{level, id, name}]; POST types body {type, version}; POST removals body {type, version, confirmedUnits: [{level, id}]}. Race seam on the SQLite ServicePortHarness: the oracle decorates IUnitItemTypes, registered after AddOrganisationStructure so it wraps UnitItemTypes; its NarrowToItsLevel first calls the inner one (the save resolves its types and stages ConfirmUnchanged), then runs IConnectionMappingAdministration.Remove in a new service scope with its own DbContext, which commits, then returns; the save then reaches SaveChanges, the conditional update hits no row and the save answers ChangedMeanwhile, Team C keeping Story. The order is resolve, removal commits, save refused; a save started while the removal holds the row would wait on the SQLite write lock instead. Frontend: models/Mapping/ConnectionMapping.ts exports IConnectionMapping {connectionId: number; usesItemTypes: boolean; version: string; levels: IMappedLevel[]}, IMappedLevel {level: string; unitCount: number; types: IMappedType[]}, IMappedType {name: string; onBothLevels: boolean}, IUnitReading {level: string; id: number; name: string}, IUnitKey {level: string; id: number} and ConnectionMappingSchema and UnitReadingSchema (zod); services/Api/ConnectionMappingService.ts exports IConnectionMappingService { getMapping(connectionId: number): Promise<IConnectionMapping>; getReaders(connectionId: number, level: string, type: string): Promise<IUnitReading[]>; addType(connectionId: number, level: string, type: string, version: string): Promise<void>; removeType(connectionId: number, level: string, type: string, version: string, confirmedUnits: IUnitKey[]): Promise<void>; } and class ConnectionMappingService, refusals rejecting with ApiError carrying the problem code; IApiServiceContext gains connectionMappingService; hooks/useConnectionMapping.ts exports useConnectionMapping(connectionId: number): PageFreshRead<IConnectionMapping>; pages/Settings/Organization/ConnectionMappingTab.tsx default-exports ConnectionMappingTab: React.FC with no props; src/tests/MockApiServiceProvider.ts (an S1 target) exports createMockConnectionMappingService(): Mocked<IConnectionMappingService> and createMockApiServiceContext accepts connectionMappingService overrides.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ItemTypeName\.cs\:1

Changed

```text
New file: value object: a trimmed non-empty type name
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/MappingEditOutcome\.cs\:1

Changed

```text
New file: Changed, AlreadyOnLevel, NotOnLevel
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/SubsetChange\.cs\:1

Changed

```text
New file: Unchanged, Narrowed, Respelled
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:1

Changed

```text
Extended: Add, Remove, NarrowedSubset; edited levels become WrittenByAdmin; every caller of the changed members is in this slice
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs\:1

Changed

```text
New file: driving application port: Read, ReadersOf, Add, Remove
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Changed

```text
New file: takes the rows, reads readers, narrows, commits, publishes ConnectionFetchShapeChanged
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Changed

```text
New file: closed write outcomes
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingForChange\.cs\:1

Changed

```text
New file: a mapping with the level row versions it was read at
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingDetail\.cs\:1

Changed

```text
New file: read model: levels, types, onBothLevels, unit counts, version, usesItemTypes
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/IConnectionMappingStore\.cs\:1

Changed

```text
Extended: LoadForChange, TakeIfUnchanged, ConfirmUnchanged; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/ConnectionMappingStore\.cs\:1

Changed

```text
Extended: compare-and-set by ExecuteUpdateAsync; ConfirmUnchanged stages the row with its read token as original value; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitItemTypes\.cs\:1

Changed

```text
Extended: a save confirms the level row it resolved against unchanged; every caller of the changed members is in this slice
```

registration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Extended: registers IConnectionMappingAdministration; every caller of the changed members is in this slice
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Changed

```text
New file: GET mapping, GET readers, POST types, POST removals
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:1

Changed

```text
New file: problem bodies with what, why and how
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Changed

```text
New file: type and zod schema
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Changed

```text
New file: getMapping, getReaders, addType, removeType
```

registration

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Changed

```text
Extended: registers connectionMappingService; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts\:1

Changed

```text
New file: keyed shared read of one connection mapping
```

interface

Lighthouse\.Frontend\/src\/models\/Settings\/SettingsTab\.ts\:1

Changed

```text
Extended: slug connection-mapping; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts\:1

Changed

```text
Extended: Connection mapping tab after Structure & terms, system-admin; every caller of the changed members is in this slice
```

registration

Lighthouse\.Frontend\/src\/pages\/Settings\/settingsPanels\.tsx\:1

Changed

```text
Extended: panel of the new tab; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:1

Changed

```text
New file: sub-tab per connection, loading and failure looks, Linear line
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Changed

```text
New file: chip rows per level and the two-level warning line
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddItemTypeDialog\.tsx\:1

Changed

```text
New file: add with the could-read count
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx\:1

Changed

```text
New file: removal confirmation naming the readers
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingRead\.cs\:1

Changed

```text
Signature step of this slice: sum type Found(ConnectionMappingDetail Mapping) or ConnectionNotFound
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedLevel\.cs\:1

Changed

```text
Signature step of this slice: record of one level in a mapping read
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedType\.cs\:1

Changed

```text
Signature step of this slice: record of one type with its two-level flag
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ReadersRead\.cs\:1

Changed

```text
Signature step of this slice: sum type Found(units), ConnectionNotFound, LevelNotFound
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/UnitReading\.cs\:1

Changed

```text
Signature step of this slice: record of a unit that ticks a type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Changed

```text
Signature step of this slice: a save whose level-row confirmation fails answers UnitSaveOutcome.ChangedMeanwhile
```

test\-helper

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Changed

```text
Signature step of this slice: createMockConnectionMappingService and connectionMappingService in createMockApiServiceContext
```

##### Agreement

GET api\/latest\/connection\-mappings\/\{connectionId\} wire shape \(ConnectionMappingDto\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Producer

Migrated

```text
New route and DTO produced by this slice
```

GET api\/latest\/connection\-mappings\/\{connectionId\} wire shape \(ConnectionMappingDto\)

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Consumer

Migrated

```text
The zod schema parses the new shape in the same slice
```

Unit save conflict 409 \(existing UnitSaveOutcome conflict\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:9

Producer

UnchangedCompatible

```text
A save refused by a concurrent admin edit answers the conflict it already answers for a stale unit token
```

##### Not applicable

reuse

```text
Per target: the extended targets (ConnectionMapping, IConnectionMappingStore, ConnectionMappingStore, UnitItemTypes) carry shared reuse rows; ApiServiceContext, SettingsTab, settingsAreas, settingsPanels and OrganisationSetupModule are the existing registration points, extended in place; every created target (outcome records, ItemTypeName, the application service and port, the controller and refusals, the frontend model, service, hook, tab, level rows and dialogs) has no existing owner: the shared CreateNew rows name the closest candidates (LevelAdministrationService, LevelsController) and why they do not own mappings; the dialogs follow RenameLevelDialog and RemoveLevelDialog but show different facts.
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

###### T4

```text
The mapping read and the admin write refusals keep their shape for the frontend and the separately released Lighthouse-Clients (slice 14)
```

api\/latest\/connection\-mappings routes and refusal codes

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

```text
Real host answer of GET, POST types and POST removals: JSON field names, enum strings, 409 item-type-already-on-level, 409 mapping-changed-meanwhile, 400 connector-uses-no-item-types and 403 for a non-admin write
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingWireContractTest
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/MappingCopy\.cs

Create

```text
per level new list, removed types, already the same
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

```text
CopyFrom
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs

Extend

```text
CopyPreview and Copy
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

```text
preview and copy in one transaction, same tracker kind only
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs

Extend

```text
SameConnection, DifferentTrackerKind, AlreadyTheSame
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingCopyPreview\.cs

Create

```text
read model of the preview
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

```text
GET copy-preview, POST copies
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs

Extend

```text
copy refusals
```

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts

Create

```text
type and zod schema
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

```text
getCopyPreview, copyMapping
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx

Create

```text
Copy mapping to {connection} dialog with the preview
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Extend

```text
Copy mapping from button above the rows, hidden without a same-kind source and on Linear
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/RemovedType\.cs

Create

```text
record of a type a copy removes from a level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/CopyPreviewRead\.cs

Create

```text
sum type of the preview answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/UnitStoppingReading\.cs

Create

```text
record of a unit and the types it stops reading
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
getCopyPreview and copyMapping in the mock
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~CopyMappingTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/CopyMappingDialog.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingCopyWireContractTest
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

None.

None.

#### Public oracle

```text
Backend, through IConnectionMappingAdministration: two Jira connections, source listing Epic, Initiative on the Feature level and Story, Bug, Task on the Team level; target listing Epic on the Feature level and Story, Bug, Spike on the Team level, with Platform Team ticking Story and Spike and Ops Team ticking Spike only; CopyPreview then Copy with the versions and both Teams confirmed; a second CopyPreview; a copy from an Azure DevOps connection; a copy onto itself; a Copy whose source changed after the preview. Frontend: the dialog with a preview, with no answer yet, with a failing copy, and with alreadyTheSame.
```

```text
The preview shows Feature level Epic, Initiative; Team level Story, Bug, Task; removed Spike (Team level); Platform Team stops reading Spike; Ops Team reads no Work Item types and is not refreshed until one is ticked. Copy makes the target lists equal to the source per level in source spelling and order, WrittenByAdmin, narrows both Teams and marks Ops Team, and publishes one ConnectionFetchShapeChanged naming them. The second preview reports already the same. Different kind answers DifferentTrackerKind, same connection SameConnection, a changed source ChangedMeanwhile with nothing written. The dialog shows a lone spinner while loading, The mapping is already the same. with Copy disabled, Could not copy. Try again. and stays open on failure; the button is hidden with no same-kind source and on Linear.
```

```text
A copy that merges instead of replaces, keeps Spike for a Team, copies across tracker kinds, writes a copy different from its preview, or closes the dialog on failure.
```

##### Promises

P2

#### Prefactoring

```text
Signature step, one behaviour-free commit before the oracle RED. Per touched file, nothing moves: ConnectionMapping.cs, IConnectionMappingAdministration.cs, ConnectionMappingAdministrationService.cs, ConnectionMappingsController.cs, MappingRefusals.cs, ConnectionMappingService.ts, ConnectionMappingLevels.tsx hold one type; MappingWriteOutcome.cs is one sum type; MappingCopyPreview.cs holds the preview with its nested removed-type view; MockApiServiceProvider.ts is a test helper; new files hold one type. The step adds the S2 decision signatures: CopyFrom answering MappingCopy(this, [], true); MappingCopy, RemovedType, CopyPreviewRead, MappingCopyPreview, UnitStoppingReading as declared; CopyPreview and Copy answering ConnectionNotFound; MappingWriteOutcome SameConnection, DifferentTrackerKind, AlreadyTheSame; the controller routes GET copy-preview and POST copies mapping Found to 200, Done to 204, ConnectionNotFound to 404 connection-not-found, SameConnection to 400 same-connection, DifferentTrackerKind to 400 different-tracker-kind, ConnectorUsesNoItemTypes to 400 connector-uses-no-item-types, AlreadyTheSame to 409 mapping-already-the-same, ChangedMeanwhile to 409 mapping-changed-meanwhile; the frontend schema, the two service calls rejecting, CopyMappingDialog rendering nothing, and the mock. Follow-up: the oracle compiles and fails on the copy.
```

```text
Every S1 mapping read and write answers as before
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingEditTest
pnpm --dir Lighthouse.Frontend exec tsc -b
```

#### Records

##### Decisions

```text
Signatures the S2 oracle compiles against (production code owned by the crafter). Domain: ConnectionMapping.CopyFrom(ConnectionMapping source, IReadOnlyCollection<LevelId> levels) returns MappingCopy(ConnectionMapping Result, IReadOnlyList<RemovedType> Removed, bool IsAlreadyTheSame) in Domain/Mapping/MappingCopy.cs; RemovedType(LevelId Level, string Type) in Domain/Mapping/RemovedType.cs, Type in the target spelling; Result levels are WrittenByAdmin. Port additions, no CancellationToken: Task<CopyPreviewRead> CopyPreview(int targetConnectionId, int sourceConnectionId); Task<MappingWriteOutcome> Copy(int targetConnectionId, int sourceConnectionId, string targetVersion, string sourceVersion, IReadOnlyList<UnitId> confirmedUnits), confirmedUnits being every unit the preview named in StopReading. CopyPreviewRead: abstract record with Found(MappingCopyPreview Preview), ConnectionNotFound, SameConnection, DifferentTrackerKind, ConnectorUsesNoItemTypes. MappingCopyPreview(int TargetConnectionId, int SourceConnectionId, string TargetVersion, string SourceVersion, IReadOnlyList<MappedLevel> Levels, IReadOnlyList<RemovedTypeView> Removed, IReadOnlyList<UnitStoppingReading> StopReading, IReadOnlyList<UnitReading> LeftWithNone, bool AlreadyTheSame) in Application/Mapping/MappingCopyPreview.cs, where Levels is the result per level in ordinal order with onBothLevels, RemovedTypeView(string Level, string Type) is declared in the same file as a nested record, UnitStoppingReading(UnitId Unit, string Name, IReadOnlyList<string> Types) lists every unit losing a type, and LeftWithNone the subset of those left with none on a connector that uses types. MappingWriteOutcome gains SameConnection, DifferentTrackerKind and AlreadyTheSame, without parameters. Wire: GET copy-preview?from= answers {targetConnectionId, sourceConnectionId, targetVersion, sourceVersion, levels: [{level, unitCount, types: [{name, onBothLevels}]}], removed: [{level, type}], stopReading: [{level, id, name, types}], leftWithNone: [{level, id, name}], alreadyTheSame}; POST copies body {from, targetVersion, sourceVersion, confirmedUnits: [{level, id}]}. Frontend: models/Mapping/MappingCopyPreview.ts exports IMappingCopyPreview with those camelCase fields and MappingCopyPreviewSchema; IConnectionMappingService gains getCopyPreview(targetConnectionId: number, sourceConnectionId: number): Promise<IMappingCopyPreview> and copyMapping(targetConnectionId: number, sourceConnectionId: number, targetVersion: string, sourceVersion: string, confirmedUnits: IUnitKey[]): Promise<void>; pages/Settings/Organization/CopyMappingDialog.tsx default-exports CopyMappingDialog: React.FC<{ open: boolean; target: IWorkTrackingSystemConnection; sources: IWorkTrackingSystemConnection[]; onClose: () => void; onCopied: () => void }>, sources being the other connections of the same tracker kind; the mock gains both calls.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/MappingCopy\.cs\:1

Changed

```text
New file: per level new list, removed types, already the same
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:1

Changed

```text
Extended: CopyFrom; every caller of the changed members is in this slice
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/IConnectionMappingAdministration\.cs\:1

Changed

```text
Extended: CopyPreview and Copy; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Changed

```text
Extended: preview and copy in one transaction, same tracker kind only; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Changed

```text
Extended: SameConnection, DifferentTrackerKind, AlreadyTheSame; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingCopyPreview\.cs\:1

Changed

```text
New file: read model of the preview
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Changed

```text
Extended: GET copy-preview, POST copies; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/MappingRefusals\.cs\:1

Changed

```text
Extended: copy refusals; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts\:1

Changed

```text
New file: type and zod schema
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Changed

```text
Extended: getCopyPreview, copyMapping; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx\:1

Changed

```text
New file: Copy mapping to {connection} dialog with the preview
```

implementation

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Changed

```text
Extended: Copy mapping from button above the rows, hidden without a same-kind source and on Linear; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/RemovedType\.cs\:1

Changed

```text
Signature step of this slice: record of a type a copy removes from a level
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/CopyPreviewRead\.cs\:1

Changed

```text
Signature step of this slice: sum type of the preview answer
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/UnitStoppingReading\.cs\:1

Changed

```text
Signature step of this slice: record of a unit and the types it stops reading
```

test\-helper

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Changed

```text
Signature step of this slice: getCopyPreview and copyMapping in the mock
```

##### Agreement

GET copy\-preview and POST copies wire shape

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Producer

Migrated

```text
New routes in this slice
```

GET copy\-preview and POST copies wire shape

Lighthouse\.Frontend\/src\/models\/Mapping\/MappingCopyPreview\.ts\:1

Consumer

Migrated

```text
New schema in the same slice
```

##### Not applicable

reuse

```text
Every target is a mapping type created in S1 or new; the shared reuse rows (ConnectionMapping, IConnectionMappingStore, ConnectionFetchShapeChanged) cover the owners it extends.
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

###### L6

```text
Copy replaces: after CopyFrom, every level the structure holds lists exactly the source list (spelling and order), and a second CopyFrom of the same source reports IsAlreadyTheSame.
```

Algebraic

Domain

ConnectionMapping

###### Treatment

Broad

###### Generator

```text
pairs of mappings over a pool of 8 type names with random case variants
```

0 to 6 types per level

fixed seeds 1 to 200\, printed on failure

###### Must include

```text
source and target sharing a type in different case
```

```text
source with an empty level
```

None.

```text
drop one type at a time and rerun
```

```text
list equality on plain strings, ordinal
```

```text
a merge (union) or a copy keeping target spelling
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

###### T3

```text
The copy preview and copy keep their shape for the frontend and Lighthouse-Clients
```

copy\-preview and copies routes and refusal codes

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

```text
Real host answer: preview fields, 400 different-tracker-kind, 400 same-connection, 409 mapping-already-the-same, 409 mapping-changed-meanwhile
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingCopyWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionMappingCopyWireContractTest
```

### S3

#### Targets

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts

Create

```text
pure rules: Load from board splits the board types into the ones the level lists (ticked, in the level's spelling) and the rest (named); a connection change keeps the ticked types the new connection lists on the level, comparing ignoring case and taking the level's spelling, and names the dropped
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx

Extend

```text
every type the connection maps to the unit's level is a checkbox that ticks and unticks, under 'From the {Team} level on this connection'; no add control or free text for anyone; a type on both levels carries a warning icon whose accessible name is '{type} is on both levels'; one line per dropped type; 'Pick at least one type.' when a typed connector has nothing ticked; for a connector without item types only the line 'Item types are not used by {tracker kind}' (nameOfTracker); read-only chips with a spinner while loading; 'Could not load the types. Your selection is kept.' on failure
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx

Extend

```text
Load from board replaces the ticks with partitionBoardTypes' ticked types and names the others ('{type} is not mapped on this connection. A System Admin can add it in Organization.'); a board with no types keeps the ticks; connection field picked and hidden with one connection
```

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts

Extend

```text
board merge goes through partitionBoardTypes; a connection change applies keepMappedTypes to the new connection's level list and holds the dropped types; Next stays disabled with no type on a typed connector (existing step check)
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

```text
always renders the types field, passing connection, level, tracker kind, whether the connector uses item types (showWorkItemTypes) and the dropped types, so a connector without item types shows its line instead of an absent field
```

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx

Extend

```text
always renders the types field (no longer hidden when isWorkItemTypesRequired is false), passing connection, the Team level, tracker kind, whether the connector uses item types and the dropped types from useModifySettings
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx

Extend

```text
always renders the types field (no longer hidden when isWorkItemTypesRequired is false), passing connection, the Portfolio level, tracker kind, whether the connector uses item types and the dropped types from useModifySettings
```

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts

Extend

```text
the settings' connection change: after selecting the connection, reads its mapping through the shared connection-mapping query key, applies keepMappedTypes to the level's list, writes the kept types into workItemTypes and holds the dropped types; a late answer for a connection no longer selected is ignored; a failed read keeps the selection
```

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.test\.tsx

Extend

```text
the Linear row asserting the types field is absent now asserts the not-used line
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.test\.tsx

Extend

```text
the Linear row asserting the types field is absent now asserts the not-used line
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.test\.tsx

Extend

```text
the row asserting the types field is hidden with showWorkItemTypes false now asserts the not-used line
```

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.test\.ts

Extend

```text
rows whose board merge or connection change now goes through the connection's mapping are updated to the mapped behaviour; rows it does not reach stay as they are
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx

Extend

```text
rows whose board merge or connection change now goes through the connection's mapping are updated to the mapped behaviour; rows it does not reach stay as they are
```

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.test\.ts

Extend

```text
rows whose board merge or connection change now goes through the connection's mapping are updated to the mapped behaviour; rows it does not reach stay as they are
```

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/WorkItemTypes/WorkItemTypesComponent.mapping.test.tsx
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/WorkItemTypes/mappedTypes.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/mappedTypes\.test\.ts

None.

None.

#### Public oracle

```text
Render the Team settings, the Portfolio settings and the Team create wizard with a ConnectionMappingService answering for a Jira connection Team level Story, Bug, Task, with Epic flagged onBothLevels on the Portfolio level, a unit ticking Story and Bug; untick Bug and tick it again; complete Load from board answering Story, Sub-task (with Bug ticked before); in the wizard and in the Team settings change the connection to one whose Team level lists 'story' only, then to one mapping nothing on the Team level; a Linear connection; a single configured connection; a service that never answers and one that fails.
```

```text
Checkboxes Story, Bug, Task under From the Team level on this connection, Story and Bug ticked, no add control or free-text field for anyone including a System Admin; Bug unticks and ticks again; Load from board leaves Story the only ticked type (Bug unticked) and shows 'Sub-task is not mapped on this connection. A System Admin can add it in Organization.'; the first connection change, in the wizard and in the settings, keeps Story spelled as the level spells it and shows 'Bug is not mapped on this connection, so it was unticked. A System Admin can add it in Organization.'; the second shows 'Pick at least one type.', the settings save nothing and the wizard's Next is disabled; on the Portfolio form Epic carries a warning whose accessible name is 'Epic is on both levels'; a Linear connection shows 'Item types are not used by Linear' where the types would be; with one connection the field is not shown and that connection is used; while loading the ticked types show as read-only chips with a spinner; on failure 'Could not load the types. Your selection is kept.' and the selection is unchanged.
```

```text
An add or free-text field in a unit form; a mapped type that cannot be ticked again; a board type not mapped being ticked, or a type ticked before Load from board kept when the board does not list it; a dropped type kept silently or a kept type lost over a case difference; the connection change applied in the wizard only; Save or Next possible with no type on a typed connector; the Linear form without its line; a both-levels warning without its accessible name; the selection cleared on a load failure.
```

##### Promises

P3

#### Prefactoring

```text
L1 file layout, one decision per touched file. hooks/useCreateWizard.ts holds WizardEntityType, WizardDtoBase and UseCreateWizardOptions, not variants of one sum type: split-now, moving WizardEntityType to models/Wizard/WizardEntityType.ts and WizardDtoBase to models/Wizard/WizardDtoBase.ts and updating importers, leaving the hook with its options type, in a separate refactor commit before the board-merge change it eases. mappedTypes.ts: not-applicable, new. WorkItemTypesComponent.tsx, GeneralSettingsComponent.tsx, CreateWizardShell.tsx, ModifyTeamSettings.tsx, ModifyProjectSettings.tsx: not-applicable, each holds one component with its props type.
```

```text
Every wizard step, merge of board information and DTO sent unchanged
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/CreateWizards src/hooks
```

#### Records

##### Decisions

```text
A unit's connection can change in the create wizard and in the Team and Portfolio settings, and the same rule applies in all three: keepMappedTypes over the new connection's level list. The wizard state is owned by useCreateWizard, the settings state by useModifySettings; each applies the rule to the types it owns and holds the dropped types, which the form passes to WorkItemTypesComponent. useModifySettings reads the new mapping through the connection-mapping query key useConnectionMapping uses, so both share one cached read; it applies the answer only while that connection is still selected, and a failed read leaves the ticks unchanged (the types field shows its failure line).
```

```text
Every type the connection maps to the unit's level is a checkbox that can be ticked and unticked. M4 (no Add, for anyone) means no type from outside the mapping and no free-text field; it does not stop ticking a mapped type.
```

```text
Copy: a connection change shows one line per dropped type, worded after the Load-from-board line: '{type} is not mapped on this connection, so it was unticked. A System Admin can add it in Organization.' Load from board names each board type the level does not list with '{type} is not mapped on this connection. A System Admin can add it in Organization.'
```

```text
Load from board replaces the ticks with the board types the level lists (partitionBoardTypes' ticked, in the level's spelling); a type ticked before but not on the board is unticked, as Load from board works today. A board that lists no types leaves the ticks unchanged, as today.
```

```text
A connector that uses no item types (dataRetrievalSchema.isWorkItemTypesRequired false, the signal the forms use today) shows its line where the types field would be: ModifyTeamSettings and ModifyProjectSettings stop hiding WorkItemTypesComponent behind that flag, and CreateWizardShell renders it with showWorkItemTypes as its uses-item-types input instead of omitting it. The line names the connection's tracker kind through nameOfTracker: 'Item types are not used by {tracker}', e.g. 'Item types are not used by Linear'.
```

```text
The warning icon on a type on both levels carries the accessible name '{type} is on both levels', the start of the S1 sentence.
```

```text
With no type ticked on a typed connector, WorkItemTypesComponent shows 'Pick at least one type.'; the settings do not save because teamAutoSaveBlockers and portfolioAutoSaveBlockers already block autosave on an empty type list (reused unchanged, their listed reason keeps its existing wording), and the wizard keeps Next disabled through its existing step check in useCreateWizard.
```

##### Constraints

None.

##### Reuse

nameOfTracker

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/parentSources\.ts\:141

Reuse

```text
already writes a tracker kind as a person reads it ('Azure DevOps'); the not-used line needs exactly that
```

teamAutoSaveBlockers

Lighthouse\.Frontend\/src\/components\/Common\/Team\/teamAutoSaveBlockers\.ts\:11

Reuse

```text
already blocks a Team's autosave on an empty type list for a typed connector
```

portfolioAutoSaveBlockers

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.ts\:10

Reuse

```text
already blocks a Portfolio's autosave on an empty type list for a typed connector
```

handleWorkTrackingSystemChange

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts\:513

Extend

```text
the one place the settings' connection changes; it gains the keep-mapped step instead of a second handler in each settings component
```

keepMappedTypes

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts\:53

Reuse

```text
the single rule for a connection change, used by both useCreateWizard and useModifySettings
```

WorkItemTypesComponent

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:17

Extend

```text
the existing owner of a unit's types field in every form; it reads the S1 useConnectionMapping and turns into checkboxes
```

mergedWith

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:64

Extend

```text
the wizard's board merge; its type part goes through partitionBoardTypes
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:64

Extend

```text
existing owner of the settings' Load from board and connection field
```

CreateWizardShell

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:248

Extend

```text
existing owner of the wizard's types field placement
```

ModifyTeamSettings

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:168

Extend

```text
existing owner of the Team form's types field placement
```

ModifyProjectSettings

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:188

Extend

```text
existing owner of the Portfolio form's types field placement
```

partitionBoardTypes

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts\:45

CreateNew

```text
no function decides which board or kept types a level lists; GeneralSettingsComponent and useCreateWizard take board types as given today
```

ModifyTeamSettings

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.test\.tsx\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

ModifyProjectSettings

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.test\.tsx\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

CreateWizardShell

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.test\.tsx\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

useCreateWizard

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.test\.ts\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

useModifySettings

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.test\.ts\:1

Extend

```text
existing test class of the extended unit; its affected rows move to the mapped behaviour in place
```

##### Impact

implementation

Lighthouse\.Frontend\/src\/models\/Mapping\/mappedTypes\.ts\:1

Changed

```text
New file: pure rules: board types split into mapped and named, a connection change keeps the mapped ones (ignoring case, in the level's spelling) and names the dropped; kept in models, below the hooks that use them
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:1

Changed

```text
Extended: checkboxes of the types the connection maps to the unit level, untick only, warning on a type on both levels, loading and failure looks, Linear line; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:1

Changed

```text
Extended: Load from board ticks mapped types and names the others; connection field picked and hidden with one connection; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:1

Changed

```text
Extended: board merge and connection change go through mappedTypes; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:1

Changed

```text
Extended: passes connection and level to the types and the dropped-type note; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:1

Changed

```text
Extended: passes connection and the Team level; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:1

Changed

```text
Extended: passes connection and the Portfolio level; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts\:513

Changed

```text
Extended: the connection change keeps the mapped types and holds the dropped; its callers ModifyTeamSettings and ModifyProjectSettings are in this slice
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.test\.tsx\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.test\.tsx\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.test\.tsx\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

test

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.test\.ts\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

test

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

test

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.test\.ts\:1

Changed

```text
existing rows reached by the mapped types field or the mapped merge and connection change are updated; others unchanged
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/Team\/teamAutoSaveBlockers\.ts\:11

UnchangedCompatible

```text
reused unchanged to hold the save with no type ticked
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/portfolioAutoSaveBlockers\.ts\:10

UnchangedCompatible

```text
reused unchanged to hold the save with no type ticked
```

##### Agreement

GET api\/latest\/connection\-mappings\/\{connectionId\} wire shape \(ConnectionMappingDto\)

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:16

Consumer

UnchangedCompatible

```text
Reads the S1 shape unchanged
```

Unit save 400 team\-item\-type\-not\-on\-level and portfolio\-item\-type\-not\-on\-level

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/UnitRefusals\.cs\:7

Producer

UnchangedCompatible

```text
Feature A refusal kept; the forms no longer send unmapped types
```

##### Not applicable

contract_tests

```text
No new route or shape: S3 consumes the S1 read covered by ConnectionMappingWireContractTest and the feature A refusal covered by UnmappedItemTypeWireContractTest.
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

###### L7

```text
Load from board partitions the board types: ticked equals board types the level lists (list spelling, ignoring case) and named equals the rest; together they are all board types, each once.
```

Algebraic

Application

mappedTypes

###### Treatment

Broad

###### Generator

```text
fast-check arrays of type names from a pool of 8 with case variants for the board and the level list
```

0 to 8 names each

fast\-check default random seed\, printed and replayable

###### Must include

```text
a board type differing from a listed one only in case
```

None.

```text
fast-check built-in shrinking
```

```text
a reference partition with toLowerCase comparison
```

```text
ticking a type the level does not list, or losing a board type from both parts
```

###### Evidence

None.

###### L8

```text
A connection change partitions the ticked types: kept equals the ticked types the new connection's level lists, compared ignoring case and spelled as the level spells them; dropped equals the other ticked types in their own spelling; together they are all ticked types, each once.
```

Algebraic

Application

keepMappedTypes

###### Treatment

Broad

###### Generator

```text
fast-check arrays of type names from a pool of 8 with case variants for the ticked types and the level list
```

0 to 8 names each

fast\-check default random seed\, printed and replayable

###### Must include

```text
a ticked type differing from a listed one only in case
```

```text
a level list that lists none of the ticked types
```

None.

```text
fast-check built-in shrinking
```

```text
a reference partition with toLowerCase comparison that looks the level spelling up in the level list
```

```text
keeping a type the level does not list, dropping one it lists in another case, keeping the ticked spelling instead of the level's, or losing a ticked type from both parts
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

###### Y8

Stressor

```text
assumption negated: the mapping answer for a connection change arrives before the person changes the connection again
```

```text
the ticks follow the connection currently selected
```

```text
the dropped line appears once the answer lands
```

```text
a late answer for an earlier connection rewriting the ticks
```

```text
useModifySettings and useCreateWizard apply an answer only while its connection is still selected
```

useModifySettings

###### Y9

Stressor

```text
assumption negated: the list reason in the blockers uses the form's verbs
```

```text
no save with no type on a typed connector
```

```text
the existing blocker reason keeps the word Add beside a field without an add control
```

```text
a save with no type
```

```text
wording of the reused blocker reason left for the maintainer's end-of-feature AFK revisit
```

maintainer

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

```text
takes the levels from useLevels; while it shows, puts levelsSentence(levels) above the steps, the 'Rename in Organization' role link to Organization, Structure & terms for a System Admin with Premium, and the Teams-only question while no Portfolio exists; without loaded levels shows the steps alone
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.ts

Create

```text
pure levelsSentence(levels: readonly ILevel[]): string, the sentence for one or two levels in the configured words
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

```text
passes levels, Premium, System Admin and the removal of useLevelAboveChanges to the stepper
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/OnboardingStepper/OnboardingStepper.levels.test.tsx
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/OnboardingStepper/levelsSentence.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.test\.ts

None.

None.

#### Public oracle

```text
Render the Overview with the first-run set-up and a LevelService answering two levels (Squad/Squads, Task/Tasks; Portfolio/Portfolios, Feature/Features) and no Portfolio, as a System Admin with Premium, as a System Admin on the free tier, and as a Team Admin; choose Squads only; then with one Portfolio; then with levels that fail to load.
```

```text
Squads work on Tasks, which roll up into Features of Portfolios. with Rename in Organization only for the Premium System Admin; Do you also group Squads into Portfolios? with Yes, Squads and Portfolios and Squads only, you can add the level above later in Organization. Choosing Squads only removes level 2 through DELETE levels/Portfolio, reports LevelRemoved, then shows Squads work on Tasks. and no Portfolio step. With a Portfolio the choice is gone. With levels failing the steps show without sentence and choice.
```

```text
Default words instead of the stored ones; Rename shown on the free tier or to a non-admin; the choice shown while a Portfolio exists; Teams only without removing the level; a Portfolio step left after removal.
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
levelsSentence is a pure function in levelsSentence.ts taking readonly ILevel[] as useLevels answers them (unitSingular, unitPlural, itemSingular, itemPlural per level, ordinal 1 and 2), because useLevels already carries each level's configured words and the stepper reads it; it orders by ordinal and returns '{Teams} work on {Work Items}, which roll up into {Features} of {Portfolios}.' for two levels and '{Teams} work on {Work Items}.' for one. The stepper calls it only with a loaded answer of one or two levels.
```

```text
'Rename in Organization' is a link with role link (MUI Link through the router, not a button) to settingsTabPath('organization', 'terminology'), the Organization, Structure & terms tab; it renders only for a System Admin with Premium.
```

```text
The sentence, the link and the Teams-only question show only while the set-up stepper shows: OnboardingStepper returns nothing once set-up is complete (every step done) or dismissed, and the new parts live inside it. Their words come from the levels (useLevels: unitPlural and itemPlural of each level), not from Terminology defaults; the question reads 'Do you also group {L1.unitPlural} into {L2.unitPlural}?' with 'Yes, {L1.unitPlural} and {L2.unitPlural}' and '{L1.unitPlural} only — you can add the level above later in Organization.'
```

##### Constraints

None.

##### Reuse

None.

##### Impact

implementation

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:1

Changed

```text
Extended: levels sentence, Rename in Organization for System Admin with Premium, the Teams-only choice; every caller of the changed members is in this slice
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/levelsSentence\.ts\:1

Changed

```text
New file: pure: the sentence for one or two levels in the configured words
```

implementation

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:1

Changed

```text
Extended: passes levels, Premium, System Admin and the removal of useLevelAboveChanges to the stepper; every caller of the changed members is in this slice
```

##### Agreement

GET and DELETE api\/latest\/levels \(feature C\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:17

Producer

UnchangedCompatible

```text
Used as feature C built them
```

##### Not applicable

prefactoring

```text
One decision per touched file, none moves: OnboardingStepper.tsx holds one component with its props type; OverviewDashboard.tsx holds no type; levelsSentence.ts is new.
```

contract_tests

```text
No new route or shape; GET and DELETE levels are covered by LevelsWireContractTest and LevelRemovedWireContractTest.
```

reuse

```text
Per target: OnboardingStepper, useLevels and useLevelAboveChanges carry reuse rows; OverviewDashboard is the existing owner that already passes hasPortfolioLevel to the stepper and is extended in place; levelsSentence.ts is new because no function renders the structure sentence (the Levels box shows rows, not a sentence).
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

levelsSentence

levelsSentence\(levels\: readonly ILevel\[\]\)\: string — levels as useLevels answers them\, ordered by ordinal\; two levels give \'\{L1\.unitPlural\} work on \{L1\.itemPlural\}\, which roll up into \{L2\.itemPlural\} of \{L2\.unitPlural\}\.\'\, one level gives \'\{L1\.unitPlural\} work on \{L1\.itemPlural\}\.\'

##### Laws

###### L9

```text
levelsSentence names the levels in their configured plurals: for two levels it reads '{L1 unit plural} work on {L1 item plural}, which roll up into {L2 item plural} of {L2 unit plural}.' whatever order the levels arrive in, and for one level '{L1 unit plural} work on {L1 item plural}.'
```

Algebraic

Application

levelsSentence

###### Treatment

Finite

###### Cases

```text
two levels Squad/Squads, Task/Tasks and Portfolio/Portfolios, Feature/Features, given level 2 first
```

```text
one level Squad/Squads, Task/Tasks
```

```text
the level count has two admitted values and the words are copied, not computed; one example per count with non-default words falsifies defaults, a wrong order and a missing clause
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

- 012 A connection maps its item types onto the levels\, and a unit only narrows them — Accepted
