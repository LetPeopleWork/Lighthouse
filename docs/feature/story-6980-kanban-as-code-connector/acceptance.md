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
An admin checks a repository with cards on a default branch that is not called main, and one with cards on a named branch only.
```

```text
Both checks succeed.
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
An admin checks an address with no repository, a web page, a repository without a workflow file, and one in the SHA-256 format.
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
Both name the tracker with the two confirmed ways in and their fields; GraphQL also says it reaches the lowest level only.
```

```text
An admin can choose Kanban as Code.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

A\_server\_with\_the\_setting\_on\_offers\_both\_ways\_to\_reach\_a\_repository\_for\_the\_lowest\_level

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

#### E2

##### Promises

P1

```text
When a repository cannot be used, the connection check or the workflow picker says why in the confirmed plain words: not found or no access; no workflow file; SHA-256 format; invalid workflow file with its name and the reason. A missing branch or unreachable address also gets a readable reason, never a generic or technical error.
```

```text
Wording that real hosts would provoke, and failure causes nobody listed, are not seen.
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

#### E14

##### Promises

P9

```text
With 'Keep a local copy' ticked, a first refresh shows the same items and numbers as without it, and later refreshes show new and changed cards while the git server sees only the new data being fetched.
```

```text
Gain in time or size on a truly large repository, and disk use over long periods, are not seen.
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

### Waivers

None.

## Charter

None.

## Examination

None.
