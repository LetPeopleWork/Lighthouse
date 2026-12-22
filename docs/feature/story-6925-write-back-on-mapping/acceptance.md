# Acceptance brief: story\-6925\-write\-back\-on\-mapping

## Slices

### S1

##### Covers

P1

```text
An admin opens Connection mapping with three levels
```

```text
Write-back appears after the Defaults of the Team level and the level right above it, each with its own mappings; nothing on the third
```

```text
The admin sees write-back beside the level it is written for
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

shows \'Write\-back\' after the Defaults of the Team level and of the level above it\, each with its own mappings\, and on no higher level

```text
the block is shown but its add button does nothing
```

###### Obligations

None.

##### Covers

P1

```text
A third level is added and the connection mapping is read
```

```text
Only the Team level and the level right above it carry a write-back scope
```

```text
No write-back is offered higher up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Only\_the\_Team\_level\_and\_the\_level\_right\_above\_it\_are\_told\_which\_write\_back\_they\_hold

```text
the level is told the right scope but the wire writes null instead of leaving it out, covered by the wire row
```

###### Obligations

None.

##### Covers

P1

```text
The add dialog is opened inside each block
```

```text
Only that level values, no Applies To choice, no scope text, no Sync with Source heading, button reads Add write-back
```

```text
The admin cannot pick the other level by mistake
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.test\.tsx

offers \'Add write\-back\' on the Team level with its own values only\, no \'Applies To\' choice and no \'Sync with Source\' heading

```text
a value hidden from both levels is not noticed
```

###### Obligations

None.

##### Covers

P1

```text
The connection page is opened for a connection that writes back and is saved
```

```text
No write-back and no consent notice; the save carries no mapping list
```

```text
Write-back is no longer on the connection page and saving it keeps the mappings
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

shows no write\-back on the connection page and saves the connection without a mapping list

```text
the check before saving still sends the list
```

###### Obligations

None.

##### Covers

P1

```text
A mapping is added under one level and then one under the other
```

```text
The dialog is titled Add write-back; each save carries only its level list and the current version; the second is not reported as changed meanwhile
```

```text
Adding under a level is saved at once
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

saves a mapping added in \'Add write\-back\' at once with that level\'s list only\, and the next save on the other level without \'Someone changed this meanwhile\'

```text
the sent value type or date format of the new mapping is wrong
```

###### Obligations

None.

##### Covers

P1

```text
A mapping is edited and another deleted
```

```text
The dialog is titled Edit write-back; each change is saved at once with the rest of the level unchanged
```

```text
Edit and delete need no page save
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

saves a change made in \'Edit write\-back\' and then a delete at once\, keeping the rest of the level as it was

```text
only the target field of an edit is checked
```

###### Obligations

None.

##### Covers

P1

```text
The target field list is opened
```

```text
Fields the tracker supplies itself are not offered
```

```text
Only usable targets are offered
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

offers no field the tracker supplies itself as a target

```text
the empty field list wording is wrong
```

###### Obligations

None.

##### Covers

P2

```text
One level is saved with a changed, an added and a removed mapping
```

```text
That level holds the sent list, the other level is equal with the same ids, no tracker connector member is called
```

```text
Saving one level never changes what the other writes back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

A\_save\_of\_one\_level\_adds\_changes\_and\_removes\_its\_mappings\_and\_leaves\_the\_other\_level\_s\_as\_they\_were

```text
a changed date format of an updated mapping is not stored
```

###### Obligations


##### Covers

P2

```text
A save names the id of a mapping of the other level
```

```text
It is added as new and the other stays
```

```text
A save cannot reach the other level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

An\_entry\_naming\_a\_mapping\_of\_the\_other\_level\_is\_added\_and\_that\_mapping\_stays

```text
the added mapping carries wrong values
```

###### Obligations


##### Covers

P2

```text
A target is predefined, foreign, unknown, new, missing or used twice
```

```text
Refused with exactly one reason naming that fault and nothing stored
```

```text
Unusable mappings are not stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

