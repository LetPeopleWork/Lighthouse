# Architecture brief: story\-6967\-connections\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Record of the accepted design in feature-delta.md, D1 to D15, checked against the code. One nwdes feature, five slices. The version check, the queue, the credentials and the connectors stay what they are. Types and members say unit, level, leaf unit, upper unit.
```

#### D2

```text
D1: a schema field can ask for a right that belongs to no unit, with [NeedsRight(RbacGuardRequirement)] in Access's Contracts. UnitAccessCheck asks IRbacAdministrationService.CanSatisfyRequirementAsync, as RbacGuard does. The schema does not build when the attribute names a right that needs a unit. connections, connection, connectionHealth and every mutation ask for SystemAdmin, connectionChoices for AnyScopedAdmin; trackers is marked [ChecksAccessItself] with its reason, as REST marks it signed-in only.
```

#### D3

```text
D2: the type Connection belongs to Tracker integration and stands on its key. Organisation set-up adds usedBy, additionalFields, writeBackMappings, defaults and supportedDefaults by type name, through IConnectionKey in Tracker integration's Contracts, which Connection and ConnectionChoice both carry. A payload of Organisation set-up that returns a connection holds only ConnectionKey; Tracker integration answers the rest through a loader. Same way as Forecasting adds to FlowItem.
```

#### D4

```text
D3: the connections to choose from are a type of their own, ConnectionChoice, without options, sign-in and usage. Tracker integration owns it; Organisation set-up adds the fields, the defaults and the supported defaults. A field that does not exist cannot be asked for.
```
Governed slices: S4

#### D5

```text
D4: create and edit take only what the app sends: name, tracker (create only), sign-in method, options (required) and the version (edit only, required). D4a: ConnectionToCheck takes an optional id, tracker, sign-in method and options; with an id the server reads the stored connection, fills in kept secrets, answers secret_required or sign_in_required after a new address, and checks the stored additional fields too.
```
Governed slices: S2

#### D6

```text
D5: the orchestration leaves the controllers first, without a change of behaviour. ConnectionChanges (create, edit) stands beside the connection save in Organisation set-up; ConnectionList, ConnectionRemoval and ConnectionBoards stand in Tracker integration's Application. REST and GraphQL both use them. The cleaning of a Jira address, twice in the controllers today, goes behind one port of Tracker integration.
```

#### D7

```text
D7 and D8: refusals the app can run into are reasons in the answer: IN_USE, CHANGED_MEANWHILE, SECRET_NEEDED, NOT_PREMIUM, NOT_ACCEPTED, FIELD_IN_USE, NO_BOARDS. A composed sentence comes along as message. The verdict of a tracker keeps its code as text, with message and technical details, because every connector extends that open set.
```

#### D8

```text
D9 and D10: checking a connection and testing its health are mutations. A field that waits for a tracker is marked [AsksTheTracker], and a request with such a field has no time limit of its own; the connection's own limit and the caller leaving still end it. Measured with HotChocolate 16.8.3: the library limit is 30 seconds, is one value for the whole schema and cannot be lifted for one request. So the fallback of risk 1 applies: Lighthouse sets the limit itself. A request step of our own in Platform/Host/GraphQlApi.cs, before the library's document cache, reads the mark from the fields asked for; the library limit is set out of the way (int.MaxValue milliseconds works, infinite becomes 100 ms). In the schema's own pipeline the in-process oracle sees it; the endpoint would be outside it. The step turns its own cancellation into the answer a timeout gives today, because the library reports it as a cancelled request (HC0049) instead of a timeout (HC0045).
```
Governed slices: S2, S3, S4, S5

#### D9

```text
The mark [AsksTheTracker] is read by a walk of its own: any marked field in the request counts, mutations included, before the request runs. GraphQlAnswerCompression reads [SafeToCompress] the other way: all fields must carry it, mutations never do, after the request ran.
```
Governed slices: S2

#### D10

```text
D13: connections, connectionChoices, trackers and connectionHealth are marked [SafeToCompress]; the options of a connection are not, because an option holds a text an admin typed beside the note that a secret is stored.
```

#### D11

```text
D15: the view model WorkTrackingSystemConnection stays until Story 6966 B; the new reads map to it. New code goes to src/modules/connections with one public entry, index.ts, a narrow port ConnectionsApi, askGraphQl and the generated types, as in src/modules/reports.
```

#### D12

```text
Checkers: no formal model. The slices bring no new state and no new concurrency; the check of the version is the existing one and is tested on REST. Records, closed enums, the committed schema and the generated TypeScript types carry the shapes; the rules have few cases, so listed rows test them and no property test is written. The maintainer accepted this with the design and may ask for a model. Not used: code-fact (forbidden on this machine), Jev (refused in the configuration).
```

#### D13

```text
Tests: backend oracles drive the production schema in process on ServicePortHarness with the real access rules, no web host, one row per promise, below Tests/Acceptance/ConnectionsOverGraphQl. A stored secret is a known made-up text that no answer, error or log line may hold. REST and GraphQL ask the same class, so figures are written out as well as compared. The number of database commands is the same for 3 and for 30 connections. A stand-in connector plays the tracker.
```

#### D14

```text
Order of the slices is S1, S2, S3, S4, S5. The product record lets S3 and S4 start after S1, but both need the mark for tracker questions of S2 (saveAdditionalFields, boards and board wait for a tracker), and S4 needs the type AdditionalField that S3 adds to the schema.
```
Governed slices: S3, S4

#### D15

```text
Edges in the compiled code. Tracker integration names no type of Access or Licensing today; its rule holds both empty. S1 makes its GraphQL field classes carry Access's declaration (Access Contracts only), as other modules do; S5 asks Licensing's Contracts whether Premium is there, which the sign-in controller does by attribute today. The context map has both in general (Access and Licensing serve other contexts), but the access declaration for Tracker integration is not in the list of ADR-270 and ARCHITECTURE.md. The rule rows change with the slice, the two documents at the latest at the finalize of the feature. Only GraphQL adapters get these edges, never Application or Domain.
```
Governed slices: S1, S5

### Constraints

#### K1

```text
K1: nothing changes for the user, except K2 and K3 (maintainer, 2026-12-30).
```

#### K2

```text
K2: the refusal to delete a connection in use is shown, in S1. No separate fix on REST.
```

#### K3

```text
K3: a moved screen that hides a failed load today shows a could-not-load message with Retry. The health list of the task popover stays silent, as decided in D14.
```

#### K4

```text
K4: item types per level and level defaults are changed by Story 6966; additional fields and write-back mappings here. Reading the defaults of a connection is part of this Story.
```

#### K5

```text
K5: starting and ending the sign-in at a tracker move to GraphQL; the callback GET api/oauth/callback stays plain HTTP and is not marked deprecated.
```

#### K6

```text
K6: one nwdes feature with five slices; each can be released.
```

#### K7

```text
REST answers, status codes and their order stay as they are; Lighthouse-Clients and old browser tabs keep working. openapi/v1.json changes only in S5 and only by deprecation marks.
```

#### K8

```text
No new permission, migration, setting, external call, domain event or usage-data event. WorkTrackingSystemConnected is still sent once, after a connection was created.
```

#### K9

```text
No name in the schema and no new type, member, field or test says Team or Portfolio. The committed-schema test enforces it for the schema, so usage counts and default names speak of leaf and upper units.
```

#### K10

```text
Bounds as today: a request body holds at most what GraphQlRequestBody.MostKilobytes says. No bound on the number of connections, options, fields or mappings exists and none is added. The time a tracker may take is the limit set on the connection, any number the user chose.
```

#### K11

```text
Between S2 and S5 the create form asks for the sign-in over REST, and its item type step stays on REST until Story 6966 A. The old frontend services lose a method when its last reader moved, and go in S5.
```

#### K12

```text
K1: Nothing changes for the user, except K2 and K3 (Confirmed (G5 of the Epic))
```

#### K13

```text
K2: The refusal to delete a connection in use is shown, in the first slice. No separate bug fix on REST (Confirmed (maintainer, 2026-12-30))
```

#### K14

```text
K3: Screens that move show a could-not-load message with Retry where they hide a failed load today (Confirmed (maintainer, 2026-12-30))
```

#### K15

```text
K4: The mapping of item types to levels and the level defaults belong to #6966. Additional fields and write-back mappings belong here (Confirmed (maintainer, 2026-12-30, with the joint plan))
```

#### K16

```text
K5: Starting and ending the sign-in at a tracker move to GraphQL. The callback stays plain HTTP, because the provider's redirect goes there (Confirmed (maintainer, 2026-12-30). The Story says "Sign-in and OAuth callbacks stay plain HTTP"; it is read as signing in to Lighthouse, and the callbacks)
```

#### K17

```text
K6: One nwdes feature with five slices. Each can be released (Confirmed (maintainer, 2026-12-30))
```

### Reuse

None.

### Impact

None.

### Agreement

schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Producer

Migrated

```text
Gets a schema part for the first time: connections, trackers, boards, sign-in, health
```

schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Producer

Migrated

```text
Adds usage, fields, mappings, defaults, create and edit
```

schema\.graphql

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

Consumer

UnchangedCompatible

```text
Sends the new operations as it sends the others; the types are generated from the committed file
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionHealthController\.cs

Producer

UnchangedCompatible

```text
Same addresses, answers and order of refusals; marked as replaced in S5
```

connection REST

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts

Consumer

Migrated

```text
The app moves off it slice by slice, and then it goes
```

connection REST

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.ts

Consumer

Migrated

```text
The app moves off it slice by slice, and then it goes
```

connection REST

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.ts

Consumer

Migrated

```text
The app moves off it slice by slice, and then it goes
```

connection REST

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionHealthService\.ts

Consumer

Migrated

```text
The app moves off it slice by slice, and then it goes
```

connection REST

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/workTrackingSystemConnections\.ts

Consumer

UnchangedCompatible

```text
The set-up helpers keep calling REST
```

connection REST

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/oauthConnections\.ts

Consumer

UnchangedCompatible

```text
The set-up helpers keep calling REST
```

access declaration of a schema field

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Producer

Migrated

```text
Knows a right without a unit; [UnitRead] and [UnitWrite] keep their meaning
```

### Not applicable

None.

### Boundaries

```text
GraphQL fields of Query, Mutation, Connection and ConnectionChoice on the one schema at /api/graphql; REST stays beside it on the same Application classes
```

#### Driven ports

```text
IConnectionReader, IConnectionStore, IConnectionCredentials, IOAuthCredentialReader, IWorkTrackingConnectorFactory (Tracker integration Contracts)
```

```text
IUnitReader (Organisation set-up Contracts)
```

```text
IRbacAdministrationService (Access Contracts), ILicenseService (Licensing Contracts)
```

```text
The trackers, through the connectors, as today
```

```text
Adapters.GraphQl and API -> Application -> Domain and Contracts; Organisation set-up -> Tracker integration's Contracts; Tracker integration -> Organisation set-up's Contracts only; pages use only the entry of modules/connections
```

#### Failures

##### B1

```text
The caller lacks the right, whether or not the connection exists
```

Refusal

```text
error code not-allowed, no data, nothing looked up, stored or sent
```

##### B2

```text
The caller has the right and the connection does not exist
```

Refusal

```text
error code not-found, nothing stored
```

##### B3

```text
The version named is not the stored one
```

Refusal

```text
refusal CHANGED_MEANWHILE, the stored connection as the other person left it
```

##### B4

```text
A tracker does not answer in the time of its connection
```

Refusal

```text
the tracker's reason in the verdict or payload; the request itself is not ended by GraphQL
```

##### B5

```text
A request without a tracker question runs longer than the limit
```

Refusal

```text
the timeout error of today, after 30 seconds
```

### Observations

```text
The answer of a query or mutation about connections: values, a refusal with its reason and message, or an error code
```

GraphQL response

```text
which class answered it, or how long it took
```

```text
What is stored after a change: the connection, its version, its secrets as encrypted, its sign-in, its fields and mappings
```

stored records read through IConnectionReader

```text
a refused change from one that was never sent
```

```text
What a screen of the connections shows and which requests it sends
```

rendered DOM and captured requests

```text
two failures that show the same message
```

```text
What the server writes to its log while a connection is checked or saved
```

log entries

```text
a request with a wrong secret from one with a right secret, by design
```

### Equality

GraphQL answer against REST answer

```text
For the same stored data and caller: the same connections in the same order, the same usage counts, sign-in state, options, fields, mappings, boards and verdict. Names, enum spelling and the place of a value in the answer may differ; a secret appears in neither.
```

### Constructors

ConnectionKey

\(int ConnectionId\) \: IConnectionKey

NeedsRightAttribute

\(RbacGuardRequirement right\)\; the schema build fails for a right that needs a unit

ConnectionEdit

\(string Name\, string SignInMethod\, IReadOnlyList\<option\> Options\, Guid Version\)\, every part required

### Laws

#### L1

```text
For the same stored data the GraphQL answer equals the REST answer, and both equal the written-out figures.
```

