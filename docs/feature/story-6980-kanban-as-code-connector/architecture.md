# Architecture brief: story\-6980\-kanban\-as\-code\-connector

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
KanbanAsCodeConnector in TrackerIntegration.Adapters.Connectors.KanbanAsCode serves IWorkTrackingConnector, IBoardInformationProvider and IUnreadableItemSource. It asks the driven port ICardRepositoryReader for the text files of the newest commit and hands them to the pure model in Domain/Cards. S2 adds IFeatureSource.
```

#### D2

```text
All network traffic of a read goes through .NET HttpClient, as ADR-303 says: GitOverHttp is an RpcSmartSubtransport of LibGit2Sharp under a scheme of its own. Each read has one deadline of 60 seconds, a limit of 200 MB, no redirects and its own temporary folder, which is always deleted.
```

#### D3

```text
Domain/Cards owns the rules of a card and a workflow file: Card, CardMove, CardState, WorkflowFile. CardFolder holds all cards of one read and decides which stored items stay. A constructor refuses with the reason. Domain may not reach YamlDotNet, so CardHeaderReader in the adapter turns the header into text values and refuses repeated keys.
```

#### D4

```text
IUnreadableItemSource in TrackerIntegration.Contracts answers one read: the items, what could not be read with its reason, and which stored items stay. LeafItemDownload hands in the stored IDs and passes the answer on. An ID is known when the header gives one with the key of the workflow, the file name names no other stored item, and, for an ID in two files, the file name confirms it. While one ID is in doubt, nothing is removed. A file name alone never gives an ID. Other connectors stay as they are.
```

#### D5

```text
Every failed read throws KanbanAsCodeReadException, a WorkTrackingReadException with a ConnectionValidationResult, so the board picker, the connection check and the refresh all show its sentence and nothing is stored.
```

#### D6

```text
Started and Closed come from WorkItemCategoryCrossing, the rule every tracker uses: the last entry into the category from outside (D45). An item in a state the unit does not list leaves the unit (D46).
```

#### D7

```text
IOfferedTrackers in TrackerIntegration.Contracts is the one place that reads Preview__KanbanAsCode and IPlatformService.IsDevEnvironment. The two lists of trackers, ConnectionChanges.Create and the check of a connection that is not stored yet ask it; the last two answer "Kanban as Code is not available on this server." and send no request. Reading, checking, editing and refreshing a stored connection never ask it. The edit page takes the sign-in methods from the stored connection (signIn.methods), not from the list of trackers. A unit chooses among stored connections by their own highestPlace, as today.
```

#### D8

```text
ConnectionMapping.UsesItemTypes is false for the tracker, as for Linear: every card of the workflow file counts. LevelReach is the leaf place in S1 and every place from S2.
```

#### D9

```text
S1 is built in three crafter dispatches with six steps, prefactoring first; the steps are listed in docs/feature/epic-6427-kanban-as-code/f2-git-connector/design.md. It stays one slice with one oracle. The oracle is written before dispatch A and compiles against the code of today: a real throwaway git repository behind a small loopback server, the tracker named by its text. It is committed red, locally, and turns green by step 6; nothing is pushed before that. A test that names a new type is written at the start of its step and is green at its end.
```

#### D10

```text
Layers and observations. Domain: a file is a card or an unreadable card with a reason. Application: a read is complete or refused. Adapter: an answer of the host becomes files or a refusal. Refresh: stored items after a complete read, unchanged after a refused one.
```

#### D11

```text
Checker per claim. M1, which items a refresh may remove: Quint. No model for the network read: it shares no state with another read, is one attempt without a retry, and leaves nothing behind. No model for card parsing and dates: pure functions without shared state, a protocol or a crash window; seeded property tests cover them.
```

#### D12

```text
A unit names its workflow file by its path from the root of the repository. The data retrieval schema is a required free text field labelled "Workflow file" with the placeholder features/workflow.md. The path is typed, with the states entered by hand, or taken from the picker, which fills in both. A path that names no file, or a file that is not a workflow file, gets a plain message at validation and at refresh, never "no cards".
```

### Constraints

#### K1

```text
The user reaches a repository by https; http is accepted only without a token; ssh, git, file, plain paths and an address with a user name or password are refused before any request (D29).
```

#### K2

```text
A read ends after 60 seconds or 200 MB. One card may have at most 1 MB, and its header at most 10,000 values with every YAML alias counted as often as it is used. With a local copy (S5) the first fetch may take 10 minutes and 5 GB.
```

#### K3

```text
The tracker is off in every published build and on in a local development run (D33). No documentation, screenshot, release note, website line or usage-data event names it.
```

#### K4

```text
The sketches in docs/feature/epic-6427-kanban-as-code/f2-git-connector/design.md are confirmed (D41). The keep-a-local-copy box of the sketch appears with S5.
```

#### K5

```text
The library was tried on Linux only (D42). Windows, macOS and the single-file build are observed in CI after step 6 of S1; real tokens on GitHub, GitLab, Bitbucket and Azure DevOps are untried.
```

#### K6

```text
kanban-as-code never names Lighthouse (D44). Lighthouse holds a copy of the example files with the commit it came from.
```

#### K7

```text
New names say unit and level, never Team or Portfolio; existing port members keep their names.
```

#### K8

```text
New tests start no web host and no container; they run at the service port or as unit tests. No PBT library is present: generators are seeded, print the seed and shrink by removing cards and moves.
```

### Reuse

None.

### Impact

None.

### Agreement

GraphQL enum Tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/Tracker\.cs

Producer

Migrated

```text
One value is added at the end
```

GraphQL enum Tracker

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Consumer

Migrated

```text
Its two maps are total and get the entry in S1
```

REST list of supported trackers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Producer

Migrated

```text
Leaves out a tracker that is not offered
```

Stored number of the tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystems\.cs

Producer

UnchangedCompatible

```text
Added at the end; older numbers stay. An older version does not know it, so the connection is removed before going back
```

What a refresh takes from a connector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

Consumer

Migrated

```text
Asks for IUnreadableItemSource first and otherwise works as today
```

Kanban as Code file format

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/Card\.cs

Consumer

Migrated

```text
New reader of a format another repository owns; held by the shared example files
```

GraphQL Connection\.signIn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

Producer

Migrated

```text
Gets the field methods; the others stay
```

GraphQL Connection\.signIn

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

Consumer

Migrated

```text
The edit page asks for the methods; the list of connections does not
```

### Not applicable

None.

### Boundaries

```text
ConnectionChanges, ConnectionCheck, ConnectionBoards and the unit refresh (LeafUnitRefresh, UpperUnitRefresh), reached over GraphQL, REST and the update queue
```

#### Driven ports

```text
ICardRepositoryReader: address, branch and token to the text files of the newest commit, or a refusal
```

```text
IConnectionStore and the item stores, unchanged
```

```text
Adapters reach Application, Contracts and Domain of Tracker integration; Domain/Cards reaches the kernel and the base library only; Work Items and Organisation set-up reach Tracker integration through Contracts only
```

#### Failures

##### B1

```text
The host is silent, slow, down, or sends more than the limit
```

Refusal

```text
The message names the limit or that there was no answer; the stored items stay
```

##### B2

```text
The host refuses, does not know the repository, or redirects to a sign-in page
```

Refusal

```text
One message: not found, or the token has no access
```

##### B3

```text
The repository moved
```

Refusal

```text
The message names scheme, host and path of an https address, without user name, query and fragment; any other target gets the message of a missing repository; no request goes there
```

##### B4

```text
The repository uses the SHA-256 format
```

Refusal

```text
The sentence of the sketch
```

##### B5

```text
The workflow file or its cards folder is broken, gone or empty
```

Refusal

```text
The message names the file and the reason; the stored items stay
```

##### B6

```text
The path of a unit names no file, or a file that is not a workflow file
```

Refusal

```text
The message names the path and says which of the two it is; the stored items stay
```

##### B7

```text
Somebody checks or creates a connection to a tracker that is not offered
```

Refusal

```text
"Kanban as Code is not available on this server."; no request is sent
```

### Observations

```text
What the connection check answers for an address, a branch and a token
```

ConnectionValidationResult

```text
a wrong token from a missing repository; the host answers the same
```

```text
The items of a unit after a refresh, with state, started and closed
```

list of WorkItem

```text
a removed card from a card in a state the unit does not list
```

```text
The trackers a server offers
```

list of Tracker

```text
a tracker that is hidden from one that does not exist
```

```text
What the host receives: requests, their address and whether they carry a token
```

request log of a stand\-in host

```text
two reads of the same commit
```

### Equality

the items of a unit after a refresh

```text
Two reads are equal when they lead to the same items with the same ID, title, type, state, created, started and closed time, moves, parent and tags. The order of files and the commit do not matter.
```

### Constructors

Card\.From

header\, body\, WorkflowFile \-\> Card or UnreadableCard\(id in the header or none\, reason\)

WorkflowFile\.From

path\, header\, body \-\> WorkflowFile or a refusal with the reason

CardRepositoryAddress\.From

text\, has a token \-\> CardRepositoryAddress or a refusal

CardFolder\.From

files with their names\, WorkflowFile \-\> CardFolder\(cards\, unreadable cards\)\, which answers the items that stay for the stored IDs and the listed states

### Laws

#### L1

```text
M1: a stored item is removed only after a complete, valid read in which every ID is known, and only when its card is gone or in a state the unit does not list. A failed read changes nothing. Tested in WhatARefreshKeepsTest.
```

Invariant

Application

CardFolder

##### Treatment

Broad

###### Generator

```text
Stored items and one read: per card its true ID, its state, and an ID or none in the header and in the file name; or a failure
```

0 to 8 cards\, 200 cases

fixed seeds\, printed on failure

###### Must include

```text
a header without a usable ID
```

```text
a header with the ID of another stored item
```

```text
one ID in two files
```

```text
an ID that is the beginning of another
```

```text
a failure with stored items
```

up to 3 refreshes in a row

```text
remove cards, then refreshes
```

```text
The expected set is worked out from the true IDs, which the code under test does not get
```

```text
An ID from a header is taken as known although the file name names another stored item
```

##### Evidence

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.qnt

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.results\.txt

#### L2

```text
M2: readable cards and reported cards together are all .md files in the cards folders, each once. Tested in CardFolderTest.
```

Invariant

Domain

CardFolder

##### Treatment

Broad

###### Generator

```text
A folder of files, each valid or broken in one named way
```

0 to 20 files\, 200 cases

fixed seeds\, printed on failure

###### Must include

```text
two files with one ID
```

```text
a file without a header
```

```text
a file over 1 MB
```

one folder

```text
remove files, then header lines
```

```text
The number and names of the generated files
```

```text
A broken file is skipped without a report
```

##### Evidence

None.

#### L3

```text
M3: Started and Closed follow only from the moves and the lists of the unit, by the shared crossing rule. Tested in CardDatesTest.
```

Algebraic

Domain

WorkItemCategoryCrossing

##### Treatment

Broad

###### Generator

```text
Moves in time order over five states and any split of the states into to do, doing and done
```

1 to 12 moves\, 200 cases

fixed seeds\, printed on failure

###### Must include

```text
back to to do and started again
```

```text
done, doing, done
```

```text
to do straight to done
```

```text
two moves at the same time
```

12 moves

```text
remove moves
```

```text
A reference that walks the moves from the end
```

```text
The first start is taken
```

##### Evidence

None.

#### L4

```text
M4: a card or workflow file the checker of kanban-as-code accepts is readable here, and one it calls an error is not.
```

Refinement

Domain

Card

##### Treatment

Finite

###### Cases

```text
every folder under valid
```

```text
every folder under invalid with its expected.txt
```

```text
The shared example files are the list of rules; both sides read the same bytes
```

##### Evidence

None.

#### L5

```text
P5: the token is sent only to the scheme, host and port of the configured address, only over https, and no message or log line holds it, or a user name or query the host sent in a redirect.
```

Invariant

Adapter

GitOverHttp

##### Treatment

Finite

###### Cases

```text
read with a token
```

```text
redirect to another host on the first request
```

```text
redirect on the second request
```

```text
redirect to an address with a user name and a query
```

```text
redirect to http
```

```text
http with a token
```

```text
user name in the address
```

```text
refused token, with the log read
```

```text
A closed list of answers a host can give
```

##### Evidence

None.

#### L6

```text
P4: the tracker is offered, and can be checked as a new connection and created, exactly when the setting is on or the server runs in development; a stored connection works either way.
```

Invariant

Application

IOfferedTrackers

##### Treatment

Finite

###### Cases

```text
setting on
```

```text
setting off
```

```text
setting missing in development
```

```text
setting missing elsewhere
```

```text
stored connection refreshed, checked and edited with the setting off
```

```text
stored connection opened on the edit page with the setting off
```

```text
new connection checked with the setting off
```

```text
Two yes or no inputs
```

##### Evidence

None.

### Refuted

```text
A thread of its own that may be left behind is needed for a server that goes silent
```

```text
The library was thought to have only its own network code
```

```text
With RpcSmartSubtransport over HttpClient, a server silent from the start and one silent in the middle of the pack both ended after the 5 seconds given, and no thread stayed
```

```text
Every redirect means that the repository moved
```

```text
A host may redirect to its sign-in page
```

```text
Azure DevOps answers a caller without a token with 302 to a sign-in address on another host
```

```text
An unreadable card can be left out of the read, or be recognised by the ID in its header or its file name
```

```text
The refresh removes what a read does not name, and a header or a file name can hold a wrong ID
```

```text
File LH1-12-login.md with the header ID LH1-7: LH1-7 counts as there, LH1-12 is removed. In the model: mutants broken, anyId, wrongId and sharedId
```

```text
Started is the first time in a doing state, as the standard says
```

```text
Every other tracker here takes the last entry from outside
```

```text
to do, doing, to do, doing: the standard gives the first start, Azure DevOps through Lighthouse gives the second
```

```text
The list of trackers is only read to offer a new connection
```

```text
The edit page takes the sign-in methods of a stored connection from it
```

```text
EditConnection.tsx with withItsSignIns: a tracker that is not in the list has no methods, so the form shows no access choice and no sign-in fields
```

### Claims

#### C1

```text
A card that breaks a rule never becomes an item
```

```text
Wrong dates and forecasts, without anybody noticing
```

Card

```text
the text of one file and its workflow file
```

Card\.From

KanbanAsCodeConnector

```text
The item keeps its last good data and the card is reported
```

```text
The rules exist a second time in Python; M4 holds them together only for the shared example files
```

#### C2

```text
A token never leaves for another host
```

```text
Somebody else gets access to the repository
```

GitOverHttp

```text
a CardRepositoryAddress and a token
```

CardRepositoryAddress\.From

GitCardRepositoryReader

```text
The stand-in host behind a redirect receives no request
```

```text
A proxy set on the machine sees the connection, and the host itself may pass a token on
```

#### C3

```text
A hidden tracker cannot be connected, and a stored connection to it stays usable
```

```text
A user builds on a format that still changes, or cannot renew a token
```

IOfferedTrackers

```text
the server setting and the environment
```

OfferedTrackers

ConnectionChanges\, ConnectionValidationService\, TrackerFields\, WorkTrackingSystemConnectionsController

```text
The lists leave it out, checking a new one and creating are refused with a reason, and the edit page of a stored one shows its sign-in fields
```

```text
A database restored from a server that offers it brings its connections along; they keep working, as decided
```

#### C4

```text
A stored item is never removed because of a wrong or missing ID (M1)
```

```text
The item, its history and its place in a Delivery are lost
```

CardFolder

```text
the files of one complete read, the stored IDs and the listed states
```

CardFolder\.From

LeafItemDownload\, and FeatureDownload from S2

```text
After a refresh with a card in doubt every stored item is still there
```

```text
A card with another valid ID that no other file has, and a file name that does not show the old one, looks like a deleted and a new card; the old item is removed
```

### States

Admitted

```text
A complete read with unreadable cards
```

IUnreadableItemSource

Admitted

```text
A stored connection of a tracker that is no longer offered
```

IOfferedTrackers

Excluded

```text
A read with no cards at all counted as "everything is gone"
```

WorkflowFile

Excluded

```text
A network conversation that outlives its read
```

GitOverHttp

Unknown

```text
How a real token behaves on GitLab, Bitbucket and Azure DevOps, and how the library behaves on Windows, macOS and in the single-file build
```

S1 crafter\, through CI and a trial of the maintainer

Admitted

```text
A card whose ID is in doubt; it stops every removal of that refresh
```

CardFolder

### Models

Quint

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.qnt

##### Properties

nothingRemovedUnseen

Invariant

```text
No item is removed whose card was not seen to be gone or in a state that is not listed
```

LeafItemDownload\.FetchEverything

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

aFailureChangesNothing

Invariant

```text
A failed read changes no stored item
```

LeafItemSync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemSync\.cs

aGoneCardLosesItsItem

Invariant

```text
When every card can be told apart, the item of a card that is gone is removed
```

LeafItemSync\.RemoveItemsThatLeftTheQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemSync\.cs

##### Atoms

State

repository

ICardRepositoryReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ICardRepositoryReader\.cs

None.

State

stored

WorkItem rows of the unit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemSync\.cs

None.

Action

refreshReads

LeafItemDownload\.FetchEverything

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

```text
One read is one commit; the items are stored in one save
```

Action

refreshFails

KanbanAsCodeReadException

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

```text
The exception ends the refresh before the sync
```

Action

somebodyPushes

model\-only\: a push to the card repository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ICardRepositoryReader\.cs

```text
Between two refreshes
```

Constant

idIsKnown

CardFolder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolder\.cs

None.

##### Assumptions

```text
A unit has one refresh at a time; the update queue holds this today
```

```text
Three cards stand for any number, because the rule compares a card only with one other
```

```text
The ID a file name names is given; that the longest match counts is covered by the property test
```

##### Mutants

###### N5

```text
wrongId: the ID in a header is always taken as known, whatever the file name says
```

###### Kills

nothingRemovedUnseen

###### N6

```text
sharedId: an ID that two files have is known although the file name does not confirm it
```

###### Kills

nothingRemovedUnseen

###### N7

```text
broken: the IDs of unreadable cards are left out of what stays
```

###### Kills

nothingRemovedUnseen

###### N8

```text
anyId: a card in doubt no longer keeps everything that is stored
```

###### Kills

nothingRemovedUnseen

###### N9

```text
fails: a failed read stores an empty answer
```

###### Kills

aFailureChangesNothing

###### N10

```text
keepall: everything stored is always kept
```

###### Kills

aGoneCardLosesItsItem

### Closure

```text
Items a refresh may remove
```

Safety

Pass

DesignedNotBuilt

```text
The three invariants hold in the model up to 4 steps, with wrong, missing and shared IDs; each of the six mutants fails
```

##### Evidence

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.results\.txt

```text
The token stays with its host
```

Safety

Pass

DesignedNotBuilt

```text
Redirects are never followed, so there is no second host; tried on Linux against a stand-in host
```

##### Evidence

None.

```text
A unit shows its cards
```

Inhabitation

Pass

DesignedNotBuilt

```text
An open repository, one with a token and our public one on GitHub were read through the planned transport on Linux
```

##### Evidence

None.

```text
From the connection form to the items of a unit
```

PublicReachability

Pass

DesignedNotBuilt

```text
Form -> ConnectionChanges.Create -> IConnectionStore; picker -> ConnectionBoards -> KanbanAsCodeConnector; refresh -> LeafItemDownload -> IUnreadableItemSource -> KanbanAsCodeConnector; each start exists today
```

##### Evidence

None.

```text
A read ends
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim in the model: a read is one attempt under one deadline and waits for no other actor. The deadline ended both silent servers in the trial
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
The host answers and in time: it is silent, slow or down
```

```text
the last good items
```

```text
the refresh is shown as failed with the reason
```

```text
a removed item or a read that never ends
```

```text
the next refresh tries again
```

GitCardRepositoryReader

#### Y2

Stressor

```text
People write valid cards: a header is broken or an ID is used twice
```

```text
the stored item and its place in a Delivery
```

```text
old data for that card, and no removal at all while an ID is in doubt
```

```text
the item disappears
```

```text
S3 names the cards in the refresh history; until then only the log does
```

CardFolder

#### Y3

Stressor

```text
The repository stays small: attachments or code make it large
```

```text
the other connections
```

```text
the read is refused and names the limit
```

```text
the disk fills
```

```text
a branch of its own for the cards; S5 for a local copy
```

GitCardRepositoryReader

#### Y4

Stressor

```text
The standard stays as it is: a rule changes before v1
```

```text
connections of other trackers
```

```text
cards are reported as unreadable until Lighthouse follows
```

```text
cards are read with the wrong meaning
```

```text
the tracker is hidden and the example files show the difference
```

Card

#### Y5

SinglePointOfFailure

```text
One native library reads every repository
```

```text
every other tracker
```

```text
this tracker cannot be used on a platform where the library does not load
```

```text
the server does not start
```

```text
the library is loaded at the first read, not at start; CI covers the shipped platforms
```

S1 crafter

#### Y6

Bypass

```text
A new list of trackers is added that does not ask IOfferedTrackers
```

```text
creating stays refused
```

```text
the tracker is named in one more list
```

```text
a connection is created while hidden
```

```text
ConnectionChanges.Create is the only way in and has its own test
```

ConnectionChanges

#### Y7

Stressor

```text
Second set, card author: a header gets the ID of another card, or a file is copied (walkthrough, not executed)
```

```text
every stored item
```

```text
nothing is removed until the card is corrected
```

```text
the item of the other card disappears
```

```text
an ID that changes together with its file name looks like a new card
```

CardFolder

#### Y8

Stressor

```text
Second set, operator: the setting is switched off while a connection is stored, and its token runs out (walkthrough, not executed)
```

```text
refresh, check and edit of that connection
```

```text
no new connection can be made
```

```text
the edit page has no field for the token
```

```text
none; EditConnection.hiddenTracker.test.tsx
```

EditConnectionPage

#### Y9

Stressor

```text
Second set, card author: an old commit is pushed over the branch (walkthrough, not executed)
```

```text
items whose cards are in that commit
```

```text
items of newer cards are removed, because the read is complete and they are gone
```

```text
a half read of old and new
```

```text
they come back with their dates at the next push, without their place in a Delivery
```

KanbanAsCodeConnector

#### Y10

Stressor

```text
Second set, git host: a redirect carries a secret of the host in its address (walkthrough, not executed)
```

```text
the secret
```

```text
the message names host and path only
```

```text
the query in a message or log
```

```text
a secret in the path itself would be shown
```

GitOverHttp

#### Y11

Stressor

```text
Second set, card author: the workflow file is moved or renamed (walkthrough, not executed)
```

```text
the last good items
```

```text
the refresh fails and names the path
```

```text
an empty unit
```

```text
the unit needs the new path
```

KanbanAsCodeConnector

### Architectural tests

#### T1

```text
The Domain of Tracker integration, Domain/Cards included, reaches only the kernel and the base library, and Work Items and Organisation set-up reach the new types through Contracts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
The connector and its helpers stand in the connectors folder of their tracker, and every type of the module is named
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationConnectorsLayoutArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TrackerIntegrationConnectorsLayoutArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T3

