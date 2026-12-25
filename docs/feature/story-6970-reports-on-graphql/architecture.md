# Architecture brief: story\-6970\-reports\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
One schema, one operation per level. Reports adds types of its own in Modules/Reports/Adapters/GraphQl (one type per file); no domain type, Models record or REST DTO is exposed. Unit keys are level and number; no schema name holds Team, Portfolio or ownerKind.
```

#### D2

```text
Errors list versus payload: the errors list carries only unexpected failures, unit not allowed (not-allowed), unit not found (not-found) and a request the UI never sends (code invalid-request, message as the REST 400 text). Every expected refusal is data: refusal { reason: ReportRefusalReason! earliestStart: LocalDate }. A missing report under a readable unit is refusal NOT_FOUND.
```

#### D3

```text
ReportRefusalReason is declared whole in S1: one member per ReportRefusalCodes constant (24, AlreadyGone included) plus NotFound, ChangedMeanwhile, NeedsPremium, TooMany. One Reports adapter owner maps code to member; S1 oracle compares the schema's members with the constants by reflection. Later-version values (templateKey, metric key, number name, absentReason) stay String.
```

#### D4

```text
Frontend maps a reason to the ApiError the screens already read, in one Record over the generated union (an unmapped member fails tsc): NOT_FOUND 404; TEMPLATE_NOT_SUPPORTED 422; CHANGED_MEANWHILE 409 concurrency-conflict; REPORT_CAP_REACHED, NOTE_AUTHOR_UNKNOWN, NOTE_NOT_YOURS, NOT_ADMIN, NEEDS_PREMIUM 403; all others 400; problemCode is the kebab code, earliestStart passes. Existing copy functions stay unchanged.
```

#### D5

```text
Cost: every field that reads the database carries @cost(10) (Query.reports, Query.reportCreationOptions, Unit.report, Unit.reportCreation, Unit.reportTemplates, Report.notes); pure fields cost nothing extra. Oracles send the documents the frontend sends, so a cost over 1000 fails them.
```

#### D6

```text
Cache: query keys do not change. A change's answer updates the cache as today: create returns report.id then invalidates lists; edit returns the whole report for setQueryData then invalidates report, unit list and all; delete removes and invalidates; note changes patch the notes array.
```

#### D7

```text
REST report addresses have no rate limit and no compression exception to carry over. BreachSafeResponseCompressionProvider compresses only GET and HEAD, so GraphQL answers are not compressed: same content and screens, larger bytes on the wire. Blocked mode already refuses every GraphQL request; the POST endpoint takes JSON only, so mutations add no form-post path.
```

#### D8

```text
Reads are guarded by [UnitRead], changes of one unit by [UnitWrite], both enforced before any lookup of unit or report. Fields naming several units or none carry [ChecksAccessItself(why)].
```

#### D9

```text
Formal methods: no model. No model for read-mapping claims: no state, order or concurrency is added. No model for the edit conflict: the existing concurrency-token compare-and-save is reused, only its report changes. No model for bulk runs: the existing sequential loop is reused. No liveness claim: one synchronous request, bounded to 50 items, waits on no other process. Finite xUnit-style NUnit and Vitest cases cover each class.
```

#### D10

```text
Every backend and frontend oracle compiles and runs against today's code: it speaks GraphQL documents, variables and existing types only, so RED is an assertion failure, never a build failure.
```

#### D11

```text
Sample answers tie both sides as in the first list: the backend oracle of a slice compares the real answer with a committed file under src/modules/reports/samples, and the new frontend test of that slice feeds the same file to ReportsApi. One new sample file per shape; never edit an earlier slice's approved oracle or sample.
```

#### D12

```text
ReportsApi is the narrow port, with the method names of ReportService. Each slice moves its methods and removes them from IReportService and ReportService.ts; no switch back to REST. Screens use generated types behind ReportsApi.
```

#### D13

```text
No usage-data event, no log line per request; only an unexpected failure is logged with the operation name. No DEVOPS constraint: no new deployable, secret, setting or migration.
```

#### D14

```text
code-fact: not used (memory). typesafe: unavailable (Jev unauthorized).
```

#### D16

```text
ReportService.test.ts loses the cases of a method in the slice that moves it, as a declared changed test target and never an oracle or support file (deleted in S4). Test kits under src/tests change with production in S4 and are not oracle files.
```

### Constraints

#### K4

```text
Nothing else a user sees changes: screens, words, refusals, PDF.
```

#### K5

```text
Access is checked before existence. With the right missing, a number never answers for a unit on another level.
```

#### K6

```text
Name length at most Report.LongestName (200) after trim; note text at most 2000; a bulk run at most ReportBulkRun.MostPerRun (50): creation counts distinct units, removal counts the ids sent; minimum window 14 days; free limit CommunityCap 1; request body 100 KB; request cost 1000; level and number are Int, level 0 and below names no level.
```

#### K7

```text
No collection is sized from a request value; list ceilings are checked before the run.
```

#### K8

```text
Modules use no other module's schema types and reach another module only through its Contracts or an already listed Application edge. Reports never depends on ClaimsPrincipal, HttpContext or IRbacAdministrationService.
```

#### K9

```text
No HotChocolate.AspNetCore. schema.graphql is written by the backend test with LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1.
```

#### K10

```text
No new name carries Team or Portfolio. Filters end with the five live-connector exclusions; heavy runs take the flock.
```

#### K11

```text
The text for a missing right on a report stays 'You don't have access to this report.' and names nobody to ask (maintainer, 2026-12-25)
```

#### K12

```text
A moved screen has no switch back to REST. The REST addresses are deprecated and frozen, and keep working until Story 6969 (maintainer, 2026-12-23)
```

#### K13

```text
The API knows a unit on a level and names no Team and no Portfolio. An operation exists once for every level (maintainer, 2026-12-23)
```

#### K14

```text
That text has no Retry and the read is not asked again; REST addresses keep answering unchanged and are deprecated only in S4; access is checked before existence, and with the right missing a number never answers for a unit on another level.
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
Grows per slice; CommittedGraphQlSchemaTest holds it to the server.
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Consumer

Migrated

```text
Its documents are type-checked against the schema by codegen at build.
```

REST report addresses

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

Producer

UnchangedCompatible

```text
Answers as before; only the description marks it deprecated in S4.
```

REST report addresses

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs

Producer

UnchangedCompatible

```text
Answers as before; deprecated in S4.
```

REST report addresses

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs

Producer

UnchangedCompatible

```text
Answers as before; shares the moved readable-owner rule; deprecated in S4.
```

REST report addresses

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamReportsController\.cs

Producer

UnchangedCompatible

```text
Already deprecated; unchanged.
```

REST report addresses

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioReportsController\.cs

Producer

UnchangedCompatible

```text
Already deprecated; unchanged.
```

### Not applicable

None.

### Boundaries

None.

### Observations

```text
What a signed-in caller gets from one GraphQL document: data, refusal reason and earliestStart, or error code
```

JSON answer

