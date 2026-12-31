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
