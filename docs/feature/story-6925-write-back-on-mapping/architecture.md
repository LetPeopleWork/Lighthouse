# Architecture brief: story\-6925\-write\-back\-on\-mapping

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Absent list means leave as stored: WorkTrackingSystemConnectionDto.WriteBackMappingDefinitions becomes nullable with no initializer, as Story 6924 does for the field list. Absent or JSON null on PUT connection skips the mapping merge; a present list, empty included, is merged as today. Responses always set it; POST create and /validate read null as empty. The connection page omits it from the update and does not send the loaded list back. An old client that sends the list keeps working for one release; Story 6937 removes the member
```
Governed slices: S1

#### D2

```text
A block save replaces only its own level: PUT connections/{id}/write-back-mappings/{appliesTo} with {mappings, concurrencyToken}; the entries carry no appliesTo, the route decides it, so a save cannot reach the other level. GET connections/{id}/write-back-mappings answers all mappings with their appliesTo and the connection token. Mappings of the other appliesTo, a hidden one included, are never touched. This sharpens the Epic design body {mappings, concurrencyToken}
```
Governed slices: S1

#### D3

```text
One token holder rule on the tab: the connection token moves on connection saves, level defaults and additional fields included. Both write-back blocks share one query keyed [writeBackMappings, connectionId] in a new hook useConnectionWriteBackMappings, shaped as useConnectionAdditionalFields, refetchOnWindowFocus and refetchOnReconnect off. An accepted block save puts the returned list and token into that query and re-reads the additional fields; a level-defaults save, a type write or copy in ConnectionMappingPanel and a save in ConnectionAdditionalFields re-read the write-back query. Blocks disable while it is fetching or saving
```
Governed slices: S1

#### D4

```text
A save carries the token of the list the admin changed: payload (that one change applied to the level list) and token come from one read snapshot taken at the change, never a token from a later render. WriteBackMappingsEditor takes busy, refusal and onDialogCancelled, and its onChange returns Promise<boolean>, as AdditionalFieldsEditor does; the dialog closes only on true. On 409 it stays open with its typed values, shows Someone changed this meanwhile and the list is re-read; saving again applies only that change to the re-read list. Delete saves at once (M48)
```
Governed slices: S1

#### D5

```text
Which block sits where is decided by the backend: MappedLevel gains an init property WriteBackScope (WriteBackAppliesTo, null when the level has none; init so no existing constructor call changes), set in ConnectionMappingAdministrationService from one question on LevelsInReach (leaf: Team; right above the leaf: Portfolio; otherwise none), and MappedLevelDto carries it as writeBackScope, omitted when null, on the wire as the enum name. It sits in Application/Mapping because the set-up Domain may reach no published contract, LevelPosition included (OrganisationSetupModuleBoundaries), so there is no Domain WriteBackScope type. The client never compares level numbers
```
Governed slices: S1

#### D6

```text
Target fields: the block offers only stored, non-predefined fields, read from the additional-fields query of Story 6924 (the client filters isPredefined), so the new route takes no placeholder ids and refuses an id that is not such a field. The old PUT still drops a mapping onto a predefined field. NewAdditionalFieldTargets stays only for old PUT and POST payloads that send fields and mappings together (AssignField may become private); an old client sending mappings without fields gets the existing unknown-field refusal for a placeholder
```
Governed slices: S1

#### D7

```text
One merge owner: WorkTrackingSystemConnection.ChangeWriteBackMappings takes WriteBackMappingDefinition models (the shared kernel may not reach API, so the old PUT builds them with NewAdditionalFieldTargets.CreateMapping first) and holds the rule both routes call: drop predefined targets; an id stored in the replaced set updates that mapping; any other id is added as new; unlisted entries of the replaced set are removed. For an updated mapping an incoming new field object is assigned and the stored field id kept, otherwise the incoming id is taken. The old PUT replaces the whole list, the new route the entries of one appliesTo. WriteBackMappings.Refusals runs over the whole merged list
```
Governed slices: S1

#### D8

```text
New port IWriteBackMappingsAdministration (Read, Set) in OrganisationSetup Application/Connections, shaped as IAdditionalFieldsAdministration, over IConnectionReader and IConnectionSaveService only; Set takes a bool premiumFeaturesLicensed, which ConnectionWriteBackMappingsController (API, a legal Licensing caller) reads from ILicenseService.CanUsePremiumFeatures; the controller maps its outcome sum (Read, Saved, ConnectionNotFound, ChangedMeanwhile, NotLicensed, Refused with the messages) to HTTP, NotLicensed as a 403 with no body. Set order: ConnectionSaveService.Open, compare token, licence, merge, unknown-field and Refusals checks, Commit. No tracker call and no UpdateQuestion: no connector reads write-back mappings and a write-back change starts no update. The GET action writes nothing
```
Governed slices: S1

#### D9

```text
No lock during a background refresh (M50): the block is disabled only while it reloads or saves its own data; a save during a refresh applies from the next write-back
```
Governed slices: S1

#### D10

```text
Premium (M64): no LicenseGuard on the new route. The controller asks ILicenseService and passes the answer as premiumFeaturesLicensed; WriteBackMappingsAdministrationService decides, asking no licence itself: NotLicensed, nothing stored, when the wanted list of the level adds or changes a mapping and premiumFeaturesLicensed is false, whatever else it removes; a save that only removes (or resends unchanged) is accepted. A wanted entry is the same mapping when it names the id of a stored mapping of that appliesTo, no other wanted entry has taken it, and value source, field id, value type and date format are equal; WorkTrackingSystemConnection answers this. Page: in WriteBackMappingsEditor the Add button and its Premium notice stay disabled by canAddMapping, the edit IconButton becomes disabled by canAddMapping, the delete IconButton stays disabled only by an unsupported tracker (both also by busy). A 403 shows Write-back mappings are not available on your current plan. OAuth: WriteConsentAlert under each block that holds mappings, with onSignedIn and an accepted save re-reading the configured connections. The connection page drops the editor and the alert; the Connections list keeps its alert
```
Governed slices: S1

#### D11

```text
Block copy and place (M62): inside the level's outlined box, after the Defaults block, a small grey LevelSectionLabel reading Write-back, the same style as Defaults, then the reused editor without its own Sync with Source heading; its add button reads Add write-back. No Premium tag in the label: the existing Premium notice says it. Inside a level block the dialog has no Applies To select and the row no scope text; value sources are filtered by the block scope. Loading is LoneSpinner with a widgetKey, failure is CouldNotLoad with Could not load the write-back mappings and Try again, both in the block; a failed re-read never shows the old list. Levels 3 and higher show nothing (M32, M34, M40). Only Linear uses no item types and it has no write-back, so no connection loses its write-back with the move
```
Governed slices: S1

#### D12

```text
Units on level 3 and higher write nothing back: one check in WriteBackTriggerService.ResolvePortfolioWriteBack, StructureRead.Of(structureQuery).IsRightAboveTheLeaf(LevelId.Of(unit)), after the mappings and licence check and inside its existing try. Both entry points end there (UpperUnitUpdater through ResolveFeatureWriteBackForPortfolio, ForecastUpdater through ResolveForecastWriteBackForPortfolio); the only other stage is TeamUpdater with Team mappings for leaf units, and WriteBackService is reached only through the collector. ResolveFeatureWriteBackForPortfolio therefore returns a Task. The structure query is an optional constructor argument as in UpperItemOutlooks
```
Governed slices: S2

#### D13

```text
Delivery forecast publishing to a source release is a separate per-Delivery opt-in, not a write-back mapping, and is not changed by this Story
```
Governed slices: S2

#### D14

```text
No formal model and no Quint, TLA+ or Agda claim: the only shared state is compare-and-set on the existing connection token between writers, with no retry loop, crash window or new protocol step, covered by port tests in both save orders; the level rule is a total function of the level place covered by examples
```
Governed slices: S1

#### D15

```text
Tests whose subject changes. Backend unit tests over mocks, no host, nothing to move: WorkTrackingSystemConnectionControllerWriteBackTest, ConnectionWriteBackRefusalsTest, WriteBackLicenseGateTest, WorkTrackingSystemConnectionControllerTest, ConnectionMappingAdministrationServiceTest, WriteBackTriggerServiceTest, UpperUnitUpdaterTest; a test that removes mappings by leaving the list out must now send an empty list. Host tests (HostUsersStillToMove): QuietWriteBack Slice01WriteBackCollectionTest keeps its rows, they observe queue rounds of the composed host (only an await changes); WriteBackMappingForNewAdditionalFieldIntegrationTest stays until Story 6937 retires the placeholder path; Slice04QuietWriteBackTest and RecurringBlackoutRulesWriteBackIntegrationTest keep their subject. So no line comes off the list in this Story. Frontend: WriteBackMappingsEditor, ModifyConnectionSettings (main and signInRights), useConnectionSave, WorkTrackingSystemService, ConnectionMappingTab (main and states), ConnectionMappingLevels.levelAddedLater and ConnectionAdditionalFields tests. No E2E test names write-back
```
Governed slices: S1

#### D16

```text
Carriers: decisions on WorkTrackingSystemConnection (merge, same-mapping question), WriteBackMappings, LevelsInReach (scope) and WriteBackTriggerService; the licence is asked in the API controller and the delete-only decision made in the application service; effects in that service, ConnectionSaveService and the updaters; errors as the outcome sum and ApiError codes; no new per-process state; client state is the shared query and the open dialog
```
Governed slices: S1

#### D17

```text
EXAMINE: extend the source Scripts/examine/additional-fields-edit-show.cs (the bin copy is built and git-ignored) and the header and verdict count in build-examine-commands with a write-back section: new-route read and save per level, other level kept, old PUT without the list keeps mappings, stale 409, unknown field refused, without a licence adding is 403 and deleting is accepted. For level 3 it replaces only the outbound tracker write port with a recorder, runs a forecast on a level 2 and a level 3 unit and prints what each would send. The block, dialog and loading and failure looks are waived for EXAMINE (M49); Vitest covers them
```
Governed slices: S1, S2

#### D18

```text
The old connection PUT does not take the delete-only rule; no page sends it mappings and its clients are being removed, so it keeps its behaviour. Without the list it is never refused for stored mappings and leaves them alone: the write-back licence check in HasLicenseFor runs only when the request carries writeBackMappingDefinitions. With the list, a non-empty merged result without Premium is 403 and nothing is saved, even if it only removes; an empty one removes all and is accepted. POST create is unchanged. /validate reads an absent list as empty, so a connection with leftover mappings validates without Premium because the page sends none. The shipped fieldsSent condition for the additional-field limit stays a separate condition
```
Governed slices: S1

#### D19

```text
Architecture census lines that change. AccessHttpAdaptersLayoutArchUnitTest TheMeasuredNumberOfGuardedActions 292 to 294 with its comment. DataOwnership/WritesIntoAnotherContextsTable: remove API.WorkTrackingSystemConnectionController -> WriteBackMappingDefinition, add Models.WorkTrackingSystemConnection -> WriteBackMappingDefinition (refactor commit). KernelCatalogue row WriteBack.WriteBackAppliesTo gains KernelBlocker.Shared. layerBoundaries.enforcement.test.ts: delete the ModifyConnectionSettings.tsx to WriteBackMappingsEditor.tsx line. No line changes in the Licensing, TrackerIntegration, OrganisationSetup or Forecasting lists, ContextContractsMembership, the membership lists or HostUsersStillToMove. If a census asks for another line, stop and return to DESIGN
```
Governed slices: S1, S2

### Constraints

#### K1

```text
Write-back stays Premium; AppliesTo stays Team or Portfolio; no migration; mappings stay per connection
```
Governed slices: S1

#### K2

```text
No new length or range bound on mappings or date format; today refusals (unique target per scope, target required, usable date format) are unchanged
```
Governed slices: S1

#### K3

```text
RBAC: GET and PUT write-back-mappings are System Admin, as the connection routes are; no new permission; a read writes nothing
```
Governed slices: S1

#### K4

```text
No line under the level 2 block about levels above; no write-back block on level 3 and higher; no usage event
```
Governed slices: S1

#### K5

```text
Built on Stories 6923 and 6924: nothing builds before both are on main. Locators of files that exist only after them name the nearest existing file. Committed OpenAPI document is regenerated; user docs wait for the joint finalize
```
Governed slices: S1

#### K6

```text
A wire test sends a JsonObject body with PutAsync(route, JsonContent.Create(body)); PutAsJsonAsync with a JsonObject fails inside the client
```
Governed slices: S1

### Reuse

None.

### Impact

None.

### Agreement

None.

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

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts

Extend

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionWriteBackMappingsDto\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IWriteBackMappingsAdministration\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsAdministrationService\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsOutcome\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/MappingEditDialog\.tsx

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedLevel\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/NewAdditionalFieldTargets\.cs

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

None.

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessHttpAdaptersLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

None.

Scripts\/examine\/additional\-fields\-edit\-show\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Tests.Acceptance.WriteBackOnMapping.WriteBackMappingsEditTest|FullyQualifiedName~ConnectionWriteBackMappingsWireContractTest|FullyQualifiedName~WriteBack|FullyQualifiedName~ConnectionMappingAdministrationServiceTest|FullyQualifiedName~Tests.Architecture|FullyQualifiedName~TestHostUseGuardTest"
pnpm --dir Lighthouse.Frontend test ConnectionWriteBack WriteBackMappingsEditor ConnectionMapping ConnectionAdditionalFields EditConnection ModifyConnectionSettings useConnectionSave WorkTrackingSystemService layerBoundaries
bash Scripts/examine/bin/additional-fields-edit-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
Through IWriteBackMappingsAdministration, over HTTP and on the Connection mapping tab: read; add, edit and remove under each level; save the connection page; save one level then the other; save with an old token; without Premium with stored mappings, delete one, delete all, add, change one, and delete one while changing another; rename that connection without the list; load slowly and fail the load
```

