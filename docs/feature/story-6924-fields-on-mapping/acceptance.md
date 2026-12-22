# Acceptance brief: story\-6924\-fields\-on\-mapping

## Slices

### S1

##### Covers

P1

```text
An admin adds, edits or deletes a field on the Connection mapping tab
```

```text
Each saves at once with the whole list and the version read, in a block above the levels
```

```text
Fields are edited where the settings that read them are
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

saves an added field at once\, edited field\, deleted field\; shows Additional fields \(all levels\) above the levels

```text
the block is placed inside the level list but before the first level
```

###### Obligations


##### Covers

P1

```text
An admin saves added, renamed and removed fields on their own
```

```text
Ids are kept, new fields get their own id, the trackers own fields stay, a foreign id is added as new
```

```text
The stored list is what the admin sent
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

added\, renamed and removed\, supplied field\, unknown id scenarios

```text
a predefined field is reordered
```

###### Obligations





##### Covers

P1

```text
A field is added and a level default is opened
```

```text
The new field is offered at once
```

```text
No reload is needed to use a new field
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

offers a field just added to the level defaults without opening the tab again

```text
only one of the level editors reads the fields query
```

###### Obligations

None.

##### Covers

P2

```text
An admin opens the connection page and saves it
```

```text
No field block, the save sends no field list, validation still sends it, no usage event
```

```text
Saving the connection never changes a field
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx

shows no Additional Fields and saves the connection without sending the list

```text
the write-back editor loses the field names
```

###### Obligations


##### Covers

P2

```text
An older client saves the connection with no list, null, or an empty list
```

```text
Absent and null keep every field, empty removes the admins own
```

```text
Old and new clients both get what they asked for
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

connection save with no field list\; with an empty field list

```text
an old list no longer renames a field, which existing controller tests prove
```

###### Obligations





##### Covers

P2

```text
A connection is created or validated with a null field list
```

```text
It is read as none
```

```text
Creating a connection is not broken
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

Creating\_or\_checking\_a\_connection\_reads\_a\_null\_field\_list\_as\_none

```text
the created connection gains a field nobody sent
```

###### Obligations


##### Covers

P3

```text
A field in use is removed from the fields list
```

```text
Refused naming level default, unit and write-back mapping, nothing stored
```

```text
The admin learns where to look
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

write\-back only\; level default\, unit and write\-back mapping

```text
the refusal words the mapping in any sentence holding write-back
```

###### Obligations



##### Covers

P3

```text
An older client removes a field together with the mapping writing to it
```

```text
Accepted
```

```text
Cleaning up both in one save still works
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

removes\_a\_field\_together\_with\_the\_mapping\_writing\_to\_it\_is\_accepted

```text
the mapping is kept pointing at nothing
```

###### Obligations


##### Covers

P3

```text
The server refuses a removal because the field is in use
```

```text
The block shows the server sentence and keeps the field listed
```

```text
The admin sees why
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

shows where a field is still used when it cannot be deleted

```text
the sentence stays after the next successful save
```

###### Obligations


##### Covers

P4

```text
An admin adds, renames, changes or removes a field and chooses update now, save only, or changes order only
```

```text
Updates start only for update now, only for the units on that connection
```

```text
Units refetch only when asked
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsUpdatesTest\.cs

Updating\_now\_tells\_exactly\; Save\_only\_a\_new\_order\_and\_a\_connection\_nobody\_uses

```text
updates are queued twice by a second publisher the harness does not see
```

###### Obligations




##### Covers

P4

```text
An admin answers Save and update, Save only or Cancel, or nobody uses the connection
```

```text
The choice is sent, Cancel sends nothing and keeps the typed values, the usage event follows only an answered question with Now or Later
```

```text
No surprise refetch
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Save and update\, Save only\, Cancel\, nobody uses the connection

```text
the question text is wrong for fields
```

###### Obligations


##### Covers

P4

```text
A save is made on an outdated copy, also after a level defaults save
```

```text
Refused and nothing stored; a fresh copy is accepted; level versions stay
```

```text
Nobody is overwritten
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

outdated copy\; level defaults save outdates the fields copy

