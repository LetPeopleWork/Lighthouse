# Acceptance brief: story\-6980\-kanban\-as\-code\-connector

## Slices

### S1

##### Covers

P2

```text
An admin asks a connection to a repository with two workflow files and one prose file of the same name for its workflows, and for one of them.
```

```text
Exactly the two workflow files are offered, by path and key. The chosen one gives its path, no item types and its states as to do, doing and done, a retired state included.
```

```text
The user sets up a unit by choosing a workflow.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_workflow\_file\_is\_offered\_as\_a\_board\_with\_its\_states\_in\_three\_groups

```text
The order of the offered files changes.
```

###### Obligations

None.

##### Covers

P2

```text
A unit on the lowest level that reads one workflow file, on a connection that names a branch, is refreshed. The default branch lacks one of the cards.
```

```text
The cards of the named branch are stored with title, type, state, parent, labels, and started and closed by the last move into doing and done. A card in a state the unit does not list and cards of other workflow files are left out.
```

```text
The unit shows its cards with correct dates.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_refresh\_shows\_every\_card\_of\_the\_named\_branch\_with\_the\_dates\_its\_moves\_give\_and\_leaves\_out\_a\_state\_the\_unit\_does\_not\_list

```text
Other fields of an item change.
```

###### Obligations


##### Covers

P3

```text
After a refresh one card is deleted and one moves to a state the unit does not list; the unit is refreshed again.
```

```text
Both items are gone and the third is unchanged.
```

```text
Work that no longer exists disappears.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_card\_that\_is\_gone\_or\_moved\_to\_a\_state\_the\_unit\_does\_not\_list\_leaves\_the\_unit

None.

###### Obligations


##### Covers

P3

```text
After a refresh the host refuses, or the workflow file is gone or broken, or the cards folder is gone; the unit is refreshed again.
```

```text
The refresh fails, every stored item is unchanged, and the log tells the confirmed reason. For the missing cards folder: No cards were found in 'features/cards', the folder named in features/workflow.md.
```

```text
A failed read never costs the user stored work.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_refresh\_that\_cannot\_read\_the\_repository\_as\_a\_whole\_fails\_and\_changes\_no\_item

None.

###### Obligations



##### Covers

P3

```text
One card gets a wrong status, or a header nobody can read, while another card is deleted and a third moves on; the unit is refreshed.
```

```text
The item of the unreadable card stays and the third card is updated. The deleted card leaves the unit in the first case and stays in the second, because an ID is in doubt.
```

```text
A typing error deletes nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_card\_that\_cannot\_be\_read\_keeps\_its\_item\_and\_the\_other\_cards\_still\_change

None.

###### Obligations


##### Covers

P1

```text
An admin checks a repository with cards on a default branch that is not called main, one with cards on a named branch only, and one in the SHA-256 format.
```

```text
All three checks succeed.
```

```text
The admin can connect the repository.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

A\_repository\_with\_cards\_can\_be\_connected

```text
The sentence of a successful check changes.
```

###### Obligations

None.

##### Covers

P1

```text
An admin checks an address with no repository, a web page, a repository without a workflow file, and a server that gets too many requests.
```

```text
Each check is refused with its confirmed sentence.
```

```text
The admin learns what to change.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

A\_repository\_that\_cannot\_be\_used\_is\_refused\_with\_the\_reason\_in\_plain\_words

```text
Code or technical details of the refusal change.
```

###### Obligations

None.

##### Covers

P5

```text
An admin checks an http address together with an access token.
```

```text
The check is refused with: An access token is only sent over https. Enter an address that starts with https://. The server receives no request at all, and neither the answer nor the log at any level holds the token.
```

```text
The token never leaves Lighthouse unencrypted.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

A\_token\_is\_not\_sent\_to\_an\_address\_without\_encryption\_and\_is\_repeated\_nowhere

None.

###### Obligations



##### Covers

P4

```text
A server with Preview__KanbanAsCode on is asked for its trackers over GraphQL and over REST.
```

```text
Both name the tracker with the two confirmed ways in and their fields; GraphQL also says it can be used on every level.
```

```text
An admin can choose Kanban as Code.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_server\_with\_the\_setting\_on\_offers\_both\_ways\_to\_reach\_a\_repository

```text
The keys of the ways in and of the fields are others.
```

###### Obligations



##### Covers

P4

```text
A server without the setting is asked for its trackers, and somebody checks and creates a connection by the name of the tracker.
```

```text
Neither list names the tracker. Check and create answer that it is not available on this server, nothing is stored and no request is sent.
```

```text
The unfinished tracker stays hidden.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_server\_without\_the\_setting\_neither\_offers\_the\_tracker\_nor\_lets\_anyone\_check\_or\_create\_a\_connection

None.

###### Obligations




##### Covers

P4

```text
With the setting off, an admin checks a stored connection with a changed address.
```

```text
The check succeeds.
```

```text
Who already uses the tracker can follow a repository that moved.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_stored\_connection\_can\_still\_be\_checked\_at\_a\_new\_address\_after\_the\_setting\_was\_switched\_off

None.

###### Obligations



##### Covers

P4

```text
With the setting off, a unit on a stored connection is refreshed.
```

```text
The unit shows its card.
```

```text
Switching the setting off takes nothing away.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_unit\_still\_shows\_its\_cards\_after\_the\_setting\_was\_switched\_off

None.

###### Obligations



##### Covers

P1

```text
An admin picks Kanban as Code for a new connection and then the way in with a token.
```

```text
The form shows Access, Repository URL and Branch (optional); the hidden Access token field appears only with the second way in.
```

```text
The form is the confirmed one.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

asks for access\, address and branch\, and for a token only when the repository needs one

None.

###### Obligations

None.

##### Covers

P2

```text
A user opens the picker of a unit on a Kanban as Code connection.
```

```text
The button and the dialog say Select Workflow and the field is called Workflow.
```

```text
The user reads the word of this tracker, not Board.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

