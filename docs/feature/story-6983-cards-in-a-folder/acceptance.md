# Acceptance brief: story\-6983\-cards\-in\-a\-folder

## Slices

### S1

##### Covers

P2

P3

```text
A System Admin allows a folder, connects a folder inside it, chooses its workflow file, and the unit is refreshed.
```

```text
The picker offers the workflow file, and the unit holds both cards with their type, state, dates, parent and tags.
```

```text
The unit shows the cards of the folder, which has no git.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_folder\_inside\_an\_allowed\_one\_is\_connected\_and\_its\_unit\_shows\_the\_cards

None.

###### Obligations

None.

##### Covers

P2

```text
A card is edited, added or deleted without a commit, and the unit is refreshed.
```

```text
The items are those of the files as they are now.
```

```text
A change shows at the next refresh, without a commit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_change\_shows\_at\_the\_next\_refresh\_without\_a\_commit

None.

###### Obligations

None.

##### Covers

P2

```text
The same files are read once over https and once from a folder, with a branch named in the workflow file, a card that cannot be read, a hidden file and a card number used twice.
```

```text
Both give the same three items and name the same cards that could not be read.
```

```text
Moving from a repository to a folder keeps every number.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

The\_same\_files\_give\_the\_same\_items\_from\_a\_folder\_as\_over\_https

None.

###### Obligations



##### Covers

P4

P5

```text
A connection is checked with a folder that has no full path, is not there, may not be read, stands beside the allowed one, leads out of it again, is behind a link, or has no workflow file.
```

```text
The check refuses it with the confirmed sentence for that reason.
```

```text
The admin reads at once what to change.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_folder\_that\_cannot\_be\_used\_is\_refused\_with\_the\_reason\_when\_the\_connection\_is\_checked

```text
The sentence about a path that leads out names the path as it was entered instead of where it leads; both are accepted.
```

###### Obligations





##### Covers

P3

P4

```text
A System Admin adds a folder without a full path, one that is not there, or one that may not be read.
```

```text
The confirmed sentence is answered and the list stays as it was.
```

```text
A typing error shows at once and allows nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_folder\_that\_cannot\_be\_read\_is\_not\_allowed\_and\_the\_list\_stays

None.

###### Obligations

None.

##### Covers

P5

```text
A link is allowed, and a connection is checked with a folder inside it.
```

```text
The check accepts it.
```

```text
An allowed link, for example to a mounted drive, can be used.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

An\_allowed\_folder\_may\_itself\_be\_a\_link

None.

###### Obligations


##### Covers

P3

```text
Somebody who is no System Admin reads the list, adds a folder or removes one.
```

```text
Each is refused without naming a folder, and the list stays.
```

```text
Only a System Admin sees and changes the allowed folders.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

Only\_a\_System\_Admin\_reads\_or\_changes\_the\_allowed\_folders

None.

###### Obligations

None.

##### Covers

P3

```text
A second folder is added while the first one can no longer be reached.
```

```text
The second is added and the first stays.
```

```text
A drive that is offline does not block other changes.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_folder\_whose\_drive\_is\_gone\_does\_not\_stop\_another\_one\_from\_being\_allowed

None.

###### Obligations

None.

##### Covers

P4

```text
The folder disappears, its right is taken away, a link takes its place, or its workflow file is deleted, and the unit is refreshed.
```

```text
The refresh fails with the confirmed sentence, and no item changes.
```

```text
The last good data stays and the reason is told.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_refresh\_that\_cannot\_read\_the\_folder\_fails\_with\_the\_reason\_and\_changes\_no\_item

None.

###### Obligations


##### Covers

P3

P4

```text
An allowed folder is removed while a unit reads from it, and the unit is refreshed.
```

```text
The removal answers the empty list without a question; the refresh then says that the folder may not be read, and the items stay.
```

```text
Removing works at once, and the unit says why it is not up to date.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

