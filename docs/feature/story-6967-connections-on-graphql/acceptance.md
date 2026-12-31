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


### S2

##### Covers

P5

```text
A signed-in person without any admin right asks for the list of trackers.
```

```text
Five trackers with their written-out ways to sign in, the fields of each way and the highest level, the same as over the former API.
```

```text
The connection forms offer the same choices as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

Someone\_who\_is\_no\_admin\_reads\_for\_every\_tracker\_how\_to\_sign\_in\_and\_what\_to\_enter

```text
A tracker, a way to sign in, a field or its marks for secret, optional and address are missing or differ.
```

###### Obligations

None.

##### Covers

P5

```text
A System Admin creates one connection of each of the five trackers.
```

```text
It is stored under its name with the entered values, the secret sealed and the default field of the tracker, and the answer is what a read gives afterwards, its version included.
```

```text
The new connection is there and can be edited at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_created\_connection\_is\_stored\_with\_its\_secret\_sealed\_and\_answered\_as\_it\_is\_read\_afterwards

```text
Something entered is lost, the secret is stored in the open, or the answer names another version than the stored one.
```

###### Obligations


##### Covers

P5

```text
A System Admin checks a connection that is not stored yet, one for each of the five trackers, and the tracker accepts it.
```

```text
The check says it is valid, the tracker that was chosen was asked once with the entered values, and nothing is stored.
```

```text
The admin knows that the details work before saving them, whatever the tracker.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_check\_that\_succeeds\_says\_so\_after\_asking\_the\_tracker\_with\_what\_was\_entered\_and\_stores\_nothing

```text
Another tracker than the chosen one is asked, the values differ, or the check leaves a stored connection behind.
```

###### Obligations

None.

##### Covers

P5

```text
A System Admin checks a connection and the tracker refuses it.
```

```text
The code, the sentence, the technical details and the field of the tracker arrive unchanged, and nothing is stored.
```

```text
The admin reads what the tracker says is wrong and at which field.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_check\_the\_tracker\_refuses\_answers\_the\_trackers\_own\_code\_words\_details\_and\_field

```text
A general sentence replaces the reason of the tracker.
```

###### Obligations

None.

##### Covers

P5

```text
A System Admin checks a stored connection at its address, once with the secret left empty and once with a new secret typed.
```

```text
The tracker is asked with the stored secret when none is typed and with the typed one otherwise, and what is stored stays as it was.
```

```text
The admin need not type a secret again, and can try a new one before saving it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_check\_of\_a\_stored\_connection\_at\_its\_address\_uses\_the\_typed\_secret\_or\_else\_the\_stored\_one

```text
The tracker is asked without a secret, a typed secret is ignored, or the check changes what is stored.
```

###### Obligations

None.

##### Covers

P5

P6

```text
A System Admin checks a stored connection at another address without a new secret, once with a token and once with a stored sign-in.
```

```text
The check asks for the secret or for a new sign-in, no tracker is asked, and the stored connection, its version and its sign-in stay as they were.
```

```text
A stored secret never reaches an address it was not entered for, and a check signs nobody out.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_check\_of\_a\_stored\_connection\_at\_another\_address\_asks\_for\_the\_secret\_or\_the\_sign\_in\_and\_not\_the\_tracker

```text
The stored secret is sent to the new address, or the check changes the connection or drops its sign-in.
```

###### Obligations


##### Covers

P5

```text
A System Admin checks a stored connection whose tracker no longer knows one of its additional fields.
```

```text
The check fails and names the field, although the form did not send the fields.
```

```text
The admin learns about the lost field while checking, as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_check\_of\_a\_stored\_connection\_names\_a\_stored\_field\_the\_tracker\_no\_longer\_knows

```text
The check looks only at what was sent and says all is well.
```

###### Obligations

None.

##### Covers

P5

P7

```text
A System Admin changes the name and the user name of a connection and names its stored version.
```

```text
The changes are stored, the secret, the additional fields and the write-back mappings stay, and the answer names a new version that is the stored one.
```

```text
An edit changes only what the admin changed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_stores\_what\_was\_sent\_and\_keeps\_the\_secret\_the\_fields\_and\_the\_mappings\_nobody\_sent

```text
A secret, a field or a mapping nobody sent is lost, or the version stays the same.
```

###### Obligations


##### Covers

P6

```text
A System Admin moves a connection to another address and types the secret again.
```

```text
The new address and the new secret are stored.
```

```text
A connection can move to another address.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_to\_another\_address\_with\_the\_secret\_typed\_again\_stores\_both

```text
The move is refused or keeps the former secret.
```

###### Obligations

None.

##### Covers

P6

```text
A System Admin moves a connection to another address and leaves the secret empty.
```

```text
The save is refused because the secret is needed, with the sentence the former API answers, and nothing stored changes.
```

```text
The form asks for the secret again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_to\_another\_address\_without\_its\_secret\_is\_refused\_and\_changes\_nothing

```text
The address is stored with the former secret, or the refusal has no reason the form can use.
```

###### Obligations

None.

##### Covers

P6

```text
A System Admin moves a connection that signs in at the tracker to another address.
```

```text
The new address is stored and the stored sign-in is gone.
```

```text
The admin signs in again at the new address.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_to\_another\_address\_of\_a\_connection\_that\_signs\_in\_is\_stored\_and\_signs\_it\_out

```text
The sign-in for the former address is used at the new one.
```

###### Obligations

None.

##### Covers

P7

```text
Another admin saves the same connection, once before the edit arrives and once while it is being stored.
```

```text
The edit is refused as changed meanwhile, and the change of the other admin is what is stored.
```

```text
Nobody overwrites a change they have not seen.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_after\_someone\_else\_saved\_is\_refused\_and\_leaves\_their\_change

```text
The later edit overwrites the earlier one, or fails with a general error.
```

###### Obligations


##### Covers

P7

```text
An edit is sent without its version, and one without its options.
```

```text
The request is refused and names what is missing, and nothing stored changes.
```

```text
An incomplete request can neither overwrite another change nor empty the options.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_that\_leaves\_out\_its\_version\_or\_its\_options\_is\_no\_valid\_request

```text
A save without a version is stored.
```

###### Obligations


##### Covers

P5

```text
Someone who only administers one unit checks, creates and edits, for a stored connection and for a missing one.
```

```text
Each is refused as not allowed in the same way, no tracker is asked and nothing stored changes.
```

```text
Only a System Admin sets up connections, and nobody else finds out which exist.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

