# Architecture brief: epic\-6707\-report\-parts

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The sections and the notes choice stay off every record REST sends (ReportRead, ReportTemplateMetricRead, ReportCreationTemplate, NewReport). They travel in records of Modules/Reports/Domain: ReportLayout is what a report answers, ReportLayoutChoice what a caller asked for, OfferedSection what the wizard may offer. Rejected: a member on ReportRead hidden from JSON, because the OpenAPI document and the kernel would still carry it.
```

#### D2

```text
Answer: IReportQueries.Layout(owner, reportId) returns ReportOutcome<ReportLayout> from the stored row alone, without computing a metric. ReportDetails.Of and ReportPayload.Of take it as Lazy<ReportLayout>, so the row is read once, and only when a field of it is asked. UnitReportField and ReportChangeFields.Answer build it the same way: one report, a created one and an edited one share one path. A report deleted between the two reads answers no sections. A layout newer than the token does no harm: the save is refused as outdated.
```

#### D3

```text
Input: ReportEdit gets the optional init member Layout; not set means ReportLayoutChoice.NotNamed. IReportCommands.Create and IReportBulkCommands.CreateForEach get a form with the choice as one more argument; today's form stays as a default interface method that passes NotNamed. REST callers and the port tests keep compiling and mean: starting numbers on creation, stored ones on edit. NewReport stays as it is: it lives in Models, which may not name a Modules type, and a new record in Models/Reports would grow the kernel. Rejected: an optional parameter, because Moq set-ups are expression trees and cannot leave it out.
```

#### D4

```text
ReportSections (Modules/Reports/Domain) is the one owner of reading, starting sections, checking and keeping what is unknown. ThenAndNowTemplate asks it and still edits the stored JSON tree. IReportTemplate.Edit returns EditedReport(PayloadJson, ShownMetricKeys), and ReportCommands stores that shown list instead of the one it was sent, so shown metrics of a later version stay in the row.
```

#### D5

```text
Stored form, both members in S1: ThenAndNowPayload declares sections and notesInPdf as raw JsonNode?, left out when null. S1 writes sections only. notesInPdf in S1 is only declared and proven to survive in any shape. Its meaning, writing, schema field, inputs, wizard boxes and printing are S3: no field reaches the schema before a slice uses it.
```

#### D6

```text
Frontend: one function, shownSectionsOf, gives the shown sections in the server's order, each with its shown and hidden lines. Panels, header and PDF all use it, so they cannot disagree. New answer fields pass through reportAnswers unmapped; a report object without sections (existing test data) shows every number in catalogue order, which is the reading rule for old reports.
```

#### D7

```text
Formal check: no new model. The claim 'an edit loses nothing a later version wrote' was modelled in Quint at DESIGN (run and verify without violation, every rule failed when mutated); its rules are carried by the generated tests of ReportSections. No model for two people editing: one row and the unchanged version check, no new step. No model for the header: a function of one answer, no shared state. No model for the PDF waiting for notes: a function of its present inputs with no memory between looks; a table covers every combination. code-fact: not used (memory). typesafe: unavailable (refused by configuration).
```

#### D8

```text
Records match the per-module lists: every new backend type gets its row in ReportsMembership and in the layer list of ReportsModuleBoundariesArchUnitTest in the commit that adds it. No list of allowed dependencies grows.
```

### Constraints

#### K1

```text
REST answers and requests of reports do not change. The one change in openapi/v1.json is the reportSections list of the usage-data event, which is a REST request; see S1.
```

#### K2

```text
No migration. ShownMetricKeysJson alone decides what is shown; a section never says whether it is shown.
```

#### K3

```text
Say section, unit and level. No new type, member, field, route or test is named after Team or Portfolio. A section's numbers sit inside a settings type, in the answer and in the input, never on the section itself, so another setting can join later.
```

#### K4

```text
Oracle and support files are written by the acceptance designer only and are never edited by the crafter or a later slice. Existing samples (report-answer.json, report-changes-answers.json, reports-across-units-answers.json, unit-reports-answer.json) never grow: new samples are new files, and the backend oracles send documents of their own, so a later slice may add a field to the app's documents.
```

#### K5

```text
No new web host, container or E2E test. Every new test or row fails for a deliberate break, named in the commit or the report. Every backend filter ends with the five tracker exclusions and names one class.
```

#### K6

```text
Hidden numbers that did not get worse are not mentioned anywhere in the report (maintainer, 2026-12-23)
```

#### K7

```text
A part of a report is called a section, on screen, in code, in the stored data and in the glossary (maintainer, 2026-12-26)
```

#### K8

```text
The notes choice is off for existing and new reports; once it is on, author names are on until switched off (maintainer, 2026-12-23)
```

#### K9

```text
The sketches of the step, the header's warning and the notes in the PDF are approved as drawn in feature-delta.md (maintainer, 2026-12-26)
```

#### K10

```text
The Sections step has a line between sections and puts a section's numbers close beside its name, the move buttons at the right; no boxes and no chips (maintainer, 2026-12-26)
```
Governed slices: S2

#### K11

```text
The warning about hidden numbers never names Arrivals: only its gap counts as better or worse, and the gap is always shown (maintainer, 2026-12-26)
```
Governed slices: S1, S2

### Reuse

ReportSections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSections\.cs

CreateNew

```text
Nothing owns the order, starting numbers or keeping of unknown sections today; in the template it would be a domain rule in the application layer.
```

ThenAndNowTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs\:15

Extend

```text
Already edits the stored tree so that members it cannot name survive.
```

IReportMetric

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportMetric\.cs\:8

Extend

```text
A metric already owns its numbers; it now also says which it offers and which it starts with.
```

ReportRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/Persistence\/ReportRepository\.cs\:8

Reuse

```text
Same row, same version check.
```

summariseChange

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/changeSummary\.ts\:40

Extend

```text
The judgement of better and worse stays here; hidden numbers are judged by the same function.
```

ParentSourceRow

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.tsx\:71

Extend

```text
Its two buttons and focus rule become the shared MoveButtons; no second copy.
```

bylineOf

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportNoteByline\.ts\:4

Extend

```text
The PDF prints the same byline, with or without the name.
```

getUnit

Lighthouse\.Frontend\/src\/services\/Api\/UnitService\.ts\:39

Reuse

```text
Reads a unit by level and number; replaces the two reads by kind in the print port.
```

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
GraphQL adapter of the Reports module (Unit.report, reportTemplates, reportCreationOptions, createReport, editReport, createReports) on IReportQueries, IReportCommands and IReportBulkCommands; in the browser the wizard steps, the open report and the print pages
```

#### Driven ports

```text
IReportWriter and IReportReader (stored row, unchanged)
```