```text
Mappings appear in the box of the Team level and of the level right above it under a Write-back label, none higher; a level save keeps the other level; the connection page shows no write-back and its save keeps the mappings; a stale save is refused with typed values kept; without Premium the Premium notice stays, Add and Edit are disabled, Delete works and is saved, and any add or change is refused with nothing stored; spinner, then list, or Could not load with Try again
```

```text
A connection save removes a mapping or is refused for a stored one; without Premium a delete is refused or an add or change is stored; saving one level removes or alters the other; own saves on the tab report a conflict; a level 3 block appears; a failed load shows an empty list
```

##### Promises

P1

P2

P3

P4

P5

#### Prefactoring

```text
One refactor commit before the behaviour change. WorkTrackingSystemConnectionController.cs: sum-type not applicable, one type; move UpdateWriteBackMappingDefinitions onto WorkTrackingSystemConnection (L3), with the two DataOwnership writer lines in the same commit. WriteBackMappingsEditor.tsx: split-now, MappingEditDialog to MappingEditDialog.tsx. WorkTrackingSystemConnection.cs, WorkTrackingSystemConnectionsController.cs, WorkTrackingSystemConnectionDto.cs, MappedLevelDto.cs, MappedLevel.cs, LevelsInReach.cs, ConnectionMappingAdministrationService.cs, OrganisationSetupModule.cs, NewAdditionalFieldTargets.cs, ConnectionMappingPanel.tsx, ConnectionMappingLevels.tsx, ConnectionAdditionalFields.tsx, ModifyConnectionSettings.tsx: not-applicable, one unit with its props or result type each. useConnectionSave.ts: not-applicable, one hook. ConnectionMapping.ts and models/WorkTracking/WorkTrackingSystemConnection.ts: not-applicable, existing model modules left as they are. WorkTrackingSystemService.ts: not-applicable, one-file service convention. openapi/v1.json: generated. build-examine-commands and additional-fields-edit-show.cs: not-applicable, one script each. layerBoundaries.enforcement.test.ts and the Architecture census files: not-applicable, lists
```

