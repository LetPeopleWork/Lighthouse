# Acceptance brief: story\-6967\-connections\-on\-graphql

## Slices

### S1

##### Covers

P1

```text
A System Admin asks for the list of connections, with one connection of each kind: signed in, sign-in broken, never signed in, an unreadable secret, a key, a file.
```

```text
The six written-out connections in order, with sign-in, options, use and version, the same over both APIs.
```

```text
The admin sees the same connections as before, which sign-in to repair and which secret cannot be read.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_System\_Admin\_sees\_every\_connection\_with\_its\_sign\_in\_its\_options\_and\_who\_uses\_it\_as\_over\_REST

```text
The page shows none of it, or the list reads the database once per connection.
```

###### Obligations


##### Covers

P1

```text
A System Admin asks for one connection by its number.
```

```text
The same written-out connection as in the list.
```

```text
The page of one connection shows what the list shows.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_System\_Admin\_reads\_one\_connection\_by\_its\_number\_as\_the\_list\_shows\_it

```text
The list itself is wrong.
```

###### Obligations


##### Covers

P1

```text
A System Admin asks for the list with 3 and with 30 connections, each used by a unit.
```

```text
Both answers are complete, with who uses each, commands were counted, and both take the same number of database commands.
```

```text
The list stays quick when an organisation has many connections.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

The\_list\_costs\_the\_same\_number\_of\_database\_commands\_for\_30\_connections\_as\_for\_3

```text
Each command is slow, or the fixed number of commands is higher than needed.
```

###### Obligations


##### Covers

P2

```text
A reader of a unit, then an admin of a unit, asks for the list, for a stored and a missing connection, and deletes a stored and a missing one.
```

```text
Each of the five is refused with not-allowed and nothing is deleted.
```

```text
Nobody without the right learns which connections exist or changes one.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

Without\_the\_right\_of\_a\_System\_Admin\_every\_question\_is\_refused\_alike

```text
A right that belongs to a unit is accepted on another field.
```

###### Obligations


##### Covers

P2

```text
A System Admin reads and deletes a connection number that does not exist.
```

```text
Both are answered with not-found and the stored connections stay as they were.
```

```text
The admin learns that the connection is gone and does not take it for a failure.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_System\_Admin\_is\_told\_that\_a\_connection\_does\_not\_exist

```text
The missing connection is also reported as missing to someone without the right.
```

###### Obligations


##### Covers

P3

```text
The list, one connection and a refused delete are asked for connections that hold secrets.
```

```text
No stored secret text is in an answer, in a refusal or in the log; the list is complete.
```

```text
A secret given to Lighthouse never comes back out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

No\_stored\_secret\_is\_in\_an\_answer\_a\_refusal\_or\_the\_log

```text
A secret leaks from an edit or a check of a connection, which later slices bring.
```

###### Obligations


##### Covers

P4

```text
A System Admin deletes a connection that a leaf unit uses, and one that an upper unit uses.
```

```text
The answer carries the reason IN_USE and the sentence for the reader; the connection and the link of the unit stay.
```

```text
No unit loses its connection and the admin learns why.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_connection\_in\_use\_stays\_and\_the\_answer\_says\_why

```text
The dialog hides the sentence.
```

###### Obligations


##### Covers

P4

```text
A System Admin deletes a connection that no unit uses.
```

```text
The answer carries no refusal, this connection is gone and the used one stays.
```

```text
The admin can clear away what nobody uses.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_connection\_no\_unit\_uses\_is\_deleted\_and\_the\_others\_stay

```text
The page keeps showing the deleted connection.
```

###### Obligations


##### Covers

P2

```text
The schema is built with a field that asks for a right on a unit without saying which, once per such right.
```

```text
The schema is refused and the message names the field.
```

