# Architecture brief: story\-6924\-fields\-on\-mapping

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/AdditionalFieldsHelper\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/AdditionalFieldInUse\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Extend

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

\.nwave\/examine\.json

Extend

None.

docs\/settings\/usagedata\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsDto\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IAdditionalFieldsAdministration\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsAdministrationService\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsOutcome\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RemovedAdditionalField\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/DefaultNamingAField\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/OwnerNamingFields\.cs

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/FieldEditDialog\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/MappingSection\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LoneSpinner\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/UnderBackToConnections\.tsx

Create

None.

Scripts\/examine\/additional\-fields\-edit\-show\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsSaveDto\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Contracts\/FreeTierAdditionalFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCheck\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionCheck\.cs

Create

None.

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/AdditionalFieldDefinition\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Tests.Acceptance.FieldsOnMapping|FullyQualifiedName~ConnectionAdditionalFieldsWireContractTest|FullyQualifiedName~ConnectionSaveArchitectureTest|FullyQualifiedName~TestHostUseGuardTest"
pnpm --dir Lighthouse.Frontend test ConnectionAdditionalFields AdditionalFieldsEditor EditConnection ConnectionMappingTab
bash Scripts/examine/bin/additional-fields-edit-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsUpdatesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/Slice01FieldChangeUpdatesItsOwnersScenarios\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/Slice01FieldChangeUpdatesItsOwnersSpecifications\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/Slice01SavesThatStartNothingScenarios\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/Slice01SavesThatStartNothingSpecifications\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
Through IAdditionalFieldsAdministration, over HTTP and on the Connection mapping tab: add, rename and remove a field; save the connection page; remove a used field; save with an old token and after a level-defaults save; choose Save and update, Save only or Cancel; load slowly and fail the load
```

```text
The block above the levels adds, edits and removes; the connection page shows no fields and its save keeps them; a used field is refused naming its level default, unit and write-back mapping; a stale save is refused with typed values kept; updates start only for Save and update; spinner, then list, or Could not load with Try again
```

```text
A connection save removes a field; a used field disappears; a stale save overwrites; Save only starts an update; a level-defaults save makes the next field save say someone changed it; a failed load shows an empty list
```

##### Promises

P1

P2

P3

P4

P5

#### Prefactoring

```text
One refactor commit before the behaviour change. Lighthouse.Backend/Lighthouse.Backend/API/WorkTrackingSystemConnectionController.cs: not split (one type); move UpdateAdditionalFieldDefinitions onto WorkTrackingSystemConnection (L3). Lighthouse.Backend/Lighthouse.Backend/Modules/OrganisationSetup/Domain/AdditionalFieldInUse.cs: split-now, RemovedAdditionalField, DefaultNamingAField and OwnerNamingFields each to a file of their name. AdditionalFieldsEditor.tsx: split-now, FieldEditDialog to FieldEditDialog.tsx. ConnectionMappingTab.tsx: split-now, CouldNotLoad, LoneSpinner, MappingSection and ConnectionMappingPanel (with its Editing type) each to its own file. EditConnection.tsx: split-now, UnderBackToConnections to its own file. WorkTrackingSystemService.ts: not-applicable, its interface, save choice and private parsers are the services folder's one-file convention and moving them rewrites imports well outside this slice. WorkTrackingSystemConnection.cs, WorkTrackingSystemConnectionsController.cs, WorkTrackingSystemConnectionDto.cs, ConnectionSaveService.cs, OrganisationSetupModule.cs, AdditionalFieldsHelper.cs, useConfiguredConnections.ts: not-applicable, one unit each. ModifyConnectionSettings.tsx, useConnectionSave.ts: not-applicable, one unit with its props type
```

```text
Every current save, refusal, update question and rendered tab behaves the same; the moves make room for a second caller of the merge and for the new block
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/Slice01FieldChangeUpdatesItsOwnersScenarios\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionFieldChange
pnpm --dir Lighthouse.Frontend test AdditionalFieldsEditor ConnectionMappingTab EditConnection
```

#### Records

##### Decisions

```text
Absent list means leave as stored: WorkTrackingSystemConnectionDto.AdditionalFieldDefinitions becomes nullable with no initializer, as Defaults already is. Absent or JSON null on PUT connection skips the merge; a present list, empty included, is merged as before (empty removes every user field). Responses always set the list. POST create and /validate read null as empty. Story 6925 applies the same rule to writeBackMappingDefinitions; write-back is not changed here
```

```text
Connection page stops sending the list on update: updateWorkTrackingSystemConnection omits additionalFieldDefinitions from the PUT body. It does not send the loaded list back, because the page sends no concurrency token and would revert a save made on the tab. It keeps loading the fields read-only for its write-back editor, and keeps sending them to /validate
```

```text
One merge owner on the connection entity: WorkTrackingSystemConnection.ChangeAdditionalFields(wanted) holds the rule both routes call. A predefined field is never removed or changed; a stored user field keeps its id; an id the connection does not store is added as a new field with no id; a user field not listed is removed. Licensing owns the free-plan limit (at most one user field) as FreeTierAdditionalFields.Allows(int ownFieldCount) in Licensing/Contracts, so the number has one owner and the kernel entity does not reach Licensing; callers ask ILicenseService for Premium. The API helper SupportsAdditionalFields uses both and the old connection routes apply it as before. The new port refuses for the licence only a save that ADDS a user field (one whose id the connection does not store) and whose result is over that limit; rename, reference change and removal are never refused
```

```text
New application port IAdditionalFieldsAdministration (Read, Set) in OrganisationSetup Application/Connections; ConnectionAdditionalFieldsController only maps its outcome sum (Read or Saved, ConnectionNotFound, ChangedMeanwhile, NotLicensed, NotAccepted with the connector message, InUse with the refusal) to HTTP. Signatures: Task<AdditionalFieldsOutcome> Read(int connectionId, CancellationToken cancellationToken); Task<AdditionalFieldsOutcome> Set(int connectionId, IReadOnlyList<AdditionalFieldDefinition> fields, Guid concurrencyToken, bool startUpdates, CancellationToken cancellationToken). AdditionalFieldsOutcome is a closed record: Read(IReadOnlyList<AdditionalFieldDefinition> Fields, Guid ConcurrencyToken), Saved(IReadOnlyList<AdditionalFieldDefinition> Fields, Guid ConcurrencyToken), ConnectionNotFound, ChangedMeanwhile, NotLicensed, NotAccepted(string Message), InUse(string Refusal). Set order: Open the save, compare the token, licence (NotLicensed only when the save adds a user field and the result is over the limit), check the fields against the tracker, merge, Commit. The HTTP save body is ConnectionAdditionalFieldsSaveDto (Fields, ConcurrencyToken, StartUpdates, each required). The tracker is checked through IConnectionCheck.Check(connection), a published Tracker integration contract implemented by ConnectionCheck in its Application layer over the connector factory, so set-up does not reach connectors; the service is listed in the Licensing boundary rule because it reads a limit Licensing owns. Commit is reused unchanged for in-use refusal, predefined registration, token and ConnectionFetchShapeChanged
```

```text
The fields save still checks the fields against the tracker, as the connection page save did: it runs the connector's ValidateConnection (after the unreadable-secret check) on a detached copy of the stored connection carrying the wanted fields. A refusal is 400 additional-fields-not-accepted with the connector's message and stores nothing. The copy is used so a connector that saves a token during the call cannot persist half a change
```

```text
Token stays the connection's: the block and the levels share one tab. A level-defaults save moves the connection token, so the panel re-reads the fields after it (onSaved calls mapping.askAgain and the fields refetch). The block uses a keyed useQuery and disables its actions while it is fetching. A fields save moves no level-default version, so level editors need no re-read for concurrency. No second token is introduced
```

```text
Each add, edit or delete in the block is one save of the whole list built from the last read, with that read's token; there is no block Save button (sketch U2). The field dialog stays open until the save is accepted. On 409 it shows Someone changed this meanwhile with the typed values kept and the list is re-read, so saving again applies only that one change to the current list
```

```text
Ask before updating with the existing UpdateQuestion, using whyUpdate over the old and new field lists and the connection's usedBy: Save and update sends startUpdates true, Save only false, Cancel sends nothing and keeps the dialog. No question when nothing fetched changes or nobody uses the connection
```

```text
Fields reach their readers: the level default editors on the tab take their field list from the fields query (the connection list only until it answers), so a new field is offered at once. After a save the configured-connections list is invalidated, not reset, so the tab does not fall back to a spinner. The connection page write-back editor refetches the connection on mount and so offers it on the next visit
```

```text
The block sits above the levels and outside the mapping's early returns, so it also shows for a tracker with no item types and while the mapping loads or fails. It has its own lone spinner, and Could not load the additional fields with Try again; a failed re-read shows the failure, never the old list. Heading Additional fields (all levels); the existing editor keeps its tracker and licence restrictions
```

```text
Usage event WorkTrackingSystemFieldsChanged (19) is sent by the block after an accepted save that followed the update question, with Now or Later; the call in EditConnection and ISaveConnectionChoice.additionalFieldsChanged are removed. No new event
```

```text
Create-connection wizard unchanged: it does not use AdditionalFieldsEditor and posts an empty list to create; only the connection page's edit view used the editor
```

```text
Host tests: every row of Slice01FieldChangeUpdatesItsOwnersTest and Slice01SavesThatStartNothingTest moves to the port under Acceptance/FieldsOnMapping, except the neither-now-nor-later refusal and the lookup-stores-nothing row, which are route guarantees and move into ConnectionAdditionalFieldsWireContractTest; both classes leave HostUsersStillToMove. The shared base stays for Slice02. WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest stays unchanged: its two rows are the old PUT's 409 wiring, which this Story does not change, and cost under a second
```

```text
No formal model: the only shared-state claim is compare-and-set on the existing connection token between two writers, with no retry loop, crash window or new protocol step; port tests in both save orders cover it. The merge and in-use rules are pure functions over small case classes, covered by examples. No Quint, TLA+ or Agda claim
```

```text
EXAMINE: no existing public command shows these promises (refresh-reactions-show only adds a field through the old PUT), so a new additional-fields-edit-show in Scripts/examine shows the backend ones: add, edit, remove on the new route; old PUT without the list keeps the fields; in-use 409; stale 409 and re-read after a level save; Save only against Save and update. The block, the question dialog and the loading and failure looks have no public command; Vitest covers them
```

```text
Carriers: decisions on the connection entity and AdditionalFieldInUse; effects in the application service and ConnectionSaveService; errors as the outcome sum (backend) and ApiError codes (frontend); no new per-process state; client state is the fields query and the open dialog
```

##### Constraints

```text
Display name and reference keep today's rules: no length bound and no new server-side text rule. Free plan: at most one user field (403); predefined fields do not count
```

```text
RBAC unchanged in kind: GET and PUT additional-fields are System Admin, as the connection page routes are; no new permission. A read writes nothing
```

```text
No migration. Additional fields stay keyed by connection. Old API clients may still send the list on PUT connection for one release, with no token required, as today
```

```text
Committed OpenAPI document Lighthouse.Backend/openapi/v1.json is regenerated with the change; usage-data docs row names the new place; other docs wait for the joint finalize. Nothing builds before Story 6923 is on main
```

##### Reuse

ChangeAdditionalFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:256

Replace

```text
Took over UpdateAdditionalFieldDefinitions of the connection controller so both routes call one owner; behaviour kept
```

AdditionalFieldInUse

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/AdditionalFieldInUse\.cs\:17

Extend

```text
The one in-use rule and its sentence; gains a write-back mapping category
```

IAdditionalFieldsAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

CreateNew

```text
No application port owns a fields-only save: the old orchestration sits in the connection controller together with name, options, mappings and defaults
```

ConnectionAdditionalFieldsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:18

CreateNew

```text
The connection controller is one resource behind one route already marked wide; a sub-resource gets its own thin adapter
```

AdditionalFieldsEditor

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx\:148

Extend

```text
Same editor, moved; its change callback is awaited so the dialog keeps typed values until accepted
```

WorkTrackingSystemService

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:190

Extend

```text
Owns the connection resource; gains the two field calls and omits the list on update
```

ConnectionAdditionalFieldsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:55

CreateNew

```text
A block with its own query, loading, failure and save; the panel only places it
```

WorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:1

Extend

```text
Already owns field registration and serving; takes the merge and the licence limit
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Extend