```text
Which resolver or repository call produced it
```

```text
What ReportsApi returns or throws for that answer
```

screen model or ApiError\(code\, problemCode\, earliestStart\)

```text
Whether REST or GraphQL carried it, which is the intent
```

### Equality

report content

```text
Two reads are equal when name, windows, shown metric keys, each metric number (value, sampleSize, absentReason) and concurrency token agree; order of metric and number entries and transport do not count.
```

refusal

```text
Equal when code, kebab spelling and earliestStart agree; message text of the errors list does not count.
```

### Constructors

UnitKey

UnitKey\(int level\, int number\) in Access\/Contracts\, input type UnitKey

ReportPayload

Of\(ReportOutcome\<ReportRead\>\) \: exactly one of report or refusal is set

ReportRefusal

Of\(string code\, DateOnly\? earliestStart\) \: total over ReportRefusalCodes

### Laws

None.

### Refuted

```text
A Reports resolver can take ClaimsPrincipal and build the reading and writing rights itself
```

```text
Reports may never see who is asking
```

```text
ReportsModuleArchUnitTest.The_Reports_module_never_sees_who_is_asking fails for any such resolver parameter
```

### Claims

#### C1

```text
No report field resolves for a caller without the right on its unit
```

```text
A stranger reads or changes a report
```

Access\.Adapters\.GraphQl\.UnitAccessCheck

```text
Unit parent, level and number arguments, or a unit: UnitKey argument
```

attribute on the field

HotChocolate field pipeline

```text
not-allowed for existing and missing units alike
```

```text
A field declaring neither attribute, caught by the access rule test
```

#### C2

```text
A payload never carries both a report and a refusal, and never neither
```

```text
The screen treats a refusal as success
```

Reports\.Adapters\.GraphQl payload types

```text
ReportOutcome<T>
```

private constructor with Of\(outcome\)

ReportsApi

```text
one of the two fields non-null in every oracle answer
```

```text
The schema types both as nullable; only the server constructor holds it
```

#### C3

```text
Every refusal reason has a screen mapping
```

```text
A refusal shows the wrong words
```

ReportsApi reason table

```text
generated union ReportRefusalReason
```

Record\<ReportRefusalReason\, \.\.\.\>

copy functions

```text
tsc fails on a missing member
```

```text
A later server with a new member: falls to the generic could-not copy
```

### States

Admitted

```text
Readable unit, report of a later version: refusal TEMPLATE_NOT_SUPPORTED, listed without thenRebuildable
```

None.

Excluded

```text
Payload with both report and refusal
```

Reports\.Adapters\.GraphQl

Unknown

```text
Whether middleware and resolver of one field share the service scope that holds the request caller in Hot Chocolate 16.8.3; S3 note oracle (canModify, own and foreign note) settles it
```

S3 crafter

### Models

None.

### Closure

None.

### Risks

#### Y1

Stressor

```text
Assumption the answer arrives: slow or failed request
```

```text
Failure looks as today
```

```text
Loading and could-not-load looks, usual retries
```

```text
Previous answer shown as current; asking again after a final refusal
```

```text
Retry button on non-final failures
```

frontend

#### Y2

Stressor

```text
Assumption the server knows every value the client knows, and the reverse: mixed versions after an update
```

```text
Page still renders what it can
```

```text
Unknown metric key or reason shown generically
```

```text
Whole report lost for one unknown value
```

```text
String-typed open values
```

Reports adapter and ReportsApi

#### Y3

Stressor

```text
Assumption one editor: report or note changed between read and save
```

```text
Stored data not overwritten
```

```text
CHANGED_MEANWHILE and reload
```

```text
Silent overwrite; DbUpdateConcurrencyException surfacing as general error
```

```text
Existing concurrency token
```

Reports adapter

#### Y4

Bypass

```text
A later schema field on a type other than Query, Mutation or Unit (such as Report.notes) is not forced to declare access
```

```text
Every report field sits under a checked parent
```

```text
Report child fields rely on the parent check
```

```text
A Report reachable without a checked parent
```

```text
Review of each new Report field; #6707
```

architect of \#6707

#### Y5

SinglePointOfFailure

```text
One POST address carries all report traffic
```

```text
REST stays for scripts, not for screens
```

```text
Screens show could-not-load when it fails
```

```text
Partial writes reported as success
```

```text
No switch back, by decision
```

maintainer

### Architectural tests

#### T1

```text
Every field on Query, Mutation and Unit declares who may use it
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### T2

```text
Reports keeps its boundaries, never sees who is asking, and writes reports only through the single commands
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleArchUnitTest|FullyQualifiedName~ReportsModuleBoundariesArchUnitTest|FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~ContextContracts)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportCreation\.cs

Create

```text
BlockedByLimit and FreeLimit, one record.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs

Extend

```text
Creation(owner).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Extend

```text
Owns the free-limit rule already; computes it for the new field.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportField\.cs

Create

```text
Unit.report, [UnitRead], cost 10.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportCreationField\.cs

Create

```text
Unit.reportCreation, [UnitRead], cost 10.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportPayload\.cs

Create

```text
Value or refusal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusal\.cs

Create

```text
Reason and earliestStart from a code.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Create

```text
Closed enum and its code mapping.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Create

```text
Schema type Report.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ThenAndNowDetails\.cs

Create

```text
Schema type of the two windows and metrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportWindowDetails\.cs

Create

```text
Window type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportMetricDetails\.cs

Create

```text
key, atThen, atNow.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNumber\.cs

Create

```text
number, value, sampleSize, absentReason.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

Extend

```text
Drops the two limit fields.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs

Extend

```text
Returns reports only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers the new schema types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
Membership rows for new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Rows for adapter types carrying access attributes.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Frontend\/codegen\.ts

Extend

```text
UUID scalar.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Extend

```text
Selects reportCreation.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportQuery\.ts

Create

```text
Report document, no notes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Extend

```text
getReport and reason table.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportRead\.ts

Extend

```text
Reads through ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx

Extend

```text
Reads through ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportEditing\.tsx

Extend

```text
Reads through ReportsApi; access text.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts

Extend

```text
Pick from ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Extend

```text
Builds the port from reportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Extend

```text
finalFailureOf says access is missing.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
Drops the REST report schema.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

```text
Removes getReport.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Extend

