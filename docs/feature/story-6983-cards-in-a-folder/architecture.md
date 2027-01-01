# Architecture brief: story\-6983\-cards\-in\-a\-folder

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The design is docs/feature/epic-6427-kanban-as-code/f5-repository-in-a-folder/design.md, accepted by the maintainer on 2027-01-01. Its choice is ADR-309, docs/product/architecture/adr-309-cards-in-a-folder-are-read-as-plain-files.md: Lighthouse reads the Markdown files as they lie in the folder, without git. ADR-309 is Accepted and stays the one record of it; no second ADR is written beside it.
```

#### D2

```text
ICardFolderReader and its answer FolderAccess stand in TrackerIntegration/Application, not in Adapters as the design's table says. AllowedCardFolders, an application service, asks the port whether a folder can be read, and TrackerIntegrationModuleBoundariesArchUnitTest lets no new Application type reach Adapters. CardFolderReader in Adapters/Connectors/KanbanAsCode implements it and is the only class that touches the disk. The port gives the Domain type CardFile, and the connector puts the list into CardRepositoryFiles, so both ways in meet before the card handling as designed.
```

#### D3

```text
ICardFolderReader has two members. Task<FolderAccess> AccessTo(string folder, string allowedFolder, CancellationToken) says whether the folder can be read and whether a part below the allowed folder is a link. Task<IReadOnlyList<CardFile>> ReadAsync(string folder, CancellationToken) gives path and header of every Markdown file. FolderAccess is a sum type in one file: Readable, NotThere, NoRight, NotReached (the disk answers with an error), BehindALink with the path of the link.
```

#### D4

```text
AllowedCardFolders has List, Add, Remove and Judge(folder). Add and Judge answer AllowedFolderVerdict, a sum type in one file: Allowed with the folder after `..` is worked out, or Refused with the sentence for the user. It owns the comparison of paths and every sentence about one folder. It is registered scoped beside the connector. The paths are compared by whole parts, and without regard to upper and lower case on Windows only.
```

#### D5

```text
The constructor of KanbanAsCodeConnector becomes (ICardRepositoryReader repositories, ICardFolderReader folders, AllowedCardFolders allowedFolders, ICryptoService cryptoService). The way in of the connection, kanbanascode.folder, decides which reader is asked. Every read, also the check of a connection, the workflow picker and a refresh, asks AllowedCardFolders.Judge first.
```

#### D6

```text
IAllowedFolders in OrganisationSetup/Contracts reads and stores the list as Task<IReadOnlyList<string>> Read() and Task Store(IReadOnlyList<string> folders). AllowedFolders in OrganisationSetup/Application keeps it as JSON in one row of AppSettings through the existing IAppSettingStore, under the new key AppSettingKeys.AllowedCardFolders. No migration.
```

#### D7

```text
GraphQL, for System Admins only ([NeedsRight(RbacGuardRequirement.SystemAdmin)]): the query allowedCardFolders: [String!]!, and the mutations addAllowedCardFolder(folder: String!) and removeAllowedCardFolder(folder: String!). Both answer AllowedCardFoldersPayload with the list afterwards (folders) and refusal { message }. The classes are AllowedCardFoldersField, AllowedCardFolderChangeFields, AllowedCardFoldersPayload and AllowedCardFolderRefusal.
```

#### D8

```text
AuthenticationMethodKeys.KanbanAsCodeFolder is kanbanascode.folder, with the display name Folder and one field: key Folder (CardRepositoryOptionNames.Folder), required, no secret, IsAddress. Without IsAddress an edit that leaves the fields out would remove the folder. The form shows it last in the choice Access, after the two https ways.
```

#### D9

```text
In the Domain the branch becomes string?: null means a folder, empty means the default branch. With null, a branch named in `sources` is ignored instead of refused and the sentences say 'in this folder' where they said the branch or the repository. `repo` in `sources` and a path that leaves the folder stay refused.
```

#### D10

```text
The form stores one full path and takes it apart into the allowed folder and the rest. allowedFolderPath.ts does both and has its own tests. When two entries hold the path, the longer one is shown. A path with a drive letter or backslashes is a Windows path: it is put together with backslashes and compared without regard to case.
```

#### D11

```text
useAllowedCardFolders stands in src/hooks, like useTrackersFillingEveryLevel, because files in src/components may not import from src/modules. The settings list and the two fields both use it. A change puts the answered list into the query cache, so both show the same.
```

#### D12

```text
The two fields, AllowedFolderFields.tsx, are shown by ConnectionAuthSection.tsx and CreateConnectionWizard.tsx when the chosen way in has the field Folder. The list, AllowedFolders.tsx, stands below the connections in ConnectionsSettings.tsx, while the tracker is offered or the list has an entry. While neither is known to be true it shows nothing.
```

#### D13

```text
ItemListManager gets one optional property for the words of its input, so that the input can say 'Full path of a folder, for example /storage/repos' as in the confirmed sketch; today it can only say 'New {title}'. Every other user of it stays as it is. It empties the input when an entry is added, also when the server refuses the folder; the message then names the folder.
```

#### D14

```text
Tests: the oracle and every backend test run at the service port or below, with temporary folders; no web host and no container. Rows with links are skipped with a message where the system gives no right to make one. CreateConnectionWizard.test.tsx is not extended.
```

#### D15

```text
No formal model and no model checker: a read keeps no state, and what a refresh keeps is modelled in F2 (docs/feature/epic-6427-kanban-as-code/f2-git-connector/models) and does not change. The rules F5-M1 to F5-M5 are proved by tests. The maintainer accepted the design with this reason.
```

### Constraints

#### K1

```text
The tracker stays off in published builds (Preview:KanbanAsCode, D33): no docs page, screenshot, release note, website line or usage-data event in this slice.
```

#### K2

```text
Lighthouse only reads. Nothing is written into the folder, and nothing is kept in memory between reads. Files are opened so that others can go on writing and deleting them.
```

#### K3

```text
One read ends after 60 seconds, takes at most 1 MB of one file, and at most 200 MB by the count of F2 (ReadAllowance) for entries, paths and headers. A drive that hangs cannot be interrupted, so the read is given up after 60 seconds.
```

#### K4

```text
Only a new entry is checked when it is added; removing asks nothing (D72). Spaces around the path and the quotes of Windows' 'Copy as path' are dropped. An entry that is there already is not added twice.
```

#### K5

```text
The sentences of the design's table are confirmed word for word (D77), and so are the sketches and the name 'Kanban as Code (Folder or git)' (D78). The way of reading over https keeps its own sentences.
```

#### K6

```text
Everything works with the app alone: no setting, environment variable or file outside it is needed for a folder.
```

#### K7

```text
Links need a right on Windows, and the kind of disk errors differs by system, so Windows, macOS and network drives are covered only by the CI of those systems and by nobody's EXAMINE here.
```

#### K8

```text
Every new name speaks of units and levels or of folders, never of Team or Portfolio. The Lighthouse-Clients get nothing.
```

### Reuse

None.

### Impact

None.

### Agreement

GraphQL schema\: allowedCardFolders\, addAllowedCardFolder\, removeAllowedCardFolder

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderChangeFields\.cs

Producer

Migrated

```text
New fields only
```

GraphQL schema\: allowedCardFolders\, addAllowedCardFolder\, removeAllowedCardFolder

Lighthouse\.Frontend\/src\/modules\/connections\/folders\/allowedCardFoldersOperations\.ts

Consumer

Migrated

```text
The only consumer
```

Ways in and fields of a tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Producer

Migrated

```text
One more way in at the end
```

Ways in and fields of a tracker

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Consumer

Migrated

```text
Shows two fields for Folder
```

Ways in and fields of a tracker

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Consumer

Migrated

```text
Shows two fields for Folder
```

Ways in and fields of a tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Consumer

UnchangedCompatible

```text
REST lists the ways in from the same schema, without a list of its own
```

Name of the tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Producer

Migrated

```text
Kanban as Code (Folder or git)
```

Name of the tracker

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts

Consumer

Migrated

```text
The same name
```

Name of the tracker

Scripts\/examine\/card\-repositories\-show\.py

Consumer

Migrated

```text
Finds the button by this name
```

AppSettings row of the allowed folders

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AllowedFolders\.cs

Producer

Migrated

```text
A new key. An older version does not know it and leaves it alone
```

IAllowedFolders

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedCardFolders\.cs

Consumer

Migrated

```text
The only consumer in another context
```

### Not applicable

None.

### Boundaries

```text
The GraphQL fields for the allowed folders, ConnectionCheck and ConnectionChanges for the connection, ConnectionBoards for the workflow picker, and the unit refresh
```

#### Driven ports

```text
ICardFolderReader: a folder to whether it can be read, and to path and header of its Markdown files
```

```text
IAllowedFolders: the stored list
```

```text
ICardRepositoryReader: https, unchanged
```

```text
Adapters reach Application, Contracts and Domain of Tracker integration. Application reaches no adapter. Tracker integration reaches Organisation set-up through Contracts only. Domain/Cards reaches the kernel and the base library only
```

#### Failures

##### B1

```text
The entry is not a full path
```

Refusal

```text
Enter the full path of the folder, for example /storage/repos.
```

##### B2

```text
The folder is not there
```

Refusal

```text
There is no folder '…'. If Lighthouse runs in Docker, enter the path inside the container.
```

##### B3

```text
Lighthouse has no right to read the folder
```

Refusal

```text
Lighthouse has no right to read the folder '…'.
```

##### B4

```text
The disk answers with an error, or a folder below cannot be listed
```

Refusal

```text
The folder '…' could not be read. Check that its drive is connected. The stored items stay.
```

##### B5

```text
The folder is in no allowed folder, or no longer
```

Refusal

```text
Lighthouse may not read the folder '…'. A System Admin can allow it under Settings › System › Connections. The stored items stay.
```

##### B6

```text
A part below the allowed folder, down to the chosen one, is a link or a junction
```

Refusal

```text
The folder '…' is a link. Allow the folder it leads to instead.
```

##### B7

```text
No workflow file, or the file a unit names is not there
```

Refusal

```text
No workflow file found in this folder. / There is no file … in this folder. The stored items stay.
```

##### B8

```text
The read lasts longer than 60 seconds or needs more than 200 MB
```

Refusal

```text
Reading the folder took too long / needs too much memory, so Lighthouse stopped. Choose the folder that holds only the cards.
```

##### B9

```text
One file cannot be opened, is a link, is too large or has a broken header
```

Indeterminate

```text
It is reported as a card that cannot be read, and its item stays
```

##### B10

```text
The list of allowed folders cannot be loaded
```

Retry

```text
Could not load the allowed folders. with Retry, in the settings and in the form
```

### Observations

```text
The items of a unit after a refresh from a folder
```

items with state\, dates and parent\, as from https

```text
Whether the files came from a folder or over https
```

```text
The answer to a check, an entry or a refresh that fails
```

one sentence

```text
Which error the disk gave, beyond the kinds of the table
```

```text
The files of the folder before and after
```

paths\, bytes and times of change

```text
That a file was opened
```

### Equality

None.

### Constructors

None.

### Laws

#### L1

```text
No file outside the allowed folders is read (F5-M1)
```

Invariant

Application

AllowedCardFolders

##### Treatment

Finite

###### Cases

```text
the entry itself and a folder below it
```

```text
/repos-old beside /repos
```

```text
`..` that leaves the entry, and `..` that stays in it
```

```text
upper and lower case, different on Linux and the same on Windows
```

```text
a link below the entry, on the way to the chosen folder
```

```text
the entry itself is a link, which is allowed
```

```text
a linked folder and a linked .md below the chosen folder
```

```text
The kinds of path are few and each has its own row; the disk rows need real files
```

##### Evidence

None.

#### L2

```text
The same files give the same cards from a folder as over https (F5-M2)
```

Refinement

Adapter

KanbanAsCodeConnector

##### Treatment

Finite

###### Cases

```text
one set of files read both ways, with a branch named in `sources`, an unreadable card, a hidden file and a card number used twice
```

```text
Both ways meet before the card handling, so one rich set shows it
```

##### Evidence

None.

#### L3

```text
What cannot be read never looks like a deleted card, except a file that is really not there (F5-M3)
```

Invariant

Adapter

CardFolderReader

##### Treatment

Finite

###### Cases

```text
a file held by another program
```

```text
a linked .md
```

```text
a file over 1 MB
```

```text
a file gone between listing and reading counts as not there
```

```text
a folder below that cannot be listed ends the read
```

```text
Each way a file can fail is one row
```

##### Evidence

None.

#### L4

```text
Nothing in the folder changes (F5-M4)
```

Invariant

Adapter

CardFolderReader

##### Treatment

Finite

###### Cases

```text
the folder compared before and after a check, the picker and a refresh
```

```text
One comparison covers every file
```

##### Evidence

None.

#### L5

```text
An edit without fields never removes the folder (F5-M5)
```

Invariant

Application

AuthenticationMethodSchema

##### Treatment

Finite

###### Cases

```text
rename a connection with a folder through the API without its fields
```

```text
One row beside the other trackers' addresses
```

##### Evidence

None.

#### L6

```text
A path taken apart and put together again is the same path
```

RoundTrip

Application

allowedFolderPath

##### Treatment

Finite

###### Cases

```text
the entry itself
```

```text
a path inside it
```

```text
two entries that both hold it
```

```text
a Windows path
```

```text
a path no entry holds
```

```text
an entry that is a root
```

```text
A small function with few kinds of path
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
A folder that is not allowed is never read
```

```text
A wrong path shows headers of files nobody meant to show
```

AllowedCardFolders

```text
the stored path of a connection and the stored list
```

AllowedCardFolders\.Judge

KanbanAsCodeConnector

```text
The check and the refresh answer the sentence for a folder that is not allowed
```

```text
A System Admin can allow any folder; a folder swapped for a link between the check and the read is not seen
```

### States

Admitted

```text
A connection whose folder is no longer allowed: its refresh fails and its items stay
```

AllowedCardFolders

Admitted

```text
A refresh in the middle of a git pull misses cards; they come back at the next one (ADR-309)
```

CardFolderReader

Excluded

```text
A list entry that is not a full path, or twice in the list
```

AllowedCardFolders

Unknown

```text
Network drives, macOS and Windows junctions beyond what CI runs
```

CardFolderReader

### Models

None.

### Closure

```text
Files outside the allowed folders
```

Safety

Pass

DesignedNotBuilt

```text
Every read goes through AllowedCardFolders.Judge, and links below are not followed. Argued on paper and proved by tests in the slice; no checker was run, because a read keeps no state
```

##### Evidence

None.

```text
A unit shows the cards of a folder
```

Inhabitation

Pass

DesignedNotBuilt

```text
Entry in the list -> connection with the field Folder -> workflow file -> refresh; each step has a producer in this slice
```

##### Evidence

None.

```text
From the settings page to the items of a unit
```

PublicReachability

Pass

DesignedNotBuilt

```text
AllowedFolders.tsx -> addAllowedCardFolder -> AllowedCardFolders -> IAllowedFolders; form -> ConnectionChanges; refresh -> LeafItemDownload -> KanbanAsCodeConnector -> ICardFolderReader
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
No liveness model. The read has one limit of 60 seconds from the clock of the process and is given up when it passes, also when the drive does not answer
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
The drive is not connected
```

```text
The stored items
```

```text
The refresh fails with the reason
```

```text
Items removed
```

```text
The numbers get old and nothing says how old
```

CardFolderReader

#### Y2

Stressor

```text
The drive hangs
```

```text
Other refreshes and the web pages
```

```text
This read is given up after 60 seconds
```

```text
A refresh that never ends
```

```text
One thread waits until the drive answers
```

CardFolderReader

#### Y3

Stressor

```text
Two admins change the list at the same moment
```

```text
Every stored folder is one somebody allowed
```

```text
The change of one of them is lost and he sees it in the list he gets back
```

```text
A broken list
```

```text
One row without a version; a folder is allowed again by hand
```

AllowedFolders

#### Y4

Bypass

```text
A folder becomes a link after the check
```

```text
Nothing written
```

```text
Headers of Markdown files behind it are read once
```

```text
A folder read for good without a check
```

```text
The next read checks again
```

CardFolderReader

#### Y5

Bypass

```text
Sign-in is off, so everybody is System Admin
```

```text
The list keeps mistakes away
```

```text
Anybody allows a folder
```

```text
A claim that the list protects the server
```

```text
As the design says, only headers of Markdown files beside a workflow file are shown
```

AllowedCardFolders

### Architectural tests

#### T1

```text
The Application of Tracker integration reaches no adapter, and the module reaches Organisation set-up through Contracts only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
Every type of Tracker integration is named, and the new reader stands in the folder of its tracker
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationConnectorsLayoutArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TrackerIntegrationConnectorsLayoutArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T3