```text
Commit already refuses fields in use, guards the token and publishes the refetch; gains write-back mappings as users
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Reuse

```text
Shape to mirror for mapping a level-defaults outcome to HTTP
```

whyUpdate

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/whatASaveAsks\.ts\:1

Reuse

```text
Same question and same test for what the fields load
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:1

Extend

```text
Owns create and validate; reads an absent list as empty
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:1

Extend

```text
Owns the wire shape of the connection
```

AdditionalFieldsHelper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/AdditionalFieldsHelper\.cs\:1

Extend

```text
Existing licence-limit callers keep one rule
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Registers the module's ports
```

openapi

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The committed contract document
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:1

Extend

```text
Owns the connection page form; the fields editor and its update question are removed from it
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:1

Extend

```text
Owns the connection page save; its fields update question is removed, not extended
```

useConfiguredConnections

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts\:1

Extend

```text
Owns the configured-connections query
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1

Extend

```text
Builds every examine command
```

commands

\.nwave\/examine\.json\:1

Extend

```text
Lists the examine commands
```

ConnectionAdditionalFieldsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs\:1

CreateNew

```text
No thin adapter exists for the sub-resource; the connection controller is already wide
```

ConnectionAdditionalFieldsDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsDto\.cs\:1

CreateNew

```text
The connection DTO carries secrets and options a fields save must not accept
```

IAdditionalFieldsAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IAdditionalFieldsAdministration\.cs\:1

CreateNew

```text
No application port owns a fields-only save
```

AdditionalFieldsAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsAdministrationService\.cs\:1

CreateNew

```text
The old orchestration sits in the connection controller with name, options, mappings and defaults
```

AdditionalFieldsOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsOutcome\.cs\:1

CreateNew

```text
Named outcomes of the new port
```

RemovedAdditionalField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RemovedAdditionalField\.cs\:1

CreateNew

```text
Existing record moved to its own file
```

DefaultNamingAField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/DefaultNamingAField\.cs\:1

CreateNew

```text
Existing record moved to its own file
```

OwnerNamingFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/OwnerNamingFields\.cs\:1

CreateNew

```text
Existing record moved to its own file
```

FieldEditDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/FieldEditDialog\.tsx\:1

CreateNew

```text
Existing dialog moved to its own file
```

ConnectionAdditionalFields

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:1

CreateNew

```text
A block with its own query, loading, failure and save; the panel only places it
```

ConnectionMappingPanel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

CreateNew

```text
Existing panel moved to its own file
```

MappingSection

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/MappingSection\.tsx\:1

CreateNew

```text
Existing component moved to its own file
```

CouldNotLoad

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx\:1

CreateNew

```text
Existing component moved to its own file
```

LoneSpinner

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LoneSpinner\.tsx\:1

CreateNew

```text
Existing component moved to its own file
```

UnderBackToConnections

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/UnderBackToConnections\.tsx\:1

CreateNew

```text
Existing wrapper moved to its own file
```

additional\-fields\-edit\-show

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

CreateNew

```text
The source of that command; build-examine-commands builds it into the git-ignored Scripts/examine/bin/
```

EditConnectionPage

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:1

Extend

```text
Owns the event call that moves
```

Additional

docs\/settings\/usagedata\.md\:65

Extend

```text
The row of usage event 19 lists where it is sent from
```

ConnectionAdditionalFieldsSaveDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsSaveDto\.cs\:6

CreateNew

```text
Save body with three required members; the connection DTO carries secrets and options a fields save must not accept
```

FreeTierAdditionalFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Contracts\/FreeTierAdditionalFields\.cs\:3

CreateNew

```text
Licensing owns the free field limit; no published type held it
```

IConnectionCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCheck\.cs\:6

CreateNew

```text
Set-up may not reach the connector factory; a narrow published check is all it needs
```

ConnectionCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionCheck\.cs\:7

CreateNew

```text
Implements the published check over the existing connector factory
```

useConnectionAdditionalFields

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts\:9

CreateNew

```text
One keyed query of the fields for the block and the level editors
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:21