```text
The committed schema, from which the browser gets its types, is the one the code builds
```

Lighthouse\.Frontend\/schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/Tracker\.cs

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

```text
The built schema equals the committed file
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T4

```text
Cards and workflow files mean the same to the checker of the standard and to Lighthouse (M4)
```

The Kanban as Code file format

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestData\/kanban\-as\-code\/source\.txt

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/Card\.cs

```text
Every valid example is readable and every file named in expected.txt is refused
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CheckerExampleFilesTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~CheckerExampleFilesTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystems\.cs

Extend

```text
The new tracker, last because the number is stored
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/Tracker\.cs

Extend

```text
The schema value and its two switches
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs

Extend

```text
Leaf place only in S1
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOfferedTrackers\.cs

Create

```text
Which trackers this server offers; no owner exists, both lists read the enum
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OfferedTrackers\.cs

Create

```text
Reads the setting and the environment
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

Create

```text
One answer with items and unreadable cards; IIncrementalSource answers another question, what moved
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LeafItemRead\.cs

Create

```text
The answer of one read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UnreadableItem\.cs

Create

```text
An ID if there is one, and the reason
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Create

```text
Names of address, branch and token, beside the names of CSV
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/Card\.cs

Create

```text
Refuses an invalid card
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardMove\.cs