Refinement

Adapter

TrackerIntegration\.Adapters\.GraphQl

##### Treatment

Finite

###### Cases

```text
the list with a signed-in, a broken and a never signed-in connection
```

```text
an unreadable secret
```

```text
boards of each tracker that has them
```

```text
additional fields and mappings of both levels
```

```text
Both ways ask one class, so only written-out figures show an answer that broke while the code moved.
```

##### Evidence

None.

#### L2

```text
Without the right every entry answers not-allowed for a stored and for a missing connection; with it a missing one is not-found.
```

Invariant

Adapter

UnitAccessCheck

##### Treatment

Finite

###### Cases

```text
each entry as a reader
```

```text
each entry as a scoped admin
```

```text
connectionChoices as a scoped admin
```

```text
each entry with an id by a System Admin for a missing number
```

```text
The entries and the kinds of caller are a closed set.
```

##### Evidence

None.

#### L3

```text
No answer, error or log line holds a stored or typed secret.
```

Invariant

Adapter

ConnectionOption

##### Treatment

Finite

###### Cases

```text
list
```

```text
failed check
```

```text
refused edit
```

```text
error of a tracker
```

```text
The ways a connection leaves the server are listed.
```

##### Evidence

None.

#### L4

```text
A connection a unit uses is never removed.
```

Invariant

Application

ConnectionRemoval

##### Treatment

Finite

###### Cases

```text
used by a leaf unit
```

```text
used by an upper unit
```

```text
used by none
```

```text
Use is yes or no; both levels are read by one port.
```

##### Evidence

None.

#### L5

```text
A change is stored only when the version it names is the stored one, and a stored change answers a new version.
```

Invariant

Application

ConnectionChanges

##### Treatment

Finite

###### Cases

```text
the stored version
```

```text
an older version
```

```text
a second save with the version of the first answer
```

```text
The version is equal or not; the race itself is guarded by the existing check.
```

##### Evidence

None.

#### L6

```text
A request has the usual time limit exactly when none of its fields asks a tracker.
```

Invariant

Infrastructure

Platform\.Host

##### Treatment

Finite

###### Cases

```text
an unmarked slow field
```

```text
a marked slow field
```

```text
both in one request
```

```text
a marked mutation
```

```text
the caller leaves a marked request
```

```text
Marked or not, and who ends it: five combinations that matter.
```

##### Evidence

None.

### Refuted

```text
The library can lift its time limit for one request.
```

```text
TimeoutMiddleware reads one value of the schema; a request has nothing to set.
```

```text
A probe with a schema limit of 200 ms ended a 1000 ms field after 224 ms.
```

```text
The endpoint is the place that sets the limit.
```

```text
The in-process tests ask the schema and do not pass the endpoint, so a missing limit would go unseen.
```

```text
With the limit in GraphQlEndpoint.cs, an unmarked slow field runs on in every oracle of the feature.
```

```text
A frontend test with a mocked service proves that the refusal of a delete is shown.
```

```text
The mock answers what its author expected, not what the port throws.
```

```text
The refusal of a connection in use is hidden today while its test is green.
```

```text
The mapping tab can move with the list in S1.
```

```text
The tab reads additional fields and write-back mappings from the listed connections, and those join the schema in S3.
```

```text
ConnectionMappingPanel reads connection.additionalFieldDefinitions and ConnectionWriteBack reads connection.writeBackMappingDefinitions; both would be empty after S1.
```

### Claims

#### C1

```text
No field about connections answers somebody without the right
```

```text
Names, addresses and sign-in state of the trackers leak
```

UnitAccessCheck

```text
a caller and a number
```

NeedsRightAttribute

the field classes of both modules

```text
error not-allowed, alike for a stored and a missing connection
```

```text
A field on Connection or ConnectionChoice carries no right of its own; it is safe because only guarded entries hand the type out. EveryActionDeclaresItsAccessArchitectureTest holds Query, Mutation and Unit to a declaration
```

#### C2

```text
An edit cannot be sent without the version and the options
```

```text
An outdated edit overwrites another person's change, or options are lost
```

ConnectionEdit

```text
the edit the form sends
```

ConnectionEdit

ConnectionChanges

```text
The schema refuses the request without them; a stale version answers CHANGED_MEANWHILE
```

```text
REST still takes a save without a version, as today, until it goes
```

#### C3

```text
An answer about a secret option says only its state
```

```text
A stored credential leaves the server
```

ConnectionOption

```text
a stored option
```

ConnectionOption

Connection\.options

```text
options with a state and no value
```

```text
A text typed into an option that is not a secret is shown, as today
```

### States

Admitted

```text
A connection without a sign-in, with a broken one, or with a secret that cannot be read; the answer names the state
```

ConnectionList

Admitted

```text
A draft of the create form is stored and then deleted when the form is left
```

CreateConnectionWizard

Excluded

```text
A payload with both a connection and a refusal, or with neither
```

the payload types

Excluded

```text
A mutation input that names a stored field by a negative number
```

AdditionalFieldsEditInput

Unknown

```text
How long a customer's reverse proxy lets a request to a slow tracker stay open; the same over REST today
```

operator of the proxy

### Models

None.

### Closure

```text
every entry about connections
```

Safety

Pass

DesignedNotBuilt

```text
NeedsRight refuses before a look-up; ConnectionRemoval asks ConnectionInUsePolicy; the version is required; a secret has no value in the type.
```

##### Evidence

None.

```text
every entry about connections
```

Inhabitation

Pass

DesignedNotBuilt

```text
A System Admin's request reaches the same Application classes that REST answers from today.
```

##### Evidence

None.

```text
every entry about connections
```

PublicReachability

Pass

DesignedNotBuilt

```text
Query or Mutation field -> modules/connections -> Settings, connection forms, board picker, unit settings, task popover; the schema part is joined in Program.AddGraphQlSchema.
```

##### Evidence

None.

```text
a request that asks a tracker
```

Liveness

Pass

Indeterminate

```text
Not applicable: no new loop, queue or lock. The request ends with the tracker's answer, the connection's own limit or the caller leaving, as over REST. No proof is claimed.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
A tracker answers later than 30 seconds
```

```text
The check, board list, field save and health test finish within the connection's limit
```

```text
The request stays open as long as over REST
```

```text
A cut answer, or an unmarked request without a limit
```

```text
Walked through; the pipeline step was measured in a probe outside the repository. A customer's proxy may cut at 60 seconds, as today
```

crafter of S2

#### Y2

Bypass

```text
A new field reaches a connector and nobody marks it
```

```text
Every tracker question has the mark
```

```text
A marked field that asks no tracker has no limit
```

```text
A tracker question ended after 30 seconds
```

```text
The rule EveryTrackerQuestionIsMarkedTest names it. A connector reached through a new indirection may escape a rule on compiled code
```

acceptance designer of S2

#### Y3

Stressor

```text
One save spans two modules: create and edit in Organisation set-up, the type in Tracker integration
```

```text
The payload shows the stored connection with its new version
```

```text
One more read after the save
```

```text
A connection from before the save in the payload
```

```text
The loader reads after the change; one row asks for version and name in the payload
```

crafter of S2

#### Y4

Stressor

```text
The server is updated while an old browser tab is open
```

```text
The old tab keeps working over REST
```

```text
The tab shows no refusal sentence until it is loaded again
```

```text
A tab that cannot read its connections
```

```text
REST stays until Story 7007
```

host

#### Y5

SinglePointOfFailure

```text
All reads of connections go through one endpoint and one database, as today
```

```text
REST and GraphQL answer alike
```

```text
Both fail together with a could-not-load message
```

```text
A failed read shown as an empty list
```

```text
Each moved screen has its failure look
```

crafter

### Architectural tests

#### T1

```text
Every field of Query, Mutation and Unit declares its access, NeedsRight included
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
Every class that carries an access declaration is listed, and nothing else of the two modules reaches Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~AccessModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T3

```text
Tracker integration reaches Access and Licensing only from its GraphQL adapters and only along listed rows, and others reach only its published ports
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TrackerIntegrationModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T4

```text
Organisation set-up's GraphQL adapters live in their layer and its Application reaches no adapter or later context
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T5

```text
Tracker integration's published types live in its Contracts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationPublishesItsContractsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TrackerIntegrationPublishesItsContractsArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T6

```text
A secret-bearing answer is never compressed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SecretBearingAnswersAreNeverCompressedTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~SecretBearingAnswersAreNeverCompressedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T7

```text
No test starts a web host that the list does not name
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TestHostUseGuardTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T8

```text
No read action reaches a write of the connection store
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionReadsWriteNothingArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionReadsWriteNothingArchitectureTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T9

```text
The committed schema, from which the browser's types come, is the one the code builds
```

Lighthouse\.Frontend\/schema\.graphql

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

```text
The built schema equals the committed file and names no Team or Portfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T10

```text
Reading connections over REST answers as before
```

GET worktrackingsystemconnections

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

API clients and Lighthouse\-Clients until Story 7007

```text
Names, values and status codes stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/ConnectionReadWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionReadWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T11

```text
Signing in over REST answers as before
```

api\/oauth

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

API clients until Story 7007\, and the providers for the callback

```text
Addresses, bodies and redirects stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/OAuthWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OAuthWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T12

```text
Additional fields over REST answer as before
```

additional\-fields of a connection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs

API clients until Story 7007

```text
Names, refusal codes and status codes stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionAdditionalFieldsWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionAdditionalFieldsWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T13

```text
Write-back mappings over REST answer as before
```

write\-back\-mappings of a connection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs

API clients until Story 7007

```text
Names, refusal messages and status codes stay
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionWriteBackMappingsWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionWriteBackMappingsWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/NeedsRightAttribute\.cs

Create

```text
Asks for a right that belongs to no unit; the two existing marks need a unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Extend

```text
The one place that decides which check a field gets; learns NeedsRight and refuses a right of a unit at build
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionKey\.cs

Create

```text
What another module needs to add to a connection type; as IFlowItemKey
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionKey\.cs

Create

```text
The key a payload of Organisation set-up holds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionList\.cs

Create

```text
The connections with sign-in and secret state; only the HTTP code knows this today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ListedConnection\.cs

Create

```text
One connection of that list, without secrets
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionSignInState\.cs

Create

```text
Needs reconnect, granted rights, needs consent; the rule sits in the DTO today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs

Create

```text
Deletes unless ConnectionInUsePolicy refuses; the order sits in the controller today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemovalOutcome\.cs

Create

```text
Removed, in use with its sentence, or not found
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionFields\.cs

Create

```text
Query.connections and Query.connection(id)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionType\.cs

Create

```text
The type Connection on its key
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionLoader\.cs

Create

```text
Loads all connections of a request at once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

Create

```text
Schema type of the sign-in, no secret
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionOption\.cs

Create

```text
Schema type of an option; a secret has a state and no value
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/Tracker\.cs

Create

```text
The enum of the schema, mapped by a total switch from WorkTrackingSystems
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionField\.cs

Create

```text
Mutation.deleteConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionPayload\.cs

Create

```text
Deleted, or IN_USE with its sentence
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Registers the new classes and gets AddTrackerIntegrationToSchema
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageField\.cs

Create

```text
Adds usedBy to Connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageLoader\.cs

Create

```text
Counts the use of all connections of a request at once
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageAnswer\.cs

Create

```text
Leaf units, upper units and followers; schema type ConnectionUsage
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Adds the field to its schema part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Joins the schema part of Tracker integration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
The list asks ConnectionList
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
The delete asks ConnectionRemoval
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

```text
Takes the sign-in state instead of deciding it
```

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Create

```text
The one public entry of the module
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Create

```text
The narrow port to the server, as ReportsApi
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Create

```text
The question for the list
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Create

```text
Maps the generated type to the view model that stays
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

Create

```text
The list with loading, refused, failed and ready
```

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/deleteConnection\.ts

Create

```text
The delete; a refusal keeps its sentence
```

Lighthouse\.Frontend\/src\/components\/Common\/CouldNotLoad\/CouldNotLoad\.tsx

Create

```text
The message with Retry, for more than the mapping tab
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx

Extend

```text
Goes; its place is components/Common
```

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.tsx

Extend

```text
An optional busy state
```

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.test\.tsx

Extend

```text
One test for the busy state
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Extend

```text
Reads and deletes through the module; shows the refusal and Retry
```

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Extend

```text
Forgets the module's query as well
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Extend

```text
Imports CouldNotLoad from its new place
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Extend

```text
Imports CouldNotLoad from its new place
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Extend

```text
Imports CouldNotLoad from its new place
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx

Extend

```text
Imports CouldNotLoad from its new place
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.list\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.delete\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Extend

```text
Builds the controller on ConnectionList; rules it repeats move to that class
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

```text
Builds the controller on ConnectionRemoval
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Extend

```text
Builds the controller on ConnectionRemoval
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

Extend

```text
Builds the controller on ConnectionList
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Extend

```text
Its schema builder joins Tracker integration's part
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