```text
IAllowedFolders is published by Organisation set-up and stands in its Contracts, and only listed fields name the rights of Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~OrganisationSetupPublishesItsContractsArchUnitTest|FullyQualifiedName~ContextContracts|FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest|FullyQualifiedName~AccessModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T4

```text
The committed schema, from which the frontend's types are made, is the schema the code builds
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderChangeFields\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The two texts are equal
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ICardFolderReader\.cs

Create

```text
Port: is the folder readable, and its Markdown files
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/FolderAccess\.cs

Create

```text
The answer whether a folder can be read, one sum type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedCardFolders\.cs

Create

```text
List, add, remove, and whether a folder is allowed
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedFolderVerdict\.cs

Create

```text
Allowed or refused with the sentence, one sum type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReader\.cs

Create

```text
The only class that touches the disk
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFoldersField\.cs

Create

```text
The query
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderChangeFields\.cs

Create

```text
Add and remove
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFoldersPayload\.cs

Create

```text
The list after a change, or the refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderRefusal\.cs

Create

```text
The sentence
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IAllowedFolders\.cs

Create

```text
Reads and stores the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AllowedFolders\.cs

Create

```text
One JSON row in AppSettings
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/AppSettingKeys\.cs

Extend

```text
The key of that row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Registration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Extend