```text
IReportMetric (each metric says which numbers it offers and starts with)
```

```text
Adapters/GraphQl to Application to Domain; Models/Reports holds the raw payload and names no Modules type; print code imports no wizard, note editor or navigation code
```

#### Failures

None.

### Observations

```text
O1: the sections of a report as answered: ids in order, each with its shown numbers
```

list of section

```text
a stored section from one filled in by reading, and any stored entry this version does not know
```

```text
O2: the stored row after a change: shown list and payload
```

JSON

```text
which version wrote it
```

```text
O3: what the reader sees: panels, their lines, the header's groups and the warning, on screen and printed
```

text in order

```text
how the lines were sorted out
```

### Equality

O1

```text
Two layouts are equal when they answer the same section ids in the same order with the same set of numbers; numbers are always answered in the metric's own order.
```

### Constructors

ReportSections\.Read

\(JsonNode\? stored\, IReadOnlyList\<OfferedSection\> known\) \-\> ReportSections

ReportSections\.Starting

\(IReadOnlyList\<OfferedSection\> known\, ReportLayoutChoice asked\) \-\> ReportOutcome\<ReportSections\>

ReportSections\.Edited

\(ReportLayoutChoice asked\, IReadOnlyList\<string\> shown\) \-\> ReportOutcome\<JsonNode\?\>

### Laws

#### L1

```text
After an edit by this version every section, number and setting it does not know is still stored, whatever the edit asked for.
```

Invariant

Domain

ReportSections

##### Treatment

Broad

###### Generator

```text
Stored sections with known and unknown ids, unknown numbers, unknown settings and odd shapes, and edits that name none, some or all known sections in any order
```

0 to 7 stored entries\, 0 to 5 asked sections\, 0 to 4 numbers each

Fixed seed list in the test\, printed on failure

###### Must include

```text
an edit without sections
```

```text
an unknown section between two known ones
```

```text
an unknown number beside a changed one
```

one read or edit\, then one read

```text
Drop entries one at a time and rerun; no property library is in the project
```

```text
The unknown entries taken from the stored JSON before and after with JsonNode.DeepEquals
```

```text
Write the sections from the known ones only
```

##### Evidence

None.

#### L2

```text
Reading gives every known metric once: stored known sections in their order, then the missing ones in catalogue order.
```

Algebraic

Domain

ReportSections

##### Treatment

Broad

###### Generator

```text
Stored sections with known and unknown ids, unknown numbers, unknown settings and odd shapes, and edits that name none, some or all known sections in any order
```

0 to 7 stored entries\, 0 to 5 asked sections\, 0 to 4 numbers each

Fixed seed list in the test\, printed on failure

###### Must include

```text
an edit without sections
```

```text
an unknown section between two known ones
```

```text
an unknown number beside a changed one
```

one read or edit\, then one read

```text
Drop entries one at a time and rerun; no property library is in the project
```

```text
Ids compared with the catalogue as a set, and with the filtered stored order
```

```text
Append missing sections without removing duplicates
```

##### Evidence

None.

#### L3

```text
An edit without sections leaves the stored sections unchanged, and an edit that names a section with the numbers it already has keeps that stored entry.
```

RoundTrip

Domain

ReportSections

##### Treatment

Broad

###### Generator

```text
Stored sections with known and unknown ids, unknown numbers, unknown settings and odd shapes, and edits that name none, some or all known sections in any order
```

0 to 7 stored entries\, 0 to 5 asked sections\, 0 to 4 numbers each

Fixed seed list in the test\, printed on failure

###### Must include

```text
an edit without sections
```

```text
an unknown section between two known ones
```

```text
an unknown number beside a changed one
```

one read or edit\, then one read

```text
Drop entries one at a time and rerun; no property library is in the project
```

```text
JsonNode.DeepEquals of the stored member before and after
```

```text
Always rewrite the entry
```

##### Evidence

None.

### Refuted

None.

### Claims

None.

### States

Admitted

```text
An old payload without sections; a section without numbers, which reads as all; a hidden section without a chosen number; a section or number of a later version
```

ReportSections

Excluded

```text
A shown section that offers numbers and shows none, written by this version; the same section twice, asked by a caller
```

ReportSections

Admitted

```text
A stored member of another shape, for example a word instead of a list: it reads as not there and an edit without sections keeps it
```

ReportSections

### Models

None.

### Closure

```text
An edit keeps what it does not know
```

Safety

Pass

DesignedNotBuilt

```text
ADR-299, modelled in Quint at DESIGN; carried by the generated laws of ReportSections
```

##### Evidence

None.

```text
A chosen layout reaches the reader
```

PublicReachability

Pass

DesignedNotBuilt

```text
SectionsStep to createReport or editReport to ReportCommands to ThenAndNowTemplate to the stored row to IReportQueries.Layout to Report.sections to shownSectionsOf to panel, header and PDF
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
An older released version edits a report whose sections this version wrote
```

```text
Sections and notes choice stay, because every version edits the JSON tree
```

```text
The older version shows every number in catalogue order
```

```text
A lost section or notes choice
```

```text
An older version drops unknown shown metric keys; only this version onwards keeps them
```

ThenAndNowTemplate

#### Y2

Bypass

```text
A row edited in the database by hand
```

```text
The report opens
```

```text
A member of another shape reads as not there
```

```text
A report that cannot be opened because of its sections or notes choice
```

```text
None known
```

ReportSections

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSections\.cs

Create

```text
Reading, starting, checking, keeping.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSection\.cs

Create

```text
Id and numbers of one section.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/OfferedSection\.cs

Create

```text
Id, offered numbers, starting numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedSection\.cs

Create

```text
Id and optional numbers a caller names.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayout\.cs

Create

```text
What a report answers; sections now, the notes choice in S3.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayoutChoice\.cs

Create

```text
What a caller asked for; NotNamed for REST.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/EditedReport\.cs

Create

```text
Payload and shown list an edit hands back.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs

Extend

```text
Freeze takes the choice; Edit returns EditedReport; Layout; OfferedSections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs

Extend

```text
Asks ReportSections; keeps unknown shown keys.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportCommands\.cs

Extend

```text
ReportEdit.Layout; Create with the choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs

Extend

```text
Passes the choice; stores the shown list handed back.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportBulkCommands\.cs

Extend

```text
CreateForEach with the choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkCommands\.cs

Extend

```text
One choice for every unit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs

Extend

```text
Layout(owner, id); OfferedSections(templateKey).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Extend

```text
Reads the layout from the row.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportMetric\.cs

Extend

```text
Offered and starting numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ArrivalsReportMetric\.cs

Extend

