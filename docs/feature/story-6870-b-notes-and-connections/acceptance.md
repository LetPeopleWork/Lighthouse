# Acceptance brief: story\-6870\-b\-notes\-and\-connections

## Slices

### S1

##### Covers

P2

```text
Through the notes controller, edit and delete a note id that does not exist, on a Delivery that holds one note.
```

```text
Both answer Not Found, the caller's profile is never asked for, and the one stored note keeps its text and has no edit mark.
```

```text
A person who changes a note that is gone is told it is not found, and no user profile is stored for that call.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteRefusalsCreateNoProfileTest\.cs

ChangingANoteThatDoesNotExist\_IsNotFound\_AndCreatesNoProfile

None.

###### Obligations

None.

##### Covers

P2

```text
Through the notes controller, on an archived Delivery: add a note, and edit and delete a note id that does not exist.
```

```text
Each is refused with the reason delivery-archived, not with Not Found. The caller's profile is never asked for, and the one stored note stays as it was.
```

```text
The notes of an archived Delivery cannot be changed, and the person is told that it is archived before anything is said about the note. No user profile is stored.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteRefusalsCreateNoProfileTest\.cs

ChangingTheNotesOfAnArchivedDelivery\_IsRefusedAsArchived\_BeforeAMissingNoteIsMentioned\_AndCreatesNoProfile

None.

###### Obligations

None.

##### Covers

P1

```text
Scan every type of the web API for the database context, with an empty list of exceptions.
```

```text
No API type is named. A made-up type that holds the context is named, and types that only use a repository are not.
```

```text
Nothing visible changes: notes are read and written as before, by the code that owns them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

NoApiType\_HoldsTheDatabaseContext

None.

###### Obligations


##### Covers

P1

```text
Compare every write of a table by code in no module with the list of known writers, after the delivery-notes line is deleted.
```

```text
The comparison passes: no code outside Promises writes delivery notes.
```

```text
Nothing visible changes: notes are added, edited and deleted as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

```text
the controller calls the store of the notes itself, because a call to a port named Store is not seen as a write
```

###### Obligations


##### Covers

P2

```text
A caller who may read but not write adds a note, and edits and deletes a note id that does not exist, all on an archived Delivery.
```

```text
Each answers Forbidden, not the archived refusal and not Not Found. The caller's profile is never asked for, and the one stored note stays as it was.
```

```text
A person without the right to write is told only that, and learns nothing about the Delivery or its notes. No user profile is stored.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteRefusalsCreateNoProfileTest\.cs

ACallerWhoMayOnlyRead\_IsForbidden\_BeforeAnArchivedDeliveryOrAMissingNoteIsMentioned\_AndGetsNoProfile

None.

###### Obligations

None.

### S2

##### Covers

P3

```text
Save a Jira connection with a list of settings that leaves out the stored secret
```

```text
The save is stored once and the secret keeps its key, its stored value and its secret mark
```

```text
The connection still signs in after an edit that did not mention the secret
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_stored\_secret\_left\_out\_of\_a\_save\_keeps\_its\_value

None.

###### Obligations

None.

##### Covers

P3

```text
Save with the stored secret sent without a value and without its secret mark
```

```text
The secret keeps its stored value
```

```text
A save cannot blank a secret by forgetting to say that it is one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_stored\_secret\_sent\_without\_a\_value\_keeps\_its\_value\_even\_when\_it\_is\_not\_marked\_as\_a\_secret

None.

###### Obligations

None.

##### Covers

P3

```text
Save with a stored plain setting left out
```

```text
That setting is gone; the address and the secret stay
```

```text
Settings of the former sign-in method leave the connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_plain\_setting\_left\_out\_of\_a\_save\_is\_removed\_and\_the\_others\_stay

None.

###### Obligations

None.

##### Covers

P3

```text
Save with a stored plain setting sent blank
```

```text
The setting is stored blank
```

```text
An admin can clear a plain setting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_plain\_setting\_sent\_blank\_is\_stored\_blank

None.

###### Obligations

None.

##### Covers

P3

```text
Save new values for a stored plain setting and the stored secret, each sent with the opposite marks
```

```text
Both values are the new ones; the secret and optional marks are the stored ones
```

```text
A new secret replaces the old one and stays protected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_save\_replaces\_the\_values\_of\_stored\_settings\_but\_not\_whether\_they\_are\_secret\_or\_optional

None.

###### Obligations

None.

##### Covers

P3

```text
Save with one new secret setting and one new optional setting
```

```text
Both are added with key, value and their own marks
```

