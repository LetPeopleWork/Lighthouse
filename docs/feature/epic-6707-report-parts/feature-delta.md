# Feature Delta: epic-6707-report-parts

**ADO**: Epic #6707 *Choose what a report shows*, first of three under Initiative #6935. Discovery, comparison of
directions and the maintainer's decisions R1 to R20: `docs/feature/initiative-6935-reports-from-parts/`.

**Waves**: DISCUSS (2026-12-23), reviewed once: conditionally approved, all findings worked in. DESIGN (2026-12-23): reviewed once,
conditionally approved, all findings worked in. DEVOPS (2026-12-23): done. Checked against GraphQL (2026-12-26). DELIVER started 2026-12-26.

**One line**: a Then & Now report is made of sections. Its creator chooses which numbers each section shows, in which order the
sections come, and whether the notes are printed.

**Job**: `job-flow-coach-put-together-the-report-a-reader-needs`. Persona: `flow-coach`, also `delivery-lead-rte`.

## Wave: DISCUSS / Request (maintainer, 2026-12-23, verbatim)

> one thought: even the now and then has already different "parts", the parts are what we can toggle on and off, and in future (epic 6707) may also more specifically configure.

> it's important that the concept exists as we need to be able to store this.

> we could use to build the "parts" and the "part-settings" already based off the existing then-and-now reports. I th ink this adds value, and givese us runway, could also be released independently if needed.

> the sketch in general works for me, seems reasoanble. notes with the author names, with an option to leave the names out?

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| P1 | The metrics of a Then & Now report are its sections. Each section has its own settings and a place in the order | Confirmed (R2, R12, R14) |
| P2 | Cycle Time, Throughput, WIP and Work Item Age let the user choose which of their numbers are shown | Confirmed (sketch) |
| P3 | Existing reports look the same until someone changes their sections. Editing something else, such as the name, changes no section | Confirmed (sketch) |
| P4 | A shown section shows at least one number | Confirmed (sketch) |
| P5 | Arrivals has no choice of numbers at first: its panel reads as a whole, started against finished | Confirmed (sketch); **replaced 2026-12-26 evening** by V10 |
| P6 | Sections move with "move up" and "move down" | Confirmed (R10, sketch) |
| P7 | Notes can be printed. Author names are printed too, and can be left out | Confirmed |
| P8 | No items behind a number and no last-day comparison | Confirmed (R19, R20) |
| P9 | New reports start with two numbers per metric: Cycle Time 85th and 50th; Throughput total and per day; WIP and Work Item Age median and max | Confirmed |
| P10 | The header's "Improved" and "Got worse" judge only the numbers that are shown, so header and panels never disagree | Confirmed |
| P12 | The header warns when a hidden number of a shown metric got worse. Hidden numbers that did not get worse are not mentioned: a line on nearly every report would be noise | Confirmed (2026-12-23, replaces the earlier "information by default") |
| P13 | The warning is a visible line of text, never a tooltip, and reads the same on screen and in the PDF; its icon only supports the text. It names the metric and the number ("Not shown, but got worse: WIP (Average)"). A metric that is switched off as a whole is not mentioned, as today | Confirmed; the wording is Proposed |
| P14 | No link from the PDF back to Lighthouse for now. Maybe later as an option, since it needs a hosted instance | Confirmed (2026-12-23) |
| P15 | Usage data: the event "A report was created" also says which sections the report shows. No event for changed sections | Confirmed (2026-12-23) |
| P11 | Whether notes are printed, and with names, is saved with the report. Off for existing and for new reports. Once notes are on, names are on until switched off | Confirmed |

## Wave: DISCUSS / Sketch (the wizard's existing metrics step)

```
Sections
[x] Cycle Time       [ ] 95th [x] 85th [ ] 70th [x] 50th       [up][down]
[x] Throughput       [x] Total [x] Per day                     [up][down]
[x] WIP              [ ] Average [x] Median [ ] Min [x] Max    [up][down]
[ ] Work Item Age                                              [up][down]
[x] Arrivals                                                   [up][down]

[x] Include notes in the PDF
    [x] With author names
Name  [ Then & Now, 90 days to 23 Dec 2026 ]
```

Reuses the step's checkboxes. The same step serves creating one report, creating for several units, and
editing.

## Wave: DISCUSS / Stories

### Story 1 (#6956): Choose which numbers each metric of a report shows

As a flow coach I choose the numbers a report shows per metric, so its reader sees the ones that matter.

- Given a report with Cycle Time, when I keep only the 85th and 50th percentile, then its panel, its change column and its
  PDF show those two and nothing else.