```text
Says which numbers it offers and starts with.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/CycleTimeReportMetric\.cs

Extend

```text
Says which numbers it offers and starts with.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ThroughputReportMetric\.cs

Extend

```text
Says which numbers it offers and starts with.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WipReportMetric\.cs

Extend

```text
Says which numbers it offers and starts with.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WorkItemAgeReportMetric\.cs

Extend

```text
Says which numbers it offers and starts with.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/WindowedReportMetric\.cs

Extend

```text
Passes the offered numbers on where needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ReportMetricCatalog\.cs

Extend

```text
Passes the offered numbers on where needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ThenAndNowPayload\.cs

Extend

```text
Two raw members, left out when null.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs

Extend

```text
Four codes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSectionDetails\.cs

Create

```text
Answer type ReportSection.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportMetricSettingsDetails\.cs

Create

```text
Answer type ReportMetricSettings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSectionInput\.cs

Create

```text
Input type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportMetricSettingsInput\.cs

Create

```text
Input type.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs

Create

```text
Moved out of ReportRefusalReason.cs.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Extend

```text
Four members.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Extend

```text
sections from the layout.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportPayload\.cs

Extend

```text
Takes the layout.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Extend

```text
Input to choice; layout in the answer.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

Extend

```text
Passes the choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportField\.cs

Extend

```text
Takes the layout.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

Extend

```text
Takes the offered numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportsAcrossUnitsFields\.cs

Extend

```text
Takes the offered numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateMetricDetails\.cs

Extend

```text
numbers, startingNumbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs

Extend

```text
Passes the offered numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Extend

```text
Passes the offered numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationTemplateDetails\.cs

Extend

```text
metrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationOptionsDetails\.cs

Extend

```text
Passes the offered numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Extend

```text
sections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Extend

```text
sections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers the new schema types and inputs.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataReportSection\.cs

Create

```text
Closed list of sections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventDto\.cs

Create

```text
Moved out; reportSections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs

Extend

```text
Keeps the batch only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UsageDataController\.cs

Extend

```text
Hands the list on.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventReported\.cs

Extend

```text
The list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataEventShapes\.cs

Extend

```text
Which event may carry it, and the refusals.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/PostHogUsageDataPublisher\.cs

Extend

```text
report_sections in the list order.
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated: the usage-data event only.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Rows of the new types.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
Layer list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Files split; the new usage-data enum.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

Extend

```text
Admits a list of closed words.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/ReportSectionsTest\.cs

Create

```text
Generated laws and the table of rules.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateTest\.cs

Extend

```text
New Freeze form.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateEditTest\.cs

Extend

```text
New Edit result.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportCommandsTest\.cs

Extend

```text
New forms.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportBulkCommandsTest\.cs

Extend

```text
Set-ups with the choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportQueriesTest\.cs

Extend

```text
Layout.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportChangesOverGraphQlTest\.cs

Extend

```text
Set-up for the offered numbers of the stand-in queries, if needed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataEventShapesTests\.cs

Extend

```text
Rows moved down and the new refusals.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UsageData\/UsageDataPublishedMessageTests\.cs

Extend

```text
Rows moved down and the list sent.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UsageDataControllerTests\.cs

Extend

```text
The list is handed on.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportUsageEventsTests\.cs

Extend

```text
Loses the rows that moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/BulkReportsUsageEventTests\.cs

Extend

```text
Loses the rows that moved.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Extend

```text
sections.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.ts

Extend

```text
sections and offered numbers pass through.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Extend

```text
numbers of a template metric.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportsAcrossUnitsDocuments\.ts

Extend

```text
metrics of a creation template.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportRefusalFailure\.ts

Extend

```text
Four refusals.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportRefusalFailure\.test\.ts

Extend

```text
Four refusals.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
Section types; sections on report, new report and edit.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/ReportsAcrossOwners\.ts

Extend

```text
metrics.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/shownSections\.ts

Create

```text
Shown and hidden lines per shown section, in server order.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/shownSections\.test\.ts

Create

```text
Table.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/changeSummary\.ts

Extend

```text
Hidden lines that got worse.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/changeSummary\.test\.ts

Extend

```text
Table for the warning.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.ts

Extend

```text
Lines handed in.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.parity\.test\.tsx

Extend

```text
Lines handed in.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ReportPanels\.tsx

Extend

```text
Draws shownSectionsOf.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/CycleTimePanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/DailySpreadPanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ThroughputPanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/WipPanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/WorkItemAgePanel\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/thenNowComparison\.ts

Extend

```text
Compares the lines handed in.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/CycleTimePanel\.test\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/DailySpreadPanel\.test\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ThroughputPanel\.test\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.test\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.sides\.test\.tsx

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/thenNowComparison\.test\.ts

Extend

```text
lines input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/summaryLines\.ts

Extend

```text
Judges the shown lines.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/summaryLines\.test\.ts

Extend

```text
Shown lines.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowSummary\.tsx

Extend

```text
Takes the report; the warning row.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx

Extend

```text
Hands the report on.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintDocument\.tsx

Extend

```text
Hands the report on.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionRow\.tsx

Create

```text
Tick, name, place of one section.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricNumbersChoice\.tsx

Create

```text
The number boxes and their message.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowDraft\.ts

Extend

```text
sections in the draft.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowDraft\.test\.ts

Extend

```text
Untouched sections are not sent.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Extend

```text
Step Sections; isComplete.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Extend

```text
Label and isComplete.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Extend

```text
Copy.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.test\.ts

Extend

```text
Copy.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportWizardRules\.ts

Extend

```text
Which refusal belongs to the step.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportWizardRules\.test\.ts

Extend

```text
Label.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Extend

```text
Usage data from the request.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.ts

Extend

```text
Offered numbers for several units.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.test\.ts

Extend

```text
Label and numbers.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.ts

Extend

```text
Usage data per created report.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkReportCreation\.test\.ts

Extend

```text
Usage data per created report.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx

Extend

```text
Hands sections and offered numbers on.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.test\.tsx

Extend

```text
Label.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.upperUnits\.test\.tsx

Extend

```text
Label.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.editWizard\.test\.tsx

Extend

```text
Label.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.createWizard\.test\.tsx

Extend

```text
Label.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx

Create

```text
Renamed from MetricsAndNameStep.tsx.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx

Create

```text
Renamed from MetricsAndNameStep.test.tsx.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricsAndNameStep\.tsx

Extend

```text
Removed by the rename.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricsAndNameStep\.test\.tsx

Extend

```text
Removed by the rename.
```

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Extend

```text
Copy constant and offered numbers.
```

Lighthouse\.Frontend\/src\/models\/UsageData\/UsageData\.ts

Extend

```text
UsageDataReportSection.
```

Lighthouse\.Frontend\/src\/services\/Api\/UsageDataEvent\.ts

Extend

```text
reportSections.
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