Removing\_an\_allowed\_folder\_asks\_nothing\_and\_the\_next\_refresh\_of\_its\_unit\_says\_that\_it\_is\_not\_allowed

None.

###### Obligations

None.

##### Covers

P2

P5

```text
One card cannot be opened, or is a link to a card outside, while another card changes.
```

```text
The first keeps its item and is named in the refresh history, the other one changes.
```

```text
A file held by another program costs no history, and no card comes in from outside.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_card\_that\_cannot\_be\_opened\_keeps\_its\_item\_and\_the\_other\_cards\_still\_change

None.

###### Obligations



##### Covers

P5

```text
A folder is checked, offered in the picker and read by a refresh.
```

```text
Every file and folder is the same as before.
```

```text
Lighthouse changes nothing in the folder.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

A\_check\_the\_picker\_and\_a\_refresh\_leave\_every\_file\_as\_it\_was

None.

###### Obligations



##### Covers

P5

```text
A path is compared with the allowed folders: the entry itself, a folder far below it, a way up that stays inside, and everything under an allowed root.
```

```text
It may be read.
```

```text
Each entry allows the folder and everything below it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AllowedCardFoldersTest\.cs

AFolderInsideAnAllowedOne\_MayBeRead

None.

###### Obligations



##### Covers

P5

```text
A path beside, above or outside the allowed folders is judged.
```

```text
It is refused before the disk is looked at.
```

```text
A folder nobody allowed is not touched at all.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AllowedCardFoldersTest\.cs

AFolderOutsideEveryAllowedOne\_IsRefusedWithoutALookAtTheDisk

None.

###### Obligations



##### Covers

P5

P6

```text
A path in other upper and lower case than its entry is judged.
```

```text
It is the same folder on Windows and another one elsewhere.
```

```text
The comparison follows the rules of the system Lighthouse runs on.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AllowedCardFoldersTest\.cs

UpperAndLowerCase\_AreTheSameOnWindowsOnly

```text
The other half of the rule is wrong on the system the tests do not run on; the build on each system checks its own half.
```

###### Obligations


##### Covers

P5

```text
The way from the allowed folder to the chosen one is looked at, with links above and below the allowed one.
```

```text
Only a link below the allowed folder is in the way.
```

```text
No link leads Lighthouse out of an allowed folder.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

OnlyALinkBelowTheAllowedFolder\_IsInTheWay

None.

###### Obligations



##### Covers

P5

```text
The chosen folder holds a link to another folder with cards.
```

```text
No card behind the link is read.
```

```text
Cards from outside the folder never show.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

ALinkedFolder\_IsNotFollowed

None.

###### Obligations


##### Covers

P2

P4

```text
The folder holds a file nobody can open, a linked file, or one over 1 MB.
```

```text
Each is reported as a file that is there and cannot be read.
```

```text
Its item stays instead of looking deleted.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

AFileThatCannotBeRead\_IsThereWithoutAHeader

None.

###### Obligations





##### Covers

P2

```text
A file is deleted between the listing and the reading.
```

```text
It counts as not there.
```

```text
A card that was deleted does not stay as unreadable.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

AFileThatIsDeletedDuringTheRead\_IsNotThereRatherThanUnreadable

None.

###### Obligations


##### Covers

P4

```text
A folder below the chosen one may not be read.
```

```text
The whole read ends with the confirmed sentence about the missing right, which names that folder.
```

```text
The reason names the folder to repair, and cards that could not be seen are not taken for deleted ones.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

AFolderBelowThatCannotBeListed\_EndsTheReadAndIsNamed

None.

###### Obligations


##### Covers

P4

```text
Reading takes longer than allowed.
```

```text
The read stops with the confirmed sentence.
```

```text
A folder that is far too large says what to do.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

AFolderThatTakesTooLong\_IsGivenUp

None.

###### Obligations

None.

##### Covers

P4

```text
The files need more memory than allowed.
```

```text
The read stops with the confirmed sentence.
```

```text
A folder that is far too large says what to do.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