```text
Drops the cases of getReport, which leaves ReportService. A changed test, neither oracle nor support.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportReadOverGraphQlTest|FullyQualifiedName~UnitReportsOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/ReportsApiReport.test.ts src/modules/reports/ReportsApi.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.test\.ts

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/GraphQlAtThePortTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/unit\-reports\-answer\.json

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-answer\.json

None.

None.

#### Public oracle

```text
Alex and Ines ask the in-process schema for unit(level, number) { report(id) } and reportCreation on a leaf and an upper level; ReportsApi is fed the committed answers
```

```text
Readable: same content as the service port and the sample; Ines without the right: not-allowed for existing and missing alike; ReportsApi yields IReport or the ApiError that shows the FIXED text
```

```text
A field that skips the access check, drops a number, or keeps the Retry message for not-allowed
```

##### Promises

P1

P7

#### Prefactoring

None.

#### Records

##### Decisions

```text
Order: first commit moves creationBlockedByCap and communityCap off UnitReports to Unit.reportCreation { blockedByLimit freeLimit } (behaviour-free for users, but a contract change, so it is S1 work with its oracle, not prefactoring); then the report read. The acceptance designer updates UnitReportsOverGraphQlTest, GraphQlAtThePortTest.ReportsOfOneUnit, the list sample and ReportsApi.test.ts for the move before approval.
```

```text
One unitReportsQuery selects reports and reportCreation; ReportsApi.getReports keeps the IReportList shape, so ReportsTab, ReportsChips and OwnerDeleteDialog are unchanged and make no second request. The limit is computed by IReportQueries.Creation(owner) through the read port only.
```

```text
Unit.report(id: Int!): ReportPayload!. Report { id name templateKey createdOn concurrencyToken: UUID! shownMetricKeys thenAndNow { thenWindow nowWindow thenRebuildable metrics { key atThen { number value sampleSize absentReason } atNow { ... } } } }. atThen and atNow are lists, one entry per member name (number); a metric or number never captured is absent. createdAt-style instants, daysSinceThenEnded and ownerLevel/ownerId are not exposed; ReportsApi fills level and id from the asked unit.
```

```text
By address and print page: unit not allowed gives ApiError 403 not-allowed, finalFailureOf returns the FIXED text (no Retry; reportReadFailures already stops retries); missing unit (errors not-found) and missing report (NOT_FOUND) give 404 'This report no longer exists.'; TEMPLATE_NOT_SUPPORTED gives 422, the newer-version text. useReportEditing shows the FIXED text for not-allowed and otherwise behaves as today. The print read port is Pick<ReportsApi, getReport>; the report document selects no notes.
```

```text
codegen.ts maps scalar UUID to string; strictScalars otherwise stops generation.
```

```text
S1 adds protected GivenInesMayChange(unit) (unit admin, leaf or upper) to GraphQlAtThePortTest, so S2 to S4 need no edit of this frozen support.
```

```text
Slow component tests of the report read and PDF (ReportView.test.tsx, ReportView.exportPdf.test.tsx, ReportView.exportPdf.failures.test.tsx, ReportsTab.exportPdf.test.tsx): move each rule that lives in a function into a .test.ts, keep one or two component tests per screen. Owner: acceptance designer; new files only for oracle content.
```

```text
The forty/fifty units cost test keeps asking lists only (unit 10 plus reports 10); the frontend's one-unit document with reportCreation costs 10 more, far under 1000. Its alias document drops the two moved fields.
```

```text
IReportQueries.Creation(owner) returns a ReportOutcome<ReportCreation> like List. For a unit deleted while the request runs, Unit.reportCreation answers code not-found in the errors list, exactly as Unit.reports does.
```

##### Constraints

None.

##### Reuse

Report schema types

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

CreateNew

```text
No domain or REST type may be exposed.
```

ReportQueries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs\:11

Reuse

```text
Get already owns not-found, unsupported and the content.
```

ApiError

Lighthouse\.Frontend\/src\/services\/Api\/askGraphQl\.ts\:2

Reuse

```text
askGraphQl already turns not-allowed into 403 with problemCode.
```

ReportCreation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportCreation\.cs

CreateNew

```text
No existing file owns this: BlockedByLimit and FreeLimit, one record.
```

IReportQueries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs\:5

Extend

```text
Creation(owner).
```

ReportQueries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs\:11

Extend

```text
Owns the free-limit rule already; computes it for the new field.
```

UnitReportField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportField\.cs

CreateNew

```text
No existing file owns this: Unit.report, [UnitRead], cost 10.
```

UnitReportCreationField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportCreationField\.cs

CreateNew

```text
No existing file owns this: Unit.reportCreation, [UnitRead], cost 10.
```

ReportPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportPayload\.cs

CreateNew

```text
No existing file owns this: Value or refusal.
```

ReportRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusal\.cs

CreateNew

```text
No existing file owns this: Reason and earliestStart from a code.
```

ReportRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

CreateNew

```text
No existing file owns this: Closed enum and its code mapping.
```

ReportDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

CreateNew

```text
No existing file owns this: Schema type Report.
```

ThenAndNowDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ThenAndNowDetails\.cs

CreateNew

```text
No existing file owns this: Schema type of the two windows and metrics.
```

ReportWindowDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportWindowDetails\.cs

CreateNew

```text
No existing file owns this: Window type.
```

ReportMetricDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportMetricDetails\.cs

CreateNew

```text
No existing file owns this: key, atThen, atNow.
```

ReportNumber

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNumber\.cs

CreateNew

```text
No existing file owns this: number, value, sampleSize, absentReason.
```

UnitReports

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs\:6

Extend

```text
Drops the two limit fields.
```

UnitReportsField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs\:12

Extend

```text
Returns reports only.
```

ReportsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:9

Extend

```text
Registers the new schema types.
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Extend

```text
Membership rows for new types.
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Rows for adapter types carrying access attributes.
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Regenerated.
```

codegen

Lighthouse\.Frontend\/codegen\.ts\:1

Extend

```text
UUID scalar.
```

unitReportsQuery

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts\:3

Extend

```text
Selects reportCreation.
```

reportQuery

Lighthouse\.Frontend\/src\/modules\/reports\/reportQuery\.ts

CreateNew

```text
No existing file owns this: Report document, no notes.
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts\:29

Extend

```text
getReport and reason table.
```

useReportRead

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportRead\.ts\:14

Extend

```text
Reads through ReportsApi.
```

ReportView

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx\:35

Extend

```text
Reads through ReportsApi.
```

useReportEditing

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportEditing\.tsx\:36

Extend

```text
Reads through ReportsApi; access text.
```

PrintReadPort

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts\:6

Extend

```text
Pick from ReportsApi.
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx\:141

Extend

```text
Builds the port from reportsApi.
```

ReportRefusalCode

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts\:15

Extend

```text
finalFailureOf says access is missing.
```

ReportOwnerRole

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts\:4

Extend

```text
Drops the REST report schema.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:75

Extend

```text
Removes getReport.
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts\:13

Extend

```text
Drops the cases of getReport, which leaves ReportService. A changed test, neither oracle nor support.
```

##### Impact

consumer

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/ReportsChips\.tsx

UnchangedCompatible

```text
Same list shape.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Overview\/OwnerDeleteDialog\.tsx

UnchangedCompatible

```text
Same list shape.
```

test\-kit

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

UnchangedCompatible

```text
Gives one mock as service and port; method names equal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportCreation\.cs

Changed

```text
BlockedByLimit and FreeLimit, one record.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs

Changed

```text
Creation(owner).
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Changed

```text
Owns the free-limit rule already; computes it for the new field.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportField\.cs

Changed

```text
Unit.report, [UnitRead], cost 10.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportCreationField\.cs