```text
Metric to word.
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.test\.ts

Extend

```text
Metric to word.
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataBuffer\.ts

Extend

```text
Carries the list.
```

docs\/reports\/thenandnow\.md

Extend

```text
Step name, numbers, warning.
```

docs\/settings\/usagedata\.md

Extend

```text
The list on A report was created.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsAreKeptTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportSections.test.tsx
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsAreKeptTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-sections\-answers\.json

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BaselineReportCreation\/ThenAndNowReportsAtThePortTest\.cs

None.

None.

#### Public oracle

```text
Backend: documents of the test's own sent to the in-process schema (reportTemplates and reportCreationOptions with numbers; createReport, createReports and editReport with and without sections; the report read back), and the report commands at the service port on rows reshaped as a later version would store them. Browser: the wizard's third step reached through reportTypes['then-and-now'].steps, and ThenAndNowSummary and ReportPanels drawn from report objects taken from the new sample.
```

```text
Created and bulk-created reports hold the starting numbers 85th/50th, total/per day, median/max, median/max and Arrivals without settings (until S2); a chosen set is answered and drawn alone; an edit by name and shown list keeps sections, unknown metric, section, number and notes choice; an old report answers and draws every number in catalogue order; each of the four refusals gives its reason and changes nothing; an outdated save is refused. The step says 'Choose at least one number' at the group and cannot be completed; the header groups by shown numbers and says 'Not shown, but got worse: WIP (Average)' only when it is so.
```

```text
Write the asked shown list as it came, fill a missing layout with all numbers on creation, judge the header by all lines, or let the step finish without a number
```

##### Promises

P1

P2

P3

P4

P5

P6

#### Prefactoring

```text
Five commits: rename the step, lines as a panel input, ReportWindow and CapturedValue in files of their own, UsageDataEventDto in its own file, ReportRefusalReasons in its own file. They make it possible to hand each panel its chosen lines and to add members without touching files that hold several types.
```

```text
What every panel, the header and the wizard draw, the wire format of reports and usage data, and the type names and namespaces
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.parity\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ThenAndNowTemplateTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~UsageDataEventShapesTests&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportsMembershipArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~KernelCatalogueArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

```text
Schema, answers: Report.sections: [ReportSection!]!; ReportSection { id: String! metricSettings: ReportMetricSettings }; ReportMetricSettings { numbers: [String!]! }; until S2 metricSettings is null for Arrivals. ReportTemplateMetric gains numbers: [String!]! and startingNumbers: [String!]! (until S2 both empty for Arrivals). ReportCreationTemplate gains metrics: [ReportTemplateMetric!]!, one entry per known metric, beside metricKeys, which stays split by the old owner kind. Ids and numbers are text, so a later version's word passes. The stored member kind is not in the schema: nothing uses it yet.
```

```text
Schema, inputs: NewReport.sections and ReportEdit.sections: [ReportSectionInput!], nullable, null meaning not named. ReportSectionInput { id: String! metricSettings: ReportMetricSettingsInput }; ReportMetricSettingsInput { numbers: [String!]! }. createReports uses NewReport and so carries the same choice once for every unit. A section without metricSettings keeps its stored numbers, or the starting ones on creation.
```

```text
Cost: the limit per request is 1000 (HotChocolate's default; the module sets none). The new members are filled by their parent, not by resolvers with a service, so they get no @cost(10): objects count 1 each, text 0. unit (10) + report (10) or a change (10) stay the large terms. Not measured: how lists are counted; the backend oracle sends the same fields the app selects, so a document over the limit fails there.
```

```text
Rules at the edges, owned by ReportSections. A shown section that offers numbers and names none: no-number-shown. A hidden section may name none; it is stored so and reads as all. Until S2 Arrivals named with numbers is refused too. A number the metric does not offer: unknown-number. A section id this version does not know, asked by a caller: unknown-section. The same id twice: duplicate-section. The same number twice in one section counts once. Shown rules (no-metric-shown, unknown-metric, duplicate-metric, metric-not-captured) are checked first and unchanged.
```

```text
Refusals end to end: four constants in ReportRefusalCodes; NO_NUMBER_SHOWN, UNKNOWN_NUMBER, UNKNOWN_SECTION, DUPLICATE_SECTION in ReportRefusalReason (parsed by name; the existing schema test holds enum and codes together); four entries in reportRefusalFailure.ts as bad requests; copy in reportRefusalCopy.ts: 'Choose at least one number' / 'One of the chosen numbers isn't known to this version of Lighthouse.' / 'One of the sections isn't known to this version of Lighthouse.' / 'A section is listed twice.' The last three cannot happen from the screen; the wording was not in the sketches.
```

```text
Shown list on an edit: asked keys, then the stored keys this version does not know, in their stored order. Read already leaves those out of the answer, so the app never sends them; without this rule an edit drops them.
```

```text
Bulk: ReportBulkCommands passes the one choice to each Create. A refused choice refuses every unit with the same reason, as other refusals do today. ReportBulkCommandsTest set-ups move to the form with the choice.
```

```text
Browser draft: sections is null until the user changes something and is then not sent; once changed, all sections are sent, hidden ones included. A new report shows startingNumbers, an edited one its answered numbers. isComplete needs a number for every shown metric that offers some. SectionRow owns tick, name and place; MetricNumbersChoice owns the number boxes, so another setting does not touch the row. The 'Choose at least one number' text is tied to its group for screen readers.
```

```text
A shown key without a section (a later version's metric) is drawn last by UnsupportedMetricPanel. Number words in the warning are the panels' own labels with a capital: 95th, 85th, Average, Total, Per day. The warning is a row under the three columns, also when nothing can be compared; its icon is drawn and skipped by screen readers.
```

```text
Usage data end to end: enum UsageDataReportSection { Wip = 0, CycleTime = 1, WorkItemAge = 2, Throughput = 3, Arrivals = 4 }; optional list reportSections on UsageDataEventDto and UsageDataEventReported; sent as report_sections, left out when absent. Accepted on ReportCreated only. Refused: a word off the list, a word twice, an empty list, the list on another event. ReportCreated without it still counts (an older browser tab). The server sends the words in the list's own order, so the user's order never leaves. Browser: a Record<ReportMetricKey, UsageDataReportSection> in usageDataReporter, so a new metric does not compile until it is decided; ReportWizard and createdReportEventsOf use the shown keys of the request, in bulk once per created report.
```

```text
openapi/v1.json grows by reportSections and the enum UsageDataReportSection, because the usage-data event is a REST request. The recorded 'openapi/v1.json does not change' is about reports and holds for them. No report address, request or answer changes. Reported to the maintainer.
```