Extend

```text
Accepts NeedsRight as a declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
A row for NeedsRightAttribute
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Rows for the published key types
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
A row for each new field class that carries an access declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the edges and published ports this slice adds
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionListAndDeletionOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ARightThatNeedsAUnitStopsTheSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/connections src/pages/Settings/Connections
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionsAtThePortTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ARightThatNeedsAUnitStopsTheSchemaTest\.cs

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts

None.

None.

#### Public oracle

```text
Ask connections with usedBy, signIn and options, connection(id) and deleteConnection(id) as System Admin, scoped admin and reader, for stored and missing numbers, with connections used by a leaf unit, an upper unit and nobody, with an unreadable secret and a broken sign-in. In Settings delete a connection in use through the real module port, and let the list fail.
```

```text
The same connections as REST and as written out, with usage, sign-in state and secret state, and as many database commands for 30 as for 3. not-allowed for every caller without the right, not-found only for a System Admin. A connection in use answers IN_USE with the server's sentence, the dialog shows it and the connection stays; an unused one is gone. A failed list shows its message and Retry reads again. A schema with NeedsRight(TeamRead) does not build and names the field.
```

```text
A secret text in any answer; not-found for somebody without the right; a dialog that closes or shows only a general message for a connection in use; a used connection that is gone; a command per connection; a list that looks empty after a failure.
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

```text
Move the list with its sign-in, usage and secret state out of WorkTrackingSystemConnectionsController and its DTO into ConnectionList, and the delete with its refusal out of WorkTrackingSystemConnectionController into ConnectionRemoval. Move CouldNotLoad to components/Common with its message and button text as props. Makes the GraphQL list and delete possible on the same classes.
```

```text
The REST answers of the list, one connection and the delete, their status codes and order; the words and look of the mapping tab
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ConnectionInUseRefusalTest|FullyQualifiedName~ConnectionReadIsReadOnlyTest|FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest|FullyQualifiedName~WorkTrackingSystemConnectionControllerTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionReadWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/pages/Settings
```

#### Records

##### Decisions

```text
Skeleton of the feature: schema part of Tracker integration, right without a unit, the type Connection on its key, the frontend module with its port, and one read and one change through all of it.
```

```text
useConfiguredConnections has two readers of the list today, the page Connections and the mapping tab. S1 moves the page to a query of the module with a key of its own. The mapping tab stays on the REST hook until S3, because it reads fields and mappings from the listed connections. The hook's forget and refresh drop both keys meanwhile, so no change leaves one of the two lists old. OverviewDashboard and the unit forms read on their own and move in S4.
```

```text
The delete dialog keeps its words of today, Confirm Delete with its question; sketch C draws another title, and K1 wins over the drawing of an existing dialog. The shared dialog gets a busy state that other readers do not set. The two deletes of a draft in CreateConnectionWizard stay on the old service until S2. The button of CouldNotLoad reads Try again by default, as on the mapping tab today, and Retry on the screens of this Story.
```

```text
Prefactoring per file. WorkTrackingSystemConnectionDto.cs and both connection controllers: one type each, behaviour moves out. ConnectionsSettings.tsx holds two components that stay together, because the page is the only user of the list. UnitAccessCheck.cs, TrackerIntegrationModule.cs, OrganisationSetupModule.cs, Program.cs: nothing moves, each gains one part. GraphQlAtThePortTest.cs keeps the helpers that belong to it.
```

```text
Slow tests: none of the listed classes belongs to the list or the delete, so none moves in S1.
```

##### Constraints

None.

##### Reuse

NeedsRightAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/NeedsRightAttribute\.cs

CreateNew

```text
Asks for a right that belongs to no unit; the two existing marks need a unit
```

UnitAccessCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs\:19

Extend

```text
The one place that decides which check a field gets; learns NeedsRight and refuses a right of a unit at build
```

IConnectionKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionKey\.cs

CreateNew

```text
What another module needs to add to a connection type; as IFlowItemKey
```

ConnectionKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionKey\.cs

CreateNew

```text
The key a payload of Organisation set-up holds
```

ConnectionList

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionList\.cs

CreateNew

```text
The connections with sign-in and secret state; only the HTTP code knows this today
```

ListedConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ListedConnection\.cs

CreateNew

```text
One connection of that list, without secrets
```

ConnectionSignInState

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionSignInState\.cs

CreateNew

```text
Needs reconnect, granted rights, needs consent; the rule sits in the DTO today
```

ConnectionRemoval

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs

CreateNew

```text
Deletes unless ConnectionInUsePolicy refuses; the order sits in the controller today
```

ConnectionRemovalOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemovalOutcome\.cs

CreateNew

```text
Removed, in use with its sentence, or not found
```

ConnectionFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionFields\.cs

CreateNew

```text
Query.connections and Query.connection(id)
```

ConnectionType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionType\.cs

CreateNew

```text
The type Connection on its key
```

ConnectionLoader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionLoader\.cs

CreateNew

```text
Loads all connections of a request at once
```

ConnectionSignIn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

CreateNew

```text
Schema type of the sign-in, no secret
```

ConnectionOption

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionOption\.cs

CreateNew

```text
Schema type of an option; a secret has a state and no value
```

Tracker

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/Tracker\.cs

CreateNew

```text
The enum of the schema, mapped by a total switch from WorkTrackingSystems
```

DeleteConnectionField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionField\.cs

CreateNew

```text
Mutation.deleteConnection
```

DeleteConnectionPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionPayload\.cs

CreateNew

```text
Deleted, or IN_USE with its sentence
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:22

Extend

```text
Registers the new classes and gets AddTrackerIntegrationToSchema
```

ConnectionUsageField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageField\.cs

CreateNew

```text
Adds usedBy to Connection
```

ConnectionUsageLoader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageLoader\.cs

CreateNew

```text
Counts the use of all connections of a request at once
```

ConnectionUsageAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageAnswer\.cs

CreateNew

```text
Leaf units, upper units and followers; schema type ConnectionUsage
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:17

Extend

```text
Adds the field to its schema part
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
Joins the schema part of Tracker integration
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:24

Extend

```text
The list asks ConnectionList
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:27

Extend

```text
The delete asks ConnectionRemoval
```

WorkTrackingSystemConnectionDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs\:13

Extend

```text
Takes the sign-in state instead of deciding it
```

index

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

CreateNew

```text
The one public entry of the module
```

ConnectionsApi

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

CreateNew

```text
The narrow port to the server, as ReportsApi
```

connectionsQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

CreateNew

```text
The question for the list
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

CreateNew

```text
Maps the generated type to the view model that stays
```

useConnections

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

CreateNew

```text
The list with loading, refused, failed and ready
```

deleteConnection

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/deleteConnection\.ts

CreateNew

```text
The delete; a refusal keeps its sentence
```

CouldNotLoad

Lighthouse\.Frontend\/src\/components\/Common\/CouldNotLoad\/CouldNotLoad\.tsx

CreateNew

```text
The message with Retry, for more than the mapping tab
```

CouldNotLoad

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx\:8

Replace

```text
Goes; its place is components/Common
```

DeleteConfirmationDialog

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.tsx\:25

Extend

```text
An optional busy state
```

DeleteConfirmationDialog

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.test\.tsx\:6

Extend

```text
One test for the busy state
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx\:253

Extend

```text
Reads and deletes through the module; shows the refusal and Retry
```

useConfiguredConnections

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts\:46

Extend

```text
Forgets the module's query as well
```

ConnectionAdditionalFields

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:40

Extend

```text
Imports CouldNotLoad from its new place
```

ConnectionMappingPanel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:27

Extend

```text
Imports CouldNotLoad from its new place
```

ConnectionMappingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:18

Extend

```text
Imports CouldNotLoad from its new place
```

ConnectionWriteBack

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx\:116

Extend

```text
Imports CouldNotLoad from its new place
```

Access

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx\:71

Extend

```text
Its stand-in moves to the module's port
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.list\.test\.tsx\:83

Extend

```text
Its stand-in moves to the module's port
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.delete\.test\.tsx\:14

Extend

```text
Its stand-in moves to the module's port
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx\:14

Extend

```text
Its stand-in moves to the module's port
```

WorkTrackingSystemConnectionsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs\:29

Extend

```text
Builds the controller on ConnectionList; rules it repeats move to that class
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:30

Extend

```text
Builds the controller on ConnectionRemoval
```

ConnectionInUseRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs\:12

Extend

```text
Builds the controller on ConnectionRemoval
```

ConnectionReadIsReadOnlyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs\:19

Extend

```text
Builds the controller on ConnectionList
```

GraphQlAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs\:40

Extend

```text
Its schema builder joins Tracker integration's part
```

EveryActionDeclaresItsAccessArchitectureTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs\:18

Extend

```text
Accepts NeedsRight as a declaration
```

AccessAndLicensingMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:11

Extend

```text
A row for NeedsRightAttribute
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
Rows for the published key types
```

type Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
A row for each new field class that carries an access declaration
```

TrackerIntegrationMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:11

Extend

```text
Rows for the new types of the module
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Extend

```text
Rows for the edges and published ports this slice adds
```

OrganisationSetupModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:16

Extend

```text
Rows for the new types of the module
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/NeedsRightAttribute\.cs

Changed

```text
Asks for a right that belongs to no unit; the two existing marks need a unit
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Changed

```text
The one place that decides which check a field gets; learns NeedsRight and refuses a right of a unit at build
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionKey\.cs

Changed

```text
What another module needs to add to a connection type; as IFlowItemKey
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionKey\.cs

Changed

```text
The key a payload of Organisation set-up holds
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionList\.cs

Changed

```text
The connections with sign-in and secret state; only the HTTP code knows this today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ListedConnection\.cs

Changed

```text
One connection of that list, without secrets
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionSignInState\.cs

Changed

```text
Needs reconnect, granted rights, needs consent; the rule sits in the DTO today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemoval\.cs

Changed

```text
Deletes unless ConnectionInUsePolicy refuses; the order sits in the controller today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionRemovalOutcome\.cs

Changed

```text
Removed, in use with its sentence, or not found
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionFields\.cs

Changed

```text
Query.connections and Query.connection(id)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionType\.cs

Changed

```text
The type Connection on its key
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionLoader\.cs

Changed

```text
Loads all connections of a request at once
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionSignIn\.cs

Changed

```text
Schema type of the sign-in, no secret
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionOption\.cs

Changed

```text
Schema type of an option; a secret has a state and no value
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/Tracker\.cs

Changed

```text
The enum of the schema, mapped by a total switch from WorkTrackingSystems
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionField\.cs

Changed

```text
Mutation.deleteConnection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/DeleteConnectionPayload\.cs

Changed

```text
Deleted, or IN_USE with its sentence
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Registers the new classes and gets AddTrackerIntegrationToSchema
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageField\.cs

Changed

```text
Adds usedBy to Connection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageLoader\.cs

Changed

```text
Counts the use of all connections of a request at once
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageAnswer\.cs

Changed

```text
Leaf units, upper units and followers; schema type ConnectionUsage
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Adds the field to its schema part
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Joins the schema part of Tracker integration
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Changed

```text
The list asks ConnectionList
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Changed

```text
The delete asks ConnectionRemoval
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Changed

```text
Takes the sign-in state instead of deciding it
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Changed

```text
The one public entry of the module
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
The narrow port to the server, as ReportsApi
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Changed

```text
The question for the list
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Changed

```text
Maps the generated type to the view model that stays
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

Changed

```text
The list with loading, refused, failed and ready
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/deleteConnection\.ts

Changed

```text
The delete; a refusal keeps its sentence
```

source

Lighthouse\.Frontend\/src\/components\/Common\/CouldNotLoad\/CouldNotLoad\.tsx

Changed

```text
The message with Retry, for more than the mapping tab
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CouldNotLoad\.tsx

Migrated

```text
Goes; its place is components/Common
```

source

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.tsx

Changed

```text
An optional busy state
```

test

Lighthouse\.Frontend\/src\/components\/Common\/DeleteConfirmationDialog\/DeleteConfirmationDialog\.test\.tsx

Changed

```text
One test for the busy state
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Changed

```text
Reads and deletes through the module; shows the refusal and Retry
```

source

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Changed

```text
Forgets the module's query as well
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Changed

```text
Imports CouldNotLoad from its new place
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Changed

```text
Imports CouldNotLoad from its new place
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Changed

```text
Imports CouldNotLoad from its new place
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx

Changed

```text
Imports CouldNotLoad from its new place
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.list\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.delete\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Changed

```text
Builds the controller on ConnectionList; rules it repeats move to that class
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Changed

```text
Builds the controller on ConnectionRemoval
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Changed

```text
Builds the controller on ConnectionRemoval
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

Changed

```text
Builds the controller on ConnectionList
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Changed

```text
Its schema builder joins Tracker integration's part
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

Changed