Changed

```text
Unit.reportCreation, [UnitRead], cost 10.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportPayload\.cs

Changed

```text
Value or refusal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusal\.cs

Changed

```text
Reason and earliestStart from a code.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Changed

```text
Closed enum and its code mapping.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Changed

```text
Schema type Report.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ThenAndNowDetails\.cs

Changed

```text
Schema type of the two windows and metrics.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportWindowDetails\.cs

Changed

```text
Window type.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportMetricDetails\.cs

Changed

```text
key, atThen, atNow.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNumber\.cs

Changed

```text
number, value, sampleSize, absentReason.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

Changed

```text
Drops the two limit fields.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportsField\.cs

Changed

```text
Returns reports only.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers the new schema types.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Changed

```text
Membership rows for new types.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
Rows for adapter types carrying access attributes.
```

published contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Regenerated.
```

implementation

Lighthouse\.Frontend\/codegen\.ts

Changed

```text
UUID scalar.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Changed

```text
Selects reportCreation.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportQuery\.ts

Changed

```text
Report document, no notes.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
getReport and reason table.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportRead\.ts

Changed

```text
Reads through ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx

Changed

```text
Reads through ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportEditing\.tsx

Changed

```text
Reads through ReportsApi; access text.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts

Changed

```text
Pick from ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Changed

```text
Builds the port from reportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Changed

```text
finalFailureOf says access is missing.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Changed

```text
Drops the REST report schema.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Changed

```text
Removes getReport.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Changed

```text
Drops the cases of getReport, which leaves ReportService. A changed test, neither oracle nor support.
```

##### Agreement

Unit reports answer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReports\.cs

Producer

Migrated

```text
Limit fields leave; samples updated.
```

Unit reports answer

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Consumer

Migrated

```text
Maps reportCreation back into the list shape.
```

##### Not applicable

prefactoring

```text
No unchanged-behaviour move: the limit move changes the contract and its tests. Touched files hold one type each, except models/Report.ts, which holds the screen types consumed by about forty tests; splitting it now serves no change of this slice.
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

###### L3

```text
Every existing report read over GraphQL holds the same content as the service port answers for it
```

Refinement

Adapter

Reports\.Adapters\.GraphQl

###### Treatment

Finite

###### Cases

```text
Then and Now report on a leaf unit
```

```text
same on an upper level
```

```text
never-captured metric absent from the list
```

```text
number with absentReason and no value
```

```text
unknown later metric key passed on
```

```text
unsupported template
```

```text
missing report
```

```text
unreadable and missing unit
```

```text
The mapping is a closed record shape; report rules are proved at the service port
```

###### Evidence

None.

###### L4

```text
reportCreation equals what the REST list reported: blockedByLimit and freeLimit
```

Invariant

Application

ReportQueries

###### Treatment

Finite

###### Cases

```text
free licence with no report
```

```text
free licence with one report
```

```text
premium with one report
```

```text
Finite inputs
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

```text
S1
```

Safety

Pass

DesignedNotBuilt

```text
Access attribute before lookup and payload constructed only from ReportOutcome; oracle cases of the slice falsify it.
```

###### Evidence

None.

```text
S1
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each value is built from today service-port outcomes that already answer REST.
```

###### Evidence

None.

```text
S1
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/graphql to schema field to application port, then ReportsApi to the named hook and screen.
```

###### Evidence

None.

```text
S1
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous bounded request, no waiting on another process or retry of its own.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T19

```text
Each new Reports type sits in its layer list; Reports Domain and Application are reached only as listed and Application gains no edge into data, API, adapters or the RBAC service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T20

```text
Every new Reports type has its row in ReportsMembership with file and layer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T21

```text
Only listed outside types reach Access Application or Contracts: the new fields that carry UnitRead are added to the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T3

```text
The report answer the server writes is the one ReportsApi reads
```

Report answer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

```text
Committed sample compared by the backend, fed to ReportsApi
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiReport\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/ReportsApiReport.test.ts
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitKey\.cs

Create

```text
The unit a change names.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitWriteAttribute\.cs

Create

```text
Write right declaration.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Extend

```text
Required right and UnitKey argument.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Registers input UnitKey.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Extend

```text
Mutation type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

Create

```text
Unit.reportTemplates.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Create

```text
Templates type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Create

```text
The three mutations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Create

```text
Input NewReport.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Create

```text
Input ReportEdit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/DeleteReportPayload\.cs

Create

```text
refusal only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

Extend

```text
UnitWrite counts as a declaration.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
New Access contracts.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
New Access contracts and adapters.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Create

```text
Template query and three mutations.
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Extend

```text
getTemplates, createReport, editReport, deleteReport.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportDeletion\.tsx

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
Drops the templates schema.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

```text
Removes four methods.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Extend

```text
Drops the cases of getTemplates, createReport, editReport and deleteReport. A changed test, neither oracle nor support.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportChangesOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportChangesOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest|FullyQualifiedName~AFieldWithTheReadRightNamesItsUnitTest|FullyQualifiedName~CallersMistakeOverGraphQlTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/ReportsApiChanges.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiChanges\.test\.ts

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-changes\-answers\.json

None.

None.

#### Public oracle

```text
Alex and Ines send createReport, editReport, deleteReport and reportTemplates on a leaf and an upper level; ReportsApi is fed the committed answers
```

```text
Writers change and reread the report; each refusal gives the reason, earliestStart and unchanged storage; readers without write right get not-allowed
```

```text
A mutation that writes before the right is checked, loses earliestStart, or overwrites on an outdated token
```

##### Promises

P2

P3

P7

#### Prefactoring

```text
In UnitAccessCheck, pass the required right and the way to find the unit as values of one check, read right only
```

```text
Every read answer and schema refusal stays identical
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/AFieldWithTheReadRightNamesItsUnitTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AFieldWithTheReadRightNamesItsUnitTest|FullyQualifiedName~UnitReportsOverGraphQlTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Unit.reportTemplates: ReportTemplates! { today earliestStart minimumLengthDays templates { templateKey metrics { key } } } [UnitRead], errors list only. Mutations createReport(unit: UnitKey!, report: NewReport!): ReportPayload!, editReport(unit, id, edit: ReportEdit!): ReportPayload!, deleteReport(unit, id): DeleteReportPayload! { refusal }.
```

```text
UnitKey { level number } is a record in Access/Contracts, registered as input type UnitKey by AddAccessToSchema. UnitWriteAttribute joins Access/Contracts; UnitAccessCheck asks RightOnLevel.For(level, TeamWrite) before the resolver, and finds the unit from a UnitKey argument. The access rule test accepts UnitWrite. AddMutationType lands in GraphQlApi with the first mutation.
```

```text
Refusals: create: name-missing, name-too-long, template-not-supported, report-cap-reached, window codes (then-before-cutoff and now-before-cutoff with earliestStart from Templates(owner)), metric codes. edit: NOT_FOUND, TEMPLATE_NOT_SUPPORTED, name, window and metric codes, CHANGED_MEANWHILE. delete: NOT_FOUND, CHANGED_MEANWHILE. Each mutation resolver catches DbUpdateConcurrencyException and answers CHANGED_MEANWHILE, as REST's 409.
```

```text
Without the write right: errors not-allowed (403 in ReportsApi), so the wizard and delete dialog keep today's generic words. With the right, a missing unit: errors not-found. NewReport without thenAndNow for then-and-now: errors invalid-request. concurrencyToken is non-null in ReportEdit.
```

```text
ReportsApi.createReport returns the id, editReport the whole report with the S1 report document; ReportWizard and useReportDeletion keep their cache updates and 404/409 handling.
```

```text
Slow component tests to move down: the two wizards first (ReportsTab.createWizard.test.tsx, ReportView.editWizard.test.tsx share cases), then ReportsTab.test.tsx; rules into reportWizardRules.test.ts or a sibling, one or two component tests stay.
```

##### Constraints

None.

##### Reuse

ReportCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs\:10

Reuse

```text
Single owner of create, edit, delete and their refusals.
```

RightOnLevel

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RightOnLevel\.cs\:11

Reuse

```text
Already maps TeamWrite on upper levels.
```

saveFailureCopyFor

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportWizardRules\.ts\:31

Reuse

```text
With refusalCopyFor reads ApiError code, problemCode and earliestStart.
```

UnitKey

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitKey\.cs

CreateNew

```text
No existing file owns this: The unit a change names.
```

UnitWriteAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitWriteAttribute\.cs

CreateNew

```text
No existing file owns this: Write right declaration.
```

UnitAccessCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs\:17

Extend

```text
Required right and UnitKey argument.
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:11