```text
A field that could never check its right does not reach a release.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ARightThatNeedsAUnitStopsTheSchemaTest\.cs

A\_field\_that\_asks\_for\_a\_right\_on\_a\_unit\_without\_naming\_one\_stops\_the\_schema\_and\_is\_named

```text
The check refuses every right, also those that belong to no unit.
```

###### Obligations

None.

##### Covers

P2

```text
The schema is built with one field for each right that belongs to no unit.
```

```text
The schema is built.
```

```text
Settings can ask for the right of a System Admin.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ARightThatNeedsAUnitStopsTheSchemaTest\.cs

Fields\_that\_ask\_for\_a\_right\_on\_no\_unit\_are\_built

```text
The right is accepted at the build and then not checked.
```

###### Obligations

None.

##### Covers

P4

```text
The admin confirms the delete of a connection that is in use; the server takes a moment to answer.
```

```text
Delete cannot be pressed again until the answer, then the dialog stays open with the sentence of the server and the connection is still listed.
```

```text
The admin reads why the connection stays and does not take the refusal for a success.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

Deleting a connection in Settings\, up to the server \> keeps Delete busy until the server answers\, then shows its sentence and keeps the connection

```text
The server refuses without checking who uses the connection.
```

###### Obligations


##### Covers

P4

```text
The admin confirms the delete of an unused connection.
```

```text
The dialog closes, the list is read again and no longer shows the connection.
```

```text
The admin sees that the connection is gone.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

Deleting a connection in Settings\, up to the server \> closes the dialog and reads the list again when the server deleted the connection

```text
The server answers a success without deleting.
```

###### Obligations


##### Covers

P1

```text
The list cannot be loaded; the admin presses Retry and the server answers.
```

```text
First the message that the connections could not be loaded, with Retry; then the connections.
```

```text
A short failure is repaired without loading the whole page again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

The connections in Settings could not be loaded \> says so and reads them again on Retry

```text
A refusal is shown as a failure.
```

###### Obligations

None.

##### Covers

P1

```text
The server answers one connection for each of the five trackers, one with a broken sign-in and one that needs consent.
```

```text
Each has its name, its tracker as the pages know it, its sign-in method and what needs attention, in the order of the server.
```

```text
The page shows the right tracker and the right warning for each connection.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts

The list of connections \> names each tracker as the pages know it and says which sign\-in needs attention\, in the server\'s order

```text
The banner does not show the warning.
```

###### Obligations


##### Covers

P2

```text
The server refuses the list with not-allowed.
```

```text
The list says refused, not failed.
```