Create

```text
State and time of one entry
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardState\.cs

Create

```text
ID, name and category of a state
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/UnreadableCard\.cs

Create

```text
What the rules refused, with its reason
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs

Create

```text
States and card folders; owns which files are its cards
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Create

```text
The connector; CsvWorkTrackingConnector is the pattern for a tracker read from files
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ICardRepositoryReader\.cs

Create

```text
Driven port, so tests need no network
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryAddress\.cs

Create

```text
Refuses an address the token may not go to
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryFiles\.cs

Create

```text
The text files of one commit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

Create

```text
Folder, limits and the library
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitOverHttp\.cs

Create

```text
The library talks through HttpClient
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardHeaderReader\.cs

Create

```text
YAML header to text values
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

Create

```text
As ServiceNowReadException
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingConnectorFactory\.cs

Extend

```text
One entry
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Extend

```text
One entry with the options
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodKeys\.cs

Extend

```text
Two ways in
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Extend

```text
Fields of the two ways in, with the address marked
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs

Extend

```text
Lists the offered trackers
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Lists the offered trackers and answers the new refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataRetrievalSchemaDto\.cs

Extend

```text
A picker and no item types, as Linear
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs

Extend

```text
None
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Extend

```text
The tracker uses no item types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs

Extend