Extend

```text
Registers input UnitKey.
```

GraphQlApi

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs\:6

Extend

```text
Mutation type.
```

UnitReportTemplatesField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

CreateNew

```text
No existing file owns this: Unit.reportTemplates.
```

ReportTemplatesDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

CreateNew

```text
No existing file owns this: Templates type.
```

ReportChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

CreateNew

```text
No existing file owns this: The three mutations.
```

NewReportInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

CreateNew

```text
No existing file owns this: Input NewReport.
```

ReportEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

CreateNew

```text
No existing file owns this: Input ReportEdit.
```

DeleteReportPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/DeleteReportPayload\.cs

CreateNew

```text
No existing file owns this: refusal only.
```

ReportsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:9

Extend

```text
Registers them.
```

EveryActionDeclaresItsAccessArchitectureTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs\:18

Extend

```text
UnitWrite counts as a declaration.
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
New Access contracts.
```

AccessAndLicensingMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:11

Extend

```text
New Access contracts and adapters.
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
New rows.
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Extend

```text
New rows.
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Regenerated.
```

reportChangeDocuments

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

CreateNew

```text
No existing file owns this: Template query and three mutations.
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts\:29

Extend

```text
getTemplates, createReport, editReport, deleteReport.
```

ReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx\:52

Extend

```text
Uses ReportsApi.
```

useReportDeletion

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportDeletion\.tsx\:48

Extend

```text
Uses ReportsApi.
```

ReportOwnerRole

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts\:4

Extend

```text
Drops the templates schema.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:75

Extend

```text
Removes four methods.
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts\:13

Extend

```text
Drops the cases of getTemplates, createReport, editReport and deleteReport. A changed test, neither oracle nor support.
```

##### Impact

test\-support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CallersMistakeOverGraphQlTest\.cs

UnchangedCompatible

```text
Caller-mistake answers stay.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitKey\.cs

Changed

```text
The unit a change names.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitWriteAttribute\.cs

Changed

```text
Write right declaration.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Changed

```text
Required right and UnitKey argument.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Changed

```text
Registers input UnitKey.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Host\/GraphQlApi\.cs

Changed

```text
Mutation type.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

Changed

```text
Unit.reportTemplates.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Changed

```text
Templates type.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Changed

```text
The three mutations.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Changed

```text
Input NewReport.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Changed

```text
Input ReportEdit.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/DeleteReportPayload\.cs

Changed

```text
refusal only.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers them.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

Changed

```text
UnitWrite counts as a declaration.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
New Access contracts.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
New Access contracts and adapters.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

published contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Regenerated.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Changed

```text
Template query and three mutations.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
getTemplates, createReport, editReport, deleteReport.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportDeletion\.tsx

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Changed

```text
Drops the templates schema.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Changed

```text
Removes four methods.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Changed

```text
Drops the cases of getTemplates, createReport, editReport and deleteReport. A changed test, neither oracle nor support.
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

###### L1

```text
A refused change leaves the stored report unchanged and answers the reason REST answers as code
```

Invariant

Adapter

Reports\.Adapters\.GraphQl

###### Treatment

Finite

###### Cases

```text
name missing
```

```text
name too long
```

```text
template not supported
```

```text
cap reached
```

```text
window before kept history with earliestStart
```

```text
outdated concurrency token
```

```text
delete of a missing report
```

```text
viewer on a leaf and an upper level
```

```text
missing unit with the right
```

```text
One case per class of refusal; per-rule cases stay at the service port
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

```text
S2
```

Safety

Pass

DesignedNotBuilt

```text
Access attribute before lookup and payload constructed only from ReportOutcome; oracle cases of the slice falsify it.
```

###### Evidence

None.

```text
S2
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each value is built from today service-port outcomes that already answer REST.
```

###### Evidence

None.

```text
S2
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/graphql to schema field to application port, then ReportsApi to the named hook and screen.
```

###### Evidence

None.

```text
S2
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous bounded request, no waiting on another process or retry of its own.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
Each new Reports type sits in its layer list; Reports Domain and Application are reached only as listed and Application gains no edge into data, API, adapters or the RBAC service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T5

```text
Every new Reports type has its row in ReportsMembership with file and layer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T6

```text
UnitKey and UnitWriteAttribute stay in Access Contracts, their enforcement in Adapters.GraphQl, and each new outside type reaching Access is listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T7

```text
UnitWrite counts as an access declaration; a Mutation or Unit field with none is still reported
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EveryActionDeclaresItsAccessArchitectureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~EveryActionDeclaresItsAccessArchitectureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T8

```text
Every new Access contract has its row in ContextContractsMembership
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ContextContractsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T9

```text
Every new Access type has its row in AccessAndLicensingMembership
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessAndLicensingMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

Create

```text
Port: who is writing a note.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportNoteCallers\.cs

Create

```text
Auth mode and profile to caller.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

Create

```text
Only implementation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportNotesControllerBase\.cs

Extend

```text
Delegates the rule.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RequestCaller\.cs

Create

```text
Scoped principal holder.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Extend

```text
Fills the holder.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Registers it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Registers the port in AddGraphQlSchema; forces the full backend integration suite.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotesField\.cs

Create

```text
Report.notes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteDetails\.cs

Create

```text
Note type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteChangeFields\.cs

