# Architecture brief: story\-6870\-b\-notes\-and\-connections

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The change moves writes and changes no behaviour: routes, answers, status codes, stored data, service lifetimes and the start-up order stay the same. Reason: the maintainer approved a behaviour-free Story.
```

#### D2

```text
Each slice makes the ownership rule red first: the acceptance designer deletes that slice's lines from WritersNotYetInAModule in WritesIntoAnotherContextsTable.cs, and OnlyTheOwnerWritesItsTablesArchUnitTest then names the writer that still sits outside its context. The behaviour pins are green before and after the move. Reason: a behaviour-free move has no behaviour that can be red; the structure is what changes. The list holds 10 lines today, 9 after S1 and 6 after S2.
```

#### D3

```text
No formal model is made and no decision record is added. Reason: the slices add no shared state, protocol, concurrency or new save, and the ownership decision itself already exists in ADR-292.
```

### Constraints

#### K1

```text
No ownership, module-boundary or repository list grows and no rule is loosened. API.DeliveriesController -> Delivery and the three unit-settings lines stay on purpose, each with its comment. The API key start-up writer is not touched.
```

#### K2

```text
Every new test must be able to fail for a real defect, shown once by a deliberate break that is then restored. New tests start no web host and no container. No feature ids or workflow tags in code; comments are rare, in plain words, and give only a reason the code cannot show. New names say unit and level, never the two level names of today.
```

#### K3

```text
Moves and edits are separate commits, and a moved file goes with git mv. dotnet build ends with zero warnings. Every dotnet test filter ends with the five live-tracker exclusions, and an OR group stands in parentheses in front of them. The project's test-writing skill wins over the general test rules.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryNoteCommands\.cs

Create

```text
finds, adds, edits and removes a note
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryNoteQueries\.cs

Create

```text
lists the notes of a Delivery
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryNoteStore\.cs

Create

```text
the port to the stored notes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Adapters\/Persistence\/DeliveryNoteStore\.cs

Create

```text
the port over the database context
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/PromisesModule\.cs

Extend

```text
registers the new types as scoped
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryNotesController\.cs

Extend

```text
calls Promises instead of the database context
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
the delivery-notes line goes; the acceptance designer deletes it first to show the red
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
new types and the new layer; the upstream pattern leaves out Promises' own adapters
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Extend

```text
the new types belong to Promises
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Extend

```text
only where its text on stored notes no longer matches
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Extend

```text
only where the new layer belongs in its lists
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteTextRefusalTest\.cs

Extend

```text
builds the controller with its new constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteAuthorshipTest\.cs

Extend

```text
builds the controller with its new constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNotesControllerTest\.cs

Extend

```text
new constructor, and what the deleted host rows still showed alone
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

```text
the note rows leave the web host
```

ARCHITECTURE\.md

Extend

```text
the Promises layers and the ownership text
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Promises now has Adapters and holds the note writes
```

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Extend