AFolderThatNeedsTooMuchMemory\_IsNotReadToItsEnd

None.

###### Obligations

None.

##### Covers

P4

```text
The disk answers with an error when a folder is added.
```

```text
The confirmed sentence names the folder and its drive.
```

```text
The admin knows to look at the drive.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AllowedCardFoldersTest\.cs

ADiskThatAnswersWithAnError\_IsNamedByItsFolder

None.

###### Obligations

None.

##### Covers

P1

```text
A connection with a folder gets a new name through the API without its fields.
```

```text
The change is refused and the folder stays.
```

```text
Renaming never removes the folder.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

A\_new\_name\_sent\_without\_the\_options\_is\_refused\_and\_keeps\_the\_folder\_of\_the\_connection

None.

###### Obligations



##### Covers

P1

```text
The ways to reach the cards are asked for while the tracker is switched on.
```

```text
The tracker has its new name, and a folder is offered with one field, without a token or a branch.
```

```text
Folder can be chosen in the connection form.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_server\_with\_the\_setting\_on\_offers\_every\_way\_to\_reach\_the\_cards

None.

###### Obligations

None.

##### Covers

P1

```text
The workflow file of a folder names a branch.
```

```text
The branch says nothing and the cards are read.
```

```text
The same workflow file works in a folder and over https.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFileTest\.cs

InAFolder\_ABranchThatTheFileNamesSaysNothing

None.

###### Obligations

None.

##### Covers

P5

```text
The path of a connection contains a way up.
```

```text
The folder that was judged is the one that is read.
```

```text
What was allowed is what is read.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnectorTest\.cs

AFolder\_IsReadAtThePathThatWasJudgedAndNotAsItWasEntered

None.

###### Obligations

None.

##### Covers

P3

P6

```text
The list is stored and read again, and read when nothing was ever stored.
```

```text
The stored list comes back in its order from one row; without one, no folder is allowed.
```

```text
The list is kept in the app, and no folder is open before somebody allows it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/AllowedFoldersTest\.cs

TheListStoredLast\_IsReadAgainFromItsOneRow

None.

###### Obligations

None.

##### Covers

P3

P6

```text
A full path is taken apart into its allowed folder and the rest, for the entry itself, a folder inside, two entries that hold it, a root, and Windows paths.
```

```text
Put together again it is the same path, and the longer entry is shown.
```

```text
The form shows the stored folder as it was chosen.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/allowedFolderPath\.test\.ts

takes \$kind apart and puts the same path together again

None.

###### Obligations







##### Covers

P3

```text
A path that no allowed folder holds is taken apart.
```

```text
No allowed folder is found.
```

```text
The form can say that the folder is no longer allowed.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/allowedFolderPath\.test\.ts

finds no allowed folder for one \%s

None.

###### Obligations


##### Covers

P1

P3

```text
An allowed folder is chosen and a path typed behind it.
```

```text
The form hands on one full path and links to the settings.
```

```text
A folder is picked and not guessed.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

makes one path of the chosen allowed folder and what is typed behind it

None.

###### Obligations

None.

##### Covers

P3

```text
The form opens while the list is on its way.
```

```text
The choice is locked with a spinner, and nothing is said about the stored folder.
```

```text
Nobody reads a wrong message while the page loads.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

locks the choice while the list is on its way\, and judges nothing before it is there

None.

###### Obligations

None.

##### Covers

P3

```text
The list cannot be loaded in the form, and Retry is pressed.
```

```text
The confirmed sentence shows, and the list after the retry.
```

```text
A failure does not look like an empty list.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

says that the list could not be loaded\, and Retry asks again

None.

###### Obligations

None.

##### Covers

P3

```text
The form opens while no folder is allowed.
```

```text
It says so and links to the settings.
```

```text
The admin finds where to allow a folder.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

leads to the settings while no folder is allowed

None.

###### Obligations

None.

##### Covers