Extend

```text
Registers the connection check
```

AdditionalFieldDefinition

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/AdditionalFieldDefinition\.cs\:3

Extend

```text
Gained the field copy the detached connection check uses
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:27

Extend

```text
Owns the connection save route; it skips the merge when the list is absent
```

##### Impact

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:105

Changed

```text
List becomes optional on input
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:82

Changed

```text
Merge only when the list is present; merge call goes to the entity
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:262

Changed

```text
Create and validate read null as empty
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:256

Changed

```text
Merge and licence limit
```

helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/AdditionalFieldsHelper\.cs\:9

Changed

```text
Delegates to the entity
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:52

Changed

```text
Write-back mappings count as users of a removed field
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/AdditionalFieldInUse\.cs\:17

Changed

```text
Third user category and sentence
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:38

Changed

```text
Registers the new port
```

contract

Lighthouse\.Backend\/openapi\/v1\.json\:1

Changed

```text
New route and optional list
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:421

Changed

```text
Editor removed; fields stay loaded read-only for write-back
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:154

Changed

```text
No fields question or fields-changed flag
```

ui

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:127

Changed

```text
Usage event call removed
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:55

Changed

```text
Places the block, feeds level editors, re-reads after a level save
```

hook

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts\:29

Changed

```text
Adds a refresh that keeps the shown list
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:281

UnchangedCompatible

```text
Posts an empty list on create
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx\:1