lets a unit select a workflow and calls it that in the picker

None.

###### Obligations

None.

##### Covers

P4

```text
An admin opens a stored connection while the list of trackers is without its tracker, changes the branch and saves.
```

```text
The page shows access, address, branch and an empty token field, and the save sends the new branch.
```

```text
A stored connection can still be edited.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.hiddenTracker\.test\.tsx

still shows and saves a stored connection when the server no longer offers its tracker

None.

###### Obligations



##### Covers

P4

```text
With the setting off, an admin reads the ways in of a stored connection, changes its branch and saves.
```

```text
The connection answers both ways in with their fields, and the new branch is stored.
```

```text
Who already uses the tracker can still edit the connection.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_stored\_connection\_still\_tells\_its\_ways\_in\_and\_can\_be\_edited\_after\_the\_setting\_was\_switched\_off

```text
The keys of the ways in and of the fields are others.
```

###### Obligations



##### Covers

P3

```text
Files whose card could be another stored item: a header without a usable ID, the ID of another stored item, one ID in two files, and an ID that begins another one.
```

```text
Each such file is named as one in doubt, and every stored item stays.
```

```text
A file that nobody can tell apart deletes nothing.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolderTest\.cs

AFileWhoseCardCouldBeAnotherItem\_IsInDoubtAndEverythingStoredStays

None.

###### Obligations






##### Covers

P3

```text
Made-up folders of cards change between up to three refreshes: cards are deleted, moved and broken, and sometimes the workflow file is gone.
```

```text
An item leaves only when its card is known to be gone or is in a state the unit does not list. A failed refresh changes nothing, and the same refresh again changes nothing.
```

```text
No stored work is lost by a refresh.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatARefreshKeepsTest\.cs

AStoredItemLeavesOnlyWhenItsCardIsKnownToBeGone\_AndTheSameRefreshAgainChangesNothing

None.

###### Obligations



##### Covers

P3

```text
Made-up folders with valid cards, two files with one ID, files without a header and files over 1 MB.
```

```text
The readable cards and the files reported as unreadable are together all Markdown files of the folder, each once.
```

```text
No card disappears without a word.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolderTest\.cs

EveryMarkdownFileInTheFolder\_IsACardOrAnUnreadableOne\_ExactlyOnce

None.

###### Obligations





##### Covers

P2

```text
Every example that the checker of the standard accepts is read.
```

```text
No file is refused.
```

```text
Cards that follow the standard are shown.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CheckerExampleFilesTest\.cs

FilesTheCheckerAccepts\_CanAllBeRead

None.

###### Obligations




##### Covers

P2

```text
Every example that the checker of the standard calls an error is read.
```

```text
Exactly the files named in its expected.txt are refused.
```

```text
Lighthouse and the checker say the same about a file.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CheckerExampleFilesTest\.cs

FilesTheCheckerCallsAnError\_AreRefusedAndNoOther

None.

###### Obligations




##### Covers

P5

```text
A repository is read over https with a token.
```

```text
Each of the three requests to the address of the connection holds the token, and no log line does, at any level.
```

```text
A private repository can be read, and its token stays secret.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReaderTest\.cs

TheToken\_GoesWithEveryRequestToTheAddressAndIsLoggedNowhere

None.

###### Obligations



##### Covers

P5

```text
The server sends the reader on to another host, once at the first request and once at the second.
```

```text
The read is refused, and the other host gets no request.
```

```text
The token never reaches a server the admin did not enter.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReaderTest\.cs

ARedirectToAnotherServer\_SendsNothingThere

None.

###### Obligations




##### Covers

P5

```text
The server sends the reader on to an address with a user name, a password and a query.
```

```text
The refusal names only scheme, host, port and path of the new address, and no log line holds the secret.
```

```text
The admin learns the new address, and no secret is shown.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReaderTest\.cs

ARedirect\_IsNotFollowedAndItsSecretsAreNotRepeated

None.

###### Obligations



##### Covers

P5

```text
The server sends the reader on to an address without encryption.
```

```text
The read ends and says that the repository was not found or the token has no access. The address is not offered.
```

```text
Nobody is led to an address without encryption.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitConversationTest\.cs

ARedirect\_NamesTheNewAddressOnlyWhenItIsOneOfARepository

None.

###### Obligations



##### Covers

P5

```text
Somebody enters an address with a user name, or with a user name and a password.
```

```text
It is refused with: Enter the address without a user name or password. An access token has a field of its own.
```

```text
A secret in the address is neither used nor repeated.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryAddressTest\.cs

AnythingElse\_IsRefusedWithoutRepeatingIt

None.

###### Obligations



##### Covers

P5

```text
The server refuses the token and repeats it in its answer.
```

```text
The refusal says that the repository was not found or the token has no access, the server is asked once, and no log line holds the token.
```

```text
A refused token stays secret.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReaderTest\.cs

AServerThatRefuses\_IsAskedOnceAndItsWordsAreNotRepeated

None.

###### Obligations



##### Covers

P4

```text
A server is asked which trackers it offers, with the setting on, off and missing, in development and elsewhere.
```

```text
Without the setting the tracker is offered in development and refused elsewhere.
```

```text
Only who switched it on, or develops it, sees the unfinished tracker.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OfferedTrackersTest\.cs

ATrackerThatIsNotFinished\_IsOfferedWhereTheSettingOrADevelopmentRunSaysSo

None.

###### Obligations




##### Covers

P1

```text
The compiled code of the Domain of Tracker integration is read.
```

```text
It reaches only the kernel and the base library.
```

```text
The rules for cards can change without touching the rest.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

TheTrackerIntegrationDomain\_ReachesOnlyTheSharedKernelAndTheBaseLibrary

None.

###### Obligations


##### Covers

P1

```text
The compiled code is read for every use of one context by another, those of Work Items and Organisation set-up included.
```

```text
Another context is reached only through its Contracts or along a listed edge.
```

```text
The tracker can change without breaking the screens that use it.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