Someone\_who\_only\_administers\_a\_unit\_is\_refused\_alike\_for\_a\_stored\_and\_a\_missing\_connection\_and\_nothing\_happens

```text
A missing connection is answered differently, a tracker is asked, or something is stored.
```

###### Obligations


##### Covers

P5

```text
A System Admin checks and edits a connection that does not exist.
```

```text
The answer is not found, no tracker is asked and nothing is stored.
```

```text
The admin learns that the connection is gone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_connection\_that\_does\_not\_exist\_is\_named\_as\_not\_found\_and\_nothing\_happens

```text
A general error appears, or a new connection is stored.
```

###### Obligations


##### Covers

P5

```text
A made-up secret travels through a refused check, a check the tracker breaks off, a request that is not well formed, a creation and a refused edit, with every level of the log kept.
```

```text
Neither the typed nor the stored secret is in the answer, in an error or in the log.
```

```text
A secret stays where it was entered.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_secret\_is\_in\_no\_answer\_no\_error\_and\_no\_line\_of\_the\_log

```text
An error text or a log line of any level repeats what was sent.
```

###### Obligations


##### Covers

P13

```text
A slow read, a slow change, and a slow read sent along with a check that is not the one asked, seen after twenty-nine and after thirty-one seconds of the clock.
```

```text
They go on for twenty-nine seconds and are then ended with the timeout error.
```

```text
A request that hangs does not stay open.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_that\_asks\_no\_tracker\_is\_ended\_after\_thirty\_seconds

```text
The limit is gone for every request, is shorter than before, or can be avoided by sending a check along that is not asked.
```

###### Obligations


##### Covers

P13

```text
A tracker answers a check after ten minutes: asked alone, through a fragment, and together with a slow change that asks no tracker.
```

```text
The answer of the tracker arrives each time.
```

```text
A slow tracker may take as long as its connection allows, as before.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_that\_asks\_a\_tracker\_waits\_for\_its\_answer

```text
The check is cut off after thirty seconds, or only when asked through a fragment or beside another field.
```

###### Obligations


##### Covers

P13

```text
The caller leaves while the tracker is silent, and while a slow read that asks no tracker is running.
```

```text
Both requests end.
```

```text
Nothing goes on for someone who left.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_ends\_when\_the\_caller\_leaves\_whether\_or\_not\_it\_asks\_a\_tracker

```text
A check without a limit stays open for as long as the tracker is silent.
```

###### Obligations


##### Covers

P13

```text
Every field of the schema is followed to the calls that wait for a tracker, with a planted field that waits and does not say so.
```

```text
Checking a connection is found, and the planted field is the only one without the mark.
```

```text
A field added later cannot be cut off at the usual limit unnoticed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryTrackerQuestionIsMarkedTest\.cs

EveryFieldThatWaitsForATrackerSaysSo

```text
A field that waits for a tracker carries no mark.
```

###### Obligations


##### Covers

P12

```text
The form for a new connection opens while the trackers cannot be read, and later Retry is pressed when they can.
```

```text
The form says that it could not be loaded and shows no first step, and Retry brings the trackers.
```

```text
The admin knows it is a failure and can try again.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.couldNotLoad\.test\.tsx

says that the form could not be loaded instead of offering no tracker at all\, and Retry reads the trackers again

```text
The form shows a first step without any tracker.
```

###### Obligations

None.

##### Covers

P12

```text
A connection opens for editing while only the trackers cannot be read, and later Retry is pressed.
```

```text
The page says that the form could not be loaded and shows no form, and Retry brings the form with the connection.
```

```text
The admin never sees an empty form for a stored connection.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

says that the form could not be loaded when only the trackers fail\, and Retry brings the form

```text
An empty form appears.
```

###### Obligations

None.

##### Covers

P12

```text
Neither the trackers nor the connection can be read, then only the connection, then both.
```

```text
One message at a time, no form until both are there, and each press of its button reads again.
```

```text
The admin reads one message and can get out of it.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

says it once when both fail\, and shows no empty form while only the connection is back

```text
Two messages, an empty form, or a button that reads only one of the two.
```

###### Obligations

None.

##### Covers

P12

```text
A connection that was deleted meanwhile opens for editing.
```

```text
The page says that the connection no longer exists, shows no form and leads back to the connections.
```

```text
The admin does not create a second connection by mistake.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

says that a connection no longer exists and offers the way back instead of the form for a new one

```text
The form for a new connection appears.
```

###### Obligations

None.

##### Covers

P7

P5

```text
An admin signs in for a new connection, goes back, signs in again and presses Create.
```

```text
The first save creates, the second names the version the first answered, the third the version the second answered, and the connection is counted as connected once.
```

```text
Signing in a second time does not end in a refusal.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.draftVersion\.test\.tsx

saves a new connection again from the version it was given last\, and counts it as connected once

```text
The second or third save is refused as changed meanwhile, or the event is sent more than once.
```

###### Obligations


##### Covers

P5

```text
An admin saves a stored connection in its form and the tracker refuses the check.
```

```text
The form shows the sentence and the details of the tracker, stays open, and no save is asked for.
```

```text
The admin reads what the tracker says is wrong.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

shows the tracker\'s own words and details and saves nothing when the check is refused

```text
A general sentence is shown, or the connection is saved although the check failed.
```

###### Obligations

None.

##### Covers

P6

P7

```text
An admin saves a stored connection and the save is refused, once because the secret is needed and once because someone else saved.
```

```text
The form stays open and shows the sentence about the secret, or that the connection was changed by someone else.
```

```text
The admin knows what to do next and loses nothing that was entered.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

stays open and says why when the save is refused with \%s

```text
The form closes as if it had saved, shows nothing, or shows the same sentence for both.
```

###### Obligations


### S3

##### Covers

P8

```text
Ask the fields and mappings of the connections, in the list and for one connection
```

```text
The stored values with the level as 1 or 2, the same as over REST, and empty lists for a connection with none
```

```text
The tab shows the same fields and mappings as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.The\_fields\_and\_mappings\_are\_the\_stored\_ones\_in\_the\_list\_in\_one\_connection\_and\_over\_REST

None.

###### Obligations


##### Covers

P8

```text
Read the list with fields and mappings for 3 and for 30 connections
```