UnchangedCompatible

```text
Receives fields and onSaved as props already
```

test\-support

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/workTrackingSystemConnections\.ts\:128

UnchangedCompatible

```text
Sends the list on create
```

script

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
Builds the new examine command; existing probes that PUT a list keep working
```

docs

docs\/settings\/usagedata\.md\:65

Changed

```text
Event 19 names the tab
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx\:1

Changed

```text
Awaits the save before closing its dialog; dialog moves to its own file
```

ui

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:1

Changed

```text
Two field calls; update omits the list
```

script

\.nwave\/examine\.json\:1

Changed

```text
One command entry
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsDto\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IAdditionalFieldsAdministration\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsAdministrationService\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/AdditionalFieldsOutcome\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/RemovedAdditionalField\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/DefaultNamingAField\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/OwnerNamingFields\.cs\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/FieldEditDialog\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/MappingSection\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LoneSpinner\.tsx\:1

Changed

```text
New file of this slice
```

code

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/UnderBackToConnections\.tsx\:1

Changed

```text
New file of this slice
```

code

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

Changed

```text
New file of this slice
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionAdditionalFieldsSaveDto\.cs\:6

Changed

```text
Save body with three required members; the connection DTO carries secrets and options a fields save must not accept
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Licensing\/Contracts\/FreeTierAdditionalFields\.cs\:3

Changed

```text
Licensing owns the free field limit; no published type held it
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionCheck\.cs\:6