```text
Refuses to create a tracker that is not offered
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs

Extend

```text
The refusal as a named outcome
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs

Extend

```text
Says the refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

Extend

```text
Keeps unreadable cards on the tracker
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Extend

```text
LibGit2Sharp and YamlDotNet
```

NOTICE

Extend

```text
Names the native git library and its license
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
The tracker enum of REST
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The enum value
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

```text
The tracker and its two ways in
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts

Extend

```text
Kanban as Code (git Repo)
```

Lighthouse\.Frontend\/src\/models\/Common\/DataRetrievalSchemaDefaults\.ts

Extend

```text
As the backend entry
```

Lighthouse\.Frontend\/src\/models\/DataRetrievalWizard\/DataRetrievalWizard\.ts

Extend

```text
The noun of the picker belongs to the entry
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts

Extend

```text
The entry Select Workflow
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx

Extend

```text
Takes the noun as given
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

```text
No longer decides the noun
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx

Extend

```text
No longer decides the noun
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

Extend

```text
No item types; the word Access; which trackers have additional fields
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Extend

```text
Shows the word the rules give
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx

Extend

```text
Asks the rules whether the tracker has additional fields
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Extend

```text
Shows the name of the tracker, not its code name
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

```text
Two entries
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

```text
Says nothing for this tracker
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Extend

```text
Sends no event for it
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Glossary and context map
```

ARCHITECTURE\.md

Extend

```text
Row 1 of the module table
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/TrackerNames\.cs