```text
state table and the list of what remains
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
The notes controller no longer takes the database context, so 47 stored types stop counting as reached by the web API
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNoteRefusalsCreateNoProfileTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryNoteRefusalsCreateNoProfileTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest|FullyQualifiedName~RepositoryLeakRatchetArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~API.DeliveryNote|FullyQualifiedName~ArchivedDeliveryWriteRefusalIntegrationTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~PromisesModuleBoundariesArchUnitTest|FullyQualifiedName~PromisesMembershipArchUnitTest|FullyQualifiedName~PromisesLayoutArchUnitTest|FullyQualifiedName~PromisesUnitTestPlacementTest|FullyQualifiedName~OrganisationSetupIsAnOpenHostArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

None.

None.

#### Public oracle

```text
Through the notes controller: edit and delete a note id that does not exist; add, edit and delete a note on an archived Delivery. Then run the ownership rule with the line API.DeliveryNotesController -> DeliveryNote deleted, and the check that no API type holds the database context.
```

```text
A missing note answers NotFound and an archived Delivery refuses as today; in every case GetOrCreateFromPrincipalAsync is never called and the stored notes stay as they were. Both structure checks pass with no new list line.
```

```text
Looking up the author before the note is found or before the archived check calls GetOrCreateFromPrincipalAsync and fails the row. Before the move, the ownership rule names API.DeliveryNotesController -> DeliveryNote and the context check names DeliveryNotesController.
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
A concrete, scoped DeliveryNoteCommands in the Application of Promises finds, adds, edits and removes a note. Its members: Find(deliveryId, noteId, token); Add(deliveryId, DeliveryNoteText, now, author id, author name, token); Edit(note, DeliveryNoteText, now, token); Remove(note, token). Find is separate from Edit and Remove, because the author lookup and the Forbid answer lie between them. The time comes in as a value. Reason: Promises may gain no new edge to the platform clock, and concrete scoped classes are already how this module registers its readers.
```

```text
IDeliveryNoteStore in the Application of Promises is the port, without an Entity Framework type in its signatures; DeliveryNoteStore in Modules/Promises/Adapters/Persistence implements it over LighthouseAppContext. Both are registered scoped in AddPromises and share the request's context, with tracked reads and one save per write, as today. Reason: the same shape as the note store of Reports, and the only place in Promises that may name the database context.
```

```text
A concrete, scoped DeliveryNoteQueries lists the notes of a Delivery through the same store: newest first by creation time and then by id. Reason: GetNotes reads the table through the context too, so without a home for this read the controller could not give up the context. The approved plan does not name this type.
```

```text
DeliveryNotesController keeps the rights checks, the archived check, the author lookup, the Forbid answer through MayBeChangedBy, the text value and the mapping to the answer. It takes neither LighthouseAppContext nor the store. The order stays as it is. Add: rights, archived, text, author, write. Edit: rights, archived, find, author, Forbid, text, write. Delete: rights, archived, find, author, Forbid, remove. Reason: GetOrCreateFromPrincipalAsync may create a user profile, so moving it in front of a refusal would store a profile that is not stored today.
```

```text
The rule on what Promises may reach upstream must mean another module's adapters, as its own text says. Its pattern today also matches Modules.Promises.Adapters, so the first Promises adapter would be named when PromisesModule registers it. The pattern leaves out Promises' own adapters. Its Application still may not reach them, through the rule on the layers below it, and its Domain may not either, through the Domain rule in PromisesLayoutArchUnitTest. The list EdgesOfTheModuleIntoUpstreamCode stays empty. Write the new pattern as a property, not a constant, so that the move laws do not read it as a rule pattern that needs a declaration.
```

```text
No API type may hold the database context: one new test in RepositoryLeakRatchetArchUnitTest scans the API namespace for LighthouseAppContext with an empty list. It names DeliveryNotesController before the move, which also shows that it can fail. Reason: no existing rule forbids this, and the notes controller is the only API type that does it. It is a row in an existing law, not a new law file. The controller stays on that file's repository list, because it still reads the Delivery through IDeliveryRepository.
```

##### Constraints

```text
The oracle file must need no change when the constructor changes: build the controller with ActivatorUtilities.CreateInstance over a ServiceCollection that holds AddPromises(), the in-memory context, IDeliveryRepository, IRbacAdministrationService, ICurrentUserProfileService and the test clock. Reason: a changed oracle file loses its approval.
```

```text
Delete the host rows AddNote_ArchivedDelivery, CorrectNote_, WithdrawNote_ and ReadNotes_ only once a controller-level test shows the same: refused with the same answer and storage unchanged, and reading still allowed. DeliveryNotesControllerTest and DeliveryNoteTextRefusalTest already show most of it. BeingRefusedBecauseItIsClosed_ReadsDifferently and the note assertion in TheSameChangeThatWasRefused_ use notes; keep their other claims. The rename, rule-based, features, unarchive and delete rows stay on the host, so the class stays on HostUsersStillToMove.
```

##### Reuse

DeliveryNote

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryNote\.cs\:3

Reuse

```text
Write, Edit and MayBeChangedBy already hold the note's rules; the new service adds none.
```

IReportNoteStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportNoteStore\.cs

CreateNew

```text
The pattern to copy, not the type to share: it stores the notes of a report, which are another context's table.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

contract_tests

```text
Controller and module ship together, and the notes routes and answers do not change.
```

prefactoring

```text
The slice is itself the behaviour-free move; the touched production files need no split first.
```

##### Boundaries

```text
DeliveryNotesController actions GetNotes, AddNote, EditNote and DeleteNote
```

###### Driven ports

```text
IDeliveryNoteStore, implemented by DeliveryNoteStore over LighthouseAppContext
```

```text
ICurrentUserProfileService, called by the controller in the same place as today
```

```text
API to Promises Application; Promises Adapters.Persistence to Promises Application and the database context; Promises Application to Models only
```

###### Failures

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

###### T1

```text
Only Promises writes delivery notes, and no API type holds the database context
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest|FullyQualifiedName~RepositoryLeakRatchetArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/MappingToANewFieldTest\.cs

Create

```text
the three moved claims, without a web host
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs

Extend

```text
ChangeSettings with the option merge
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
one call instead of its own writes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IWorkTrackingSystemFactory\.cs

Extend

```text
the demo connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs

Extend

```text
the demo connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs

Extend

```text
delegates the demo connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
three lines go; the acceptance designer deletes them first to show the red
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemConnectionTest\.cs

Extend