P4

```text
The form opens with a stored folder that is no longer allowed.
```

```text
The path is shown with the confirmed sentence until another one is chosen.
```

```text
The admin sees what was connected and why it stopped.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

keeps showing a stored folder that is no longer allowed\, until another one is chosen

None.

###### Obligations

None.

##### Covers

P1

P3

```text
A new connection is set up with Folder.
```

```text
No address, branch or token is asked for, Next opens once a folder is chosen, and the full path is checked.
```

```text
A connection to a folder needs only the folder.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.folder\.test\.tsx

asks for an allowed folder instead of an address\, and checks the full path once one is chosen

None.

###### Obligations

None.

##### Covers

P1

P3

```text
A stored connection to a folder is opened and changed.
```

```text
Its folder shows in two fields, and the other one is saved as one full path.
```

```text
The folder of a connection can be changed later.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

shows the folder of a stored connection in two fields\, and saves another one as one full path

None.

###### Obligations

None.

##### Covers

P3

```text
A folder is added in the settings.
```

```text
The heading, the explanation and the list as the server answers it show.
```

```text
The admin sees what is allowed.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

says what an entry allows\, and shows the list as the server answers it after a new entry

None.

###### Obligations

None.

##### Covers

P3

P4

```text
A refused folder is entered, then a right one.
```

```text
The sentence of the server shows, the list stays, and the sentence goes with the next accepted folder.
```

```text
The admin reads why, and no old message stays.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

shows why an entry was refused\, until the next one is accepted

None.

###### Obligations

None.

##### Covers

P3

```text
An entry is removed in the settings.
```

```text
It goes at once, without a question.
```

```text
Removing takes one click.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

removes an entry without a question

None.

###### Obligations

None.

##### Covers

P3

```text
The settings open while the list is on its way.
```

```text
A spinner stands in the place of the list.
```

```text
Loading does not look like an empty list.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

shows that the list is on its way instead of an empty one

None.

###### Obligations

None.

##### Covers

P3

```text
The list cannot be loaded in the settings, and Retry is pressed.
```

```text
The confirmed sentence shows, and the list after the retry.
```

```text
A failure does not look like an empty list.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

says that the list could not be loaded\, and Retry asks again

None.

###### Obligations

None.

##### Covers

P3

```text
The tracker is not offered, but the list has an entry.
```

```text
The entry still shows.
```

```text
An allowed folder is never hidden from the admin.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

still shows the entries while the tracker is not offered

None.

###### Obligations

None.

##### Covers

P3

```text
The tracker is not offered, and the list is empty or cannot be loaded.
```

```text
The settings say nothing about folders.
```

```text
The tracker stays hidden.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

says nothing about folders while the tracker is not offered and \$when

None.

###### Obligations

None.

##### Covers

P3

```text
The page asks the server to add or remove one folder.
```

```text
The folder is sent and the list afterwards is handed on.
```

```text
The page shows what the server stored.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/modules\/connections\/folders\/allowedCardFoldersOperations\.test\.ts

sends one folder with \%s and hands on the list afterwards

None.

###### Obligations

None.

##### Covers

P6

```text
The references of the compiled module are checked.
```

```text
The rules of the tracker module reach no adapter and no inside of another module.
```

```text
Folders are judged the same way in every kind of installation.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

TrackerIntegrationModuleBoundariesArchUnitTest

None.

###### Obligations


##### Covers

P6

```text
The types of the tracker module are compared with the list.
```

```text
Every type is named, and the folder reader stands with its tracker.
```

```text
The code stays easy to change.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs

TheTrackerIntegrationTypesInTheCompiledCode\_AreExactlyTheTypesListed

None.

###### Obligations


##### Covers

P3

```text
The published types and the fields that name a right are compared with the lists.
```

```text
The list of allowed folders is published where it belongs, and only the listed fields ask for the right.
```

```text
No other way leads to the list.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

