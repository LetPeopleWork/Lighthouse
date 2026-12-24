# Architecture brief: epic\-6959\-graphql\-foundation\-and\-reports

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
One schema at /api/graphql in the one process. Each module adds its part from Modules/<Module>/Adapters/GraphQl and names another module's things by key only. GraphQL types are the module's own types; no domain type, stored entity or REST DTO is exposed.
```

#### D2

```text
Unit is one type for every level and holds only its key, level and number. Its underlying value is the shared-kernel UnitId, so a module adds a field by the schema name Unit and reads UnitId as the parent, without naming a type of Organisation set-up. Unit and the entry field unit belong to Organisation set-up.
```

#### D3

```text
Access is checked before existence. The right is found from the level by RightOnLevel and asked of IRbacAdministrationService; only then does IUnitReader.Exists run. unit is null with an error of code not-allowed or not-found. A level without a right mapping (0 or below) is not-found. UnitId.Role is never read before the mapping has answered, because it throws for such a level.
```

#### D4

```text
RightOnLevel in Modules/Access/Contracts owns which right counts on which level. RbacGuardAttribute and the GraphQL check both ask it, so the rule has one owner.
```

#### D5

```text
Every field on Query, on Mutation and on Unit declares how it checks access. The check that enforces the declaration lives in Modules/Access/Adapters/GraphQl. A field without a declaration is named by a test over the built schema, so a field added later is covered too.
```

#### D6

```text
Carriers: access answer is allowed, not-allowed or not-found, owned by Access; the list is ReportOutcome of ReportList from IReportQueries.List, translated by Reports into its own GraphQL types; an unexpected exception becomes one general error, owned by the host set-up. No state is kept per process.
```

#### D7

```text
The schema is written from the code to Lighthouse.Frontend/schema.graphql and committed with LF only. LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1 rewrites it on a developer machine and never on CI, as OpenApiDocumentWriter does. Frontend types are generated from that file into src/generated, are ignored by git, and are generated first by build, build-docker, dev, test, test:fast and test:coverage. The generation runs without package install scripts.
```

#### D8

```text
The frontend asks through askGraphQl, which turns not-allowed into ApiError 403, not-found into ApiError 404, and any other failure or an unreachable server into the ApiError the screens know. ReportsApi is the module's narrow port with the method names of ReportService. In this slice getReports runs over GraphQL without a way back to REST; the other methods still go to ReportService.
```

#### D9

```text
Report files move with git mv, names kept: src/pages/Common/Reports/** to src/modules/reports/unit/**, src/pages/Reports/** to src/modules/reports/all/**, src/models/Reports/** to src/modules/reports/models/**. This mapping authorises every file under those three folders. Other code imports the module through src/modules/reports/index.ts. The test kits stay in src/tests.
```

#### D10

```text
No formal model: the slice adds no state, order, protocol or concurrency. The access answer is one total function over three classes of level, right or no right, and unit present or absent, so finite tests cover every class. Nothing is claimed as proved.
```

#### D11

```text
Each request hands the executor the signed-in user (SetUser), the services of its own scope (SetServices) and RequestAborted. AddCostAnalyzer is called explicitly, because without it the core runs a query of any cost and ignores the limits; the package default limits stay, with EnforceCostLimits true. IncludeExceptionDetails is false in every environment, because its default follows an attached debugger. Introspection is off, because the committed schema file serves readers and tools; __typename keeps working.
```

#### D12

```text
The log names the operation only when operationName is a GraphQL name (a letter or underscore, then letters, digits or underscores) of at most 100 characters; otherwise it says unnamed. Query text and variables are never logged.
```

#### D13

```text
The declarations are two plain attributes in Modules/Access/Contracts: UnitRead, and ChecksAccessItself with a written reason. They derive from System.Attribute only and name no Hot Chocolate type. Access reads them while the schema is built and puts its check in front of the resolver. A declaration for writing comes with the first operation that writes.
```

#### D14

```text
Endpoint: our own MapPost in Platform/Host runs Hot Chocolate's core. It takes one JSON object with query, operationName and variables; other properties are ignored. Answers: 405 for another method; 415 when the content type is not application/json, so uploads and plain browser forms are refused; 413 above 100 KB, counted by the endpoint while it reads; 400 for unreadable JSON, an array, no query text, an operationName that is not text, or variables that are not an object. Once the schema has run the request the answer is 200 with application/json, also when it holds errors. A refused body gets the GraphQL error shape without exception text.
```

#### D15

```text
Sign-in comes from the existing fallback policy. MVC filters do not run here, so blocked mode has its own endpoint filter in Access with the same status and text as BlockedModeFilter, and only while sign-in is on. Program.cs adds it to the address, because the platform may not name a context's adapter.
```

#### D16

```text
level and number on Unit are resolver methods of UnitType marked ChecksAccessItself, because they only give back the key the caller named and unit has already checked the right. The shared-kernel UnitId stays without attributes.
```

### Constraints

#### K1

```text
Without the right the answer is not allowed, whether or not the unit exists. With the right a missing unit is not found, and never the unit with the same number on another level.
```

#### K2

```text
Level and number are 32-bit whole numbers with no further range in the schema. Level 1 is the leaf level, every number above 1 is an upper level, 0 and below names no level.
```

#### K3

```text
Approved text for a unit's list: You don't have access to these reports. It stands in the place and style of today's could-not-load message. Nothing else a user sees changes, and the text for one report is not part of this slice.
```

#### K4

```text
No name in the schema contains Team or Portfolio, and the old ownerKind is not carried over.
```

#### K5

```text
The REST endpoints keep working unchanged. The OpenAPI document does not change.
```

#### K6

```text
GraphQL works with API keys and may still change. No usage-data event.
```

#### K7

```text
Behaviour-free work goes first in commits of its own: the right mapping, then the file move. The move commit holds renames and import lines only.
```

#### K8

```text
Program size and cold start are compared before and after; the time a cold start takes is measured, no limit is set.
```

#### K9

```text
Packages: HotChocolate, HotChocolate.CostAnalysis and HotChocolate.Transport.Formatters 16.8.3, all MIT. HotChocolate.AspNetCore and HotChocolate.AspNetCore.Pipeline are not used, directly or through another package, because they bring ChilliCream.Nitro.App under a licence of its own. A target in the csproj stops the build when a ChilliCream package is among the files to ship. The generated attribution list covers the MIT packages, so NOTICE stays unchanged.
```

#### K10

```text
Oracles drive the schema in process with the real access rules and no web host. Each request gets a service scope of its own, because the executor refuses a second request in the same scope. One wire contract test starts a host, on WireContractTest; every body that is refused is tested on GraphQlRequestBody without a host.
```

### Reuse

None.

### Impact

None.

### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
New contract, written from the code.
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Consumer

Migrated

```text
The first query generated and checked against the schema.
```

Report list of a unit over REST

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

Producer

UnchangedCompatible

```text
Keeps answering as today for clients and scripts.
```

Report list of a unit in the frontend

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Producer

Migrated

```text
Answers the same list shape to the hooks.
```

Report list of a unit in the frontend

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx

Consumer

UnchangedCompatible

```text
Reads the same query and shape; only the import changes.
```

Report list of a unit in the frontend

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

Consumer

UnchangedCompatible

```text
Counts the same list; only the import changes.
```

Right on a level

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Consumer

Migrated

```text
Asks RightOnLevel instead of its own copy; every REST answer stays.
```

GraphQL over HTTP

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Producer

Migrated

```text
New contract: one JSON object by POST, with the recorded status codes.
```

GraphQL over HTTP

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

Consumer

Migrated

```text
Sends that object and reads the error code from an answer with status 200.
```

### Not applicable

None.

### Boundaries

```text
The GraphQL schema: unit(level, number) and the reports field on Unit, run in process or over POST /api/graphql
```

#### Driven ports

```text
IRbacAdministrationService
```

```text
IUnitReader
```

```text
IReportQueries
```

```text
IAuthModeResolver
```

```text
A module's GraphQL adapter depends on its own Application, on the Contracts of other contexts and on the shared kernel. Application and Domain never name Hot Chocolate. The host set-up maps the address and names modules only.
```

#### Failures

None.

### Observations

```text
The answer to a query for a unit's reports
```

data for unit\, or null with one error code

```text
Two units whose lists hold the same values; why a right is missing; whether a refused unit exists
```

```text
The answer of the address to one HTTP request
```

status and body

```text
Which internal step refused, or what exception was thrown
```

```text
The schema text built from the code
```

text

```text
Whether a field's check runs, only that it is declared
```

```text
What the Reports tab shows
```

loading look\, list\, empty text\, could\-not\-load text with Retry\, or no\-access text without Retry

```text
A slow answer from one that never comes
```

### Equality

answer to a unit query

```text
Two answers are equal when their data and their error codes are equal; message wording, timing and trace ids do not count.
```

schema text

```text
Byte for byte, with LF line ends and one final newline.
```

### Constructors

RightOnLevel\.For

\(LevelId level\, RbacGuardRequirement leafUnitRight\) \-\> RbacGuardRequirement or none

unit

\(level\: Int\!\, number\: Int\!\) \-\> Unit or null with code not\-allowed or not\-found

Unit\.reports

UnitId \-\> UnitReports \{ reports creationBlockedByCap communityCap \}

### Laws

None.

### Refuted

```text
A denied read is told not found, as REST does.
```

```text
The answer then cannot tell a missing right from a missing unit, and the screen cannot say which it is.
```

```text
A caller without the right on a stored unit of level 2 reads not found and believes the unit was deleted.
```

```text
A guard on the entry field unit alone protects every field below it.
```

```text
The access rule belongs to each field a module adds, not to the path that leads there.
```

```text
A later entry field returns a Unit without the guard; its reports field would answer for a unit the caller may not read.
```

### Claims

None.

### States

Admitted

```text
A unit of any level from 1 up, read with the right: its list, also when empty
```

None.

Admitted

```text
No access rules in force: everybody reads every stored unit
```

None.

Excluded

```text
A Unit with a level or number other than the one asked for
```

None.

Excluded

```text
A field on Query, Mutation or Unit without a declared check: the fast tests name it
```

None.

Excluded

```text
An answer with exception text, stack or type name
```

None.

Unknown

```text
Whether the program starts and answers on Windows, macOS, Standalone and PostgreSQL; the packaging and verify workflows show it
```

Maintainer\, through CI

### Models

None.

### Closure

```text
A reader without the right never gets data of a unit nor learns that it exists
```

Safety

Pass

DesignedNotBuilt

```text
unit and Unit.reports carry UnitRead -> the check in Access runs before the resolver -> RightOnLevel -> IRbacAdministrationService -> not-allowed. A field without a declaration is named by the schema test.
```

##### Evidence

None.

```text
A stored unit with reports gives its list
```

Inhabitation

Pass

DesignedNotBuilt

```text
UnitId from the arguments -> IUnitReader.Exists -> IReportQueries.List -> UnitReports.
```

##### Evidence

None.

```text
The list reaches the Reports tab
```

PublicReachability

Pass

DesignedNotBuilt

```text
unit query at /api/graphql -> askGraphQl -> ReportsApi.getReports -> useOwnerReports -> ReportsTab. The no-access text is reached when the right goes away while the page is open, because the unit page itself refuses first.
```

##### Evidence

None.

```text
A query ends
```

Liveness

Pass

Indeterminate

```text
Not applicable: one bounded request and answer with no waiting on another party's progress.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: the right stays while the page is open
```

```text
No data after the right is gone on the next read
```

```text
The list shown before the refusal stays dimmed until the answer comes
```

```text
The old list shown as current after a refusal
```

```text
One read may race with the change of the right
```

Reports module

#### Y2

Stressor

```text
Assumption negated: resolvers do not throw
```

```text
The general error, and the exception in the log
```

```text
The list shows its could-not-load text with Retry
```

```text
Exception text in the answer
```

```text
Operators need the log to see the cause
```

Host set\-up

#### Y3

Stressor

```text
Assumption negated: one query is cheap
```

```text
Other requests keep being served
```

```text
A query above the cost limit is refused before it runs
```

```text
Limits switched off to let a query pass
```

```text
The default limits are not tuned to our data
```

Host set\-up

#### Y4

Stressor

```text
Assumption negated: browser and server have the same version
```

```text
Data stays correct
```

```text
An old tab shows its could-not-load look until reloaded
```

```text
A wrong value shown because a field changed its meaning
```

```text
Known and accepted until the schema is stable
```

Reports module

#### Y5

Bypass

```text
An answer to an MVC request passes filters that this address does not
```

```text
Blocked mode and safe errors hold here through their own checks
```

```text
Different body shape from REST
```

```text
A protection of the REST address missing here
```

```text
A filter added to MVC later must be asked for here as well
```

Host set\-up

#### Y6

Bypass

```text
Only the committed schema file changes, so the backend tests are not selected
```

```text
The frontend run still checks its queries against the file
```

```text
None once the file is in the backend selection rule
```

```text
A schema file that differs from the code on main
```

```text
None
```

CI selection rule

#### Y7

SinglePointOfFailure

```text
The generation of the frontend types
```

```text
Every build and test command generates first
```

```text
The command stops and names the query and the field
```

```text
A build with stale types
```

```text
An IDE run outside the scripts needs one generation by hand
```

Frontend build

### Architectural tests

#### T1

```text
Every field on Query, Mutation and Unit declares how it checks access, read from the built schema; a field without it, or a marker without a real reason, is named
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/GraphQlFieldsDeclareTheirAccessTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~GraphQlFieldsDeclareTheirAccessTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
A context reaches another context only through its Contracts, so no module names another module's schema types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ContextContractsArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T3

```text
The Reports module never sees who is asking
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

#### T4

```text
The committed schema equals the schema the code builds, and no name in it contains Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The schema text built from the code
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~CommittedGraphQlSchemaTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T5

```text
The frontend's queries fit the committed schema; one that asks for an unknown field stops the build and is named
```

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

```text
The build ends with the query and the field named
```

Lighthouse\.Frontend\/codegen\.ts

```text
pnpm --dir Lighthouse.Frontend build-docker
```

#### T6

```text
The address keeps the protections of the REST address
```

GraphQL over HTTP

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

```text
Not signed in 401; blocked mode 403; a valid API key is answered; GET 405; a form 415; a batch 400; a query above the cost limit is refused with 200 and an error; an unexpected exception gives a general error without its text
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~GraphQlAddressWireContractTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RightOnLevel\.cs

Create

```text
Which right counts on which level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Create

```text
Enforces the declared check on a field
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/GraphQlBlockedMode\.cs

Create

```text
Refuses this address in blocked mode
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

Create

```text
The entry field unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs

Create

```text
The type Unit with its key
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs

Create

```text
Adds reports to Unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

Create

```text
The list with its cap facts as a GraphQL type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

Create

```text
One listed report as a GraphQL type, without ownerKind
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Create

```text
Schema set-up: cost analyser, no introspection, no exception details
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/UnexpectedGraphQlErrors\.cs

Create

```text
Turns an unexpected exception into a general error and logs it
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Extend

```text
Asks RightOnLevel
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Registers the GraphQL check
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

```text
Registers its schema part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers its schema part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Adds and maps the address
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Extend

```text
The three Hot Chocolate core packages and the build check that refuses a ChilliCream package
```

Lighthouse\.Backend\/Lighthouse\.Backend\/packages\.lock\.json

Extend

```text
Written by restore
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/packages\.lock\.json

Extend

```text
Written by restore
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/packages\.lock\.json

Extend

```text
Written by restore, only if it changes
```

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/packages\.lock\.json

Extend

```text
Written by restore, only if it changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
Lists the new Access types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Lists the GraphQL layer and its types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
Lists the new host types
```

Scripts\/test\-selection\/path\-classifier\.sh

Extend

```text
A changed schema file selects the backend tests
```

Scripts\/test\-selection\/test\-path\-classifier\.sh

Extend

```text
Case for the schema file
```

\.gitattributes

Extend

```text
schema.graphql with LF only
```

\.gitignore

Extend

```text
Ignores the generated types
```

Lighthouse\.Frontend\/schema\.graphql

Create

```text
Written from the code
```

Lighthouse\.Frontend\/codegen\.ts

Create

```text
Generates the types from schema.graphql and the queries
```

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

Create

```text
Sends one named operation and maps errors to ApiError
```

Lighthouse\.Frontend\/src\/modules\/reports\/index\.ts

Create

```text
The one public entry of the module
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Create

```text
Narrow port and its adapter
```

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Create

```text
The query of the list, typed by generation
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useOwnerReports\.ts

Create

```text
Moved; does not retry a final refusal
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

Create

```text
Moved; shows the no-access text
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportReadFailures\.ts

Create

```text
Moved; 403 joins the final refusals
```

Lighthouse\.Frontend\/package\.json

Extend

```text
Generation first in the six commands; the generator as a development dependency
```

Lighthouse\.Frontend\/pnpm\-lock\.yaml

Extend

```text
Written by install
```

Lighthouse\.Frontend\/biome\.json

Extend

```text
Moved path; generated types left out
```

Lighthouse\.Frontend\/\.fallowrc\.json

Extend

```text
A zone for modules
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Extend

```text
The two report entries give way to the module's public entry
```

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

Extend

```text
Moved path
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Hands out ReportsApi
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

```text
Loses getReports; import paths
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/App\.tsx

Extend

```text
Import paths
```

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Extend

```text
Import path
```

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Extend

```text
Import paths; stands in for ReportsApi
```

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Extend

```text
Import paths
```

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Extend

```text
Import paths
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitReadAttribute\.cs

Create

```text
Declares that a field needs the read right on its unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/ChecksAccessItselfAttribute\.cs

Create

```text
Declares, with a reason, that a field checks access itself
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Create

```text
Maps the POST address, runs the request and writes the answer
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlRequestBody\.cs

Create

```text
Turns the bytes of a body into a request or a refusal with its status; names the operation safely for the log
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Lists the two attributes among the types other contexts reach that are not published shapes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Acceptance.GraphQl|FullyQualifiedName~GraphQlFieldsDeclareTheirAccessTest|FullyQualifiedName~RightOnLevelTest|FullyQualifiedName~GraphQlRequestBodyTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~GraphQlAddressWireContractTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports src/services/Api/askGraphQl.test.ts
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Tests.Architecture)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
bash Scripts/test-selection/test-path-classifier.sh
dotnet build Lighthouse.Backend/Lighthouse.sln
pnpm --dir Lighthouse.Frontend build-docker
pnpm --dir Lighthouse.Frontend build
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/GraphQlFieldsDeclareTheirAccessTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Contracts\/RightOnLevelTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/Host\/GraphQlRequestBodyTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.test\.ts

None.

None.

#### Public oracle

```text
Run the query unit(level, number) { level number reports { creationBlockedByCap communityCap reports { id name templateKey createdOn thenRebuildable } } } on the built schema as a reader of one unit, for units stored on levels 1, 2 and 3 with reports of their own, for a unit the caller may not read, and for numbers no unit has
```

```text
A readable unit gives exactly the reports stored for it, with the names, days and cap facts the scenario stored. Without the right: null and not-allowed, the same for a stored and a missing unit. With the right: null and not-found for a missing number and for a number that exists only on another level.
```

```text
A guard that always allows, one that checks existence first, one that ignores the level, or a list read by number alone makes a scenario fail.
```

##### Promises

P1

P2

P9

P10

P11

#### Prefactoring

```text
Commit 1: move RequirementAt out of RbacGuardAttribute into RightOnLevel in Modules/Access/Contracts and let the guard ask it; follow-up: the GraphQL check uses the same rule. Commit 2: move the report files into src/modules/reports by the recorded mapping, with index.ts as the public entry, renames and imports only; follow-up: getReports changes behind ReportsApi in one place. Per file: RbacGuardAttribute.cs holds one type, the mapping it contains goes to RightOnLevel.cs. The three module start-up files and Program.cs hold one type each, nothing moves. ReportService.ts holds its interface, its class and answer schemas; it is left as it is, because it goes away with the last report operation.
```

```text
Every REST status per right and level, and every screen, word and address of the reports pages
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/RbacGuardAttributeTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~RbacGuardAttributeTest|FullyQualifiedName~UnitReportRoutesGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Tests.Architecture)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test
pnpm --dir Lighthouse.Frontend build
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

RightOnLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RightOnLevel\.cs

CreateNew

```text
Holds the mapping that is private in RbacGuardAttribute today; no published owner exists.
```

UnitAccessCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

CreateNew

```text
The REST guard is an MVC filter and does not run for GraphQL.
```

GraphQlBlockedMode

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/GraphQlBlockedMode\.cs

CreateNew

```text
BlockedModeFilter is an MVC filter and does not run for GraphQL.
```

UnitQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

CreateNew

```text
No schema exists in the product.
```

UnitType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs

CreateNew

```text
No schema exists in the product.
```

UnitReportsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs

CreateNew

```text
The controllers translate for REST only.
```

UnitReports

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

CreateNew

```text
Schema types are the module's own types.
```

ReportSummaryType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

CreateNew

```text
ReportSummary carries the deprecated owner kind, so it is not exposed.
```

GraphQlApi

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

CreateNew

```text
Nothing sets up a GraphQL server today.
```

UnexpectedGraphQlErrors

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/UnexpectedGraphQlErrors\.cs

CreateNew

```text
The REST exception filters are MVC filters.
```

RequirementAt

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs\:60

Extend

```text
Its mapping moves out; its answers stay.
```

AddAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:11

Extend

```text
The context's start-up registers its own types.
```

AddOrganisationSetup

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:17

Extend

```text
The context's start-up registers its own types.
```

AddReports

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:9

Extend

```text
The context's start-up registers its own types.
```

MapControllers

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:217

Extend

```text
The one composition root.
```

PackageReference

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:33

Extend

```text
The one package list of the backend.
```

dependencies

Lighthouse\.Backend\/Lighthouse\.Backend\/packages\.lock\.json\:3

Extend

```text
Docker restores in locked mode.
```

dependencies

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/packages\.lock\.json\:3

Extend

```text
Holds the same dependency closure.
```

dependencies

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/packages\.lock\.json\:3

Extend

```text
Holds the same dependency closure.
```

dependencies

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/packages\.lock\.json\:3

Extend

```text
Holds the same dependency closure.
```

AccessContracts

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:56

Extend

```text
The compiled Access types must equal this list.
```

ReportsLayer

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:4

Extend

```text
The compiled Reports types must equal this map.
```

PlatformMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs\:4

Extend

```text
The compiled platform types must equal this map.
```

BACKEND\_REGEX

Scripts\/test\-selection\/path\-classifier\.sh\:9

Extend

```text
The one selection rule for the backend tests.
```

assert

Scripts\/test\-selection\/test\-path\-classifier\.sh\:15

Extend

```text
The rule's own test.
```

openapi

\.gitattributes\:60

Extend

```text
Same treatment as the committed OpenAPI file.
```

Lighthouse\.Frontend\/coverage

\.gitignore\:410

Extend

```text
The one ignore list for the frontend's output.
```

schema

Lighthouse\.Frontend\/schema\.graphql

CreateNew

```text
No committed schema exists.
```

codegen

Lighthouse\.Frontend\/codegen\.ts

CreateNew

```text
No type generation exists.
```

askGraphQl

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

CreateNew

```text
BaseApiService serves REST addresses with hand-written schemas.
```

index

Lighthouse\.Frontend\/src\/modules\/reports\/index\.ts

CreateNew

```text
src/modules does not exist yet.
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

CreateNew

```text
IReportService is the REST service; its method names are kept.
```

unitReportsQuery

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

CreateNew

```text
No query exists.
```

useOwnerReports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useOwnerReports\.ts

CreateNew

```text
Moved from src/pages/Common/Reports/useOwnerReports.ts with its query key.
```

ReportsTab

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

CreateNew

```text
Moved from src/pages/Common/Reports/ReportsTab.tsx.
```

reportReadFailures

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportReadFailures\.ts

CreateNew

```text
Moved from src/pages/Common/Reports/reportReadFailures.ts.
```

build\-docker

Lighthouse\.Frontend\/package\.json\:14

Extend

```text
The one place the commands are defined.
```

lockfileVersion

Lighthouse\.Frontend\/pnpm\-lock\.yaml\:2

Extend

```text
The frontend's lock file.
```

printPageState

Lighthouse\.Frontend\/biome\.json\:231

Extend

```text
Names a moved file.
```

zones

Lighthouse\.Frontend\/\.fallowrc\.json\:4

Extend

```text
The one layer rule of the frontend.
```

ALLOWED\_LEAKS

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts\:19

Extend

```text
Names two moved files; the list does not grow.
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts\:13

Extend

```text
Names a moved file.
```

reportService

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:122

Extend

```text
The one place services are handed to the screens.
```

getReports

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:34

Extend

```text
Stays the adapter for the operations that have not moved.
```

ReportTemplateKey

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:3

Extend

```text
Imports a moved type.
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/App\.tsx\:33

Extend

```text
Mounts moved pages.
```

useOwnerReports

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx\:12

Extend

```text
Reads the same list.
```

IReportOwner

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx\:36

Extend

```text
Imports a moved type.
```

useOwnerReports

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx\:5

Extend

```text
Reads the same list.
```

ReportsTab

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx\:46

Extend

```text
Mounts moved components.
```

ReportsTab

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx\:49

Extend

```text
Mounts moved components.
```

LIGHTSPEED

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx\:45

Extend

```text
The one test kit of the reports pages.
```

import

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:1

Extend

```text
Imports moved files.
```

import

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:1

Extend

```text
Imports moved files.
```

List

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs\:9

Reuse

```text
Already answers the list and the cap for a unit on any level.
```

Exists

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:23

Reuse

```text
Answers per level and number.
```

CanSatisfyRequirementAsync

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/IRbacAdministrationService\.cs\:44

Reuse

```text
The one access decision.
```

ServicePortHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:28

Reuse

```text
Runs the services with a real database and no host.
```

WireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/WireContractTest\.cs\:17

Reuse

```text
The one base a wire contract starts a host on.
```

OpenApiDocumentWriter

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentWriter\.cs\:13

Reuse

```text
Model for the committed schema file; not shared, because it writes OpenAPI.
```

WidgetBody

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WidgetShell\.tsx\:216

Reuse

```text
Shows a failure text, and leaves Retry out when none is given.
```

UnitReadAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitReadAttribute\.cs

CreateNew

```text
RbacGuardAttribute is an MVC filter; a schema field needs a plain declaration that other contexts may name.
```

ChecksAccessItselfAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/ChecksAccessItselfAttribute\.cs

CreateNew

```text
The REST markers live in an adapter, which other contexts may not name.
```

GraphQlEndpoint

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

CreateNew

```text
The package's own endpoint brings the Nitro package.
```

GraphQlRequestBody

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlRequestBody\.cs

CreateNew

```text
Nothing reads a GraphQL request body without the AspNetCore package.
```

ReachedButNotPublished

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:153

Extend

```text
The compiled types other contexts reach must equal this map.
```

##### Impact

published interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RightOnLevel\.cs

Changed

```text
Which right counts on which level
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Changed

```text
Enforces the declared check on a field
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/GraphQlBlockedMode\.cs

Changed

```text
Refuses this address in blocked mode
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

Changed

```text
The entry field unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitType\.cs

Changed

```text
The type Unit with its key
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs

Changed

```text
Adds reports to Unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

Changed

```text
The list with its cap facts as a GraphQL type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

Changed

```text
One listed report as a GraphQL type, without ownerKind
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Changed

```text
Schema set-up: cost analyser, no introspection, no exception details
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/UnexpectedGraphQlErrors\.cs

Changed

```text
Turns an unexpected exception into a general error and logs it
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/RbacGuardAttribute\.cs

Changed

```text
Asks RightOnLevel
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Changed

```text
Registers the GraphQL check
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Changed

```text
Registers its schema part
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers its schema part
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Adds and maps the address
```

build file

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj

Changed

```text
The three Hot Chocolate core packages and the build check that refuses a ChilliCream package
```

lock file

Lighthouse\.Backend\/Lighthouse\.Backend\/packages\.lock\.json

Changed

```text
Written by restore
```

lock file

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/packages\.lock\.json

Changed

```text
Written by restore
```

lock file

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/packages\.lock\.json

Changed

```text
Written by restore, only if it changes
```

lock file

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/packages\.lock\.json

Changed

```text
Written by restore, only if it changes
```

architecture law

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
Lists the new Access types
```

architecture law

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Lists the GraphQL layer and its types
```

architecture law

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Changed

```text
Lists the new host types
```

CI selection

Scripts\/test\-selection\/path\-classifier\.sh

Changed

```text
A changed schema file selects the backend tests
```

CI selection

Scripts\/test\-selection\/test\-path\-classifier\.sh

Changed

```text
Case for the schema file
```

implementation

\.gitattributes

Changed

```text
schema.graphql with LF only
```

implementation

\.gitignore

Changed

```text
Ignores the generated types
```

published interface

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Written from the code
```

implementation

Lighthouse\.Frontend\/codegen\.ts

Changed

```text
Generates the types from schema.graphql and the queries
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts

Changed

```text
Sends one named operation and maps errors to ApiError
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/index\.ts

Changed

```text
The one public entry of the module
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
Narrow port and its adapter
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Changed

```text
The query of the list, typed by generation
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useOwnerReports\.ts

Changed

```text
Moved; does not retry a final refusal
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

Changed

```text
Moved; shows the no-access text
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportReadFailures\.ts

Changed

```text
Moved; 403 joins the final refusals
```

build file

Lighthouse\.Frontend\/package\.json

Changed

```text
Generation first in the six commands; the generator as a development dependency
```

lock file

Lighthouse\.Frontend\/pnpm\-lock\.yaml

Changed

```text
Written by install
```

implementation

Lighthouse\.Frontend\/biome\.json

Changed

```text
Moved path; generated types left out
```

implementation

Lighthouse\.Frontend\/\.fallowrc\.json

Changed

```text
A zone for modules
```

implementation

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

Changed

```text
The two report entries give way to the module's public entry
```

implementation

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

Changed

```text
Moved path
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
Hands out ReportsApi
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Changed

```text
Loses getReports; import paths
```

implementation

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Changed

```text
Import path
```

implementation

Lighthouse\.Frontend\/src\/App\.tsx

Changed

```text
Import paths
```

implementation

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx

Changed

```text
Import path
```

implementation

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Changed

```text
Import path
```

implementation

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

Changed

```text
Import path
```

implementation

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Changed

```text
Import path
```

implementation

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Changed

```text
Import path
```

test support

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Changed

```text
Import paths; stands in for ReportsApi
```

test support

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Changed

```text
Import paths
```

test support

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Changed

```text
Import paths
```

REST interface

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

UnchangedCompatible

```text
Keeps its answers.
```

published interface

Lighthouse\.Backend\/openapi\/v1\.json

UnchangedCompatible

```text
No REST address or DTO changes.
```

build file

Dockerfile

UnchangedCompatible

```text
Copies Lighthouse.Frontend and runs build-docker, which now generates first.
```

end\-to\-end test

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts

UnchangedCompatible

```text
Waits for the address of one report, which stays REST in this slice.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitReadAttribute\.cs

Changed

```text
Declares that a field needs the read right on its unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/ChecksAccessItselfAttribute\.cs

Changed

```text
Declares, with a reason, that a field checks access itself
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlEndpoint\.cs

Changed

```text
Maps the POST address, runs the request and writes the answer
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlRequestBody\.cs

Changed

```text
Turns the bytes of a body into a request or a refusal with its status; names the operation safely for the log
```

architecture law

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
Lists the two attributes among the types other contexts reach that are not published shapes
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
The GraphQL schema: unit(level, number) and the reports field on Unit, run in process or over POST /api/graphql
```

###### Driven ports

```text
IRbacAdministrationService
```

```text
IUnitReader
```

```text
IReportQueries
```

```text
IAuthModeResolver
```

```text
A module's GraphQL adapter depends on its own Application, on the Contracts of other contexts and on the shared kernel. The platform maps the address and names no context's adapter; Program.cs joins them.
```

###### Failures

####### B1

```text
The caller may not read the unit, stored or not
```

Refusal

```text
unit is null with code not-allowed; the tab says You don't have access to these reports. and offers no Retry
```

####### B2

```text
The caller may read, and no unit has this number on this level, or the level is 0 or below
```

Refusal

```text
unit is null with code not-found
```

####### B3

```text
Nobody is signed in while sign-in is on
```

Refusal

```text
HTTP 401
```

####### B4

```text
The instance is in blocked mode
```

Refusal

```text
HTTP 403 with the text of the REST address
```

####### B5

```text
A resolver throws, the server is unreachable or answers with a server error
```

Retry

```text
The tab shows Reports couldn't be loaded. Reload to try again. with Retry; the answer holds no internals
```

####### B6

```text
The unit is deleted between the existence check and the list read
```

Refusal

```text
unit is null with code not-found
```

####### B7

```text
Another method than POST
```

Refusal

```text
HTTP 405
```

####### B8

```text
An upload, a form, or any content type other than application/json
```

Refusal

```text
HTTP 415
```

####### B9

```text
A body above 100 KB
```

Refusal

```text
HTTP 413
```

####### B10

```text
A batch (a JSON array), unreadable JSON, no query text, or a property of the wrong kind
```

Refusal

```text
HTTP 400 with a GraphQL error; no resolver runs and no exception text is shown
```

####### B11

```text
A query above the cost limit, or one that asks for introspection
```

Refusal

```text
HTTP 200 with an error and no data; no resolver runs
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
Without the read right on a level, the answer for a stored unit and for a number no unit has is equal.
```

Invariant

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

###### Treatment

Finite

###### Cases

```text
level 1, stored and not stored
```

```text
level 2, stored and not stored
```

```text
level 3, stored and not stored
```

```text
The answer depends only on the class of the level and on the right, so one case per class covers it.
```

###### Evidence

None.

###### L2

```text
With the read right, a number that exists only on another level is not-found.
```

Invariant

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UnitQuery\.cs

###### Treatment

Finite

###### Cases

```text
number stored on level 1, asked on level 2
```

```text
number stored on level 2, asked on levels 1 and 3
```

```text
level 0 and level -1
```

```text
Existence is asked per level and number; each case is one way to name the wrong level.
```

###### Evidence

None.

###### L3

```text
RightOnLevel gives the same right for every requirement and level as the REST guard gave before the move.
```

Refinement

Domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RightOnLevel\.cs

###### Treatment

Finite

###### Cases

```text
every RbacGuardRequirement on level 1
```

```text
every RbacGuardRequirement on level 2
```

```text
every RbacGuardRequirement on level 3
```

```text
every RbacGuardRequirement on level 0
```

```text
The requirement is a closed enum and levels fall into three classes.
```

###### Evidence

None.

###### L4

```text
A body is taken only when it is one JSON object with query text, and every other body is refused before the schema runs.
```

Invariant

Adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlRequestBody\.cs

###### Treatment

Finite

###### Cases

```text
query alone; with operationName and variables; with both null; with a property we do not know
```

```text
unreadable JSON, an empty body, an array, a plain value
```

```text
no query, a blank query, a query that is not text
```

```text
an operationName that is not text, variables that are not an object
```

```text
exactly 100 KB and one byte more
```

```text
A body differs only in its shape and size class, so one case per class covers it.
```

###### Evidence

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