```text
Every current save, refusal and rendered editor behaves the same
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~WriteBack
pnpm --dir Lighthouse.Frontend test WriteBackMappingsEditor
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

UpdateWriteBackMappingDefinitions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:287

Replace

```text
moves to the connection entity so both routes call one owner
```

WorkTrackingSystemConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:1

Extend

```text
owns its mappings and their refusals; takes the merge
```

WriteBackMappings

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WriteBack\/WriteBackMappings\.cs\:6

Reuse

```text
the one completeness and uniqueness rule
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:1

Reuse

```text
Open and Commit guard the token and save
```

WriteBackMappingsEditor

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.tsx\:266

Extend

```text
appliesTo, busy and refusal; edit off without Premium, delete stays
```

WriteConsentAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.tsx\:28

Reuse

```text
self-hiding consent notice
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:261

Extend

```text
reads a null list as empty
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:107

Extend

```text
one nullable member
```

MappedLevelDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs\:8

Extend

```text
carries writeBackScope, omitted when null
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
registers the new port
```

ConnectionMappingLevels

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:53

Extend

```text
places the block after the level defaults
```

ConnectionMappingSchema

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Extend

```text
optional writeBackScope
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:587

Extend

```text
loses the editor and consent alert
```

WorkTrackingSystemService

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:233

Extend

```text
owns the connection resource
```

build\-examine\-commands

Scripts\/examine\/build\-examine\-commands\:1

Extend

```text
the one builder of examine commands
```

openapi

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
generated from the routes
```

ConnectionWriteBackMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs\:1

CreateNew

```text
thin sub-resource adapter as for additional fields; the connection controller is already wide
```

ConnectionWriteBackMappingsDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionWriteBackMappingsDto\.cs\:1

CreateNew

```text
the request entry carries no appliesTo, so the existing entry DTO cannot be the request
```

IWriteBackMappingsAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IWriteBackMappingsAdministration\.cs\:1

CreateNew

```text
no application port owns a mappings-only save
```

WriteBackMappingsAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsAdministrationService\.cs\:1

CreateNew

```text
no application port owns a mappings-only save
```

WriteBackMappingsOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsOutcome\.cs\:1

CreateNew

```text
outcome sum of the new port
```

LevelsInReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:14

Extend

```text
already asks each level its position for the mapping; answers the write-back scope
```

ConnectionWriteBack

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx\:1

CreateNew

```text
block with its own query, loading, failure and save
```

MappingEditDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/MappingEditDialog\.tsx\:1

CreateNew

```text
dialog split from the editor file
```

ConnectionMappingPanel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Extend

```text
passes the block its data and re-reads every token holder after a write
```

MappedLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedLevel\.cs\:7

Extend

```text
init property WriteBackScope
```

MappedLevelsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:350

Extend

```text
sets the scope on each mapped level
```