```text
UsageDataPayloadPurityTest today refuses any list. It is widened by one case: a list whose element is a word from a closed enum. A list of text still fails, and that is shown by a deliberate break. Before S1 closes, the host checks that PostHog counts the words of a list one by one.
```

```text
Tests moving down with S1: in ReportUsageEventsTests the rows on the created event (travels with its type and nothing else; refused parts) go to UsageDataPublishedMessageTests and UsageDataEventShapesTests; in BulkReportsUsageEventTests the refusal rows of ReportBulkCreationStarted go to UsageDataEventShapesTests. One row of each class stays as the wire proof. ReportsWireContractTest, ReportNotesWireContractTest and BulkReportOwnerDeletedMidRunOnPostgresTests stay and get no row.
```

```text
Rename: MetricsAndNameStep and its test become SectionsStep in the first prefactoring commit, with label and copy unchanged. The label 'Sections' and 'Choose at least one section' come with the behaviour. The oracle reaches the step through reportTypes, so it depends on neither name and compiles before S1. New answer fields are read from the sample as JSON, so no empty shapes are needed. The designer adds one helper to ThenAndNowReportsAtThePortTest that reshapes the stored shown list beside the existing payload helper; the crafter does not edit that file.
```

```text
Prefactoring commits, in order, each without a change in behaviour, before the oracle is written: (1) MetricsAndNameStep to SectionsStep with its test; (2) panels take their lines as an input and ThenAndNowSummary takes the report; (3) ReportWindow and CapturedValue out of ThenAndNowPayload.cs, same namespace; (4) UsageDataEventDto out of UsageDataEventBatchDto.cs, same namespace; (5) ReportRefusalReasons out of ReportRefusalReason.cs. The planned split of ReportReadModels.cs is not needed: S1 changes no record in it. IReportCommands.cs and IReportTemplate.cs keep the record beside the port.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

Stored Then \& Now payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ThenAndNowPayload\.cs

Producer

UnchangedCompatible

```text
Members are only added; every released version edits the JSON tree and keeps them.
```

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
New nullable inputs and new answer members; nothing removed.
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Consumer

Migrated

```text
Selects sections; an open tab of the older version keeps working.
```

REST reports

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsControllerBase\.cs

Producer

UnchangedCompatible

```text
Uses the unchanged forms of Create and Edit.
```

Usage\-data event

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UsageDataEventBatchDto\.cs

Consumer

Migrated

```text
One optional list; an event without it still counts.
```

##### Not applicable

None.

##### Boundaries

```text
Unit.report, reportTemplates, reportCreationOptions, createReport, createReports, editReport; IReportCommands, IReportBulkCommands and IReportQueries at the service port; the wizard's Sections step, the open report and its print page; the usage-data event address
```

###### Driven ports

```text
The stored report row, through the unchanged writer and reader
```

```text
IReportMetric
```

```text
PostHog, through the unchanged publisher
```

```text
GraphQL adapter to Application to Domain; Models/Reports names no Modules type; the wizard and the panels depend on models/Report, not on each other's files
```

###### Failures

####### B1

```text
A shown section that offers numbers names none
```

Refusal

```text
NO_NUMBER_SHOWN; nothing stored; the wizard blocks it before sending
```

####### B2

```text
An asked number or section this version does not know, or a section named twice
```

Refusal

```text
UNKNOWN_NUMBER, UNKNOWN_SECTION or DUPLICATE_SECTION; nothing stored
```

####### B3

```text
A save made on an outdated token
```

Refusal

```text
CHANGED_MEANWHILE; the other person's sections stay
```

####### B4

```text
The report cannot be loaded, or is loading
```

Retry

```text
The open report and the wizard keep today's loading and could-not-load looks; the step asks for nothing itself
```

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
Every new Reports type sits in its declared layer, and Domain reaches only the kernel and the base library
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportsModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

###### T2

```text
Nothing a browser sends as usage data can carry text, lists included
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/UsageDataPayloadPurityTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~UsageDataPayloadPurityTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T3

```text
The app understands the server's real answer with sections
```

report\-sections\-answers\.json

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

```text
O1
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionsOverGraphQlTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S2

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/MoveButtons\/MoveButtons\.tsx

Create

```text
The pair of buttons and the focus rule.
```

Lighthouse\.Frontend\/src\/components\/Common\/MoveButtons\/MoveButtons\.test\.tsx

Create

```text
Focus and edges.
```

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.tsx

Extend

```text
Uses MoveButtons.
```

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.test\.tsx

Extend

```text
Keeps the wiring.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionRow\.tsx

Extend

```text
Places the buttons.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx

Extend

```text
Move and status message.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx

Extend

```text
One move.
```

docs\/reports\/thenandnow\.md

Extend

```text
Order of sections.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.ts

Extend

```text
moveSection and listedMetricsOf.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.test\.ts

Extend

```text
Moves, edges, hidden sections.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ArrivalsReportMetric\.cs

Extend

```text
Offers total and perDay.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/OfferedSection\.cs

Extend

```text
Drop HasAChoice and WithoutAChoice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSection\.cs

Extend

```text
Drop HasAChoice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportSections\.cs

Extend

```text
Drop the two choiceless branches.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportSectionDetails\.cs

Extend

```text
Always fills metricSettings.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Extend

```text
Fallback offer with empty lists.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.ts

Extend

```text
choices beside changeLines.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/shownSections\.ts

Extend

```text
Split by choices; chosen.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/shownSections\.test\.ts

Extend

```text
Arrivals rows.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ReportPanels\.tsx

Extend

```text
Hands chosen to the panel.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.tsx

Extend

```text
Choices, rows and notes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.test\.tsx

Extend

```text
Passes chosen.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.sides\.test\.tsx

Extend

```text
Passes chosen.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.parity\.test\.tsx

Extend

```text
Passes chosen.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Extend

```text
Not-shown-metric row.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowDraft\.test\.ts

Extend

```text
Arrivals rows.
```

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Extend

```text
Arrivals numbers.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/ReportSectionsTest\.cs

Extend

```text
Arrivals offers numbers.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportSectionOrder.test.tsx
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportArrivalsNumbers.test.tsx
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportSections.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionOrderTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsAreKeptTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportSectionsTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportSectionOrderTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

None.

None.

#### Public oracle

```text
Browser: the Sections step reached through reportTypes['then-and-now'].steps, with a draft of five sections; the buttons 'Move WIP up' and 'Move WIP down' are used with mouse and keyboard, also with one section hidden, and the request the draft gives is read. ThenAndNowSummary and ReportPanels are drawn from a report whose sections come in another order. Service port: a report is moved, one section hidden, then shown again. For Arrivals: the step offers its boxes and ReportPanels and ThenAndNowSummary are drawn with Total only, Per day only and both, from a sample answer. At the schema: templates, create and edit with Arrivals numbers, and an old report read back.
```