AnAccessListedRule\_MatchesWhatTheCompiledCodeReaches\_InBothDirections

None.

###### Obligations


##### Covers

P1

```text
The committed schema is compared with the one the code builds.
```

```text
Both texts are equal.
```

```text
The pages ask only for what the server answers.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

CommittedGraphQlSchemaTest

None.

###### Obligations


##### Covers

P3

```text
Two allowed folders lie inside each other. The outer one is chosen, and a path is typed that passes the name of the inner one.
```

```text
The outer folder stays chosen, and the full path is the outer one with what was typed.
```

```text
Typing a path never switches the chosen folder.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

stays with the chosen allowed folder while the typed path passes another one

None.

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
With the tracker offered, I create a connection to 'Kanban as Code (Folder or git)' by giving a folder instead of a URL. I am asked for no token and no branch to use it, it saves, and when I edit it later it still shows the same folder and path.
```

```text
Does not show that existing connections over https keep their URL, token and branch behaviour, nor that the wording of the form is clear to a first-time user. The preview setting that offers the tracker is a maintainer decision, not part of the promise.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A unit's items and the workflow picker follow the files as they are in the folder now: after I edit, add or delete a card file without committing, the next refresh shows the change, and a folder with no git at all shows its cards the same way.
```

```text
Does not see very large folders, files being written while a refresh reads them (items that vanish and come back at the next refresh are accepted), or how a network drive behaves. There is no display of how old the data is.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
The same cards read from a folder and over https give the unit the same items, states, dates and numbers, and unreadable or hidden files and repeated card numbers are reported or left out the same way.
```

```text
Only the card set used in the comparison is seen. Dates that over https come from git history are compared only for cases in that set, in particular for a folder without git.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
As System Admin I add and remove allowed folders under Settings, System, Connections; others cannot change the list. A connection picks one allowed folder, or a folder below it through the optional path inside, and shows the cards found there; a new entry that cannot be used is refused with the reason.
```

```text
Only a new entry is checked, and removing asks nothing (maintainer decisions), so neither a later-broken entry in the list nor an accidental removal is seen here. There is no folder browser. That others cannot change the list is read from 'A System Admin allows folders'.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
When I enter a folder or path that is missing, not readable, a link, or not allowed, I am told which of these is the problem and it is not accepted as a working connection.
```

```text
Shows one Linux case per reason; does not see other causes such as a stalled network drive, Windows junctions or permissions, or a folder that changes between the check and the save.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
When a folder that worked becomes missing, unreadable, a link or no longer allowed, the next refresh fails and names that reason, and the unit's items and numbers stay as they were after the last good refresh.
```

```text
Does not see a folder that is only partly changed or partly readable beyond the cases run, nor long outages; nothing tells the user how old the kept data is.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
A link or a path with '..' that leads out of the allowed folders brings no card or content from outside into Lighthouse, and after connecting and refreshing, the folder holds the same files with the same content as before.
```

```text
Sees only what appears on screen and what differs in the folder compared; it cannot prove that no file outside was ever opened or nothing else was ever written. Architectural absence goes to candidate review.
```

None.

None.

None.

#### E8

##### Promises

P6

```text
On a Linux server, I get from allowing a folder to seeing its cards on a unit using only the app, with no setting, variable or file changed outside it.
```

```text
Standalone, Docker with a mounted folder, Windows, macOS and network drives cannot be shown by this examination, so 'works the same' there is not verified by this row.
```

None.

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
probe card-folders-show connect: tracker 'Kanban as Code (Folder or git)' offered with sign-in 'Folder'; folder form has only 'Allowed folder' and 'Folder inside it (optional)', no token/branch/URL; with no folder allowed says 'No folder is allowed yet.' + 'Manage allowed folders' link, Next greyed. Picked repos + 'shop', Next check passed, Create saved 'Shop cards'; after reload edit form shows Folder/repos/shop; rename keeps folder; stored = repos/shop; offers workflow file stories/workflow.md (SHOP). HTTPS forms still have Repository URL, Branch (optional), Access token. After repos/shop itself was also allowed, edit form shows Allowed folder=repos/shop and inside='' (same place, different split). While allowed list loads or fails, fields disabled, spinner or 'Could not load the allowed folders.', Save still pressable.
```