EveryEdgeFromOneContextIntoAnotherOutsideItsContracts\_IsListed\_AndEveryListedEdgeIsStillMade

None.

###### Obligations


##### Covers

P1

```text
The compiled code is searched for the connector and its helpers.
```

```text
All of them are in the folder of their tracker, and none is under the old services.
```

```text
Who repairs the tracker finds all of it in one place.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationConnectorsLayoutArchUnitTest\.cs

TheReaderOfCardRepositories\_LivesInItsTrackerFolder\_AndNothingOfItIsLeftUnderServices

None.

###### Obligations


##### Covers

P1

```text
The types of Tracker integration are read from the compiled code.
```

```text
They are exactly the listed ones.
```

```text
No part of the tracker is overlooked.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs

TheTrackerIntegrationTypesInTheCompiledCode\_AreExactlyTheTypesListed

None.

###### Obligations


##### Covers

P1

```text
The schema the code builds is compared with the committed file.
```

```text
Both are equal.
```

```text
The form in the browser and the server speak of the same fields.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

The\_committed\_schema\_is\_the\_schema\_the\_code\_builds

None.

###### Obligations


### S2

##### Covers

P6

```text
A unit on the second of three levels reads its workflow file after the lowest level was refreshed
```

```text
Its three cards with state, when work on each started and ended, parent, cards left below each and a forecast where work is left
```

```text
The unit shows its cards with their history, their remaining work and a forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

A\_unit\_on\_the\_middle\_level\_shows\_its\_cards\_with\_what\_is\_left\_below\_each\_and\_a\_forecast

```text
Which type carries the answer of the read changes
```

###### Obligations

None.

##### Covers

P6

```text
A person sets up a unit on the third level and refreshes it after the two levels below
```

```text
Its cards with when work on each started, the cards of the middle level below them, how many are done, the cards on the lowest level and a forecast
```

```text
A level further up shows its cards, and the work of the lowest level counts all the way up
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

A\_unit\_on\_the\_top\_level\_shows\_its\_cards\_with\_the\_cards\_of\_the\_middle\_level\_below\_them

```text
The set-up refuses a unit on another tracker's connection
```

###### Obligations

None.

##### Covers

P6

```text
A card on the lowest level and one on the middle level name a parent that no file holds
```

```text
Both are shown in their own unit, nothing else counts them and no refresh fails
```

```text
A missing parent breaks nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

A\_card\_whose\_parent\_is\_not\_there\_counts\_for\_its\_own\_unit\_only

```text
The parent is added later
```

###### Obligations

None.

##### Covers

P6

```text
One card of a stored item no longer matches its last move and another card is deleted
```

```text
The first item stays as it was with its work and is named in the log, the second leaves
```

```text
A typing mistake loses nothing, and deleted work does not stay open
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

An\_item\_of\_a\_level\_above\_stays\_while\_its\_card\_cannot\_be\_read\_and\_leaves\_when\_its\_card\_is\_gone

```text
The log line says more than the ID and the reason
```

###### Obligations

None.

##### Covers

P6

```text
The connection is listed, and a unit on the second and on the third level is checked and created with it
```

```text
Offered for every place, check accepted, unit created, and its settings ask for the workflow file
```

```text
A person can choose the connection for a unit on any level
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

The\_connection\_is\_offered\_for\_a\_unit\_on\_every\_level\_above

```text
The label of the field changes
```

###### Obligations

None.

##### Covers

P6

```text
200 made-up sets of 0 to 8 cards change between refreshes, and the refresh is run twice
```

```text
A stored item leaves only when every ID is known and its card is gone or in an unlisted state; a failed read changes nothing
```

```text
No item of a level above loses its history through a mistake in a file
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatALevelAboveKeepsTest\.cs

AnItemOfALevelAboveLeavesOnlyWhenItsCardIsKnownToBeGone\_AndTheSameRefreshAgainChangesNothing

```text
The wording of a log line changes
```

###### Obligations







##### Covers

P6

```text
A unit on the second level names a workflow file that is not there, and one on the third level names a file with a mistake
```

```text
The check before saving refuses each with the reason a unit on the lowest level gets
```

```text
A person sees what is wrong with the workflow file before the unit is saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

A\_unit\_on\_a\_level\_above\_is\_refused\_when\_its\_workflow\_file\_cannot\_be\_used

```text
The check of a file that can be used takes longer
```

###### Obligations

None.

##### Covers

P6

```text
A person fills in the settings of a unit above the lowest level on a connection to a card repository
```

```text
The picker for the workflow file is offered there, as on the lowest level
```

```text
A person picks the workflow file on every level instead of typing it
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.test\.ts

KanbanAsCode has one picker\, Select Workflow\, that picks a Workflow on \[\"team\"\,\"portfolio\"\]

```text
The picker looks different
```

###### Obligations

None.

### S3

##### Covers

P7

```text
A unit on the lowest level and a unit above it each have one readable card, one whose status differs from its last move and one without a title. Both are refreshed and the refresh history is opened.
```

```text
For each unit one finding of the kind for unreadable cards, without a setting, with the ID and the reason of both broken cards and not the readable one.
```

```text
The user sees which cards could not be read, and why, on either level.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheRefreshHistoryNamesUnreadableCardsTest\.cs

The\_refresh\_history\_names\_each\_card\_that\_could\_not\_be\_read\_with\_its\_reason\_on\_every\_level

```text
A unit on the third level or higher is left out, although it is refreshed the same way.
```

###### Obligations

None.

##### Covers

P7

```text
The refresh history names the broken cards of both units. The cards are repaired and both units are refreshed again.
```

```text
The newest refresh of each unit has no finding.
```