```text
Picks the reader by the way in
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

Extend

```text
The sentences about a folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryReaderRegistration\.cs

Extend

```text
Registers the folder reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodKeys\.cs

Extend

```text
kanbanascode.folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Extend

```text
The way in Folder with its field as the address
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Extend

```text
The name of the tracker and the option Folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Extend

```text
The option name Folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs

Extend

```text
The branch can be absent
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFiles\.cs

Extend

```text
The branch can be absent; the sentences for a folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardSources\.cs

Extend

```text
Without a branch, a named one is ignored
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Registers AllowedCardFolders and the GraphQL fields
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Rewritten from the code
```

Lighthouse\.Frontend\/src\/modules\/connections\/folders\/allowedCardFoldersOperations\.ts

Create

```text
The query and the two changes
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Extend

```text
Three operations
```

Lighthouse\.Frontend\/src\/hooks\/useAllowedCardFolders\.ts

Create

```text
The list with loading, failed and ready, and the two changes
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/allowedFolderPath\.ts

Create

```text
Takes a path apart and puts it together
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.tsx

Create

```text
The two fields and their states
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Extend

```text
Shows the two fields for Folder
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

```text
Shows the two fields for Folder
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.tsx

Create

```text
The list with its states and messages
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Extend

```text
Shows the list below the connections
```

