# Architecture brief: epic\-6299\-a\-charts\-in\-a\-report

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The report type is the only place that knows a type. The wizard, step Sections, list, page and export ask the type's definition (browser) or IReportTemplate (server); none of them names a type.
```

#### D2

```text
No formal model. No model for the order and hiding of sections, the stored form, the days covered or the ready rule: each is a pure function over one draft or one row, with no shared state, protocol or crash window. Two savers of one report are held apart by the existing ConcurrencyToken, which this feature does not change. The laws run as fast-check properties in the browser and as finite cases on the server, which has no property library.
```

#### D3

```text
REST and openapi/v1.json stay as they are: everything new travels in GraphQL only. The records sent over REST (ReportReadModels.cs) get no member.
```

#### D4

```text
A template, a chosen start for a report of any type, is built later. Nothing here stands in its way: a draft is made by newDraft of the type, and a later template is another producer of the same draft.
```

### Constraints

#### K1

```text
No new type, member, route, field or test is named after Team or Portfolio; say unit and level.
```

#### K2

```text
Words a user can rename come from the terminology; chart and metric names use them.
```

#### K3

```text
No migration, no new permission, no new REST route. Constructors keep at most 7 parameters.
```

#### K4

```text
New backend scenarios run in process at the service port or through the schema; no web host, no container, no new E2E.
```

#### K5

```text
A slice does not edit an oracle or support of an earlier slice. Existing tests named as targets are the crafter's to change.
```

#### K6

```text
All decisions M1 to M21 and E1 to E16 of docs/feature/epic-6299-metrics-report/feature-delta.md hold, with V1 to V5 of its last section winning (maintainer, 2026-12-26 to 2026-12-29)
```

#### K7

```text
Templates to start from are a matter of any report type, not of the metrics report. They come in the second half; nothing built here may stand in their way (maintainer, 2026-12-29)
```

#### K8

```text
A report stores what to show, never a number; the browser asks the flow metrics for the numbers as the Metrics tab does (ADR-305, maintainer, 2026-12-26)
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Browser and server ship together in one deployable; the committed schema file and its test hold the wire between them
```

### Boundaries

```text
The report wizard, report page and PDF export in the browser; the GraphQL schema over IReportCommands and IReportQueries on the server
```

#### Driven ports

```text
IReportReader and IReportWriter (one row per report)
```

```text
The metric reads of flow-metrics (GraphQL)
```

```text
PrintEffectPort (the browser's print dialog)
```

```text
reports imports the public entry of flow-metrics, never the reverse; on the server adapters point at Application, Application at Domain
```

#### Failures

None.

### Observations

```text
What a user reads and can operate in the wizard, on the report page and on the printed pages
```

rendered text\, roles and order

```text
How a draft is kept, which component draws a row, or when an answer was cached
```

### Equality

O1

```text
Two reports are equal when they show the same sections in the same order with the same settings for the same days
```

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

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

Create

```text
What a type says about its sections; no owner exists, today the step imports Then & Now's functions directly
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionsStepOf\.ts

Create

```text
Makes the step from a type's sections; new because the step was written for one type
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPicking\.ts

Create

```text
Groups and search as pure functions; nothing in the reports module picks from groups
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionOrder\.ts

Create

```text
One rule for moving a section, taken out of moveSection of sectionsDraft.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionPicker\.tsx

Create

```text
The dialog; the existing pickers choose one value and close
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx

Create

```text
The shared step, moved here from thenAndNow; reuses MoveButtons and visuallyHidden
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx

Create

```text
One row without a checkbox, moved here from thenAndNow
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowSections\.ts

Create

```text
Then & Now's sections in the shared shape
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/metricNumbers\.ts

Create

```text
The numbers of a metric, split out of sectionsDraft.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStepProps\.ts

Create

```text
Split out of reportTypes.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStep\.ts

Create

```text
Split out of reportTypes.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

Create

```text
Split out of reportTypes.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Extend

```text
Then & Now's step comes from sectionsStepOf; types split out
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Extend

```text
Imports
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Extend

```text
NO_SECTION_SHOWN stays for the refusal only
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.ts

Extend

```text
Loses listing, ticking and moving; keeps what is captured, shown and sent
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.test\.ts

Extend

```text
Ticking and moving become adding, removing and the shared order; takes over rules from the slow tests
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx

Extend

```text
Moved to sections/ and deleted here
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionRow\.tsx

Extend

```text
Moved to sections/ and deleted here
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx

Extend

```text
Asserts checkboxes; its rules go to functions, the wiring to the new oracle
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricNumbersChoice\.tsx

Extend

```text
Becomes the settings control of a section, always beside the name
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

Extend

```text
Asserts metric checkboxes
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Extend

```text
A move passed hidden rows; it now passes only shown ones
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

Extend

```text
Opens numbers by a metric checkbox
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.createWizard\.test\.tsx

Extend

```text
Slow test: its section rules move to functions, the wiring stays
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.test\.tsx

Extend

```text
Slow test: its section rules move to functions
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.editWizard\.test\.tsx

Extend

```text
Slow test: Not captured and hiding move to functions, one edit stays
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.test\.tsx

Extend

```text
Same step in the wizard for several units
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.upperUnits\.test\.tsx

Extend

```text
Same step in the wizard for several units
```

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx

Extend

```text
tick() of a metric becomes add and remove
```

Lighthouse\.EndToEndTests\/tests\/models\/reports\/ReportsListPage\.ts

Extend

```text
The page object of the wizard reads rows, not checkboxes
```

Lighthouse\.EndToEndTests\/tests\/models\/reports\/AllReportsPage\.ts

Extend

```text
Same for the wizard for several units
```

docs\/reports\/thenandnow\.md

Extend

```text
Creating step 3, Editing and the paragraph on several units describe adding and removing
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/sections/SectionsStepOfAnyType.test.tsx
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/sections/sectionPickingLaws.test.ts
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/thenAndNow/ThenAndNowSectionsWithoutCheckboxes.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPickingLaws\.test\.ts

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

Lighthouse\.Frontend\/src\/tests\/SectionsOfAMadeUpType\.tsx

None.

None.

#### Public oracle

```text
In the step Sections of a made-up type with sections in two categories, one that may repeat and one that may not be added, and of Then & Now: press Add sections, search, Add, Done, move, remove, then save
```

```text
The step lists only what is in the report, numbered by its order; the picker stays open until Done, groups as promised, says No section matches, and names why a section cannot be added. Then & Now starts with its five, sends the removed one still in sections but not in shownMetricKeys, brings its numbers back when it is added, and sends no sections when none was touched
```

```text
A step that still draws checkboxes, lists a hidden metric, appends an added metric at its old place, groups a single category, or forgets the numbers of a removed metric
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

```text
Behaviour-free commits before the change. reportTypes.ts: split-now, ReportTypeStepProps to wizard/reportTypeStepProps.ts, ReportTypeStep to wizard/reportTypeStep.ts, ReportTypeDefinition to wizard/reportTypeDefinition.ts; the record of types stays. thenAndNow/sectionsDraft.ts: split-now, OfferedNumber with offeredNumbersOf, withNumberTicked and lacksANumber to thenAndNow/metricNumbers.ts. thenAndNow/SectionsStep.tsx and SectionRow.tsx: moved to wizard/sections/ still drawing checkboxes, with the Then & Now parts handed in. Makes the shared step a change of one place.
```

```text
The wizard offers, orders, checks and sends what it does today; no test changes but its import path
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportSections.test.tsx
```

#### Records

##### Decisions

```text
ReportTypeDefinition gets NO member. Its steps stay the one list of steps, and sectionsStepOf(sections), in wizard/sections/sectionsStepOf.ts, answers the step Sections for a type from its ReportTypeSections<TDraft>. ReportWizard, BulkReportWizard and the test kit keep reading type.steps, so both wizards get the step at once and a made-up type is tested without being registered.
```

```text
ReportTypeSections<TDraft>: offered(draft, context): OfferedSection[]; inReport(draft, context): SectionInReport[]; add(draft, context, key); remove(draft, context, id); move(draft, context, id, 'up' | 'down'); mayRepeat: boolean; nameOf(draft, context) and withName(draft, name); isComplete?(draft, context) for what the type asks beyond a name and one section; Settings? (component, props sectionId, draft, onChange, context, disabled); BelowSections? (component). context is { templates, getTerm }.
```

```text
OfferedSection is { key, name, category?, notAddableBecause? }. SectionInReport is { id, key, name }: id tells two sections of one chart apart, and is the metric key in Then & Now.
```

```text
sectionPicking.ts holds the pure rules: groupsOf(offered, search) answers { heading?, count, sections }[]; a heading exists only when two different categories are offered, counting sections without one as Other, last; count is of all offered in it, not of the matches; a group without a match is left out. Search ignores case and outer blanks and looks at the name only.
```

```text
sectionOrder.ts holds moved(ids, id, direction), used by every type. Then & Now applies it to what is shown and leaves each hidden section where it is in the stored list.
```

```text
Then & Now's own stays in thenAndNow/: thenAndNowSections.ts (its ReportTypeSections), sectionsDraft.ts (SectionsDraft, shown and captured metrics, changedSectionsOf), metricNumbers.ts, MetricNumbersChoice as Settings, NotesInPdfChoice as BelowSections. remove only takes the key out of shownMetricKeys; add puts it back and moves its entry behind the last one, so sections are then sent. withMetricTicked and listedMetricsOf go.
```

```text
Then & Now offers no category and mayRepeat is false. A metric in the report reads 'in report' in the picker in place of Add. When editing, one that was not captured reads 'Not captured for this report'. One that is shown but not captured can be removed, and then not added again.
```

```text
Buttons are named 'Add <name>', 'Remove <name>' and as today for the moves. Removing puts the focus on the next row's remove button, else the previous one's, else 'Add sections'; adding a section that cannot be added again puts it on the next Add, else Done. The role=status line says '<name> is now n of m', '<name> added', '<name> removed'.
```

```text
An empty list shows 'No sections yet' in place of 'Choose at least one section'; the server's refusal copy stays for a refusal.
```

```text
The acceptance designer may add these targets as empty shapes so the RED compiles: reportTypeSections.ts (types only), sectionPicking.ts and sectionOrder.ts (functions answering an empty list or the list unchanged), sectionsStepOf.ts (a step that draws nothing). ReportSectionsTestKit.tsx is the crafter's; the oracles use their own kit.
```

##### Constraints

None.

##### Reuse

reportTypeSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

CreateNew

```text
What a type says about its sections; no owner exists, today the step imports Then & Now's functions directly
```

sectionsStepOf

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionsStepOf\.ts

CreateNew

```text
Makes the step from a type's sections; new because the step was written for one type
```

sectionPicking

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPicking\.ts

CreateNew

```text
Groups and search as pure functions; nothing in the reports module picks from groups
```

sectionOrder

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionOrder\.ts

CreateNew

```text
One rule for moving a section, taken out of moveSection of sectionsDraft.ts
```

SectionPicker

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionPicker\.tsx

CreateNew

```text
The dialog; the existing pickers choose one value and close
```

SectionsStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx

CreateNew

```text
The shared step, moved here from thenAndNow; reuses MoveButtons and visuallyHidden
```

SectionRow

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx

CreateNew

```text
One row without a checkbox, moved here from thenAndNow
```

thenAndNowSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowSections\.ts

CreateNew

```text
Then & Now's sections in the shared shape
```

metricNumbers

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/metricNumbers\.ts

CreateNew

```text
The numbers of a metric, split out of sectionsDraft.ts
```

reportTypeStepProps

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStepProps\.ts

CreateNew

```text
Split out of reportTypes.ts
```

reportTypeStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStep\.ts

CreateNew

```text
Split out of reportTypes.ts
```

reportTypeDefinition

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

CreateNew

```text
Split out of reportTypes.ts
```

reportTypes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts\:76

Extend

```text
Then & Now's step comes from sectionsStepOf; types split out
```

templates

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts\:14

Extend

```text
Imports
```

ReportRefusalCode

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts\:16

Extend

```text
NO_SECTION_SHOWN stays for the refusal only
```

SectionsDraft

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.ts\:11

Extend

```text
Loses listing, ticking and moving; keeps what is captured, shown and sent
```

templates

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.test\.ts\:21

Extend

```text
Ticking and moving become adding, removing and the shared order; takes over rules from the slow tests
```

SectionsStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx\:40

Extend

```text
Moved to sections/ and deleted here
```

SectionRow

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionRow\.tsx\:21

Extend

```text
Moved to sections/ and deleted here
```

NO\_SECTION

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx\:20

Extend

```text
Asserts checkboxes; its rules go to functions, the wiring to the new oracle
```

MetricNumbersChoice

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricNumbersChoice\.tsx\:22

Extend

```text
Becomes the settings control of a section, always beside the name
```

aReportShowing

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx\:41

Extend

```text
Asserts metric checkboxes
```

theReportInTheOrder

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx\:29

Extend

```text
A move passed hidden rows; it now passes only shown ones
```

aReportWithArrivalsShowing

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx\:31

Extend

```text
Opens numbers by a metric checkbox
```

THEN\_AND\_NOW\_CARD

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.createWizard\.test\.tsx\:78

Extend

```text
Slow test: its section rules move to functions, the wiring stays
```

EMPTY

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.test\.tsx\:67

Extend

```text
Slow test: its section rules move to functions
```

SINCE\_AUGUST

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.editWizard\.test\.tsx\:61

Extend

```text
Slow test: Not captured and hiding move to functions, one edit stays
```

THE\_TYPE\_STEP

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.test\.tsx\:68

Extend

```text
Same step in the wizard for several units
```

teamsAndUpperUnits

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.upperUnits\.test\.tsx\:32

Extend

```text
Same step in the wizard for several units
```

theSectionsTerminology

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx\:30

Extend

```text
tick() of a metric becomes add and remove
```

ReportsListPage

Lighthouse\.EndToEndTests\/tests\/models\/reports\/ReportsListPage\.ts\:18

Extend

```text
The page object of the wizard reads rows, not checkboxes
```

AllReportsPage

Lighthouse\.EndToEndTests\/tests\/models\/reports\/AllReportsPage\.ts\:21

Extend

```text
Same for the wizard for several units
```

Then

docs\/reports\/thenandnow\.md\:17

Extend

```text
Creating step 3, Editing and the paragraph on several units describe adding and removing
```

##### Impact

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

Changed

```text
What a type says about its sections; no owner exists, today the step imports Then & Now's functions directly
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionsStepOf\.ts

Changed

```text
Makes the step from a type's sections; new because the step was written for one type
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionPicking\.ts

Changed

```text
Groups and search as pure functions; nothing in the reports module picks from groups
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/sectionOrder\.ts

Changed

```text
One rule for moving a section, taken out of moveSection of sectionsDraft.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionPicker\.tsx

Changed

```text
The dialog; the existing pickers choose one value and close
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStep\.tsx

Changed

```text
The shared step, moved here from thenAndNow; reuses MoveButtons and visuallyHidden
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionRow\.tsx

Changed

```text
One row without a checkbox, moved here from thenAndNow
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/thenAndNowSections\.ts

Changed

```text
Then & Now's sections in the shared shape
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/metricNumbers\.ts

Changed

```text
The numbers of a metric, split out of sectionsDraft.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStepProps\.ts

Changed

```text
Split out of reportTypes.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeStep\.ts

Changed

```text
Split out of reportTypes.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

Changed

```text
Split out of reportTypes.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Changed

```text
Then & Now's step comes from sectionsStepOf; types split out
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Changed

```text
Imports
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Changed

```text
NO_SECTION_SHOWN stays for the refusal only
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.ts

Changed

```text
Loses listing, ticking and moving; keeps what is captured, shown and sent
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/sectionsDraft\.test\.ts

Changed

```text
Ticking and moving become adding, removing and the shared order; takes over rules from the slow tests
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.tsx

Changed

```text
Moved to sections/ and deleted here
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionRow\.tsx

Changed

```text
Moved to sections/ and deleted here
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/SectionsStep\.test\.tsx

Changed

```text
Asserts checkboxes; its rules go to functions, the wiring to the new oracle
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/MetricNumbersChoice\.tsx

Changed

```text
Becomes the settings control of a section, always beside the name
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSections\.test\.tsx

Changed

```text
Asserts metric checkboxes
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportSectionOrder\.test\.tsx

Changed

```text
A move passed hidden rows; it now passes only shown ones
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportArrivalsNumbers\.test\.tsx

Changed

```text
Opens numbers by a metric checkbox
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.createWizard\.test\.tsx

Changed

```text
Slow test: its section rules move to functions, the wiring stays
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.test\.tsx

Changed

```text
Slow test: its section rules move to functions
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.editWizard\.test\.tsx

Changed

```text
Slow test: Not captured and hiding move to functions, one edit stays
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.test\.tsx

Changed

```text
Same step in the wizard for several units
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.upperUnits\.test\.tsx

Changed

```text
Same step in the wizard for several units
```

test

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx

Changed

```text
tick() of a metric becomes add and remove
```

test

Lighthouse\.EndToEndTests\/tests\/models\/reports\/ReportsListPage\.ts

Changed

```text
The page object of the wizard reads rows, not checkboxes
```

test

Lighthouse\.EndToEndTests\/tests\/models\/reports\/AllReportsPage\.ts

Changed

```text
Same for the wizard for several units
```

documentation

docs\/reports\/thenandnow\.md

Changed

```text
Creating step 3, Editing and the paragraph on several units describe adding and removing
```

##### Agreement

None.

##### Not applicable

agreement

```text
Browser only: what the wizard sends for Then & Now, its fields and their meaning, does not change
```

##### Boundaries

```text
Step Sections in the report wizard of one and of several units
```

###### Driven ports

None.

```text
As shared: reports imports the public entry of flow-metrics, never the reverse
```

###### Failures

####### B1

```text
The search matches nothing
```

Refusal

```text
O1
```

##### Observations

```text
The sections a creation or an edit sends
```

shownMetricKeys and sections of the request

```text
Whether an unchanged order was touched and put back
```

##### Equality

None.

##### Constructors

sectionsStepOf

\<TDraft\>\(sections\: ReportTypeSections\<TDraft\>\) \=\> ReportTypeStep\<TDraft\>

groupsOf

\(offered\: readonly OfferedSection\[\]\, search\: string\) \=\> readonly SectionGroup\[\]

##### Laws

###### L1

```text
Every offered section that matches is in exactly one group, in the order offered, and every heading's count is that of its category without a search
```

Invariant

Domain

sectionPicking\.ts groupsOf

###### Treatment

Broad

###### Generator

```text
Offered sections with an optional category out of four, and a search taken from a name or made up
```

0 to 30 sections

fast\-check prints seed and path

###### Must include

```text
one category only
```

```text
no category
```

```text
some with and some without a category
```

```text
a search without a match
```

flat lists

```text
fast-check's own
```

```text
A plain filter over the offered list in the test
```

```text
Counting the matches, or dropping sections without a category
```

###### Evidence

None.

###### L2

```text
Any run of moves, removals and additions in Then & Now keeps every section with its numbers in the stored list; a move changes the place of one shown section by one shown place and of no hidden one
```

Invariant

Domain

thenAndNowSections\.ts

###### Treatment

Broad

###### Generator

```text
A start draft and a list of commands add, remove, up, down, number
```

0 to 20 commands over 5 metrics

fast\-check prints seed and path

###### Must include

```text
a hidden section between two shown ones
```

```text
remove then add
```

flat lists

```text
fast-check's own
```

```text
A list model in the test: shown order and a map of numbers
```

```text
Swapping with a hidden neighbour, or dropping the entry on remove
```

###### Evidence

None.

##### Refuted

```text
Removing a section can be the same operation for every type
```

```text
Then & Now holds frozen values that cannot be made again
```

```text
Remove Cycle Time from an old report and add it: a dropped entry would lose its numbers and its Then
```

##### Claims

###### C1

```text
A section that cannot be added offers no Add button
```

```text
A save the server refuses
```

SectionPicker\.tsx

```text
OfferedSection with notAddableBecause
```

ReportTypeSections\.offered

SectionPicker

```text
The reason stands where Add would
```

```text
A request written by hand; the server refuses it with METRIC_NOT_CAPTURED as today
```

##### States

Admitted

```text
A draft without a section, shown as No sections yet; the wizard does not go on
```

None.

Excluded

```text
A Then & Now draft with one metric twice
```

None.

##### Models

None.

##### Closure

```text
A section offered is added and read in the list
```

PublicReachability

Pass

DesignedNotBuilt

```text
offered -> SectionPicker -> add -> inReport -> SectionsStep, through type.steps of both wizards
```

###### Evidence

None.

```text
No draft state is unrepresented
```

Safety

Pass

DesignedNotBuilt

```text
The two laws of this slice, run as properties
```

###### Evidence

None.

##### Risks

###### Y1

Bypass

```text
A stored section this version has no panel for
```

```text
It is kept and sent back in its place
```

```text
It is not listed
```

```text
It is dropped by a move or an addition
```

```text
Its place relative to moved sections can shift
```

thenAndNowSections\.ts

##### Architectural tests

###### T1

```text
Nothing under wizard/sections/ names a report type or imports from a type's folder
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/SectionsStepOfAnyType\.test\.tsx

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/sections/SectionsStepOfAnyType.test.tsx
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

Create

```text
The closed list of charts and their levels; UsageDataReportSection and the metric catalog answer other questions
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs

Create

```text
Rules of the ordered list; ReportSections is keyed by metric and forbids one twice
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs

Create

```text
One section with its id and chart, or the raw bytes of one not known
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportRange\.cs

Create

```text
Days back and the days they cover; ReportWindowPolicy judges a frozen window
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsReport\.cs

Create

```text
What a request asks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs

Create

```text
One asked section
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportContent\.cs

Create

```text
What a read answers
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/StoredReportContent\.cs

Create

```text
EditedReport under a name that fits creation too
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/EditedReport\.cs

Extend

```text
Renamed, so deleted here
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayout\.cs

Extend

```text
Metrics as init property
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayoutChoice\.cs

Extend

```text
Metrics as init property
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportCreation\.cs

Extend

```text
BlockedTemplateKeys
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs

Create

```text
The new type behind IReportTemplate
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportPayload\.cs

Create

```text
The stored form
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs

Extend

```text
Freeze answers the shown ids; ChartKeysFor, IsForOneUnitOnly
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs

Extend

```text
The same members; no chart, for several units
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs

Extend

```text
The charts a type has on a level
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Extend

```text
The same, blocked types, options without types for one unit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs

Extend

```text
Shown ids from Freeze
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkCommands\.cs

Extend

```text
Refuses a type for one unit only
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportDetails\.cs

Create

```text
Output type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs

Create

```text
Output type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs

Create

```text
Input type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs

Create

```text
Input type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs

Create

```text
Output type
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Extend

```text
metrics, from the layout already read lazily
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Extend

```text
metrics, the seventh parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Extend

```text
metrics, the seventh parameter
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Extend

```text
Passes metrics on and refuses a mix
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

Extend

```text
Same mapping
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs

Extend

```text
charts
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Extend

```text
charts
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

Extend

```text
charts
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationType\.cs

Extend

```text
blockedTemplateKeys
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Extend

```text
Four reasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs

Extend

```text
Four reasons
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

```text
Registers the type and its inputs
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs

Extend

```text
Four codes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataReportTemplate\.cs

Extend

```text
Metrics
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

```text
Places the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

```text
Places the new types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
One line off when the usage test needs no host
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportSectionsTest\.cs

Create

```text
Unit cases of the ordered list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportRangeTest\.cs

Create

```text
Unit cases of the days
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportCommandsTest\.cs

Extend

```text
Freeze answers the shown ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportQueriesTest\.cs

Extend

```text
Blocked types
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportBulkCommandsTest\.cs

Extend

```text
A type for one unit only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateTest\.cs

Extend

```text
Freeze
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateEditTest\.cs

Extend

```text
The renamed record
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportUsageEventsTests\.cs

Extend

```text
Slow test: moves to the service port and proves the new type there
```

Lighthouse\.Frontend\/schema\.graphql

Extend

```text
Written with LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/largeCharts\.ts

Create

```text
The charts a report can hold, from the tab's own placement
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.ts

Create

```text
Names outside the chart bodies; none can be asked for today
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.test\.tsx

Create

```text
Name and heading agree
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx

Create

```text
ChartWidget is the tab's, with trend and view data; StandAlone takes a hook, not a key
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useChartInfo\.ts

Create

```text
Taken out of BaseMetricsView
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useAskAgain\.ts

Create

```text
A failed read is never asked again today
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
Exports
```

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Extend

```text
Uses useChartInfo
```

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.ts

Create

```text
No such hook exists
```

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.test\.ts

Create

```text
Its rule
```

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Extend

```text
The new type
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Extend

```text
Unions by type
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/thenAndNowReport\.ts

Create

```text
Split out of Report.ts
```

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

Create

```text
The new type's shapes
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.ts

Extend

```text
Reads both types
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.test\.ts

Extend

```text
Both types
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Extend

```text
metrics
```

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Extend

```text
charts and metrics
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

Extend

```text
One full type no longer blocks the button
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

Extend

```text
Same
```

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Extend

```text
Reads both types
```

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Extend

```text
blockedTemplateKeys
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Extend

```text
The second entry
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

Extend

```text
exportable; forOwners optional
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

Extend

```text
The context gains the word for the level's items
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Extend

```text
Both types
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/TypeStep\.tsx

Extend

```text
A choice, and full types
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Extend

```text
The type is chosen
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Extend

```text
New reasons; the cap sentence names the type
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.test\.ts

Extend

```text
The same
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx

Create

```text
Days back
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts

Create

```text
The draft and what is sent
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

Create

```text
Its sections in the shared shape
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.test\.ts

Create

```text
Its rules
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportContents\.ts

Create

```text
What a type draws on its page
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowReport\.tsx

Create

```text
Taken out of ReportView
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx

Create

```text
Header and sections
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReportHeader\.tsx

Create

```text
Days and last update
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts

Create

```text
Stored names to charts
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx

Extend

```text
Asks reportContents
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.tsx

Extend

```text
Export only where exportable
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

Extend

```text
The button counts all types
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx

Extend

```text
Types with forOwners
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.ts

Extend

```text
Types with forOwners
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.ts

Extend

```text
Names a picked report that cannot be exported
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.test\.ts

Extend

```text
The same
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useSelectionActions\.tsx

Extend

```text
The same
```

docs\/reports\/metrics\.md

Create

```text
The new type's page
```

docs\/reports\/reports\.md

Extend

```text
Two types
```

docs\/settings\/usagedata\.md

Extend

```text
The new type
```

docs\/licensing\/licensing\.md

Extend

```text
One report of each type per unit
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.test\.tsx

Extend

```text
Export only where exportable
```

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/unit\-reports\-answer\.json

Extend

```text
blockedTemplateKeys
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ReportSections\/MetricsReportsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~MetricsReportsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/MetricsReportOnTheReportPage.test.tsx
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/wizard/metricsReport/CreatingAMetricsReport.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/MetricsReportOnTheReportPage\.test\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/CreatingAMetricsReport\.test\.tsx

Lighthouse\.Frontend\/src\/tests\/MetricsReportKit\.tsx

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/metrics\-report\-answers\.json

None.

None.

#### Public oracle

```text
Through the schema: create, read on a later day, edit and delete a report of the type metrics on a leaf and an upper unit, with a chart twice, a chart of another level, 0 and 3651 days, no section, an outdated token, a stored section of an unknown kind. In the browser: walk the wizard Type, Start, Sections, and open such a report with one chart failing
```

```text
The report answers the days up to today, both included, and its sections in order with ids of their own; each wrong request is refused with its reason and stores nothing; the unknown section is skipped when read and still stored after an edit. The page shows every chart under its title, the failing one says Could not load with Retry while the others show, and a full type says so on the type step
```

```text
Storing the days instead of their number, dropping the unknown section on edit, refusing the same chart twice, offering a chart the level lacks, blocking the type step only when every type is full, or offering the type in the wizard for several units
```

##### Promises

P1

P2

P4

P5

P6

P7

P8

P9

P10

#### Prefactoring

```text
Behaviour-free commits before the change. Domain/EditedReport.cs: not several types, renamed to StoredReportContent and answered by Freeze too, so ReportCommands takes the shown ids from the type in both cases. BaseMetricsView.tsx: the owner words for a chart's info text move to flow-metrics/dashboard/useChartInfo.ts. ReportView.tsx: what is drawn for Then & Now moves to unit/ThenAndNowReport.tsx. models/Report.ts: split-now, the wire types of one report move to models/thenAndNowReport.ts. reportAnswers.ts, categoryMetadata.ts, chartWidgets.ts: not-applicable, functions and records over one subject. IReportTemplate.cs: not-applicable, ReportCalendar is its parameter and both are listed as one port file.
```

```text
Then & Now is created, edited, shown and printed as before; the Metrics tab shows the same info texts
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportCommandsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~ReportCommandsTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~ReportSectionsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/ReportView.test.tsx src/pages/Common/MetricsView/BaseMetricsView.test.tsx
```

#### Records

##### Decisions

```text
Stored in the row's payload, with TemplateKey "metrics": {"range":{"daysBack":90},"sections":[{"id":"s1","kind":"chart","settings":{"chart":"work-item-aging"}}]}. ShownMetricKeysJson holds the section ids in order. No number and no day is stored.
```

```text
A new section gets the id s<n>, n one above the highest number any stored section of the report has, the skipped ones included. The browser sends no id for a new section. An id the report does not hold is refused UNKNOWN_SECTION, one named twice DUPLICATE_SECTION.
```

```text
Reading skips a section whose kind or chart is unknown or whose chart the unit's level lacks. An edit keeps those behind the named ones with their bytes unchanged; a known section that is not named is gone. An unreadable range makes the whole report 'made by a newer version', as an unreadable Then & Now payload is today.
```

```text
The days: To is the server's today, From is the day daysBack - 1 days before it, so 90 days back is 90 days with both ends. Bounds 1 to 3650.
```

```text
IReportTemplate.Freeze answers ReportOutcome<StoredReportContent>, the payload and the shown ids, as Edit does. EditedReport is renamed to it. ReportCommands stays at 7 constructor parameters.
```

```text
Domain gets ReportChartCatalog (closed list of 23 keys, each with the LevelRoles that have it: feature-size-process-behaviour upper units only, all others both), MetricsReportSections (the ordered list: new, edited, read) and MetricsReportRange (days back, From, To). Refusals of this slice: NO_SECTION, UNKNOWN_CHART, CHART_NOT_ON_THIS_LEVEL, RANGE_OUT_OF_BOUNDS. The class knows no settings, lists or showChart.
```

```text
What is asked travels as an init property Metrics on ReportLayoutChoice, and what is read as an init property Metrics on ReportLayout, because NewReport and ReportRead are sent over REST too. Over REST such a report can be listed and deleted, not created (NO_SECTION), and reads without content.
```

```text
GraphQL. Report.metrics: MetricsReport { daysBack from to sections { id chart } }, null for Then & Now. NewReport and ReportEdit get metrics: MetricsReportInput { daysBack sections [{ id chart }] }, id nullable. ReportTemplate.charts: [ReportTemplateChart { key }], empty for Then & Now. ReportCreation.blockedTemplateKeys. No cost attribute: all come from the row or a list in memory, as Report.sections does.
```

```text
metrics together with thenAndNow, sections, notesInPdf or a non-empty shownMetricKeys, or missing for its type, is an invalid-request error, not a refusal: only a hand-written request can do it.
```

```text
IReportTemplate gets ChartKeysFor(LevelRole) and IsForOneUnitOnly. CreationOptions leaves out a type that is for one unit only and createReports refuses it with TEMPLATE_NOT_SUPPORTED per unit. The name is chosen so that false, what a bare stand-in answers, means as today.
```

```text
blockedByLimit becomes true only when every type is full; it is asked per type, so the button stays usable while one type is free.
```

```text
The browser's chart registry is flow-metrics' own: dashboard/largeCharts.ts lists the 23 from categoryMetadata's placement with title, category and info text, and dashboard/chartWidgets.ts stays the one record of component and reads. categoryMetadata.ts and widgetInfoMetadata.ts stay in pages/: modules may import pages, flow-metrics does so already, and moving them would touch 20 files for nothing a user gets.
```

```text
charts/chartTitles.ts holds the name of each large chart from the words in use. A chart's body keeps drawing its own heading. A test draws every chart and compares its heading with that name, so picker and chart cannot drift; Within SLE Over Time is the one exception, its heading names the unit's own target.
```

```text
flow-metrics exports in addition: largeChartsOf, LargeChartKey, ChartInAFrame, useChartUnit, UnitKey, DayRange. ChartInAFrame draws a chart by its key for a unit and range, the frame title only while the body is not drawn (loading, failed), the (i), and Retry; it has no trend, rating or View Data button.
```

```text
The stored kebab names map to flow-metrics' keys in reports/unit/metricsReport/reportCharts.ts, a record over every LargeChartKey, so a chart added to the tab breaks the build until it is named here and in the catalog.
```

```text
What the tab gives a chart and a report gives instead: hasBlockedConfig comes from the unit read by useChartUnit; the choice of a Cycle Time, a percentile or a horizon starts at the tab's default, can be changed on the page and is not kept; blackout periods are read by the chart itself; KeptReads is not used; isCommitPending is false; useIsEstimationChartPlaced is not asked, a unit without estimates reads 'No estimates to show' in that section.
```

```text
A section asks for its data when it comes within one screen height of the viewport (hooks/useNearViewport.ts, IntersectionObserver, once near it stays; a browser without the observer counts as near). Before that it holds its height with its title and a spinner.
```

```text
Retry asks again every failed flow-metrics answer of this unit that is on the page, because sections share answers; what has answered is not asked again. A failed unit read makes every section fail and is asked again the same way.
```

```text
The page takes From and To from the server's answer, never from the browser's clock, and the time of the last update from the unit useChartUnit reads.
```

```text
Browser types: ReportTemplateKey gains metrics; IReport, INewReport and ReportChange become unions told apart by templateKey. ReportTypeDefinition.forOwners becomes optional and exportable: boolean is added; metrics has neither yet. The icon, the page's button and the selection's Export PDF are left out or held back by exportable; the wizard for several units lists the types with forOwners. What a report draws on its page is kept apart in unit/reportContents.ts, so the print pages do not reach it through the wizard's record.
```

```text
The wizard's chosen type becomes state; changing it starts a new draft. TypeStep holds a full type disabled with the cap sentence naming that type, and starts on the first free one.
```

```text
The type's texts: title 'Metrics', purpose 'The charts you pick, always up to date.', first name 'Metrics, last 90 days' following the days until the user types one. Its sections may repeat, so a chart in the report keeps its Add button and says 'in report' beside it. It has no choice about notes in the PDF. A report whose sections are all unknown to this version says 'This version can show none of the sections of this report.'
```

```text
Usage data: UsageDataReportTemplate.Metrics is the next number, and the browser leaves reportSections out unless the type reports them. An empty list would make the gate refuse the whole event.
```

```text
The acceptance designer may add these targets as empty shapes: ReportTemplateKey with metrics and its entry in reportTypes with empty steps, and unit/metricsReport/MetricsReport.tsx drawing nothing. The server oracle asks by text and needs none.
```

```text
If one review cannot hold this slice, cut between creating, opening and changing a report with any charts (server, wizard, page), and what surrounds it: full types on the type step, near-viewport loading with Retry, usage data. The first part is of use alone.
```

##### Constraints

```text
The oracles of this slice do not assert that a metrics report cannot be exported, because the next slice makes it so; that rule is held by the crafter's own tests in ReportList.test.tsx and pickLimit.test.ts, which the next slice may change.
```

##### Reuse

ReportChartCatalog

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

CreateNew

```text
The closed list of charts and their levels; UsageDataReportSection and the metric catalog answer other questions
```

MetricsReportSections

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs

CreateNew

```text
Rules of the ordered list; ReportSections is keyed by metric and forbids one twice
```

MetricsReportSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs

CreateNew

```text
One section with its id and chart, or the raw bytes of one not known
```

MetricsReportRange

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportRange\.cs

CreateNew

```text
Days back and the days they cover; ReportWindowPolicy judges a frozen window
```

AskedMetricsReport

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsReport\.cs

CreateNew

```text
What a request asks
```

AskedMetricsSection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs

CreateNew

```text
One asked section
```

MetricsReportContent

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportContent\.cs

CreateNew

```text
What a read answers
```

StoredReportContent

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/StoredReportContent\.cs

CreateNew

```text
EditedReport under a name that fits creation too
```

EditedReport

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/EditedReport\.cs\:4

Extend

```text
Renamed, so deleted here
```

ReportLayout

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayout\.cs\:4

Extend

```text
Metrics as init property
```

ReportLayoutChoice

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayoutChoice\.cs\:4

Extend

```text
Metrics as init property
```

ReportCreation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportCreation\.cs\:4

Extend

```text
BlockedTemplateKeys
```

MetricsReportTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs

CreateNew

```text
The new type behind IReportTemplate
```

MetricsReportPayload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportPayload\.cs

CreateNew

```text
The stored form
```

IReportTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs\:10

Extend

```text
Freeze answers the shown ids; ChartKeysFor, IsForOneUnitOnly
```

ThenAndNowTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs\:15

Extend

```text
The same members; no chart, for several units
```

IReportQueries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs\:6

Extend

```text
The charts a type has on a level
```

ReportQueries

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs\:11

Extend

```text
The same, blocked types, options without types for one unit
```

ReportCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs\:10

Extend

```text
Shown ids from Freeze
```

ReportBulkCommands

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkCommands\.cs\:8

Extend

```text
Refuses a type for one unit only
```

MetricsReportDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportDetails\.cs

CreateNew

```text
Output type
```

MetricsReportSectionDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs

CreateNew

```text
Output type
```

MetricsReportInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs

CreateNew

```text
Input type
```

MetricsReportSectionInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs

CreateNew

```text
Input type
```

ReportTemplateChartDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs

CreateNew

```text
Output type
```

ReportDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs\:9

Extend

```text
metrics, from the layout already read lazily
```

NewReportInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs\:3

Extend

```text
metrics, the seventh parameter
```

ReportEditInput

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs\:3

Extend

```text
metrics, the seventh parameter
```

ReportChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs\:13

Extend

```text
Passes metrics on and refuses a mix
```

BulkReportChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs\:13

Extend

```text
Same mapping
```

ReportTemplateDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs\:6

Extend

```text
charts
```

ReportTemplatesDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs\:8

Extend

```text
charts
```

UnitReportTemplatesField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs\:12

Extend

```text
charts
```

ReportCreationType

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationType\.cs\:7

Extend

```text
blockedTemplateKeys
```

ReportRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs\:3

Extend

```text
Four reasons
```

ReportRefusalReasons

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs\:3

Extend

```text
Four reasons
```

ReportsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs\:10

Extend

```text
Registers the type and its inputs
```

ReportRefusalCodes

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs\:4

Extend

```text
Four codes
```

UsageDataReportTemplate

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataReportTemplate\.cs\:10

Extend

```text
Metrics
```

ReportsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs\:67

Extend

```text
Places the new types
```

ReportsModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs\:41

Extend

```text
Places the new types
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
One line off when the usage test needs no host
```

MetricsReportSectionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportSectionsTest\.cs

CreateNew

```text
Unit cases of the ordered list
```

MetricsReportRangeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportRangeTest\.cs

CreateNew

```text
Unit cases of the days
```

ReportCommandsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportCommandsTest\.cs\:15

Extend

```text
Freeze answers the shown ids
```

ReportQueriesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportQueriesTest\.cs\:18

Extend

```text
Blocked types
```

ReportBulkCommandsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportBulkCommandsTest\.cs\:14

Extend

```text
A type for one unit only
```

ThenAndNowTemplateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateTest\.cs\:16

Extend

```text
Freeze
```

ThenAndNowTemplateEditTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateEditTest\.cs\:14

Extend

```text
The renamed record
```

ReportUsageEventsTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportUsageEventsTests\.cs\:20

Extend

```text
Slow test: moves to the service port and proves the new type there
```

Query

Lighthouse\.Frontend\/schema\.graphql\:6

Extend

```text
Written with LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1
```

largeCharts

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/largeCharts\.ts

CreateNew

```text
The charts a report can hold, from the tab's own placement
```

chartTitles

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.ts

CreateNew

```text
Names outside the chart bodies; none can be asked for today
```

chartTitles

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.test\.tsx

CreateNew

```text
Name and heading agree
```

ChartInAFrame

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx

CreateNew

```text
ChartWidget is the tab's, with trend and view data; StandAlone takes a hook, not a key
```

useChartInfo

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useChartInfo\.ts

CreateNew

```text
Taken out of BaseMetricsView
```

useAskAgain

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useAskAgain\.ts

CreateNew

```text
A failed read is never asked again today
```

ChartWidget

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:35

Extend

```text
Exports what a report needs
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx\:54

Extend

```text
Uses useChartInfo
```

useNearViewport

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.ts

CreateNew

```text
No such hook exists
```

useNearViewport

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.test\.ts

CreateNew

```text
Its rule
```

UsageDataCapabilityUse

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts\:28

Extend

```text
The new type
```

ReportOwnerRole

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts\:2

Extend

```text
Unions by type
```

thenAndNowReport

Lighthouse\.Frontend\/src\/modules\/reports\/models\/thenAndNowReport\.ts

CreateNew

```text
Split out of Report.ts
```

metricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

CreateNew

```text
The new type's shapes
```

unexpectedAnswer

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.ts\:29

Extend

```text
Reads both types
```

describe

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.test\.ts\:4

Extend

```text
Both types
```

shownMetricKeys

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts\:11

Extend

```text
metrics beside thenAndNow
```

reportTemplatesQuery

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts\:3

Extend

```text
charts and metrics
```

UnitReportsOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs\:16

Extend

```text
One full type no longer blocks the button
```

ReportReadOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs\:18

Extend

```text
Same
```

ReportsApi

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts\:118

Extend

```text
Reads both types
```

unitReportsQuery

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts\:3

Extend

```text
blockedTemplateKeys
```

reportTypes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts\:76

Extend

```text
The second entry
```

reportTypeDefinition

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

CreateNew

```text
Created by an earlier slice of this feature; here: exportable; forOwners optional
```

reportTypeSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

CreateNew

```text
Created by an earlier slice of this feature; here: The context gains the word for the level's items
```

templates

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts\:14

Extend

```text
Both types
```

TypeStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/TypeStep\.tsx\:30

Extend

```text
A choice, and full types
```

ReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx\:53

Extend

```text
The type is chosen
```

ReportRefusalCode

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts\:16

Extend

```text
New reasons; the cap sentence names the type
```

words

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.test\.ts\:12

Extend

```text
The same
```

StartStep

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx

CreateNew

```text
Days back
```

metricsReportDraft

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts

CreateNew

```text
The draft and what is sent
```

metricsReportSections

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

CreateNew

```text
Its sections in the shared shape
```

metricsReportDraft

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.test\.ts

CreateNew

```text
Its rules
```

reportContents

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportContents\.ts

CreateNew

```text
What a type draws on its page
```

ThenAndNowReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowReport\.tsx

CreateNew

```text
Taken out of ReportView
```

MetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx

CreateNew

```text
Header and sections
```

MetricsReportHeader

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReportHeader\.tsx

CreateNew

```text
Days and last update
```

reportCharts

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts

CreateNew

```text
Stored names to charts
```

ReportView

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx\:35

Extend

```text
Asks reportContents
```

ReportList

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.tsx\:244

Extend

```text
Export only where exportable
```

ReportsTab

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx\:43

Extend

```text
The button counts all types
```

BulkReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx\:332

Extend

```text
Types with forOwners
```

TYPE\_STEP

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.ts\:15

Extend

```text
Types with forOwners
```

TOO\_MANY\_PICKED

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.ts\:4

Extend

```text
Names a picked report that cannot be exported
```

termOf

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.test\.ts\:8

Extend

```text
The same
```

useSelectionRemoval

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useSelectionActions\.tsx\:22

Extend

```text
The same
```

metrics

docs\/reports\/metrics\.md

CreateNew

```text
The new type's page
```

The

docs\/reports\/reports\.md\:21

Extend

```text
Two types
```

Usage

docs\/settings\/usagedata\.md\:9

Extend

```text
The new type
```

Two

docs\/licensing\/licensing\.md\:8

Extend

```text
One report of each type per unit
```

aReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.test\.tsx\:22

Extend

```text
Export only where exportable
```

blockedByLimit

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/unit\-reports\-answer\.json\:1

Extend

```text
blockedTemplateKeys
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportChartCatalog\.cs

Changed

```text
The closed list of charts and their levels; UsageDataReportSection and the metric catalog answer other questions
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSections\.cs

Changed

```text
Rules of the ordered list; ReportSections is keyed by metric and forbids one twice
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportSection\.cs

Changed

```text
One section with its id and chart, or the raw bytes of one not known
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportRange\.cs

Changed

```text
Days back and the days they cover; ReportWindowPolicy judges a frozen window
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsReport\.cs

Changed

```text
What a request asks
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/AskedMetricsSection\.cs

Changed

```text
One asked section
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/MetricsReportContent\.cs

Changed

```text
What a read answers
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/StoredReportContent\.cs

Changed

```text
EditedReport under a name that fits creation too
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/EditedReport\.cs

Changed

```text
Renamed, so deleted here
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayout\.cs

Changed

```text
Metrics as init property
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportLayoutChoice\.cs

Changed

```text
Metrics as init property
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Domain\/ReportCreation\.cs

Changed

```text
BlockedTemplateKeys
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs

Changed

```text
The new type behind IReportTemplate
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportPayload\.cs

Changed

```text
The stored form
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportTemplate\.cs

Changed

```text
Freeze answers the shown ids; ChartKeysFor, IsForOneUnitOnly
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ThenAndNowTemplate\.cs

Changed

```text
The same members; no chart, for several units
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/IReportQueries\.cs

Changed

```text
The charts a type has on a level
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportQueries\.cs

Changed

```text
The same, blocked types, options without types for one unit
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportCommands\.cs

Changed

```text
Shown ids from Freeze
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/ReportBulkCommands\.cs

Changed

```text
Refuses a type for one unit only
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportDetails\.cs

Changed

```text
Output type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionDetails\.cs

Changed

```text
Output type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportInput\.cs

Changed

```text
Input type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/MetricsReportSectionInput\.cs

Changed

```text
Input type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateChartDetails\.cs

Changed

```text
Output type
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportDetails\.cs

Changed

```text
metrics, from the layout already read lazily
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/NewReportInput\.cs

Changed

```text
metrics, the seventh parameter
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportEditInput\.cs

Changed

```text
metrics, the seventh parameter
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportChangeFields\.cs

Changed

```text
Passes metrics on and refuses a mix
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/BulkReportChangeFields\.cs

Changed

```text
Same mapping
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplateDetails\.cs

Changed

```text
charts
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportTemplatesDetails\.cs

Changed

```text
charts
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/UnitReportTemplatesField\.cs

Changed

```text
charts
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportCreationType\.cs

Changed

```text
blockedTemplateKeys
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReason\.cs

Changed

```text
Four reasons
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/GraphQl\/ReportRefusalReasons\.cs

Changed

```text
Four reasons
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Changed

```text
Registers the type and its inputs
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportRefusalCodes\.cs

Changed

```text
Four codes
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataReportTemplate\.cs

Changed

```text
Metrics
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Changed

```text
Places the new types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Changed

```text
Places the new types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
One line off when the usage test needs no host
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportSectionsTest\.cs

Changed

```text
Unit cases of the ordered list
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Domain\/MetricsReportRangeTest\.cs

Changed

```text
Unit cases of the days
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportCommandsTest\.cs

Changed

```text
Freeze answers the shown ids
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportQueriesTest\.cs

Changed

```text
Blocked types
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ReportBulkCommandsTest\.cs

Changed

```text
A type for one unit only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateTest\.cs

Changed

```text
Freeze
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Reports\/Application\/ThenAndNowTemplateEditTest\.cs

Changed

```text
The renamed record
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportUsageEventsTests\.cs

Changed

```text
Slow test: moves to the service port and proves the new type there
```

implementation

Lighthouse\.Frontend\/schema\.graphql

Changed

```text
Written with LIGHTHOUSE_WRITE_GRAPHQL_SCHEMA=1
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/largeCharts\.ts

Changed

```text
The charts a report can hold, from the tab's own placement
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.ts

Changed

```text
Names outside the chart bodies; none can be asked for today
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/chartTitles\.test\.tsx

Changed

```text
Name and heading agree
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/ChartInAFrame\.tsx

Changed

```text
ChartWidget is the tab's, with trend and view data; StandAlone takes a hook, not a key
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/useChartInfo\.ts

Changed

```text
Taken out of BaseMetricsView
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useAskAgain\.ts

Changed

```text
A failed read is never asked again today
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
Exports
```

implementation

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.tsx

Changed

```text
Uses useChartInfo
```

implementation

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.ts

Changed

```text
No such hook exists
```

test

Lighthouse\.Frontend\/src\/hooks\/useNearViewport\.test\.ts

Changed

```text
Its rule
```

implementation

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Changed

```text
The new type
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/Report\.ts

Changed

```text
Unions by type
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/thenAndNowReport\.ts

Changed

```text
Split out of Report.ts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/models\/metricsReport\.ts

Changed

```text
The new type's shapes
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.ts

Changed

```text
Reads both types
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/reportAnswers\.test\.ts

Changed

```text
Both types
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Changed

```text
metrics
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Changed

```text
charts and metrics
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/UnitReportsOverGraphQlTest\.cs

Changed

```text
One full type no longer blocks the button
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/ReportReadOverGraphQlTest\.cs

Changed

```text
Same
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/ReportsApi\.ts

Changed

```text
Reads both types
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unitReportsQuery\.ts

Changed

```text
blockedTemplateKeys
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Changed

```text
The second entry
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypeDefinition\.ts

Changed

```text
exportable; forOwners optional
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/sections\/reportTypeSections\.ts

Changed

```text
The context gains the word for the level's items
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.test\.ts

Changed

```text
Both types
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/TypeStep\.tsx

Changed

```text
A choice, and full types
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Changed

```text
The type is chosen
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Changed

```text
New reasons; the cap sentence names the type
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.test\.ts

Changed

```text
The same
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/StartStep\.tsx

Changed

```text
Days back
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.ts

Changed

```text
The draft and what is sent
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportSections\.ts

Changed

```text
Its sections in the shared shape
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/metricsReport\/metricsReportDraft\.test\.ts

Changed

```text
Its rules
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportContents\.ts

Changed

```text
What a type draws on its page
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ThenAndNowReport\.tsx

Changed

```text
Taken out of ReportView
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReport\.tsx

Changed

```text
Header and sections
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/MetricsReportHeader\.tsx

Changed

```text
Days and last update
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/metricsReport\/reportCharts\.ts

Changed

```text
Stored names to charts
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.tsx

Changed

```text
Asks reportContents
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.tsx

Changed

```text
Export only where exportable
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

Changed

```text
The button counts all types
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.tsx

Changed

```text
Types with forOwners
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/bulkWizardSteps\.ts

Changed

```text
Types with forOwners
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.ts

Changed

```text
Names a picked report that cannot be exported
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.test\.ts

Changed

```text
The same
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useSelectionActions\.tsx

Changed

```text
The same
```

documentation

docs\/reports\/metrics\.md

Changed

```text
The new type's page
```

documentation

docs\/reports\/reports\.md

Changed

```text
Two types
```

documentation

docs\/settings\/usagedata\.md

Changed

```text
The new type
```

documentation

docs\/licensing\/licensing\.md

Changed

```text
One report of each type per unit
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.test\.tsx

Changed

```text
Export only where exportable
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/samples\/unit\-reports\-answer\.json

Changed

```text
blockedTemplateKeys
```

##### Agreement

GraphQL schema of reports

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
Written from the server; only additions
```

GraphQL schema of reports

Lighthouse\.Frontend\/src\/modules\/reports\/reportContentFragment\.ts

Consumer

Migrated

```text
Asks metrics beside thenAndNow
```

GraphQL schema of reports

Lighthouse\.Frontend\/src\/modules\/reports\/reportChangeDocuments\.ts

Consumer

Migrated

```text
Asks the charts a level has and sends metrics
```

REST reports

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Reports\/ReportReadModels\.cs

Producer

UnchangedCompatible

```text
No member is added; openapi/v1.json stays
```

Stored report payload

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/MetricsReportTemplate\.cs

Producer

Migrated

```text
A new template key; an older version lists such a report as not supported
```

Usage data report type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UsageData\/UsageDataReportTemplate\.cs

Producer

Migrated

```text
Appended
```

Usage data report type

Lighthouse\.Frontend\/src\/services\/UsageData\/usageDataReporter\.ts

Consumer

Migrated

```text
Names the new type
```

##### Not applicable

None.

##### Boundaries

```text
The GraphQL schema of reports; the report wizard and the report page
```

###### Driven ports

None.

```text
As shared: reports imports the public entry of flow-metrics, never the reverse
```

###### Failures

####### B2

```text
A chart's read fails
```

Retry

```text
O1
```

####### B3

```text
Wrong section, chart or range
```

Refusal

```text
O1
```

##### Observations

```text
The answer of a mutation or a query through the schema, and the row as it is stored
```

JSON answer\, TemplatePayloadJson\, ShownMetricKeysJson

```text
Which class refused
```

##### Equality

None.

##### Constructors

MetricsReportSections\.Of

\(IReadOnlyList\<AskedMetricsSection\> asked\, MetricsReportSections stored\, LevelRole role\) \-\> ReportOutcome\<MetricsReportSections\>

MetricsReportRange\.Of

\(int daysBack\) \-\> ReportOutcome\<MetricsReportRange\>

##### Laws

###### L3

```text
Reading back what was stored gives the sections asked, in order, each with an id no other section of the report has
```

RoundTrip

Domain

MetricsReportSections

###### Treatment

Finite

###### Cases

```text
one section
```

```text
the same chart twice
```

```text
add after removing the last one
```

```text
edit with an unknown section stored
```

```text
unknown section holds the highest number
```

```text
A closed set of cases; the server has no property library
```

###### Evidence

None.

###### L4

```text
The days covered are daysBack days that end today, whatever day the report was made
```

Algebraic

Domain

MetricsReportRange

###### Treatment

Finite

###### Cases

```text
1 day
```

```text
90 days read on the next day
```

```text
3650 days
```

```text
over a leap day
```

```text
0 and 3651 refused
```

```text
A closed set of cases; the server has no property library
```

###### Evidence

None.

###### L5

```text
A chart is offered for a level exactly when it is accepted for that level and drawn on its Metrics tab
```

Invariant

Application

ReportChartCatalog

###### Treatment

Finite

###### Cases

```text
all 23 keys on a leaf unit
```

```text
all 23 keys on an upper unit
```

```text
A closed set of cases; the server has no property library
```

###### Evidence

None.

##### Refuted

```text
A section can be named by its chart
```

```text
One chart may be in a report twice
```

```text
Two sections with throughput: removing one by its chart removes both
```

##### Claims

###### C2

```text
A chart the unit's level lacks is never stored
```

```text
A section nobody can load
```

MetricsReportSections

```text
AskedMetricsSection and LevelRole
```

MetricsReportSections\.Of

MetricsReportTemplate

```text
CHART_NOT_ON_THIS_LEVEL and no row
```

```text
A row written by hand; reading skips the section
```

##### States

Admitted

```text
A stored section this version cannot draw, kept and not shown
```

None.

Excluded

```text
A stored report without a section, or with two sections of one id
```

None.

##### Models

None.

##### Closure

```text
A chart picked is drawn on the page
```

PublicReachability

Pass

DesignedNotBuilt

```text
ReportTemplate.charts -> picker -> NewReport.metrics -> MetricsReportSections.Of -> payload -> Report.metrics -> reportCharts -> ChartInAFrame
```

###### Evidence

None.

```text
Two saves of one report
```

Safety

Pass

Observed

```text
The existing ConcurrencyToken; unchanged by this slice
```

###### Evidence

None.

##### Risks

###### Y2

Stressor

```text
23 sections on one page ask at once
```

```text
The first screen loads first
```

```text
A section below shows its spinner when reached
```

```text
An answer of other days shown as current
```

```text
Fast scrolling asks for many
```

useNearViewport

###### Y3

Bypass

```text
A chart is added to the Metrics tab only
```

```text
The build and the catalog test name it
```

```text
Nothing
```

```text
A chart that is offered and then refused
```

```text
None
```

reportCharts\.ts

##### Architectural tests

###### T2

```text
reports reaches flow-metrics through its public entry only and flow-metrics never reaches reports; each new server type is placed in its layer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter 'FullyQualifiedName~ReportsModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedPages\.tsx

Create

```text
What every printed report shares; taken out of ReportPrintDocument
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx

Create

```text
The pages of a metrics report
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedReports\.ts

Create

```text
What each type prints
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageInputs\.ts

Create

```text
Split out
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printLoadState\.ts

Create

```text
Split out
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/timeAFrameIsGiven\.ts

Create

```text
Split out
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintDocument\.tsx

Extend

```text
Then & Now inside PrintedPages
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx

Extend

```text
Asks printedReports and gathers section states
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintBundle\.tsx

Extend

```text
Tells how many sections its reports have
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.tsx

Extend

```text
The deadline moves with the sections
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintSheet\.tsx

Extend

```text
Charts without animation
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.ts

Extend

```text
Sections
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.test\.ts

Extend

```text
Takes readiness rules of the slow tests
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.ts

Extend

```text
Names the failed sections
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.test\.ts

Extend

```text
Takes failure rules of the slow tests
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.budget\.test\.ts

Extend

```text
Sections add time
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

Extend

```text
The usage reporter rule
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx

Extend

```text
Slow test: readiness moves to functions
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.test\.tsx

Extend

```text
Slow test: readiness moves to functions, the wiring stays
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx

Extend

```text
Slow test: failures move to functions
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.exportPdf\.test\.tsx

Extend

```text
Slow test: one wiring case stays
```

Lighthouse\.Frontend\/src\/modules\/reports\/all\/ReportsPage\.combinedPdf\.test\.tsx

Extend

```text
Slow test: naming moves to functions
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Extend

```text
metrics is exportable
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/PrintedCharts\.tsx

Create

```text
Says that what is below is for paper; read.print exists and nothing uses it
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useMetricRead\.ts

Extend

```text
Asks the print question for paper
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useChosenRecord\.ts

Extend

```text
The same
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts

Extend

```text
The same
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx

Create

```text
A chart without its frame that tells how far it is
```

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Extend

```text
Exports PrintedCharts and PrintedChart
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportPdfExportUsageEventTests\.cs

Extend

```text
Slow test: moves to the service port and names the new type
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
One line off
```

docs\/reports\/metrics\.md

Extend

```text
Its PDF
```

docs\/reports\/reports\.md

Extend

```text
Export for both types
```

docs\/settings\/usagedata\.md

Extend

```text
The export names the type
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/MetricsReportAsPdf\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/MetricsReportAsPdf.test.tsx
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/printedSectionsRule.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedSectionsRule\.test\.ts

Lighthouse\.Frontend\/src\/tests\/PrintedMetricsReportKit\.tsx

None.

None.

#### Public oracle

```text
Export a metrics report as PDF, alone and in a selection with a Then & Now report, with the screen still holding older answers of the same charts; then again with one chart failing, and with one that never answers
```

```text
Every chart asks the server anew and the dialog opens once, after the last answer; the document has one page per section in the report's order with its title, the unit, the days covered and the time of printing, in the light theme and without animation, and the Then & Now pages as before. A failing chart opens no dialog and is named with Retry, which asks again; no usage event but the export's own is sent
```

```text
Printing an answer the screen kept, opening the dialog while a section is on its way, saying only that part of the page could not be loaded, or two sections on one page
```

##### Promises

P4

P10

P11

P12

#### Prefactoring

```text
Behaviour-free commits before the change. ReportPrintDocument.tsx: the repeated line, the table and the room for the credit move to PrintedPages.tsx, what is Then & Now's stays. printPageState.ts: split-now, PrintPageInputs and PrintNotesRead to printPageInputs.ts, PrintLoadState to printLoadState.ts; PrintPageState stays with its rule. PrintFrameHost.tsx: timeAFrameIsGivenMs moves to timeAFrameIsGiven.ts. metricRead.ts: not-applicable, its types build one read and nothing here changes them.
```

```text
Then & Now prints the same pages and fails with the same words
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print
```

#### Records

##### Decisions

```text
The PDF is portrait, one page per section, the page format of Then & Now, in every browser (maintainer, 2026-12-29). PrintSheet keeps setting the margin only, no paper size and no direction, so the reader can still choose landscape in the dialog. No named page, no second frame width, no check for an engine.
```

```text
A section is drawn in a box of 186 by 120 mm, the text width of A4 with 12 mm margins, which also fits Letter, and never breaks inside. With the line, the title and the credit it takes about 174 mm, so it fits the 186 mm of A4 turned to landscape and the chart is neither cut nor split there. In landscape the chart stays at its portrait width: filling 273 mm at the same shape would need 176 mm of height, more than the page has left, so a scaling style would gain little and is not built.
```

```text
Each sheet carries the repeated line of the report: unit, report name, 'Last 90 days, 1 Oct to 29 Dec 2026', 'Produced <day, time>'. The first page also has the report's name as its title, as Then & Now has. A metrics report prints no notes, because it has no choice about them.
```

```text
What a print may read: the report, notes, unit name and terms through PrintReadPort as today, and each chart its own reads inside flow-metrics. No module under print/ names ApiServiceContext.
```

```text
flow-metrics gets PrintedCharts, a provider that holds the time it was mounted. Below it useMetricRead, useChosenRecord and useChartUnit use the read's print question (own key, refetchOnMount always) and count an answer only when it arrived after that time; an answer from before is as good as none, and no last answer stands in. Above it, on screen, nothing changes.
```

```text
PrintedChart draws a chart's body by its key without frame, (i) or Retry, and tells its WidgetStatus. All sections of a printed report are drawn at once; nothing waits for the viewport.
```

```text
Ready is a pure function. printPageStateOf gets sections: { title, state: PrintLoadState }[], one for each section the report names, pending until it has told otherwise; Then & Now gives an empty list. Ready needs all loaded. One failed gives failedPart once none is pending or time ran out, so all failed ones are named together. At the end of time a pending section counts as failed.
```

```text
The failure says '<titles> could not be loaded, so no PDF was made.' with Retry. Retry makes a new attempt as today, and the print page opened by its address asks the failed answers again through useAskAgain.
```

```text
Time: 30 s, 2 s for each further report as today, and 1 s for each section of a metrics report, counted from the mount of the frame. The sections are known once a report is read, so the deadline moves then; the clock does not start over.
```

```text
No animation: the print theme sets skipAnimation as default prop of MuiChartsDataProvider, which every MUI X chart draws through, in PrintSheet's light theme only. The print test checks a bar at its full height at once. A chart that sets the prop itself is not affected.
```

```text
What each type prints is kept in print/printedReports.ts, a record by templateKey. metrics becomes exportable: true, which shows the icon, the button and the selection's export; the reason for a report that cannot be exported stays for types this version does not know.
```

```text
reportPrint.enforcement.test.ts refuses that a print page reaches usageDataReporter.ts by import. Three chart files report a click on a list and will be reached: CycleTimeScatterPlotChart.tsx, WithinSleOverTimeWidget.tsx, useWithinSleTile.tsx. The rule changes to: reached through these three only; the oracle proves that a print sends nothing.
```

```text
Host check once built, no automated test can see paper: export a PDF with one Then & Now and one metrics report from the running app in Chromium (its hidden frame has not been tried), Firefox and a WebKit browser; one page per section, Then & Now pages the size they have today; then once more with landscape chosen in the dialog, no chart cut or split.
```

```text
The acceptance designer may add as empty shapes the sections member of the inputs (not read yet) and an entry for metrics in printedReports.ts drawing nothing.
```

##### Constraints

None.

##### Reuse

PrintedPages

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedPages\.tsx

CreateNew

```text
What every printed report shares; taken out of ReportPrintDocument
```

PrintedMetricsReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx

CreateNew

```text
The pages of a metrics report
```

printedReports

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedReports\.ts

CreateNew

```text
What each type prints
```

printPageInputs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageInputs\.ts

CreateNew

```text
Split out
```

printLoadState

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printLoadState\.ts

CreateNew

```text
Split out
```

timeAFrameIsGiven

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/timeAFrameIsGiven\.ts

CreateNew

```text
Split out
```

ReportPrintDocument

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintDocument\.tsx\:110

Extend

```text
Then & Now inside PrintedPages
```

ReportPrintContent

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx\:115

Extend

```text
Asks printedReports and gathers section states
```

ReportPrintBundle

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintBundle\.tsx\:95

Extend

```text
Tells how many sections its reports have
```

PrintFrameHost

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.tsx\:219

Extend

```text
The deadline moves with the sections
```

PrintSheet

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintSheet\.tsx\:54

Extend

```text
Charts without animation
```

PrintPageState

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.ts\:8

Extend

```text
Sections
```

OPENED

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.test\.ts\:22

Extend

```text
Takes readiness rules of the slow tests
```

FailureLook

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.ts\:8

Extend

```text
Names the failed sections
```

NO\_ERRORS

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.test\.ts\:10

Extend

```text
Takes failure rules of the slow tests
```

describe

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.budget\.test\.ts\:4

Extend

```text
Sections add time
```

here

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts\:6

Extend

```text
The usage reporter rule
```

atTheReport

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx\:78

Extend

```text
Slow test: readiness moves to functions
```

OUTLINED

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.test\.tsx\:68

Extend

```text
Slow test: readiness moves to functions, the wiring stays
```

THIRTY\_SECONDS

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx\:72

Extend

```text
Slow test: failures move to functions
```

atTheList

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.exportPdf\.test\.tsx\:63

Extend

```text
Slow test: one wiring case stays
```

zenithsQuarter

Lighthouse\.Frontend\/src\/modules\/reports\/all\/ReportsPage\.combinedPdf\.test\.tsx\:43

Extend

```text
Slow test: naming moves to functions
```

reportTypes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts\:76

Extend

```text
metrics is exportable
```

PrintedCharts

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/PrintedCharts\.tsx

CreateNew

```text
Says that what is below is for paper; read.print exists and nothing uses it
```

useMetricRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useMetricRead\.ts\:24

Extend

```text
Asks the print question for paper
```

useChosenRecord

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useChosenRecord\.ts\:10

Extend

```text
The same
```

useChartUnit

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts\:57

Extend

```text
The same
```

PrintedChart

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx

CreateNew

```text
A chart without its frame that tells how far it is
```

ChartWidget

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts\:35

Extend

```text
Exports PrintedCharts and PrintedChart
```

ReportPdfExportUsageEventTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportPdfExportUsageEventTests\.cs\:21

Extend

```text
Slow test: moves to the service port and names the new type
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:3

Extend

```text
One line off
```

metrics

docs\/reports\/metrics\.md

CreateNew

```text
Created by an earlier slice of this feature; here: Its PDF
```

The

docs\/reports\/reports\.md\:21

Extend

```text
Export for both types
```

Usage

docs\/settings\/usagedata\.md\:9

Extend

```text
The export names the type
```

##### Impact

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedPages\.tsx

Changed

```text
What every printed report shares; taken out of ReportPrintDocument
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintedMetricsReport\.tsx

Changed

```text
The pages of a metrics report
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printedReports\.ts

Changed

```text
What each type prints
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageInputs\.ts

Changed

```text
Split out
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printLoadState\.ts

Changed

```text
Split out
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/timeAFrameIsGiven\.ts

Changed

```text
Split out
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintDocument\.tsx

Changed

```text
Then & Now inside PrintedPages
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx

Changed

```text
Asks printedReports and gathers section states
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintBundle\.tsx

Changed

```text
Tells how many sections its reports have
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.tsx

Changed

```text
The deadline moves with the sections
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintSheet\.tsx

Changed

```text
Charts without animation
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.ts

Changed

```text
Sections
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.test\.ts

Changed

```text
Takes readiness rules of the slow tests
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.ts

Changed

```text
Names the failed sections
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printFailureLook\.test\.ts

Changed

```text
Takes failure rules of the slow tests
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/PrintFrameHost\.budget\.test\.ts

Changed

```text
Sections add time
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

Changed

```text
The usage reporter rule
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx

Changed

```text
Slow test: readiness moves to functions
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.test\.tsx

Changed

```text
Slow test: readiness moves to functions, the wiring stays
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx

Changed

```text
Slow test: failures move to functions
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.exportPdf\.test\.tsx

Changed

```text
Slow test: one wiring case stays
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/ReportsPage\.combinedPdf\.test\.tsx

Changed

```text
Slow test: naming moves to functions
```

implementation

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportTypes\.ts

Changed

```text
metrics is exportable
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/PrintedCharts\.tsx

Changed

```text
Says that what is below is for paper; read.print exists and nothing uses it
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/useMetricRead\.ts

Changed

```text
Asks the print question for paper
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/overTime\/useChosenRecord\.ts

Changed

```text
The same
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/useChartUnit\.ts

Changed

```text
The same
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/PrintedChart\.tsx

Changed

```text
A chart without its frame that tells how far it is
```

implementation

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/index\.ts

Changed

```text
Exports PrintedCharts and PrintedChart
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/ReportPdfExportUsageEventTests\.cs

Changed

```text
Slow test: moves to the service port and names the new type
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
One line off
```

documentation

docs\/reports\/metrics\.md

Changed

```text
Its PDF
```

documentation

docs\/reports\/reports\.md

Changed

```text
Export for both types
```

documentation

docs\/settings\/usagedata\.md

Changed

```text
The export names the type
```

##### Agreement

PrintPageInputs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintContent\.tsx

Producer

Migrated

```text
Hands over the sections' states
```

PrintPageInputs

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/printPageState\.ts

Consumer

Migrated

```text
Decides from them; an empty list decides as today
```

##### Not applicable

None.

##### Boundaries

```text
Export PDF on the report page, the list and a selection; the print page
```

###### Driven ports

None.

```text
As shared: reports imports the public entry of flow-metrics, never the reverse
```

###### Failures

####### B4

```text
A section fails or does not answer in time
```

Retry

```text
O1
```

##### Observations

```text
The document handed to the print dialog, how often and when the dialog is asked for, and what a failed export says
```

rendered document and calls of PrintEffectPort

```text
Where a browser breaks a page on paper; the host looks at that
```

##### Equality

None.

##### Constructors

printPageStateOf

\(inputs\: PrintPageInputs\) \=\> PrintPageState

timeAFrameIsGivenMs

\(reportCount\: number\, sectionCount\: number\) \=\> number

##### Laws

###### L6

```text
The dialog opens only when every section of every report holds an answer from after the export began
```

Invariant

Application

printPageStateOf

###### Treatment

Broad

###### Generator

```text
Lists of sections with a state each, with and without time run out
```

0 to 30 sections

fast\-check prints seed and path

###### Must include

```text
no section
```

```text
one failed among pending ones
```

```text
all loaded and time run out
```

flat list

```text
fast-check's own
```

```text
Counts of loaded, failed and pending in the test
```

```text
Answering ready with one pending section, or failing before the others have answered
```

###### Evidence

None.

##### Refuted

```text
A cached answer of the same range is good enough for paper
```

```text
The unit may have been updated since the page was opened
```

```text
Open the page, update the unit, export: the PDF would show the numbers from before under the time of printing
```

##### Claims

###### C3

```text
An answer from before the export is never printed
```

```text
Old numbers under a new date
```

PrintedCharts

```text
Any cached answer
```

PrintedCharts provider

useMetricRead

```text
A request per read, and the new number on the page
```

```text
A chart that queries without useMetricRead; the oracle counts requests for all 23
```

##### States

Excluded

```text
A dialog opened with a section that is loading or failed
```

None.

Unknown

```text
How Chromium breaks pages of the hidden frame
```

Host check once built

##### Models

None.

##### Closure

```text
A metrics report reaches the print dialog
```

PublicReachability

Pass

DesignedNotBuilt

```text
Export PDF -> PrintFrameHost -> ReportPrintContent -> printedReports -> PrintedChart -> printPageStateOf -> usePrintOnce
```

###### Evidence

None.

```text
An export ends
```

Safety

Pass

DesignedNotBuilt

```text
The deadline from the mount turns every pending section into a failed one
```

###### Evidence

None.

##### Risks

###### Y4

Stressor

```text
A slow connection and 23 sections
```

```text
The export ends in time with a PDF or a named failure
```

```text
A longer wait, 53 s at most for one report
```

```text
A PDF with an empty chart
```

```text
A very slow server fails and is retried
```

timeAFrameIsGivenMs

###### Y5

SinglePointOfFailure

```text
One failing chart stops the whole PDF
```

```text
No incomplete PDF
```

```text
The reader removes the section or retries
```

```text
A page missing without a word
```

```text
Same rule as a failed part today
```

printPageStateOf

##### Architectural tests

###### T3

```text
Print pages reach the usage reporter only through the three chart files that report a click, and read no app service by themselves
```

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrint\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/modules/reports/unit/print/reportPrint.enforcement.test.ts
```

##### Contract tests

None.

## ADRs

None.