NewAdditionalFieldTargets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/NewAdditionalFieldTargets\.cs\:12

Extend

```text
the controller stops calling AssignField once the merge moves
```

useConnectionWriteBackMappings

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts\:1

CreateNew

```text
the one query and token holder both blocks and the other tab writers share
```

ConnectionAdditionalFields

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:1

Extend

```text
a field save re-reads the write-back query
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:55

Extend

```text
stops taking and sending write-back mappings
```

writeBackMappingDefinitions

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:122

Extend

```text
the list becomes optional so an update can leave it out
```

WriteBackMappingsEditor

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts\:20

Extend

```text
the listed edge is gone
```

TheMeasuredNumberOfGuardedActions

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessHttpAdaptersLayoutArchUnitTest\.cs\:32

Extend

```text
292 to 294
```

WritersNotYetInAModule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:35

Extend

```text
the mapping writer moves to the connection
```

WriteBackAppliesTo

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:443

Extend

```text
the row gains Shared
```

VERDICT

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

Extend

```text
write-back section of the examine command
```

LevelSectionLabel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelSectionLabel\.tsx\:1

Reuse

```text
the small grey section label of a level box
```

CouldNotLoad

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx\:1

Reuse

```text
the failure look of the tab
```

LoneSpinner

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LoneSpinner\.tsx\:1

Reuse

```text
the loading look, with its widgetKey
```

useConnectionAdditionalFields

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts\:1

Reuse

```text
the field list of the dialog and the pattern for the new query hook
```

ILicenseService

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:31

Reuse

```text
the new controller asks it as the connection controller does
```

##### Impact

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:107

Changed

```text
list becomes nullable; response also gains nothing
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:83

Changed

```text
skips the merge when absent
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:267

UnchangedCompatible

```text
create and validate read null as empty
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:23

Changed

```text
gains the merge
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs\:8

Changed

```text
each mapped level gains writeBackScope, additive
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:587

Changed

```text
editor, its state and the consent alert leave the connection page
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Changed

```text
places the block and re-reads token holders
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.tsx\:266

Changed

```text
scope fixed by the block; dialog moves to its own file
```

client

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:233

Changed

```text
two new calls; update omits the list
```

contract

Lighthouse\.Backend\/openapi\/v1\.json\:1

Changed

```text
regenerated
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:1

UnchangedCompatible

```text
present lists behave as before; only nullable access edits
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WriteBackMappingForNewAdditionalFieldIntegrationTest\.cs\:1

UnchangedCompatible

```text
old payload path kept
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs\:1

Changed

```text
thin sub-resource adapter as for additional fields; the connection controller is already wide
```

wire

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/ConnectionWriteBackMappingsDto\.cs\:1

Changed

```text
the request entry carries no appliesTo, so the existing entry DTO cannot be the request
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IWriteBackMappingsAdministration\.cs\:1

Changed

```text
no application port owns a mappings-only save
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsAdministrationService\.cs\:1

Changed

```text
no application port owns a mappings-only save
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WriteBackMappingsOutcome\.cs\:1

Changed

```text
outcome sum of the new port
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/LevelsInReach\.cs\:14

Changed

```text
answers the write-back scope of a level
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx\:1