Create

```text
Moved out of Tracker.cs unchanged; the enum and its mapping are two types
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolder\.cs

Create

```text
All cards of one read; which IDs are known and which stored items stay. No owner exists: LeafItemSync only compares two sets
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

Extend

```text
The sign-in methods of a stored connection, from AuthenticationMethodSchema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs

Extend

```text
Refuses to check a connection that is not stored when its tracker is not offered
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

Extend

```text
Asks for the sign-in methods
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsItsCardsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AUnitShowsItsCardsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Acceptance.KanbanAsCode|FullyQualifiedName~Connectors.KanbanAsCode|FullyQualifiedName~Domain.Cards|FullyQualifiedName~WhatARefreshKeepsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/pages/Connections src/components/DataRetrievalWizards src/components/Common/Connection
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReaderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CheckerExampleFilesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/CardDatesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatARefreshKeepsTest\.cs

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.hiddenTracker\.test\.tsx

None.

None.

#### Public oracle

```text
With the setting on, create a connection to a card repository, ask for its workflow files, let a leaf unit read one and refresh it. Type a path that does not exist and one of a file that is no workflow file. Then, each followed by a refresh: break a card, take the ID from another, give a card the ID of another one, empty the folder, make the host silent, refuse access and redirect. Delete a card and move one to a state the unit does not list. Switch the setting off, list the trackers, check and create one more, and open, check and refresh the stored one.
```

```text
The written-out items with state, started, closed, age and cycle time, and the metrics the leaf unit answers from them. Each wrong path gets its own plain message. After each break the stored items are the same, and a failed refresh names the reason. The host behind the redirect saw no request, and no log line holds the token. The deleted card and the one in the unlisted state leave the unit. With the setting off the lists leave the tracker out, checking and creating a new connection are refused, and the stored connection answers its sign-in methods, checks and refreshes.
```

```text
An item that disappears after a broken card, a wrong ID or a failed read; "no cards" for a wrong path; a request with a token at the second host; a read that lasts longer than its limit; the tracker in a list while the setting is off; a stored connection without its sign-in methods.
```

##### Promises

P1

P2

P3

P4

P5

#### Prefactoring

```text
Per file. Tracker.cs: split now, TrackerNames moves to TrackerNames.cs. CreateWizardShell.tsx and GeneralSettingsComponent.tsx: the noun of the picker moves to the entry in DataRetrievalWizardRegistry.ts. TrackerFields.cs and WorkTrackingSystemConnectionsController.cs: the list of trackers moves behind IOfferedTrackers, which first answers all of them. AdditionalFieldsEditor.tsx: the rule which trackers have additional fields moves to connectionFormRules.ts. No move: ConnectionChangeOutcome.cs and LevelReach.cs hold variants of one sum type, LeafItemDownload.cs a record nested in its class, and every other backend file this slice extends one type. WorkTrackingSystemConnection.ts holds several types and is not split: about every screen imports it, and one more tracker does not get easier.
```

```text
Every word on the screen, and the same trackers in the same order over GraphQL and REST
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/DataRetrievalWizards src/components/Common/CreateWizards src/components/Common/BaseSettings src/pages/Settings/Connections
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest|FullyQualifiedName~CreatingCheckingAndEditingConnectionsOverGraphQlTest|FullyQualifiedName~Tests.Architecture)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

WorkTrackingSystems

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystems\.cs\:3

Extend

```text
The new tracker, last because the number is stored
```

Tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/Tracker\.cs\:6

Extend

```text
The schema value and its two switches
```

LevelReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs\:10

Extend

```text
Leaf place only in S1
```

IOfferedTrackers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOfferedTrackers\.cs

CreateNew

```text
Which trackers this server offers; no owner exists, both lists read the enum
```

OfferedTrackers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OfferedTrackers\.cs

CreateNew

```text
Reads the setting and the environment
```

IUnreadableItemSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

CreateNew

```text
One answer with items and unreadable cards; IIncrementalSource answers another question, what moved
```

LeafItemRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LeafItemRead\.cs

CreateNew

```text
The answer of one read
```

UnreadableItem

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UnreadableItem\.cs

CreateNew

```text
An ID if there is one, and the reason
```

CardRepositoryOptionNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

CreateNew

```text
Names of address, branch and token, beside the names of CSV
```

Card

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/Card\.cs

CreateNew

```text
Refuses an invalid card
```

CardMove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardMove\.cs

CreateNew

```text
State and time of one entry
```

CardState

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardState\.cs

CreateNew

```text
ID, name and category of a state
```

UnreadableCard

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/UnreadableCard\.cs

CreateNew

```text
What the rules refused, with its reason
```

WorkflowFile

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs

CreateNew

```text
States and card folders; owns which files are its cards
```

KanbanAsCodeConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

CreateNew

```text
The connector; CsvWorkTrackingConnector is the pattern for a tracker read from files
```

ICardRepositoryReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ICardRepositoryReader\.cs

CreateNew

```text
Driven port, so tests need no network
```

CardRepositoryAddress

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryAddress\.cs

CreateNew

```text
Refuses an address the token may not go to
```

CardRepositoryFiles

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryFiles\.cs

CreateNew

```text
The text files of one commit
```

GitCardRepositoryReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

CreateNew

```text
Folder, limits and the library
```

GitOverHttp

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitOverHttp\.cs

CreateNew

```text
The library talks through HttpClient
```

CardHeaderReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardHeaderReader\.cs

CreateNew

```text
YAML header to text values
```

KanbanAsCodeReadException

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

CreateNew

```text
As ServiceNowReadException
```

WorkTrackingConnectorFactory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingConnectorFactory\.cs\:9

Extend

```text
One entry
```

WorkTrackingSystemFactory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs\:10

Extend

```text
One entry with the options
```

AuthenticationMethodKeys

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodKeys\.cs\:4

Extend

```text
Two ways in
```

AuthenticationMethodSchema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs\:14

Extend

```text
Fields of the two ways in, with the address marked
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:24

Extend

```text
Registration
```

TrackerFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs\:11

Extend

```text
Lists the offered trackers
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:24

Extend

```text
Lists the offered trackers and answers the new refusal
```

DataRetrievalSchemaDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataRetrievalSchemaDto\.cs\:5

Extend

```text
A picker and no item types, as Linear
```

ProposedItemTypes

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs\:9

Extend

```text
None
```

ConnectionMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs\:10

Extend

```text
The tracker uses no item types
```

ConnectionChanges

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs\:7

Extend

```text
Refuses to create a tracker that is not offered
```

ConnectionChangeOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs\:7

Extend

```text
The refusal as a named outcome
```

ConnectionChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs\:15

Extend

```text
Says the refusal
```

LeafItemDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs\:8

Extend

```text
Keeps unreadable cards on the tracker
```

PackageReference

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:32

Extend

```text
LibGit2Sharp and YamlDotNet
```

Lighthouse

NOTICE\:1

Extend

```text
Names the native git library and its license
```

WorkTrackingSystems

Lighthouse\.Backend\/openapi\/v1\.json\:4254

Extend

```text
The tracker enum of REST
```

Tracker

Lighthouse\.Frontend\/schema\.graphql\:1404

Extend

```text
The enum value
```

WorkTrackingSystemType

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts\:6

Extend

```text
The tracker and its two ways in
```

nameOfTracker

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts\:4

Extend

```text
Kanban as Code (git Repo)
```

teamSchemas

Lighthouse\.Frontend\/src\/models\/Common\/DataRetrievalSchemaDefaults\.ts\:23

Extend

```text
As the backend entry
```

IDataRetrievalWizard

Lighthouse\.Frontend\/src\/models\/DataRetrievalWizard\/DataRetrievalWizard\.ts\:6

Extend

```text
The noun of the picker belongs to the entry
```

dataRetrievalWizards

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts\:12

Extend

```text
The entry Select Workflow
```

BoardWizard

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx\:29

Extend

```text
Takes the noun as given
```

CreateWizardShell

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:113

Extend

```text
No longer decides the noun
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:46

Extend

```text
No longer decides the noun
```

TRACKERS\_WITHOUT\_ITEM\_TYPES

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:85

Extend

```text
No item types; the word Access; which trackers have additional fields
```

ConnectionAuthSection

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx\:32

Extend

```text
Shows the word the rules give
```

AdditionalFieldsEditor

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx\:36

Extend

```text
Asks the rules whether the tracker has additional fields
```

ConnectionMappingPanel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:30

Extend

```text
Shows the name of the tracker, not its code name
```

TYPE\_OF\_TRACKER

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts\:61

Extend

```text
Two entries
```

asSomethingWeDisclose

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:50

Extend

```text
Says nothing for this tracker
```

usageDataWorkTrackingSystemFor

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:90

Extend

```text
Sends no event for it
```

Tracker integration

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:18

Extend

```text
Glossary and context map
```

Tracker integration

ARCHITECTURE\.md\:98

Extend

```text
Row 1 of the module table
```

TrackerNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/TrackerNames\.cs

CreateNew

```text
Moved out of Tracker.cs unchanged; the enum and its mapping are two types
```

CardFolder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolder\.cs

CreateNew

```text
All cards of one read; which IDs are known and which stored items stay. No owner exists: LeafItemSync only compares two sets
```

ConnectionSignIn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs\:8

Extend

```text
The sign-in methods of a stored connection, from AuthenticationMethodSchema
```

ConnectionValidationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs\:7

Extend

```text
Refuses to check a connection that is not stored when its tracker is not offered
```

connectionQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts\:3

Extend

```text
Asks for the sign-in methods
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystems\.cs

Changed

```text
The new tracker, last because the number is stored
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/Tracker\.cs

Changed

```text
The schema value and its two switches
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs

Changed

```text
Leaf place only in S1
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IOfferedTrackers\.cs

Changed

```text
Which trackers this server offers; no owner exists, both lists read the enum
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OfferedTrackers\.cs

Changed

```text
Reads the setting and the environment
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

Changed

```text
One answer with items and unreadable cards; IIncrementalSource answers another question, what moved
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LeafItemRead\.cs

Changed

```text
The answer of one read
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UnreadableItem\.cs

Changed

```text
An ID if there is one, and the reason
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Changed

```text
Names of address, branch and token, beside the names of CSV
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/Card\.cs

Changed

```text
Refuses an invalid card
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardMove\.cs

Changed

```text
State and time of one entry
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardState\.cs

Changed

```text
ID, name and category of a state
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/UnreadableCard\.cs

Changed

```text
What the rules refused, with its reason
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs

Changed

```text
States and card folders; owns which files are its cards
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Changed

```text
The connector; CsvWorkTrackingConnector is the pattern for a tracker read from files
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ICardRepositoryReader\.cs

Changed

```text
Driven port, so tests need no network
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryAddress\.cs

Changed

```text
Refuses an address the token may not go to
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryFiles\.cs

Changed

```text
The text files of one commit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

Changed

```text
Folder, limits and the library
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitOverHttp\.cs

Changed

```text
The library talks through HttpClient
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardHeaderReader\.cs

Changed