- Given a report made before this change, when I open or print it, then it shows every number it showed before.
- Given a report made before this change, when I rename it and save, then it still shows all its numbers, in today's order,
  without notes in the PDF.
- Given a shown metric, when I untick its last number, then I cannot save and the step says why.
- Given a hidden number, when I tick it again later, then its Then value is still there, because hiding never deletes it.
- Given I create a new report, then each metric starts with two numbers (P9).
- Given I create reports for several units, then each gets the same choice.
- Given hidden numbers and none of them got worse, then the header says nothing about them.
- Given a hidden number that got worse, then the header carries a warning that names the metric and the number, on screen and in the PDF.
- Given no number can be compared, so the header shows only a dash, then the warning about a hidden number is still there.
- Given Throughput is hidden or shows only one number, then the header still says how many items closed, and Arrivals still
  shows Throughput per day. Both are context of their own, not a hidden number.
- Given someone else changed the report since I opened it, then my save is refused as today and nothing of theirs is lost.
- Given a report saved by a later version with a number this one does not know, then the report opens without it.
- Given a reader without write access, then they see the chosen numbers and no control to change them.

This is the first end-to-end slice: it brings the section, its settings and where they are stored.

### Story 2 (#6957): Put the sections of a report in the order I want

As a flow coach I move the sections up and down, so the report starts with what the meeting is about.

- Given a report, when I move WIP above Cycle Time and save, then the report and its PDF use that order. The header keeps its groups
  (Improved, Got worse, ...) and uses the order within each.
- Given the first section, then it cannot move up; given the last, it cannot move down.
- Given I use only the keyboard or a screen reader, then I can move a section and hear where it is now.
- Given a report made before this change, then it keeps today's order until someone changes it.
- Given a hidden section, when I show it again, then it returns to its place.
- Given I create reports for several units, then each gets the order I set.

Depends on Story 1.

### Story 3 (#6958): Print the notes of a report in its PDF

As a flow coach I add the notes to the PDF, so a reader outside Lighthouse gets the context with the numbers.

- Given "Include notes in the PDF" is on, when I export the report, then its notes follow the sections, each with its date and
  its author's name.
- Given "With author names" is off, then the notes carry their date and no name.
- Given the option is off, or the report has no notes, then the PDF prints nothing about notes.
- Given I export several reports as one PDF, then each report follows its own setting and its notes stay with it.
- Given the notes cannot be loaded, then no PDF without them is printed; the export says that it failed. In a PDF of several
  reports the whole PDF fails and names the report, as today when a report cannot be read.
- Given a note without a known author, then it is printed with its date only.
- Given I create reports for several units, then each gets the notes options I set.

Replaces the decision of Story #6564 to leave notes out of the PDF. Independent of Stories 1 and 2 apart from the shared step.

## Wave: DISCUSS / What DESIGN must check (R18)

Then & Now is the easy case: every metric appears once and all settings are alike. The stored form of a section must also hold,
on paper, one report with **a chart** (show the SLE line, show percentile lines, show outliers) and **two item lists**
(oldest ten; blocked), in a chosen order. So a section cannot be known by its metric name alone, and settings differ by kind of
section. Build only what Then & Now needs.

Also for DESIGN:
- **A missing setting means "all numbers, today's order, no notes".** New reports get two numbers, so their settings are
  written out when they are created, never derived later.
- An edit that does not mention the settings keeps the stored ones (an open older tab, an older client).
- Two people editing: the report's existing concurrency check must also cover section settings, order and the notes option,
  wherever they are stored.
- Expand-only: today's list of shown metrics stays readable, and an older version must still open the report.
- The print page may read only the report and its unit's name (ADR-245 decision 2). Notes need one more read.
- The header reads a metric's lines from the panel definition (`ThenAndNowSummary.tsx`); it needs the chosen numbers.

## Wave: DISCUSS / Not in this Epic