Lighthouse\.Frontend\/src\/components\/Common\/ItemListManager\/ItemListManager\.tsx

Extend

```text
Optional words for the input, as in the sketch
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts

Extend

```text
Kanban as Code (Folder or git)
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

```text
The key of the way in
```

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemCreateWizard\.ts

Extend

```text
The two fields, for the examine command
```

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemEditPage\.ts

Extend

```text
The two fields, for the examine command
```

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/SystemConnectionsPage\.ts

Extend

```text
The list of allowed folders, for the examine command
```

Scripts\/examine\/card\-repositories\-show\.py

Extend

```text
The new name of the tracker, and topics for a folder
```

Scripts\/examine\/graphql\-connections\-screen\.mjs

Extend

```text
The steps of those topics on the screen
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Card folder on disk and Allowed folder in the glossary
```

ARCHITECTURE\.md

Extend

```text
Section 4 names the folder
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AUnitShowsTheCardsOfAFolderTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Acceptance.KanbanAsCode|FullyQualifiedName~AllowedCardFoldersTest|FullyQualifiedName~CardFolderReaderTest|FullyQualifiedName~AllowedFoldersTest|FullyQualifiedName~Connectors.KanbanAsCode|FullyQualifiedName~Domain.Cards|FullyQualifiedName~AuthenticationMethodSchemaTest|FullyQualifiedName~WorkTrackingSystemFactoryTest|FullyQualifiedName~WorkTrackingSystemConnectionDtoTest|FullyQualifiedName~CreatingCheckingAndEditingConnectionsOverGraphQlTest|FullyQualifiedName~WhatARefreshKeepsTest|FullyQualifiedName~WhatALevelAboveKeepsTest|FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationConnectorsLayoutArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest|FullyQualifiedName~TrackerIntegrationApplicationLayoutArchUnitTest|FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest|FullyQualifiedName~OrganisationSetupPublishesItsContractsArchUnitTest|FullyQualifiedName~ContextContracts)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/components/Common/Connection src/components/Common/ItemListManager src/components/Common/ConnectionMapping src/pages/Settings/Connections src/pages/Connections src/modules/connections src/models/WorkTracking src/layerBoundaries.enforcement.test.ts
pnpm --dir Lighthouse.Frontend build
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AllowedCardFoldersTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReaderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/AllowedFoldersTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/CardRepositoriesAtThePortTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnectorTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFileTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFilesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchemaTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactoryTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatARefreshKeepsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatALevelAboveKeepsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationConnectorsLayoutArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/allowedFolderPath\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.folder\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/connections\/folders\/allowedCardFoldersOperations\.test\.ts

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.test\.ts

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.authenticationMethodKeys\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionMapping\/connectionMappingWords\.test\.ts

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
With the tracker offered and a temporary folder that has no git: a System Admin adds the folder through the GraphQL change, creates a connection with the way in Folder and a path inside it, asks for its workflow files and lets a unit read one and refresh. Then change, add and delete a card file without a commit and refresh after each. Read one set of files from the folder and over https, with a branch named in `sources`. Enter a path that is not full, missing, without the right to read, behind a link below the entry, outside with `..`, and beside the entry with the same beginning. Then, each followed by a refresh: take the folder away, take the right away, put a link in its place, and remove it from the list. Ask for the list and change it as somebody who is no System Admin.
```