```text
The moved section swaps with its neighbour, hidden ones included; the first has no way up and the last none down; focus stays on the pressed button, or goes to the other one at an end; a polite status says 'WIP is now 1 of 5'; the request names every section in the new order. Panels follow the sections' order; the header's groups use it inside each group. At the port the section shown again is back in its place. A report nobody moved keeps catalogue order. The step lists its rows in the draft's order. Each row has its numbers close beside its name, the buttons at the right and a line between rows (seen, not asserted in jsdom). Arrivals offers Total and Per day, both ticked on a new report and on a report from before; Total alone shows 'Total started N' and the gap sentence with its change mark; Per day alone shows both per-day lines and the gap; the header never says Arrivals is not shown; an Arrivals with no number says 'Choose at least one number'; a rename sends no sections.
```

```text
Skip hidden sections when moving, lose focus when the button turns disabled, announce the old place, list the rows in catalogue order, hide the gap or name Arrivals in the warning, keep Throughput per day when Per day is off, or leave three blank rows above the gap
```

##### Promises

P7

P2

P1

P3

#### Prefactoring

```text
Take the two move buttons and their focus rule out of ParentSourceRow into MoveButtons, so the section row can use them
```

```text
Names, disabled state, order and focus of the parent-source list
```

Lighthouse\.Frontend\/src\/components\/Common\/ConnectionDefault\/ParentSourcesList\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/ConnectionDefault/ParentSourcesList.test.tsx
```

#### Records

##### Decisions

```text
Shared control: components/Common/MoveButtons/MoveButtons.tsx holds the two buttons, their names 'Move X up' and 'Move X down', and the focus rule. Inputs: name, position, canMoveUp, canMoveDown, onMoveUp, onMoveDown. ParentSourceRow keeps its number, name and Remove and uses it. Nothing about sections or parent sources is in it.
```

```text
Screen reader: SectionsStep holds one visually hidden element with role status (polite), empty until the first move, then '<name> is now <place> of <count>'. The count is all sections, hidden ones included, because all are listed in the step. The shared buttons do not announce: the parent-source list says nothing today and does not change.
```

```text
Move: moveSection(draft, id, direction) in wizard/thenAndNow/sectionsDraft.ts swaps with the neighbouring listed section, hidden ones included, returns the draft unchanged at an end, and from then on the draft sends all sections. The same file gains listedMetricsOf(draft, templates): the ids of sectionsOf(draft) (changed, else read, else template) that have a panel. SectionsStep lists its rows and counts places from it, not from offeredMetricsOf.
```

```text
Arrivals offers numbers: ArrivalsReportMetric.Offered = new(MetricKey, [Total, PerDay], [Total, PerDay]). HasAChoice (OfferedSection, ReportSection) and OfferedSection.WithoutAChoice are removed with their three branches: no shipped section lacks numbers, and Epic 6299 has its own MetricsReportSections, so keeping them serves no one. ReportTemplatesDetails falls back to an offer with empty lists for a listed metric nothing offers (a mocked test does that). ReportSectionDetails always fills metricSettings; the schema keeps it nullable, so no schema change and the browser keeps reading null as all numbers. Captured values and the usage-data event are unchanged.
```

```text
A stored Arrivals entry without settings reads as total and perDay, and stays without settings until its numbers are changed: no migration. A new report writes numbers [total, perDay]. A shown Arrivals asked with no number is refused as no-number-shown; an unknown word as unknown-number. A version without the choice reads the stored numbers as all and keeps them.
```

```text
Panel registry: ReportPanelDefinition gains a required list choices {key, label}, what the creator chooses among; changeLines stays what is judged. The four other metrics give their changeLines as choices. Arrivals gives total 'total' and perDay 'per day' (exported by ArrivalsPanel beside ARRIVALS_CHANGE_LINES, which stays gapPerDay). numberNameOf reads choices, so the step shows 'Total' and 'Per day'.
```

```text
shownSectionsOf is the one owner of the split: a judged line is hidden only when it is one of the choices and not chosen, so gapPerDay is always shown and never hidden. PanelSection gains chosen (the chosen keys of choices; all when metricSettings is null). summaryLines, changeSummary and the warning keep reading shown and hidden unchanged. ReportPanels hands chosen to the panel as a required prop; only ArrivalsPanel reads it.
```

```text
ArrivalsPanel: total draws 'Total started N'; perDay draws the Arrivals per day and Throughput per day rows together; the gap sentence and its change mark are always drawn. The blank rows in the change column are counted from what is drawn (1 for total, 2 for per day), replacing ROWS_ABOVE_THE_GAP = 3. Absence notes look only at drawn values: total when chosen, perDay and throughputPerDay when chosen, gapPerDay always. Header closed count and the Throughput panel are unchanged.
```

```text
SectionRow layout: a grid with areas name, numbers, buttons in that DOM order, so Tab goes box, numbers, up, down. From sm: one line, a fixed name column of 180px (longer words wrap inside it), column gap 8px, buttons at the right. On xs: name and buttons on the first line, numbers below across both. A 1px divider line between rows, none after the last; no boxes or chips. SectionRow keeps tick, name, place; its slots are children and the move buttons, nothing built for Epic 6299.
```

```text
Tests of S1 the acceptance designer corrects, then renews S1's approval. ReportSectionsOverGraphQlTest.cs: the starting and all-numbers strings and every expected reading end 'arrivals[total perDay]'; the case 'A number chosen for Arrivals is refused' becomes an unknown number for Arrivals and a shown Arrivals with none (NO_NUMBER_SHOWN). ReportSectionsAreKeptTest.cs: StartingSections gives Arrivals both numbers. unit/ReportSections.test.tsx: 'arrivals: no numbers' rows and the comment that Arrivals reads as a whole. samples/report-sections-answers.json: offered and section numbers of Arrivals. ThenAndNowReportsAtThePortTest.cs: no change.
```

```text
S2's own tests, the acceptance designer's: unit/ReportSectionOrder.test.tsx ('arrivals: no numbers' rows follow the sample); ReportSectionOrderTest.cs lists ids only and stays. New unit/ReportArrivalsNumbers.test.tsx is the oracle for the numbers of Arrivals in the browser; the backend rows are the corrected S1 rows. ReportArrivalsNumbers is a support because the slice has one oracle slot. Nothing is renamed.
```

```text
The crafter's tests: tests/ReportsTestKit.tsx (NUMBERS_OF arrivals, everySection); ReportSectionsTest.cs (Arrivals offers numbers; drop A_shown_section_that_offers_no_numbers_may_name_none; line with HasAChoice); shownSections.test.ts; sectionsDraft.test.ts (moves, edges, hidden); thenAndNowDraft.test.ts ('arrivals: as a whole' rows); reportTypes.test.ts (its not-shown-metric row now needs an Arrivals section with a number); SectionsStep.test.tsx (names 'Total' and 'Per day' now occur twice); ArrivalsPanel.test.tsx, ArrivalsPanel.sides.test.tsx and reportPanelRegistry.parity.test.tsx (pass chosen). Run, expected unchanged: ReportReadOverGraphQlTest, ReportChangesOverGraphQlTest, ReportsWireContractTest, ArrivalsReportMetricTest, ReportsApiAcrossUnits.test.ts, the other samples.
```

```text
Tests moving down: edge and swap cases are rows in sectionsDraft.test.ts; which Arrivals lines are shown or hidden are rows in shownSections.test.ts; component tests keep one wiring each. The focus cases move from ParentSourcesList.test.tsx to MoveButtons.test.tsx in the prefactoring; one stays as wiring.
```

```text
docs/reports/thenandnow.md (crafter): line 33 adds moving sections; the numbers table gains an Arrivals row (Total, Per day; both selected); the sentence 'Arrivals has no choice' goes; line 63 keeps 'numbers' and adds order; the Arrivals panel row says which lines Total and Per day show and that the gap always stays.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