```text
Nobody looks for a mistake that is no longer there.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheRefreshHistoryNamesUnreadableCardsTest\.cs

Once\_the\_cards\_are\_repaired\_the\_refresh\_history\_says\_nothing\_about\_them

```text
The finding of a unit stays when a later refresh of it fails.
```

###### Obligations

None.

##### Covers

P7

```text
The refresh history holds a finding about a setting, stored by an older release. It is opened.
```

```text
The finding is answered with its kind, its setting and its names as before.
```

```text
An old entry of the refresh history still opens and reads the same.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheRefreshHistoryNamesUnreadableCardsTest\.cs

A\_finding\_about\_a\_setting\_that\_an\_older\_release\_stored\_is\_still\_told\_in\_full

```text
Another kind of stored finding is lost.
```

###### Obligations

None.

##### Covers

P7

```text
A finding names one card, or two.
```

```text
1 card could not be read: LH1-40 (no title). And: 2 cards could not be read: LH1-12 (status differs from its last move), LH1-40 (no title).
```

```text
The user reads one plain sentence that names every card with its reason, and no setting.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.test\.ts

the sentence cards that could not be read get \> names \%s with the reason\, and no setting

```text
The sentence is right but is not shown for a unit, which the existing tests of the refresh history cover.
```

###### Obligations

None.

##### Covers

P7

```text
A finding names 20 cards, or 23.
```

```text
All cards are counted. 20 are all named; of 23, 20 are named and the sentence ends with: and 3 more.
```

```text
A long list stays readable, and the user still sees how many cards are broken.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.test\.ts

the sentence cards that could not be read get \> counts all \%i cards and names at most 20

```text
A card in the middle of a long list is named wrongly.
```

###### Obligations

None.

### S4

##### Covers

P8

```text
Six items with the same moves are kept once in Azure DevOps and once as cards, and two units with the same states are refreshed: straight through; sent back to to do and started again; reopened after done; taken and put back within a minute, then straight to done; started and finished around midnight; created in progress and still open. Both units show two states under one name.
```

```text
Both units show the same start and close days, Cycle Times, age, and Throughput and WIP for each day, and these are the days worked out by hand from the moves.
```

```text
The user sees the same numbers whichever of the two the unit reads.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheSameNumbersAsAzureDevOpsTest\.cs

The\_same\_items\_have\_the\_same\_numbers\_whether\_they\_are\_read\_from\_Azure\_DevOps\_or\_from\_cards

```text
A start or close instant differs by less than a second, which no chart shows.
```

###### Obligations




##### Covers

P8

```text
Three items that the two sides show differently are read by both units: taken and put back within one second; removed by mistake and brought back; finished more than a year ago. The cards are written the way cards copied from Azure DevOps are.
```

```text
Each differs exactly in the way its reason says: the times of these cards are written in whole seconds, although a card may hold fractions; the workflow of these cards has no state for removed items, although one may list it; only Azure DevOps is asked for no more than the last 365 days of finished work.
```

```text
Where the numbers differ, the user can be told why.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheSameNumbersAsAzureDevOpsTest\.cs

Each\_item\_whose\_numbers\_differ\_has\_a\_reason

```text
Another kind of item differs for a reason nobody has found yet.
```

###### Obligations


### S5

##### Covers

P9

```text
A repository holds a workflow file, two cards and a picture of 300 kB. A workflow file is chosen for a unit, and the unit is refreshed.
```

```text
The unit shows both cards. Everything the git server sent together is less than a tenth of the picture.
```

```text
Cards that share a repository with large files are read quickly.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/OnlyTheCardsAreDownloadedTest\.cs

A\_unit\_is\_set\_up\_and\_refreshed\_without\_downloading\_the\_picture

```text
The history of the folders is downloaded as well, without files. The download step has its own tests for what it asks.
```

###### Obligations

None.

##### Covers

P9

```text
One unit was refreshed. A second unit of the same connection is refreshed.
```

```text
The second unit shows both cards. The git server got one question about the newest commit and no download.
```

```text
Further units of the same repository refresh almost at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/OnlyTheCardsAreDownloadedTest\.cs

A\_second\_unit\_of\_the\_same\_repository\_asks\_only\_whether\_there\_is\_a\_newer\_commit

```text
The read is kept longer than 10 minutes, or units that read at the same moment download twice. Tests of the kept reads move a clock and end a download by hand.
```

###### Obligations



##### Covers

P9

```text
A unit was refreshed. A card is moved to done and pushed, and the unit is refreshed again.
```

```text
The unit shows the card as done, and the git server was asked for as many downloads as for the first commit.
```

```text
A pushed change is there at the next refresh, never an old card.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/OnlyTheCardsAreDownloadedTest\.cs

A\_changed\_card\_is\_shown\_after\_the\_push\_with\_one\_new\_download

None.

###### Obligations



##### Covers

P9

```text
A unit was refreshed twice, and the second time nothing was downloaded, so its cards are still kept. The server then refuses access, and the unit is refreshed again.
```

```text
The refresh fails and says that the repository was not found or the token has no access. The stored items stay as they were.
```

```text
Who loses access to a repository gets no more cards from it, and is told why.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/OnlyTheCardsAreDownloadedTest\.cs

Cards\_that\_are\_still\_kept\_are\_not\_used\_once\_the\_server\_refuses\_access

None.

###### Obligations



##### Covers

P9

```text
A unit was refreshed from one server. A second server, at another address, holds the same commit but cannot leave files out. A unit that reads it is refreshed.
```

```text
The second unit shows the same cards, and the second server sent more than the size of the picture.
```

```text
Cards on an older git server can be read too.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/OnlyTheCardsAreDownloadedTest\.cs

A\_server\_that\_cannot\_leave\_files\_out\_is\_asked\_for\_everything\_and\_the\_same\_cards\_appear

```text
The whole history is downloaded instead of the newest commit. The download step has its own tests for what it asks.
```

###### Obligations



##### Covers

P9

```text
A connection to a repository in git's SHA-256 format, with a workflow file and a card, is checked.
```

```text
The check succeeds.
```

```text
A repository in the newer format of git can be connected like any other.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