Changed

```text
block with its own query, loading, failure and save
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/MappingEditDialog\.tsx\:1

Changed

```text
dialog split from the editor file
```

composition

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
registers the new port
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.tsx\:1

Changed

```text
places the block per level with a scope
```

model

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Changed

```text
optional writeBackScope
```

script

Scripts\/examine\/build\-examine\-commands\:1

Changed

```text
write-back section in the examine command
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappedLevel\.cs\:7

Changed

```text
init property WriteBackScope
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:350

Changed

```text
sets the scope on each mapped level
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/NewAdditionalFieldTargets\.cs\:12

Changed

```text
the controller stops calling AssignField once the merge moves
```

ui

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts\:1

Changed

```text
the one query and token holder both blocks and the other tab writers share
```

ui

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:1

Changed

```text
a field save re-reads the write-back query
```

ui

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:55

Changed

```text
stops taking and sending write-back mappings
```

model

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:122

Changed

```text
the list becomes optional so an update can leave it out
```

test

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts\:21

Changed

```text
the listed edge is gone
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessHttpAdaptersLayoutArchUnitTest\.cs\:32

Changed

```text
292 to 294
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs\:35

Changed

```text
the mapping writer moves to the connection
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:443

Changed

```text
the row gains Shared
```

script

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

Changed

```text
write-back section of the examine command
```

##### Agreement

PUT connection writeBackMappingDefinitions\, absent or present

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:233

Producer

Migrated

```text
connection page omits it
```

PUT connection writeBackMappingDefinitions\, absent or present

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:86

Consumer

Migrated

```text
absent means leave as stored and is not licence-checked
```

PUT connection writeBackMappingDefinitions\, absent or present

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:267

Consumer

UnchangedCompatible

```text
null read as empty
```

GET and PUT write\-back\-mappings

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:18

Producer

Migrated

```text
new sub-resource adapter beside it
```

GET and PUT write\-back\-mappings

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:233

Consumer

Migrated

```text
new client calls
```

connection mapping answer writeBackScope

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/MappedLevelDto\.cs\:8

Producer

Migrated

```text
additive member
```

connection mapping answer writeBackScope

Lighthouse\.Frontend\/src\/models\/Mapping\/ConnectionMapping\.ts\:1

Consumer

Migrated

```text
optional in the schema
```

Connection concurrency token

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:75

Producer

UnchangedCompatible

```text
every connection save moves it
```

Connection concurrency token

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Consumer

Migrated

```text
re-reads every holder after any tab save
```

##### Not applicable

None.

##### Boundaries

```text
IWriteBackMappingsAdministration and its HTTP route; the Connection mapping tab blocks
```

###### Driven ports

```text
IConnectionReader
```

```text
IConnectionSaveService
```

```text
Controller to application port to Models; the controller asks the licence and passes the answer in; the client reads writeBackScope from the mapping answer
```

###### Failures

####### B2

```text
token older than the connection
```

Refusal

```text
409, nothing stored, typed values kept
```

####### B3

```text
without Premium, a new-route save that adds or changes a mapping, or a connection PUT that sends a non-empty merged list
```

Refusal

```text
403, nothing stored
```

####### B4

```text
field id that is not a non-predefined field of the connection, or an incomplete or duplicate mapping
```

Refusal

```text
400 with the messages, nothing stored
```

####### B5

```text
mappings cannot be read
```

Retry

```text
Could not load the write-back mappings with Try again
```

##### Observations

```text
Stored mappings and connection token read back after a save
```

list of mappings with appliesTo\, token

```text
an unchanged entry rewritten with equal values
```

##### Equality

write\-back mappings read and save

```text
Same set of (id, value source, appliesTo, field, value type, date format); order is not significant
```

##### Constructors

None.

##### Laws

###### L2

```text
Saving one appliesTo leaves every mapping of the other appliesTo equal, with the same id
```

Invariant

Domain

WorkTrackingSystemConnection

###### Treatment

Finite

###### Cases

```text
save Team list while Portfolio mappings exist
```

```text
save empty Portfolio list while Team mappings exist
```

```text
entry carrying an id of the other appliesTo is added, the other stays
```

```text
two values of appliesTo
```

###### Evidence

None.

###### L3

```text
A PUT connection without the list is not refused because of stored mappings and leaves them equal
```

Invariant

Application

WorkTrackingSystemConnectionController

###### Treatment

Finite

###### Cases

```text
absent member
```

```text
null member
```

```text
present empty list removes all
```

```text
no Premium, stored mappings, rename without the list is accepted and they stay
```

```text
no Premium, non-empty list sent is 403 and nothing changes, the name included
```

```text
no Premium, stored mappings, validate without the list is not refused
```

```text
shapes of the member and licence state
```

###### Evidence

None.

###### L4

```text
With premiumFeaturesLicensed false a Set is Saved only when every wanted entry is a distinct unchanged stored mapping of that appliesTo; otherwise NotLicensed and the stored list is equal
```

Invariant

Application

WriteBackMappingsAdministrationService

###### Treatment

Finite

###### Cases

```text
delete one of two: Saved, the other equal
```

```text
delete all: Saved
```

```text
resend unchanged: Saved
```

```text
add one: NotLicensed
```

```text
change value source, field, value type or date format of one: NotLicensed
```

```text
delete one and change another: NotLicensed, both stay
```

```text
same stored id twice: NotLicensed
```

```text
the ways a wanted list can differ from the stored one
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
A block save cannot drop or change the other level mappings
```

```text
silently losing what is written back
```

WorkTrackingSystemConnection

```text
appliesTo from the route plus entries without appliesTo
```

ConnectionWriteBackMappingsController

IWriteBackMappingsAdministration

```text
GET after PUT
```

```text
the old PUT still replaces the whole list when it sends one
```

###### C3

```text
Without Premium no mapping is added or changed through the new route
```

```text
Premium write-back set up on a free instance
```

WriteBackMappingsAdministrationService

```text
wanted entries of one appliesTo and premiumFeaturesLicensed
```

IWriteBackMappingsAdministration\.Set

ConnectionWriteBackMappingsController

```text
NotLicensed or 403, stored list unchanged
```

```text
a caller of the port that passes true unasked; the one caller is the controller, held by the wire row. The old PUT judges every non-empty list
```

##### States

Admitted

```text
Mappings of the hidden appliesTo when no level sits right above the leaf: kept, not shown
```

System Admin

Excluded

```text
A save from the new route carrying two appliesTo values
```

None.

Admitted

```text
Stored mappings on an instance without Premium: a connection save leaves them; the block deletes them one by one
```

System Admin

##### Models

None.

##### Closure

```text
block save isolation
```

Safety

Pass

DesignedNotBuilt

```text
route carries the scope
```

###### Evidence

None.

```text
a mapping saved under each level
```

Inhabitation

Pass

DesignedNotBuilt

```text
stored field plus value source builds it
```

###### Evidence

None.

```text
route, tab block
```

PublicReachability

Pass

DesignedNotBuilt

```text
mapping answer scope and new route
```

###### Evidence

None.

```text
not applicable
```

Liveness

Pass

DesignedNotBuilt

```text
synchronous request, no eventual progress claim
```

###### Evidence

None.

##### Risks

###### Y1

Bypass

```text
old client sends the full list without a token
```

```text
today behaviour of that client
```

```text
it overwrites a newer block save for one release
```

```text
the connection page doing the same
```

```text
removed with Story 6937
```

Story 6937

###### Y2

Stressor

```text
a tab save that moves the token while the dialog is open
```

```text
typed values
```

```text
one refused save
```

```text
false conflict after own saves
```

```text
re-read and save again
```

ConnectionMappingPanel

##### Architectural tests

###### T2

```text
Connection saves stay in the application save service; new port adds no second fetch-change publisher
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionSaveArchitectureTest
```

##### Contract tests

###### T3

```text
Route status codes, token and omit-leaves-stored hold over HTTP. Rows without Premium with stored mappings: new-route PUT that adds answers 403 and GET is unchanged; one that only removes answers 200; connection PUT that renames without the list answers 200 and keeps them; with a non-empty list 403; with an empty list 200 and removes them; validate of that connection without the list is not refused
```

write\-back\-mappings route\, connection PUT and validate

ConnectionWriteBackMappingsController

WorkTrackingSystemService and old API clients

```text
status codes, connection name and stored mappings
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ConnectionWriteBackMappingsWireContractTest
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs

Extend

None.

Scripts\/examine\/additional\-fields\-edit\-show\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Tests.Acceptance.WriteBackOnMapping.UpperUnitsWriteNothingTest|FullyQualifiedName~WriteBack|FullyQualifiedName~UpperUnitUpdaterTest|FullyQualifiedName~ForecastUpdaterTest|FullyQualifiedName~ForecastingModuleBoundaries|FullyQualifiedName~TestHostUseGuardTest"
bash Scripts/examine/bin/additional-fields-edit-show
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Resolve IWriteBackTriggerService from the composed services on the in-process SQLite harness for a level 2 and a level 3 unit that both have items, with Portfolio mappings and Premium, feature and forecast passes
```

```text
Level 2 resolves the same updates as before; level 3 resolves none in either pass
```

```text
Level 3 resolves an update in either pass, or level 2 resolves none
```

##### Promises

P6

#### Prefactoring

```text
Refactor commit: ResolveFeatureWriteBackForPortfolio returns Task and UpperUnitUpdater awaits it. WriteBackTriggerService.cs, IWriteBackTriggerService.cs, UpperUnitUpdater.cs: not-applicable, one type each
```

```text
Same updates for every unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WriteBackTriggerServiceTest|FullyQualifiedName~UpperUnitUpdaterTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ResolvePortfolioWriteBack

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:79