Offered numbers and section settings of Arrivals

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/Metrics\/ArrivalsReportMetric\.cs\:23

Producer

Migrated

```text
Offers total and perDay; sections answer them.
```

Offered numbers and section settings of Arrivals

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/reportPanelRegistry\.ts\:71

Consumer

Migrated

```text
Words both numbers and keeps the gap judged.
```

Offered numbers and section settings of Arrivals

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.ts\:1

Consumer

UnchangedCompatible

```text
Offers whatever the server offers that has a word.
```

Offered numbers and section settings of Arrivals

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-sections\-answers\.json\:1

Consumer

Migrated

```text
Sample follows the server answer.
```

##### Not applicable

architectural_tests

```text
No new boundary: a presentational component in components/Common, which reports may already use.
```

contract_tests

```text
No new shape: the schema is unchanged and the corrected GraphQL rows and sample of S1 cover the Arrivals values.
```

##### Boundaries

```text
The wizard's Sections step; IReportCommands and IReportQueries for the one port row
```

###### Driven ports

None.

```text
SectionRow and ParentSourcesList both depend on components/Common/MoveButtons, which knows neither
```

###### Failures

####### B5

```text
A move beyond the first or last place
```

Refusal

```text
The button is disabled; the draft does not change
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
A judged line is hidden only if the creator can choose it and did not: gapPerDay is shown for every choice of Arrivals numbers, and the warning never names Arrivals.
```

Invariant

Application

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/shownSections\.ts

###### Treatment

Finite

###### Cases

```text
total only: gapPerDay shown, hidden empty
```

```text
perDay only: gapPerDay shown, hidden empty
```

```text
gap got worse: group Got worse names Arrivals, no warning
```

```text
Cycle Time and Throughput choices split as before
```

```text
A closed set of choices: two numbers, four combinations.
```

###### Evidence

None.

###### L5

```text
The change mark of Arrivals stays level with the gap sentence, and a missing-value note speaks only of drawn values.
```

Invariant

Application

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/panels\/ArrivalsPanel\.tsx

###### Treatment

Finite

###### Cases

```text
total only: 1 row above the gap
```

```text
perDay only: 2 rows above the gap
```

```text
both: 3 rows above the gap
```

```text
total absent but not chosen: no note
```

```text
A closed set of choices: two numbers, four combinations.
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

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportNotesChoice\.cs

Create

```text
The choice and its stored words.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayout\.cs

Extend

```text
NotesInPdf.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayoutChoice\.cs

Extend

```text
NotesInPdf, optional.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs

Extend

```text
Writes and reads the choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportNotesInPdf\.cs

Create

```text
Schema enum.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Extend

```text
notesInPdf.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Extend

```text
notesInPdf.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Extend

```text
notesInPdf.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Extend

```text
Input to choice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers the enum.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Two rows.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
Layer list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/ReportNotesChoiceTest\.cs

Create

```text
Stored words and unknown shapes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateEditTest\.cs

Extend

```text
Not named keeps the stored value.
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Regenerated.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Extend

```text
notesInPdf.
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.ts

Extend

```text
Passes it on.
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
notesInPdf on report, new report and edit.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportOwner\.ts

Extend

```text
reportNotesQueryKeyOf.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportOwner\.test\.ts

Extend

```text
The key.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportNotes\.ts

Extend

```text
Key moved out.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/useReportNotes\.test\.ts

Extend

```text
Key moved out.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportNotes\.tsx

Extend

```text
Import of the key.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportNoteByline\.ts

Extend

```text
With or without the name.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportNotes\.byline\.test\.ts

Extend

```text
Without the name.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.ts

Extend

```text
getUnit, then getNotes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.test\.ts

Extend

```text
Three reads.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Extend

```text
Builds the port.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx

Extend

```text
The port.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.ts

Extend

```text
notes input.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.test\.ts

Extend

```text
Table.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.ts

Extend

```text
The deciding error.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.test\.ts

Extend

```text
The deciding error.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx

Extend

```text
Reads notes; Retry.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintDocument\.tsx

Extend

```text
Places the notes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintNotes\.tsx

Create

```text
The printed notes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintBundle\.tsx

Extend

```text
Only if the port type needs it; no new rule.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx

Extend

```text
getUnit.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

Extend

```text
Its comment.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/NotesInPdfChoice\.tsx

Create

```text
The two boxes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx

Extend

```text
Places the boxes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx

Extend

```text
Wiring.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowDraft\.ts

Extend

```text
The notes choice.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowDraft\.test\.ts

Extend

```text
The notes choice.
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.ts

Extend

```text
Hands the choice on, if the step needs it.
```

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Extend

```text
getUnit and getNotes.
```

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Extend

```text
getUnit and getNotes.
```

docs\/reports\/reports\.md

Extend

```text
Notes in the PDF.
```

docs\/reports\/thenandnow\.md

Extend