A\_repository\_with\_cards\_can\_be\_connected

None.

###### Obligations

None.

##### Covers

P9

```text
A connection is checked while the server answers that it gets too many requests.
```

```text
The check is refused with: The server 127.0.0.1 answered with the error 429. Try again later.
```

```text
The admin knows to wait, and does not look for a mistake in the address or the token.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

A\_repository\_that\_cannot\_be\_used\_is\_refused\_with\_the\_reason\_in\_plain\_words

None.

###### Obligations

None.

##### Covers

P9

```text
The unit names the file src/app.cs, which is not there, and is refreshed.
```

```text
The refresh fails, the items stay, and the log says that src/app.cs is not a workflow file and how one is called.
```

```text
Who types a wrong path learns what kind of file is needed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

A\_refresh\_that\_cannot\_read\_the\_repository\_as\_a\_whole\_fails\_and\_changes\_no\_item

None.

###### Obligations

None.

##### Covers

P9

```text
Made-up objects, empty and equal ones included, are packed whole or as changes to another object that stands before or after them, in chains of up to 12, in both formats of git.
```

```text
Each object is found under its ID with its own content.
```

```text
Cards arrive exactly as they were pushed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

WhatWasPacked\_IsFoundByItsId

None.

###### Obligations






##### Covers

P9

```text
Changes copy parts of another object, one of them 65,536 bytes long, which git writes without a length.
```

```text
Each copy gives exactly the bytes meant.
```

```text
Cards arrive exactly as they were pushed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/DeltaTest\.cs

EveryByteOfAnOffsetAndALength\_Counts

None.

###### Obligations



##### Covers

P9

```text
Made-up answers are cut, changed in one byte or padded.
```

```text
Each is refused in the same plain words, or still gives the right content under every ID.
```

```text
A damaged answer never becomes a wrong card.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

AnAnswerThatWasDamaged\_IsRefused\_OrGivesNothingElseUnderAnId

None.

###### Obligations


##### Covers

P9

```text
An object announces a size far above what a read may take.
```

```text
The read ends with the sentence about the size, and the memory for it is never taken.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

AnAnnouncedSize\_IsCountedBeforeThereIsMemoryForIt

None.

###### Obligations





##### Covers

P9

```text
Answers in which an object is shorter or longer than announced, builds on itself, or builds on one that is not there.
```

```text
Each is refused in the same plain words.
```

```text
A damaged answer never becomes a wrong card.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

WhatGitWouldNotSend\_IsRefused

None.

###### Obligations





##### Covers

P9

```text
Changes copy from outside the other object, beginning inside, outside or far outside of it.
```

```text
Each is refused in the same plain words.
```

```text
A damaged answer never becomes a wrong card.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/DeltaTest\.cs

ChangesThatDoNotFit\_AreRefused

None.

###### Obligations



##### Covers

P9

```text
A kept read is used after 9 minutes 59, again after another 9 minutes 59, and then after 10 minutes.
```

```text
The first two uses get the kept files, and the last one downloads again.
```

```text
Further units of the same repository refresh almost at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

AReadIsKept\_UntilTenMinutesAfterItsLastUse

None.

###### Obligations




##### Covers

P9

```text
Two wait for one download, and the one who started it cancels.
```

```text
That one leaves at once, and the other gets the files.
```

```text
Nobody loses a refresh because somebody else stopped.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

SomebodyWhoCancels\_LeavesAtOnceAndChangesNothingForTheOthers

None.

###### Obligations



##### Covers

P9

```text
The only one who waits cancels, and then somebody else asks for the same commit.
```

```text
The next one gets the files of the first download, and no second one starts.
```

```text
Further units of the same repository refresh almost at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

ADownloadNobodyWaitsForAnyMore\_GoesOnAndServesTheNextOne

None.

###### Obligations



##### Covers

P9

```text
Two wait for one download, and it fails. Then somebody asks again.
```

```text
Both get its reason, and the next read downloads anew.
```

```text
A passing failure does not stay.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

ADownloadThatFails\_IsToldToEverybodyWhoWaits\_AndTheNextReadStartsANewOne

None.

###### Obligations



##### Covers

P9

```text
Two with the same token read one commit at the same moment.
```

```text
Both get the same files, and only one download starts.
```

```text
Further units of the same repository refresh almost at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

ReadsAtTheSameMomentWithTheSameToken\_ShareOneDownload

None.

###### Obligations



##### Covers

P9

```text
Two with different tokens read one commit at the same moment, and the download of the first is refused.
```

```text
The first gets the refusal, and the second gets the files.
```

```text
Nobody is refused because of the token of somebody else.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

SomebodyWithAnotherToken\_GetsADownloadAndAReasonOfTheirOwn

None.

###### Obligations



##### Covers

P9

```text
Twenty repositories are read at the same moment.
```

```text
At most two downloads run at once, and all twenty end.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

TwoDownloadsRunAtOnce\_AndNeverMore

None.

###### Obligations



##### Covers

P9

```text
A read is exactly as large as the room for kept reads, or one byte larger.
```

```text
It is used both times, and kept only when it fits.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

AReadThatDoesNotFit\_IsUsedButNotKept

None.

###### Obligations



##### Covers

P9

```text
A server answers the question for objects, and the read may take exactly as many bytes as arrive, or one less.
```

```text
With one byte less the read ends with the sentence about the size.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitConversationTest\.cs

WhatArrives\_IsCountedByteForByte

None.

###### Obligations



##### Covers

P9

```text
A pack announces far more objects than it holds.
```

```text
It is refused, and no memory is taken for the announced number.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