Extend

```text
the one method every upper-unit write-back passes
```

IsRightAboveTheLeaf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/LevelPosition\.cs\:25

Reuse

```text
existing place rule
```

IWriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:17

Extend

```text
same port, feature resolution becomes asynchronous
```

UpperUnitUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:156

Extend

```text
awaits the resolution
```

VERDICT

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

Extend

```text
level 2 and level 3 recorder section
```

##### Impact

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:17

Changed

```text
feature resolution returns a Task
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdater\.cs\:156

Migrated

```text
awaits it
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:340

UnchangedCompatible

```text
already awaits the forecast entry; an empty list is staged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:96

Migrated

```text
awaits
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:957

Migrated

```text
awaits the feature pass; constructor argument optional
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdaterTest\.cs\:1

Migrated

```text
mock returns a Task
```

application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
level check in the one portfolio method
```

script

Scripts\/examine\/additional\-fields\-edit\-show\.cs\:1

Changed

```text
level 2 and level 3 recorder section
```

##### Agreement

None.

##### Not applicable

agreement

```text
the changed interface is in-process and its callers change in the same commit; no wire or stored shape changes
```

contract_tests

```text
one deployable, no producer and consumer that change apart
```

##### Boundaries

```text
IWriteBackTriggerService, reached by UpperUnitUpdater and ForecastUpdater
```

###### Driven ports

```text
IOrganisationStructureQuery
```

```text
Forecasting application reads the OrganisationSetup contract
```

###### Failures

####### B1

```text
the structure cannot be read
```

Refusal

```text
no update resolved, error logged, refresh continues
```

##### Observations

```text
Updates resolved for a unit by refresh and by forecast
```

list of write\-back updates

```text
a unit with no items from a unit on a higher level; the oracle gives each unit items
```

##### Equality

resolved updates

```text
Same work item, target field and value
```

##### Constructors

None.

##### Laws

###### L1

```text
A unit resolves no update unless its level is right above the leaf units; on that level the updates are as before
```

Invariant

Application

WriteBackTriggerService

###### Treatment

Finite

###### Cases

```text
level right above, feature pass
```

```text
level right above, forecast pass
```

```text
level 3, feature pass
```

```text
level 3, forecast pass
```

```text
levels not yet built, Portfolio writes
```

```text
finite level places and two passes
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
A unit on level 3 or higher stages no write-back
```

```text
overwriting a tracker field with a figure nobody configured for that level
```

WriteBackTriggerService

```text
unit, connection, items
```

ResolvePortfolioWriteBack

WriteBackCollector

```text
tracker write port receives nothing for that unit
```

```text
a later caller that builds updates without this service
```

##### States

None.

##### Models

None.

##### Closure

```text
upper units write nothing
```

Safety

Pass

DesignedNotBuilt

```text
both entry points end in the guarded method
```

###### Evidence

None.

```text
level right above still writes
```

Inhabitation

Pass

DesignedNotBuilt

```text
IsRightAboveTheLeaf true for it, built or not
```

###### Evidence

None.

```text
refresh and forecast
```

PublicReachability

Pass

DesignedNotBuilt

```text
both updaters call the port
```

###### Evidence

None.

```text
not applicable
```

Liveness

Pass

DesignedNotBuilt

```text
a pure filter adds no waiting
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
Forecasting reaches the organisation structure only through its contracts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ForecastingModuleBoundaries
```

##### Contract tests

None.

## ADRs

None.