```text
The two boxes.
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/ReportPrintedNotes.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportNotesInPdfOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportNotesInPdfAreKeptTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfAreKeptTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/report\-notes\-in\-pdf\-answers\.json

None.

None.

#### Public oracle

```text
Browser: ReportPrintContent and ReportPrintBundle are opened with a read port of its own (getReport, getUnit, getNotes) and a query cache that already holds older notes; the notes answer in time, late, with an error, or not at all; Retry is pressed; several reports, each with its own choice. The two boxes are used on the Sections step reached through reportTypes. Backend: createReport, createReports and editReport with and without notesInPdf, and the report read back; at the service port a row with a value of a later version is edited by name.
```

```text
With names: after the last panel a heading and the notes, newest first, line breaks kept, each with '2026-12-20 · Ann Example · edited 2026-12-21'; without names the same line without the name. Off or no notes: nothing about notes, and when off no notes are asked for. Older notes in the cache are never drawn. Late or failed notes give 'This report couldn't be loaded, so no PDF was made.', name the report in a PDF of several, and Retry asks for the notes again. Backend: none for old and new reports, the choice given to every unit in bulk, an unknown stored value reads as none and is kept by a rename.
```

```text
Print with the notes that were in the cache, print without notes after a failed read, or take a failure of the notes for a failed part of the page
```

##### Promises

P8

P9

P2

#### Prefactoring

```text
Two commits: the print port reads the unit's name with getUnit(level, number) instead of getTeam and getPortfolio; reportNotesQueryKeyOf moves to unit/reportOwner.ts
```

```text
What the print pages show, including the failure for a missing unit, and the notes on screen
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print src/modules/reports/unit/reportOwner.test.ts src/modules/reports/unit/ReportNotes.reader.test.tsx src/modules/reports/all/ReportsPage.combinedPdf.test.tsx
```

#### Records

##### Decisions

```text
Backend: enum ReportNotesChoice { None, WithNames, WithoutNames } in Modules/Reports/Domain owns the stored words none, with-names and without-names; anything else reads as None. ReportLayout gains NotesInPdf, ReportLayoutChoice an optional one (null = not named). Creating writes the member only when it was named; an edit that does not name it leaves the stored value, known or not.
```

```text
Schema: enum ReportNotesInPdf { NONE WITH_NAMES WITHOUT_NAMES }, Report.notesInPdf: ReportNotesInPdf!, and notesInPdf: ReportNotesInPdf, nullable, on NewReport and ReportEdit. A closed list is safe because an unknown stored value reads as none. Cost: one text field, 0, from the row already read for the sections. No new refusal: the schema refuses a wrong word.
```

```text
Wizard: 'Include notes in the PDF' and, only while it is on, 'With author names', under the sections. Turning notes on turns names on. The draft holds null until the user changes it, and is then sent, for one report, several units and an edit.
```

```text
Print port: Pick<IReportsApi, 'getReport' | 'getNotes'> and Pick<IUnitService, 'getUnit'>; usePrintPagePorts builds it from reportsApi and unitService. getUnit answers null for a missing unit; the page turns that into a failed read, as today.
```

```text
Notes read on the page: enabled only when the fresh report's choice is not none; key reportNotesQueryKeyOf, moved from useReportNotes.ts to unit/reportOwner.ts beside the other keys; staleTime 0, so the older answer of the screen is asked again. The on-screen hook stays forbidden in print code; the enforcement test's comment is updated.
```

```text
Ready function: PrintPageInputs gains notes: { wanted, fetchedAt, error, fetching }. Order: the report; then the notes; then unit name, words, fonts and mark. Not wanted: ignored. A 403, 404 or 422 is failedFinal. Another error is failedRetryable, unless the notes are being read again in time, which is preparing. No fresh answer when time runs out is failedRetryable, although the report is in hand. A failed read wins over notes in the cache.
```

```text
failureLookOf gets the error that decided: the report's, else the notes'. Retry for failedRetryable asks for whatever is missing or failed: the notes, and the report when it has no fresh answer.
```

```text
Several reports: ReportPrintBundle needs no rule of its own. Each ReportPrintContent reads its own report, choice and notes; because the notes' failure is failedRetryable, the bundle names the report. The bundle's own time limit applies unchanged.
```

```text
Drawing: ReportPrintNotes in unit/print draws the notes after the last panel inside the report's own table body, so they stay with their report and under its running line. Newest first as the server answers; line breaks kept; a note is not split across pages; heading 'Notes'. bylineOf(note, withName = true) leaves the name out; the page then holds no name at all.
```

```text
Tests moving down: the combinations are a table in printPageState.test.ts and printFailureLook.test.ts; the wizard's choice in thenAndNowDraft.test.ts; the byline in ReportNotes.byline.test.ts. ReportPdfExportUsageEventTests was looked at: S3 changes nothing it checks, so it stays. printReadPort.test.ts and reportPrintRoutes.test.tsx are edited by the crafter and are no oracle.
```

```text
The report is drawn only once everything it says is in: the printable report needs the fresh notes when they are wanted. Fonts and the mark are asked for after that, so the faces the notes use are loaded too and notes from the cache never appear on the page, not even hidden. Names are put in the server's order of notes, the same as on screen.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
One answer field, one enum, two nullable inputs.
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Consumer

Migrated

```text
Selects notesInPdf.
```

PrintReadPort

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Producer

Migrated

```text
Builds three reads and no write.
```

PrintReadPort

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx

Consumer

Migrated

```text
Reads the notes when wanted.
```

##### Not applicable

None.

##### Boundaries

```text
The print page of one report and of several; the wizard's Sections step; createReport, createReports, editReport and Unit.report
```

###### Driven ports

```text
PrintReadPort: getReport, getNotes, getUnit; reads only
```

```text
Print code depends on panels, summary, reportOwner and reportNoteByline; never on the wizard's components, the on-screen notes, navigation or a write
```

###### Failures

####### B6

```text
Notes are wanted and their read fails or is late
```

Retry

```text
failedRetryable: no PDF, the existing message, Retry reads the notes again; a PDF of several names the report
```

####### B7

```text
Notes are wanted and the answer is 403, 404 or 422
```

Refusal

```text
failedFinal: no PDF and no Retry
```

####### B8

```text
Notes are wanted and still loading
```

Indeterminate

```text
The existing 'Preparing the PDF' look; nothing is printed
```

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

Excluded

```text
A PDF without its notes, or with notes from before the export, when notes are to be printed
```

printPageStateOf

Admitted

```text
Notes to be printed and the report has none: the page is ready and says nothing about notes
```

ReportPrintNotes

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T4

```text
Print code reaches no navigation, no writing and not the on-screen notes
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/reportPrint.enforcement.test.ts
```

###### T5

```text
The print port holds only reads
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printReadPort\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/printReadPort.test.ts
```

##### Contract tests

###### T6

```text
The app understands the server's real answer with a notes choice
```

report\-notes\-in\-pdf\-answers\.json

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintedNotes\.test\.tsx

```text
O3
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/ReportNotesInPdfOverGraphQlTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ReportNotesInPdfOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## ADRs

None.
