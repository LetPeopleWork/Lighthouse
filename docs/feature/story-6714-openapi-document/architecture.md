# Architecture brief: story\-6714\-openapi\-document

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
A1 One owner ApiDocumentConfiguration (API/Swagger) holds the MVC JSON options (enum as string, UtcDateTimeConverter) and the SwaggerGenOptions. Program.cs calls it and the in-process document build calls the same entry, so the committed file cannot describe a different set-up than the served one. LatestRouteFilter stays a filter registered by it.
```

#### D2

```text
A2 The document is produced in-process with no web host: a ServiceCollection with AddControllers plus the backend assembly as application part, AddEndpointsApiExplorer and AddSwaggerGen through ApiDocumentConfiguration, then ISwaggerProvider.GetSwagger v1, the same call the served /swagger/v1/swagger.json makes. Controllers are described, never built, so no DB, licence or tracker is needed. The Swashbuckle CLI and a started app are rejected: both run the real start-up.
```

#### D3

```text
A3 Serialisation is fixed: OpenApiSpecVersion 3.0, indented JSON, UTF-8 without BOM, LF, one final newline; .gitattributes marks Lighthouse.Backend/openapi/*.json as eol=lf. A4 Determinism by construction: DocumentOrderFilter sorts paths, parameters, tags, component schemas and the properties of every component schema by ordinal order, so neither reflection order nor DTO declaration order can change the bytes.
```

#### D4

```text
D5 Required by use, decided on CLR types: AlwaysWrittenIsRequiredFilter (IDocumentFilter) walks the response CLR types of every operation transitively (properties, array elements, generic arguments, dictionary values), looks each up in the SchemaRepository and marks every property without JsonIgnore as required (JSON name from JsonPropertyName else camelCase). A type reachable only from request bodies is never visited; a DTO used in both directions counts as an answer type. No Request name rule.
```

#### D5

```text
D4 JsonOnlyAnswersFilter (IDocumentFilter) removes text/plain and text/json from every response content; no Produces attribute and no formatter change, so the wire is identical. Request body media types stay. P2 is configuration only: SupportNonNullableReferenceTypes and UseAllOfToExtendReferenceSchemas in ApiDocumentConfiguration.
```

#### D6

```text
A5 Local stale check is the staleness test itself (dotnet test and Test-Fast run it). Regeneration is LIGHTHOUSE_WRITE_OPENAPI=1 dotnet test filtered to the committed-document test; ignored when CI=true. Its failure text states WHAT (committed v1.json differs from the code), WHY, and HOW (the exact command).
```

#### D7

```text
A6 A7 Contract check: one node script .github/scripts/openapi-contract.mjs --before SHA --head SHA reads v1.json at the before SHA from git, runs oasdiff breaking old new --fail-on ERR, and reads the trailer API-Breaking-Change from git log before..head. A non-empty trailer lets the break through and prints each break and the reason; an empty trailer value is not accepted; before file absent: skip stated; zero or unfetchable before SHA: compare with origin/main stated; oasdiff missing in CI: red. oasdiff is injected so the script is testable. CI and the pre-push hook run the same script, so the verdict is the same locally and in CI.
```

#### D8

```text
A8 A9 A10 CI and release (maintainer decision): the API contract check does not run in ci_backend.yml. A new reusable workflow .github/workflows/ci_checks.yml, called from ci.yml with needs changes only (parallel to Verify Backend and Verify Frontend), holds three jobs: API contract (if backend changed; checkout fetch-depth 0, setup-node from .nvmrc, pinned oasdiff 1.43.0 tarball with sha256 check, then node .github/scripts/openapi-contract.mjs --before github.event.before --head github.sha; workflow_dispatch compares with origin/main), Frontend audit (if frontend changed and on main: pnpm audit --audit-level=low --prod) and Backend audit (if backend changed and on main: dotnet list package --vulnerable --include-transitive with the existing grep). The contract step leaves ci_backend.yml; the two audit steps and their setup leave ci_sonar_gates.yml, which keeps only the Sonar quality-gate waits. Every ci.yml job that needs sonar-gates before packaging or releasing also needs the checks job, keeping the always() && !cancelled() && !contains(needs.*.result, failure) pattern. All actions pinned by SHA as in the existing workflows. The stale check needs no step (a test in Test Backend). .githooks/pre-push calls the script before its early exit for a missing sonar CLI, runs only when the pushed range touches v1.json, and says loudly (then lets the push go) when oasdiff is not installed. ci_release.yml copies v1.json to openapi.json and adds it to the release-action artifacts. P4: VersionController.IsUpdateAvailable returns ActionResult of bool (same Ok bool body); if UpdateAvailable is not bool, use ProducesResponseType typeof of its type. P5: DateOnlyQueryParameterFilter sets format date on a query parameter whose CLR type is DateTime or DateTime? and whose name ends in Date (case-sensitive: startDate, endDate, asOfDate) or is exactly date (blockedItemsAtDate on the team and portfolio metrics, read as a day only); this is a documented designation, and the pin table lists every DateTime query parameter with its expected format so a new one is visible. C# stays DateTime so binding is unchanged.
```

#### D9

```text
A11 Commit split per slice: first a refactor(api) commit that only moves the inline JSON options and AddSwaggerGen into ApiDocumentConfiguration with identical behaviour, then the feat or fix commit. Program.cs is touched once. A13 No formal model: the document is a pure function code to text with no shared mutable state, protocol, concurrency or crash window, so no Quint, TLA+ or Agda checker was selected; no checker was probed or run, and nothing is claimed beyond DESIGN reading (runtime DESIGNED_NOT_BUILT). No liveness claim: no eventual-progress property exists, every operation is a finite synchronous computation.
```

#### D10

```text
Paradigm object_oriented, repository-settled. Smell classes applied from nw-code-design-oo: duplicated decision owner, anemic filter, flag parameters, pass-through layer. Each filter is a cohesive owner of one document rule; ApiDocumentConfiguration owns the set-up (composition root helper, effect-free, no state); the contract script is a procedural node script beside the other tested .github/scripts. Carriers: decisions and errors of the contract check are the script exit code plus WHAT/WHY/HOW text (owner openapi-contract.mjs); document text is the only per-run state, owned by the test fixture.
```

### Constraints

#### K1

```text
No wire change: routes, status codes, headers and response bodies stay identical; existing API and controller tests stay green unmodified. Only the served and committed document changes.
```

#### K2

```text
New tests start no web host and no container; the document test has no Integration category so Test-Fast.ps1 and plain dotnet test run it. Production code has no file-writing path; the writer lives in the test project.
```

#### K3

```text
The committed file is Lighthouse.Backend/openapi/v1.json; the CI rebuild must equal it byte for byte; the break marker is the commit trailer API-Breaking-Change with a non-empty value (no pull requests, push to main). Input bounds: none are declared for the document size or the number of operations; no limit is invented. Out of scope: string-typed enums to C# enums, /api/latest routes, request body validation, the weekly regeneration job, frontend and clients.
```

#### K4

```text
Test budget: defaults apply (per-test and suite shares); the document is built once per fixture in OneTimeSetUp as a shared read-only world; no derogation is requested; no broad generated domain exists so no property generator is designed; timing is measured at DELIVER under the test-writing skill rule. Release-page observation of openapi.json is INDETERMINATE until the next release.
```

### Reuse

None.

### Impact

None.

### Agreement

OpenAPI document Lighthouse\.Backend\/openapi\/v1\.json

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:315

Producer

Migrated

```text
Swagger set-up moves into ApiDocumentConfiguration; Program.cs calls it
```

OpenAPI document Lighthouse\.Backend\/openapi\/v1\.json

\.github\/workflows\/ci\_backend\.yml\:142

Consumer

Migrated

```text
New Contract step after Test Backend consumes v1.json at before and head through the script
```

OpenAPI document Lighthouse\.Backend\/openapi\/v1\.json

\.github\/workflows\/ci\_release\.yml\:193

Consumer

Migrated

```text
Release job copies v1.json to openapi.json and attaches it
```

OpenAPI document Lighthouse\.Backend\/openapi\/v1\.json

\.githooks\/pre\-push\:16

Consumer

Migrated

```text
Hook runs the same script before the push
```

OpenAPI document Lighthouse\.Backend\/openapi\/v1\.json

Lighthouse\.Frontend\/package\.json\:1

Consumer

UnchangedCompatible

```text
The frontend does not read the document yet; its generator is a later Story of the Epic; the Lighthouse-Clients repository is out of scope likewise
```

### Not applicable

architectural_tests

```text
No dependency or ownership law becomes newly reachable: the single owner of the set-up is enforced by the compiler (Program.cs calls ApiDocumentConfiguration) and by the committed-document test; existing ArchUnit rules cover the layer direction and are unchanged
```

contract_tests

```text
Producer (backend code) and consumers (CI script, release step) change in the same commit in one repository; the committed file plus oasdiff is itself the contract check; frontend and clients consume it only in later Stories
```

### Boundaries

```text
ISwaggerProvider.GetSwagger v1 over a ServiceCollection built by ApiDocumentConfiguration (in-process, same call as GET /swagger/v1/swagger.json); node CLI .github/scripts/openapi-contract.mjs --before --head
```

#### Driven ports

```text
git (read v1.json at a SHA, read trailers)
```

```text
oasdiff executable (injected in tests)
```

```text
Program.cs and the test fixture depend on ApiDocumentConfiguration, which depends on the filters and Swashbuckle; filters depend only on the Swashbuckle and OpenApi types; the contract script depends on git and oasdiff through injected functions; no production code writes files
```

#### Failures

##### B1

```text
Committed v1.json differs from the built document
```

Refusal

```text
OpenApiCommittedDocumentTest fails with WHAT, WHY and the regenerate command
```

##### B2

```text
Rebuilt document breaks the contract of the before copy and no pushed commit carries a non-empty API-Breaking-Change trailer
```

Refusal

```text
openapi-contract.mjs exits 1 naming each break, why red, and the trailer fix
```

##### B3

```text
oasdiff missing in CI
```

Refusal

```text
Script exits 1 stating oasdiff is required in CI; never skipped
```

##### B4

```text
oasdiff missing locally in the pre-push hook
```

Indeterminate

```text
Hook prints a loud notice that the contract check could not run and lets the push go; CI is the backstop
```

##### B5

```text
Before SHA is all zeros or not fetchable
```

Retry

```text
Script compares with origin/main and states that in its output
```

### Observations

```text
The serialised OpenAPI document text (3.0, indented JSON, LF) and its parsed tree: required lists, nullable and allOf shape, response media types, operation response schema, parameter formats
```

string and parsed JSON tree

```text
Which runtime path produced it (in-process vs served host), and request body validation behaviour; it says nothing about what the server actually sends on the wire
```

```text
Contract check verdict: process exit code plus WHAT/WHY/HOW text and the list of breaks printed
```

exit code 0 or 1 and text

```text
Whether oasdiff classified a break correctly (oasdiff owns that); a false positive and a true break look the same until the trailer is added
```

### Equality

document text

```text
Two documents are equal when their serialised texts are byte-identical; the committed file equals the built document exactly, line endings included
```

### Constructors

ApiDocumentConfiguration

ConfigureControllerJson\(IMvcBuilder\) and ConfigureSwaggerGen\(SwaggerGenOptions\)\: the single set\-up both Program and the test fixture call

OpenApiDocumentWriter

Serialise\(OpenApiDocument\) \-\> string \(UTF\-8 no BOM\, LF\, final newline\)\; test project only

### Laws

#### L1

```text
Determinism: building the document twice from independent service providers yields identical text
```

Invariant

Application

DocumentOrderFilter

##### Treatment

Finite

###### Cases

```text
two builds in one test compared by ordinal string equality
```

```text
Finite domain: one fixed application, no input space to generate; a generated domain would only vary a fixed assembly
```

##### Evidence

None.

#### L2

```text
Staleness: the committed v1.json equals the built document byte for byte
```

Invariant

Application

ApiDocumentConfiguration

##### Treatment

Finite

###### Cases

```text
committed file text equals generated text; a DTO property added without regeneration fails it
```

```text
Single deterministic example over the one committed file; the property is equality of two finite texts
```

##### Evidence

None.

#### L3

```text
Always-written properties are required: for every response CLR type reachable from an operation, every property without JsonIgnore is in required, and a request-only type keeps its properties optional
```

Invariant

Application

AlwaysWrittenIsRequiredFilter

##### Treatment

Finite

###### Cases

```text
FeatureDto and DeliveryWithLikelihoodDto named schemas; one request-only DTO chosen at DELIVER; a never-null property name is not nullable
```

```text
The operation set is fixed by the application; named cases plus an independent walk of the schema tree cover it; no generator domain exists
```

##### Evidence

None.

#### L4

```text
Break marker: a push whose range removes a response property fails the contract script unless a pushed commit carries API-Breaking-Change with a non-empty value, then it passes and prints the break; an additive change passes
```

Invariant

Adapter

openapi\-contract\.mjs

##### Treatment

Finite

###### Cases

```text
removed property red; same plus trailer green; empty trailer red; absent before file skip; zero before SHA falls back; additive green
```

```text
Six enumerated cases over injected git and oasdiff; the verdict function is finite by case
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
The committed document describes exactly what the in-process set-up produces, and that set-up is the served one
```

```text
A stale or divergent baseline makes oasdiff compare against a contract nobody serves, so a break goes unseen or a clean change is blocked
```

ApiDocumentConfiguration

```text
The backend assembly controllers and DTOs at the pushed commit
```

ApiDocumentConfiguration

OpenApiCommittedDocumentTest and openapi\-contract\.mjs

```text
Committed text equals built text; one-off served-vs-built fidelity check at slice 3
```

```text
Program.cs adding a Swagger option outside ApiDocumentConfiguration, reflection-ordered types, a different OS line ending (gitattributes eol=lf), hand edit of v1.json (caught by the staleness test)
```

#### C2

```text
Type strength: no new domain type is introduced; the invalid state a property is required in the document but written null is excluded by C# nullable annotations read through SupportNonNullableReferenceTypes, checked by the compiler for the DTOs and by the document test for the schema
```

```text
Generated clients treat a nullable value as always present or a present value as optional
```

AlwaysWrittenIsRequiredFilter

```text
Response CLR types with nullable reference annotations enabled
```

ApiDocumentConfiguration

frontend and clients generators in later Stories

```text
estimate accepts null (allOf plus nullable), name is not nullable
```

```text
DTOs in files without nullable enabled, JsonIgnore-ed or dictionary-valued properties, polymorphic types; strength is generated-example plus runtime document checks, not compiler proof
```

### States

Admitted

```text
Document built at a pushed commit equals committed v1.json; or differs and the push is red
```

OpenApiCommittedDocumentTest

Excluded

```text
A response property that is always written but listed optional; a response media type text/plain or text/json; Version/hasupdate without a body schema
```

OpenApiExactDocumentTest

Unknown

```text
Whether the served document from the running app equals the in-process document (one-off fidelity check at slice 3); whether the release page shows openapi.json (INDETERMINATE until the next release)
```

maintainer at DELIVER and \/release

### Models

None.

### Closure

```text
document exactness and staleness
```

Safety

Pass

DesignedNotBuilt

```text
Wrong states are excluded by named test assertions and the byte-equality law; no formal checker run (A13); designed, not built
```

##### Evidence

None.

```text
document exactness and staleness
```

Inhabitation

Pass

DesignedNotBuilt

```text
The intended value is built from admitted input: backend assembly -> ApiDocumentConfiguration -> ISwaggerProvider.GetSwagger -> text; not executed in this session
```

##### Evidence

None.

```text
document exactness and staleness
```

PublicReachability

Pass

DesignedNotBuilt

```text
Test fixture drives ISwaggerProvider (the served call) and node CLI drives the contract script; ApiDocumentConfiguration called from Program.cs line 307 block and fixture; no cycle
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: in-process document equals the served one
```

```text
Committed baseline equals what is served
```

```text
Slice 3 stops and returns to DESIGN
```

```text
Baseline that nobody serves reaching main
```

```text
Fidelity check is one-off, not CI; later Program.cs edits outside ApiDocumentConfiguration are not detected
```

architect and maintainer

#### Y2

Stressor

```text
Assumption negated: document build is deterministic across OS and runtime
```

```text
Byte equality of committed and rebuilt text
```

```text
Red test with HOW message
```

```text
Order-dependent false stale or false fresh
```

```text
Ordering of types not under DocumentOrderFilter (new Swashbuckle collection)
```

DocumentOrderFilter owner

#### Y3

SinglePointOfFailure

```text
oasdiff download and version in CI
```

```text
Breaking change visible before main
```

```text
Red step with clear message when download or checksum fails
```

```text
Silent skip when oasdiff is missing in CI
```

```text
oasdiff rule change at a version bump; local hook skips loudly when oasdiff is absent, CI is the backstop
```

ci\_backend\.yml step owner

#### Y4

Bypass

```text
git push --no-verify or a docs-only push that starts no CI run
```

```text
Stale or breaking v1.json noticed
```

```text
Next push touching the backend runs CI
```

```text
Unnoticed contract move on a push that runs CI
```

```text
A push that skips hook and CI is unobserved until the next backend push
```

maintainer

#### Y5

Bypass

```text
Second stressor set: trailer typo, hand-edited v1.json, shared DTO in request and response, force-push, oasdiff output format change
```

```text
Break marker semantics
```

```text
Red after the fact, fixed by an amended push
```

```text
Empty trailer value accepted
```

```text
A request-shape change in a shared DTO is flagged as breaking and let through by trailer; the hook runs the same script before pushing
```

openapi\-contract\.mjs owner

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Inline AddJsonOptions and AddSwaggerGen replaced by one call to ApiDocumentConfiguration
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs

Create

```text
Single owner of the MVC JSON options and SwaggerGenOptions; sets the two Swashbuckle options and registers the filters
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/AlwaysWrittenIsRequiredFilter\.cs

Create

```text
Marks every always-written property of a response type required, decided by use
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/JsonOnlyAnswersFilter\.cs

Create

```text
Removes text/plain and text/json from response content only
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/VersionController\.cs

Extend

```text
IsUpdateAvailable returns ActionResult of bool so the operation has a body schema; wire unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiExactDocumentTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiExactDocumentTest --logger console;verbosity=normal
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentFixture\.cs

None.

None.

#### Public oracle

```text
Build the OpenAPI document in-process through ISwaggerProvider.GetSwagger v1 with the application set-up (no host) and read named schemas and operations; in the same fixture build the MVC options from the same ApiDocumentConfiguration JSON set-up and run output formatter selection (MvcOptions.OutputFormatters, no host) for the answer type of GET Version/hasupdate and of one DTO answer, once with Accept */* and once with Accept text/plain
```

```text
FeatureDto required lists every property without JsonIgnore; FeatureDto.estimate and DeliveryWithLikelihoodDto.sourceUnavailableReason accept null (allOf plus nullable, checked by walking the schema tree, not by string match); FeatureDto.name is not nullable; no response lists text/plain or text/json; GET Version/hasupdate has a body schema; the request-only CreateApiKeyRequest (used only as FromBody of ApiKeyController.CreateApiKey) has no required entry, so Name, Description and Scope stay optional; wire guard: the output formatter type list equals the framework default list plus the application JSON options, and the selected content type for both named answers under Accept */* is application/json and under Accept text/plain equals the value recorded from the unmodified code (the behaviour-preserving move commit), written out in the test as a literal
```

```text
Removing SupportNonNullableReferenceTypes, UseAllOfToExtendReferenceSchemas, either filter, or the ActionResult of bool turns the matching assertion red; a Request-suffix name rule fails the request-only case only if it marks CreateApiKeyRequest required, and a use-blind rule that marks it required fails it; adding Produces application/json, removing a text formatter, or changing the formatter list changes the formatter list or the Accept text/plain content type and fails the wire guard, which is the D4 falsifier for what the server sends
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

```text
L1 move: relocate the inline AddJsonOptions and AddSwaggerGen blocks of Program.cs into ApiDocumentConfiguration with identical behaviour, as its own refactor commit before the behaviour change; Program.cs holds one top-level type for this purpose and no layout move is made for it
```

```text
Served swagger and every response are byte-identical before and after the move; the follow-up change is the SupportNonNullable and filter edits
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Startup\/ServiceProviderValidationTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ServiceProviderValidationTest|FullyQualifiedName~VersionControllerTest
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

LatestRouteFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/LatestRouteFilter\.cs\:1

Reuse

```text
Existing document filter, only registered by the new owner; not a configuration owner so it cannot hold the set-up
```

AddApiDocument

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:307

Extend

```text
Held the inline set-up; the block moved out so one owner remains
```

ApiDocumentConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

CreateNew

```text
No existing class owns JSON options plus Swagger options; lexical search found no other swagger configuration; a second owner would be a semantic duplicate of Program.cs, so the block moves there
```

AlwaysWrittenIsRequiredFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/AlwaysWrittenIsRequiredFilter\.cs\:1

CreateNew

```text
No existing filter decides required; LatestRouteFilter decides route visibility, a different rule
```

JsonOnlyAnswersFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/JsonOnlyAnswersFilter\.cs\:1

CreateNew

```text
No existing filter trims media types; a separate rule that changes for a different reason
```

IsUpdateAvailable

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/VersionController\.cs\:43

Extend

```text
Existing action that answers Ok bool; only its declared return type changes
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:307

Changed

```text
Moved into ApiDocumentConfiguration; Program.cs is a shared path so the push runs the full integration suite once
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/VersionController\.cs\:43

Changed

```text
Return type only; Ok bool body and status unchanged
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/VersionControllerTest\.cs\:1

UnchangedCompatible

```text
Controller method keeps the same observable result; test stays green unmodified
```

build\-metadata

Lighthouse\.Backend\/Lighthouse\.Backend\/Lighthouse\.Backend\.csproj\:68

UnchangedCompatible

```text
Swashbuckle 11.0.1 already supports both options; no package added
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

Changed

```text
New single owner of the JSON options and Swagger set-up
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/AlwaysWrittenIsRequiredFilter\.cs\:1

Changed

```text
New document filter registered by the owner; no existing consumer
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/JsonOnlyAnswersFilter\.cs\:1

Changed

```text
New document filter registered by the owner; no wire effect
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

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DateOnlyQueryParameterFilter\.cs

Create

```text
Operation filter setting format date on DateTime query parameters named ...Date
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs

Extend

```text
One registration line for the new filter
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDateParameterTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiDateParameterTest --logger console;verbosity=normal
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentFixture\.cs

None.

None.

#### Public oracle

```text
Build the document through ISwaggerProvider.GetSwagger v1 and list every query parameter whose CLR type is DateTime or nullable DateTime
```

```text
Each such parameter whose name ends in Date (startDate, endDate, asOfDate) or is exactly date has format date; every other DateTime parameter keeps date-time; named cases: GET teams/{teamId}/metrics/throughput startDate, and the date parameter of the team and the portfolio blockedItemsAtDate operations
```

```text
Dropping the filter leaves date-time on the named operations and fails; a suffix-only rule leaves the blockedItemsAtDate date parameters at date-time and fails; a rule that changed every DateTime parameter fails the keeps-date-time rows; changing the C# type to DateOnly is excluded because binding must not change
```

##### Promises

P5

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DateOnlyQueryParameterFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DateOnlyQueryParameterFilter\.cs\:1

CreateNew

```text
No existing operation filter; Swashbuckle MapType would change every DateTime including answers
```

ApiDocumentConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

CreateNew

```text
File is created by the previous slice and does not exist at design time, so the locator cannot resolve as an existing owner; this slice extends it with one registration, it is the single owner and no other candidate exists
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

Changed

```text
One registration added
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DateOnlyQueryParameterFilter\.cs\:1

Changed

```text
New operation filter registered by the owner
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
One new filter file and one registration line in a file the previous slice created; nothing to move first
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

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DocumentOrderFilter\.cs

Create

```text
Document filter that sorts paths, parameters, tags, component schemas and each schema properties ordinally so the bytes are stable
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs

Extend

```text
Registers the ordering filter last
```

Lighthouse\.Backend\/openapi\/v1\.json

Create

```text
The committed baseline; generated with LIGHTHOUSE_WRITE_OPENAPI=1 through the writer, never hand-written
```

\.gitattributes

Extend

```text
Lighthouse.Backend/openapi/*.json text eol=lf
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiCommittedDocumentTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OpenApiCommittedDocumentTest --logger console;verbosity=normal
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~API.Swagger --logger console;verbosity=normal
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentFixture\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentWriter\.cs

None.

None.

#### Public oracle

```text
Build the document twice through ISwaggerProvider.GetSwagger v1, serialise it with the writer, and compare with the text of Lighthouse.Backend/openapi/v1.json; walk the built document and read the key order of paths, of each operation parameters and tags, of components.schemas and of every schema properties
```

```text
Both builds give identical text and the committed file text equals it byte for byte; the keys of paths, components.schemas and every schema properties are in ordinal order and parameters and tags are in ordinal order, so the document does not change when DTO property declaration order changes; with LIGHTHOUSE_WRITE_OPENAPI=1 and CI unset the test rewrites the file instead of failing
```

```text
Removing the ordering filter, or leaving schema properties in declaration order, fails the ordinal-order assertion (it is the order guard; the twice-built test is only the same-process determinism guard); adding a DTO property without regenerating fails the committed-file test with a message naming the regenerate command; CI=true ignores the write switch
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

DocumentOrderFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DocumentOrderFilter\.cs\:1

CreateNew

```text
Ordering is a separate rule from required, media type or date format; no filter sorts the document, schema properties included
```

OpenApiDocumentWriter

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Swagger\/OpenApiDocumentWriter\.cs\:1

CreateNew

```text
No existing serialiser of the document; kept in the test project so production code has no file-writing path
```

ApiDocumentConfiguration

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

CreateNew

```text
File is created by the first slice and does not exist at design time, so the locator cannot resolve as an existing owner; this slice extends it with the ordering filter registration; it is the single owner, no other candidate exists
```

v1\.json

Lighthouse\.Backend\/openapi\/v1\.json\:1

CreateNew

```text
No committed document exists; generated by the writer, never hand-written
```

eol

\.gitattributes\:1

Extend

```text
Existing attribute file; one line added in the style of its explicit eol rules
```

##### Impact

artefact

Lighthouse\.Backend\/openapi\/v1\.json\:1

Changed

```text
New committed baseline
```

build\-metadata

\.gitattributes\:1

Changed

```text
LF rule for the committed document
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/DocumentOrderFilter\.cs\:1

Changed

```text
New document filter that only reorders
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ApiDocumentConfiguration\.cs\:1

Changed

```text
One registration added
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
New files plus one registration and one attribute line; no existing file layout or behaviour is moved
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

\.github\/scripts\/openapi\-contract\.mjs

Create

```text
Contract script: read v1.json at before and head from git, run oasdiff, read the trailer, print WHAT/WHY/HOW
```

\.github\/workflows\/ci\_backend\.yml

Extend

```text
The contract step and its oasdiff install leave this workflow; the stale check stays a test in Test Backend
```

\.githooks\/pre\-push

Extend

```text
Run the same script before the sonar early exit when the pushed range touches v1.json
```

\.github\/workflows\/ci\_checks\.yml

Create

```text
Reusable workflow with jobs API contract, Frontend audit and Backend audit, called with needs changes only
```

\.github\/workflows\/ci\.yml

Extend

```text
Calls ci_checks.yml with needs changes; every job that needs sonar-gates before packaging or releasing also needs the checks job
```

\.github\/workflows\/ci\_sonar\_gates\.yml

Extend

```text
The two audit steps and their pnpm, node and dotnet setup leave; only the quality-gate waits remain
```

\.github\/scripts\/openapi\-contract\.test\.mjs

#### Verification

```text
node --test --test-reporter=spec .github/scripts/openapi-contract.test.mjs
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run node .github/scripts/openapi-contract.mjs --before SHA --head SHA against a temporary git repository whose v1.json differs between the commits, with oasdiff injected as a stub; and read .github/workflows/ci.yml, ci_checks.yml, ci_backend.yml and ci_sonar_gates.yml as text
```

```text
Removed response property: exit 1 with WHAT, WHY and the trailer HOW; same plus a pushed commit with API-Breaking-Change and a reason: exit 0 and the break printed; empty trailer value: exit 1; no v1.json at before: skip stated, exit 0; zero before SHA: compares with origin/main and says so; additive change: exit 0; oasdiff missing: exit 1. Structure cases in the same oracle file .github/scripts/openapi-contract.test.mjs: ci_checks.yml exists and ci.yml calls it with needs changes only; it runs the contract script and the two audits; ci_backend.yml no longer mentions openapi-contract.mjs; ci_sonar_gates.yml no longer runs pnpm audit or dotnet list package --vulnerable; every ci.yml job that needs sonar-gates for packaging or releasing also needs the checks job
```

```text
A script that ignores the trailer fails the trailer case; one that accepts an empty trailer fails the empty case; one that skips on missing oasdiff fails the missing case; leaving the contract step in ci_backend.yml, the audits in ci_sonar_gates.yml, or a package job without the checks need fails its structure case. Payoff proof, recorded once by hand with the real oasdiff 1.43.0 (verified by the maintainer): removing FeatureDto.blockedSince from the document exits 1 with response-required-property-removed, identical documents exit 0
```

##### Promises

P7

P8

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

findToolchainPinViolations

\.github\/scripts\/toolchain\-pins\.test\.mjs\:7

Reuse

```text
Existing node:test style with temp repositories; the new test follows it and node --test already runs all .github/scripts tests in CI
```

openapi\-contract\.mjs

\.github\/scripts\/openapi\-contract\.mjs\:1

CreateNew

```text
No existing script reads a file from git history or trailers; the neighbouring scripts check workflow pins and versions, other facts
```

Test

\.github\/workflows\/ci\_backend\.yml\:142

Extend

```text
Existing Verify Backend job; the contract step added earlier is removed again, nothing is added here
```

sonar

\.githooks\/pre\-push\:11

Extend

```text
Existing pre-push hook already installed by the hook setup script; the new check runs before its sonar early exit
```

ci\_checks

\.github\/workflows\/ci\_checks\.yml\:1

CreateNew

```text
No workflow holds these independent checks; the existing audit steps and the contract step move here so none waits behind Sonar or the backend tests
```

always

\.github\/workflows\/ci\.yml\:80

Extend

```text
Existing job graph and the always-and-not-failed condition pattern; the new job joins it
```

audit

\.github\/workflows\/ci\_sonar\_gates\.yml\:73

Extend

```text
Existing audit steps are moved verbatim to ci_checks.yml, keeping command and pins
```

##### Impact

ci

\.github\/workflows\/ci\_backend\.yml\:161

Changed

```text
Contract step removed; it runs from ci_checks.yml
```

hook

\.githooks\/pre\-push\:16

Changed

```text
New check before the early exit; behaviour for other pushes unchanged
```

script

\.github\/scripts\/openapi\-contract\.mjs\:1

Changed

```text
New script; CI and the hook are its only callers
```

ci

\.github\/workflows\/ci\_checks\.yml\:1

Changed

```text
New reusable workflow; no new secret or permission
```

ci

\.github\/workflows\/ci\.yml\:80

Changed

```text
One call added and a needs entry on the package and release jobs
```

ci

\.github\/workflows\/ci\_sonar\_gates\.yml\:73

Changed

```text
Audit steps removed; the same audits run in ci_checks.yml on main for changed areas
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
New script and test; the hook and workflow get an added step with no existing behaviour moved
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

\.github\/workflows\/ci\_release\.yml

Extend

```text
Copy step v1.json to openapi.json and openapi.json appended to the artifacts list
```

\.github\/scripts\/release\-assets\.test\.mjs

#### Verification

```text
node --test --test-reporter=spec .github/scripts/release-assets.test.mjs
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read .github/workflows/ci_release.yml and the repository file tree with node --test
```

```text
The release-action artifacts list names openapi.json, a step copies Lighthouse.Backend/openapi/v1.json to openapi.json, and that source file exists
```

```text
Deleting the artifacts entry, the copy step, or v1.json makes the test fail; the release page itself is not observable before the next release and stays INDETERMINATE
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

artifacts

\.github\/workflows\/ci\_release\.yml\:195

Extend

```text
Existing list of release assets; one name appended in the same style
```

##### Impact

ci

\.github\/workflows\/ci\_release\.yml\:193

Changed

```text
One copy step and one asset name; no job added
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
One step and one list entry added to an existing workflow; nothing to move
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