```text
YAML header to text values
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

Changed

```text
As ServiceNowReadException
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingConnectorFactory\.cs

Changed

```text
One entry
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Changed

```text
One entry with the options
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodKeys\.cs

Changed

```text
Two ways in
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Changed

```text
Fields of the two ways in, with the address marked
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Registration
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs

Changed

```text
Lists the offered trackers
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Changed

```text
Lists the offered trackers and answers the new refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DataRetrievalSchemaDto\.cs

Changed

```text
A picker and no item types, as Linear
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ProposedItemTypes\.cs

Changed

```text
None
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Mapping\/ConnectionMapping\.cs

Changed

```text
The tracker uses no item types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs

Changed

```text
Refuses to create a tracker that is not offered
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs

Changed

```text
The refusal as a named outcome
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs

Changed

```text
Says the refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

Changed

```text
Keeps unreadable cards on the tracker
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Changed

```text
LibGit2Sharp and YamlDotNet
```

source

NOTICE

Changed

```text
Names the native git library and its license
```

source

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
The tracker enum of REST
```

source

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The enum value
```

source

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Changed

```text
The tracker and its two ways in
```

source

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts

Changed

```text
Kanban as Code (git Repo)
```

source

Lighthouse\.Frontend\/src\/models\/Common\/DataRetrievalSchemaDefaults\.ts

Changed

```text
As the backend entry
```

source

Lighthouse\.Frontend\/src\/models\/DataRetrievalWizard\/DataRetrievalWizard\.ts

Changed

```text
The noun of the picker belongs to the entry
```

source

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts

Changed

```text
The entry Select Workflow
```

source

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx

Changed

```text
Takes the noun as given
```

source

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Changed

```text
No longer decides the noun
```

source

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx

Changed

```text
No longer decides the noun
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

Changed

```text
No item types; the word Access; which trackers have additional fields
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Changed

```text
Shows the word the rules give
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.tsx

Changed

```text
Asks the rules whether the tracker has additional fields
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Changed

```text
Shows the name of the tracker, not its code name
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Changed

```text
Two entries
```

source

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Changed

```text
Says nothing for this tracker
```

source

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Changed

```text
Sends no event for it
```

source

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Changed

```text
Glossary and context map
```

source

ARCHITECTURE\.md

Changed

```text
Row 1 of the module table
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Changed

```text
Compares the list with the length of the enum; expects the offered trackers instead
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
Names every type of the module; gets the new ones
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs

Changed

```text
Runs over every tracker; gets a row
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchemaTest\.cs

Changed

```text
Runs over every tracker; gets a row
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/SupportedConnectionDefaults\.cs

UnchangedCompatible

```text
Answers none for a tracker it does not name
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoards\.cs

UnchangedCompatible

```text
Asks the connector whether it has boards
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemSync\.cs

UnchangedCompatible

```text
Removes what is not in the set it is given; the set changes, not the rule
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataWorkTrackingSystem\.cs

UnchangedCompatible

```text
Not extended while the tracker is hidden
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/TrackerNames\.cs

Changed

```text
Moved out of Tracker.cs unchanged; the enum and its mapping are two types
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardFolder\.cs

Changed

```text
All cards of one read; which IDs are known and which stored items stay. No owner exists: LeafItemSync only compares two sets
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

Changed

```text
The sign-in methods of a stored connection, from AuthenticationMethodSchema
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs

Changed

```text
Refuses to check a connection that is not stored when its tracker is not offered
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

Changed

```text
Asks for the sign-in methods
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/SupportedConnectionDefaultsTest\.cs

Changed

```text
Runs over every tracker; the new one supports none
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

Changed

```text
Counts the trackers in the list; expects the offered ones, and the methods on a connection
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

Changed

```text
Compares with the committed schema, which changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/HighestFillablePlaceDtoTest\.cs

Changed

```text
Runs over every tracker; gets a row
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

Changed

```text
Runs over every tracker; gets a row
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
Names the types of Contracts; gets the new ones
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AdditionalFieldsEditor\.test\.tsx

Changed

```text
Its rows about which trackers have additional fields move to connectionFormRules.test.ts
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.test\.ts

Changed

```text
Gets the tracker and the sign-in methods
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx

Changed

```text
The sign-in methods come with the connection
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx

Changed

```text
The same
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.refusedSave\.test\.tsx

Changed

```text
The same
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

Changed

```text
The same
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Changed

```text
The same
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

UnchangedCompatible

```text
Takes the methods from the connection it is given, as today; withItsSignIns in connectionFormRules.ts, which looked them up, goes away
```

source

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.ts

UnchangedCompatible

```text
Only names trackers to add when no connection fits; a hidden one must not be named
```

source

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts

UnchangedCompatible

```text
Offers the stored connections by their own highestPlace and does not read the list of trackers
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Extend

```text
Reads the level above and the parents from the same commit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs

Extend

```text
Every place
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

Extend

```text
The same answer for a level above
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UpperItemRead\.cs

Create

```text
The answer of one read of a level above
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs

Extend

```text
Keeps unreadable cards, as LeafItemDownload
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts

Extend

```text
The picker on a level above
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALevelAboveShowsItsCardsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ALevelAboveShowsItsCardsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~WhatALevelAboveKeepsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatALevelAboveKeepsTest\.cs

None.

None.

#### Public oracle

```text
Let a unit above read the workflow file of its level from the same repository, with cards below that name their parent, and refresh both.
```

```text
The items of the level above with their children, remaining work and a forecast; a card whose parent is not there counts for its unit only; an unreadable card keeps its item.
```

```text
A child without its parent although both are in the commit; an item of the level above that disappears because its card is broken.
```

##### Promises

P6

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

KanbanAsCodeConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

CreateNew

```text
Reads the level above and the parents from the same commit. The file is made in S1
```

LevelReach

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs\:10

Extend

```text
Every place
```

IUnreadableItemSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

CreateNew

```text
The same answer for a level above. The file is made in S1
```

UpperItemRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UpperItemRead\.cs

CreateNew

```text
The answer of one read of a level above
```

FeatureDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs\:8

Extend

```text
Keeps unreadable cards, as LeafItemDownload
```

dataRetrievalWizards

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts\:12

Extend

```text
The picker on a level above
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Changed

```text
Reads the level above and the parents from the same commit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/LevelReach\.cs

Changed

```text
Every place
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IUnreadableItemSource\.cs

Changed

```text
The same answer for a level above
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/UpperItemRead\.cs

Changed