A\_mapping\_without\_a\_usable\_target\_of\_its\_own\_is\_refused\_with\_a\_reason\_and\_nothing\_is\_stored

```text
the reason keeps the expected words but adds misleading ones
```

###### Obligations

None.

##### Covers

P2

```text
Without Premium the connection is saved over HTTP without the mapping list
```

```text
Accepted, renamed, mappings equal
```

```text
Saving the connection page changes no write-back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Without\_Premium\_a\_connection\_save\_that\_sends\_no\_mapping\_list\_is\_accepted\_and\_keeps\_every\_mapping

```text
the answer omits the mappings
```

###### Obligations




##### Covers

P2

```text
An older client sends a filled list without Premium, unchanged or with one mapping left out
```

```text
A sent list is refused, also when it only leaves one out; name and mappings unchanged
```

```text
Older clients keep their behaviour
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Without\_Premium\_a\_connection\_save\_that\_sends\_mappings\_is\_refused\_and\_changes\_nothing

```text
the refusal carries no reason
```

###### Obligations


##### Covers

P2

```text
A connection is checked or created with a null list, or checked without one
```

```text
Read as no mappings and not refused for stored ones
```

```text
Connection checks keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Creating\_or\_checking\_a\_connection\_reads\_a\_null\_mapping\_list\_as\_none

```text
the created connection stores something
```

###### Obligations

None.

##### Covers

P2

```text
The new route and service are inspected
```

```text
They leave storing and update publishing to the connection save
```

```text
One place decides what a save stores
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

SavingOneLevelsWriteBack\_LeavesStoringAndWhoToUpdateToTheConnectionSave

```text
the service saves through a type not named by the rule
```

###### Obligations


##### Covers

P2

```text
The mappings are read and saved over HTTP on both versions, refused in each way, and tried by a viewer
```

```text
Names and statuses as agreed, viewer forbidden, refusals store nothing
```

```text
The tab gets what it needs from the server
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Each\_refusal\_of\_a\_level\_s\_save\_has\_its\_status\_and\_stores\_nothing

```text
a refusal body wording differs
```

###### Obligations


##### Covers

P3

```text
Without Premium a level list is saved that removes, keeps, adds or changes
```

```text
Only removing or keeping is stored; anything else stores nothing
```

```text
Leftover mappings can be deleted, none added or changed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Without\_Premium\_a\_save\_is\_stored\_only\_when\_it\_removes\_or\_keeps\_and\_never\_when\_it\_adds\_or\_changes

```text
the port refusal is not turned into a forbidden answer, which the wire row covers
```

###### Obligations









##### Covers

P3

```text
Without Premium the block is used
```

```text
Premium notice, no usable add or edit, delete works
```

```text
The admin can clean up
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

without Premium offers no usable add or edit\, says why with \'This feature requires a premium license\.\'\, and still deletes

```text
the server refusal is not worded, which another row covers
```

###### Obligations

None.

##### Covers

P3

```text
The server refuses a save for the plan
```

```text
The plan message, typed values kept
```

```text
The admin learns why nothing was saved
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

says \'Write\-back mappings are not available on your current plan\' when the server refuses a save for the plan\, keeping what was typed

```text
the list is not read again afterwards
```

###### Obligations

None.

##### Covers

P3

```text
An OAuth connection without write consent is opened
```

```text
The consent notice under the level that holds mappings only
```

```text
The admin is asked to sign in again
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

shows \'Write\-back needs more rights\.\' under a level that holds mappings when the sign\-in may only read

```text
signing in again does not re-read the connections
```

###### Obligations

None.

##### Covers

P4

```text
Two saves follow each other on the two levels
```

```text
Both stored
```

```text
Own saves never conflict
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Two\_saves\_in\_a\_row\_on\_the\_two\_levels\_are\_both\_stored\_when\_the\_second\_names\_the\_version\_the\_first\_answered