```text
the merge cases the controller tests do not cover
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactoryTest\.cs

Extend

```text
only what the demo pin does not already show
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/WriteBackMappingForNewAdditionalFieldIntegrationTest\.cs

Extend

```text
moves off the web host; the old file goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
one line fewer once the class has moved
```

ARCHITECTURE\.md

Extend

```text
only where its ownership text names these writers
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
only where its Tracker integration text names these writers
```

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Extend

```text
state table and the list of what remains
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryNotesControllerTest\.cs

Extend

```text
Three assertions on the notes of a Delivery get a failure message
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~ConnectionSaveOptionsTest|FullyQualifiedName~DemoDataFactoryTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~WorkTrackingSystemConnection|FullyQualifiedName~WorkTrackingSystemFactoryTest|FullyQualifiedName~WriteBackLicenseGateTest|FullyQualifiedName~MappingToANewFieldTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "(FullyQualifiedName~ConnectionSaveArchitectureTest|FullyQualifiedName~ConnectionPorts|FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

None.

None.

#### Public oracle

```text
Save a stored Jira connection with an option list that leaves out the stored secret; save with a plain option left out; create the demo connection. Then run the ownership rule with the connection-settings line and the two demo-connection lines deleted.
```

```text
The secret keeps its key and its stored value, and the plain option is gone. The demo connection has its name, its id 1886, its options including the state journey for the demo, and its story-points field. The ownership rule passes with six lines left.
```

```text
A merge that removes or blanks an unsent secret fails the new row; a demo connection without the id or the state-journey option fails the demo pin. Before the move, the ownership rule names WorkTrackingSystemConnectionController and DemoDataFactory as writers of the connection and its options.
```

##### Promises

P3

P4

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
WorkTrackingSystemConnection gets one method, ChangeSettings, beside ChangeAdditionalFields. It takes the sent name, the authentication method key and the sent options as WorkTrackingSystemConnectionOption values, and holds the merge that is a private helper of the controller today. Reason: the ownership rule counts the setters of Name and AuthenticationMethodKey, not the option merge; moving the options alone would leave the line in place.
```

```text
The merge keeps its meaning. A stored option that is not sent is removed, unless it is a secret, which stays with its value. Sent options are handled in order: an unknown key is added with key, value, secret and optional flag; a stored secret keeps its value when the sent value is null or empty; otherwise only the value is overwritten. A key sent twice finds the option added a moment before.
```

```text
WorkTrackingSystemConnectionController cleans each value with JiraSiteAddress.ForOption, using the tracker of the stored connection, builds the options and calls ChangeSettings once, in the place of today's writes: after the token check and RefusalOfWhatWasSent, before additional fields, mappings and defaults, with one Commit at the end. Reason: the Models may not reach into Tracker integration, where the address rule lives.
```

```text
IWorkTrackingSystemFactory gets CreateDemoConnection, which returns the whole demo connection: the default CSV connection with name, id 1886, the eight option values and the estimation field it is given. DemoDataFactory hands it the story-points field and only delegates. Reason: creation belongs to Tracker integration, while the field id is also used for the demo unit that estimates with it, so it keeps one owner in DemoDataFactory.
```

##### Constraints

```text
The oracle's new row must send a list without the stored secret and check that the secret keeps its VALUE. The existing row shows only that the key stays. Break it once by removing unsent secrets, and once by blanking them.
```

```text
The host class WriteBackMappingForNewAdditionalFieldIntegrationTest moves off the web host with its three claims: a new field and a mapping to it on an update, the same on a create, and an existing mapping moved to a new field; each ends on the stored field id, stored and answered. It needs a database that enforces foreign keys, which ServicePortHarness is, and both connection controllers built with ActivatorUtilities. If it proves expensive, keep it, say why, and leave its line in HostUsersStillToMove.
```

##### Reuse

ChangeAdditionalFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemConnection\.cs\:256

Extend

```text
The connection already changes its own additional fields; its settings and options belong beside it.
```

WorkTrackingSystemFactory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/WorkTrackingSystemFactory\.cs\:10

Extend

```text
It already creates the default connection and all its options for each tracker.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

contract_tests

```text
The connection routes and their data stay the same, and all callers ship together.
```

prefactoring

```text
The slice is itself the behaviour-free move. DemoDataFactory.cs also holds three small classes with demo names; the approved plan does not split them, and the slice only shortens one method there. The other touched production files hold one type each.
```

##### Boundaries

```text
WorkTrackingSystemConnectionController update action, and DemoDataFactory.CreateDemoWorkTrackingSystemConnection
```

###### Driven ports

```text
IConnectionSaveService, with one Commit as today
```

```text
API and demo data to the Application of Tracker integration and to Models; Models reach no module
```

###### Failures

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

###### T2

```text
Only Tracker integration and the connection itself write a connection and its options
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

## ADRs

None.