```text
New settings of a sign-in method are kept as they were entered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_setting\_the\_connection\_did\_not\_have\_is\_added\_with\_its\_secret\_and\_optional\_marks

None.

###### Obligations

None.

##### Covers

P3

```text
Save with a new setting sent twice with different values
```

```text
The connection holds it once with the last value
```

```text
The connection stays usable after a doubled setting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_new\_setting\_sent\_twice\_is\_stored\_once\_with\_the\_value\_sent\_last

None.

###### Obligations

None.

##### Covers

P2

```text
Save a Jira address with a trailing slash in a save that names another tracker
```

```text
The address is stored without the slash
```

```text
The connection reaches the Jira site
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_Jira\_address\_is\_stored\_without\_its\_trailing\_slash\_even\_when\_the\_save\_names\_another\_tracker

None.

###### Obligations

None.

##### Covers

P2

```text
Save a new name, a new sign-in method and a new setting value
```

```text
The one stored save holds all three
```

```text
An edit is stored whole or not at all
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_new\_name\_a\_new\_sign\_in\_method\_and\_new\_settings\_are\_stored\_together\_in\_one\_save

```text
The settings were merged later in the same save, after fields, mappings and defaults but still before it is stored; nothing a user can see differs
```

###### Obligations

None.

##### Covers

P2

```text
Save a new name and sign-in method without any list of settings on a connection with an address
```

```text
The answer names the missing field; name, sign-in method and settings are as before and nothing is stored
```

```text
An incomplete save cannot remove the address
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_save\_without\_the\_options\_is\_told\_which\_field\_is\_missing\_and\_changes\_nothing

None.

###### Obligations

None.

##### Covers

P2

```text
The same save, which also names a default this version does not know
```

```text
The answer is about the default; the connection is as before and nothing is stored
```

```text
The admin gets the same first answer as today
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_save\_with\_an\_unsupported\_default\_is\_refused\_for\_the\_default\_before\_its\_missing\_options\_and\_changes\_nothing

None.

###### Obligations

None.

##### Covers

P2

```text
The same save, which also carries an outdated version
```

```text
It is refused as outdated; the connection is as before and nothing is stored
```

```text
The admin learns first that someone else saved the connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

A\_save\_of\_an\_outdated\_copy\_is\_refused\_as\_outdated\_before\_anything\_else\_it\_gets\_wrong\_and\_changes\_nothing

None.

###### Obligations

None.

##### Covers

P4

```text
Create the demo connection
```

```text
Id 1886, the name Demo Data CSV Connector, the CSV tracker, no sign-in, and exactly 18 settings, each with its key, value, secret mark and optional mark, the state journey for the demo included
```

```text
Demo data loads as before and its charts show time spent in each state
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

The\_demo\_connection\_has\_its\_fixed\_id\_its\_name\_and\_every\_setting\_the\_demo\_files\_need

None.

###### Obligations

None.

##### Covers

P4

```text
Create the demo connection and the demo unit that estimates in story points
```

```text
The connection holds the Story Points field under the id the unit reads
```

```text
The demo shows estimates in story points
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

CreateDemoTeam\_GoodThroughputTeam\_EstimatesInStoryPointsFromTheDemoConnection

None.

###### Obligations

None.

##### Covers

P3

```text
Run the ownership rule without the connection-settings line and the two demo-connection lines
```

```text
No writer outside a module writes a connection or its options; six lines are left
```

```text
No visible change; the settings rule has one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfATableByCodeInNoModule\_IsOnTheNotYetInAModuleList\_AndEveryListedWriterStillWrites

None.

###### Obligations


##### Covers

P3

```text
Save an empty list of settings on a connection without an address that holds one plain setting and one secret
```

```text
The save is stored once; the plain setting is gone and only the secret is left, with its stored value
```

```text
Clearing every plain setting works and does not lose the secret
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

An\_empty\_list\_of\_settings\_removes\_every\_plain\_setting\_of\_a\_connection\_without\_an\_address\_and\_keeps\_its\_secret

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
The architecture rules pass, among them a rule that forbids any API type to hold the database context, and a test result shows that this rule names a made-up offender. Observed with architecture-rules.
```

```text
The rule shows what API types hold. It does not show that adding, editing and deleting a note runs through the Promises code, or that an API type cannot reach the stored data by another way.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
A note request that must be refused is refused with the same answer as before, with the checks in the same order, and leaves stored data as it was: for example, deleting a note that does not exist is refused and creates no user profile, and a caller without the right cannot add, edit or delete a note. Observed with backend-tests on the note tests.
```

```text
Only the refusal cases that have a named test are seen. A request that fails two checks at once shows the order only if a test sends exactly that request.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
The note routes are the same as before: each answers at the same address and method, with the same status and the same fields that a client reads. Observed with backend-tests on the note route tests.
```