```text
the tab keeps the old version, covered by the page rows
```

###### Obligations

None.

##### Covers

P4

```text
A save names an outdated version
```

```text
Refused, nothing stored, accepted on a fresh copy
```

```text
Another admin change is not overwritten
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

A\_save\_on\_an\_outdated\_copy\_changes\_nothing\_and\_the\_same\_change\_on\_a\_fresh\_copy\_is\_stored

```text
the tab loses typed values, covered by the page row
```

###### Obligations

None.

##### Covers

P4

```text
The page saves on an outdated copy and saves again
```

```text
Message shown, typed values kept, only that change applied to the fresh list
```

```text
Nothing typed is lost
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

says \'Someone changed this meanwhile\'\, keeps what was typed and then saves only that change onto the list read again

```text
the delete path on a conflict shows nothing
```

###### Obligations

None.

##### Covers

P4

```text
The list is read again while the add dialog is open and then saved
```

```text
The other admin mapping is never dropped
```

```text
The version belongs to the list that was changed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

never sends the newer version with the older list when the list was read again while the dialog was open

```text
the typed values are cleared after the refusal
```

###### Obligations

None.

##### Covers

P4

```text
A level default, an additional field, a type or a copy is saved, then a mapping is deleted
```

```text
Accepted with the new version
```

```text
Own changes on the tab never conflict
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

saves without \'Someone changed this meanwhile\' after

```text
a type removal leaves the version old
```

###### Obligations

None.

##### Covers

P4

```text
One level is saving
```

```text
Both add buttons are held
```

```text
A second save cannot use the old version
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

holds both levels\' \'Add write\-back\' while one level is saving

```text
edit and delete stay usable while saving
```

###### Obligations

None.

##### Covers

P4

```text
A background refresh runs
```

```text
Add, edit and delete stay usable
```

```text
Write-back is not locked during refreshes
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

lets a mapping be added\, edited and deleted while a background refresh runs

```text
a lock driven by a source the test does not report as running
```

###### Obligations

None.

##### Covers

P5

```text
The mappings are on their way
```

```text
A lone spinner, no empty-list wording
```

```text
Loading never looks empty
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

shows only a spinner in the block while the mappings are on their way\, never \'No write\-back configured\.\'

```text
another stale text shows beside the spinner
```

###### Obligations

None.

##### Covers

P5

```text
Loading fails and Try again is pressed
```

```text
Could not load with Try again, then the list
```

```text
Failure is visible and recoverable
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

says \'Could not load the write\-back mappings\' with \'Try again\'\, never an empty list\, and reads again

```text
only the Team box is inspected
```

###### Obligations

None.

##### Covers

P5

```text
A later read fails
```

```text
The old list is dropped
```

```text
A stale list never looks current
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

says \'Could not load the write\-back mappings\' and drops the old list when reading them again fails

```text
the other box keeps its old list
```

###### Obligations

None.

##### Covers

P2

```text
Without Premium an older client saves the connection with an empty mapping list
```

```text
Accepted and the mappings are removed
```

```text
An empty list still means none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Without\_Premium\_a\_connection\_save\_that\_sends\_an\_empty\_mapping\_list\_still\_removes\_them

```text
the answer still lists the removed mappings
```

###### Obligations


##### Covers

P2

```text
Without Premium a connection with leftover mappings is checked without the list
```

```text
The check is not refused
```

```text
The connection page can still be saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

Without\_Premium\_a\_connection\_with\_leftover\_mappings\_passes\_the\_check\_when\_no\_list\_is\_sent

```text
the check stores something
```

###### Obligations


##### Covers

P2

```text
A level is saved without the list or without the version, left out or null
```

```text
Refused as a bad request and nothing stored; only a present empty list removes
```

```text
An incomplete save never deletes write-back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