```text
the token is compared only after the tracker check
```

###### Obligations





##### Covers

P4

```text
The server refuses a save: stale, tracker, or plan
```

```text
The dialog keeps what was typed; after a stale one the list is read again and saving applies only that change
```

```text
Nothing typed is lost
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Someone changed this meanwhile\; keeps what was typed when \.\.\.

```text
the plan refusal shows no message at all
```

###### Obligations

None.

##### Covers

P4

```text
A level default is saved on the tab
```

```text
The fields are read again, Add Field waits, the next save carries the new version
```

```text
No false someone-changed refusal
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

reads the fields again after a level default is saved

```text
edit and delete stay enabled while reading
```

###### Obligations


##### Covers

P1

```text
The free plan adds a second own field, a first one, or removes one of three
```

```text
Only the add beyond the limit is refused; a save that only removes is never refused
```

```text
A downgraded connection can be cleaned up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

free plan scenarios and removes only

```text
the refusal is worded differently; a change that adds nothing is covered by its own row
```

###### Obligations


##### Covers

P4

```text
The tracker refuses the wanted fields or a stored secret cannot be read
```

```text
Refused with the trackers words or the secret name, nothing stored, no update
```

```text
A mistyped reference is not stored silently
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

tracker check refuses\; secret cannot be read

```text
the check runs on a detached copy that lacks the stored options
```

###### Obligations


##### Covers

P1

```text
A System Admin or a viewer uses the fields route
```

```text
Fields and version with these names on v1 and latest; version and update choice required; refusals keep status and code; viewer gets 403
```

```text
Clients and the tab can tell outcomes apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

reads and saves\; without the version\; each refusal\; no admin \(the ten saving cases each seen failing for a deliberate production break after the test client call was corrected\)

```text
the read also answers extra connection data
```

###### Obligations


##### Covers

P1

```text
The fields of a connection are read, or an unknown connection is used
```

```text
The read answers the stored list and version and writes nothing; unknown is not found
```

```text
Opening the tab changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

Reading\_answers\.\.\.writes\_nothing\; unknown connection

```text
a predefined field the tracker serves but has not stored is not answered
```

###### Obligations


##### Covers

P2

```text
A saving controller is compiled
```

```text
Neither adds, removes or edits an additional field itself
```

```text
One rule for both routes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

NeitherSavingController\_AddsRemovesOrEditsAnAdditionalFieldItself

```text
a controller replaces the whole list through a property
```

###### Obligations


##### Covers

P5

```text
The fields are slow, fail to load, fail to reload, or the mapping is unavailable
```

```text
A lone spinner, then Could not load the additional fields with Try again, never an empty or old list, also beside a mapping with no types or a failed mapping
```

```text
No empty-looking answer
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

spinner\; Could not load\; reading them again fails\; beside a mapping

```text
the spinner is drawn over the previous list during a reload
```

###### Obligations

None.

##### Covers

P3

```text
A field only a level default or only a unit names is removed
```

```text
Refused naming that user
```

```text
The admin learns where to look
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Commit\_RemovingTheFieldOnlyTheTeamsDefaultNames\_IsRefusedNamingThatDefault\; Commit\_RemovingAFieldATeamLists\_IsRefusedNamingTheTeam

```text
the fields route skips the shared commit, which the three-users scenario covers
```

###### Obligations



##### Covers

P2

```text
The new fields service is compiled
```

```text
It depends on no API, DTO or adapter type
```

```text
One owner of the rule behind both routes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApplicationCoreRulesReachModulesArchUnitTest\.cs

dotnet test \-\-filter FullyQualifiedName\~ApplicationCoreRules

```text
the service is placed outside the module the rule reads
```

###### Obligations


##### Covers

P1

```text
On the free plan, a connection holding three own fields renames one, or changes its reference
```

```text
The save is accepted and the change stored
```