```text
Only the routes and fields that a test names are compared. A client that depends on a field, a field order or an error text that no test asserts is not seen, and no result compares with the released version directly.
```

yes

None.

None.

#### E4

##### Promises

P2

```text
The stored data keeps the same shape: no table or column is added, removed or changed, so an existing installation needs no migration. Observed with ef-model-unchanged.
```

```text
It sees the shape of the stored data only, not the values that a save writes into it.
```

yes

None.

None.

#### E5

##### Promises

P3

```text
When a connection is saved, the settings that the save sends are merged into the settings the connection has: a changed setting takes the new value, a newly entered secret replaces the old one, and a save that sends no secret or a blank one leaves the stored secret usable and unchanged. Observed with backend-tests on the connection tests.
```

```text
It does not show that the tracker accepts the kept secret, the edit screen, secrets stored by an earlier version, or a combination of tracker type and setting that no test names.
```

yes

None.

None.

#### E6

##### Promises

P4

```text
Loading demo data still creates the demo connection with the same settings as before, and the demo data that uses it loads. Observed with backend-tests on the demo data tests.
```

```text
Only the settings that a test names are compared. A setting that was dropped or added and that no test asserts is not seen, and the demo is not looked at on screen.
```

yes

None.

None.

#### E7

##### Promises

P1

P2

```text
A user can add a note to a Delivery and see it in that Delivery, edit it and see the new content, and delete it so that it is gone; each gets the same answer as before. Observed with backend-tests on the note tests.
```

```text
The tests do not use the screen. They do not show notes written before the change, two users on one note at the same time, or a restart between save and read.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
probe architecture-rules (exit 0): Total tests 3058, Passed 3058, Test Run Successful. Passing tests include NoApiType_HoldsTheDatabaseContext and ATypeThatHoldsTheDatabaseContext_IsNamed_AndOneThatOnlyReadsThroughARepositoryIsNot (the rule names a made-up offender).
```

### E2

met

#### Observations

```text
probe backend-tests DeliveryNote (exit 0): 63 of 63 passed. Refusals: ChangingANoteThatDoesNotExist_IsNotFound_AndCreatesNoProfile (edit, delete); ChangingTheNotesOfAnArchivedDelivery_IsRefusedAsArchived_BeforeAMissingNoteIsMentioned_AndCreatesNoProfile (add, edit, delete); ACallerWhoMayOnlyRead_IsForbidden_BeforeAnArchivedDeliveryOrAMissingNoteIsMentioned_AndGetsNoProfile (add, edit, delete); SomebodyElseMayNotCorrectAnAuthoredNote; SomebodyElseMayNotWithdrawAnAuthoredNote; AddNote_WithoutWriteAccess_IsRefusedAndStoresNothing; blank text answers BadRequest, Conflict when archived, NotFound for a missing note, Forbidden for another's note, and the note stays. Success: AddNote_StoresTheTextAndReturnsIt, GetNotes_ReturnsTheNewestFirst, TheAuthorMayCorrectTheirOwnNote, TheAuthorMayWithdrawTheirOwnNote, CorrectingANoteMarksItEditedWithoutMovingItsCreationDay. Routes: EachNoteAction_AnswersAtTheMethodAndAddressClientsCall GET '', POST '', PUT /{noteId:int}, DELETE /{noteId:int}. No passing test name states the status of a successful call, the wire field names a client reads, or a comparison with the earlier version.
```

### E3

unmet

#### Observations

```text
probe backend-tests DeliveryNote (exit 0): 63 of 63 passed. Refusals: ChangingANoteThatDoesNotExist_IsNotFound_AndCreatesNoProfile (edit, delete); ChangingTheNotesOfAnArchivedDelivery_IsRefusedAsArchived_BeforeAMissingNoteIsMentioned_AndCreatesNoProfile (add, edit, delete); ACallerWhoMayOnlyRead_IsForbidden_BeforeAnArchivedDeliveryOrAMissingNoteIsMentioned_AndGetsNoProfile (add, edit, delete); SomebodyElseMayNotCorrectAnAuthoredNote; SomebodyElseMayNotWithdrawAnAuthoredNote; AddNote_WithoutWriteAccess_IsRefusedAndStoresNothing; blank text answers BadRequest, Conflict when archived, NotFound for a missing note, Forbidden for another's note, and the note stays. Success: AddNote_StoresTheTextAndReturnsIt, GetNotes_ReturnsTheNewestFirst, TheAuthorMayCorrectTheirOwnNote, TheAuthorMayWithdrawTheirOwnNote, CorrectingANoteMarksItEditedWithoutMovingItsCreationDay. Routes: EachNoteAction_AnswersAtTheMethodAndAddressClientsCall GET '', POST '', PUT /{noteId:int}, DELETE /{noteId:int}. No passing test name states the status of a successful call, the wire field names a client reads, or a comparison with the earlier version.
```