A\_save\_without\_the\_list\_or\_the\_version\_is\_refused\_and\_stores\_nothing

```text
the refusal gives no reason
```

###### Obligations


##### Covers

P1

```text
A third level exists and the connection mapping is read over HTTP
```

```text
Team and Portfolio scope by name on the two levels; the member is left out on the third
```

```text
No write-back is offered higher up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

The\_mapping\_answer\_names\_the\_write\_back\_each\_of\_its\_levels\_holds

```text
a level above the third behaves differently
```

###### Obligations

None.

##### Covers

P1

```text
A block with fields and no mapping is shown
```

```text
It reads No write-back configured.
```

```text
The wording matches the button
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.test\.tsx

should show empty state when additional fields exist but no mappings

```text
the add button tooltip keeps the old words, which no test reads
```

###### Obligations

None.

##### Covers

P1

```text
A block is shown while no additional field is defined
```

```text
It reads Define additional fields first to configure write-back.
```

```text
The wording matches the button
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/WriteBackMappingsEditor\.test\.tsx

should show info message when no additional fields are defined

```text
the add button tooltip keeps the old words, which no test reads
```

###### Obligations

None.

##### Covers

P1

```text
A mapping with a value source this page does not know is saved
```

```text
Refused with a message that says write-back mapping
```

```text
The wording matches the button
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.test\.ts

refuses to save a write\-back mapping whose source this build does not know

```text
the message reaches no screen
```

###### Obligations

None.

### S2

##### Covers

P6

```text
Check which modules Forecasting depends on
```

```text
The organisation structure is reached only through its contracts
```

```text
No change a user sees; the module boundary holds
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

```text
The structure is read through a contract but the place is compared as a number
```

###### Obligations


##### Covers

P6

```text
Ask what a data update and what a forecast would write back for an item of a unit on level 2, 3 and 4, each with the same Portfolio write-back entries and Premium
```

```text
Level 2 gets exactly the size after a data update and the date after a forecast; levels 3 and 4 get nothing
```

```text
A unit on level 3 or higher never overwrites a tracker field
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

```text
The rule compares the level's stored number with the Portfolio level instead of its place; the two differ in no structure the levels port can build here
```

###### Obligations





##### Covers

P6

```text
Ask for a level 2 unit's write-back after a data update and after a forecast while the levels cannot be read
```

```text
Nothing is resolved, the refresh goes on and one error is logged
```

```text
A failure to read the levels overwrites nothing and can be found in the log
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

```text
The logged message names neither the unit nor the cause
```

###### Obligations

None.

##### Covers

P6

```text
Report a finished forecast for a level 3 unit that has a switched-on Delivery
```

```text
The forecast text is written to the Delivery's release once
```

```text
Publishing a Delivery forecast to its release works on a higher level as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

```text
A level check sits in the forecast run, before it reports that the forecast is finished
```

###### Obligations

None.

##### Covers

P6

```text
Ask what a data update would write back for a Portfolio before the levels are built
```

```text
The size is written for every item
```