```text
Accepts NeedsRight as a declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
A row for NeedsRightAttribute
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
Rows for the published key types
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The new fields; written by the committed-schema test, not by hand
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
A row for each new field class that carries an access declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
Rows for the new types of the module
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the edges and published ports this slice adds
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the new types of the module
```

##### Agreement

list of connections in the browser

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Producer

UnchangedCompatible

```text
Still serves the mapping tab; forgets the new query as well
```

list of connections in the browser

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Consumer

UnchangedCompatible

```text
Moves in S3
```

delete dialog

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

Consumer

UnchangedCompatible

```text
The busy state is optional and off
```

delete dialog

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportDeletion\.tsx

Consumer

UnchangedCompatible

```text
The busy state is optional and off
```

delete dialog

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryModals\.tsx

Consumer

UnchangedCompatible

```text
The busy state is optional and off
```

##### Not applicable

None.

##### Boundaries

```text
Query.connections, Query.connection(id), Mutation.deleteConnection(id); the page Settings, Connections
```

###### Driven ports

```text
IConnectionReader, IConnectionStore, IOAuthCredentialReader, ICryptoService
```

```text
IUnitReader through ConnectionInUsePolicy
```

```text
IWorkTrackingSystemConnectionUsage inside Organisation set-up
```

```text
field classes and the two controllers -> ConnectionList, ConnectionRemoval -> Contracts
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

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/AsksTheTrackerAttribute\.cs

Create

```text
Marks a field that waits for a tracker; no existing mark says so
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/RequestTimeLimit\.cs

Create

```text
Ends a request without a tracker question after the usual limit; the library cannot decide per request
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Extend

```text
Puts the step in front and moves the library's own limit out of the way
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionAddress\.cs

Create

```text
Cleans the address of an option; both controllers reach into the Jira adapter today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionAddress\.cs

Create

```text
Answers the port with JiraSiteAddress
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionToCheck\.cs

Create

```text
What a check names: an optional stored id, tracker, sign-in method, options
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs

Extend

```text
Takes a check by id, with the stored fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs

Extend

```text
Reads the stored connection itself when an id is named; keeps its rules
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs

Create

```text
Query.trackers
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerTemplate\.cs

Create

```text
Sign-in methods, options and highest level of a tracker
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/CheckConnectionField\.cs

Create

```text
Mutation.checkConnection, marked as a tracker question
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionToCheckInput\.cs

Create

```text
Input of the check
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionVerdict\.cs

Create

```text
Code as text, message, technical details, field
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionOptionInput\.cs

Create

```text
An option as the app sends it; check, create and edit share it across the two modules
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Registers the port and the new fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs

Create

```text
Create and edit; the order of refusals sits in two controllers today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/NewConnection\.cs

Create

```text
What a new connection needs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionEdit\.cs

Create

```text
What an edit needs, the version included
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs

Create

```text
Stored, changed meanwhile, secret needed, not accepted, not licensed or not found
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs

Create

```text
Mutation.createConnection and editConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/NewConnectionInput\.cs

Create

```text
Input of create
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionEditInput\.cs

Create

```text
Input of edit, version required
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionPayload\.cs

Create

```text
The key of the connection, or a refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusal\.cs

Create

```text
Reason and message, shared by the payloads of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

Create

```text
The closed reasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Registers ConnectionChanges and the fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
Create asks ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
Update asks ConnectionChanges
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/trackersQuery\.ts

Create

```text
The question for the trackers
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useTrackers\.ts

Create

```text
The trackers with loading, failed and ready
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

Create

```text
The question for one connection
```

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/checkConnection\.ts

Create

```text
The check
```

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/saveConnection\.ts

Create

```text
Create and edit; a refusal keeps its reason
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Extend

```text
The new questions and changes
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

```text
Maps a tracker template too
```

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Extend

```text
Offers the new reads and changes
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

```text
Reads trackers, checks, creates, keeps the version and deletes a draft through the module; shows a failed load
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Extend

```text
Shows a failed load of the trackers
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

Extend

```text
Takes rules out of the forms
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts

Extend

```text
Sends the version and no additional fields
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Extend

```text
Reads one connection, saves through the module, names a missing one
```

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.ts

Extend

```text
Reads the trackers through the module
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.anotherTracker\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.mappingLink\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.signInRights\.test\.tsx

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.test\.ts

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.changedMeanwhile\.test\.ts

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ParentSourcesOfAConnectionAtThePortTest\.cs

Create

```text
New home of the rows about a default saved with a connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ServiceNowConnectionCheckAtThePortTest\.cs

Create

```text
New home of the rows about the ServiceNow check
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ConnectionParentSourcesScenarios\.cs

Extend

```text
Goes; its rows run at the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice06DefaultChangeUpdatesTheFollowersScenarios\.cs

Extend

```text
Goes; its rows run at the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs

Extend

```text
Goes; its rows run at the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Three rows leave the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
Rows for the two new types of the host
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Rows for the two new Contracts types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

Extend

```text
Holds ConnectionChanges to the same rule as the controllers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WriteBackLicenseGateTest\.cs

Extend

```text
Builds the controller on ConnectionChanges
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
A row for each new field class that carries an access declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the edges and published ports this slice adds
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/CreatingCheckingAndEditingConnectionsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CreatingCheckingAndEditingConnectionsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OnlyTrackerQuestionsMayTakeLongerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~EveryTrackerQuestionIsMarkedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/components/Common/Connection/ src/pages/Connections src/modules/connections
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/OnlyTrackerQuestionsMayTakeLongerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryTrackerQuestionIsMarkedTest\.cs

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.couldNotLoad\.test\.tsx

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.draftVersion\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

None.

None.

#### Public oracle

```text
Ask trackers, then checkConnection, createConnection and editConnection for every tracker with a stand-in connector: a refused check, a kept secret, a new address, a stored additional field the tracker no longer knows, a stale version. Use a very short limit with a marked and an unmarked slow field. In the forms let the trackers, the connection or both fail, open a missing connection, and save a draft twice.
```

```text
The connection is stored as REST stores it and the payload names its new version. A failed check answers the tracker's code, message and details. A new address asks for the secret again (SECRET_NEEDED, secret_required) or for a new sign-in, and a saved one signs out. A stale edit answers CHANGED_MEANWHILE and stores nothing. The marked field answers after the limit, the unmarked one is ended with the timeout error, and a caller who leaves ends both. The forms show their could-not-load message and Retry reads again; a missing connection is named with a way back. The second save of a draft names the version of the first answer. WorkTrackingSystemConnected is sent once.
```

```text
A typed or stored secret in an answer, error or log line; an old secret sent to a new address; another person's change overwritten; a tracker's reason replaced by a general one; a marked request cut at the limit or an unmarked one that runs on; an empty form after a failed load; a second save refused as changed meanwhile.
```

##### Promises

P5

P6

P7

P12

P13

#### Prefactoring

```text
Move create and edit out of the two connection controllers into ConnectionChanges, with one cleaning of a Jira address behind Tracker integration's port instead of two. Move rules of the create form that its tests reach through the whole form onto connectionFormRules. Makes create and edit over GraphQL possible on the same class.
```

```text
Every REST answer of create, validate and update with its order of refusals, the 409 of a stale save, defaults and new fields in one REST save, and the look of both forms
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~WorkTrackingSystemConnectionControllerTest|FullyQualifiedName~WorkTrackingSystemConnectionsControllerTest|FullyQualifiedName~ConnectionSaveOptionsTest|FullyQualifiedName~ConnectionWriteBackRefusalsTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ChangedAddressNeedsTheSecretTest|FullyQualifiedName~ChangedAddressSignsOutTest|FullyQualifiedName~ConnectionSaveAtThePortTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionAddressChangeWireContractTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/components/Common/Connection/ src/pages/Connections
```

#### Records

##### Decisions

```text
REST can save name, options, additional fields, mappings and defaults in one call, and keeps doing so through ConnectionChanges. GraphQL sends only name, sign-in method, options and version. The stale REST save keeps raising the conflict the host turns into 409; ConnectionChanges answers a named outcome, and only the REST controller turns it back.
```

```text
The edit page reads connection(id) instead of the whole list, and names a connection that does not exist (sketch B). A failed read of the connection keeps its words and Try again; a failed list of trackers shows sketch A. The create form keeps the newest version it was given, by createConnection and by every editConnection, and its two deletes of a draft move to the module's delete, failures ignored on purpose as today.
```

```text
useTrackersFillingEveryLevel also reads the supported trackers and moves to the module's read of trackers with the same rule: not settled, or unknown, guesses no list.
```

```text
Prefactoring per file. CreateConnectionWizard.tsx, ModifyConnectionSettings.tsx: rules move to connectionFormRules.ts, no type is split. useConnectionSave.ts, EditConnection.tsx, GraphQlApi.cs: nothing moves. WorkTrackingSystemConnectionController.cs and WorkTrackingSystemConnectionsController.cs: one class each, create and edit move out. The scenario classes of the slow tests move to the service port as new files.
```

```text
Slow tests (CI run 52761667074). ConnectionParentSourcesScenarios (6 tests, 13.3 s) and Slice06DefaultChangeUpdatesTheFollowersScenarios (2, 7.1 s) move together to the service port on ConnectionChanges; ServiceNowConnectionAcceptanceTest (6, under 3 s) moves to the port on the check; their rows leave the list of host users. CreateConnectionWizard.test.tsx (43, 8.6 s): rules go to connectionFormRules, one test per step stays. The E2E specs of connections and of the sign-in run at the end of the slice.
```

##### Constraints

None.

##### Reuse

AsksTheTrackerAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/AsksTheTrackerAttribute\.cs

CreateNew

```text
Marks a field that waits for a tracker; no existing mark says so
```

RequestTimeLimit

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/RequestTimeLimit\.cs

CreateNew

```text
Ends a request without a tracker question after the usual limit; the library cannot decide per request
```

GraphQlApi

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs\:6

Extend

```text
Puts the step in front and moves the library's own limit out of the way
```

IConnectionAddress

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionAddress\.cs

CreateNew

```text
Cleans the address of an option; both controllers reach into the Jira adapter today
```

ConnectionAddress

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionAddress\.cs

CreateNew

```text
Answers the port with JiraSiteAddress
```

ConnectionToCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionToCheck\.cs

CreateNew

```text
What a check names: an optional stored id, tracker, sign-in method, options
```

IConnectionValidationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs\:6

Extend

```text
Takes a check by id, with the stored fields
```

ConnectionValidationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs\:7

Extend

```text
Reads the stored connection itself when an id is named; keeps its rules
```

TrackerFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs

CreateNew

```text
Query.trackers
```

TrackerTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerTemplate\.cs

CreateNew

```text
Sign-in methods, options and highest level of a tracker
```

CheckConnectionField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/CheckConnectionField\.cs

CreateNew

```text
Mutation.checkConnection, marked as a tracker question
```

ConnectionToCheckInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionToCheckInput\.cs

CreateNew

```text
Input of the check
```

ConnectionVerdict

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionVerdict\.cs

CreateNew

```text
Code as text, message, technical details, field
```

ConnectionOptionInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionOptionInput\.cs

CreateNew

```text
An option as the app sends it; check, create and edit share it across the two modules
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:22

Extend

```text
Registers the port and the new fields
```

ConnectionChanges

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs

CreateNew

```text
Create and edit; the order of refusals sits in two controllers today
```

NewConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/NewConnection\.cs

CreateNew

```text
What a new connection needs
```

ConnectionEdit

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionEdit\.cs

CreateNew

```text
What an edit needs, the version included
```

ConnectionChangeOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs

CreateNew

```text
Stored, changed meanwhile, secret needed, not accepted, not licensed or not found
```

ConnectionChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs

CreateNew

```text
Mutation.createConnection and editConnection
```

NewConnectionInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/NewConnectionInput\.cs

CreateNew

```text
Input of create
```

ConnectionEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionEditInput\.cs

CreateNew

```text
Input of edit, version required
```

ConnectionPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionPayload\.cs

CreateNew

```text
The key of the connection, or a refusal
```

ConnectionRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusal\.cs

CreateNew

```text
Reason and message, shared by the payloads of the module
```

ConnectionRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

CreateNew

```text
The closed reasons
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:17

Extend

```text
Registers ConnectionChanges and the fields
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:24

Extend

```text
Create asks ConnectionChanges
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:27

Extend

```text
Update asks ConnectionChanges
```

trackersQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/trackersQuery\.ts

CreateNew

```text
The question for the trackers
```

useTrackers

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useTrackers\.ts

CreateNew

```text
The trackers with loading, failed and ready
```

connectionQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

CreateNew

```text
The question for one connection
```

checkConnection

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/checkConnection\.ts

CreateNew

```text
The check
```

saveConnection

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/saveConnection\.ts

CreateNew

```text
Create and edit; a refusal keeps its reason
```

ConnectionsApi

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

CreateNew