```text
The answer of one read of a level above
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs

Changed

```text
Keeps unreadable cards, as LeafItemDownload
```

source

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/DataRetrievalWizardRegistry\.ts

Changed

```text
The picker on a level above
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
FeatureDownload already builds what is still on the tracker in one place, and the connector, its answer and the picker entry were made for this in S1; LevelReach holds variants of one sum type
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L7

```text
M1 for a level above: a refresh of an upper unit removes a stored item only under the conditions of M1. Tested in WhatALevelAboveKeepsTest.
```

Invariant

Application

FeatureDownload

###### Treatment

Broad

###### Generator

```text
Stored items and one read: per card its true ID, its state, and an ID or none in the header and in the file name; or a failure
```

0 to 8 cards\, 200 cases

fixed seeds\, printed on failure

###### Must include

```text
a header without a usable ID
```

```text
a header with the ID of another stored item
```

```text
one ID in two files
```

```text
an ID that is the beginning of another
```

```text
a failure with stored items
```

up to 3 refreshes in a row

```text
remove cards, then refreshes
```

```text
The expected set is worked out from the true IDs, which the code under test does not get
```

```text
FeatureDownload passes on only the items it read, not the ones that stay
```

###### Evidence

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.qnt

docs\/feature\/epic\-6427\-kanban\-as\-code\/f2\-git\-connector\/models\/keptItems\.results\.txt

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshFinding\.cs

Extend

```text
One new kind; the setting becomes optional
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshFindingsReporter\.cs

Extend

```text
Takes unreadable cards beside settings, with one log sentence
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

Extend

```text
Hands the unreadable cards over
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs

Extend

```text
Hands the unreadable cards over
```

Lighthouse\.Frontend\/src\/models\/SystemInfo\/RefreshLog\.ts

Extend

```text
The new kind and the optional setting
```

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.ts

Extend

```text
The sentence of the sketch
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheRefreshHistoryNamesUnreadableCardsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TheRefreshHistoryNamesUnreadableCardsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/pages/Settings/SystemInfo
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.test\.ts

None.

None.

#### Public oracle

```text
Refresh a unit with a card whose status differs from its last move and one without a title, and open the refresh history.
```

```text
"2 cards could not be read:" with each ID and its reason, for a leaf unit and a level above; no entry when every card is readable.
```

```text
A card that is missing from the sentence; a sentence that names a setting; an old entry without the new kind that no longer opens.
```

##### Promises

P7

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

RefreshFinding

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshFinding\.cs\:13

Extend

```text
One new kind; the setting becomes optional
```

RefreshFindingsReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshFindingsReporter\.cs\:5

Extend

```text
Takes unreadable cards beside settings, with one log sentence
```

LeafItemDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs\:8

Extend

```text
Hands the unreadable cards over
```

FeatureDownload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs\:8

Extend

```text
Hands the unreadable cards over
```

ParentSourceMatchedNothing

Lighthouse\.Frontend\/src\/models\/SystemInfo\/RefreshLog\.ts\:7

Extend

```text
The new kind and the optional setting
```

ParentSourceMatchedNothing

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.ts\:75

Extend

```text
The sentence of the sketch
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/RefreshFinding\.cs

Changed

```text
One new kind; the setting becomes optional
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/RefreshFindingsReporter\.cs

Changed

```text
Takes unreadable cards beside settings, with one log sentence
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/LeafItemDownload\.cs

Changed

```text
Hands the unreadable cards over
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/FeatureDownload\.cs

Changed

```text
Hands the unreadable cards over
```

source

Lighthouse\.Frontend\/src\/models\/SystemInfo\/RefreshLog\.ts

Changed

```text
The new kind and the optional setting
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshFindingSentences\.ts

Changed

```text
The sentence of the sketch
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
RefreshFinding.cs holds the record and its two enums. No move is made here: Jira, Azure DevOps and the reporter build the record, and splitting the file does not make the new kind easier; the other files hold one type each
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/TheSameNumbersAsAzureDevOpsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TheSameNumbersAsAzureDevOpsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Give the same moves of the same items once as Azure DevOps history and once as cards to two units with the same states, and refresh both.
```

```text
The same started and closed dates, cycle times, throughput and WIP for both, or a named reason for each item that differs.
```

```text
A difference without a reason; an item sent back to to do and started again with two start dates.
```

##### Promises

P8

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

reuse

```text
S4 compares and changes no product code; a difference found there is corrected in the slice that owns it
```

impact

```text
S4 compares and changes no product code; a difference found there is corrected in the slice that owns it
```

prefactoring

```text
S4 compares and changes no product code; a difference found there is corrected in the slice that owns it
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Extend

```text
The option
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Extend

```text
The option in both ways in
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

Extend

```text
Reads from the copy when there is one
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryCopies\.cs

Create

```text
The copies in the data folder: one refresh at a time, thrown away when the address or branch changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs

Extend

```text
The copy goes with the connection
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Extend

```text
The box of the sketch
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/ALocalCopyFetchesOnlyWhatIsNewTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ALocalCopyFetchesOnlyWhatIsNewTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
With the local copy on, refresh twice with one new commit in between; then damage the copy, change the branch, and delete the connection.
```

```text
The second refresh asks the host only for the new commit and shows the new card; a damaged copy is fetched again; after a change of branch and after deleting, no old copy is left. The token is in no file of the copy.
```

```text
The second refresh downloads everything again; an item of the old branch stays; a token in the copy.
```

##### Promises

P9

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

CardRepositoryOptionNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

CreateNew

```text
The option. The file is made in S1
```

AuthenticationMethodSchema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs\:14

Extend

```text
The option in both ways in
```

GitCardRepositoryReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

CreateNew

```text
Reads from the copy when there is one. The file is made in S1
```

CardRepositoryCopies

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryCopies\.cs

CreateNew

```text
The copies in the data folder: one refresh at a time, thrown away when the address or branch changes
```

ConnectionRemoval

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs\:6

Extend

```text
The copy goes with the connection
```

ConnectionAuthSection

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx\:32

Extend

```text
The box of the sketch
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Changed

```text
The option
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Changed

```text
The option in both ways in
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

Changed

```text
Reads from the copy when there is one
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryCopies\.cs

Changed

```text
The copies in the data folder: one refresh at a time, thrown away when the address or branch changes
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs

Changed

```text
The copy goes with the connection
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Changed

```text
The box of the sketch
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
GitCardRepositoryReader and the option names were written in S1 with one type per file; the other files get one entry each
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