AnAnnouncedNumberOfObjects\_TakesNoMemory

None.

###### Obligations



##### Covers

P9

```text
An object comes as a list of changes.
```

```text
The size of the list and the size of its result are both counted.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/PackedObjectsTest\.cs

Changes\_TakeTheirOwnSizeAndTheSizeOfWhatTheyMake

None.

###### Obligations



##### Covers

P9

```text
A list of changes announces a result of ten megabytes, and the read may take a thousand bytes.
```

```text
The read ends with the sentence about the size before the memory is taken.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/DeltaTest\.cs

AHugeAnnouncedSize\_IsRefusedBeforeItsMemoryIsTaken

None.

###### Obligations



##### Covers

P9

```text
Sixty levels of folders each hold the next one under two names.
```

```text
The read ends with the sentence about the size.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RepositoryFoldersTest\.cs

AFolderThatHoldsItselfUnderManyNames\_EndsAtTheLimit

None.

###### Obligations



##### Covers

P9

```text
Two hundred folders hold the same file, which is no Markdown and has a very long name.
```

```text
The read ends with the sentence about the size.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RepositoryFoldersTest\.cs

ALongName\_IsCountedEachTimeItIsWalkedOver\_AlsoWhenItIsNoMarkdownFile

None.

###### Obligations



##### Covers

P9

```text
A chain of 5,000 folders has names of 1,000 characters.
```

```text
The read ends with the sentence about the size, and takes no more memory than allowed.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RepositoryFoldersTest\.cs

AChainOfFoldersWithLongNames\_EndsBeforeItsPathsFillTheMemory

None.

###### Obligations



##### Covers

P9

```text
Files with a header, with a broken one and without one are counted.
```

```text
Each name and value of a header is counted with its characters.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ReadAllowanceTest\.cs

AHeader\_IsCountedWithEverythingThatIsKeptOfIt

None.

###### Obligations



##### Covers

P9

```text
The size of a read with two files is worked out.
```

```text
It holds the path and the header of each file, two bytes for each character.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ReadAllowanceTest\.cs

AWholeRead\_TakesThePathsAndTheHeadersOfAllItsFiles

None.

###### Obligations



##### Covers

P9

```text
The question for the objects of a commit is as long as the read may take, or one byte longer.
```

```text
When it is one byte too long, the read ends with the sentence about the size and nothing is sent.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CommitDownloadTest\.cs

TheQuestion\_IsCountedBeforeItIsWritten

None.

###### Obligations


##### Covers

P9

```text
A repository holds several Markdown files, and the server can leave files out.
```

```text
One question asks for all Markdown files, and the room taken for it holds a line for each of them.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CommitDownloadTest\.cs

AServerThatCanLeaveFilesOut\_IsAskedForTheFoldersAndThenForTheMarkdownFilesOnly

None.

###### Obligations



##### Covers

P9

```text
A commit was read from the default branch. Then another branch is read, and it points at the same commit.
```

```text
The second read gets the kept files.
```

```text
Further units of the same repository refresh almost at once.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

AnotherBranchWithTheSameCommit\_IsNotDownloadedAgain

None.

###### Obligations



##### Covers

P9

```text
Two downloads run at most at once. Two downloads fail, and then a third one is asked for.
```

```text
The third download runs and gives its files.
```

```text
Failed downloads never block the later ones.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RecentReadsTest\.cs

AsManyFailuresAsThereArePlaces\_StillLeaveRoomForTheNextDownload

None.

###### Obligations



##### Covers

P9

```text
A server sends its list of branches, and the read may take exactly as many bytes as that, or one less.
```

```text
With one byte less the read ends with the sentence about the size.
```

```text
A very large or hostile repository cannot take the memory of the server.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/NewestCommitTest\.cs

AListOfBranchesThatIsTooLarge\_EndsTheReadAtTheLimit