```text
New in S1, this slice adds to it: The new questions and changes
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

CreateNew

```text
New in S1, this slice adds to it: Maps a tracker template too
```

index

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

CreateNew

```text
New in S1, this slice adds to it: Offers the new reads and changes
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:85

Extend

```text
Reads trackers, checks, creates, keeps the version and deletes a draft through the module; shows a failed load
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx\:62

Extend

```text
Shows a failed load of the trackers
```

OAUTH\_KEY\_SUFFIX

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts\:10

Extend

```text
Takes rules out of the forms
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts\:62

Extend

```text
Sends the version and no additional fields
```

EditConnectionPage

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:25

Extend

```text
Reads one connection, saves through the module, names a missing one
```

useTrackersFillingEveryLevel

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.ts\:14

Extend

```text
Reads the trackers through the module
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:383

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.anotherTracker\.test\.tsx\:12

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:229

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx\:338

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx\:18

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.mappingLink\.test\.tsx\:6

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.signInRights\.test\.tsx\:117

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.test\.ts\:4

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

useConnectionSave

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.changedMeanwhile\.test\.ts\:4

Extend

```text
Its stand-in moves to the module's port; rules move to the function
```

EditConnection

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx\:13

Extend

```text
Its stand-in moves to the module's port
```

EditConnection

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx\:9

Extend

```text
Its stand-in moves to the module's port
```

TheConnectionsTab

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:75

Extend

```text
Its stand-in moves to the module's port
```

useTrackersFillingEveryLevel

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.test\.tsx\:39

Extend

```text
Its stand-in moves to the module's port
```

ParentSourcesOfAConnectionAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ParentSourcesOfAConnectionAtThePortTest\.cs

CreateNew

```text
New home of the rows about a default saved with a connection
```

ServiceNowConnectionCheckAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ServiceNowConnectionCheckAtThePortTest\.cs

CreateNew

```text
New home of the rows about the ServiceNow check
```

ConnectionParentSourcesScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ConnectionParentSourcesScenarios\.cs\:18

Replace

```text
Goes; its rows run at the port
```

Slice06DefaultChangeUpdatesTheFollowersScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice06DefaultChangeUpdatesTheFollowersScenarios\.cs\:12

Replace

```text
Goes; its rows run at the port
```

ServiceNowConnectionAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs\:32

Replace

```text
Goes; its rows run at the port
```

HostUsersStillToMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:10

Extend

```text
Three rows leave the list
```

PlatformLaneMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs\:47

Extend

```text
Rows for the two new types of the host
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
Rows for the two new Contracts types
```

ConnectionSaveArchitectureTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs\:13

Extend

```text
Holds ConnectionChanges to the same rule as the controllers
```

WorkTrackingSystemConnectionsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs\:29

Extend

```text
Builds the controller on ConnectionChanges
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:30

Extend

```text
Builds the controller on ConnectionChanges
```

ConnectionSaveOptionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs\:25

Extend

```text
Builds the controller on ConnectionChanges
```

ConnectionWriteBackRefusalsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs\:15

Extend

```text
Builds the controller on ConnectionChanges
```

WorkTrackingSystemConnectionControllerWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:24

Extend

```text
Builds the controller on ConnectionChanges
```

WriteBackLicenseGateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WriteBackLicenseGateTest\.cs\:19

Extend

```text
Builds the controller on ConnectionChanges
```

type Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
A row for each new field class that carries an access declaration
```

TrackerIntegrationMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:11

Extend

```text
Rows for the new types of the module
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Extend

```text
Rows for the edges and published ports this slice adds
```

OrganisationSetupModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:16

Extend

```text
Rows for the new types of the module
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/AsksTheTrackerAttribute\.cs

Changed

```text
Marks a field that waits for a tracker; no existing mark says so
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/RequestTimeLimit\.cs

Changed

```text
Ends a request without a tracker question after the usual limit; the library cannot decide per request
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Changed

```text
Puts the step in front and moves the library's own limit out of the way
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionAddress\.cs

Changed

```text
Cleans the address of an option; both controllers reach into the Jira adapter today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectionAddress\.cs

Changed

```text
Answers the port with JiraSiteAddress
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionToCheck\.cs

Changed

```text
What a check names: an optional stored id, tracker, sign-in method, options
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IConnectionValidationService\.cs

Changed

```text
Takes a check by id, with the stored fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionValidationService\.cs

Changed

```text
Reads the stored connection itself when an id is named; keeps its rules
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerFields\.cs

Changed

```text
Query.trackers
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerTemplate\.cs

Changed

```text
Sign-in methods, options and highest level of a tracker
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/CheckConnectionField\.cs

Changed

```text
Mutation.checkConnection, marked as a tracker question
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionToCheckInput\.cs

Changed

```text
Input of the check
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionVerdict\.cs

Changed

```text
Code as text, message, technical details, field
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/ConnectionOptionInput\.cs

Changed

```text
An option as the app sends it; check, create and edit share it across the two modules
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Registers the port and the new fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChanges\.cs

Changed

```text
Create and edit; the order of refusals sits in two controllers today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/NewConnection\.cs

Changed

```text
What a new connection needs
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionEdit\.cs

Changed

```text
What an edit needs, the version included
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionChangeOutcome\.cs

Changed

```text
Stored, changed meanwhile, secret needed, not accepted, not licensed or not found
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionChangeFields\.cs

Changed

```text
Mutation.createConnection and editConnection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/NewConnectionInput\.cs

Changed

```text
Input of create
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionEditInput\.cs

Changed

```text
Input of edit, version required
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionPayload\.cs

Changed

```text
The key of the connection, or a refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusal\.cs

Changed

```text
Reason and message, shared by the payloads of the module
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

Changed

```text
The closed reasons
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Registers ConnectionChanges and the fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Changed

```text
Create asks ConnectionChanges
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Changed

```text
Update asks ConnectionChanges
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/trackersQuery\.ts

Changed

```text
The question for the trackers
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useTrackers\.ts

Changed

```text
The trackers with loading, failed and ready
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionQuery\.ts

Changed

```text
The question for one connection
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/checkConnection\.ts

Changed

```text
The check
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/changes\/saveConnection\.ts

Changed

```text
Create and edit; a refusal keeps its reason
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
The new questions and changes
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Changed

```text
Maps a tracker template too
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Changed

```text
Offers the new reads and changes
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Changed

```text
Reads trackers, checks, creates, keeps the version and deletes a draft through the module; shows a failed load
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.tsx

Changed

```text
Shows a failed load of the trackers
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/connectionFormRules\.ts

Changed

```text
Takes rules out of the forms
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.ts

Changed

```text
Sends the version and no additional fields
```

source

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Changed

```text
Reads one connection, saves through the module, names a missing one
```

source

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.ts

Changed

```text
Reads the trackers through the module
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.anotherTracker\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.addressChange\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.mappingLink\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.signInRights\.test\.tsx

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.test\.ts

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.changedMeanwhile\.test\.ts

Changed

```text
Its stand-in moves to the module's port; rules move to the function
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.fieldChange\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ParentSourcesOfAConnectionAtThePortTest\.cs

Changed

```text
New home of the rows about a default saved with a connection
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ServiceNowConnectionCheckAtThePortTest\.cs

Changed

```text
New home of the rows about the ServiceNow check
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ConnectionParentSourcesScenarios\.cs

Migrated

```text
Goes; its rows run at the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice06DefaultChangeUpdatesTheFollowersScenarios\.cs

Migrated

```text
Goes; its rows run at the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs

Migrated

```text
Goes; its rows run at the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
Three rows leave the list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Changed

```text
Rows for the two new types of the host
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
Rows for the two new Contracts types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionSaveArchitectureTest\.cs

Changed

```text
Holds ConnectionChanges to the same rule as the controllers
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionSaveOptionsTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/ConnectionWriteBackRefusalsTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WriteBackLicenseGateTest\.cs

Changed

```text
Builds the controller on ConnectionChanges
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The new fields; written by the committed-schema test, not by hand
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
A row for each new field class that carries an access declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
Rows for the new types of the module
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the edges and published ports this slice adds
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the new types of the module
```

##### Agreement

supported trackers in the browser

Lighthouse\.Frontend\/src\/hooks\/useTrackersFillingEveryLevel\.ts

Consumer

Migrated

```text
Reads trackers through the module
```

time limit of a GraphQL request

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Producer

Migrated

```text
The limit of 30 seconds is now set by Lighthouse, for requests without a tracker question
```

time limit of a GraphQL request

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Consumer

UnchangedCompatible

```text
Hands over the caller's cancellation as before
```

##### Not applicable

None.

##### Boundaries

```text
Query.trackers, Mutation.checkConnection, createConnection, editConnection; the pages to create and to edit a connection
```

###### Driven ports

```text
IConnectionValidationService, IConnectionStore, IConnectionCredentials, IPredefinedAdditionalFields
```

```text
IConnectionSaveService inside Organisation set-up
```

```text
The tracker, through IConnectionCheck
```

```text
Tracker integration answers trackers and the check; Organisation set-up creates and edits and returns a ConnectionKey; both controllers -> the same Application classes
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

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

Create

```text
Adds additionalFields to Connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalField\.cs

Create

```text
Schema type of a field
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveAdditionalFieldsField\.cs

Create

```text
Mutation.saveAdditionalFields, a tracker question
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsEditInput\.cs

Create

```text
Version, fields and startUpdates
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldInput\.cs

Create

```text
A field, without id when new
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsPayload\.cs

Create

```text
Fields and version, or a refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsField\.cs

Create

```text
Adds writeBackMappings to Connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMapping\.cs

Create

```text
Schema type of a mapping with its level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveWriteBackMappingsField\.cs

Create

```text
Mutation.saveWriteBackMappings
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsEditInput\.cs

Create

```text
Version and the wanted list of one level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingInput\.cs

Create

```text
One wanted mapping
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsPayload\.cs

Create

```text
Mappings and version, or a refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackLevel\.cs

Create

```text
Level number to the stored form; refuses a level above the second
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

Extend

```text
NOT_PREMIUM, FIELD_IN_USE and NOT_ACCEPTED of the two saves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Adds the fields to its schema part
```

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/useConnectionAdditionalFields\.ts

Create

```text
The hook in its new home, over GraphQL
```

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/additionalFieldsOperations\.ts

Create

```text
The question and the save
```

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/useConnectionWriteBackMappings\.ts

Create

```text
The hook in its new home, over GraphQL
```

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackMappingsOperations\.ts

Create

```text
The question and the save
```

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.ts

Create

```text
Rules of the mapping form that need no screen
```

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.test\.ts

Create

```text
The rows that leave the component test
```

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts

Extend

```text
Goes; the module has it
```

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts

Extend

```text
Goes; the module has it
```

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.test\.tsx

Extend

```text
Goes with the hook; its cases run on the module's hook
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Extend

```text
Fields and mappings for the mapping tab
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

```text
Maps fields and mappings
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

Extend

```text
Forget and refresh for its readers
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Extend

```text
The two reads and saves
```

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Extend

```text
Offers the hooks
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Extend

```text
Uses the module
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx

Extend

```text
Uses the module and its rules
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Extend

```text
Reads the module's list
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.tsx

Extend

```text
Forgets the module's list only
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Extend

```text
Forgets the module's list only
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

```text
Forgets the module's list only
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Extend

```text
Forgets the module's list only
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.guards\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

Extend

```text
Rows the oracle repeats go
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Extend

```text
Rows the oracle repeats go
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
A row for each new field class that carries an access declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/AdditionalFieldsAndWriteBackMappingsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~AdditionalFieldsAndWriteBackMappingsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/connections src/pages/Settings/Organization/
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

None.

None.

#### Public oracle

```text
Ask connection.additionalFields and writeBackMappings and save both, with and without Premium, with a field in use removed, a field the tracker does not know, a new field without id, a level by number (0, 1 and above), startUpdates on and off, and a stale version.
```

```text
The same fields and mappings as REST. NOT_PREMIUM, FIELD_IN_USE and NOT_ACCEPTED store nothing, and the last two carry today's sentence; CHANGED_MEANWHILE keeps the other person's change. A saved list answers the new version. Units are refreshed exactly when startUpdates says so. A level above the second is refused as an invalid request.
```

```text
A field in use that is gone; a refusal without the name of the field; a stale save that stores; the mappings of one level changed by a save of the other; a refresh nobody asked for; a level above the second that is stored as another one.
```

##### Promises

P7

P8

#### Prefactoring

```text
Move the two hooks and the rules of ConnectionWriteBack that need no screen into modules/connections. Makes the change of the address below them invisible to the screens.
```

```text
The look, words, dialogs and refresh behaviour of additional fields and write-back mappings
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Settings/Organization/
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AdditionalFieldsEditTest|FullyQualifiedName~AdditionalFieldsUpdatesTest|FullyQualifiedName~WriteBackMappingsEditTest|FullyQualifiedName~MappingToANewFieldTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
D11 and D12: a mapping names its level as a number. The stored value has two forms, so 0 and 1 are taken and a level above is an invalid request. A new additional field has no id; the negative numbers of REST are not carried over, because the app saves fields and mappings apart.
```