```text
The written-out items with state and dates, and after each change the items as the files are now. The same items from the folder and over https. Each path that cannot be used is refused with its confirmed sentence, in the check, when it is added and at a refresh, and after a failed refresh the stored items are the same. No item comes from a linked file or a file outside. The folder has the same files with the same bytes afterwards. A rename without fields keeps the folder. Who is no System Admin is refused and the list stays.
```

```text
An item from a file outside the allowed folder or behind a link; /repos-old read because /repos is allowed; an item that disappears because its file could not be opened or the folder was gone; a changed file that shows only after a commit; a branch in `sources` that refuses a folder; a general message in place of the confirmed one; a changed or new file in the folder; a folder lost by a rename.
```

##### Promises

P1

P2

P3

P4

P5

P6

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

CardHeaderReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardHeaderReader\.cs\:13

Reuse

```text
Reads the header of a file, wherever it came from
```

RepositoryFile

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/RepositoryFile\.cs\:6

Reuse

```text
The text of one file, or why it has none
```

CardRepositoryFiles

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryFiles\.cs\:6

Reuse

```text
Both readers end in it
```

ReadAllowance

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/ReadAllowance\.cs\:9

Reuse

```text
Counts the 200 MB
```

CardRepositoryReadSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryReadSettings\.cs\:8