```text
A Portfolio keeps writing back on an installation without built levels
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

```text
Only the forecast pass is broken before the levels are built; the sibling forecast cases in the same file cover it
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin edits write-back mappings in the block on the Connection mapping tab under the Team level and the level right above it, and the block does not appear under levels 3 and higher.
```

```text
Does not show the block's on-screen placement, or the saved mappings after a page reload.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Saving the connection page changes no write-back mapping.
```

```text
Does not cover saves made on an outdated copy, which are a separate outcome (P4).
```

None.

None.

None.

#### E3

##### Promises

P2

```text
For the units of the Team level and the level right above it, the write-back the user sees after the move is the same as before the move.
```

```text
Does not show the payload a live tracker receives; only the public API and the harness output are captured.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
Without Premium the write-back block is read only and shows the existing Premium notice.
```

```text
Does not show the notice's wording beyond the quoted text in a passing component test, or its appearance.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
An OAuth connection without write consent shows the existing consent alert under the level in the write-back block.
```

```text
Does not show that the alert disappears after consent is granted, or the consent flow itself.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
While a refresh reads the settings the write-back block cannot be edited and says so.
```

```text
Does not show how long the refresh lasts or whether editing resumes on its own after the refresh ends.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
A save made on an outdated copy of the connection page is refused, and the text the user typed stays in the fields.
```

```text
Does not show the refusal message wording or whether the stale copy can be recovered after a reload.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
While the write-back mappings are loading the block shows a lone spinner, and when they cannot be loaded it shows a could-not-load message with a Try again action, never an empty list.
```

```text
Does not show spinner timing on a slow connection or that Try again refetches from a failing tracker; no browser is available.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
A unit on level 3 or higher writes nothing back to the tracker.
```

```text
Does not show tracker-side state; the public API and harness capture stored values and saves, not what a live tracker received.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
While a background refresh runs, the write-back block can still be edited and saved.
```

```text
The oracle does not show when the next write-back uses the saved mapping.
```

None.

None.

None.

#### E11

##### Promises

P3

```text
Without Premium a write-back mapping left over from a Premium time can be deleted in the block, while adding or changing a mapping is not offered.
```

```text
Does not show whether the deleted mapping stays gone after a page reload or what a live tracker receives; the page tests only quote the text a user reads.
```

None.

None.

None.

### Waivers

#### E4

```text
The host, on the maintainer's permission of 2026-12-22 to waive what needs waiving
```

```text
2026-12-22T15:50:15Z
```

```text
The row says the block is read only without Premium. The maintainer decided afterwards (2026-12-22) that a mapping left over from a Premium time can be deleted, but none added or changed. The row can no longer be met as written.
```

```text
Row E11 states the decided behaviour and is examined. The page tests and the wire contract test show that delete works without Premium and that adding or changing is refused with 403 and stores nothing.
```

#### E6

```text
The host, on the maintainer's permission of 2026-12-22 to waive what needs waiving
```

```text
2026-12-22T15:50:15Z
```

```text
The row says the block cannot be edited while a refresh reads the settings. The maintainer decided afterwards (2026-12-22) that a background refresh locks nothing. The row can no longer be met as written.
```

```text
Row E10 states the decided behaviour and is examined. A save on an outdated copy is still refused, which row E7 covers.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

observation_gap

#### Waiver

None.

### E2

met

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

### E3

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

observation_gap

#### Waiver

None.

### E4

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

expectation_defect

#### Waiver

None.

### E5

unmet

#### Observations

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

observation_gap

#### Waiver

None.

### E6

unmet

#### Observations

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

expectation_defect

#### Waiver

None.

### E7

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

observation_gap

#### Waiver

None.

### E8

unmet

#### Observations

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

observation_gap

#### Waiver

None.

### E9

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

```text
Probe backend-tests WriteBackOnMapping (public scenario listing, name + result, exit 0): 29 total, 29 passed. Names (names only, no assertion bodies): level-3 unit writes nothing and refresh goes on when levels unreadable (DataUpdate, Forecast); only unit on level right above Teams writes back (DataUpdate, Forecast); two levels above Teams still publishes Delivery forecast; mapping without usable target refused with reason and nothing stored (tracker-supplied field, other connection's field, missing field, new field, no field, duplicate field); save of one level keeps other level's mappings; save on outdated copy changes nothing, fresh copy stored; only Team and level right above told which write-back they hold; unknown connection read answered not-found; read answers stored mappings with version and writes nothing; two saves on two levels both stored when second names version; without Premium a save stored only when it removes or keeps (drops, sent-as-stored true) and never when it adds or changes (AddsOne, ChangesTheValue, ChangesTheField, ChangesTheValueType, ChangesTheDateFormat, NamesOneTwice, TakesOverOneOfTheOtherLevel: False). Caveat: names and pass only; not tracker payload.

```