```text
The backend rules are ready: both administrations answer named outcomes, so no backend code moves before the behaviour. saveAdditionalFields checks the fields with the tracker and carries the mark of S2; saveWriteBackMappings does not ask a tracker. Premium is handed to the mappings administration by the field, as the controller does.
```

```text
The mapping tab moves to the module's list here, with fields and mappings as part of the question. useConfiguredConnections then has no reader of the list and goes; its forget and refresh move to the module, for the create form, the edit page, the demo data page and the tab.
```

```text
Prefactoring per file. ConnectionWriteBack.tsx: its rules move to a function file of the module. useConnectionAdditionalFields.ts, useConnectionWriteBackMappings.ts: one hook each, move as they are. ConnectionAdditionalFields.tsx, ConnectionMappingTab.tsx: nothing moves.
```

```text
Slow tests. AdditionalFieldsEditTest and WriteBackMappingsEditTest (43 tests, 7.5 s) stand at the service port already; rows the new oracle repeats go. ConnectionWriteBack.test.tsx (28, 5.8 s): rules go onto the mapping functions with a .test.ts, one or two component tests stay.
```

##### Constraints

None.

##### Reuse

AdditionalFieldsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

CreateNew

```text
Adds additionalFields to Connection
```

AdditionalField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalField\.cs

CreateNew

```text
Schema type of a field
```

SaveAdditionalFieldsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveAdditionalFieldsField\.cs

CreateNew

```text
Mutation.saveAdditionalFields, a tracker question
```

AdditionalFieldsEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsEditInput\.cs

CreateNew

```text
Version, fields and startUpdates
```

AdditionalFieldInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldInput\.cs

CreateNew

```text
A field, without id when new
```

AdditionalFieldsPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsPayload\.cs

CreateNew

```text
Fields and version, or a refusal
```

WriteBackMappingsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsField\.cs

CreateNew

```text
Adds writeBackMappings to Connection
```

WriteBackMapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMapping\.cs

CreateNew

```text
Schema type of a mapping with its level
```

SaveWriteBackMappingsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveWriteBackMappingsField\.cs

CreateNew

```text
Mutation.saveWriteBackMappings
```

WriteBackMappingsEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsEditInput\.cs

CreateNew

```text
Version and the wanted list of one level
```

WriteBackMappingInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingInput\.cs

CreateNew

```text
One wanted mapping
```

WriteBackMappingsPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsPayload\.cs

CreateNew

```text
Mappings and version, or a refusal
```

WriteBackLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackLevel\.cs

CreateNew

```text
Level number to the stored form; refuses a level above the second
```

ConnectionRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

CreateNew

```text
New in S2, this slice adds to it: NOT_PREMIUM, FIELD_IN_USE and NOT_ACCEPTED of the two saves
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:17

Extend

```text
Adds the fields to its schema part
```

useConnectionAdditionalFields

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/useConnectionAdditionalFields\.ts

CreateNew

```text
The hook in its new home, over GraphQL
```

additionalFieldsOperations

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/additionalFieldsOperations\.ts

CreateNew

```text
The question and the save
```

useConnectionWriteBackMappings

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/useConnectionWriteBackMappings\.ts

CreateNew

```text
The hook in its new home, over GraphQL
```

writeBackMappingsOperations

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackMappingsOperations\.ts

CreateNew

```text
The question and the save
```

writeBackRules

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.ts

CreateNew

```text
Rules of the mapping form that need no screen
```

writeBackRules\.test

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.test\.ts

CreateNew

```text
The rows that leave the component test
```

useConnectionAdditionalFields

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts\:9

Replace

```text
Goes; the module has it
```

useConnectionWriteBackMappings

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts\:29

Replace

```text
Goes; the module has it
```

useConfiguredConnections

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts\:46

Replace

```text
Goes; its last reader moved
```

useConfiguredConnections

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.test\.tsx\:34

Replace

```text
Goes with the hook; its cases run on the module's hook
```

connectionsQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

CreateNew

```text
New in S1, this slice adds to it: Fields and mappings for the mapping tab
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

CreateNew

```text
New in S1, this slice adds to it: Maps fields and mappings
```

useConnections

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

CreateNew

```text
New in S1, this slice adds to it: Forget and refresh for its readers
```

ConnectionsApi

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

CreateNew

```text
New in S1, this slice adds to it: The two reads and saves
```

index

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

CreateNew

```text
New in S1, this slice adds to it: Offers the hooks
```

ConnectionAdditionalFields

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx\:40

Extend

```text
Uses the module
```

ConnectionWriteBack

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx\:116

Extend

```text
Uses the module and its rules
```

ConnectionMappingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx\:18

Extend

```text
Reads the module's list
```

DemoDataSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.tsx\:29

Extend

```text
Forgets the module's list only
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx\:253

Extend

```text
Forgets the module's list only
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:85

Extend

```text
Forgets the module's list only
```

EditConnectionPage

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx\:25

Extend

```text
Forgets the module's list only
```

FieldsUrl

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx\:34

Extend

```text
Its stand-in moves to the module's port
```

InUse

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.guards\.test\.tsx\:26

Extend

```text
Its stand-in moves to the module's port
```

licence

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx\:35

Extend

```text
Its stand-in moves to the module's port
```

JIRA

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:35

Extend

```text
Its stand-in moves to the module's port
```

ConnectionMappingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:72

Extend

```text
Its stand-in moves to the module's port
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:22

Extend

```text
Its stand-in moves to the module's port
```

AdditionalFieldsEditTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs\:32

Extend

```text
Rows the oracle repeats go
```

WriteBackMappingsEditTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs\:31

Extend

```text
Rows the oracle repeats go
```

type Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
A row for each new field class that carries an access declaration
```

OrganisationSetupModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:16

Extend

```text
Rows for the new types of the module
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

Changed

```text
Adds additionalFields to Connection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalField\.cs

Changed

```text
Schema type of a field
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveAdditionalFieldsField\.cs

Changed

```text
Mutation.saveAdditionalFields, a tracker question
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsEditInput\.cs

Changed

```text
Version, fields and startUpdates
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldInput\.cs

Changed

```text
A field, without id when new
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsPayload\.cs

Changed

```text
Fields and version, or a refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsField\.cs

Changed

```text
Adds writeBackMappings to Connection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMapping\.cs

Changed

```text
Schema type of a mapping with its level
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SaveWriteBackMappingsField\.cs

Changed

```text
Mutation.saveWriteBackMappings
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsEditInput\.cs

Changed

```text
Version and the wanted list of one level
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingInput\.cs

Changed

```text
One wanted mapping
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackMappingsPayload\.cs

Changed

```text
Mappings and version, or a refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/WriteBackLevel\.cs

Changed

```text
Level number to the stored form; refuses a level above the second
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionRefusalReason\.cs

Changed

```text
NOT_PREMIUM, FIELD_IN_USE and NOT_ACCEPTED of the two saves
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Adds the fields to its schema part
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/useConnectionAdditionalFields\.ts

Changed

```text
The hook in its new home, over GraphQL
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/fields\/additionalFieldsOperations\.ts

Changed

```text
The question and the save
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/useConnectionWriteBackMappings\.ts

Changed

```text
The hook in its new home, over GraphQL
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackMappingsOperations\.ts

Changed

```text
The question and the save
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.ts

Changed

```text
Rules of the mapping form that need no screen
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/mappings\/writeBackRules\.test\.ts

Changed

```text
The rows that leave the component test
```

source

Lighthouse\.Frontend\/src\/hooks\/useConnectionAdditionalFields\.ts

Migrated

```text
Goes; the module has it
```

source

Lighthouse\.Frontend\/src\/hooks\/useConnectionWriteBackMappings\.ts

Migrated

```text
Goes; the module has it
```

source

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.ts

Migrated

```text
Goes; its last reader moved
```

test

Lighthouse\.Frontend\/src\/hooks\/useConfiguredConnections\.test\.tsx

Migrated

```text
Goes with the hook; its cases run on the module's hook
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Changed

```text
Fields and mappings for the mapping tab
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Changed

```text
Maps fields and mappings
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/useConnections\.ts

Changed

```text
Forget and refresh for its readers
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
The two reads and saves
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Changed

```text
Offers the hooks
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Changed

```text
Uses the module
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.tsx

Changed

```text
Uses the module and its rules
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Changed

```text
Reads the module's list
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.tsx

Changed

```text
Forgets the module's list only
```

source

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.tsx

Changed

```text
Forgets the module's list only
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Changed

```text
Forgets the module's list only
```

source

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.tsx

Changed

```text
Forgets the module's list only
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.guards\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

Changed

```text
Rows the oracle repeats go
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Changed

```text
Rows the oracle repeats go
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The new fields; written by the committed-schema test, not by hand
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
A row for each new field class that carries an access declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the new types of the module
```

##### Agreement

list of connections in the browser

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.tsx

Consumer

Migrated

```text
Takes the forget function from the module
```

list of connections in the browser

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.tsx

Consumer

Migrated

```text
Reads the module's list
```

##### Not applicable

None.

##### Boundaries

```text
Connection.additionalFields and writeBackMappings, Mutation.saveAdditionalFields and saveWriteBackMappings; the tab with the mappings
```

###### Driven ports

```text
IAdditionalFieldsAdministration, IWriteBackMappingsAdministration inside Organisation set-up
```

```text
ILicenseService (Licensing Contracts)
```

```text
The tracker, through IConnectionCheck, when fields are saved
```

```text
field classes of Organisation set-up and the two REST controllers -> the two administrations -> Tracker integration's Contracts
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

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoards\.cs

Create

```text
Boards of a connection, or none on offer; the choice sits in the controller today
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoardsOutcome\.cs

Create

```text
Boards, no boards, or the tracker's refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionBoardFields\.cs

Create

```text
Connection.boards and board, tracker questions
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardsPayload\.cs

Create

```text
Boards or a refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardPayload\.cs

Create

```text
One board's settings or a refusal
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardRefusal\.cs

Create

```text
NO_BOARDS, or the tracker's verdict
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoiceFields\.cs

Create

```text
Query.connectionChoices for any scoped admin
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoice\.cs

Create

```text
Name, tracker and highest level on the key
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Registers the class and the fields
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsField\.cs

Create

```text
Adds defaults and supportedDefaults to Connection and ConnectionChoice
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs

Create

```text
The defaults per level; schema type ConnectionDefaults
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs

Create

```text
The closed names of the defaults, leaf and upper
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

Extend

```text
Adds additionalFields to ConnectionChoice as well
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Adds the fields to its schema part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Extend

```text
Asks ConnectionBoards
```

Lighthouse\.Frontend\/src\/modules\/connections\/boards\/boardsQuery\.ts

Create

```text
The questions for boards and one board
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts

Create

```text
The question for the choices
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Extend

```text
Defaults for the unit forms
```

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

```text
Maps a choice and the defaults
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Extend

```text
Boards and choices
```

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Extend

```text
Offers them
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx

Extend

```text
Reads boards through the module; Retry after a failure
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

```text
Reads the module's list
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx

Extend

```text
Reads the module's list
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx

Extend

```text
Reads the module's list
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

```text
Reads the choices
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Extend

```text
Reads the choices
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Loses the wizard service
```

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.ts

Extend

```text
Goes; its only reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.test\.ts

Extend