```text
A downgraded connection can still be corrected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

A\_save\_that\_changes\_a\_field\_and\_adds\_none\_is\_never\_refused\_for\_the\_licence

```text
an add combined with a removal that leaves the count unchanged is judged either way
```

###### Obligations



##### Covers

P4

```text
A field is added, updates are asked for now or left for later, the connection is only renamed, nobody uses it, or the copy is stale (was: Slice01 update and nothing-starts host scenarios)
```

```text
Only the Teams and Portfolios on this connection are published for update, and only when asked and when the fetch moved
```

```text
Updates run for the right units and no others
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Commit\_FieldAdded\_PublishesTheTeamsAndPortfoliosOnThisConnectionOnly\; Commit\_UpdatesExactlyTheOwnersWhoseFetchTheSaveMoved\; Commit\_FieldAddedButUpdatesLeftForLater\_PublishesNothing\; Commit\_OnlyTheNameChanged\_PublishesNothing\; Commit\_FieldAddedToAConnectionNoTeamOrPortfolioUses\_PublishesNothing\; Commit\_TheCopyIsStale\_LetsTheConflictThroughAndLogsAndPublishesNothing

```text
the new route stops using this save; the port rows cover that
```

###### Obligations

None.

##### Covers

P4

```text
The published change reaches the update trigger, for Teams and Portfolios or Portfolios only (was: the Task Manager lists an update for every unit)
```

```text
Every named Team, then every Portfolio, is triggered once
```

```text
Each affected unit updates once
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/ConnectionFetchShapeChangedUpdateTriggerHandlerTest\.cs

HandleAsync\_TriggersEveryTeamThenEveryPortfolioOnce\; HandleAsync\_OnlyPortfolios\_TriggersNoTeam

```text
the handler is not registered; these tests do not show the Task Manager
```

###### Obligations

None.

##### Covers

P2

```text
A field is added, removed, re-referenced, relabelled or re-ordered; a token, name or other non-fetch setting changes (was: every unit downloads everything, or nothing starts)
```

```text
The fetch fingerprint moves for every field edit except a new order, and not for settings no unit asks for
```

```text
An update downloads everything only when what is fetched changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

ForConnection\_AnEditToTheConnectionsFields\_MovesExactlyWhenItShapesAFetch\_AndTheWholeFingerprintMovesWithIt\; For\_AFieldDefinitionAddedToTheConnection\_ProducesADifferentFingerprintWithoutTouchingTheOwner\; For\_AnExcludedPropertyChanges\_ProducesTheSameFingerprint

```text
the fingerprint is not recorded after a fetch
```

###### Obligations

None.

##### Covers

P2

```text
The next update after a fetch-shaping change, including after Save only
```

```text
The whole query is downloaded when the fingerprint differs, and only what moved when it does not
```

```text
The new field fills in at the next update
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RefreshFetchDecisionTest\.cs

UpdateWorkItemsForTeam\_TheQueryWasEditedSinceTheLastRefresh\_DownloadsTheWholeQueryAndSaysAConfigurationChangeIsWhy\; UpdateFeaturesForPortfolio\_TheQueryWasEditedSinceTheLastRefresh\_DownloadsEveryFeatureAndSaysAConfigurationChangeIsWhy\; UpdateWorkItemsForTeam\_NothingWasEditedSinceTheLastRefresh\_DownloadsOnlyWhatMovedAndNamesNoReason

```text
a failed update records the new fingerprint: no lower test was found for that former scenario
```

###### Obligations

None.

##### Covers

P4

```text
An update is asked for while the same unit is waiting or running, or one update fails (was: not downloaded twice; a failed update leaves the others updating)
```

```text
A waiting unit is not queued again, and a failed update releases the work held behind it
```

```text
One failure or a double request does not stall or double the updates
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/UpdateQueueServiceTests\.cs

EnqueueUpdate\_ExistingUpdate\_DoesNotQueueUpdate\; EnqueueUpdate\_TriggerArrivesWhileInFlight\_RunsAFollowUpAfterTheInFlightRunCompletes\; EnqueueUpdate\_TheUpdateFails\_StillLetsGoOfTheWorkHeldBehindIt

```text
a failed unit stops other units' own queued updates, which none of these tests drives
```

###### Obligations

None.

##### Covers

P2

```text
The connection is saved with an unfinished write-back mapping (was: a refused save starts nothing)
```