Changed

```text
Set-up may not reach the connector factory; a narrow published check is all it needs
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionCheck\.cs\:7

Changed

```text
Implements the published check over the existing connector factory
```

ui

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts\:9

Changed

```text
One keyed query of the fields for the block and the level editors
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:21

Changed

```text
Registers the connection check
```

code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/AdditionalFieldDefinition\.cs\:3

Changed

```text
Gained the field copy the detached connection check uses
```

##### Agreement

PUT connection additionalFieldDefinitions\, absent or present

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:190

Producer

Migrated

```text
Omits the list
```

PUT connection additionalFieldDefinitions\, absent or present

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:82

Consumer

Migrated

```text
Absent leaves stored fields
```

PUT connection additionalFieldDefinitions\, absent or present

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/workTrackingSystemConnections\.ts\:128

Producer

UnchangedCompatible

```text
A sent list behaves as before
```

PUT connection additionalFieldDefinitions\, absent or present

Scripts\/examine\/build\-examine\-commands\:1

Producer

UnchangedCompatible

```text
Probes add a field through the old PUT
```

GET and PUT additional\-fields

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:18

Producer

Migrated

```text
New sibling controller answers fields and token
```

GET and PUT additional\-fields

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:190

Consumer

Migrated

```text
New calls for the block
```

Connection concurrency token

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsAdministrationService\.cs\:67

Producer

UnchangedCompatible

```text
Still moves it
```

Connection concurrency token

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:55

Consumer

Migrated

```text
Re-reads the fields after a level save
```

##### Not applicable

None.

##### Boundaries

```text
Organization > Connection mapping tab; GET and PUT /api/{v1,latest}/worktrackingsystemconnections/{id}/additional-fields with body fields, concurrencyToken and startUpdates, answering fields and concurrencyToken; in process IAdditionalFieldsAdministration
```