```text
probe card-folders-show who (sign-in on): System Admin Alex adds/removes folders in app, connects, edit form keeps folder+path. User with no rights and a unit admin: list/add/remove/check via GraphQL refused 'You are not allowed to do this.', same answer for existing and missing folder, section not on page, REST connections 403, connectionChoices carries no path; signed out 401. List unchanged afterwards.
```

### E2

met

#### Observations

```text
probe card-folders-show follow (app only after start: allow folder, connect, new unit, pick workflow): unit Checkout shows SHOP-1..8 with states/dates. Without commits: edit SHOP-5 -> next refresh shows new title, Done, closed today, numbers move; add SHOP-9 -> appears; delete SHOP-2 file -> gone; 2nd workflow file appears in picker. Folder that never had git shows the same 8 items with same states/dates/throughput as the git one. Right after Create the unit page header read 'Last Updated on 1/1/1, 12:34:08 AM'.
```

```text
probe card-folders-show failures, one card unreadable (chmod on SHOP-3.md, SHOP-2.md deleted earlier, SHOP-7 retitled, SHOP-9 added): refresh succeeded with 9 items, SHOP-3 kept, SHOP-7/9 updated, history says '1 card could not be read: SHOP-3.md (Lighthouse could not open it).', but deleted SHOP-2 still shown (not mentioned); it disappears after repair.
```

### E3

met

#### Observations

```text
probe card-folders-show same-cards: the same 22 files in a folder without git and over https (branch kanban named in sources) give 11 identical items, no stored value differs of 18, identical throughput/cycle times/ages, identical 'could not be read' lists (status differs, no title, no transitions, repeated ID, over 1 MB, not UTF-8, no header); .SHOP-24.md (hidden file) is read as a card in both. After deleting SHOP-2 while some files do not say which card they are, SHOP-2 stays in both (not mentioned in history); once every remaining file names its card, SHOP-2 goes in both (10 items).
```

### E4

met

#### Observations

```text
probe card-folders-show allow (release-like instance, Premium, Preview__KanbanAsCode=true, Linux, non-root): System Admin adds folders under Settings>System>Connections, list persists across restart; duplicates (trailing slash, ..) not added twice; spaces/quotes trimmed; removing asks nothing. Refused with message, not added: relative or ~ or C: -> 'Enter the full path of the folder, for example /storage/repos.'; missing -> 'There is no folder <p>. If Lighthouse runs in Docker, enter the path inside the container.'; a file -> same 'There is no folder <p>'; unreadable -> 'Lighthouse has no right to read the folder <p>.'; 300-char name -> 'could not be read. Check that its drive is connected.'. List loading shows spinner; load error shows 'Could not load the allowed folders.' + Retry.
```

```text
probe card-folders-show connect: tracker 'Kanban as Code (Folder or git)' offered with sign-in 'Folder'; folder form has only 'Allowed folder' and 'Folder inside it (optional)', no token/branch/URL; with no folder allowed says 'No folder is allowed yet.' + 'Manage allowed folders' link, Next greyed. Picked repos + 'shop', Next check passed, Create saved 'Shop cards'; after reload edit form shows Folder/repos/shop; rename keeps folder; stored = repos/shop; offers workflow file stories/workflow.md (SHOP). HTTPS forms still have Repository URL, Branch (optional), Access token. After repos/shop itself was also allowed, edit form shows Allowed folder=repos/shop and inside='' (same place, different split). While allowed list loads or fails, fields disabled, spinner or 'Could not load the allowed folders.', Save still pressable.
```