observation_gap

#### Waiver

None.

### E10

unmet

#### Observations

```text
Probe frontend-tests (public page-test listing, name + result, exit 0): 6 files, 81 passed, 0 failed. Names passing (test names only, no assertions, no rendered page): ConnectionWriteBack: "shows 'Write-back' after the Defaults of the Team level and of the level above it ... and on no higher level"; "lets a mapping be added, edited and deleted while a background refresh runs"; "saves a mapping added ... without 'Someone changed this meanwhile'"; "says 'Someone changed this meanwhile', keeps what was typed ..."; "without Premium offers no usable add or edit, says why with 'This feature requires a premium license.', and still deletes"; "shows 'Write-back needs more rights.' under a level that holds mappings when the sign-in may only read"; "shows only a spinner in the block while the mappings are on their way, never 'No write-back configured.'"; "says 'Could not load the write-back mappings' with 'Try again', never an empty list"; "shows no write-back on the connection page and saves the connection without a mapping list". WriteBackMappingsEditor: "offers only delete for Linear/Csv/ServiceNow"; "holds add and edit until the licence is known"; "holds add, edit and delete while a save is running". WriteConsentAlert: read-only rights shown; warning beside connection needing consent. Caveat: names and pass result only; no assertion bodies; no browser.

```

observation_gap

#### Waiver

None.

### E11

unmet

#### Observations

```text
Probe additional-fields-edit-show (public API, throwaway instance, exit 0). Steps: (1) read fields [] with version. (2) add field 200, list [Story Points]. (3) save on outdated version 409 code connection-changed-meanwhile, list kept. (4) second field on free plan 403, list kept. (5) unconfirmed field 400 additional-fields-not-accepted, list unchanged. (6) read of unknown connection 404. (7) write-back mapping without licence 403, connection holds []. Premium licence imported 200. (8) save Team level 200 and level above 200; mappings held for [Portfolio,Team]. (9) write-back save on outdated version 409; mappings kept. (10) mapping to unknown field 400. (11) connection save without the mapping list 200; mappings kept [Portfolio,Team]. (12) removing Team mapping with licence removed 200; held [Portfolio]. Set-up: demo scenario loaded, forecast mapping saved under Portfolio. Forecast of unit 2 (level 2) requested 202, refresh history 2 rows. Level added on top; unit 3 holds 6 items of unit 2; forecast of unit 3 202, 1 row. (13) forecast of level-2 unit would send 3 values [AP-004, AP-005, AP-006 with forecastdates]; forecast of level-3 unit with same items would send 0. Probe verdict: fields and each level's write-back read and saved separately; refused saves store nothing; level-3 unit sends nothing to tracker, level-2 does. Limits: API and harness only, no rendered page, no live tracker payload.

```

```text
Probe backend-tests WriteBackOnMapping (public scenario listing, name + result, exit 0): 29 total, 29 passed. Names (names only, no assertion bodies): level-3 unit writes nothing and refresh goes on when levels unreadable (DataUpdate, Forecast); only unit on level right above Teams writes back (DataUpdate, Forecast); two levels above Teams still publishes Delivery forecast; mapping without usable target refused with reason and nothing stored (tracker-supplied field, other connection's field, missing field, new field, no field, duplicate field); save of one level keeps other level's mappings; save on outdated copy changes nothing, fresh copy stored; only Team and level right above told which write-back they hold; unknown connection read answered not-found; read answers stored mappings with version and writes nothing; two saves on two levels both stored when second names version; without Premium a save stored only when it removes or keeps (drops, sent-as-stored true) and never when it adds or changes (AddsOne, ChangesTheValue, ChangesTheField, ChangesTheValueType, ChangesTheDateFormat, NamesOneTwice, TakesOverOneOfTheOtherLevel: False). Caveat: names and pass only; not tracker payload.

```

observation_gap

#### Waiver

None.