###### Driven ports

```text
IConnectionReader and IConnectionStore
```

```text
IConnectionCheck (field check)
```

```text
IDomainEventDispatcher (through ConnectionSaveService)
```

```text
Controller depends on the application port; the service depends on ConnectionSaveService, the Tracker integration contracts IConnectionReader, IPredefinedAdditionalFields and IConnectionCheck, and the Licensing contracts ILicenseService and FreeTierAdditionalFields; ConnectionCheck depends on IWorkTrackingConnectorFactory; the entity depends on nothing new; no application or domain type depends on an API DTO
```

###### Failures

####### B1

```text
Stale concurrency token
```

Refusal

```text
409; dialog keeps the typed values, list is re-read
```

####### B2

```text
A removed field is in use
```

Refusal

```text
409 additional-field-in-use; the server sentence is shown in the block
```

####### B3

```text
Tracker check refuses or secret unreadable
```

Refusal

```text
400 with the connector message shown in the dialog
```

####### B4

```text
Over the free plan limit
```

Refusal

```text
403
```

####### B5

```text
Unknown connection
```

Refusal

```text
404
```

####### B6

```text
Fields cannot be read
```

Retry

```text
Could not load the additional fields, with Try again
```

##### Observations

```text
The connection's stored fields (id, display name, reference, predefined) and token, read back after a save
```

fields answer\, or a refusal with status and code

```text
A save that stored nothing from a save that stored the same list, except by the token
```

##### Equality

additional fields read and save

```text
Two field lists are equal when they hold the same ids with the same display name, reference and predefined mark; order is not compared
```

##### Constructors

None.

##### Laws

###### L1

```text
A connection PUT without additionalFieldDefinitions, or with null, changes no field; with a list it merges it
```

Invariant

Adapter

WorkTrackingSystemConnectionController

###### Treatment

Finite

###### Cases

```text
absent keeps user and predefined fields
```

```text
empty list removes user fields only
```

```text
old client list still adds and renames
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

###### L2

```text
The merge never removes or changes a predefined field, keeps a stored id on edit, and never stores a caller-chosen id
```

Invariant

Domain

WorkTrackingSystemConnection

###### Treatment

Finite

###### Cases

```text
predefined omitted or altered
```

```text
rename keeps id
```

```text
negative id added
```

```text
unknown positive id added as new
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

###### L3

```text
A save that removes a user field named by a level default, a unit's own setting or a write-back mapping is refused, names every user, and stores nothing
```

Invariant

Domain

AdditionalFieldInUse

###### Treatment

Finite

###### Cases

```text
level default only
```

```text
Team or Portfolio own value only
```

```text
write-back mapping only
```

```text
all three at once
```

```text
old PUT removing a field together with its mapping is accepted
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

###### L4

```text
A save with a token other than the stored one is refused and stores nothing; after a level-defaults save the re-read token is accepted, and a fields save leaves every level-default version unchanged
```

Invariant

Application

IAdditionalFieldsAdministration

###### Treatment

Finite

###### Cases

```text
stale token
```

```text
level save then old token
```

```text
level save then re-read token
```

```text
fields save then level save with its earlier version
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

###### L5

```text
Fields the tracker check refuses, or a save that adds a user field and leaves more user fields than the licence allows, store nothing and start no update; a rename, reference change or removal is never refused for the licence
```

Invariant

Application

IAdditionalFieldsAdministration

###### Treatment

Finite

###### Cases

```text
connector refuses a reference
```

```text
second user field on the free plan
```