Items behind a number and item lists, charts, templates, the same section twice, a new report type (#6299); live mode (#6687);
last-day values; a link from the PDF back to Lighthouse (P14).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. Changing sections and the notes option is editing the report: write access on its unit, as today. Reading and exporting stay with read access. Whoever can export can already read the notes on screen |
| Lighthouse-Clients CLI / MCP | The report answer grows by the sections and their settings. Additive, so existing clients keep working. No client work: the clients are to be removed or reworked (maintainer, 2026-12-22) |
| Website marketing surface | N/A for now, because this refines an existing report. Revisit with #6299 |
| Context map (ADR-270) | Touches Reports only. New term: **Report section**, one block of a report with its own settings and place. No new edge and no domain event |
| UI surface (ADR-271) | The Reports tab of a unit and the wizard, already in their target place |
| Improvement backlog | Checked 2026-12-23 across Epics #6508, #6509, #6713 and #6808 by title. No open item needs to come first; #6715 (closed sets of values become enums) touches the same kind of code and can follow |

## Wave: DESIGN / Decisions (2026-12-23, accepted 2026-12-26 with the corrections under "Before DELIVER")

Records: ADR-299 (how sections are stored), ADR-300 (the print page may read the notes).

| # | Decision | Why |
|---|---|---|
| D1 | `sections` and `notesInPdf` are two new optional members of the report's payload. No migration | Payload members are only ever added (ADR-219); every released version keeps members it does not know |
| D2 | A section has `id`, `kind` and `settings`; its place in the list is its place in the report | Holds #6299 on paper: two item lists differ by id |
| D3 | The existing list of shown metrics keeps deciding what is shown. A section never says so itself | No fact is stored twice, so a rollback cannot leave a contradiction |
| D4 | Hidden sections stay in the list and keep their place there | Story 2: a hidden section returns to its place |
| D5 | The server answers with the complete sections; the browser holds no default rule | One owner of the rule: `ReportSections` in the Reports domain |
| D6 | An edit that names no sections, or no notes choice, keeps the stored ones. The wizard sends each only when the user changed it. When it sends sections, it sends **all of them, hidden ones too, in order** | A rename leaves an old report as it is (P3); a section left out would move to the end |
| D7 | A section, number, notes value or shown metric from a later version is skipped and kept. Both new members are stored as raw JSON, so no later shape can stop a report from opening. A number the report never captured is shown as "Not captured for this report" | Two different unknowns |
| D8 | The warning about hidden numbers is worked out in the browser, beside the function that sorts metrics into "Improved" and "Got worse" | Comparison, rounding and direction of good live only there |
| D9 | The warning is a line of its own under the three columns of the header, not part of the Change column | The dash for "nothing can be compared" cannot swallow it; screen and PDF draw the same component |
| D10 | One function gives the shown sections in order, each with its shown and hidden lines. Panels and header both use it | They cannot disagree (P10) |
| D11 | The print page reads the notes only when the report says they are printed, and prints only notes that arrived after the export started. Failed or late notes count as a failed report, and Retry reads them again | Never a PDF without them or with old ones; a PDF of several reports names only failed reports (Story 3) |
| D12 | `without-names` leaves the names out when drawing. They still reach the browser of somebody who can read them on screen anyway | The PDF holds none; the server would protect nobody |
| D13 | The print page's two old reads for a unit's name become one read by level and unit, in a commit of its own at the start of Story 3 | It is still split in two today; a level-based read exists |

**What a section's settings look like, by example**: see ADR-299, cases (a) an old report, (b) a new one, (c) #6299 on paper.

### Refusals

A shown metric without a number, an unknown number, an unknown section, a section named twice: `no-number-shown`,
`unknown-number`, `unknown-section`, `duplicate-section`, answered like the existing refusals. The first one is also caught in
the step. The existing check of the report's version covers sections, order and notes, since all are on the same row.

### Words of the warning

"Not shown, but got worse: WIP (Average), Cycle Time (95th, 70th)"

Metric names are the organisation's own words, as in the panel titles. Arrivals never appears in it. A number with no Then or
no Now cannot have got worse. The same words for a number are used in the step, the panel and the warning; Throughput's
"total" and "per day" get a capital letter for that. When no hidden number got worse, there is no line and no empty row.

## Wave: DESIGN / Sketches

**The step** (create, create for several units, edit). Extends the existing metrics step. The up and down buttons are those
of the parent sources list, `ParentSourcesList`.

```
Sections
[x] WIP              [ ] Average [x] Median [ ] Min [x] Max    [^][v]
[x] Cycle Time       [ ] 95th [x] 85th [ ] 70th [x] 50th       [^][v]
[x] Throughput       [ ] Total [ ] Per day                     [^][v]
      ! Choose at least one number
[ ] Work Item Age                                              [^][v]
[x] Arrivals                                                   [^][v]

[x] Include notes in the PDF
    [x] With author names
Name  [ Then & Now, 90 days to 23 Dec 2026 ]                   [Save] (off)
```

- Numbers show only for a ticked metric. Unticking and ticking again brings the same numbers back.
- On a narrow screen the numbers wrap below the metric's name; the buttons stay at the right.
- Keyboard: Tab reaches every control. Focus stays on the button after a move. At the end of the list focus goes to the
  row's other button, as `ParentSourcesList` does.
- Screen reader: buttons are named "Move WIP up"; the numbers of a metric are a group named after it; after a move a polite
  message says "WIP is now 1 of 5". "Choose at least one number" is tied to its group, so it is read with it.
- Number not captured in an old report: its box can be ticked and the panel says "Not captured for this report". A whole
  metric not captured stays disabled, as today.
- Loading and failure: the step asks for nothing itself. The wizard's existing looks for its templates and for the report
  being edited stay. A refused save shows the existing message; nothing entered is lost.

**The header, with a hidden number that got worse**

```
+-------------------------------------------------------------------+
| THEN                 | NOW                 | CHANGE               |
| 1 Jul - 28 Sep       | 25 Sep - 23 Dec     | v Improved: WIP      |
| 90 days              | 90 days             | x Got worse: Thro... |
| 41 Work Items closed | 38 Work Items closed|                      |
|-------------------------------------------------------------------|
| /!\ Not shown, but got worse: WIP (Average), Cycle Time (95th)    |
+-------------------------------------------------------------------+
```

The row is also there when the Change column holds only a dash. Without a hidden number that got worse, the header looks as
today.

The icon is drawn, not typed (ADR-246), and a screen reader skips it. The words carry the
meaning, so a black and white print keeps it.

**Notes in the PDF**, after the last panel

```
Notes
-----
Two people joined in October, so WIP went up on purpose.
2026-12-20 · Ann Example · edited 2026-12-21

We changed how we size Work Items.
2026-12-02
```

Newest first, line breaks kept, a note is not split across pages when it fits on one. Without names: "2026-12-20 · edited
2026-12-21". No notes: nothing is printed.

- Loading: the existing "Preparing the PDF" look and spinner on the button.
- Failure: the existing "This report couldn't be loaded, so no PDF was made." with Retry. For several reports it names the
  report.

### Visualization checklist

| Question | Answer |
|---|---|
| Does the reader know what they do not see? | When it matters: a hidden number that got worse is named, on paper too. Other hidden numbers are not mentioned (P12) |
| Colour alone carries no meaning | Words and icon carry it |
| Comparison and direction | Unchanged; one owner for direction of good |
| Units and labels | Panels keep them; the same word per number everywhere |
| New chart or axis | None |

## Wave: DESIGN / Reuse and boundaries

Reports module only. No new edge, no domain event, no new permission.

| Piece | Decision | Reason |
|---|---|---|
| `ReportSections` (`Modules/Reports/Domain`) | CREATE_NEW | Owns reading, starting sections, checking and keeping the unknown. Nothing owns this today; in the template it would be domain rules in the application layer |
| `ReportSection`, notes choice, offered section (`Models/Reports`) | CREATE_NEW | Answered and asked shapes sit with the other report records |
| `ThenAndNowPayload` | EXTEND | Two optional members, held as raw JSON |
| `ThenAndNowTemplate`, `IReportTemplate` | EXTEND | Asks `ReportSections`; still edits the JSON tree. An edit hands back the shown list to store beside the payload |
| `ReportRefusalCodes` | EXTEND | Four new codes |
| `IReportMetric` and the five metrics | EXTEND | Each says which numbers it offers and which a new report starts with; Arrivals none |
| `NewReport`, `ReportEdit`, `ReportRead`, `ReportTemplateMetricRead`, `ReportCreationTemplate`, request types | EXTEND | Optional or added members only. The creation options split metric keys by an old owner kind; the numbers go in a list beside it that is not split |
| `ReportCommands` | EXTEND | Stores the shown list the template hands back instead of the one it was sent |
| `ReportQueries`, bulk commands | REUSE | They pass the request to the template already |
| `UnitReportsController`, `ReportsControllerBase`, `ReportsController` | EXTEND the base | The two older controllers that are still split inherit it and need no line of their own |
| `ReportRepository`, table, migration | REUSE | No change |
| `models/Reports/Report.ts`, `ReportsAcrossOwners.ts` | EXTEND | Types and schemas. The schema drops members it does not name, so the new ones must be in it |
| `reportTypes.ts` | EXTEND | `isComplete`: each shown metric has a number. The offered numbers also reach the wizard for several units |
| `reportRefusalCopy.ts` | EXTEND | A sentence for each new code |
| `reportPanelRegistry.ts`, panels, `changeSummary.ts` | EXTEND | Panels get their lines handed in instead of a fixed list; the hidden numbers function goes beside `summariseChange` |
| `ThenAndNowSummary.tsx` | EXTEND | The warning's row |
| `MetricsAndNameStep.tsx`, `thenAndNowDraft.ts` | EXTEND | Same step in all three wizards; a section's row becomes a component of its own |
| Move buttons | REUSE the pattern of `ParentSourcesList` | That row is tied to parent sources. Take out a shared pair of buttons with its focus rule, used by both; no second copy |
| `printReadPort.ts`, `reportPrintRoutes.tsx` (builds the port) | REPLACE two reads by `getUnit`, then EXTEND by `getNotes` | D13, ADR-300 |
| `printPageState.ts`, `ReportPrintContent.tsx`, `ReportPrintDocument.tsx`, `ReportPrintBundle.tsx` | EXTEND | One more input; the notes after the last section |
| `bylineOf` | EXTEND | With or without the name |

**Architecture tests touched**: `ReportsMembership.cs` and the layer list in `ReportsModuleBoundariesArchUnitTest.cs` (new
types), `printReadPort.test.ts`, `reportPrint.enforcement.test.ts`, the committed `openapi/v1.json`. No list of allowed
edges grows.

**Prefactoring, each its own commit before the behaviour**: Story 1: panels take their lines as an input; the records Story 1
changes move out of `ReportReadModels.cs` into files of their own (that file holds many types); `ReportWindow` and
`CapturedValue` move out of `ThenAndNowPayload.cs`, which holds three records, keeping their namespace. `IReportCommands.cs`
and `IReportTemplate.cs` keep their record beside the port, as the membership test expects of a port file. The request files
keep their small nested request class: it is part of that one request. Story 2: the shared move buttons. Story 3: `getUnit`.

**Tests that start a host** (times from CI run 51261936979, 2026-12-23):

| Class | Time | Plan |
|---|---|---|
| `ReportsWireContractTest` | 14.1 s, 19 tests | Stays: a wire contract. Gets one row in Story 1 |
| `ReportNotesWireContractTest` | 10.4 s, 14 tests | Stays: a wire contract. Not touched |
| `BulkReportOwnerDeletedMidRunOnPostgresTests` | 8.3 s, 1 test | Stays: needs the real database for a unit deleted during the run. On `HostUsersStillToMove` |
| `BulkReportsUsageEventTests` | 4.8 s, 24 tests | Bulk creation sends the created event too: rows Story 1 touches move down |
| `ReportUsageEventsTests` | 4.3 s, 25 tests | Story 1 changes the created event (P15): the rows it touches move down |
| `ReportPdfExportUsageEventTests` | 2.8 s, 15 tests | Look at it in Story 3, which changes the export; move it down there if that Story changes what it checks |

The scenarios for reports already run at the service port. New ones do too.

## Wave: DESIGN / Slices

One nwdes feature, three slices, one per Story, in this order.

| Slice | What a user gets | Driving port of the oracle | What proves it |
|---|---|---|---|
| 1, #6956 | Choose the numbers per metric; the header's warning | Backend: `IReportCommands`, `IReportQueries`, `IReportBulkCommands`. Frontend: `MetricsAndNameStep`, `ThenAndNowSummary`, the sections functions | Port: create writes the starting sections; bulk gives each unit the same; a row from a "later version", edited by name and shown list only, opens and keeps its unknown shown metric, section and number; rows with another shape open; a stale save with sections is refused. Generated: the three laws of ADR-299. Functions: a table for the warning (nothing hidden, hidden but not worse, hidden and worse, nothing comparable); in `thenAndNowDraft.test.ts`, untouched sections are not sent, and changed ones are sent whole, hidden ones included. One render each of step, header and panel; the step's one finds the numbers by their group's name and "Choose at least one number" as that group's description. One row in the wire contract |
| 2, #6957 | Move sections up and down | Frontend: `MetricsAndNameStep`, the sections functions | Order in panels and header; edges; focus and the spoken place; in `thenAndNowDraft.test.ts`, a move sends every section in the new order, hidden ones in their place. The server already keeps the order from slice 1; one port row for hide, show, same place, shown to fail by a deliberate break |
| 3, #6958 | Notes in the PDF | Frontend: the ready function, `ReportPrintContent`, `ReportPrintBundle`. Backend: `IReportCommands`, `IReportQueries` | Table: notes not wanted; wanted and loading, only an old answer, an old answer and an error, late, in. Page: old notes in the cache are never drawn; Retry reads the notes again; not asked for when off; names left out. Several reports, each with its own setting, and one whose notes fail is named. Port rows: the choice is stored and given to each unit in bulk; the slice 1 row from a "later version" gains an unknown notes value, which reads as none and is kept |

New backend scenarios go to `Tests/Acceptance/ReportSections/`. No new host, container or E2E test.

**Rigor** (V2)

| Slice | Profile | Why |
|---|---|---|
| 1 | thorough | A stored form that later work builds on, and the header's judgement |
| 2 | standard | Small, mostly screen work on a form that exists |
| 3 | thorough | A mistake in when the notes count as in prints a wrong PDF that nobody notices |

### Formal models

One claim was modelled in Quint: **an edit by this version loses nothing a later version wrote, and every section is there once**. Two versions
change the same stored data one after the other, and that is easy to get wrong. The model has edits with and without sections,
edits by an already released version, two known sections and one unknown one. After the review it also covers the shown list and
unchanged numbers. `quint run` (5000 runs of 6 steps) and `quint verify` (all states up to 3 steps) found no violation of
its seven rules. Each rule failed when the behaviour it guards was taken out. The model covers the rule, not
the code, and is not kept in the repository; the tests of slice 1 carry the same rules.

| Claim | Model? |
|---|---|
| Two people editing | No: one row and one existing version check, unchanged |
| What the header says | No: a function of one answer, nothing shared and no steps; a table covers it |
| The PDF waits for the notes | No: the page looks at its inputs each time, with no memory between looks; the table covers every combination |

## Wave: DESIGN / Questions answered by the maintainer (2026-12-23)

| Question | Answer |
|---|---|
| A link from the PDF back to Lighthouse? | Not now (P14) |
| An information line on nearly every new report? | No, only the warning (P12) |

## Wave: DEVOPS (2026-12-23)

**Platform risk: none.** No migration, no new setting, no new external call, no change to deployment, CI or recovery. Going
back to an older version is covered in ADR-299.

**Usage data (P15).** The question it answers: how often is each section used?

- The existing event `ReportCreated` also carries the sections the report shows when it is created. No new event name.
- Each section is one word from a closed list of usage data's own: `Wip`, `CycleTime`, `WorkItemAge`, `Throughput`, `Arrivals`.
  #6299 adds its words for charts and item lists to the end.
- Never which numbers of a section, never their order, never the notes choice, the report's name or its unit.
- The server refuses a word it does not know, a word named twice, and the list on any other event. A created event without
  the list still counts, because a browser opened before the update does not send it.
- In bulk creation every report made sends its own created event, as today, each with its sections.
- **Limit**: there is no event for editing a report, and none is added. Sections switched on or off later are not seen.

**Built in Story 1 (#6956)**, for single and bulk creation. It touches `UsageDataEventShapes`, `UsageDataEventReported`,
`UsageDataEventBatchDto`, `UsageDataController`, `PostHogUsageDataPublisher`, and in the browser `usageDataReporter.ts`,
`usageDataBuffer.ts`, `UsageDataEvent.ts`, `ReportWizard.tsx` and `useBulkReportCreation.ts`. This is the first field that
holds a list; check in that Story that PostHog can count its words one by one. The same Story updates
`docs/settings/usagedata.md`: the row "A report was created" and the table of fields.

**Next: DELIVER**, only when the maintainer says so. What was settled before it is below.

## Before DELIVER: checked against GraphQL, decided by the maintainer (2026-12-26)

Checked against `main` at `4bd54e635`: the code Story #6970 shipped, accepted by its last review and EXAMINE. **The
design holds.** The stored form, the rules, the warning, the notes, usage data and the three slices stay as they are.

**DELIVER starts when the maintainer says so.** Story #6970, which had to come first, is on `origin/main` (2026-12-26).

**Decisions of the maintainer**

| # | Decision |
|---|---|
| V1 | The sketches of the step, the header's warning and the notes in the PDF are approved as drawn under "DESIGN / Sketches" |
| V2 | Rigor: slice 1 `thorough`, slice 2 `standard`, slice 3 `thorough` |
| V3 | ADR-299 and ADR-300 are accepted, with the corrections below |
| V4 | A part of a report is called a **section**, on screen, in the code, in the stored data and in the glossary. "Parts" was too vague. The wizard's step "Metrics & name" becomes **"Sections"**; the name field stays on it. This file's folder and the Initiative's papers keep the old word |
| V5 | A section's settings are only ticked numbers now, but other kinds of setting may come, for example a percentile the user adds. Build nothing for it now, and close no door: see "Room for other settings" |

**Corrections. Where the sections above say something else, this table wins**

| Topic | The design said | Now |
|---|---|---|
| Where the new fields are | In the REST answer and in `openapi/v1.json` | In the GraphQL schema only (`Lighthouse.Frontend/schema.graphql`). A section's settings are a type per kind of section |
| `ReportRead` | EXTEND | REST sends this record as it is, so a member added to it would show up there. The sections and the notes choice reach GraphQL another way; the design record of slice 1 says how |
| `ReportSection`, notes choice, offered section | `Models/Reports` | `Modules/Reports/Domain`, as Story #6970 found (its X7). `Models` may not reach into a module, so no record that stays in `Models/Reports` can hold them |
| Controllers and REST request types | EXTEND | Not touched. A report created over REST gets the starting numbers; an edit over REST names no sections, so the stored ones stay (D6) |
| GraphQL adapter | Not there yet | EXTEND `ReportDetails`, `NewReportInput`, `ReportEditInput`, `ReportTemplateMetricDetails`, `ReportCreationTemplateDetails`, `ReportChangeFields` |
| The four refusals | `ReportRefusalCodes`, `reportRefusalCopy.ts` | Also members of `ReportRefusalReason`, and entries in `reportRefusalFailure.ts` |
| Frontend types and schemas | `models/Reports/*.ts` with schemas | `src/modules/reports/models/`. The schemas are gone: a new field goes into `reportContentFragment.ts` and `reportAnswers.ts`; what can be chosen goes into `reportChangeDocuments.ts` and `reportsAcrossUnitsDocuments.ts` |
| The header's lines | `ThenAndNowSummary.tsx`, `changeSummary.ts` | Also `unit/summaryLines.ts`, which now sorts out which lines are judged |
| `bylineOf` | In the notes component | In `unit/reportNoteByline.ts`, which print code may import |
| `getNotes` of the print page | A new read | `ReportsApi.getNotes` exists. Its cache key is in `useReportNotes.ts`, which print code may not import, so the key moves out first |
| Row in `ReportsWireContractTest` | One row in slice 1 | None. The schema test in process covers the new fields |
| Tests that start a host | Six classes | Still there; the plan for each stays |

**What V4 changes in the wizard**: `MetricsAndNameStep` becomes `SectionsStep`. "Choose at least one metric" becomes "Choose at least
one section", in the step and in `reportRefusalCopy.ts`; the refusal code `no-metric-shown` keeps its name. `docs/reports/thenandnow.md`
names the step twice.

**Room for other settings (V5)**

- **Stored form**: fits as it is. `settings` is an object, and `numbers` is one member of it. A later setting is a member beside it,
  and an edit by a version that does not know it keeps it (ADR-299, rule 7).
- **GraphQL**: the ticked numbers sit inside a settings type, in the answer and in the input, never directly on the section. A later
  setting is then one more optional field and breaks nothing.
- **Wizard**: the row of a section owns the tick, the name and the move buttons. What is set inside it is a component of its own, so a
  later setting does not touch the row.
- **Percentiles the user adds** are meant for the metrics report (#6299), not for Then & Now (maintainer, 2026-12-26). That report
  freezes nothing, so any percentile can be worked out. Then & Now keeps its four, because Then is frozen with only those.

## Wave: DELIVER / Maintainer decisions (2026-12-26)

| # | Decision |
|---|---|
| V6 | DELIVER runs in AFK mode, in the main checkout, as one nwdes feature with three slices |
| V7 | Each slice ends with refactoring, review and its own mutation run |
| V8 | Each slice is pushed on its own after the full gates. If `origin/main` has moved by then, the run stops and asks |
| V9 | Story #6957 keeps its title, although it says "parts" |

**Improvement backlog, checked again 2026-12-26**: nothing goes first. #6977 (one architecture rule per module) would save the
few rows this Epic adds to `ReportsMembership.cs`; #6993 and #6740 are about running tests.

**Room for Story #6380 (maintainer, 2026-12-26).** Story #6380 (no service suppresses S107, too many constructor parameters)
comes after this Epic. Anything in reports that would get in its way is fixed here, so that Story can leave reports alone.

- Checked on 2026-12-26: no report type suppresses S107, and none of the types on its list uses reports. Reports use one class
  near it, `TeamMetricsService` through its interface, and that class belongs to #6378.
- `ReportQueries`, `ReportCommands` and `ReportBulkCommands` have seven constructor parameters, the most the rule allows. This
  Epic adds none to them and adds no S107 suppression. If a change needs an eighth, the class is split here.

**After trying S1 (maintainer, 2026-12-26 evening).** "It's not easy to see which setting belongs to which section", and "arrivals
have no settings at all? a bit strange no?"

| # | Decision |
|---|---|
| V10 | Arrivals gets a choice of numbers too. This replaces P5 |
| V11 | The Sections step keeps its layout and gets lines between the rows and a smaller gap between a section and its numbers. No boxes and no chips: Epic #6299 may rethink the step |
| V12 | Both are built **as part of S2**, decided after reading the design of Epic #6299, which reuses this step's order buttons and settings. No Story of their own. They improve S1's Story #6956, which stays Resolved until S2 is pushed and green; then #6956 and #6957 close together |
| V13 | The row, sketch approved: name, its numbers close beside it, up and down at the right, a line between sections. On a narrow screen the numbers go below the name, between the same two lines. It is built as one row that #6299 can take over; a "settings" button like #6299's is not needed here |
| V14 | Arrivals offers "Total" and "Per day", both on at first. "Per day" shows or hides Arrivals per day and Throughput per day together, because they are compared with each other. The gap always stays. Reports from before keep showing everything |
| V15 | Replaces the second half of V8 for the rest of this Epic (2026-12-27): if `origin/main` has moved before a push, the run may merge or rebase. It merges, builds both stacks and tests what both sides touched before pushing. It never forces a push, and a real conflict still stops the run |

```
[x] Cycle Time      [ ] 95th [x] 85th [ ] 70th [x] 50th    [^][v]
-----------------------------------------------------------------
[x] Throughput      [x] Total [x] Per day                  [^][v]
-----------------------------------------------------------------
[x] WIP             [ ] Average [x] Median [ ] Min [x] Max [^][v]
-----------------------------------------------------------------
[ ] Work Item Age                                          [^][v]
-----------------------------------------------------------------
[x] Arrivals        [x] Total [x] Per day                  [^][v]
```

The Arrivals panel with only "Total": "Total started 99" and "0.30 more started than finished per day".

"Not shown, but got worse" still never names Arrivals: only its gap counts as better or worse, and the gap is always shown.

### Resume here (2026-12-26 evening)

S1 is pushed (`5de7e2fdf`) and its CI is green. S2's tests were approved in round 2 (`3b2dcab31`) **before** V12 to V14, so they are
not the last word: Arrivals now sends numbers. They are not pushed, because they are red until S2 is built. Next steps:

1. Fetch and merge `origin/main` (two commits with documents only, on 2026-12-26).
2. Bring the design record of S2 up to V12 to V14, and correct what still says Arrivals has no choice: ADR-299 and
   `docs/reports/thenandnow.md`. S2 now also has a small backend part.
3. Change the tests: S2's own, and those of S1 that send or read Arrivals without numbers (S1's approved files need their approval
   renewed). See them fail, then a review on `haiku`.
4. Craft on `sonnet`, after updating the brief `.nwave/6707-s2-cr.md`. Then refactoring (the three small helpers that
   `ReportSectionOrder.test.tsx` shares with `ReportSections.test.tsx` are merged there), review, mutation run, gates, push.
5. S3.

## Wave: DELIVER / Found on the way

| Slice | What | Outcome |
|---|---|---|
| S1 | `ReportWindow` and `CapturedValue` were to get files of their own. The payload would then be alone in its file, and the architecture tests would send it from `Models` to the module | Dropped. The three stay in `ThenAndNowPayload.cs`; Slice 1 only adds two members there. The design record still counts five preparation commits; four were made |
| S1 | Can PostHog count the words of a list one by one? | Yes, with an SQL breakdown (`arrayJoin`). A plain breakdown by property would treat the whole list as one text |
| S1 | `openapi/v1.json` grows after all, by the sections on the usage-data event, which is a REST request | Reports keep their REST answers and requests unchanged |
| S1 | Three refusals have a text that was in no sketch (unknown number, unknown section, a section named twice) | The screen never causes them. The maintainer sees the texts at the end of the run |
| S1 | Older than this Epic: no test notices a wrong "was it sent" answer in `usageDataReporter.ts`, so opened reports could be miscounted | Left open, for the maintainer to schedule |
| S1 | Older than this Epic: `resolvedThenDays` in `thenAndNowDraft.ts` is used by its own tests only, and the fallback sentences of `reportRefusalCopy.ts` have no test | Done in the refactoring of S3: the function is gone, the sentences have a test |
| S3 | The design had the PDF read the notes into the same cache entry as the screen. A note added, changed or deleted on screen while the PDF is prepared marks that entry as new, so an older list could be printed. An export also dimmed the notes on screen, and hid them when its read failed | The PDF reads the notes into an entry of its own |