```text
Goes with the service
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Loses its stand-in
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WizardsControllerTest\.cs

Extend

```text
Builds the controller on ConnectionBoards
```

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.boardPicker\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.licenseCheck\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
A row for each new field class that carries an access declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the edges and published ports this slice adds
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BoardsAndConnectionChoicesOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~EveryTrackerQuestionIsMarkedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/connections src/components/DataRetrievalWizards src/pages/Overview
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.couldNotLoad\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Units\/unitSettingsConnections\.test\.tsx

None.

None.

#### Public oracle

```text
Ask boards and board(id) of a connection for every tracker with stand-in connectors, one of them refusing with a reason; ask connectionChoices as a System Admin, a scoped admin and a reader. In the board picker let the read fail once; open the settings of a unit as its admin, a new unit on each level, and the overview without the right.
```

```text
The same boards and the same settings of a board as REST. A tracker without boards answers NO_BOARDS; a refusal keeps the tracker's reason. connectionChoices answers name, tracker, highest level, fields, defaults and supported defaults to a scoped admin, and not-allowed to a reader; the type has no options, sign-in or usage to ask for. The picker shows its message with Retry, and Retry asks again. The settings of a unit show the same choices as before; the overview keeps its state for a caller without the right.
```

```text
A tracker with boards that answers NO_BOARDS; a general message in place of the tracker's reason; a scoped admin who gets options or is refused the choices; an empty picker after a failed read; a default or field that is missing in the settings of a unit.
```

##### Promises

P9

P10

#### Prefactoring

```text
Move the choice of the board provider and the reading of boards out of WizardsController into ConnectionBoards, asked through the connector factory instead of a list of four trackers. Makes boards over GraphQL possible on the same class, and lets a new connector offer boards without an entry here.
```

```text
The REST answers of both board addresses for the four trackers and the reason of a refused read. A CSV connection keeps its failure over REST
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WizardsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WizardsControllerTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~JiraBoardReadFailureTest|FullyQualifiedName~AzureDevOpsBoardReadFailureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/components/DataRetrievalWizards
```

#### Records

##### Decisions

```text
D6: a connection has boards when its connector is an IBoardInformationProvider. REST throws for CSV today and keeps that answer; GraphQL answers NO_BOARDS. boards and board carry the mark of S2, and the app asks them for one connection at a time.
```

```text
Who reads what. The settings tab of a unit, on both levels, reads connectionChoices, as it reads the summary over REST today. Creating a unit on any level, and the overview, read connections, because only a System Admin gets there and the picker needs the sign-in method; not-allowed stays a state of its own on the overview. The view model stays, so the readers of its fields do not change.
```

```text
The names of the defaults in the schema speak of leaf and upper units. The module maps them to the names of the view model, which stay until Story 6966 B.
```

```text
Prefactoring per file. WizardsController.cs: one class, it gives the choice of the provider away. BoardWizard.tsx, OverviewDashboard.tsx, EditTeam.tsx, EditUpperUnit.tsx, LeafUnitDetail.tsx, UpperUnitOnItsLevel.tsx: each changes one read, nothing moves, because their other content is not touched here.
```

```text
Slow tests: no class on the list has this subject. The other ConfigureOncePerConnection classes are about a unit that follows a default and wait for Story 6966. The full frontend tests run before the review, because the unit settings read connections in many files.
```

##### Constraints

None.

##### Reuse

ConnectionBoards

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoards\.cs

CreateNew

```text
Boards of a connection, or none on offer; the choice sits in the controller today
```

ConnectionBoardsOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoardsOutcome\.cs

CreateNew

```text
Boards, no boards, or the tracker's refusal
```

ConnectionBoardFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionBoardFields\.cs

CreateNew

```text
Connection.boards and board, tracker questions
```

BoardsPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardsPayload\.cs

CreateNew

```text
Boards or a refusal
```

BoardPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardPayload\.cs

CreateNew

```text
One board's settings or a refusal
```

BoardRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardRefusal\.cs

CreateNew

```text
NO_BOARDS, or the tracker's verdict
```

ConnectionChoiceFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoiceFields\.cs

CreateNew

```text
Query.connectionChoices for any scoped admin
```

ConnectionChoice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoice\.cs

CreateNew

```text
Name, tracker and highest level on the key
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:22

Extend

```text
Registers the class and the fields
```

ConnectionDefaultsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsField\.cs

CreateNew

```text
Adds defaults and supportedDefaults to Connection and ConnectionChoice
```

ConnectionDefaultsAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs

CreateNew

```text
The defaults per level; schema type ConnectionDefaults
```

ConnectionDefault

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs

CreateNew

```text
The closed names of the defaults, leaf and upper
```

AdditionalFieldsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

CreateNew

```text
New in S3, this slice adds to it: Adds additionalFields to ConnectionChoice as well
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:17

Extend

```text
Adds the fields to its schema part
```

WizardsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs\:14

Extend

```text
Asks ConnectionBoards
```

boardsQuery

Lighthouse\.Frontend\/src\/modules\/connections\/boards\/boardsQuery\.ts

CreateNew

```text
The questions for boards and one board
```

connectionChoicesQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts

CreateNew

```text
The question for the choices
```

connectionsQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

CreateNew

```text
New in S1, this slice adds to it: Defaults for the unit forms
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

CreateNew

```text
New in S1, this slice adds to it: Maps a choice and the defaults
```

ConnectionsApi

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

CreateNew

```text
New in S1, this slice adds to it: Boards and choices
```

index

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

CreateNew

```text
New in S1, this slice adds to it: Offers them
```

BoardWizard

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx\:29

Extend

```text
Reads boards through the module; Retry after a failure
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:69

Extend

```text
Reads the module's list
```

EditTeamPage

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:28

Extend

```text
Reads the module's list
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:222

Extend

```text
Reads the module's list
```

LeafUnitDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:89

Extend

```text
Reads the choices
```

UpperUnitOnItsLevel

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:74

Extend

```text
Reads the choices
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:155

Extend

```text
Loses the wizard service
```

WizardService

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.ts\:13

Replace

```text
Goes; its only reader moved
```

WizardService

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.test\.ts\:10

Replace

```text
Goes with the service
```

unanswered

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:42

Extend

```text
Loses its stand-in
```

WizardsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WizardsControllerTest\.cs\:12

Extend

```text
Builds the controller on ConnectionBoards
```

BoardWizard

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.test\.tsx\:19

Extend

```text
Its stand-in moves to the module's port
```

NO\_BOARDS\_FOR\_THIS\_SIGN\_IN

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.boardPicker\.test\.tsx\:16

Extend

```text
Its stand-in moves to the module's port
```

theLicense

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:26

Extend

```text
Its stand-in moves to the module's port
```

held

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx\:38

Extend

```text
Its stand-in moves to the module's port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx\:340

Extend

```text
Its stand-in moves to the module's port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx\:101

Extend

```text
Its stand-in moves to the module's port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx\:180

Extend

```text
Its stand-in moves to the module's port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx\:138

Extend

```text
Its stand-in moves to the module's port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.licenseCheck\.test\.tsx\:21

Extend

```text
Its stand-in moves to the module's port
```

PortfolioDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:226

Extend

```text
Its stand-in moves to the module's port
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx\:140

Extend

```text
Its stand-in moves to the module's port
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx\:12

Extend

```text
Its stand-in moves to the module's port
```

TeamDetail

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.test\.tsx\:153

Extend

```text
Its stand-in moves to the module's port
```

EditTeam

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx\:165

Extend

```text
Its stand-in moves to the module's port
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:32

Extend

```text
Its stand-in moves to the module's port
```

navigate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx\:12

Extend

```text
Its stand-in moves to the module's port
```

type Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
A row for each new field class that carries an access declaration
```

TrackerIntegrationMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:11

Extend

```text
Rows for the new types of the module
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Extend

```text
Rows for the edges and published ports this slice adds
```

OrganisationSetupModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs\:16

Extend

```text
Rows for the new types of the module
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoards\.cs

Changed

```text
Boards of a connection, or none on offer; the choice sits in the controller today
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionBoardsOutcome\.cs

Changed

```text
Boards, no boards, or the tracker's refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionBoardFields\.cs

Changed

```text
Connection.boards and board, tracker questions
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardsPayload\.cs

Changed

```text
Boards or a refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardPayload\.cs

Changed

```text
One board's settings or a refusal
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/BoardRefusal\.cs

Changed

```text
NO_BOARDS, or the tracker's verdict
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoiceFields\.cs

Changed

```text
Query.connectionChoices for any scoped admin
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionChoice\.cs

Changed

```text
Name, tracker and highest level on the key
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Registers the class and the fields
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsField\.cs

Changed

```text
Adds defaults and supportedDefaults to Connection and ConnectionChoice
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs

Changed

```text
The defaults per level; schema type ConnectionDefaults
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs

Changed

```text
The closed names of the defaults, leaf and upper
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/AdditionalFieldsField\.cs

Changed

```text
Adds additionalFields to ConnectionChoice as well
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Adds the fields to its schema part
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Changed

```text
Asks ConnectionBoards
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/boards\/boardsQuery\.ts

Changed

```text
The questions for boards and one board
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts

Changed

```text
The question for the choices
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Changed

```text
Defaults for the unit forms
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Changed

```text
Maps a choice and the defaults
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
Boards and choices
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Changed

```text
Offers them
```

source

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.tsx

Changed

```text
Reads boards through the module; Retry after a failure
```

source

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Changed

```text
Reads the module's list
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx

Changed

```text
Reads the module's list
```

source

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx

Changed

```text
Reads the module's list
```

source

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Changed

```text
Reads the choices
```

source

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Changed

```text
Reads the choices
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
Loses the wizard service
```

source

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.ts

Migrated

```text
Goes; its only reader moved
```

test

Lighthouse\.Frontend\/src\/services\/Api\/WizardService\.test\.ts

Migrated

```text
Goes with the service
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Changed

```text
Loses its stand-in
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WizardsControllerTest\.cs

Changed

```text
Builds the controller on ConnectionBoards
```

test

Lighthouse\.Frontend\/src\/components\/DataRetrievalWizards\/BoardWizard\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.boardPicker\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.licenseCheck\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetail\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The new fields; written by the committed-schema test, not by hand
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
A row for each new field class that carries an access declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
Rows for the new types of the module
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the edges and published ports this slice adds
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the new types of the module
```

##### Agreement

connections of a unit form in the browser

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Consumer

Migrated

```text
Reads the choices
```

connections of a unit form in the browser

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Consumer

Migrated

```text
Reads the choices
```

IBoardInformationProvider

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/IBoardInformationProvider\.cs

Producer

UnchangedCompatible

```text
The four connectors implement it already
```

##### Not applicable

None.

##### Boundaries

```text
Connection.boards, Connection.board(id), Query.connectionChoices; the board picker, the settings and creation of a unit, the overview
```

###### Driven ports

```text
IWorkTrackingConnectorFactory with IBoardInformationProvider
```

```text
IConnectionReader
```

```text
The tracker, through its connector
```

```text
field classes and WizardsController -> ConnectionBoards -> the connector factory; Organisation set-up adds fields and defaults to both connection types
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

None.

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInFields\.cs

Create

```text
Mutation.startTrackerSignIn and endTrackerSignIn
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInPayload\.cs

Create

```text
The address to open, or NOT_PREMIUM
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/EndTrackerSignInPayload\.cs

Create

```text
Ended, or NOT_PREMIUM
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealthFields\.cs

Create

```text
Query.connectionHealth and Mutation.testConnection
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealth\.cs

Create

```text
Schema type of a connection's health
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Adds the fields to its schema part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionHealthController\.cs

Extend

```text
The replaced actions get the mark
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
The deprecation marks, written by the document writer
```

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.ts

Create

```text
The one start of a sign-in, over GraphQL
```

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.test\.ts

Create

```text
The tests of the hook in its new home
```

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/signInOperations\.ts

Create

```text
The two changes
```

Lighthouse\.Frontend\/src\/modules\/connections\/health\/connectionHealthOperations\.ts

Create

```text
The read and the test
```

Lighthouse\.Frontend\/src\/modules\/connections\/health\/ConnectionHealth\.ts

Create

```text
The shape the popover shows
```

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Extend

```text
Sign-in and health
```

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Extend

```text
Offers them
```

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.ts

Extend

```text
Moves into the module
```

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.test\.ts

Extend

```text
Moves with the hook
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.tsx

Extend

```text
Uses the one hook
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.tsx

Extend

```text
Signs out through the module
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/SignInAlert\.tsx

Extend

```text
Uses the hook from the module
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.tsx

Extend

```text
Uses the hook from the module
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

```text
Uses the one hook
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/useTaskManagerPopover\.ts

Extend

```text
Reads and tests health through the module; stays silent on a failure
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ConnectionsSection\.tsx

Extend

```text
Takes the shape from the module
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/connectionHealthWording\.ts

Extend

```text
Takes the shape from the module
```

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.test\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.test\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionHealthService\.ts

Extend

```text
Goes; its last reader moved
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Loses the services
```

Lighthouse\.Frontend\/src\/services\/Api\/ResponseShapeGuard\.test\.ts

Extend

```text
Loses the rows of the service that is gone
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Loses their stand-ins
```

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.outcomes\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.trackerName\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

```text
Its stand-in moves to the module's port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BrokenCredentialsAtThePortTest\.cs

Create

```text
New home of the rows about a broken credential
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoScenarios\.cs

Extend

```text
Goes; its rows run at the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs

Extend