Create

```text
Three mutations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotePayload\.cs

Create

```text
Note or refusal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Extend

```text
Keeps its unit, unexposed, for notes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
RequestCaller.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
RequestCaller.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportNoteDocuments\.ts

Create

```text
Query and three mutations.
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Extend

```text
getNotes, addNote, updateNote, deleteNote.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportNotes\.ts

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportNotes\.tsx

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportNote\.ts

Extend

```text
Drops schema and instants.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Extend

```text
Removes four methods.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Extend

```text
Drops the cases of getNotes, addNote, updateNote and deleteNote. A changed test, neither oracle nor support.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportNotesOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportNotesOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~ReportNotesControllerCallerTest|FullyQualifiedName~ReportsModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/ReportsApiNotes.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiNotes\.test\.ts

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-notes\-answers\.json

None.

None.

#### Public oracle

```text
Author, another writer, a viewer and nobody read and change notes over the in-process schema; ReportsApi is fed the committed answers
```

```text
Notes newest first with canModify per caller; refusals as REST; unchanged storage on refusal
```

```text
canModify true for a foreign note, an anonymous note with access rules on, or a viewer writing
```

##### Promises

P4

P7

#### Prefactoring

```text
Move the caller rule of ReportNotesControllerBase.CallerOf into a Reports application type that the controller method delegates to
```

```text
REST note answers and CallerOf results
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ReportNotesControllerCallerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportNotesControllerCallerTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Report.notes: [ReportNote!]! { id text createdOn lastEditedOn authorDisplayName canModify }, newest first; instants are not exposed (no screen reads them; IReportNote drops them). Mutations addReportNote(unit, reportId, text), editReportNote(unit, reportId, noteId, text), deleteReportNote(unit, reportId, noteId): ReportNotePayload! { note refusal }, all [UnitWrite].
```

```text
Caller: port IReportCallerRights in Reports.Application, implemented once in the API namespace (ReportCallerRights) and registered inside Program.AddGraphQlSchema so the in-process harness gets it. It reads the principal from a scoped Access.Contracts RequestCaller that UnitAccessCheck fills from context.GetUser(), the same identity it checks. Report.notes carries [ChecksAccessItself("The report it sits on was reached through a checked unit.")] so its own field fills the holder. Reports never sees the principal.
```

```text
CallerOf's rule (auth mode and profile to ReportNoteCaller) moves to the Reports application; ReportNotesControllerBase.CallerOf stays as a delegate, so its test is unchanged. The note's day comes from ILighthouseClock.ToInstanceDay as in ReportNoteDto.
```

```text
Refusals: add: NOT_FOUND, note-author-unknown, note-text-missing, note-text-too-long. edit: those plus note-not-yours and CHANGED_MEANWHILE. delete: NOT_FOUND, note-author-unknown, note-not-yours, CHANGED_MEANWHILE. Reading notes of a missing report: errors not-found is not used; getNotes selects report { notes } with the payload refusal and throws 404.
```

##### Constraints

None.

##### Reuse

RequestCaller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/UnitReadAttribute\.cs

CreateNew

```text
No Contracts type hands a caller to an API implementation; Reports may not take the principal.
```

ReportNoteCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportNoteCommands\.cs\:6

Reuse

```text
With the note queries, owns every note rule.
```

IReportCallerRights

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

CreateNew

```text
No existing file owns this: Port: who is writing a note.
```

ReportNoteCallers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportNoteCallers\.cs

CreateNew

```text
No existing file owns this: Auth mode and profile to caller.
```

ReportCallerRights

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

CreateNew

```text
No existing file owns this: Only implementation.
```

ReportNotesControllerBase

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportNotesControllerBase\.cs\:13

Extend

```text
Delegates the rule.
```

RequestCaller

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RequestCaller\.cs

CreateNew

```text
No existing file owns this: Scoped principal holder.
```

UnitAccessCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs\:17

Extend

```text
Fills the holder.
```

AccessModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs\:11

Extend

```text
Registers it.
```

Program

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs\:83

Extend

```text
Registers the port in AddGraphQlSchema; forces the full backend integration suite.
```

ReportNotesField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotesField\.cs

CreateNew

```text
No existing file owns this: Report.notes.
```

ReportNoteDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteDetails\.cs

CreateNew

```text
No existing file owns this: Note type.
```

ReportNoteChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteChangeFields\.cs

CreateNew

```text
No existing file owns this: Three mutations.
```

ReportNotePayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotePayload\.cs

CreateNew

```text
No existing file owns this: Note or refusal.
```

ReportDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

CreateNew

```text
No existing file owns this: Keeps its unit, unexposed, for notes.
```

ReportsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:9

Extend

```text
Registers them.
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Extend

```text
New rows.
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
New rows.
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
RequestCaller.
```

AccessAndLicensingMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs\:11

Extend

```text
RequestCaller.
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Regenerated.
```

reportNoteDocuments

Lighthouse\.Frontend\/src\/modules\/reports\/reportNoteDocuments\.ts

CreateNew

```text
No existing file owns this: Query and three mutations.
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts\:29

Extend

```text
getNotes, addNote, updateNote, deleteNote.
```

useReportNotes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportNotes\.ts\:16

Extend

```text
Uses ReportsApi.
```

ReportNotes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportNotes\.tsx\:25

Extend

```text
Uses ReportsApi.
```

IReportNote

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportNote\.ts\:4

Extend

```text
Drops schema and instants.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts\:75

Extend

```text
Removes four methods.
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

ReportService

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts\:13

Extend

```text
Drops the cases of getNotes, addNote, updateNote and deleteNote. A changed test, neither oracle nor support.
```

##### Impact

print\-guard

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

UnchangedCompatible

```text
Print document selects no notes.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

Changed

```text
Port: who is writing a note.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportNoteCallers\.cs

Changed

```text
Auth mode and profile to caller.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

Changed

```text
Only implementation.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportNotesControllerBase\.cs

Changed

```text
Delegates the rule.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Contracts\/RequestCaller\.cs

Changed

```text
Scoped principal holder.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/GraphQl\/UnitAccessCheck\.cs

Changed

```text
Fills the holder.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Changed

```text
Registers it.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Changed

```text
Registers the port in AddGraphQlSchema; forces the full backend integration suite.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotesField\.cs

Changed

```text
Report.notes.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteDetails\.cs

Changed

```text
Note type.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNoteChangeFields\.cs

Changed

```text
Three mutations.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotePayload\.cs

Changed

```text
Note or refusal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Changed

```text
Keeps its unit, unexposed, for notes.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers them.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
RequestCaller.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Changed

```text
RequestCaller.
```

published contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Regenerated.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportNoteDocuments\.ts

Changed

```text
Query and three mutations.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
getNotes, addNote, updateNote, deleteNote.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportNotes\.ts

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportNotes\.tsx

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportNote\.ts

Changed

```text
Drops schema and instants.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Changed