```text
rename, reference change or removal over the limit is accepted
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

###### L6

```text
Updates start only when startUpdates is true and what units fetch moved, for the units on that connection only; Save only stores the change and the next scheduled update downloads everything
```

Invariant

Application

ConnectionSaveService

###### Treatment

Finite

###### Cases

```text
add with Save and update
```

```text
add with save only
```

```text
reorder or unused connection starts nothing
```

```text
The behaviour splits into the listed case classes; no broader input domain changes the outcome
```

###### Evidence

None.

##### Refuted

```text
The current refusal already covers a field used by a write-back mapping
```

```text
Law scope: AdditionalFieldInUse knows defaults and unit owners only, because the connection PUT carried the mappings in the same body
```

```text
The new route removes a field a stored mapping writes to and carries no mappings
```

```text
An omitted field list and an empty one can share one non-nullable DTO list
```

```text
Carrier: the list defaults to empty, so the two cannot be told apart
```

```text
The connection page stops sending the list and its save removes every user field
```

```text
Moving the block needs no tracker check, since the merge and commit are reused
```

```text
Boundary: the check ran in the page's validate call, not in the save
```

```text
A mistyped field reference added on the tab is stored silently
```

##### Claims

###### C1

```text
Saving the connection page changes no field
```

```text
Every user field removed by an unrelated save
```

WorkTrackingSystemConnectionController

```text
PUT connection with no additionalFieldDefinitions
```

updateWorkTrackingSystemConnection

WorkTrackingSystemConnectionController PUT

```text
GET additional-fields answers the same list after the save
```

```text
A caller sending an empty list still removes every user field
```

###### C2

```text
A field in use cannot be removed
```

```text
Settings or write-back pointing at a field that is gone
```

AdditionalFieldInUse

```text
A field list without a used field
```

ConnectionSaveService\.Commit

ConnectionAdditionalFieldsController

```text
409 additional-field-in-use naming the users; list unchanged
```

```text
Direct database edits
```

##### States

Excluded

```text
A stored default, unit setting or write-back mapping naming a removed field, through either route
```

ConnectionSaveService

Admitted

```text
An old client or a script sends a list with no token and overwrites a newer change, as today, for one release
```

WorkTrackingSystemConnectionController

Unknown

```text
A connection page opened before a field was removed saves a new unsaved write-back mapping naming it; the store is expected to reject it with a server error rather than a named refusal
```

Story 6925

##### Models

None.

##### Closure

```text
fields save
```

Safety

Pass

DesignedNotBuilt

```text
Refusals are decided before the only store call; token compare-and-set as on the connection
```

###### Evidence

None.

```text
fields save
```

Inhabitation

Pass

DesignedNotBuilt

```text
GET answers the token a PUT needs; an unused field is removable and a licensed list accepted
```

###### Evidence

None.

```text
fields save
```

PublicReachability

Pass

DesignedNotBuilt

```text
Tab block to service method to new route to application port; level editors read the same query
```

###### Evidence

None.

```text
fields save
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous request; update scheduling is the existing event handler, unchanged
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Assumption negated: the tracker is reachable and the secret valid during a fields save
```

```text
Stored fields
```

```text
Every fields change, removal included, is refused with the connector's message, as the connection page save is today
```

```text
A partly stored change or a silent success
```

```text
Admin fixes the credential on the connection page and retries
```

IAdditionalFieldsAdministration

###### Y2

Bypass

```text
A writer that does not move the connection token: an old client PUT without a token
```

```text
Predefined fields and in-use refusals
```

```text
Its list wins over a concurrent tab save
```

```text
A removed field still named by a setting
```

```text
Ends when the old list is dropped with the other old DTO members
```

Story 6937

###### Y3

SinglePointOfFailure

```text
Commit stored the fields but telling units to update failed
```

```text
Stored fields
```

```text
Units pick the change up at their next scheduled update
```

```text
Answering the save as failed
```

```text
Logged error
```

ConnectionSaveService

##### Architectural tests

###### T1

```text
The application and domain core, the new service included, depends on no API, DTO or adapter type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApplicationCoreRulesReachModulesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ApplicationCoreRules
```

###### T2

```text
No GET action reaches a write of the connection store, the new controller included
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionReadsWriteNothingArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionReadsWriteNothingArchitectureTest
```

###### T3

```text
Neither connection controller adds, removes or edits an additional field itself or decides who to update; both go through the entity merge and the connection save
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionSaveArchitectureTest
```

##### Contract tests

###### T4

```text
New route shape, required token and startUpdates, System Admin, read writes nothing; old PUT without the list keeps fields and with it still merges
```

additional\-fields route and connection PUT

ConnectionAdditionalFieldsController

WorkTrackingSystemService and old API clients

```text
status, JSON names and stored fields over HTTP
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionAdditionalFieldsWireContractTest
```

## ADRs

None.
