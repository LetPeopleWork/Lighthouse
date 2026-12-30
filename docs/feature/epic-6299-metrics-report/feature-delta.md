# Feature Delta: epic-6299-metrics-report

**ADO**: Epic #6299 *Custom Metric Reports*, under Initiative #6935. DELIVER needs Epic #6707 (sections and their settings) and Story
#6963 (charts that stand alone). Epic #6687 *Live mode* builds on it.

**Before this**: DISCOVER and DIVERGE are shared with the Initiative, `docs/feature/initiative-6935-reports-from-parts/`. Its decisions
R1 to R20 bind here.

## Wave: DISCUSS / Request (maintainer, verbatim)

Epic text (2026-10-14):

> a new report type on the Reports foundation of Epic 5878. The user picks a time range and chooses from all the charts Lighthouse already
> offers (the Metrics tab widgets), building their own report.

2026-12-26:

> lets start with the 23. one note here: given that we have 23 (or even mroe in future) sections of this report, we may need a way to
> "group" (kinda obvi here) or at l east search to select

R14 held this Epic until #6707 is built. On 2026-12-26 the maintainer asked for its waves up to DELIVER now; DELIVER still waits.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| M1 | One new report type beside Then & Now. The user adds, removes and orders its sections | Confirmed (R10) |
| M2 | One time range per report: a number of days back, ending today. The numbers are always current, nothing is frozen | Confirmed (R11) |
| M3 | A section is based on the time range only. No item types and no filter, so report and Metrics tab show the same numbers | Confirmed (2026-12-26) |
| M4 | A section can be any of the 23 large charts of the Metrics tab. The 14 small tiles are not offered. Flow Efficiency and Features being worked on are therefore not in a report | Confirmed (2026-12-26) |
| M5 | Sections are picked from groups with a search | Confirmed (2026-12-26); groups as on the Metrics tab are Proposed |
| M6 | A list of items **belongs to a chart** and shows the items behind it, so the chart is the filter. The user picks its columns from all fields Lighthouse knows of an item, additional fields included; orders by any picked column, ascending or descending; and shows all items or the first N. It starts with a sensible set | Confirmed (R3, R4; 2026-12-26). Changes R19, where a list was a section of its own |
| M15 | Blocked over time gets a list too: the items blocked today. The chart itself changes with it: on the Metrics tab it gets View Data with the same items | Confirmed (2026-12-26). Part of S4, since #6963 changes nothing a user sees |
| M16 | A section shows its chart, its list, or both. So a list can stand alone and be moved on its own, and one chart can be there twice with different lists | Confirmed (2026-12-26). A list as a section of its own that names its source was weighed and left, at least to get started |
| M17 | No limit by value (such as "at least 70% SLE risk") and no filter rules on a list. A list does not change what its chart shows | Proposed |
| M7 | Charts have settings: SLE line, percentile lines, outliers | Confirmed (R16) |
| M18 | What a reader can switch on a chart today is a setting of its section (which measure, horizon or named Cycle Time) | Asked for by the maintainer (2026-12-26); the list under "Which chart has which setting" was accepted with the design |
| M8 | ~~Percentiles the user adds are a setting of this report, not of Then & Now~~ Dropped, see V10 | Was confirmed (2026-12-26, V5 of #6707); the slice is Proposed |
| M9 | Ready-made templates: Daily, Are we predictable?, How are we doing? The user changes them freely. "When will it be done?" is left out, because it needs forecasts | Confirmed (2026-12-26) |
| M10 | The free version allows one report of this type per unit | Confirmed (R15) |
| M11 | Nothing shows a person unless the user picks an additional field that holds one | Confirmed (R4) |
| M12 | A list is printed in the PDF with its rows and columns, up to the count the user set | Confirmed (2026-12-26). #6707's "no item tables in the PDF" was about the detail behind a number |
| M13 | The report can be created for several units at once. The wizard then offers only the charts every picked unit has | Confirmed (2026-12-26), part of S5 |
| M14 | Five slices, in the order below | Confirmed (2026-12-26) |
| M19 | The Sections step lists only what is in the report, in its order. "Add sections" opens a picker with groups and a search. This replaces the two lists side by side | Confirmed (2026-12-28) |
| M20 | The step and its picker are the same for **every report type**, Then & Now and later ones included. They know no type: each type hands in its sections | Confirmed (2026-12-28). Replaces the checkboxes of Then & Now's step (V11 of #6707) |
| M21 | A section may carry a category; the step holds no list of categories. The picker groups only when the offered sections have at least two different ones, else it is a plain list | Asked for by the maintainer (2026-12-28) |

## Wave: DISCUSS / Sketch (new step "Sections" of the wizard)

```
Start from  ( ) Daily  (•) Are we predictable?  ( ) How are we doing?  ( ) Empty
Time range  [ 90 ] days back, ending today

In this report (3)                             [+ Add sections]
 1 Cycle Time Scatterplot              [settings] [^] [v] [x]
 2 Within SLE over time                [settings] [^] [v] [x]
 3 Throughput PBC                                 [^] [v] [x]
Name  [ Are we predictable? ]
```

"Add sections" opens the picker. It stays open until Done, so several sections can be added in one go:

```
[ search...                    ]
Flow Metrics (10)
  Work Item Aging                               [add]
  Cycle Time Scatterplot        in report       [add]
Predictability (10)
  ...
Features (3)
  ...
                                               [Done]
```

Settings of a section, here Work Item Aging:

```
[x] Show chart     [x] SLE line  [x] Percentiles 50 85  [ + add ]
[x] Show list
Columns   [x] Name [x] State [x] Age [x] SLE risk [ ] Blocked since [ ] Assignee ...
Order by  [ Age v ]  (•) Descending ( ) Ascending
Show      ( ) All  (•) First [ 5 ]
```

"Order by" offers the picked columns. SLE risk follows from the age, so ordering by either gives the same order apart from ties.

Reuses the order buttons and the settings of #6707's step. All names are the organisation's own words. The final sketch, with loading and
failure looks, comes in DESIGN.

## Wave: DISCUSS / Promises

| # | Promise |
|---|---|
| Q1 | A report shows its sections in the chosen order, each for the report's time range, with the numbers the Metrics tab shows for it |
| Q2 | Opened on a later day, the report covers the days up to that day |
| Q3 | The report says how current its data is (last update of the unit) |
| Q4 | A section that cannot be loaded says so; the others still show. The PDF is not made until every section has its data, and says which one failed |
| Q5 | A chart a unit's level does not have is not offered for it |
| Q6 | The search finds a section by its name in the organisation's words, in every group. Without a match it says so |
| Q7 | A report needs at least one section, and a section shows its chart, its list or both |
| Q8 | A list without items says so, and is not hidden |
| Q9 | A list that leaves out items the reader may not open says how many |
| Q10 | A section of a kind this version does not know is skipped and kept, as in #6707 |
| Q11 | In the free version a second report of this type on the same unit is refused as today |
| Q14 | Items without a value in the column a list is ordered by come last, in both directions |
| Q15 | A list shortened to N says how many items there are in all |
| Q12 | An additional field or named Cycle Time deleted since is left out of a list. A chart set to a deleted named Cycle Time says so. The report still opens |
| Q13 | Existing Then & Now reports do not change |

Q3, Q8, Q9, Q12, Q14 and Q15 were found by exploring and are Proposed.

**Exploration judgment:** no model run. Nothing here has order or concurrency of its own; two people editing is covered by the report's
existing check (#6707).

## Wave: DISCUSS / Slices (confirmed 2026-12-26)

| Slice | What the user can do | Size |
|---|---|---|
| **S1** (skeleton) | Create a metrics report on a unit: pick charts from the groups or by search, set the time range, order them, open it | L |
| **S2** | Export it as PDF, one section per landscape page | M |
| **S3** | Change what a chart shows: SLE line, percentile lines, outliers, percentiles of one's own, and what the chart's own selector offers | L |
| **S4** | Show the list of a chart's items, with columns, order and first N | M |
| **S5** | Start from Daily, Are we predictable? or How are we doing?, and create the report for several units at once | M |

ADO Stories: S1 #6997, S2 #6998, S3 #6999, S4 #7000, S5 #7001 (created 2026-12-26).

Export PDF is not offered for this type until S2. S5 comes last because Daily needs the lists of S4.

## Wave: DISCUSS / Not in this Epic

The small tiles; forecasts as sections; filters; a fixed past period (must stay possible, R11); full-screen presenting (#6687); sending
reports (#5882); templates users make and share (R13); copying a chart as a picture (R9); "needs attention" rules (R5).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. Creating and editing need write access on the unit, reading needs read access, as for every report |
| Lighthouse-Clients CLI / MCP | None. New things are offered over GraphQL only (G9 of Epic #6959), and the clients are to be removed or reworked |
| Website marketing surface | Yes: reports with one's own charts are worth a section on the page that shows reports, with one screenshot from `docs/assets/` |
| Context map (ADR-270) | Reports only. New terms: **Metrics report** and **Item list** (the items behind a chart, as part of its section). Charts come from Flow metrics in the browser. Whether the server's Reports module needs anything from Flow metrics is for DESIGN |
| UI surface (ADR-271) | The Reports tab of a unit, its wizard and the print page |
| Improvement backlog | Checked 2026-12-26: #6378 comes first and is in progress. #6380 leaves nothing in Reports. No other open item touches this |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-26)

Record: ADR-305 (what a metrics report stores, and what its print page may read). Builds on ADR-299 (sections) and ADR-304 (a chart
stands alone). Checked against #6707 as it stands in the main checkout on this day and against the design of #6963, not its code.

| # | Decision | Why |
|---|---|---|
| E1 | A new report type `metrics` beside `then-and-now`, on the server (`MetricsReportTemplate : IReportTemplate`) and in the wizard (`reportTypes`) | Both places are made for a second type |
| E2 | The report stores **what to show, never a number**: the days back, and its sections. The browser asks Flow metrics for the numbers, as the Metrics tab does | Report and tab show the same by construction (Q1). No second calculation on the server |
| E3 | The server owns the closed list of chart keys, list kinds, settings and columns, and which level has which chart. The browser owns how each is drawn | A wrong key is refused when saving. A test compares the two lists |
| E4 | A section has an id of its own, given by the server when it is saved for the first time. A removed section is gone; there is no hidden state. `Freeze` answers the payload **and** the shown ids, as `Edit` does already, because today the shown list is written straight from the request | The same chart can be there twice. Then & Now hides, because it has a fixed set |
| E5 | The time range is `{ "daysBack": 90 }`, from 1 to 3650, ending on the server's today | A fixed past period can later be another shape of the same member (R11) |
| E6 | A chart is drawn by the hook and body of #6963 in a frame of the report. Its settings are handed to it from outside; on the Metrics tab the same settings stay the chart's own | One chart, two hosts |
| E7 | A list shows the items its chart's hook already hands over (ADR-304 rule 3). The browser sorts and cuts them | List and chart cannot disagree, and nothing new is asked. SLE risk and the percentiles behind the age band are reads of their own, so a list that shows them is ready only when they are. The total for Q15 comes for free |
| E8 | The server holds the columns a list can have, per chart and level: ID, name, type, state, tags, those of the item dialog's catalogue, and `field:<id>` for an additional field. A column that can hold nothing for this chart is not offered: SLE risk only on the leaf level and for items in progress, age for items in progress, started items and those in progress on any day of the range (measured on its last day, as View Data does), blocked since only for Work Items, size and forecasts only for Features | The dialog's catalogue leaves out ID, name, type and state, which it always shows, and has no tags |
| E9 | Each column gets one pure function that gives its value to sort by and its text. The item dialog's columns use the same functions. Additional fields are stored as text: a column sorts as numbers when every value in the list is a number, as days when every value is a date, else as text in natural order. No value comes last in both directions | The dialog's own sorting puts empty dates first and needs the grid to look rows up |
| E10 | The names of the additional fields come from a new read on the unit, `itemFields` (id and name), open to whoever may read the unit | Today they are read from the connection's settings, which are for administrators |
| E11 | A list is drawn as a plain table, the same on screen and in the PDF. Not `DataGridBase` | The grid draws only the rows in view, so a print would miss some; and its sorting would fight the report's |
| E12 | The print page may also use the reads of the charts, of the names of parents of `itemFields`, of the unit that builds `ChartUnit` (`useChartUnit`, #6963) and of the blackout periods, and nothing that changes anything. In print every read asks anew, whatever is in the cache. It prints when every section is ready, else names the failed section and offers Retry. The time a print may take grows with the number of sections | Changes ADR-245 decisions 2 and 3, as ADR-300 did for notes. The hidden frame shares the app's cache, and charts do not ask on mounting (ADR-304 rule 7), so without this a print would never become ready |
| E13 | Charts are printed without animation, in the light theme, one section per page, landscape. In the hidden frame each report is drawn as wide as its own page, also when one PDF holds both types, since charts measure the space they are drawn in | A chart caught in mid-animation would be printed half drawn; one measured in portrait would be too narrow |
| E14 | Templates are lists of sections in the browser. Choosing one fills the draft; the report does not remember it | Users change them freely, and a later change of a template changes no report |
| E16 | Whether a type can be exported, and created for several units, is a property of the type. S1 registers `metrics` with both off, and leaves it out of what the several-units wizard is told; S2 and S5 switch them on | Today both follow from the type being known, and the several-units wizard fails on a type it does not know |
| E15 | For several units the wizard offers the charts and columns all picked levels have, and neither additional fields nor named Cycle Times | Those belong to a connection or to one unit; two units may have different ones |

### What is stored, by example

```json
{ "range": { "daysBack": 90 },
  "sections": [
    { "id": "s1", "kind": "chart",
      "settings": { "chart": "work-item-aging", "showChart": true, "sle": true, "percentiles": [50, 85, 92],
        "list": { "columns": ["name", "state", "workItemAge", "sleRisk", "field:12"],
                  "orderBy": "sleRisk", "direction": "descending", "first": 5 } } },
    { "id": "s2", "kind": "chart",
      "settings": { "chart": "blocked-over-time", "showChart": false,
        "list": { "columns": ["name", "blockedSince"], "orderBy": "blockedSince", "direction": "ascending" } } } ] }
```

No `list` means no list; no `first` means all. The kind `item-list` that ADR-299 sketched for this Epic is not needed.

The list of shown metrics (`ShownMetricKeysJson`) holds the section ids, as ADR-299 planned. No migration.

### On the wire (GraphQL)

- `NewReportInput` and `ReportEditInput` get `metrics: { daysBack, sections: [{ id, chart, showChart, sle, percentiles, outliers, list }] }`. A
  new section has no `id`. Beside `metrics` the inputs for Then & Now and the shown keys stay empty, else `invalid-request`.
- `Report` gets `metrics: { daysBack, from, to, sections }`, null for Then & Now, as `thenAndNow` is null here. The browser's answer type
  becomes a union by type; today it fails when `thenAndNow` is null.
- The report templates of a unit answer for `metrics` the charts of its level, each with its settings and its columns.
- `MetricsReportSections` is a class beside `ReportSections`. They share only the rule "skip and keep what is not known"; one class for both
  would mix numbers of a metric with settings of a chart.

### Which chart has a list

| List of | Charts |
|---|---|
| Finished items of the range | Cycle Time scatterplot, Throughput, their process behaviour charts, estimate against Cycle Time (those with an estimate) |
| Items in progress today | Work Item Aging |
| Items in progress on any day of the range | WIP over time, Total Work Item Age over time, their process behaviour charts |
| Started items | Arrivals and its process behaviour chart |
| Both | Cumulative Flow, work distribution |
| Features | Feature Size and its process behaviour chart |
| Items blocked today | Blocked over time (M15) |
| None | Load balance matrix, time per state, Predictability Score details, and percentiles, SLE share and process behaviour over time |

These are the items behind View Data today (`widgetViewData.ts`), apart from Blocked. "4 not shown" (Q9) is there where the read counts them,
which today is only Feature Size.
Blocked over time gets its View Data in S4 from the same hook, so tab and report show the same items (M15).

**Needed from #6963**: `FlowItem` carries tags and the additional field values by definition id; every read has a print mode that always asks;
chart bodies take their settings from outside (outliers are the chart's own state today). Noted there under "For Epic #6299".

### Parts

```text
 Reports tab, wizard, report page, print page        src/modules/reports
        │ stored report                 │ charts and lists
        ▼                               ▼
 POST /api/graphql                src/modules/flow-metrics     from #6963: hooks, bodies, reads
        │ Report.metrics                │
        ▼                               ▼
 MetricsReportTemplate   NEW      Unit.flowMetrics(from, to), Unit.flowMetricsOn(day)   unchanged
 MetricsReportSections   NEW      Unit.itemFields                                       NEW, S4
        ▼
 Reports table, unchanged
```

Existing code reused: the wizard frame and type step (which now offers two types), refusals, the concurrency check, the one-report rule
of the free version (it counts per type already), several-units creation, the PDF export with its hidden frame, `workItemColumns.tsx`.
Import rule: `reports` may import the public entry of `flow-metrics`, never the other way.

### Looks: loading, failure, empty

| Where | Loading | Failed | Nothing there |
|---|---|---|---|
| Names of additional fields | The column's place, with a spinner | "Could not load" in the header, never treated as a deleted field | A deleted field is left out |
| Report page | The frame of each section with its title and a spinner | "Could not load" with Retry, in that section only | The chart's own words for no data; a list says "No Work Items match" |
| Wizard, section step and picker | Spinner, as today | Message and Retry, as today | Step: "No sections yet". Search: "No section matches" |
| PDF | "Preparing", as today | Names the section, with Retry | As on the page |

A changed time range never shows the old numbers as if they were new: reads are keyed by range.

The report's header: name, unit, "Last 90 days, 28 Sep to 26 Dec 2026", "Data updated 26 Dec 2026, 09:14".

### Refusals

`no-section`, `section-shows-nothing` (neither chart nor list), `chart-has-no-list`, `unknown-chart`, `chart-not-on-this-level`, `unknown-column`, `order-by-column-not-shown`, `range-out-of-bounds`,
`percentile-out-of-bounds` (1 to 99), `count-out-of-bounds` (1 to 500). A stored value of a later version is never refused: it is skipped
when read and kept when edited (Q10).

The free version: the type step says that a unit already has its one report of a type. Today the limit is only shown up front when no type is
left, and would otherwise be refused at the end of the wizard.

### Which chart has which setting (S3)

Changed on 2026-12-29 by V10 to V14 below: no percentiles of the user's own, more settings, and no controls on the charts of a report.

| Setting | Charts |
|---|---|
| SLE line | Cycle Time scatterplot, Work Item Aging |
| Percentile lines, own ones included | Cycle Time scatterplot, Work Item Aging, Feature Size |
| Outliers shown or hidden | Cycle Time scatterplot |
| Which Cycle Time, named ones included | Cycle Time scatterplot, time per state |
| Work Item Age, or Cycle Time over 30, 60 or 90 days | Percentiles over time |
| 30, 60 or 90 days | Share within SLE over time |
| Which metric | Process behaviour over time |
| Percentile lines from Cycle Time or Work Item Age | Work Item Aging |
| Against Cycle Time, closed date or estimate | Feature Size |

On the wire this is one optional member `selection` per section, from a closed list per chart, or a named Cycle Time by id; else
`unknown-selection`. Left out: picking single items in time per state, because a report is always current and the items would grow old. For
several units no named Cycle Time is offered (E15). S3 checks the smaller switches of the other charts (legend chips, filter views) and
takes over those that change what is shown.

A percentile the user adds needs its value from the server, since the reads give a fixed set. S3 adds an optional argument with the wanted
percentiles to those three fields.

### Slices, with rigor (accepted 2026-12-26)

| Slice | Delivers | Rigor |
|---|---|---|
| **S1** | The shared Sections step with its picker, Then & Now moved onto it. Type `metrics`, stored form, days back, order, report page with all 23 charts | `thorough` |
| **S2** | PDF with every chart, ready rule, landscape pages | `thorough` |
| **S3** | Chart settings instead of the charts' own controls (V10 to V14) | `standard` |
| **S4** | Lists: columns, additional fields, order, first N; on screen and in the PDF | `standard` |
| **S5** | The three templates; several units at once | `standard` |

### Tests

- `MetricsReportSections` and the template at the service port, no host: every refusal, unknown values kept, an edit without sections.
- Sorting and cutting a list, and the ready rule of the print page: functions, `.test.ts`.
- One component test each for the section step, the report page with a failed section, and the list.
- Browser test: one path, demo data: create from a template, open it, see its charts. Existing report path extended, no new file.

**Slow tests of the area.** Host-starting Reports classes: `ReportsWireContractTest` stays, it is the wire contract. The slowest frontend
files (`ReportsPage.usageData`, `.removal`, `.combinedPdf`, the print page) are touched by S2 and S5: rules about readiness and picks that a
slice changes move to functions there. The exact list is measured again at the start of DELIVER, because #6707 changes these files now.

### Risks

| # | Risk | Answer |
|---|---|---|
| 1 | Landscape pages depend on the browser. A PDF of several reports mixes both directions, and the webview of the Mac and Linux apps may ignore the page direction | S2 starts with a trial in Chromium, Firefox and WebKit. If it fails, charts print in portrait at full width |
| 2 | A report with 23 charts asks for much at once | Shared reads (ADR-304). On screen, a section below the fold asks when it comes near; for print, all ask |
| 4 | Until S3, charts with a selector of their own show their default in a report. A named Cycle Time chosen for a section can be deleted later | The section's title says what is shown. After a deletion the section says that its Cycle Time no longer exists and never falls back to another one without a word (Q12) |
| 3 | #6707 or #6963 end up different from what is written here | Check before S1 |

### One Sections step for every report type (M19 to M21)

The rule is the maintainer's (2026-12-28). How each type fills it in is **Proposed** and goes through the sketches at the start of DELIVER.

The step and the picker get everything from the type (`ReportTypeDefinition`) and never ask which type it is:

| The type hands in | Metrics report | Then & Now |
|---|---|---|
| The sections it offers for this unit, each with its name and, if it has one, its category | The charts of the unit's level, with the categories of the Metrics tab, read from the same place as the tab reads them | Its five metrics, without a category, so a plain list |
| What a new report starts with | A template, or nothing | All five, as today |
| Whether a section can be there twice | Yes (M16), so "add" stays | No, so a section in the report cannot be added again |
| Why a section cannot be added, if so | None today | "Not captured for this report", when editing |
| The settings of a section | Chart and list settings, from S3 and S4 | Its numbers, beside the name as today |

- Categories come in the order in which the offered sections first name them. The number behind one is how many sections it offers.
- Whether to group is decided by what is offered, not by what the search finds, so headings do not come and go while typing. A category
  without a match is hidden.
- Where there are categories, sections without one come last, under "Other" (Proposed). "Other" counts as a category for the rule of two.
- An added section goes to the end. Up and down pass the sections in the report only.
- **Removing means something different when stored.** A metrics report drops the section (E4). Then & Now only hides it: its values, numbers and
  settings stay (ADR-299), and adding it brings them back. The type decides this, not the step. The stored form of Then & Now does not change,
  and an edit still sends hidden sections too.
- Existing Then & Now reports look the same (Q13). Only the wizard changes, for one unit and for several.
- S1 builds the step on Then & Now first, then adds the metrics report as the second type. A test runs the step with a made-up type, so it
  cannot depend on either.
- In S1 also: `docs/reports/thenandnow.md` (wizard and edit mode) and the screenshot `report_sections.png`.

## Wave: DEVOPS (2026-12-26)

No new process, setting, migration or external call. Rolling back: an older version lists a metrics report as a type it does not know, as
it does today for unknown types.

**Usage data**: no new event. "A report was created" and "A report was opened" get the new type `Metrics` as the next number of the
closed list, from S1. The sections of a metrics report are **not** sent at first (`reportSections` is left out for this type, since an unknown
section makes the server refuse the whole event; a test pins it): 23 charts would make a long list, and "is it used" is
answered without it. `docs/settings/usagedata.md` changes in S1.

## Wave: DESIGN / Sketches (to be approved at the start of DELIVER)

```
Are we predictable?   Team Gravity                          [Edit] [Export PDF]
Last 90 days, 28 Sep to 26 Dec 2026.  Data updated 26 Dec 2026, 09:14
┌ Work Item Aging ─────────────────────────────────────────────┐
│ (chart, both axes labelled, SLE line, percentile lines)       │
│ 5 of 23 Work Items, highest SLE risk first                    │
│ Name                 State         Age      SLE risk          │
│ GR-131 Import orders In Progress   31 days  100%              │
└───────────────────────────────────────────────────────────────┘
┌ Cycle Time scatterplot ──────────────────────────────────────┐
│ Could not load.  [Retry]                                      │
└───────────────────────────────────────────────────────────────┘
```

PDF: one landscape page per section with title, unit, range and day; a list that does not fit goes on with its header row repeated.
Reuses the charts as they are, the report header and the footer.

### Visualization checklist

| Item | Answer |
|---|---|
| The view's question and decision | The report's author sets it: each template is named after its question. A section keeps its chart's own title |
| Awkward data | Tiny, partial and outlier data are the charts' own answers, unchanged. New here: a list without items, a list where no item has a value to order by, a range longer than the history |
| Simplest form | N/A for charts, because none is new. A list is a plain table, no colours of its own |
| Title and axes | Titles use the organisation's words. Axes as on the Metrics tab, all labelled |
| Info popover | On screen each section keeps its chart's popover. Not in the PDF |
| Docs | `docs/reports` gets a page for the metrics report, including how to read a list ("5 of 23, highest SLE risk first") |
| Colour | The charts' own. SLE risk and age band in a list keep the look they have in the dialog, always with the number or word beside it |
| Bars from zero, dual axes | N/A, because no chart is changed |
| Uncertainty | N/A, because no forecast chart is offered. Forecast columns of Features keep their look |
| States | See "Looks". Too little data stays the chart's own message |
| Size | Phone: sections stack at full width, a list scrolls sideways inside its section. Dark mode as the charts; the PDF is always light |

## Wave: DESIGN / Review (2026-12-26)

Two rounds. The first found four blockers: the API and stored form (E4, "On the wire"), releasing S1 alone (E16), fresh data in print (E12,
E13) and missing columns (E8, E9). The second closed them and asked for small edits, which were applied as proposed and not reviewed again.
The charts' own selectors (M18) and the shared Sections step (M19 to M21) were added after the second round and have not been reviewed.

## Before DELIVER

The maintainer accepted the design, ADR-305 and the rigor per slice on 2026-12-26. DELIVER starts when #6707 and #6963 are done and the
maintainer says so. First: check the names in this file against the merged code, measure the slow tests again, and go through the sketches.

## Wave: DELIVER / Decisions (2026-12-29)

Wins over what stands above.

| # | Decision of the maintainer | When |
|---|---|---|
| V1 | The wizard of a metrics report has the steps Type, **Start**, Sections. Start holds the time range, and from S5 the choice "Start from" | 2026-12-29 |
| V2 | The settings of a section open under its row, one section at a time, not in a dialog | 2026-12-29 |
| V3 | The sketches below are approved | 2026-12-29 |
| V4 | AFK mode. Each slice ends with refactor, review and its own mutation run, is pushed on its own, and CI is watched beside the next slice | 2026-12-29 |
| V5 | **Templates are not a matter of the metrics report.** Any report type can offer them. No other type does yet; adding them later must need nothing but the type's own list | 2026-12-29 |
| V6 | **The PDF is portrait**, one page per section, the same page format as Then & Now. Replaces landscape in E13, the sketches and risk 1. A trial on 2026-12-29 showed that WebKit (Linux app) ignores the direction of a single page and shrinks the whole document to its widest section; Firefox and Chromium follow it. Portrait is the same everywhere and leaves room for a list under its chart; charts are about 19 cm wide instead of 27. The page still sets no paper size and no direction, so the reader can switch to landscape in the print dialog; a chart is then neither cut off nor split. We may come back to landscape later | 2026-12-29 |
| V7 | **Notes in the PDF are a setting of every report**, whatever its type: the metrics report offers "Include notes in the PDF" and "With author names" as Then & Now does, off at first. The shared step draws the choice above the name; no type hands it in | 2026-12-29 |
| V8 | No review window between the slices | 2026-12-29 |
| V9 | **One chart per page in the PDF stays.** Two per page, or a choice on export, is judged once the maintainer has seen the finished report | 2026-12-29 |
| V10 | **No percentiles of the user's own.** A section offers the regular ones only. Replaces M8 and "own ones included" in the table of settings; no new argument on the reads | 2026-12-29 |
| V11 | **A chart can be in the report several times, each with its own settings**, for example Process behaviour over time once per metric. The section's name says what tells them apart | 2026-12-29 |
| V12 | **More settings:** all or filtered throughput on Work Items Completed, Predictability Score and the throughput process behaviour chart (offered as on the Metrics tab: Premium, and a forecast filter on the unit); the WIP limit line of WIP over time; the trend line of the cumulative flow diagram; the background of Work Item Aging; To Do, Doing and Done of Feature Size | 2026-12-29 |
| V13 | **Item types are no setting for now**, perhaps later. Highlighting special causes is none either | 2026-12-29 |
| V14 | **What a chart shows comes from the report's settings alone.** On the report page the charts have no switches, selectors or clickable legends, on paper neither, so the PDF looks like the report. The Metrics tab keeps its controls. Comes with the settings (B1), so no choice is lost in between | 2026-12-29 |
| V15 | **Every section of a metrics report can have a title of the user's own.** Left empty, it is the chart's name (with what tells copies apart, V11), which follows a renamed term; a title of one's own stays as typed. It stands on the report page and in the PDF instead of the name. The step shows the chart's name beside it, so the editor still sees which chart it is. As long as a report's name may be | 2026-12-29 |
| V16 | **The three templates.** Daily (30 days): Work Item Aging with the SLE line and a list of the 5 items with the highest SLE risk, Blocked over time as a list only, longest blocked first, WIP over time, Work Items Completed. Are we predictable? (90 days): Cycle Time Scatterplot with the SLE line, Within SLE over time, the process behaviour charts of Throughput and Cycle Time, Predictability Score. How are we doing? (90 days): Work Items Completed, Arrivals, Cycle Time Scatterplot, **Cumulative Time per State (not Cumulative Flow)**, Total Work Item Age over time, Work Distribution, and above the leaf level the process behaviour chart of Feature Size | 2026-12-29 |
| V17 | **Two charts per page in the PDF**, instead of one (replaces that part of V6, V9 and E13; the PDF stays portrait). One chart left half of the sheet empty. Sections follow each other in the order of the report and move to the next page only when they do not fit whole, so two charts stand on an A4 or Letter page, and one when the reader turns the sheet. No choice on export. A section with a list takes the height its rows need, the list under its chart: a short one shares the page, a long one is the reader's own choice | 2026-12-29 |
| V18 | **The explanation below the Predictability Score is not printed in the PDF.** It stays on the screen; on paper its room goes to the chart. Work Item Aging is not flatter on paper than the Cycle Time Scatterplot | 2026-12-29 |
| V19 | **The names of the chart settings stay as built**: Filtered Throughput, WIP limit line, Trend line, Percentiles of, Horizon, Measure | 2026-12-30 |
| V20 | **The direction of a list is said in plain words**, not "Desc" and "Asc" (replaces those words in the sketch): numbers "Highest first" or "Lowest first", dates "Latest first" or "Earliest first", text "Z to A" or "A to Z", additional fields "High to low, Z to A" or "Low to high, A to Z". The same words as in the line above the table. The maintainer asked for other names or a tooltip; the wording is the host's | 2026-12-30 |
| V21 | **States and other words in a list are the user's own and can be of any length.** The table never cuts one in the middle while there is room, and never gets wider than the page | 2026-12-30 |
| V22 | **The third and last EXAMINE round is not run.** Two rounds found one wrong word in the product, for a long afternoon; the reviews, the tests and the trials of the examine command are taken instead. E15 (a later change of a template leaves reports alone) and E16 (a made-up report type with templates) are taken as covered by the automated tests | 2026-12-30 |

Decided by the host for the lists (B3, 2026-12-30), where the design was silent:

- In an edit, a `list` left out stays as it is stored, and `list: null` removes it.
- A list without columns is refused with `order-by-column-not-shown`: it is ordered by a column it does not show.
- A stored column that this version does not know stays stored when a changed list is saved. It goes only with the list.
- A new list of items in progress is ordered by age, highest first. SLE risk follows from the age, so the order is the same apart from ties.
- Columns with dates are ordered by the moment they name, not by their calendar day, so two items of one day keep the order in which they happened.
- A new list of Blocked over time starts with the longest blocked item first, as V16 has it, so it is ordered by the date ascending.
- The line above the table says "highest" or "lowest" for numbers, "latest" or "earliest" for dates, and "by Name, A to Z" or "Z to A" for text.
- A section that the server answers with neither chart nor list (its list is one of a later version) shows its chart.

What V5 means: a report type hands in its templates (a name, and the draft it starts with) in its definition, as it hands in its sections. "Start from" is one
shared control that knows no type. The wizard puts it on top of the first step after Type, whichever that is, and leaves it out for a
type without templates. A test runs it with a made-up type. In code a template needs a name of its own, because `templateKey` and `IReportTemplate`
already mean the report *type*.

**Decided by the host for several units (B4, 2026-12-30)**

- The wizard for several units asks for the units last, so while the sections are picked no unit is known. It offers the charts,
  settings and columns that every level has on which the user may create a report. With units on one level only, that is
  everything that level has. So no picked unit ever lacks a chart that was offered (M13, E15).
- What only one unit can answer is not offered there: named Cycle Times, additional fields, the axis Feature Size is drawn
  against, and Filtered Throughput. The controls that need a unit already leave themselves out without one; the list keeps
  its other columns.
- On the wire each type offered for several units says its charts per level role, beside the metric keys it already says so.
- A unit that holds its one free report cannot be refused in such a run, because creating for several units needs Premium
  and the limit holds only without it. What is promised is that one refused unit, for whatever reason, does not stop the
  others and is named with its reason.
- Blocked over time above the leaf level has no "Blocked since" column. In Daily its list is then the names, by name.

### Approved sketches

```
(v) Type ───────── (2) Start ───────── (3) Sections
 Start from   ( ) Daily   (•) Are we predictable?   ( ) How are we doing?   ( ) Empty        from S5
 Time range   [ 90 ] days back, ending today

(v) Type ───────── (v) Start ───────── (3) Sections
 Cycle Time Scatterplot                                   [settings] ↑ ↓ ✕
 ─────────────────────────────────────────────────────────────────────────
 Work Item Aging                                          [settings] ↑ ↓ ✕
   ┌ settings, opened under the row (S3, S4) ─────────────────────────┐
   │ [x] Show chart   [x] SLE line   Percentiles [x]50 [x]85 [+ add]  │
   │ [x] Show list    Columns [Name, State, Age, SLE risk        v]   │
   │                  Order by [SLE risk v] (•) Desc ( ) Asc          │
   │                  Show ( ) All (•) First [ 5 ]                    │
   └──────────────────────────────────────────────────────────────────┘
 [+ Add sections]          Empty: "No sections yet"
 Name [ Are we predictable?                                         ]

Then & Now, same step: no checkbox in front, a remove button at the end. The numbers stay beside the name.
 Cycle Time    [ ]95th [x]85th [ ]70th [x]50th                      ↑ ↓ ✕
 Throughput    [x]Total [x]Per day                                  ↑ ↓ ✕
 [+ Add sections]

Picker, a dialog that stays open until Done                Then & Now: a plain list, no groups
 [ Search sections...            ]
 Flow Metrics (10)
   Cycle Time Scatterplot      in report    [Add]
   Work Item Aging                          [Add]
 Predictability (10)  ...   Features (3)  ...
 No match: "No section matches"                          [Done]

Report page, sections at full width, one below the other
 Reports / Are we predictable?             [Export PDF] [Edit report] [Delete]
 Notes (0)                                                                  v
 Last 90 days, 1 Oct to 29 Dec 2026.  Data updated 29 Dec 2026, 09:14
 ┌ Work Item Aging ───────────────────────────────────────── (i) ┐
 │ chart     (loading: title and spinner)                         │
 │ 5 of 23 Work Items, highest SLE risk first                     │
 │ Name                  State         Age       SLE risk         │
 └────────────────────────────────────────────────────────────────┘
 ┌ Cycle Time Scatterplot ────────────────────────────────────────┐
 │ Could not load.  [Retry]                                       │
 └────────────────────────────────────────────────────────────────┘

PDF: one portrait page per section with title, unit, range and day. A long list goes on with its header row repeated.
```

### Two nwdes features (host's choice)

S1 is really two things a reviewer judges apart, and nwdes takes at most five slices.

| nwdes feature | Slice there | Delivers | Story | Rigor |
|---|---|---|---|---|
| `epic-6299-a-charts-in-a-report` | S1 (**A1**) | The shared Sections step with its picker, Then & Now moved onto it | #6997 | `thorough` |
| | S2 (**A2**) | The metrics report with all 23 charts: create and open | #6997 | `thorough` |
| | S4 (**A2b**) | Change a metrics report. Comes before S3 | #6997 | `thorough` |
| | S3 (**A3**) | Its PDF | #6998 | `thorough` |
| `epic-6299-b-settings-lists-templates` | S1 (**B1**) | Settings of Cycle Time Scatterplot, Work Item Aging and Feature Size; titles of one's own | #6999 | `standard` |
| | S2 (**B2**) | The settings of all other charts, filtered throughput included | #6999 | `standard` |
| | S3 (**B3**) | Lists | #7000 | `standard` |
| | S4 (**B4**) | Templates, several units at once | #7001 | `standard` |

Each slice is pushed on its own; #6997 is Resolved with A2b. A2 was cut in two after the design review: its more than 100 files were too many for one
review. Until A2b a metrics report has no Edit button.

### Slow tests of the area (CI run of 2026-12-29, 52415447692)

| Tests | Cost | Plan |
|---|---|---|
| `ReportsWireContractTest` (19), `ReportNotesWireContractTest` (14) | 14.5 s, 11.1 s | Stay: they are the REST wire contract, which this Epic does not touch |
| `ReportUsageEventsTests`, `BulkReportsUsageEventTests`, `ReportPdfExportUsageEventTests` (start a host) | on `HostUsersStillToMove` | A2 changes the type a usage event names: `ReportUsageEventsTests` moved off the host there. A3 did the same for `ReportPdfExportUsageEventTests`: 15 rows on a host (0.9 s, without the start of the host) are 4 rows without one (0.1 s), and the way to the collector is one more row of `ReportUsageEventsTests`. The rows about parts, order and numbers repeated `UsageDataEventShapesTests` and `BulkReportsUsageEventTests`. B4 does it for several units, and keeps the numbers of the names 0 to 20 |
| `BulkReportOwnerDeletedMidRunOnPostgresTests` | container | Stays: concurrency on Postgres. B4 checks whether a row can go |
| `ReportSectionsOverGraphQlTest` (22), other `...OverGraphQlTest` | 17.2 s and less, no host | New rows of this Epic go to the service port or a unit test; the schema is asked only for what only GraphQL can get wrong |
| `ReportsTab.test.tsx` 6.0 s, `ReportsTab.createWizard` 4.0 s, `ReportView.editWizard` 2.8 s | component | A1 moved the rules of the Sections step to functions: `editWizard` 3.0 to 1.9 s, `ReportSectionOrder` 1.1 to 0.6 s, `ReportSections` 1.1 to 0.7 s. `ReportsTab` and `createWizard` hold no rule of that step, so nothing moved out of them |
| `ReportView.exportPdf` 5.0 s, `.failures` 4.3 s, `ReportsTab.exportPdf` 4.7 s, `ReportPrintPage` 3.7 s, `ReportsPage.combinedPdf` 2.9 s | component | A3 moved the rules to functions and hooks (`exportOfferOf`, `useReportPdfExport`, `useTermsAskedForAgain`, `useOwnerName`, `usePrintOnce`, `useReportOpenedReporter`, and `printPageStateOf`, which had them already). Each file alone, before and after: `ReportView.exportPdf` 6.2 to 5.0 s (19 to 11 tests), `.failures` 6.0 to 4.3 s (10 to 4), `ReportsTab.exportPdf` 5.7 to 4.9 s (13 to 8), `ReportPrintPage` 5.1 to 4.3 s (26 to 9). About 3 s of each is loading the code. What stays needs a real frame, focus, the paper's look or the page's own wiring. `ReportsPage.combinedPdf` stays at 4.7 s (2 tests): it holds only wiring |
| `BulkReportWizard` 4.7 s, `.ownerLimits` 3.9 s, `.upperUnits` 3.8 s, `ReportsPage.usageData` 4.0 s, `.removal` 4.2 s | component | B4 moves what it touches of the first three. The last two are touched by no slice |