```text
Removes four methods.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Changed

```text
Drops the cases of getNotes, addNote, updateNote and deleteNote. A changed test, neither oracle nor support.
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

###### L2

```text
A note is changed only by whom today rules allow, and canModify says the same
```

Invariant

Adapter

Reports\.Adapters\.GraphQl

###### Treatment

Finite

###### Cases

```text
author edits own note
```

```text
other user sees canModify false and is refused note-not-yours
```

```text
access rules off: anonymous may change
```

```text
text missing and too long
```

```text
viewer may read but not write
```

```text
missing report
```

```text
Closed set of caller kinds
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

```text
S3
```

Safety

Pass

DesignedNotBuilt

```text
Access attribute before lookup and payload constructed only from ReportOutcome; oracle cases of the slice falsify it.
```

###### Evidence

None.

```text
S3
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each value is built from today service-port outcomes that already answer REST.
```

###### Evidence

None.

```text
S3
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/graphql to schema field to application port, then ReportsApi to the named hook and screen.
```

###### Evidence

None.

```text
S3
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous bounded request, no waiting on another process or retry of its own.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T10

```text
Each new Reports type sits in its layer list; Reports Domain and Application are reached only as listed and Application gains no edge into data, API, adapters or the RBAC service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T11

```text
Every new Reports type has its row in ReportsMembership with file and layer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T12

```text
RequestCaller stays in Access Contracts, filled only by Adapters.GraphQl, and each new outside type reaching Access is listed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T13

```text
Every new Access contract has its row in ContextContractsMembership
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ContextContractsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T14

```text
Every new Access type has its row in AccessAndLicensingMembership
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessAndLicensingMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerReadAccess\.cs

Create

```text
Reading rights port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReadableReportOwners\.cs

Create

```text
Readable owners rule.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

Extend

```text
Reading and writing access.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

Extend

```text
Implements them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportOwnerReadAccess\.cs

Create

```text
RBAC call.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs

Extend

```text
Uses the moved rule; deprecated.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportsAcrossUnitsFields\.cs

Create

```text
Two queries.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationOptionsDetails\.cs

Create

```text
Options type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

Create

```text
Two mutations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkCreationPayload\.cs

Create

```text
Outcomes or refusal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkRemovalPayload\.cs

Create

```text
Outcomes or refusal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

Extend

```text
level, number, unitName.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedByGraphQlAttribute\.cs

Create

```text
Marker.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedRoutesAreDeprecatedFilter\.cs

Extend

```text
Honours it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

Extend

```text
Marked.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs

Extend

```text
Marked.
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
New rows.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts

Create

```text
Two queries, two mutations.
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Extend

```text
Four methods.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useAllReports\.ts

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportRemoval\.ts

Extend

```text
Uses ReportsApi.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportsAcrossOwners\.ts

Extend

```text
Drops zod schemas.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
Drops remaining schemas.
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

```text
Drops reportService.
```

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Extend

```text
Mock as port.
```

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Extend

```text
Mock as port.
```

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Extend

```text
Mock as port.
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
Drops the service mock.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportsAcrossUnitsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsAcrossUnitsOverGraphQlTest|FullyQualifiedName~CommittedGraphQlSchemaTest|FullyQualifiedName~OpenApi|FullyQualifiedName~ReportsControllerTest|FullyQualifiedName~ReportsModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/ReportsApiAcrossUnits.test.ts src/modules/reports/all/reportsPage.enforcement.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApiAcrossUnits\.test\.ts

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/reports\-across\-units\-answers\.json

Lighthouse\.Frontend\/src\/modules\/reports\/all\/reportsPage\.enforcement\.test\.ts

None.

None.

#### Public oracle

```text
Alex, a viewer and nobody ask reports and reportCreationOptions and run createReports and deleteReports; ReportsApi is fed the committed answers; the committed API description is read
```

```text
Only readable units and reports; one outcome per unit or report; whole-run refusals change nothing; every REST report path deprecated
```

```text
An unreadable unit named, a 51st item accepted, premium skipped, or one report path not deprecated
```

##### Promises

P5

P6

P7

P8

#### Prefactoring

```text
Extract the readable-owner filter of ReportsController into a Reports application type behind a reading-rights port implemented in the API
```

```text
REST list and creation-options answers; controller constructor
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ReportsControllerTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsControllerTest|FullyQualifiedName~ReportsModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Query.reports: [ReportSummary!]! and Query.reportCreationOptions: { today minimumLengthDays templates { templateKey metricKeys { leaf upper } } units { level number name earliestStart } }, [ChecksAccessItself]. ReportSummary gains level, number and nullable unitName (null on a unit's own list).
```

```text
createReports(units: [UnitKey!]!, report: NewReport!): { outcomes { level number unitName reportId refusal } refusal } and deleteReports(ids: [Int!]!): { outcomes { reportId removed reason } refusal }. reason uses ReportRefusalReason; ALREADY_GONE is removed with a reason. Order of checks for creation: premium (ILicenseService from Licensing.Contracts, in the resolver, NEEDS_PREMIUM), then input shape, then count of distinct units (TOO_MANY). Removal counts ids before distinct. Empty list or unknown level: errors invalid-request. Write access per unit stays ReportOwnerWriteAccess, obtained through IReportCallerRights.
```

```text
ReadableOwners moves to the Reports application (ReadableReportOwners) behind IReportOwnerReadAccess; its implementation stays in the API namespace and ReportsController uses both with its constructor unchanged.
```

```text
Deprecation: ReplacedByGraphQlAttribute beside ReplacedByUnitRouteAttribute, honoured by the same filter, on the actions of UnitReportsController, UnitReportNotesController and ReportsController (team and portfolio routes are deprecated already). Obsolete is not used: warnings are errors. openapi/v1.json is regenerated. The oracle asserts every path containing /reports in the committed document is deprecated.
```

```text
ReportService.ts and ReportService.test.ts and reportService in ApiServiceContext are deleted; the zod schemas of reports go; types and MOST_PER_BULK_RUN stay. Test kits give their mock as reportsApi only. reportsPage.enforcement.test.ts excludes ReportsApi.ts instead of ReportService.ts (acceptance designer).
```

```text
E2E: UnitOnAnyLevel.spec.ts uses the REST address only for cleanup, which keeps working; no E2E change for addresses.
```

```text
Slow component tests to move down: BulkReportWizard.test.tsx, ReportsPage.combinedPdf.test.tsx, ReportsPage.usageData.test.tsx.
```

##### Constraints

None.

##### Reuse

ReportBulkRemover

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkRemover\.cs\:6

Reuse

```text
With ReportBulkCommands, owns per-item outcomes and ordering.
```

ReportOwnerWriteAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportOwnerWriteAccess\.cs\:14

Reuse

```text
Existing write port implementation.
```

IReportOwnerReadAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerReadAccess\.cs

CreateNew

```text
No existing file owns this: Reading rights port.
```

ReadableReportOwners

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReadableReportOwners\.cs

CreateNew