```text
The same number of database commands, above zero
```

```text
The list does not slow down per connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.The\_list\_reads\_the\_fields\_and\_mappings\_of\_30\_connections\_with\_as\_many\_database\_commands\_as\_of\_3

None.

###### Obligations

None.

##### Covers

P8

```text
A reader or an admin of a unit saves fields or mappings of a stored and of a missing connection
```

```text
Not allowed for both, nothing stored, no tracker asked, no refresh
```

```text
Nobody without the right changes anything or learns which connections exist
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.A\_caller\_without\_the\_right\_of\_a\_System\_Admin\_is\_refused\_alike\_for\_a\_stored\_and\_a\_missing\_connection

None.

###### Obligations


##### Covers

P8

```text
A System Admin saves to a connection that does not exist
```

```text
Not found, nothing stored, no tracker asked
```

```text
The admin learns that the connection is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.A\_save\_on\_a\_connection\_that\_does\_not\_exist\_is\_answered\_as\_not\_found

None.

###### Obligations


##### Covers

P7

P8

```text
Save a list with a renamed field, a new one without id and one left out, then save again with the answered version
```

```text
Stored and answered as sent, a new version that the next save is accepted with, and no secret in the answer or the log
```

```text
The admin edits fields and can save again
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.Saved\_fields\_are\_answered\_with\_a\_new\_version\_that\_the\_next\_save\_is\_accepted\_with\_and\_no\_secret\_leaves

None.

###### Obligations



##### Covers

P8

```text
Add a field with updating the units now switched on and switched off
```

```text
The leaf unit and the upper unit of the connection are refreshed exactly when asked
```

```text
The admin decides whether units update now
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.The\_units\_of\_the\_connection\_are\_refreshed\_after\_a\_saved\_field\_exactly\_when\_the\_save\_says\_so

None.

###### Obligations

None.

##### Covers

P7

P8

```text
Save level 1, then level 2 with the answered version
```

```text
Each save changes only its level, a new mapping needs no id, no unit is refreshed
```

```text
Each level saves its own mappings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.Saving\_each\_level\_in\_turn\_changes\_only\_its\_own\_mappings\_and\_answers\_a\_version\_that\_the\_next\_save\_takes

None.

###### Obligations


##### Covers

P8

```text
Save mappings for level 0 and level 3
```

```text
An invalid request, nothing stored
```

```text
A mapping is never stored on another level than the one named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.A\_level\_that\_takes\_no\_write\_back\_is\_an\_invalid\_request\_and\_nothing\_is\_stored

None.

###### Obligations

None.

##### Covers

P8

```text
Save beyond the plan, remove a field in use, add a field the tracker does not know, map beyond the plan, map onto a field of the tracker
```

```text
The reason, today's sentence for the last three kinds, no stored list in the answer, nothing stored
```

```text
The admin learns why nothing was saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.A\_refused\_save\_says\_why\_and\_stores\_nothing

None.

###### Obligations

None.

##### Covers

P7

```text
Save fields or mappings after or during another person's save
```

```text
Refused as changed meanwhile, the other change stays, nothing stored
```

```text
Nothing of the other person is lost
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.A\_save\_on\_a\_connection\_changed\_meanwhile\_is\_refused\_and\_the\_other\_persons\_change\_stays

None.

###### Obligations


##### Covers

P8

```text
The app reads and saves fields through the module of connections
```

```text
A new field is sent without id, startUpdates and version are sent, the answer comes back with its version
```

```text
The fields page works as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

saves the fields\, a new one without an id\, updating the units now\, and answers what is stored

None.

###### Obligations

None.

##### Covers

P8

```text
The app reads and saves mappings through the module of connections
```

```text
The level is sent as 1 or 2 and every value keeps its meaning in both directions
```

```text
Each level shows and saves what it did before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

saves the mappings of the level above under its number\, a new one without an id

None.

###### Obligations

None.

##### Covers

P7

P8

```text
The server refuses a save of fields or mappings
```

```text
The page gets the plan words for Premium, the server sentence for a field in use or not accepted, and reads again only when outdated
```

```text
The refusal says the right thing
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

fails \%s refused with \%s\, so the page says the right thing and reads again only when outdated

None.

###### Obligations

None.

##### Covers

P8

```text
The app reads the list of connections for the mapping tab
```

```text
Fields, mappings and how many units use each connection
```

```text
The tab shows the same, and still asks whether to update units
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

lists each connection with what the mapping tab shows of it

None.

###### Obligations

None.

### S4

##### Covers

P9

```text
Ask the boards and one board of a connection, for each of the four trackers that have boards
```

```text
The boards and settings the tracker gives, equal to REST and to written-out values
```

```text
The picker offers the same boards and fills in the same settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

The\_boards\_and\_the\_settings\_of\_one\_board\_are\_the\_ones\_REST\_gives

None.

###### Obligations


##### Covers

P9

```text
Ask both board questions of a connection whose tracker has no boards
```

```text
NO_BOARDS with a sentence, and no connector is asked
```

```text
The admin is told that there are no boards to offer
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

A\_tracker\_without\_boards\_answers\_NO\_BOARDS\_to\_both\_questions\_and\_is\_never\_asked

None.

###### Obligations

None.

##### Covers

P9

```text
The tracker refuses both board questions
```

```text
The code, sentence, details and field of the tracker; the stored secret in no answer, error or log line
```

```text
The admin reads why the tracker refused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

A\_refusal\_of\_the\_tracker\_keeps\_its\_own\_reason\_and\_no\_secret\_leaves\_with\_it

None.

###### Obligations


##### Covers

P9

```text
The tracker answers a board question after ten minutes on the clock
```

```text
The answer arrives
```

```text
A slow tracker still fills the picker
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

A\_board\_question\_waits\_for\_its\_tracker

None.

###### Obligations


##### Covers

P10

```text
A System Admin and a unit admin ask the choices; a System Admin asks the list
```

```text
Name, tracker, highest level, fields, defaults and supported defaults in leaf and upper units
```

```text
The unit forms show the same choices as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

The\_connections\_come\_with\_their\_fields\_and\_defaults

None.

###### Obligations


##### Covers

P10

```text
A reader asks the choices
```

```text
not-allowed
```