Reuse

```text
Holds the 60 seconds and the 200 MB
```

IAppSettingStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs\:5

Reuse

```text
Keeps the row of the list
```

WorkflowFiles

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFiles\.cs\:7

Extend

```text
The same rules, with a branch that can be absent
```

WorkflowFile

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs\:10

Extend

```text
The same rules, with a branch that can be absent
```

CardSources

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardSources\.cs\:4

Extend

```text
Without a branch, a named one is ignored
```

KanbanAsCodeConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs\:15

Extend

```text
One tracker, one connector
```

ItemListManager

Lighthouse\.Frontend\/src\/components\/Common\/ItemListManager\/ItemListManager\.tsx\:29

Extend

```text
Chips and an input are there; only its words are fixed
```

CouldNotLoad

Lighthouse\.Frontend\/src\/components\/Common\/CouldNotLoad\/CouldNotLoad\.tsx\:14

Reuse

```text
The failure look with Retry
```

connectionsTabPath

Lighthouse\.Frontend\/src\/models\/Settings\/settingsAreas\.ts\:242

Reuse

```text
Where Manage allowed folders leads
```

ICardFolderReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ICardFolderReader\.cs

CreateNew

```text
ICardRepositoryReader takes an address, a token and a branch, which a folder has not, and stands in Adapters, where Application may not reach
```

CardFolderReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReader\.cs

CreateNew

```text
GitCardRepositoryReader speaks the protocol of git; no class reads a folder of cards from disk
```

AllowedCardFolders

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedCardFolders\.cs

CreateNew

```text
Nothing decides today which folder of the machine may be read
```

IAllowedFolders

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IAllowedFolders\.cs

CreateNew

```text
IAppSettingService is about refresh settings and has many readers; a small contract of its own keeps the list with its one reader
```

AllowedCardFolderChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderChangeFields\.cs

CreateNew

```text
Follows the pattern of DeleteConnectionField, whose payload holds another answer
```

AllowedFolderFields

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.tsx

CreateNew

```text
The form builds one text box for each field today, and here one field is shown as two
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ICardFolderReader\.cs

Changed

```text
Port: is the folder readable, and its Markdown files
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/FolderAccess\.cs

Changed

```text
The answer whether a folder can be read, one sum type
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedCardFolders\.cs

Changed

```text
List, add, remove, and whether a folder is allowed
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AllowedFolderVerdict\.cs

Changed

```text
Allowed or refused with the sentence, one sum type
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardFolderReader\.cs

Changed

```text
The only class that touches the disk
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFoldersField\.cs

Changed

```text
The query
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderChangeFields\.cs

Changed

```text
Add and remove
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFoldersPayload\.cs

Changed

```text
The list after a change, or the refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/AllowedCardFolderRefusal\.cs

Changed

```text
The sentence
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IAllowedFolders\.cs

Changed

```text
Reads and stores the list
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/AllowedFolders\.cs

Changed

```text
One JSON row in AppSettings
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/AppSettingKeys\.cs

Changed

```text
The key of that row
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Registration
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnector\.cs

Changed

```text
Picks the reader by the way in
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeReadException\.cs

Changed

```text
The sentences about a folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/CardRepositoryReaderRegistration\.cs

Changed

```text
Registers the folder reader
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodKeys\.cs

Changed

```text
kanbanascode.folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchema\.cs

Changed

```text
The way in Folder with its field as the address
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Changed

```text
The name of the tracker and the option Folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/CardRepositoryOptionNames\.cs

Changed

```text
The option name Folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFile\.cs

Changed

```text
The branch can be absent
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFiles\.cs

Changed

```text
The branch can be absent; the sentences for a folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/Cards\/CardSources\.cs

Changed

```text
Without a branch, a named one is ignored
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Registers AllowedCardFolders and the GraphQL fields
```

contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Rewritten from the code
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/folders\/allowedCardFoldersOperations\.ts

Changed

```text
The query and the two changes
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
Three operations
```

source

Lighthouse\.Frontend\/src\/hooks\/useAllowedCardFolders\.ts

Changed

```text
The list with loading, failed and ready, and the two changes
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/allowedFolderPath\.ts

Changed

```text
Takes a path apart and puts it together
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/AllowedFolderFields\.tsx

Changed

```text
The two fields and their states
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ConnectionAuthSection\.tsx

Changed

```text
Shows the two fields for Folder
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Changed

```text
Shows the two fields for Folder
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/AllowedFolders\.tsx

Changed

```text
The list with its states and messages
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Changed

```text
Shows the list below the connections
```

source

Lighthouse\.Frontend\/src\/components\/Common\/ItemListManager\/ItemListManager\.tsx

Changed

```text
Optional words for the input, as in the sketch
```

source

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.ts

Changed

```text
Kanban as Code (Folder or git)
```

source

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Changed

```text
The key of the way in
```

source

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemCreateWizard\.ts

Changed

```text
The two fields, for the examine command
```

source

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/WorkTrackingSystemEditPage\.ts

Changed