```text
No existing file owns this: Readable owners rule.
```

IReportCallerRights

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

CreateNew

```text
No existing file owns this: Reading and writing access.
```

ReportCallerRights

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

CreateNew

```text
No existing file owns this: Implements them.
```

ReportOwnerReadAccess

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportOwnerReadAccess\.cs

CreateNew

```text
No existing file owns this: RBAC call.
```

ReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs\:16

Extend

```text
Uses the moved rule; deprecated.
```

ReportsAcrossUnitsFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportsAcrossUnitsFields\.cs

CreateNew

```text
No existing file owns this: Two queries.
```

ReportCreationOptionsDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationOptionsDetails\.cs

CreateNew

```text
No existing file owns this: Options type.
```

BulkReportChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

CreateNew

```text
No existing file owns this: Two mutations.
```

BulkCreationPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkCreationPayload\.cs

CreateNew

```text
No existing file owns this: Outcomes or refusal.
```

BulkRemovalPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkRemovalPayload\.cs

CreateNew

```text
No existing file owns this: Outcomes or refusal.
```

ReportSummaryType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs\:8

Extend

```text
level, number, unitName.
```

ReportsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:9

Extend

```text
Registers them.
```

ReplacedByGraphQlAttribute

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedByGraphQlAttribute\.cs

CreateNew

```text
No existing file owns this: Marker.
```

ReplacedRoutesAreDeprecatedFilter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedRoutesAreDeprecatedFilter\.cs\:6

Extend

```text
Honours it.
```

UnitReportsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs\:19

Extend

```text
Marked.
```

UnitReportNotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs\:22

Extend

```text
Marked.
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:156

Extend

```text
Regenerated.
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:40

Extend

```text
New rows.
```

AccessModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
New rows.
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Regenerated.
```

reportsAcrossUnitsDocuments

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts

CreateNew

```text
No existing file owns this: Two queries, two mutations.
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts\:29

Extend

```text
Four methods.
```

useAllReports

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useAllReports\.ts\:6

Extend

```text
Uses ReportsApi.
```

useReportCreationOptions

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts\:9

Extend

```text
Uses ReportsApi.
```

useBulkReportCreation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts\:16

Extend

```text
Uses ReportsApi.
```

useBulkReportRemoval

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportRemoval\.ts\:18

Extend

```text
Uses ReportsApi.
```

INewReport

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportsAcrossOwners\.ts\:3

Extend

```text
Drops zod schemas.
```

ReportOwnerRole

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts\:4

Extend

```text
Drops remaining schemas.
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:171

Extend

```text
Drops reportService.
```

RenderResult

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx\:4

Extend

```text
Mock as port.
```

RenderResult

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:3

Extend

```text
Mock as port.
```

RenderResult

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:6

Extend

```text
Mock as port.
```

Mocked

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Extend

```text
Drops the service mock.
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

##### Impact

deleted\-file

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.ts

Changed

```text
Deleted with its test once no method remains.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportOwnerReadAccess\.cs

Changed

```text
Reading rights port.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReadableReportOwners\.cs

Changed

```text
Readable owners rule.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCallerRights\.cs

Changed

```text
Reading and writing access.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportCallerRights\.cs

Changed

```text
Implements them.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportOwnerReadAccess\.cs

Changed

```text
RBAC call.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs

Changed

```text
Uses the moved rule; deprecated.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportsAcrossUnitsFields\.cs

Changed

```text
Two queries.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationOptionsDetails\.cs

Changed

```text
Options type.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

Changed

```text
Two mutations.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkCreationPayload\.cs

Changed

```text
Outcomes or refusal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkRemovalPayload\.cs

Changed

```text
Outcomes or refusal.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSummaryType\.cs

Changed

```text
level, number, unitName.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers them.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedByGraphQlAttribute\.cs

Changed

```text
Marker.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Swagger\/ReplacedRoutesAreDeprecatedFilter\.cs

Changed

```text
Honours it.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportsController\.cs

Changed

```text
Marked.
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UnitReportNotesController\.cs

Changed

```text
Marked.
```

published contract

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
Regenerated.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Changed

```text
New rows.
```

published contract

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Regenerated.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts

Changed

```text
Two queries, two mutations.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
Four methods.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useAllReports\.ts

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useReportCreationOptions\.ts

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportRemoval\.ts

Changed

```text
Uses ReportsApi.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportsAcrossOwners\.ts

Changed

```text
Drops zod schemas.
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Changed

```text
Drops remaining schemas.
```

implementation

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Changed

```text
Drops reportService.
```

test

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Changed

```text
Mock as port.
```

test

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Changed

```text
Mock as port.
```

test

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Changed

```text
Mock as port.
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Changed

```text
Drops the service mock.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Lists every Reports type with its file and layer; the new types of this slice need rows.
```

deleted\-file

Lighthouse\.Frontend\/src\/services\/Api\/ReportService\.test\.ts

Changed

```text
Deleted with ReportService.ts.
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

###### L5

```text
The page of all reports names and offers only units and reports the caller may read, on every level
```

Invariant

Application

ReadableReportOwners

###### Treatment

Finite

###### Cases

```text
admin sees leaf and upper units
```

```text
viewer of one unit sees only it
```

```text
nobody readable yields empty lists
```

```text
Finite role matrix
```

###### Evidence

None.

###### L6

```text
A bulk run answers one outcome per distinct unit or report, and a whole-run refusal changes nothing
```

Invariant

Adapter

Reports\.Adapters\.GraphQl

###### Treatment

Finite

###### Cases

```text
no premium: NEEDS_PREMIUM before any other check
```

```text
51 distinct units: TOO_MANY
```

```text
51 ids: TOO_MANY
```

```text
empty list: invalid-request
```

```text
mixed writable and not writable units
```

```text
already gone report
```

```text
Ceilings and outcome kinds are finite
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

```text
S4
```

Safety

Pass

DesignedNotBuilt

```text
Access attribute before lookup and payload constructed only from ReportOutcome; oracle cases of the slice falsify it.
```

###### Evidence

None.

```text
S4
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each value is built from today service-port outcomes that already answer REST.
```

###### Evidence

None.

```text
S4
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/graphql to schema field to application port, then ReportsApi to the named hook and screen.
```

###### Evidence

None.

```text
S4
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one synchronous bounded request, no waiting on another process or retry of its own.
```

###### Evidence

None.

##### Risks

None.

##### Architectural tests

###### T15

```text
Each new Reports type sits in its layer list; Reports Domain and Application are reached only as listed and Application gains no edge into data, API, adapters or the RBAC service
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T16

```text
Every new Reports type has its row in ReportsMembership with file and layer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ReportsMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T17

```text
Each new schema type that declares its access is in the list of outside types reaching Access
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessModuleBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T18

```text
Only the bulk creation and removal hooks start a bulk run; the call now goes to ReportsApi.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/reportsPage\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/all/reportsPage.enforcement.test.ts
```

##### Contract tests

None.

## ADRs

None.