```text
Someone without the right is not told to try again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts

The list of connections \> tells a refusal from a failure\, because only a failure is worth a Retry

```text
The server gives the list to someone without the right.
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin sees every connection with the same name, tracker, options and additional settings as the REST answer shows, and with the units that use it, its sign-in state and any unreadable secret, in the app and over GraphQL.
```

```text
Demo and made-up connections hold few combinations; a signed-in state and a real tracker's data are not reachable, and a comparison with the old version shows only through the REST answers.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
A person without the right asks over GraphQL to read or change a connection and gets 'not allowed', with the same answer for a number that exists and one that does not, and nothing changes.
```

```text
Needs a signed-in person without the right; only the operations that are tried are covered, and differences in response time are not seen.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
A System Admin who asks for a connection number that does not exist gets 'not found' for reads and for changes.
```

```text
Only the operations that are tried are covered.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
After a connection is saved with a made-up secret, no answer about it, over GraphQL or REST, in success or in refusal, and no page in the app, contains that secret; each says only that a secret is stored.
```

```text
Only the answers that are captured are searched; logs, stored data and operations that are not tried are not seen.
```

yes

None.

None.

#### E5

##### Promises

P3

```text
A stored secret that can no longer be read is shown as 'cannot be read', in the app and over GraphQL, without any part of the secret or of its stored form.
```

```text
Needs a fixture instance whose stored secrets cannot be read; other causes of an unreadable secret are not seen.
```

yes

None.

None.

#### E6

##### Promises

P4

```text
Deleting a connection that a unit uses is refused, the dialog says why in words the user can act on, and the connection and the unit's use of it are still there after a reload.
```

```text
One unit and one tracker are tried; a unit that starts to use the connection while the dialog is open is not seen. A connection that no unit uses must still delete.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
For every tracker the app offers, a System Admin can create a connection, check it and edit it; the saved values are there after a reload and a CSV connection passes its check.
```

```text
No real tracker is reached, so a successful check of a real tracker and every authentication method against it are not seen.
```

yes

None.

None.

#### E8

##### Promises

P5

```text
A check that fails, for example against a refused address, shows the tracker's own reason on the form and over GraphQL, not a general error, and does not save the connection.
```

```text
Only failures that can be produced without a real tracker are seen; refusal texts that a real tracker sends for bad credentials are not.
```

yes

None.

None.

#### E9

##### Promises

P6

```text
Changing the address of a saved connection makes the app ask for the secrets again, the old secret is not reused for the new address, and a signed-in connection is no longer signed in.
```

```text
The sign-out needs a signed-in connection, which cannot be made without a real tracker.
```

yes

None.

None.

#### E10

##### Promises

P7

```text
When two people edit the same connection, its additional fields or its write-back mappings, the second save made on the outdated copy is refused with a reason, and the first person's changes are all still there.
```

```text
Saves are tried one after the other; two saves that arrive at exactly the same moment are not seen. Additional fields and mappings need Premium.
```

yes

None.

None.

#### E11

##### Promises

P8

```text
Without Premium, what additional fields and write-back mappings do is limited as before; with Premium, removing a field that is in use is refused and the field stays.
```

```text
Only the licence states and the uses of a field that are set up are seen.
```

yes

None.

None.

#### E12

##### Promises

P8

```text
Saving an additional field that the tracker does not know is refused or reported with the name of that field.
```

```text
Without a real tracker this is seen only where a tracker stand-in or a CSV connection can say a field is unknown.
```

yes

None.

None.

#### E13

##### Promises

P9

```text
The board picker offers the same boards as the REST answer and a chosen board fills in the same settings; when the tracker refuses, the picker shows that reason.
```

```text
No real tracker is reached: a filled board list and its settings can be seen only where a connection or a stand-in supplies boards; otherwise only the refusal is seen.
```

yes

None.

None.

#### E14

##### Promises

P10

```text
The admin of a unit can choose a connection in the unit's settings and sees it by name and tracker, and gets no options, sign-in state or usage for it, in the app or over GraphQL.
```

```text
Needs a signed-in unit admin who is not a System Admin; only the fields that are asked for are tried.
```

yes

None.

None.

#### E15

##### Promises

P11

```text
Starting a sign-in leads to the tracker's sign-in address with a return to the plain HTTP callback, signing out leaves the connection signed out, and the health of each connection shows and can be checked as before.
```

```text
No tracker completes a sign-in, so the callback after consent, a real signed-in state and token renewal are not seen.
```

yes

None.

None.

#### E16

##### Promises

P12

```text
When the data of either connection form cannot be loaded, the form says so and offers Retry, which loads the form once the data is available again; an unknown connection number is named as not found, not shown as an empty form.
```

```text
Only the load failures that can be produced in the browser are seen; a partial failure of one of several reads may not be tried.
```

yes

None.

None.

#### E17

##### Promises

P13

```text
A connection check, a board list and a health test against an address that answers slowly, inside the connection's own time limit, finish with the tracker's result and are not cut off earlier by the app.
```

```text
Only one slow stand-in and one time limit are tried; proxies in front of a real installation are not seen.
```

yes

None.

None.

#### E18

##### Promises

P14

```text
The REST addresses for connections, their fields, mappings, boards, sign-in and health answer with the same shape, status and refusals as before and are marked deprecated in the published API description; a CSV connection can still be created through them.
```

```text
No capture of the old version exists to compare byte by byte, and only the addresses that are called are seen.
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