```text
A reader gets no connections
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

Someone\_who\_only\_reads\_a\_unit\_is\_refused\_the\_connections\_to\_choose\_from

None.

###### Obligations


##### Covers

P10

```text
Read the schema type of a choice
```

```text
No options, sign-in or use to ask for
```

```text
The admin of a unit cannot see how a connection signs in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

A\_connection\_to\_choose\_from\_has\_no\_options\_no\_sign\_in\_and\_no\_use\_to\_ask\_for

None.

###### Obligations

None.

##### Covers

P10

```text
Ask the choices for 3 and for 30 connections
```

```text
The same number of database commands, above zero
```

```text
Unit settings stay fast with many connections
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

The\_choices\_cost\_the\_same\_number\_of\_database\_commands\_for\_30\_connections\_as\_for\_3

None.

###### Obligations

None.

##### Covers

P9

```text
The browser asks the boards of one connection
```

```text
One question for that connection; the boards as read
```

```text
The picker lists the boards
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

asks one connection for its boards and hands them on

None.

###### Obligations

None.

##### Covers

P9

```text
The browser asks one board
```

```text
The five settings as read
```

```text
The unit is filled in from the board
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

asks one connection for the settings of one board and hands them on

None.

###### Obligations

None.

##### Covers

P9

```text
The server refuses a board question for the tracker or for no boards
```

```text
The sentence of the server is handed on as a failure
```

```text
The picker shows why
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

hands on the sentence of the server when \%s

None.

###### Obligations

None.

##### Covers

P10

```text
The browser reads the choices
```

```text
Every value the unit settings read, under the names they read it by
```

```text
The settings of a unit show the same choices as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

reads the connections to choose from as the unit settings show them

None.

###### Obligations

None.

##### Covers

P10

```text
The browser reads the list of connections
```

```text
Fields, defaults, highest level, query name and sign-in of each connection
```

```text
A new unit and the overview work as before
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

reads the list of connections with what a new unit and the overview need of it

None.

###### Obligations

None.

##### Covers

P9

```text
The first read of the boards fails, then Retry is pressed
```

```text
The sentence and Retry; Retry asks again and offers the boards
```

```text
A failed read can be repeated and never looks like no boards
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.couldNotLoad\.test\.tsx

offers Retry after the boards could not be read\, and Retry reads them again

None.

###### Obligations

None.

##### Covers

P9

```text
A reader and a unit admin ask for boards of a stored and a missing connection; a System Admin asks a missing one
```

```text
not-allowed alike, then not-found; no tracker is asked
```

```text
Nobody without the right learns about connections or boards
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

Without\_the\_right\_of\_a\_System\_Admin\_the\_boards\_are\_refused\_and\_with\_it\_a\_missing\_connection\_is\_not\_found

None.

###### Obligations




##### Covers

P10

```text
The admin of a unit opens its settings, on a leaf unit and on a unit above; the list of a System Admin and the old summary address refuse
```

```text
The form is given the connection to choose from
```