```text
The save is refused with the mapping's text before anything else
```

```text
Nothing is stored or updated
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Refuse\_with\_the\_exact\_texts\_before\_any\_licence\_check\_when\_updating\_a\_connection\_with\_broken\_mappings

```text
the refusal comes after a store
```

###### Obligations

None.

##### Covers

P2

```text
A connection is looked up (was: looking up stores none of the tracker's own fields)
```

```text
Nothing is stored and no field without an id is shown
```

```text
Reading changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

ReadingAConnectionWithoutAFlaggedRow\_StoresNothingAndInventsNoFieldWithoutAnId

```text
the new fields route writes; its own port row covers that
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin adds, edits and removes a connection's additional fields in the block at the top of its Connection mapping tab, and a removed field no longer appears in that block.
```

```text
Does not show the block's position above the levels, the saved state after a page reload, or any browser rendering.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Every additional field on a connection is fetched for every unit on that connection, after the fields are moved off the connection page.
```

```text
Does not show what a live tracker returns for each unit; it shows only what the public API and test harness can capture, not a real tracker fetch.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Saving the connection page changes no additional field value.
```

```text
Does not cover a save made with no edits on a connection whose fields were changed by another user in the meantime.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Removing an additional field used by a level default, a unit or a write-back mapping is refused, the refusal names where the field is used, and nothing is saved.
```

```text
Does not show that every usage kind is named in the refusal text, or that a field used by nothing is removed when the refusal path is not taken.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
A change that alters what units fetch offers the choice update now, save only, or cancel before anything is saved.
```

```text
Does not show what the update-now path does to unit data after the choice, only that the choice is offered.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
A save made on an outdated copy of the connection page is refused, and the text the user typed stays in the fields.
```

```text
Does not show what the refusal message says or whether the stale copy can be recovered after a reload.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
While the additional fields are loading the block shows a lone spinner, and when they cannot be loaded it shows a could-not-load message with a Try again action, never an empty list.
```

```text
Does not show the spinner timing on a slow connection or that Try again refetches from a failing tracker; no browser is available.
```

None.

None.

None.

### Waivers

#### E2

```text
The host (Claude), as the maintainer allowed on 2026-12-22: "if something needs waiving you may do so"
```

```text
2026-12-22T12:12:13Z
```

```text
What a live tracker is asked for cannot be observed with the public commands: they start no tracker, and the live tracker tests are not run locally. The examiner saw nothing that contradicts the promise.
```

```text
The change touches no tracker connector (git diff 85bfdcc70 HEAD: only the connection check in TrackerIntegration). CsvWorkTrackingConnectorTest.GetWorkItemsForTeam_AdditionalFieldColumns_ReadsEachDefinedFieldAndSkipsEmptyCellsAndMissingColumns reads the fields stored on the connection into the work items; AdditionalFieldsEditTest shows the new route stores them there; AdditionalFieldsUpdatesTest.Updating_now_tells_exactly_the_Teams_and_Portfolios_on_the_connection shows which units are refreshed. The live Jira and Azure DevOps suites run in CI after the push.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```

```text
Probe backend-tests AdditionalFieldsEditTest: 19/19 passed. Named passes: refused removal names level default, unit and write-back mapping using the field; field only a write-back mapping writes to cannot be removed; stale save changes nothing, same change on fresh copy stored; renamed field keeps id and left-out field is removed; added field stored beside others with new version; tracker-supplied field never removed or altered; free plan refuses second own field; save that only removes never refused for licence; level-defaults save outdates fields copy; unknown connection answered not found.
```

### E2

unmet

#### Observations

```text
Probe backend-tests CsvWorkTrackingConnectorTest: 63/63 passed (CSV connector only, unit-level, no live tracker). Named passes: GetWorkItemsForTeam_AdditionalFieldColumns reads each defined field, skips empty cells and missing columns. Shows CSV per-item field read only; no live tracker fetch and no per-unit fetch on a real connection.
```

```text
Limit: combined backend-tests call with comma-separated fragments returned no output (exit 0); per-fragment re-run returned results. No browser available: spinner timing, rendering, block position and reload not observed.
```

observation_gap

#### Waiver

```text
The host (Claude), as the maintainer allowed on 2026-12-22: "if something needs waiving you may do so"
```

```text
2026-12-22T12:12:13Z
```

```text
What a live tracker is asked for cannot be observed with the public commands: they start no tracker, and the live tracker tests are not run locally. The examiner saw nothing that contradicts the promise.
```

```text
The change touches no tracker connector (git diff 85bfdcc70 HEAD: only the connection check in TrackerIntegration). CsvWorkTrackingConnectorTest.GetWorkItemsForTeam_AdditionalFieldColumns_ReadsEachDefinedFieldAndSkipsEmptyCellsAndMissingColumns reads the fields stored on the connection into the work items; AdditionalFieldsEditTest shows the new route stores them there; AdditionalFieldsUpdatesTest.Updating_now_tells_exactly_the_Teams_and_Portfolios_on_the_connection shows which units are refreshed. The live Jira and Azure DevOps suites run in CI after the push.
```

### E3

met

#### Observations

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```

```text
Probe additional-fields-edit-show (public API, fresh db): read answers fields [] with version; add field answers 200 and stores [Story Points]; save on outdated version answers 409 connection-changed-meanwhile, list unchanged; second field on free plan answers 403, list unchanged; field tracker cannot confirm answers 400 additional-fields-not-accepted, list unchanged; read of unknown connection 404. Stored fields saved alone; stale, unlicensed and unconfirmed saves store nothing.
```

### E4

met

#### Observations

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```

```text
Probe backend-tests AdditionalFieldsEditTest: 19/19 passed. Named passes: refused removal names level default, unit and write-back mapping using the field; field only a write-back mapping writes to cannot be removed; stale save changes nothing, same change on fresh copy stored; renamed field keeps id and left-out field is removed; added field stored beside others with new version; tracker-supplied field never removed or altered; free plan refuses second own field; save that only removes never refused for licence; level-defaults save outdates fields copy; unknown connection answered not found.
```

### E5

met

#### Observations

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```

```text
Probe backend-tests AdditionalFieldsUpdatesTest: 7/7 passed. Named passes: Save only of new order and of a connection nobody uses stores and starts no update; updating now tells exactly the Teams and Portfolios on the connection for Adds, Renames, ChangesAReference, Removes.
```

### E6

met

#### Observations

```text
Probe additional-fields-edit-show (public API, fresh db): read answers fields [] with version; add field answers 200 and stores [Story Points]; save on outdated version answers 409 connection-changed-meanwhile, list unchanged; second field on free plan answers 403, list unchanged; field tracker cannot confirm answers 400 additional-fields-not-accepted, list unchanged; read of unknown connection 404. Stored fields saved alone; stale, unlicensed and unconfirmed saves store nothing.
```

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```

```text
Probe backend-tests AdditionalFieldsEditTest: 19/19 passed. Named passes: refused removal names level default, unit and write-back mapping using the field; field only a write-back mapping writes to cannot be removed; stale save changes nothing, same change on fresh copy stored; renamed field keeps id and left-out field is removed; added field stored beside others with new version; tracker-supplied field never removed or altered; free plan refuses second own field; save that only removes never refused for licence; level-defaults save outdates fields copy; unknown connection answered not found.
```

### E7

met

#### Observations

```text
Probe frontend-tests ConnectionAdditionalFields + EditConnection.fieldChange (jsdom, no browser): 26/26 passed in 3 files. Named passes: block titled 'Additional fields (all levels)' above levels listing each field; 'Save and update' saves added field at once with version; 'Save only' saves edit without update; delete saves after question; 'Cancel' saves nothing, keeps typed; no-usage connection saves with no question; 'Someone changed this meanwhile' keeps typed and saves on re-read; refusal 'shows where a field is still used ... keeps it listed'; spinner only, never 'No additional fields configured.'; 'Could not load the additional fields.' with 'Try again', never empty list, reads again; failed re-read drops old list; level-default save re-reads fields; connection page shows no Additional Fields and saves without sending the list.
```