```text
The two fields, for the examine command
```

source

Lighthouse\.EndToEndTests\/tests\/models\/settings\/WorkTrackingSystems\/SystemConnectionsPage\.ts

Changed

```text
The list of allowed folders, for the examine command
```

source

Scripts\/examine\/card\-repositories\-show\.py

Changed

```text
The new name of the tracker, and topics for a folder
```

source

Scripts\/examine\/graphql\-connections\-screen\.mjs

Changed

```text
The steps of those topics on the screen
```

documentation

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Changed

```text
Card folder on disk and Allowed folder in the glossary
```

documentation

ARCHITECTURE\.md

Changed

```text
Section 4 names the folder
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/CardRepositoriesAtThePortTest\.cs

Changed

```text
TheWayIn picks the only way without a token, and now there are two; it also registers the allowed folders
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AHiddenTrackerTest\.cs

Changed

```text
Lists the ways in, which are three now; one row picks the only way without a token
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/KanbanAsCodeConnectorTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFileTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Domain\/Cards\/WorkflowFilesTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/AuthenticationMethodSchemaTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactoryTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkTrackingSystemConnectionDtoTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

Changed

```text
A row: an edit without fields keeps the folder
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatARefreshKeepsTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WhatALevelAboveKeepsTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationConnectorsLayoutArchUnitTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
Lists the fields that name a right of Access; the design does not mention it
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Frontend\/src\/models\/WorkTracking\/nameOfTracker\.test\.ts

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.authenticationMethodKeys\.test\.ts

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionMapping\/connectionMappingWords\.test\.ts

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

Changed

```text
The new name, way in, type or constructor argument
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Changed

```text
The mock of the connections port gets the three operations
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/KanbanAsCode\/AConnectionToACardRepositoryTest\.cs

UnchangedCompatible

```text
Uses the kit, and the https sentences stay
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

UnchangedCompatible

```text
Compares a file that is rewritten; its own text stays
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

UnchangedCompatible

```text
Its lists of allowed edges must not grow
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationApplicationLayoutArchUnitTest\.cs

UnchangedCompatible

```text
Names the connector ports only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs

UnchangedCompatible

```text
Names the types that were moved; IAppSettingStore is not in it either
```

test

Lighthouse\.Frontend\/src\/tests\/mockConnectionList\.ts

UnchangedCompatible

```text
Built on the mock in MockApiServiceProvider.ts
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.list\.test\.tsx

UnchangedCompatible

```text
The mock offers no tracker and has no folder, so the list is not shown
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

UnchangedCompatible

```text
Hands the fields to ConnectionAuthSection
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

UnchangedCompatible

```text
Words, stages and placeholders go by tracker and field and fit the folder
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IAppSettingStore\.cs

UnchangedCompatible

```text
Find, add, update and save a row are there
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/AppSettingSeeder\.cs

UnchangedCompatible

```text
Removes only listed keys and numbers; the new row has neither
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/KanbanAsCode\/GitCardRepositoryReader\.cs

UnchangedCompatible

```text
Reading over https does not change
```

contract

Lighthouse\.Backend\/openapi\/v1\.json

UnchangedCompatible

```text
No REST shape changes
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Judged per file. Each backend file the slice extends (KanbanAsCodeConnector.cs, KanbanAsCodeReadException.cs, CardRepositoryReaderRegistration.cs, AuthenticationMethodKeys.cs, AuthenticationMethodSchema.cs, WorkTrackingSystemFactory.cs, CardRepositoryOptionNames.cs, WorkflowFile.cs, WorkflowFiles.cs, CardSources.cs, AppSettingKeys.cs and the two module files) holds one top-level type and already has a place for the addition, so nothing moves. The new files FolderAccess.cs and AllowedFolderVerdict.cs hold the variants of one sum type. ConnectionsApi.ts holds a port with its one implementation and stays, as the boundary check names that file. WorkTrackingSystemConnection.ts holds several types and is not split: about every screen imports it, and one more key does not get easier. ConnectionAuthSection.tsx, CreateConnectionWizard.tsx, ConnectionsSettings.tsx, ItemListManager.tsx and nameOfTracker.ts hold one component or function with its own properties; the new fields are a component of their own, so nothing in them has to move first.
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