```text
The admin of a unit can choose a connection
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Units\/unitSettingsConnections\.test\.tsx

offers the admin of \%s the connections to choose from

None.

###### Obligations

None.

### S5

##### Covers

P11

```text
A System Admin starts a sign-in at a tracker
```

```text
The same address to open as over REST. The browser flow is carried by the existing specs Lighthouse.EndToEndTests/tests/specs/oauth/OAuthConnection.spec.ts and Lighthouse.EndToEndTests/tests/specs/settings/*
```

```text
The popup opens the provider
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

Starting\_a\_sign\_in\_answers\_the\_address\_at\_the\_provider\_that\_REST\_answers

None.

###### Obligations

None.

##### Covers

P11

```text
A System Admin ends a sign-in
```

```text
The stored grant is ended and emptied
```

```text
The connection is signed out
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

Ending\_a\_sign\_in\_forgets\_the\_stored\_grant

None.

###### Obligations

None.

##### Covers

P11

```text
Start and end a sign-in without Premium
```

```text
Refused because Premium is needed; nothing starts and the grant stays
```

```text
No sign-in without Premium
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

Signing\_in\_and\_out\_needs\_Premium

None.

###### Obligations

None.

##### Covers

P11

```text
Start and end on a connection whose method has no provider
```

```text
Start fails with no address; end succeeds
```

```text
No popup opens; signing out is harmless
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

A\_connection\_that\_signs\_in\_with\_no\_provider\_gets\_no\_address\_and\_has\_nothing\_to\_end

None.

###### Obligations

None.

##### Covers

P11

```text
Read the health of signed-in, broken, never signed-in and observed connections
```

```text
State, sentence and time equal to REST; unobserved is unknown, never healthy
```

```text
The popover shows each connection as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

The\_health\_of\_every\_connection\_is\_what\_REST\_answers\_and\_nothing\_unobserved\_is\_healthy

None.

###### Obligations

None.

##### Covers

P11

```text
Test one connection
```

```text
The new verdict, asked once, stored for that connection only
```

```text
The row and the list agree
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

Testing\_a\_connection\_answers\_the\_new\_verdict\_and\_the\_list\_tells\_it\_afterwards

None.

###### Obligations

None.

##### Covers

P11

```text
A tracker answers a connection test after minutes
```

```text
The verdict still arrives
```

```text
A slow tracker is not cut off
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

A\_test\_of\_a\_connection\_waits\_for\_its\_tracker\_longer\_than\_thirty\_seconds

None.

###### Obligations

None.

##### Covers

P11

```text
Read health with 3 and 30 connections
```

```text
The same number of database commands
```

```text
The list stays quick
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

The\_health\_list\_runs\_as\_many\_database\_commands\_for\_thirty\_connections\_as\_for\_three

None.

###### Obligations

None.

##### Covers

P11

```text
A reader or unit admin asks each of the four entries for a stored and a missing connection
```

```text
Refused as not allowed; nothing started, changed or asked
```

```text
Only a System Admin gets in
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

Only\_a\_System\_Admin\_gets\_in\_whether\_or\_not\_the\_connection\_exists

None.

###### Obligations

None.

##### Covers

P11

```text
A System Admin names a connection that does not exist
```

```text
Not found
```

```text
The app tells missing from failed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

A\_connection\_that\_does\_not\_exist\_is\_not\_found

None.

###### Obligations

None.

##### Covers

P11

```text
Each of the four entries with stored secrets
```

```text
No stored secret in an answer or a log line
```

```text
Secrets stay on the server
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

No\_stored\_secret\_is\_in\_an\_answer\_or\_in\_the\_log

None.

###### Obligations

None.

##### Covers

P14

```text
Read the API description
```

```text
The sixteen replaced addresses are deprecated, the callback is not
```

```text
Clients learn to move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/ConnectionRoutesAreDeprecatedTest\.cs

Every\_replaced\_address\_is\_marked\_deprecated\_and\_the\_callback\_is\_not

None.

###### Obligations

None.

##### Covers

P14

```text
Look at the two health actions, which the description does not list
```

```text
Both carry the deprecation mark
```

```text
The mark is in the code
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/ConnectionRoutesAreDeprecatedTest\.cs

Both\_health\_addresses\_carry\_the\_mark

None.

###### Obligations

None.

##### Covers

P11

```text
The app reads health with each of the four states
```

```text
The words and shape the popover shows today
```

```text
Popover unchanged
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

hands the popover each connection\'s health in the words it already shows

None.

###### Obligations

None.

##### Covers

P11

```text
The app tests one connection
```

```text
One change for that connection, the verdict handed on
```

```text
The row updates
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

tests one connection and hands on the verdict

None.

###### Obligations

None.

##### Covers

P11

```text
The health read fails
```

```text
The read fails instead of answering an empty list. The crafter also writes a row in Lighthouse.Frontend/src/components/App/Header/TaskManagerIcon.test.tsx: when the health read fails, the popover stays silent and keeps what it showed
```

```text
The popover can keep what it showed
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

fails the read of the health when the server cannot answer it

None.

###### Obligations

None.

##### Covers

P11

```text
The app starts a sign-in
```

```text
The address to open
```

```text
The popup opens
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

starts the sign\-in of one connection and hands on the address to open

None.

###### Obligations

None.

##### Covers

P11

```text
The app ends a sign-in
```

```text
One change for that connection
```

```text
Signed out
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

ends the sign\-in of one connection

None.

###### Obligations

None.

##### Covers

P11

```text
Premium is refused to the app
```

```text
A failure, never an address or a success
```

```text
The app shows its failure text
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

fails to \%s a sign\-in that needs Premium

None.

###### Obligations

None.

##### Covers

P11

```text
Read fields and mappings of both levels
```

```text
The stored ones, as over REST
```

```text
The tabs show the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

The\_fields\_and\_mappings\_are\_the\_stored\_ones\_in\_the\_list\_in\_one\_connection\_and\_over\_REST

None.

###### Obligations


##### Covers

P11

```text
Read the list and try a refused change with stored secrets
```

```text
No stored secret in any answer or log
```

```text
Secrets stay on the server
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

No\_stored\_secret\_is\_in\_an\_answer\_a\_refusal\_or\_the\_log

None.

###### Obligations


##### Covers

P11

```text
Delete a connection no unit uses
```

```text
It is removed, the others stay
```

```text
The unused one is gone
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_connection\_no\_unit\_uses\_is\_deleted\_and\_the\_others\_stay

None.

###### Obligations


##### Covers

P11

```text
Edit after someone else saved
```

```text
Refused; their change stays
```

```text
Nothing is overwritten
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

An\_edit\_after\_someone\_else\_saved\_is\_refused\_and\_leaves\_their\_change

None.

###### Obligations


##### Covers

P11

```text
A slow field that asks no tracker
```

```text
Ended after thirty seconds
```

```text
A stuck request ends
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_that\_asks\_no\_tracker\_is\_ended\_after\_thirty\_seconds

None.

###### Obligations


##### Covers

P11

```text
The caller leaves
```

```text
The request ends
```

```text
No work for nobody
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_ends\_when\_the\_caller\_leaves\_whether\_or\_not\_it\_asks\_a\_tracker

None.

###### Obligations


##### Covers

P11

```text
Build the schema
```

```text
Every field declares its access
```

```text
No open entry
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

AnActionWithoutADeclarationIsReported

None.

###### Obligations


##### Covers

P11

```text
Compare the compiled code with the Access list
```

```text
Only listed classes reach Access
```

```text
Access stays one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P11

```text
Compare the compiled code with the Tracker integration rows
```

```text
Only listed edges. The crafter writes the architecture rows for Tracker integration to Licensing Contracts and sees each one fail on a planted violation
```

```text
Module stays apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

AListedTrackerIntegrationRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P11

```text
Compare the compiled code with the Organisation set-up rows
```

```text
Only listed edges
```

```text
Module stays apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

AListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P11

```text
Look at the published types
```

```text
All in Contracts
```

```text
Module stays apart
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationPublishesItsContractsArchUnitTest\.cs

EachPublishedTypeIsFoundOnceAndInTheContractsOfItsOwnContext

None.

###### Obligations


##### Covers

P11

```text
Look at every answer that can carry a secret
```

```text
Never compressed
```

```text
Secrets are safe
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SecretBearingAnswersAreNeverCompressedTest\.cs

Every\_answer\_that\_can\_carry\_a\_secret\_or\_log\_text\_is\_marked\_never\_compress

None.

###### Obligations


##### Covers

P11

```text
Look for tests that start a web host
```

```text
Only listed ones
```

```text
Fast tests
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

Every\_concrete\_class\_in\_the\_test\_assembly\_keeps\_every\_rule

None.

###### Obligations


##### Covers

P11

```text
Look at what a read can reach
```

```text
No write of the connection store
```

```text
Reading changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionReadsWriteNothingArchitectureTest\.cs

NoFieldTheSchemaReadsReachesAWriteOfTheConnectionStore

None.

###### Obligations


##### Covers

P11

```text
Compare the committed schema with the built one
```

```text
Equal
```

```text
The browser types fit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

None.

###### Obligations


##### Covers

P14

```text
Read connections over REST
```

```text
As before
```

```text
Clients keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionReadWireContractTest\.cs

S2\_SystemAdmin\_GetFullList\_Returns200WithFullDtoAndSecretsBlanked

None.

###### Obligations


##### Covers

P14

```text
Sign in over REST
```

```text
As before
```

```text
Clients keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/OAuthWireContractTest\.cs

Starting\_a\_sign\_in\_answers\_200\_with\_the\_address\_of\_the\_provider

None.

###### Obligations


##### Covers

P14

```text
Additional fields over REST
```

```text
As before
```

```text
Clients keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

A\_System\_Admin\_reads\_the\_fields\_and\_saves\_them\_back\_with\_the\_version\_and\_the\_update\_choice

None.

###### Obligations


##### Covers

P14

```text
Write-back mappings over REST
```

```text
As before
```

```text
Clients keep working
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

A\_System\_Admin\_reads\_the\_mappings\_and\_saves\_one\_level\_s\_list\_with\_the\_version

None.

###### Obligations


##### Covers

P11

```text
The list of connections with a signed-in, a broken, a never signed-in one and one with an unreadable secret
```

```text
The written-out connections, as over REST
```

```text
The admin sees what to repair
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_System\_Admin\_sees\_every\_connection\_with\_its\_sign\_in\_its\_options\_and\_who\_uses\_it\_as\_over\_REST

None.

###### Obligations



##### Covers

P11

```text
A failed check and a refused edit with a secret
```

```text
No secret in an answer, error or log
```

```text
Secrets stay on the server
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_secret\_is\_in\_no\_answer\_no\_error\_and\_no\_line\_of\_the\_log

None.

###### Obligations



##### Covers

P11

```text
Delete a connection used by a leaf or an upper unit
```

```text
It stays and the answer says why
```

```text
Nothing in use is removed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

A\_connection\_in\_use\_stays\_and\_the\_answer\_says\_why

None.

###### Obligations



##### Covers

P11

```text
Save each level in turn with the version of the answer before
```

```text
Stored and answered with a new version
```

```text
A second save works
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

Saving\_each\_level\_in\_turn\_changes\_only\_its\_own\_mappings\_and\_answers\_a\_version\_that\_the\_next\_save\_takes

None.

###### Obligations



##### Covers

P11

```text
A request with a marked field, also beside an unmarked one
```

```text
It waits for its answer
```

```text
A slow tracker answers
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

A\_request\_that\_asks\_a\_tracker\_waits\_for\_its\_answer

None.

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

#### E19

##### Promises

P10

```text
The admin of a unit can choose a connection in the unit's settings, where it is listed by name as before; over GraphQL the choice carries name and tracker. Neither gives options, sign-in state or usage for it.
```

```text
Needs a signed-in unit admin who is not a System Admin; only the fields that are asked for are tried.
```

None.

None.

None.

### Waivers

#### E9

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-31T14:46:50Z
```

```text
The sign-out of a signed-in connection after an address change needs a connection signed in at a real tracker, which this machine cannot make. The maintainer accepted this gap on 2026-12-31.
```

```text
The examiner saw that a new address asks for the secret again and that the old secret is not reused. CreatingCheckingAndEditingConnectionsOverGraphQlTest.An_edit_to_another_address_of_a_connection_that_signs_in proves the sign-out with a stand-in provider.
```

#### E18

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-31T14:46:51Z
```

```text
No recording of the old version's REST answers exists, so 'as before' cannot be compared. The maintainer accepted this gap on 2026-12-31.
```

```text
The examiner saw the REST addresses answer, refuse and carry the deprecated mark, and a CSV connection created over REST. The API contract check in CI compares the published description.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
list-and-form capture: REST list and GraphQL connections list agree for CSV connection 1886 on name Demo Data CSV Connector, tracker Csv, and on every option key and value in the visible part of the answer (Delimiter, Date Time Format, Tag Separator, column names, Synthesize State Journey True). Additional field Story Points appears in both. Units: REST usedBy teams 2 and portfolios 6, GraphQL usedBy leafUnits 2 and upperUnits 6, the same counts.
```

```text
list-and-form capture, Stand-in Jira 1887 same time, before the secret was damaged: REST option Api Token value empty with secretState Envelope; GraphQL option Api Token value null with secretState STORED. Name, tracker, Jira Url and Username and Request Timeout and Issues Per Request match. Additional field Flagged in both REST additionalFieldDefinitions and GraphQL additionalFields. The same secret is labelled differently by the two surfaces.
```

```text
list-and-form capture: after one stored character of the Stand-in Jira secret was changed in the database, GraphQL shows secretState UNREADABLE with value null. The edit form shows This secret cannot be read with the current encryption key. Enter it again. The navigation health shows Stand-in Jira Authentication failed. The made-up secret text was found nowhere in the captured REST, GraphQL or page text.
```

```text
list-and-form capture, usage change: Team Zenith (leaf unit) and a level 2 unit were put on Stand-in Azure DevOps in the database. GraphQL usedBy reads leafUnits 1 upperUnits 1. Saving a new additional field on Connection mapping opens the dialog Update 1 Team and 1 Portfolio? which matches the counts. The connection mapping page shows no per-connection list of the units themselves.
```

product_violation

#### Waiver

None.

### E2

met

#### Observations

```text
rights topic, Sam with no rights and Sam as unit admin of Team Zenith: every captured GraphQL connection operation (connections, connection, boards, board, checkConnection, createConnection, editConnection, deleteConnection, saveAdditionalFields, saveWriteBackMappings, startTrackerSignIn, endTrackerSignIn, connectionHealth, testConnection) answers code not-allowed for stored id 1887 and for missing id 987654 alike. Stored rows unchanged. No request reached the stand-in. REST list as Sam answers 403.
```

### E3

met

#### Observations

```text
rights topic, Alex System Admin, missing id 987654: every captured operation (connection, boards, board, checkConnection, editConnection, deleteConnection, saveAdditionalFields, saveWriteBackMappings, startTrackerSignIn, endTrackerSignIn, testConnection) answers code not-found with message No such connection. REST GET, additional-fields and boards for 987654 answer 404.
```

### E4

met

#### Observations

```text
list-and-form topic, secret check: a made-up secret saved via CreateConnection and EditConnection is found in no captured REST or GraphQL answer (success or refusal) and in no app page text or HTML (about 214104 characters searched). GraphQL shows secretState STORED with value null. Fragments of the stored form were also found nowhere.
```

```text
list-and-form topic: REST and GraphQL answers agree on name, tracker, options, usedBy counts (demo CSV usedBy leafUnits 2 upperUnits 6 matches REST teams 2 portfolios 6) and sign-in method for demo CSV, Stand-in Jira, Azure, Linear. App list shows only Name Type Actions rows. Edit form of Stand-in Jira shows its fields with secret fields empty. No captured app page shows which units use a connection.
```

### E5

met

#### Observations

```text
list-and-form topic, unreadable secret: after one character of the Stand-in Jira stored secret was altered in the database, GraphQL shows secretState UNREADABLE value null; the edit form says the secret cannot be read with the current encryption key and asks to enter it again; no part of the secret or its stored form appears in any captured answer or page. Other causes of unreadable secrets not tested.
```

### E6

met

#### Observations

```text
in-use topic: demo CSV connection 1886 is used by 2 leaf units and 6 upper units. GraphQL deleteConnection answers refusal IN_USE with message Cannot delete this connection because it is currently used by one or more teams or portfolios. REST DELETE answers 409 with the same sentence. App confirm dialog shows the sentence; the connection stays in the list and its usage is unchanged. Unused connection 1887 was deleted after confirm. The refusal text gives no step to free the connection.
```

### E7

met

#### Observations

```text
create-forms capture (declared command graphql-connections-show create-forms, stand-in Jira/ADO/Linear/CSV/ServiceNow on 127.0.0.1:5312): Jira created through the app form (check passed, Next showed item types, Create listed Form Jira); reload of its edit form shows Jira URL, Username (Email), Request Timeout 100, Issues Per Request 1000, API Token empty with no secret shown.
```

```text
create-forms capture: CSV created through the app form (New Csv Connection, Create) and listed as Form Csv; reload of its edit form shows Delimiter, Date Time Format, Tag Separator, all column names and Synthesize State Journey False.
```

```text
create-forms capture: AzureDevOps form, Personal Access Token, Organization URL http://127.0.0.1:5312. Next refused on the form: 'Connection validation failed due to an unexpected error.' then reason 'Basic authentication requires a secure connection to the server.' Connection not saved; no stand-in request reached it.
```

```text
create-forms capture: Linear form, API Key. Next refused on the form: 'Could not validate the Linear connection with the provided settings.' reason 'Connection refused (127.0.0.1:1)'. The form has no address field, so this reason names an address the user did not enter. Connection not created in the form.
```

```text
create-forms capture: ServiceNow form, instance URL 127.0.0.1:5312. Next refused on the form with 'The credential authenticated, but the table task returned no visible rows' and the stand-in empty-table reason. Connection not created in the form.
```

```text
create-check-edit capture over GraphQL, per tracker check then create then edit name then read back: AzureDevOps check validation_failed (technicalDetails Basic authentication requires a secure connection), create id 1887 ok, rename ok, read back shows renamed name and Personal Access Token secretState STORED. Jira check valid, create 1888, rename, read back ok, Api Token STORED. Linear check validation_failed (Connection refused 127.0.0.1:1), create 1889 ok, rename, read back ok, ApiKey STORED. CSV check valid, create 1890, rename, read back ok. ServiceNow check no_records_visible with reason text, create 1891, rename, read back ok, Password STORED.
```

```text
create-check-edit capture: the app new-connection page offers exactly five types: New AzureDevOps Connection, New Jira Connection, New Linear Connection, New Csv Connection, New ServiceNow Connection. The connection list after the GraphQL edits shows the renamed names.
```

```text
create-check-edit capture: CreateConnection over GraphQL and REST stored connections with no passing check (ADO 1887 after a failed check; Jira 1893 after a 403 check; REST POST Jira 1894). Checks themselves store nothing.
```

### E8

met

#### Observations

```text
create-forms capture: AzureDevOps form, Personal Access Token, Organization URL http://127.0.0.1:5312. Next refused on the form: 'Connection validation failed due to an unexpected error.' then reason 'Basic authentication requires a secure connection to the server.' Connection not saved; no stand-in request reached it.
```

```text
create-forms capture: Linear form, API Key. Next refused on the form: 'Could not validate the Linear connection with the provided settings.' reason 'Connection refused (127.0.0.1:1)'. The form has no address field, so this reason names an address the user did not enter. Connection not created in the form.
```

```text
create-forms capture: ServiceNow form, instance URL 127.0.0.1:5312. Next refused on the form with 'The credential authenticated, but the table task returned no visible rows' and the stand-in empty-table reason. Connection not created in the form.
```

```text
create-check-edit capture over GraphQL, per tracker check then create then edit name then read back: AzureDevOps check validation_failed (technicalDetails Basic authentication requires a secure connection), create id 1887 ok, rename ok, read back shows renamed name and Personal Access Token secretState STORED. Jira check valid, create 1888, rename, read back ok, Api Token STORED. Linear check validation_failed (Connection refused 127.0.0.1:1), create 1889 ok, rename, read back ok, ApiKey STORED. CSV check valid, create 1890, rename, read back ok. ServiceNow check no_records_visible with reason text, create 1891, rename, read back ok, Password STORED.
```

```text
create-check-edit capture, refused check: Jira connection 1892 on stand-in answering 401 then 403: checkConnection authentication_failed, message Authentication failed for Jira. Check all of this connection's sign-in details, technicalDetails Jira returned 401 Unauthorized, field Api Token. Unreachable address 127.0.0.1:1: connection_failed, technicalDetails Connection refused. Edit form Save after the 401 showed the same message and reason on the form; the connection name stayed For failures afterwards.
```

```text
create-check-edit capture: CreateConnection over GraphQL and REST stored connections with no passing check (ADO 1887 after a failed check; Jira 1893 after a 403 check; REST POST Jira 1894). Checks themselves store nothing.
```

### E9

unmet

#### Observations

```text
create-check-edit capture, address change: Jira 1892 edited to http://localhost:5312 with an empty secret: refusal reason SECRET_NEEDED, message Enter the secret again to save this connection. The edit form shows The address changed. Enter the API Token again., API Token field empty, Save greyed out. The stored secret was not sent or reused for the new address.
```

```text
create-check-edit capture: no signed-in connection was made in these topics. The sign-out of a connection signed in at a real tracker, and the state after an address change of a signed-in connection, were not observed.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-31T14:46:50Z
```

```text
The sign-out of a signed-in connection after an address change needs a connection signed in at a real tracker, which this machine cannot make. The maintainer accepted this gap on 2026-12-31.
```

```text
The examiner saw that a new address asks for the secret again and that the old secret is not reused. CreatingCheckingAndEditingConnectionsOverGraphQlTest.An_edit_to_another_address_of_a_connection_that_signs_in proves the sign-out with a stand-in provider.
```

### E10

met

#### Observations

```text
two-editors topic, concurrency: a second save from the same version is refused CHANGED_MEANWHILE for EditConnection, SaveAdditionalFields and SaveWriteBackMappings, with message This connection was changed by someone else since you opened it. The first persons name, added field and mapping remain stored (GraphQL read). Simultaneous saves not tested.
```

### E11

met

#### Observations

```text
two-editors topic, Premium and licence: with Premium, removing a field used by a write-back mapping answers FIELD_IN_USE naming the field, nothing saved, field remains. Jira unknown reference customfield_nobody_knows (create-check-edit topic) gives NOT_ACCEPTED naming the field and listing the link types the Jira defines. The licence row was then removed from LicenseInformation; SaveAdditionalFields and SaveWriteBackMappings answer NOT_PREMIUM with message Your current plan does not include this change, nothing stored. No old-version comparison exists.
```

### E12

met

#### Observations

```text
two-editors topic, Premium and licence: with Premium, removing a field used by a write-back mapping answers FIELD_IN_USE naming the field, nothing saved, field remains. Jira unknown reference customfield_nobody_knows (create-check-edit topic) gives NOT_ACCEPTED naming the field and listing the link types the Jira defines. The licence row was then removed from LicenseInformation; SaveAdditionalFields and SaveWriteBackMappings answer NOT_PREMIUM with message Your current plan does not include this change, nothing stored. No old-version comparison exists.
```

### E13

met

#### Observations

```text
boards capture (Stand-in Jira 1887, boards Alpha and Bravo): GraphQL boards and REST wizards boards list both answer Alpha board id 1 and Bravo board id 2. The app board picker offers Alpha board and Bravo board.
```

```text
boards capture, chosen board: GraphQL board 1 returns dataRetrievalValue (project = STAND AND issuetype = Story), workItemTypes Bug, toDoStates Open, doingStates In Progress, doneStates Closed; REST wizards board 1 the same. After Confirm the app settings show that JQL and states Open, In Progress, Closed; the PUT of the unit answered 200 and REST GET of the unit settings shows the same values after the save and after a reload.
```

```text
boards capture, refused tracker (stand-in answers 403): GraphQL boards refusal board_list_unreadable with message Lighthouse could not read the boards from Jira: 403 Forbidden. Check the connection's URL and sign-in details, then try again. REST wizards boards answered 400 JSON with the same code and message. The app board picker shows that same reason with Retry and Cancel; Retry button present, not pressed. Board read GraphQL board_unreadable and REST 400 with the same reason.
```

### E15

met

#### Observations

```text
sign-in-and-health topic: startTrackerSignIn and REST connect give an Atlassian authorization URL with redirect_uri plain http localhost 5311. endTrackerSignIn gives no refusal; the connection then reads signIn needsReconnect true, grantedRights null; app list shows the Reconnect required banner. Health: REST connectionhealth and GraphQL connectionHealth agree; testConnection HEALTHY with stand-in 200 and AUTHENTICATION_FAILED with stand-in 401, same message as REST; app badge Stand-in Jira (Authentication failed). No consent callback and no real signed-in state observed.
```

### E16

met

#### Observations

```text
load-failures topic: list read answered 500 shows Could not load the Work Tracking Systems with Retry; Retry after requests allowed loads the list. Edit form 500 shows Could not load this connection with Try again; new-connection page 500 shows The connection form couldnt be loaded with Retry; both recover on retry. Missing id 987654 edit form shows This connection no longer exists. Held answers show a spinner, then data.
```

### E17

met

#### Observations

```text
slow stand-in topic: stand-in waits 35 s before each answer, connection time limit 100 s: checkConnection valid after 70.0 s; boards list Alpha and Bravo after 35.0 s; testConnection HEALTHY after 70.0 s. No cut-off observed. Limits below 35 s and proxies in front of a real installation not tested.
```

### E18

unmet

#### Observations

```text
boards capture, tracker without boards (CSV connection 1888): GraphQL boards refusal NO_BOARDS with message The tracker of this connection has no boards. REST GET wizards 1888 boards answered HTTP 500 with the application HTML page as body, not a JSON refusal. Only one REST answer for this case was captured; no earlier capture exists to compare.
```

```text
rest capture: REST addresses answered with their shapes and statuses: list 200, supported 200, summary 200, additional-fields GET and PUT 200 with concurrencyToken, write-back-mappings GET and PUT 200, wizards boards 200 list and board 1, connectionhealth list 200 and POST test 200, PUT 200, DELETE 200 as System Admin. A CSV connection was created over REST POST and listed. Unknown id 987654 answered 404 problem JSON on connection, additional-fields and boards. As Sam with no rights the REST list and DELETE answered 403 with an empty body.
```

```text
rest capture, published API description (swagger v1): every listed v1 connection address is deprecated=True: connections list, supported, summary, validate, POST create, GET PUT DELETE by id, additional-fields GET PUT, write-back-mappings GET and PUT, wizards boards GET and board GET, oauth connect and disconnect deprecated=True. The oauth callback is deprecated=False. No connection health address appears in the captured list; the captured list does not show whether a v1 health address exists or is marked.
```

```text
rights capture, E18 limit: the earlier version was not captured, so the comparison of REST answers with the old version, including the 500 page for the CSV boards case, cannot be made from this run.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-31T14:46:51Z
```

```text
No recording of the old version's REST answers exists, so 'as before' cannot be compared. The maintainer accepted this gap on 2026-12-31.
```

```text
The examiner saw the REST addresses answer, refuse and carry the deprecated mark, and a CSV connection created over REST. The API contract check in CI compares the published description.
```

### E19

unmet

#### Observations

```text
rights capture, Sam as admin of unit Team Zenith (level 1): every connection operation again answered not-allowed for stored and missing numbers, same text, no stand-in request. The connection choice in the unit settings lists Demo Data CSV Connector and Stand-in Jira by name. The settings page as Sam shows no options, sign-in state or usage of any connection. GraphQL connectionChoices returns id, name, tracker and highestPlace. Asking options, signIn or usedBy on a choice is refused by the schema with field does not exist. REST list answered 403 for Sam.
```

```text
rights capture, E19 limit: as the unit admin only the connection list of the unit settings was opened. No connection was selected and saved by the unit admin, so the choice and its saving as the unit admin were not observed.
```

observation_gap

#### Waiver

None.
