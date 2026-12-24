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

None.