None.

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin picks 'Kanban as Code (git Repo)' like any other tracker, enters name, https repository address, optional branch and optional access token, validates and saves. A repository that needs a token and one that needs none both connect; an empty branch reads the default branch and a named branch reads that branch.
```

```text
Real GitHub, GitLab and Azure DevOps hosts and tokens are not tried; only a git server on the same machine.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
On a unit of the lowest level the user picks a workflow file in 'Select Workflow' (with the usual spinner while loading), sees its states grouped as To do, Doing and Done, confirms, and the unit has exactly those states.
```

```text
Does not see what happens when the workflow file is edited after it was picked.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
After a refresh that unit shows the repository's cards, and cycle time, throughput, work item age and WIP match what the cards' own state moves and dates give by hand.
```

```text
A small hand-made repository does not show every history shape, such as reopened cards or moves on day boundaries in other time zones.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
A card deleted from the repository is gone from Lighthouse after the next successful refresh, and all other items stay unchanged.
```

```text
Does not see renamed or moved cards beyond what one deletion shows.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
When a refresh cannot read the repository completely and validly (server stopped, access refused, broken workflow file, cut-off transfer), every stored item and its numbers stay as before and the refresh history shows the failure.
```

```text
Only the failure kinds produced on the local server are seen; a silent or half-answering real host may behave differently.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
Without Preview__KanbanAsCode on, a new connection cannot choose Kanban as Code in the app or through the API; with it on, it can.
```

```text
Does not see whether documentation or other screens mention the hidden tracker.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
A connection and its units created while Preview__KanbanAsCode was on can still be opened, validated and refreshed after the server restarts with it off.
```

```text
Upgrades between released versions with the setting off are not seen.
```

None.

yes

None.

#### E9

##### Promises

P5

```text
The access token goes only to the host in the repository address and only over https: an http address is refused without the token being sent, and a redirect to another host or to http delivers no token there.
```

```text
Sees only the hosts the examiner runs; proxies and real host redirects are not tried.
```

None.

None.

None.

#### E10

##### Promises

P5

```text
The access token never appears in server logs, error messages, refresh history, or any GraphQL or REST answer, after successful and after failed attempts.
```

```text
A search of observed output cannot prove the token is absent from every log level or unprovoked error.
```

None.

None.

None.

#### E11

##### Promises

P6

```text
A unit on a level above, reading the same repository, shows its cards, links each to the lower-level cards that name it as parent, counts their progress and gives forecasts for them.
```

```text
Forecast accuracy and deeper hierarchies than the levels set up are not judged.
```

None.

None.

None.

#### E12

##### Promises

P7

P3

```text
After a refresh the refresh history says how many cards could not be read and names each with its reason (for example status differs from its last move, or no title). The other cards still load, and an item already stored whose card is now unreadable is not removed.
```

```text
Only the kinds of broken card the examiner makes are seen.
```

None.

None.

None.

#### E13

##### Promises

P8

```text
For the same items with the same dates, the cards give the same cycle time, throughput, age and WIP as another source of those items in Lighthouse, and any difference from Azure DevOps is explained in a place the user can read.
```

```text
No live Azure DevOps comparison is made; the maintainer does that at the end of the Epic.
```

None.

None.

None.

#### E15

##### Promises

P3

```text
A card moved to a state the unit does not list leaves that unit at the next refresh, as with other trackers, and once the state is listed it comes back with its history, so its dates and cycle time are those of its moves.
```

```text
One or two such states are tried; renamed states and long stays outside the unit are not seen.
```

None.

None.

None.

#### E16

##### Promises

P4

```text
With Preview__KanbanAsCode off, an existing connection can still be opened, checked and edited in the app, showing its sign-in fields (access, repository address, branch, access token), and the saved change holds.
```

```text
Editing through the API and every combination of fields are not seen.
```

None.

yes

None.

#### E17

##### Promises

P1

```text
When a repository cannot be used, the connection check or the workflow picker says why in plain words that name the cause: the repository is not found or the token has no access, the named branch does not exist, the server cannot be reached or answers with an error, there is no workflow file, or a workflow file cannot be used (with its name and the reason). No generic or technical error takes their place. A repository in git's SHA-256 format is not a reason for refusal: it is read.
```

```text
Only causes produced on a local git server are seen; what real hosts answer, and causes nobody listed, are not.
```

None.

None.

None.

#### E18

##### Promises

P9

```text
Choosing a workflow file and refreshing a unit download the cards and not the rest of the repository: when a repository also holds large other files or a long history, what the git server sends stays far below their size, and all cards still appear.
```

```text
A server that cannot send the file list without the files, and the speed on a truly large repository, are not seen.
```

None.

None.

None.

#### E19

##### Promises

P9

```text
When several units read the same repository within a few minutes, they share one download: after the first read, a further unit shows its cards while the git server sees no second download of the unchanged cards. A connection that the server refuses gets no cards from what another read fetched.
```

```text
How long the share lasts, reads that run at the same moment, and several connections with different tokens are only partly seen.
```

None.

None.

None.

#### E20

##### Promises

P9

```text
A newer commit is always noticed: a refresh made right after a push, also within minutes of an earlier read, shows the new, changed and deleted cards of that commit.
```

```text
Force-pushed or rewound branches, and hosts that report a new commit late, are not seen.
```

None.

None.

None.

### Waivers

#### E18

```text
Benjamin Huser-Berta
```

```text
2027-01-01T16:03:50Z
```

```text
The maintainer waived the missing measurement on 2027-01-01, asked with the options to waive it or to measure it first: the download size for picking a workflow file on a very large repository was not measured
```

```text
The refresh of the same repository was measured: about 35 KB with a picture of 5 MB and 65 MB of history, all 300 cards shown. The picker reads the repository with the same code.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
connect topic (card-repositories-show connect, own git host): app offers 'Kanban as Code (git Repo)' with ways 'HTTPS, no sign-in' / 'HTTPS with access token'; three connections made in the app (open+empty branch, open+branch kanban, private+token), each checked on Next, saved, reopened with fields kept and token field empty. Empty branch offers stories/workflow.md (SHOP), branch kanban offers boards/workflow.md (BOARD), token repo offers SHOP. Token sent only to private-shop.
```

### E3

met

#### Observations

```text
R2 workflow topic: 1.1 s after opening Select Workflow (host holds answers 8 s) a spinner, no list, Confirm disabled; then the list. Chosen file shows To Do Backlog,Next,Parked / Doing Build,Review / Done Done; unit settings hold exactly these (screen and REST).
```

### E4

met

#### Observations

```text
numbers topic: for 8 cards, started/closed/cycle time/age in the app equal the hand calculation card by card (incl. reopened, sent back to to-do and restarted); throughput 3, WIP 3, total age 29 on API and Flow Overview screen. Unit holds SHOP-8 closed 400 days ago although its Closed Items Cutoff is 365 days.
```

```text
workflow topic: Select Workflow offers features (FEAT) and stories (SHOP) workflows, not the prose docs/workflow.md; chosen one lists To Do Backlog,Next,Parked / Doing Build,Review / Done Done; after Confirm and Create the unit settings hold exactly these states (screen and REST). 8 cards loaded. No capture of the picker while loading, so no spinner was seen. Right after Create the metrics page header read 'Last Updated on 1/1/1, 12:34:08 AM' with 2 spinners.
```

### E5

met

#### Observations

```text
changes topic: deleting SHOP-2 removes only SHOP-2. SHOP-6 moved to unlisted state Parked leaves the unit (WIP 3->2, age 29->19). After listing Parked as To Do it returns with all 4 moves and no start date. Moved back to Review it shows started 2027-01-01 (last start), age 1.
```

### E6

met

#### Observations

```text
failures topic: after a commit that deleted SHOP-2 and added SHOP-9, refreshes with host stopped, 403, 500, cut-off transfer and broken workflow file each FAILED with items and numbers unchanged; reason shown in Activity panel and log. Refresh History screen of the unit: Total Runs 6, Success Rate 17%, no error text. Repaired: 8 items, SHOP-2 gone, SHOP-9 new.
```

```text
token topic (log level Verbose): http address with token refused, 0 requests; redirect to another https host: only the configured host asked, message names the new address; redirect to http: only one request to configured https host, message says repository not found or token has no access; address change without re-entering the token refused, 0 requests. Token in plain and Base64 found 0 times in all API answers and pages, logs, server output and database files.
```

### E7

met

#### Observations

```text
hidden topic: setting on offers the tracker (app, GraphQL, REST). Restarted without it: tracker absent from all three lists; check and create refused with 'Kanban as Code is not available on this server.' (0 requests to git host). Stored connection (a no-sign-in one) tests HEALTHY, edit form shows Access, Repository URL, Branch (no access token field, this connection has none), rename saved and kept across a restart; its unit picker works and refresh adds SHOP-9.
```

### E8

met

#### Observations

```text
hidden topic: setting on offers the tracker (app, GraphQL, REST). Restarted without it: tracker absent from all three lists; check and create refused with 'Kanban as Code is not available on this server.' (0 requests to git host). Stored connection (a no-sign-in one) tests HEALTHY, edit form shows Access, Repository URL, Branch (no access token field, this connection has none), rename saved and kept across a restart; its unit picker works and refresh adds SHOP-9.
```

### E9

met

#### Observations

```text
token topic (log level Verbose): http address with token refused, 0 requests; redirect to another https host: only the configured host asked, message names the new address; redirect to http: only one request to configured https host, message says repository not found or token has no access; address change without re-entering the token refused, 0 requests. Token in plain and Base64 found 0 times in all API answers and pages, logs, server output and database files.
```

```text
refused topic: plain messages on the form for not found / no token / wrong token / 403 ('The repository was not found, or the token has no access to it.'), 'No workflow file found in this repository.', "stories/workflow.md cannot be used: state 'next' has no category.", "There is no branch 'release' in this repository.", server unreachable, 429, 500, not an address, credentials in address, token over http (0 requests to host). A SHA-256 repository is ACCEPTED, not refused. Picker shows the same sentences with Retry. Typed paths: each wrong path gets its own sentence.
```

### E10

met

#### Observations

```text
token topic (log level Verbose): http address with token refused, 0 requests; redirect to another https host: only the configured host asked, message names the new address; redirect to http: only one request to configured https host, message says repository not found or token has no access; address change without re-entering the token refused, 0 requests. Token in plain and Base64 found 0 times in all API answers and pages, logs, server output and database files.
```

### E11

met

#### Observations

```text
levels topic: three levels from one repository; Features show parent GOAL-1, progress 2/5, 28/28, 0/1 and forecasts 01-04, 01-01, 01-05 equal to the hand calculation incl. waiting order; GOAL-1 1 of 3, forecast 01-05; same on screen.
```

### E12

met

#### Observations

```text
unreadable topic: Refresh History says '4 cards could not be read: ...' then '7 cards could not be read: ...' naming each ID/file with its reason; stored SHOP-3 and SHOP-5 kept, other cards load and change; with a header-less file present a deleted SHOP-1 is kept, and leaves after the file is removed. No sentence when all readable. Only a lowest-level unit was tried.
```

### E13

met

#### Observations

```text
same-numbers topic: eight items as cards and as a CSV file with hand-written dates give identical items, throughput, WIP, ages, cycle times, percentiles and daily WIP (difference: none). No Azure DevOps history was compared.
```

```text
numbers topic: for 8 cards, started/closed/cycle time/age in the app equal the hand calculation card by card (incl. reopened, sent back to to-do and restarted); throughput 3, WIP 3, total age 29 on API and Flow Overview screen. Unit holds SHOP-8 closed 400 days ago although its Closed Items Cutoff is 365 days.
```

### E15

met

#### Observations

```text
changes topic: deleting SHOP-2 removes only SHOP-2. SHOP-6 moved to unlisted state Parked leaves the unit (WIP 3->2, age 29->19). After listing Parked as To Do it returns with all 4 moves and no start date. Moved back to Review it shows started 2027-01-01 (last start), age 1.
```

### E16

met

#### Observations

```text
R2 hidden topic: setting off: tracker absent in app, GraphQL, REST; check and create refused. Connection without token and connection with token test HEALTHY and open in the app; the token one shows Access, Repository URL, Branch, Access token (empty); name and branch changed and saved without re-entering the token, held after reopening, token STORED, test HEALTHY (check made over GraphQL; host saw the token). Unit picker and refresh work.
```

### E17

met

#### Observations

```text
R2 refused topic: plain cause on the form for not found/no or wrong token/403, no workflow file, broken workflow file with name and reason, missing branch, unreachable, 429, 500, bad address, token over http; picker shows the same with Retry. A SHA-256 repository is accepted, offers stories/workflow.md and its unit holds all 8 cards with the expected dates.
```

### E18

unmet

#### Observations

```text
R2 memory topic refresh: repository with 5 MB picture and 65 MB history (301 commits): first refresh after restart 35,482 bytes, all 300 cards. No byte count of choosing a workflow file on this repository was shown; no topic opens the picker against a repository with large files or long history.
```

observation_gap

#### Waiver

None.

### E19

met

#### Observations

```text
R2 memory topic sharing: unchanged refresh and a second unit's refresh each one 431-byte question, no download, 300 cards. A connection with a wrong token at the address just read with the right one: check refused, test UNREACHABLE, picker refused, refresh FAILED, no cards.
```

### E20

met

#### Observations

```text
R2 memory topic newer commit: 1.8 s after a commit adding SHOP-301, changing SHOP-2 and deleting SHOP-3, a refresh shows all three changes (one new download of 35,392 bytes).
```