```text
probe card-folders-show who (sign-in on): System Admin Alex adds/removes folders in app, connects, edit form keeps folder+path. User with no rights and a unit admin: list/add/remove/check via GraphQL refused 'You are not allowed to do this.', same answer for existing and missing folder, section not on page, REST connections 403, connectionChoices carries no path; signed out 401. List unchanged afterwards.
```

### E5

met

#### Observations

```text
probe card-folders-show refused: in the new-connection form Next stays on the form with: missing folder / file -> 'There is no folder ...'; no read right (also a subfolder) -> 'no right to read'; link and folder behind link -> 'is a link. Allow the folder it leads to instead.'; '..' to private or repos-old (same beginning) -> 'may not read ... A System Admin can allow it under Settings > System > Connections.'; no/bad workflow -> reason; too large -> 'needs too much memory'; 300-char name -> 'could not be read. Check that its drive is connected.'; good folder accepted. A folder with a pipe file (hang) was accepted by the form. API check refuses relative, empty, /, parent, sibling. API create WITHOUT check saved a connection to the not-allowed folder (no refusal).
```

```text
probe card-folders-show allow (release-like instance, Premium, Preview__KanbanAsCode=true, Linux, non-root): System Admin adds folders under Settings>System>Connections, list persists across restart; duplicates (trailing slash, ..) not added twice; spaces/quotes trimmed; removing asks nothing. Refused with message, not added: relative or ~ or C: -> 'Enter the full path of the folder, for example /storage/repos.'; missing -> 'There is no folder <p>. If Lighthouse runs in Docker, enter the path inside the container.'; a file -> same 'There is no folder <p>'; unreadable -> 'Lighthouse has no right to read the folder <p>.'; 300-char name -> 'could not be read. Check that its drive is connected.'. List loading shows spinner; load error shows 'Could not load the allowed folders.' + Retry.
```

### E6

met

#### Observations

```text
probe card-folders-show failures (after good refresh, then SHOP-2 file deleted and SHOP-9 added): folder gone, whole allowed folder gone, no read right on folder or on stories/cards, link in its place, removed from allowed list, folder empty: each refresh FAILED, items and all numbers identical to before; reason named in server log and in the Activity panel under the connection (There is no folder ... / no right to read ... / is a link ... / may not read ... / No workflow file found). Refresh History screen itself shows no error text. Workflow file gone while another exists, and all cards gone: FAILED, data kept, but Activity panel shows no reason at all (only 'Error processing update task for Checkout'); reason only in log. Everything repaired: refresh succeeds and shows the changes.
```

### E7

met

#### Observations

```text
probe card-folders-show outside: links to outside folders/files among cards and beside them bring nothing in; history reports linked card files 'a link, which Lighthouse does not follow'; SHOP-1 replaced by link keeps old SHOP-1; path behind link or '..' out refused; allowed folder that is itself a link is accepted and read. Removing allowed folder: next refresh fails with 'may not read', data kept, connection form shows 'This folder is no longer allowed.'; allowed again -> refresh ok. OUTSIDE-MARKER-4711 found 0 times in answers, pages, server output, logs, database (control title found).
```

```text
probe card-folders-show untouched: 87 files/folders (incl. read-only, uncommitted, link, git files) unchanged in content, size, rights, owner, times, inode after allow, check, connect, picker, two refreshes (control: one changed letter was detected). Whole folder made read-only (as Docker ':ro') still refreshes with 9 items and stays unchanged.
```

### E8

met

#### Observations

```text
probe card-folders-show follow (app only after start: allow folder, connect, new unit, pick workflow): unit Checkout shows SHOP-1..8 with states/dates. Without commits: edit SHOP-5 -> next refresh shows new title, Done, closed today, numbers move; add SHOP-9 -> appears; delete SHOP-2 file -> gone; 2nd workflow file appears in picker. Folder that never had git shows the same 8 items with same states/dates/throughput as the git one. Right after Create the unit page header read 'Last Updated on 1/1/1, 12:34:08 AM'.
```