```text
probe deliveries-answers-compare 452aa3c87f8e6438d0fb0b9ae80bda469d3eac65 (exit 2) gave no comparison. Exact message: 'WHAT: ProbeTimedOut: deliveries-answers-compare did not exit within 60 seconds / WHY: command deliveries-answers-compare was still running at its timeout of 60 seconds, so it was ended. / HOW: ... If the command is only slow, raise its timeout in .nwave/examine.json (at most 7200 seconds), commit it, then rebuild the examine prompt.'
```

observation_gap

#### Waiver

None.

### E4

met

#### Observations

```text
probe ef-model-unchanged 452aa3c87f8e6438d0fb0b9ae80bda469d3eac65 (exit 0): Sqlite and Postgres each 'No changes have been made to the model since the last migration.'; migration files changed since that commit: none, for both.
```

### E5

met

#### Observations

```text
probe backend-tests Connection (exit 0): 1401 of 1401 passed. Includes A_stored_secret_left_out_of_a_save_keeps_its_value; A_stored_secret_sent_without_a_value_keeps_its_value_even_when_it_is_not_marked_as_a_secret; UpdateWorkTrackingSystemConnection_EmptySecretValue_PreservesExistingSecretAsync; UpdateWorkTrackingSystemConnection_NonEmptySecretValue_UpdatesSecretAsync; A_save_replaces_the_values_of_stored_settings_but_not_whether_they_are_secret_or_optional; A_setting_the_connection_did_not_have_is_added_with_its_secret_and_optional_marks; A_plain_setting_sent_blank_is_stored_blank.
```

### E6

met

#### Observations

```text
probe backend-tests DemoData (exit 0): 109 of 109 passed. Includes The_demo_connection_has_its_fixed_id_its_name_and_every_setting_the_demo_files_need; LoadScenario_AddsDemoDataWorkTrackingConnection; CreateDemoTeam_GoodThroughputTeam_EstimatesInStoryPointsFromTheDemoConnection; LoadScenario_AddsTeamsForScenarios; LoadScenario_AddsProjectsForScenarios; Loading_a_demo_scenario_leaves_only_the_demo_connection_where_two_other_connections_were_stored; DemoScenarioZero_EveryCompletedItem_HasInterpolatedJourney_SoLastDoingStatePaceBandEqualsCycleTimePercentiles.
```

### E7

unmet

#### Observations

```text
probe backend-tests DeliveryNote (exit 0): 63 of 63 passed. Refusals: ChangingANoteThatDoesNotExist_IsNotFound_AndCreatesNoProfile (edit, delete); ChangingTheNotesOfAnArchivedDelivery_IsRefusedAsArchived_BeforeAMissingNoteIsMentioned_AndCreatesNoProfile (add, edit, delete); ACallerWhoMayOnlyRead_IsForbidden_BeforeAnArchivedDeliveryOrAMissingNoteIsMentioned_AndGetsNoProfile (add, edit, delete); SomebodyElseMayNotCorrectAnAuthoredNote; SomebodyElseMayNotWithdrawAnAuthoredNote; AddNote_WithoutWriteAccess_IsRefusedAndStoresNothing; blank text answers BadRequest, Conflict when archived, NotFound for a missing note, Forbidden for another's note, and the note stays. Success: AddNote_StoresTheTextAndReturnsIt, GetNotes_ReturnsTheNewestFirst, TheAuthorMayCorrectTheirOwnNote, TheAuthorMayWithdrawTheirOwnNote, CorrectingANoteMarksItEditedWithoutMovingItsCreationDay. Routes: EachNoteAction_AnswersAtTheMethodAndAddressClientsCall GET '', POST '', PUT /{noteId:int}, DELETE /{noteId:int}. No passing test name states the status of a successful call, the wire field names a client reads, or a comparison with the earlier version.
```

```text
probe deliveries-answers-compare 452aa3c87f8e6438d0fb0b9ae80bda469d3eac65 (exit 2) gave no comparison. Exact message: 'WHAT: ProbeTimedOut: deliveries-answers-compare did not exit within 60 seconds / WHY: command deliveries-answers-compare was still running at its timeout of 60 seconds, so it was ended. / HOW: ... If the command is only slow, raise its timeout in .nwave/examine.json (at most 7200 seconds), commit it, then rebuild the examine prompt.'
```

observation_gap

#### Waiver

None.