```text
Goes with the scenarios
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
One row leaves the list
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
A row for each new field class that carries an access declaration
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Rows for the new types of the module
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for the edges and published ports this slice adds
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/TrackerSignInAndConnectionHealthOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~TrackerSignInAndConnectionHealthOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ConnectionRoutesAreDeprecatedTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~OpenApiExactDocumentTest|FullyQualifiedName~OpenApiCommittedDocumentTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/connections src/components/Common/Connections/ src/components/App/Header
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/ConnectionRoutesAreDeprecatedTest\.cs

Lighthouse\.Frontend\/src\/modules\/connections\/signInAndHealth\.test\.ts

None.

None.

#### Public oracle

```text
Ask startTrackerSignIn, endTrackerSignIn, connectionHealth and testConnection as System Admin and as others, with and without Premium, for stored and missing connections, with a provider and a connector as stand-ins. Read the API description. In the browser sign in from the create form, the banner and the alert, sign out, and open the task popover with a failing health read.
```

```text
The address to open at the provider, the same as over REST; signing out ends the stored sign-in. Without Premium both answer NOT_PREMIUM. Health and a test answer the same state and words as REST, and a test stores its verdict. not-allowed comes before not-found. Every replaced address in the API description is deprecated and answers as before; the callback is not. The popover stays silent when health cannot be read.
```

```text
A token in an answer; a sign-in that ends without Premium; a health state other than REST; a verdict that is not stored; a replaced address without the mark or the callback with it; a REST answer that changed.
```

##### Promises

P11

P14

#### Prefactoring

```text
Bring the three starts of a sign-in (create form, OAuthAuthForm, useOAuthSignIn) onto the one hook useOAuthSignIn. Makes the change to GraphQL one place.
```

```text
The pop-up, its messages, the reconnect banner and the alert about missing rights
```

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/hooks/useOAuthSignIn.test.ts src/components/Common/Connections/ src/components/Common/Connection/
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~OAuthControllerTest|FullyQualifiedName~SigningInAtThePortTest|FullyQualifiedName~RenewingAndEndingASignInTest|FullyQualifiedName~ConnectionHealthAtThePortTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
No backend logic has to leave a controller here: signing in, signing out and health are behind Application ports already. Only the Premium rule sits in an HTTP attribute, LicenseGuard; the field asks ILicenseService.CanUsePremiumFeatures and answers NOT_PREMIUM. The REST route names a provider key it does not use, so the mutation takes only the connection.
```

```text
P14: [ReplacedByGraphQl] goes on every replaced action of the seven controllers, not on the callback. api/latest/connectionhealth has no v1 route and is not in openapi/v1.json, because LatestRouteFilter leaves such addresses out. It gets the mark in the code, checked on the attribute, and the document cannot show it. No v1 route is added for it.
```

```text
The remaining three old services go with their tests and stand-ins; WizardService went in S4. The item type step of the create form keeps reading over connectionMappingService until Story 6966 A.
```

```text
Prefactoring per file. ConnectionHealthService.ts and OAuthService.ts hold an interface and its class; both files go, so nothing is split. OAuthAuthForm.tsx, CreateConnectionWizard.tsx: the start of a sign-in moves to the hook. useTaskManagerPopover.ts, ReconnectBanner.tsx, useOAuthSignIn.ts: nothing is split. The controllers get only the mark.
```

```text
Slow tests. Slice05AnyBrokenCredentialSaysSoTest (17 tests, 5.6 s) does start a host, one per fixture, through TaskManagerHostPerFixtureAcceptanceTest, and is on the list of host users. It moves to the service port on the health query and check; its row leaves the list. The E2E spec of the sign-in runs at the end of the slice.
```

##### Constraints

None.

##### Reuse

TrackerSignInFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInFields\.cs

CreateNew

```text
Mutation.startTrackerSignIn and endTrackerSignIn
```

TrackerSignInPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInPayload\.cs

CreateNew

```text
The address to open, or NOT_PREMIUM
```

EndTrackerSignInPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/EndTrackerSignInPayload\.cs

CreateNew

```text
Ended, or NOT_PREMIUM
```

ConnectionHealthFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealthFields\.cs

CreateNew

```text
Query.connectionHealth and Mutation.testConnection
```

ConnectionHealth

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealth\.cs

CreateNew

```text
Schema type of a connection's health
```

TrackerIntegrationModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs\:22

Extend

```text
Adds the fields to its schema part
```

WorkTrackingSystemConnectionsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs\:24

Extend

```text
The replaced actions get the mark
```

WorkTrackingSystemConnectionController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs\:27

Extend

```text
The replaced actions get the mark
```

ConnectionAdditionalFieldsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs\:13

Extend

```text
The replaced actions get the mark
```

ConnectionWriteBackMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs\:15

Extend

```text
The replaced actions get the mark
```

WizardsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs\:14

Extend

```text
The replaced actions get the mark
```

OAuthController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs\:14

Extend

```text
The replaced actions get the mark
```

ConnectionHealthController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionHealthController\.cs\:20

Extend

```text
The replaced actions get the mark
```

openapi

Lighthouse\.Backend\/openapi\/v1\.json\:2

Extend

```text
The deprecation marks, written by the document writer
```

useOAuthSignIn

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.ts

CreateNew

```text
The one start of a sign-in, over GraphQL
```

useOAuthSignIn\.test

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.test\.ts

CreateNew

```text
The tests of the hook in its new home
```

signInOperations

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/signInOperations\.ts

CreateNew

```text
The two changes
```

connectionHealthOperations

Lighthouse\.Frontend\/src\/modules\/connections\/health\/connectionHealthOperations\.ts

CreateNew

```text
The read and the test
```

ConnectionHealth

Lighthouse\.Frontend\/src\/modules\/connections\/health\/ConnectionHealth\.ts

CreateNew

```text
The shape the popover shows
```

ConnectionsApi

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

CreateNew

```text
New in S1, this slice adds to it: Sign-in and health
```

index

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

CreateNew

```text
New in S1, this slice adds to it: Offers them
```

useOAuthSignIn

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.ts\:32

Replace

```text
Moves into the module
```

useOAuthSignIn

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.test\.ts\:39

Replace

```text
Moves with the hook
```

OAuthAuthForm

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.tsx\:35

Extend

```text
Uses the one hook
```

ReconnectBanner

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.tsx\:25

Extend

```text
Signs out through the module
```

SignInAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/SignInAlert\.tsx\:14

Extend

```text
Uses the hook from the module
```

WriteConsentAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.tsx\:28

Extend

```text
Uses the hook from the module
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:85

Extend

```text
Uses the one hook
```

useTaskManagerPopover

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/useTaskManagerPopover\.ts\:75

Extend

```text
Reads and tests health through the module; stays silent on a failure
```

ConnectionsSection

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ConnectionsSection\.tsx\:63

Extend

```text
Takes the shape from the module
```

ACTIVITY\_LABEL

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/connectionHealthWording\.ts\:6

Extend

```text
Takes the shape from the module
```

WorkTrackingSystemService

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts\:127

Replace

```text
Goes; its last reader moved
```

WorkTrackingSystemService

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.test\.ts\:18

Replace

```text
Goes; its last reader moved
```

OAuthService

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.ts\:16

Replace

```text
Goes; its last reader moved
```

OAuthService

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.test\.ts\:8

Replace

```text
Goes; its last reader moved
```

ConnectionHealthService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionHealthService\.ts\:28

Replace

```text
Goes; its last reader moved
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:155

Extend

```text
Loses the services
```

mockedAxios

Lighthouse\.Frontend\/src\/services\/Api\/ResponseShapeGuard\.test\.ts\:10

Extend

```text
Loses the rows of the service that is gone
```

unanswered

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:42

Extend

```text
Loses their stand-ins
```

TaskManagerIcon

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx\:312

Extend

```text
Its stand-in moves to the module's port
```

OAuthAuthForm

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.test\.tsx\:43

Extend

```text
Its stand-in moves to the module's port
```

ReconnectBanner

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.test\.tsx\:58

Extend

```text
Its stand-in moves to the module's port
```

WriteConsentAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.test\.tsx\:188

Extend

```text
Its stand-in moves to the module's port
```

WriteConsentAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.outcomes\.test\.tsx\:46

Extend

```text
Its stand-in moves to the module's port
```

WriteConsentAlert

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.trackerName\.test\.tsx\:10

Extend

```text
Its stand-in moves to the module's port
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:383

Extend

```text
Its stand-in moves to the module's port
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx\:338

Extend

```text
Its stand-in moves to the module's port
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx\:59

Extend

```text
Its stand-in moves to the module's port
```

Access

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx\:59

Extend

```text
Its stand-in moves to the module's port
```

TheConnectionsTab

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:75

Extend

```text
Its stand-in moves to the module's port
```

BrokenCredentialsAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BrokenCredentialsAtThePortTest\.cs

CreateNew

```text
New home of the rows about a broken credential
```

Slice05AnyBrokenCredentialSaysSoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoScenarios\.cs\:27

Replace

```text
Goes; its rows run at the port
```

Slice05AnyBrokenCredentialSaysSoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs\:39

Replace

```text
Goes with the scenarios
```

HostUsersStillToMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:10

Extend

```text
One row leaves the list
```

type Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
The new fields; written by the committed-schema test, not by hand
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
A row for each new field class that carries an access declaration
```

TrackerIntegrationMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs\:11

Extend

```text
Rows for the new types of the module
```

TrackerIntegrationModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs\:31

Extend

```text
Rows for the edges and published ports this slice adds
```

##### Impact

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInFields\.cs

Changed

```text
Mutation.startTrackerSignIn and endTrackerSignIn
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/TrackerSignInPayload\.cs

Changed

```text
The address to open, or NOT_PREMIUM
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/EndTrackerSignInPayload\.cs

Changed

```text
Ended, or NOT_PREMIUM
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealthFields\.cs

Changed

```text
Query.connectionHealth and Mutation.testConnection
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/GraphQl\/ConnectionHealth\.cs

Changed

```text
Schema type of a connection's health
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Changed

```text
Adds the fields to its schema part
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionsController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WorkTrackingSystemConnectionController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionAdditionalFieldsController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionWriteBackMappingsController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/WizardsController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

Changed

```text
The replaced actions get the mark
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionHealthController\.cs

Changed

```text
The replaced actions get the mark
```

openapi

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
The deprecation marks, written by the document writer
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.ts

Changed

```text
The one start of a sign-in, over GraphQL
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/useOAuthSignIn\.test\.ts

Changed

```text
The tests of the hook in its new home
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/sign\-in\/signInOperations\.ts

Changed

```text
The two changes
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/health\/connectionHealthOperations\.ts

Changed

```text
The read and the test
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/health\/ConnectionHealth\.ts

Changed

```text
The shape the popover shows
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/ConnectionsApi\.ts

Changed

```text
Sign-in and health
```

source

Lighthouse\.Frontend\/src\/modules\/connections\/index\.ts

Changed

```text
Offers them
```

source

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.ts

Migrated

```text
Moves into the module
```

test

Lighthouse\.Frontend\/src\/hooks\/useOAuthSignIn\.test\.ts

Migrated

```text
Moves with the hook
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.tsx

Changed

```text
Uses the one hook
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.tsx

Changed

```text
Signs out through the module
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/SignInAlert\.tsx

Changed

```text
Uses the hook from the module
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.tsx

Changed

```text
Uses the hook from the module
```

source

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Changed

```text
Uses the one hook
```

source

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/useTaskManagerPopover\.ts

Changed

```text
Reads and tests health through the module; stays silent on a failure
```

source

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ConnectionsSection\.tsx

Changed

```text
Takes the shape from the module
```

source

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/connectionHealthWording\.ts

Changed

```text
Takes the shape from the module
```

source

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.ts

Migrated

```text
Goes; its last reader moved
```

test

Lighthouse\.Frontend\/src\/services\/Api\/WorkTrackingSystemService\.test\.ts

Migrated

```text
Goes; its last reader moved
```

source

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.ts

Migrated

```text
Goes; its last reader moved
```

test

Lighthouse\.Frontend\/src\/services\/Api\/OAuthService\.test\.ts

Migrated

```text
Goes; its last reader moved
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionHealthService\.ts

Migrated

```text
Goes; its last reader moved
```

source

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
Loses the services
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ResponseShapeGuard\.test\.ts

Changed

```text
Loses the rows of the service that is gone
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Changed

```text
Loses their stand-ins
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/OAuthAuthForm\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/ReconnectBanner\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.outcomes\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.trackerName\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Changed

```text
Its stand-in moves to the module's port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BrokenCredentialsAtThePortTest\.cs

Changed

```text
New home of the rows about a broken credential
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoScenarios\.cs

Migrated

```text
Goes; its rows run at the port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs

Migrated

```text
Goes with the scenarios
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
One row leaves the list
```

schema

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
The new fields; written by the committed-schema test, not by hand
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
A row for each new field class that carries an access declaration
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Changed

```text
Rows for the new types of the module
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for the edges and published ports this slice adds
```

##### Agreement

openapi\/v1\.json

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

Producer

Migrated

```text
Deprecation marks only; no breaking change
```

openapi\/v1\.json

\.github\/scripts\/openapi\-contract\.mjs

Consumer

UnchangedCompatible

```text
Compares the documents; a deprecation is no breaking change
```

##### Not applicable

None.

##### Boundaries

```text
Mutation.startTrackerSignIn, endTrackerSignIn, testConnection, Query.connectionHealth; the create form, the banner, the alert and the task popover
```

###### Driven ports

```text
IOAuthSignIn, IStoredOAuthGrant, IConnectionHealthQuery, IConnectionHealthCheck
```

```text
ILicenseService (Licensing Contracts)
```

```text
The tracker, when a connection is tested
```

```text
field classes and the REST controllers -> the same Application ports; the callback stays in OAuthController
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

None.

##### Contract tests

None.

## ADRs

None.
