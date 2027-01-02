# Feature Delta: epic-6687-live-mode

**ADO**: Epic #6687 *Live mode: present a report*, under Initiative #6935. Builds on Epic #6707 (sections, released) and Epic #6299
(metrics reports, built and not yet released).

**Before this**: DISCOVER and DIVERGE are shared with the Initiative, `docs/feature/initiative-6935-reports-from-parts/`. Its decisions
R1 to R20 bind here, except R6, which L1 replaces.

## Wave: DISCUSS / Request (maintainer, verbatim)

Epic text:

> Live mode: present a report full screen, one report part at a time. Moving on by key press (a Daily, a retro, a steering meeting) or
> automatically on a cycle (a screen in the hallway). It is a function of reports, not a separate button or mode elsewhere, so it stays
> in one place and is configured by choosing the report's parts.

Comment of 2026-12-31:

> One thought: we could use the Notes in live mode to display specific questions or also add "AI Augmented" findings (so an ai agent
> could just add or update notes). One thing that is tricky is that we would have specific notes that we want to show in an order. this
> almost feels like we should allow "General Notes", and perhaps make notes per "Section" of a report. The other Option is to add a
> "Notes" Section like the other section. Almost like this more. This way you could "Name" it (every section is named), and then people
> could add notes tied to a section or wherever and move them around so it makes sense for their report.
>
> Would be a bit of a refactoring, but certainly doable.

2027-01-02:

> notes section should be in every report. so far only then and now is realeased, metrics not yet. we should migrate the existing "notes"
> to be come a notes section at the top. so a "general notes" does not exist anymore. the setting "include notes in pdf" will apply to
> all notes sections. that way we have one generic notes way. Notes also should have a changeable title like any other section, so it
> could be clear what they relate to.
>
> 3. the ai findings is a client thing, so if they have an llm, they can just edit/add notes in a given section so it should be fine, no
> additional work needed for this.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| L1 | Questions around a meeting belong to this Epic, as Notes sections. Replaces R6 | Confirmed (2027-01-02) |
| L2 | **Notes are a kind of section**, offered in every report type, Then & Now included. It is added, moved and removed in the Sections step like any other | Confirmed (2027-01-02) |
| L3 | The notes of a report as a whole no longer exist. Notes written so far move into a Notes section at the top of their report | Confirmed (2027-01-02) |
| L4 | "Include notes in the PDF" and "With author names" stay settings of the report and hold for all its Notes sections | Confirmed (2027-01-02) |
| L5 | A Notes section has a title the user can change. Left empty, it is "Notes" | Confirmed (2027-01-02); the name when empty is Proposed |
| L6 | Nothing is built for AI findings. An assistant adds or changes notes in a section as a person would | Confirmed (2027-01-02) |
| L7 | A Notes section holds several notes. Each keeps its day and author, newest first, and only its author changes or deletes it, as today. The title can be the question ("What blocks us?") and the notes its answers | Confirmed (2027-01-02) |
| L8 | Notes are written on the report page, as today, not in the wizard. The wizard sets a section's title and place | Proposed |
| L9 | A report can have several Notes sections. They do not count as the one section a report needs: a report of notes only is refused. In Then & Now the summary counts, so a report with the summary alone is allowed | Proposed |
| L10 | In the PDF a Notes section is printed at its place among the others, no longer after the last one. With the setting off, it is left out whole, title included | Confirmed (2027-01-02). Changes the place notes are printed today |
| L11 | A report created for several units gets its Notes sections with their titles, without notes | Proposed |
| L12 | Live mode is a function of the opened report, for every report type. Whoever can read the report can present it. It changes nothing in the report | Confirmed for the place (Epic text), the rest Proposed |
| L13 | Every existing report gets a Notes section at the top, with or without notes, so nobody loses the field to write one. A new report has one only when the user adds it in the wizard | Confirmed (2027-01-02) |
| L14 | Removing a Notes section deletes its notes, those of other people too. The wizard says how many and asks to confirm | Confirmed (2027-01-02) |
| L15 | A report that runs by itself (S4) stays as the last Story. It is not designed or planned now. The maintainer decides on it once S1 to S3 are done | Confirmed (2027-01-02) |
| L16 | Live mode is in Community, going through a list item by item included | Confirmed (2027-01-02) |
| L17 | Live mode skips a Notes section that has no notes and no title of its own. One with a title is shown, since the title can be the question. Without this, every existing report would open live mode on an empty "Notes" | Confirmed (2027-01-02) |
| L18 | Notes are not written in live mode, only on the report page | Confirmed (2027-01-02) |
| L19 | The PDF never prints a Notes section without notes, with a title or not | Confirmed (2027-01-02) |
| L20 | Live mode shows a note as the report page does, with its author and day. Settings of its own (without names, without notes) may come with S4 and are looked at then | Confirmed (2027-01-02) |
| L21 | On the report page a Notes section is open, like any other section. "Add note" is a button that opens the text field. Replaces the closed row "Notes (2)" | Confirmed (2027-01-02) |
| L22 | **Then & Now works with the same mechanics as the other reports.** Its summary and its metrics are sections that can be added, removed, moved and given a title of their own. Each can be there once; only Notes sections can be there several times | Confirmed (2027-01-02, during DESIGN) |
| L23 | The summary of Then & Now is a section. In an existing report it comes first and the Notes section follows it | Confirmed (2027-01-02, during DESIGN) |
| L24 | Leaving full screen always ends live mode, also when a link to the tracker caused it | Confirmed (2027-01-02, during DESIGN) |
| L25 | While live mode goes through the items of a list, it says how many are left, in the unit's own word ("15 Work Items remaining"), with a button beside it that goes on to the next section | Confirmed (2027-01-02, during DESIGN) |
| L26 | Saving a report without a Notes section deletes that section and all its notes, one that was added after the warning too. Adding a note to a section that is gone is refused with an error. No lock and no second warning: the case is very rare. Replaces Q21 | Confirmed (2027-01-02, during DESIGN) |
| L27 | Metrics reports are released after S1, not before. That release can go out before live mode is done | Confirmed (2027-01-02, during DESIGN) |
| L28 | Then & Now with the same mechanics as the other reports (L22, L23) is a Story of its own. It and the Notes sections (S1) go into the next release together. Live mode is done after that release | Confirmed (2027-01-02, during DESIGN) |
| L29 | The order of the slices is A1 to A4, then B1 and B2, then the release, then live mode. Between A3 and B2 Notes sections can do more in a metrics report than in Then & Now; no release goes out in that time | Confirmed (2027-01-02, during DESIGN) |

## Wave: DISCUSS / Sketches (final ones, with loading and failure looks, come in DESIGN)

The Sections step, with the existing rows, order buttons and picker:

```
In this report (3)                             [+ Add sections]
 1 What blocks us?      (Notes)        [settings] [^] [v] [x]
 2 Work Item Aging                     [settings] [^] [v] [x]
 3 Blocked over time                   [settings] [^] [v] [x]
```

The report page:

```
Daily                                [Present] [Edit] [Export PDF]
What blocks us?
  The test system is down since Monday      2027-01-02 · Ann  [Edit] [Delete]
  [Add note]
Work Item Aging
  ...
```

Live mode, one section on the whole screen:

```
Daily · Team A                                              2 / 4
Work Item Aging

        (the chart, as large as the screen allows)

as of 09:12                         [<]  [>]            [Leave]
```

Live mode, one item of a list (S3):

```
Daily · Team A                        Work Item Aging · item 1 of 5

   Payment fails for guests                        [open in tracker]
   Age 23 days     SLE risk 81 %     State In Review

as of 09:12                         [<]  [>]            [Leave]
```

## Wave: DISCUSS / Promises

**Notes sections**

| # | Promise | Status |
|---|---|---|
| Q1 | After the update, every existing report has a Notes section at the top; in Then & Now it follows the summary (L23). It holds every note written before, with its text, day, author and edit day | Confirmed (L3, L13, L23) |
| Q2 | A Notes section can be added, titled, moved and removed in every report type | Confirmed (L2, L5) |
| Q3 | A report shows each Notes section at its place, with its own notes | Confirmed |
| Q4 | The PDF prints all Notes sections that hold notes, or none, as the report is set | Confirmed (L4, L19) |
| Q5 | A note added, changed or deleted in a section that somebody else has just removed is refused with a message that says so, and the typed text stays in the field | Confirmed for adding (L26), proposed for changing and deleting |
| Q6 | When the notes of a section cannot be loaded, that section says so and offers Retry. The other sections still show. A PDF that should print them is not made | Proposed, as today |
| Q7 | Whoever may read but not change the report sees the notes and no field to write one | Proposed, as today |
| Q8 | A caller that adds a note without naming a section still succeeds as long as the report has a Notes section. It goes into the first one. Without a Notes section, or naming one that is gone, it is refused with a reason | Proposed, keeps the existing API working |
| Q20 | Removing a Notes section that holds notes asks first and names their number. If the number cannot be read, the section cannot be removed; the wizard says so and offers Retry. Cancel leaves the section at its place. Nothing is deleted until the report is saved; then all notes of the section go, one added after the warning too | Confirmed (L14, L26); the failure and Cancel are Proposed |
| Q21 | ~~A note added after the wizard was opened is not deleted unseen~~ Replaced by L26, see Q20 | Struck (2027-01-02) |
| Q22 | A new report without a Notes section shows nothing about notes on its page or in its PDF. This holds for reports started from a template too: the ready-made ones bring no Notes section | Confirmed (L13) |

**Sections of Then & Now**

| # | Promise | Status |
|---|---|---|
| Q27 | The summary and each metric of a Then & Now report can be added, removed, moved and given a title, each there at most once. Without a title it has the name it has today | Confirmed (L22) |
| Q28 | A removed metric can be added again and shows the same Then values. One that was never captured cannot be added, and the wizard says why, as today | Proposed |
| Q29 | An existing report shows the summary, then its Notes section, then the metrics as they are now | Confirmed (L23) |

**Live mode**

| # | Promise | Status |
|---|---|---|
| Q9 | Present shows the report's sections full screen, one at a time, in the report's order | Confirmed (Epic) |
| Q23 | It starts with the first section. A Notes section without notes and without a title is skipped and not counted in "2 / 4" | Confirmed (L17); the start and the count are Proposed |
| Q24 | Live mode offers no field or button to write, change or delete a note | Confirmed (L18) |
| Q25 | The summary of a Then & Now report is a step like every other section, at its place in the report. Without a summary there is no such step | Confirmed (L22, L23) |
| Q10 | Keys and buttons go forwards and back. Leaving full screen in any way, Escape and a link to the tracker included, leaves live mode and returns to the report. Forward on the last section stays there | The end of live mode is Confirmed (L24), the rest Proposed |
| Q11 | A section fits the screen without scrolling, except a list or notes longer than the screen, which scroll inside the section | Proposed |
| Q12 | Notes are shown in live mode whatever the PDF setting says | Proposed |
| Q13 | A section still loading shows that. One that cannot be loaded says so, offers Retry, and does not stop the reader from moving on. A Notes section whose notes are loading or failed is shown, not skipped | Proposed |
| Q14 | Live mode always says how current the data is: for a metrics report when it was updated, for Then & Now when its numbers were worked out | Proposed (R3 of DISCOVER: freshness matters for a daily) |
| Q15 | If the browser refuses full screen, live mode fills the window instead | Proposed |
| Q16 | A section with a list is first shown whole, chart and list, then item by item, one item large, in the list's order, with the columns the list has. This can be switched off per section. Only metrics reports have lists (R19) | The steps are Confirmed in DIVERGE; the switch is Proposed |
| Q30 | On an item, live mode says how many are left, in the unit's own word, and a button beside it goes to the next section | Confirmed (L25) |
| Q26 | The items and their order stay as they were when the list was first shown, so an update in the background never changes the item in front of the team. The time shown with an item is the time of these items | Proposed |
| Q17 | A list without items is one step that says so | Proposed |
| Q18 | No person from the data of an item is shown unless the list has a column that holds one. The author of a note is shown (L20) | Confirmed (R4) |
| Q19 | A report that runs by itself moves on after a set time, starts again after the last section and fetches new data. When new data cannot be fetched, the old stays with its time and a warning, never as if it were current | Not promised yet (L15) |

**Exploration judgment:** no model run. The one place with an order of its own, a note written while its section is being removed, is settled by
L26. S4 would need a model (timer, refresh and key press at once), if it is taken up.

## Wave: DISCUSS / Slices (proposed; S4 as the last one is confirmed)

| Slice | What the user can do | Needs | Size |
|---|---|---|---|
| **S1** | Find earlier notes in a Notes section of their report, and move it. In a metrics report, add, title and remove Notes sections. The PDF follows | nothing | L |
| **S1b** | Build a Then & Now report from sections, like a metrics report: add, remove, move and title the summary, the metrics and several Notes sections | S1 | M |
| *Release* | *Notes sections, the new Then & Now and metrics reports go out together (L27, L28)* | S1, S1b | |
| **S2** | Present a report full screen, one section at a time, with the keys | the release | M |
| **S3** | Go through a list item by item | S2 | M |
| **S4** | Let a report run by itself, with fresh data and "as of" | S2 | Not sized; decided after S3 (L15). No DESIGN before that |

ADO Stories: S1 #7049, S2 #7050, S3 #7051, S4 #7052 (created 2027-01-02). S1b #7053 (created 2027-01-02).

**Notes come first.** The draft of 2027-01-01 had full screen first. Since L3 the notes of a whole report disappear. With S1 and S1b done, live mode
knows sections only and never has to place the old notes or the summary. Both are of use without live mode.

S1 is large because it holds the move of the notes: taking them out of the page and putting them into a section cannot be released apart.
The walking skeleton of live mode is S2.

## Wave: DISCUSS / Not in this Epic

A screen that stays signed in without a person (no request known); anything for AI beyond L6; notes attached to a chart; the
same metric twice in Then & Now; writing notes in live mode; "needs attention" rules (R5, Signals #5935); sending reports
(#5882).

## Evidence still missing

The questions for the customer call in the week of 2026-11-30 have no recorded answers. They bear on S3 and S4 most. E2 of DISCOVER (a
customer's own tool walks the items one by one) supports S3. Nothing recorded supports S4 beyond the Epic's own text.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. Presenting needs read access on the unit. Changing sections and writing notes need write access, as today. Removing a section deletes notes of others too (L14): whoever may edit the report can already delete it whole |
| Lighthouse-Clients CLI / MCP | No fix due: no command or tool there reads or writes notes (searched 2027-01-02). Nothing is added |
| Website marketing surface | Yes: presenting a report in a Daily is worth a section on the page that shows reports, with one screenshot from `docs/assets/`. At the Epic's end |
| Context map (ADR-270) | Reports only. New terms: **Notes section** and **Live mode**. The glossary's note of a report changes: it belongs to a section. No domain event |
| UI surface (ADR-271) | The Reports tab of a unit and its wizard. Live mode opens from the report |
| Improvement backlog | Checked 2027-01-02. Open: #6808 (events instead of direct calls, no Stories yet), #6977, #6994, #7048. None touches notes, sections or the report page, so none is due before or during this Epic |

## Wave: DESIGN / Decisions (2027-01-02, revised the same day after L22 to L29 and two reviews; proposed)

Records: [ADR-310](../../product/architecture/adr-310-notes-are-sections-of-a-report-and-older-reports-get-theirs-on-read.md) (one list of
sections in every report, notes included), [ADR-311](../../product/architecture/adr-311-live-mode-draws-the-opened-report-step-by-step-in-the-browser.md)
(live mode). The code style stays object-oriented on the backend. Code facts come from reading and searching the source, not from an index.

**Sections of a report**

| # | Decision | Why |
|---|---|---|
| D1 | **One mechanism for both report types: what is in the list of sections is in the report, in that order.** A section has an id, a kind and perhaps a title. Kinds: `summary` and `metric` (Then & Now), `chart` (metrics report), `notes` (both). Removed means: no longer in the list | L2, L22. The metrics report works like this already |
| D2 | `summary` and each metric can be there once: their id is their name. Charts and Notes sections can be there several times: a chart's id is counted up as today, a new Notes section gets a random id | L22. A removed section's number must not go to a new one: a late note would land under the wrong title |
| D3 | **No stored report is rewritten.** Payload version 1 is read as if `summary` (Then & Now only) and then `notes` stood first, before the metrics or charts. Every save writes the whole list and version 2. Version 2 is complete: what is not in it is not in the report | L13, L23. Changing JSON in SQL for two databases is risky and does not help with reports an older release writes after a rollback. `PayloadSchemaVersion` exists and is only logged today |
| D4 | One function, `StoredPayload`, hands out the payload **and** its version together. A report without a list of sections (from before Epic 6707) has an empty list, which gets the two entries. Only where the list has a shape this version cannot read does it change nothing, and the version stays 1 | Otherwise a save would stamp 2 on a list without them and the report would lose both for good |
| D5 | `CurrentPayloadSchemaVersion` stays one constant and becomes 2 for both types in A1. Until the wizard can add Notes sections to a type (A3, B2), a new report of that type is stored with one in front, in Then & Now after the summary. The wizard shows it from the first edit on | One number, one meaning: "the list is complete". No version per type |
| D6 | A title can be given to every kind. Empty means the name as today ("Summary" is only said to screen readers today and stays so; "Notes"; the metric's or chart's name). Two untitled Notes sections are "Notes" and "Notes 2", as two equal charts are today | L5, L22 |
| D7 | At least one section that is not a Notes section. **From A1 on**, the server refuses a report of notes only and the wizard greys out Save. In Then & Now a metric is needed until B1; from then on the summary alone is enough. Codes as today: `no-section`, `no-metric-shown` | L9. The wizard only asks today whether the list has a row, and with A1 the Notes row is one |
| D8 | Then is captured for every metric when the report is created, as today, and never removed. So a removed metric can be added again, with its starting numbers. One that was never captured stays greyed out with "Not captured for this report" | L22 |
| D9 | `ShownMetricKeysJson` stays. Reading always asks it about metrics: a metric entry that is not in it is not in the report, and one in it without an entry comes last. **Until B1** the list and the answer go on naming every metric, hidden ones too, and the column decides, as today. **From B1** a save writes only the metrics in the report, and fills the column from them, plus stored ones this version does not know | The released version decides by this column alone, so a change it makes after a rollback must count. Today's wizard finds a hidden metric only if the answer names it; without it, adding one again would do nothing |
| D10 | **A save that names shown metrics can move a summary or Notes section, but never remove one.** *No sections named* (a rename, REST, an old tab): the order stays; metrics come or go as the shown list says, one without an entry comes last. *Sections named*: they take the asked places, and a summary or Notes section that is not named keeps its place in the list. *On create* the same rule runs on a starting list with the summary and, as long as D5 stores one, the Notes section in front. From B1 our own wizard leaves the shown metrics out and names its sections, and then what it does not name is removed. *Neither named* (only a rename): the sections stay as stored, and on create the starting list is used | REST always names shown metrics and never sections. Released pages do not know summary and Notes sections and would otherwise delete notes without a word. The wizard of A1 to A4 still names the shown metrics, and names every section, so it moves Notes freely |

**Notes**

| # | Decision | Why |
|---|---|---|
| D11 | A note names its section in one new column, `ReportNotes.SectionId`, which may be empty (nullable) | The only change to the tables. It adds and touches no data |
| D12 | Where a note is shown: in the section it names. With an empty column: in `notes`, else in the first Notes section. Otherwise nowhere | Empty means only: from before the update, or written by the older release after a rollback. This version always stores an id (D15) |
| D13 | Saving a report without a Notes section deletes, in the same save, all notes shown in it. Which these are is worked out with the sections stored **before** the edit | L26. After the edit, notes with an empty column would already belong to another section |
| D14 | No lock. A note stored at the very moment its section goes stays in the table, is shown nowhere, and goes with the report | L26. Nothing is built for it |
| D15 | A note added without a section goes into the first Notes section, and that section's id is stored with it (Q8). Without one: `no-notes-section`. Naming one that is gone: `notes-section-gone`. Over REST both are a 400 with `code`; the routes keep their shape | Keeps the existing API working. With the id stored, a later reorder does not move the note |
| D16 | A note of a removed section that somebody changes or deletes answers "not found", as today. The page says so in words that help, and the typed text stays (sketch 1) | Today it says "Try again", which never works. The server needs no new reason |
| D17 | Notes are read only if somebody will see them: on the page, when the report has a Notes section; for the PDF, when it also is set to print notes | Q22. Today a PDF fails when notes cannot be loaded, even if there is no place for them |
| D18 | The PDF reads the notes once for the whole report and prints each at its place. A section without notes is not printed, title included. When a PDF may print stays as in ADR-300 | L10, L19, Q6 |
| D19 | Several units at once: each report gets the sections and titles, with ids of its own, and no notes. Two editors: the existing version check. The limit of the free version, ready-made starts and permissions do not change | L11 |

**Live mode**

| # | Decision | Why |
|---|---|---|
| D20 | Live mode is a full-screen dialog over the report page, with no address of its own. "Present" is in the report's header, greyed out until the report is there | L12. A browser opens full screen only from a click, so a link could not do it |
| D21 | `liveStepsOf(report, notes, ...)` is one pure function for both types: the sections in their order. An untitled Notes section is skipped once its notes have arrived and there are none. **Nothing left to show: one step** with the page's sentence "This version can show none of the sections of this report.", or "There is nothing to show." when only empty Notes sections were skipped | L17, Q13, Q23 |
| D22 | The place is kept by section id. If its step disappears, the next one still there takes over; if it was the last, the one before | Notes that arrive never throw the reader back to the start |
| D23 | The whole page goes into full screen, not only the dialog. Refused or not possible: the dialog fills the window | Menus and hints are drawn outside the dialog. Q15 |
| D24 | **Whenever full screen ends, live mode ends**, a tracker link included (L24). So do Escape in the window and Leave. The other way round too: when the page goes away, for example with the browser's Back, it leaves full screen, also when full screen only starts after that. The focus goes back to Present | Q10. The hook sits in the report page, so its end covers every way out |
| D25 | Forward: right arrow, Page Down. Back: left arrow, Page Up | Page Up and Down are what presenter remotes send |
| D26 | A key is left alone when something already used it, when the cursor is in a field, when it comes from another dialog, and Page Up and Down also while a list or the notes have the focus | The charts use the arrows themselves and mark the key as used (read in the chart library, 9.20.0) |
| D27 | Only the current step is drawn. The report page stays drawn underneath and asks the same questions, so most data is there already; if not, the step shows its loading look | The simplest form. No promise needs the next step drawn ahead |
| D28 | A step fills the height between header and footer. The fixed 564 px of `ChartInAFrame` becomes a choice: that height, or the room there is | Q11. Text steps are drawn in a larger type, not stretched |
| D29 | How current: a metrics report shows the page's own line "Data updated ...", Then & Now "As of" and the moment the report was read | Q14. Then & Now works out its numbers when it is read. The unit's newer update would claim numbers that are not on the screen |
| D30 | Each step says its title and place to a screen reader: "Work Item Aging, 2 of 4". If the focus falls out of live mode, it goes back to it | Nothing else would say that the screen changed |

**Items of a list**

| # | Decision | Why |
|---|---|---|
| D40 | Forward on a section with a list goes to its items, then on to the next section. Back goes the same way in reverse: from a section to the last item of the list before it. "2 / 4" counts sections only | Q16. Otherwise the total would change while lists load |
| D41 | On an item, the footer says how many are left **after** it, in the word the list uses for its items, and has *Next section*: "15 Work Items remaining". On the last item the words go, the button stays. Back after *Next section* lands on the last item too, as after the arrow: nothing remembers the jump | L25. One rule for Back |
| D42 | The items are taken over the first time their section is the current step and its list is ready. They stay until live mode ends, each with what its columns showed, **and with the "Data updated" time of that moment, which the footer shows on item steps** | Q26, Q14. Otherwise items of 09:12 would stand over "Data updated 09:20" |
| D43 | "Ready": the chart's data is there and the read of the extra fields has ended. If that read failed, its columns say "Could not load.", as in the table. If the list needs the SLE risk and that is missing, the list has failed, as in the table | Waiting for a field that never comes would lock the items |
| D44 | Forward while the list is loading or has failed goes to the next section | Q13 |
| D45 | The large view: the item's name, then the list's columns as name and value, with the words of the table. No person unless a column holds one | Q18. One function gives the columns to table, PDF and item |
| D46 | The switch is part of the list: "Go through the items one by one in live mode", on by default. Stored only when off, as `"itemByItem": false` | Q16. ADR-305 already keeps unknown members of a list across versions |
| D47 | S4 stays open: the place in the steps is plain data, so a timer can move it later. Nothing is built for it | L15 |

## Wave: DESIGN / Stored form, by example

(a) A Then & Now report from before the update, Work Item Age hidden. Nothing changes in the table: version 1, shown list
`["wip","cycle-time"]`, notes with an empty `SectionId`.

```json
{ "thenWindow": {}, "captures": {}, "sections": [
  { "id": "wip", "kind": "metric", "settings": { "numbers": ["average"] } },
  { "id": "work-item-age", "kind": "metric", "settings": { "numbers": ["max"] } },
  { "id": "cycle-time", "kind": "metric" }
] }
```

It is read as: summary, notes, WIP, Cycle Time.

(b) The same report after a save in B2. Version 2, shown list `["wip","cycle-time"]`. The hidden metric has left the list; its captured values have
not left `captures`. Saved in A1 to A4, the entry of Work Item Age would still be in the list and the shown list would keep it out of the report (D9).

```json
"sections": [
  { "id": "summary", "kind": "summary" },
  { "id": "notes", "kind": "notes" },
  { "id": "wip", "kind": "metric", "title": "How much we do at once", "settings": { "numbers": ["average"] } },
  { "id": "n-5f0c...", "kind": "notes", "title": "What do we change?" },
  { "id": "cycle-time", "kind": "metric" }
]
```

(c) A metrics report. Its list of shown ids holds all its sections, the Notes sections too (ADR-305).

```json
"sections": [
  { "id": "n-91be...", "kind": "notes", "title": "What blocks us?" },
  { "id": "s1", "kind": "chart", "settings": { "chart": "work-item-aging", "list": { "columns": ["name", "age"], "itemByItem": false } } }
]
```

(d) Version 2 without a `notes` or `summary` entry: the report has none.

**GraphQL** (new members may be empty)

```text
ReportSection, MetricsReportSection     + kind: SUMMARY | METRIC | CHART | NOTES
ReportSection                           + title
MetricsReportSection.chart              may now be empty (metrics reports are not released)
sections in create and edit             + title; id and chart empty: a new Notes section. An id alone: keep it as it is
ReportEditInput.shownMetricKeys         from B1: may be left out, "the sections say it" (the same in NewReportInput)
addReportNote, ReportNote               + sectionId (for a note: the section it is shown in, after D12)
ReportRefusalReason                     + NO_NOTES_SECTION, NOTES_SECTION_GONE
```

Loosening an input and adding members breaks no caller.

## Wave: DESIGN / An old browser tab, and a rollback to 26.12.28.6

**An old tab could drop a section silently, if we let it.** A tab that read a Then & Now report before the update knows no summary and no Notes
section. The report's version number does not change with the update, so its save would be accepted. Checked in the source of the release:
it always names the shown metrics, and it sends a list of sections only when the user changed them.
That is enough (D10): a save that names shown metrics never removes a summary or Notes section. **Cost**: one rule in the class that
reads the sections, no new member. REST needs the same rule. By example, stored: WIP, summary, Cycle Time, Notes.

| The save | After it |
|---|---|
| REST or a page renames the report | WIP, summary, Cycle Time, Notes |
| REST names only Cycle Time as shown | summary, Cycle Time, Notes |
| An old tab sends the order Cycle Time, WIP | Cycle Time, summary, WIP, Notes |
| The wizard of A1 to A4 sends Notes, WIP, summary, Cycle Time | As sent |

A page of the released version that opens a report after B1 cannot show a metric it adds again until it is loaded anew: the answer no longer names it. Saving
works. Accepted for the minutes of an update. Metrics reports need no such rule: no released page can open one.

Read in the source of that release: it keeps entries it does not know, and never reads the payload version except for a log line.

| After a rollback | The older release | Back on the new version |
|---|---|---|
| Report never saved since the update | As before | As before |
| Report with several Notes sections | Shows all notes in its one list, without titles | Each note in its section again |
| Report whose summary was removed | Shows the summary. It cannot do without | Removed again |
| Report with the summary only | Opens with the summary and no panels. To save it there, a metric must be ticked | That metric is in the report, last |
| A metric is ticked or unticked | Changes the shown list only | Its change counts (D9): in the report or not |
| Titles of summary and metrics | Not shown, kept | Shown again |
| A note is written | Stored without a section | In `notes`, else in the first Notes section. If the report has none: kept, and seen once one is added |
| Report renamed | Sections and version stay | Unchanged |
| Metrics reordered or changed | Summary and Notes sections move behind the metrics, in the order they had | They stand there. Titles and notes are kept; the user moves them back |
| A report is created | Written as version 1 | Gets summary and Notes section at the top |
| PDF with notes | All notes after the last panel | Each at its place |
| Metrics reports | Unknown to that release | Unchanged |

Nothing has to be cleaned up later. D3 stays as long as a version 1 report can exist.

## Wave: DESIGN / Architecture

```
  driving: browser                              driving: server adapters
  ReportView                                    Reports / Adapters / GraphQl     (modified)
   |- NotesSection, charts, panels              API/ReportNotesControllerBase    (unchanged shape)
   |- LiveMode             (new)                      |
   |    liveSteps, livePlace, liveKeys  pure          v  application services and ports
   |    useFullScreen      (new, browser)       ReportCommands, ReportQueries, ReportNoteCommands,
   |- ReportWizard         (modified)           ReportNoteQueries, both templates        (modified)
   |- print                (modified)           ports: IReportWriter (+ one operation),
        |                                              IReportReader, IReportNoteStore
        v                                             |                        |
  flow-metrics: ChartInAFrame (modified)              v  domain                v  driven adapter
        |                                       StoredPayload   (new)     ReportRepository (modified)
        v                                       NotesSections   (new)     ReportNotes.SectionId (new)
  the same metric reads as today                ReportSections, MetricsReportSections (modified)
```

No new edge between contexts, no domain event (nobody outside Reports reacts to a note or a section), no call to anything outside, no new
permission, no lock. Unchanged: trackers, the calculations of Flow metrics, the limit, who may change a note.

**Who decides what.** `StoredPayload`: what a version 1 report reads as. `ReportSections` and `MetricsReportSections`: which sections of their type
are in the report, and the refusals. `NotesSections`: how a Notes entry reads and writes, and in which section a note is shown; both classes above
use it. The commands only put these in order.

| Pattern | Chosen? | Why |
|---|---|---|
| Strategy per report type (`IReportTemplate`) | Yes, as today | The types differ in what a section shows, not in what a section is |
| Upcast on read (version 1 to 2) | Yes | One pure function instead of a data migration in two SQL dialects |
| Optimistic concurrency on the report | Yes, as today | Two editors. It does not cover notes, on purpose (L26) |
| Lock, or a check of the notes the editor saw | No | L26 |
| One unit of work for edit and deletion of notes | Yes | The report and its notes go in one save, so never half |
| Child table for sections | No | The order lives in the payload; a second place could disagree after a rollback |
| Domain event for a removed section | No | Nobody outside Reports listens |
| One base class for both section classes | No | They share the Notes entry only; the rest would be flags |

**Context map, in the slice named**

| Edit | Slice |
|---|---|
| ADR-270, *Report section*: "the notes are not one" becomes "notes are one too". *Report note*: "on one report" becomes "in a Notes section of a report". New term *Notes section*: "A section of a report that holds notes, under a title of its own or the word Notes" (`NotesSection`) | A1 |
| `ARCHITECTURE.md` §4 row 9 and the lines on stored reports; its ADR table: 310. The line on printing; ADR-300: note that ADR-310 moved the place | A1; A2 |
| `ARCHITECTURE.md` row 9: "the list of shown metrics keeps deciding" becomes "the list of sections decides". ADR-270, *Report section*: the summary is one. ADR-299: note which rules ADR-310 replaced | B1 |
| ADR-270, new term *Live mode*: "A report shown full screen, one section at a time". `ARCHITECTURE.md`; ADR table: 311 | C1 |

## Wave: DESIGN / Reuse

| Piece | Decision | Reason |
|---|---|---|
| `Report.PayloadSchemaVersion` and its constant | EXTEND | Value 2. It is stored and never decided anything |
| `StoredPayload` | CREATE_NEW | Both templates read the column directly today, in several places; the rule for version 1 must be in one |
| `NotesSections` | CREATE_NEW | `ReportSections` and `MetricsReportSections` each know one type. In either, the other would copy it |
| `ReportSections`, `MetricsReportSections` | EXTEND | They keep their order and refusals. `ReportSections` stops listing every metric in B1, not before (D9) |
| `StoredReportContent` | EXTEND by the version | The template knows whether its payload could be read as version 2 (A1) |
| `ReportCommands`, `ReportQueries`, `ReportNoteCommands`, `ReportNoteQueries`, both templates, GraphQL types | EXTEND | Same operations, more in them |
| `IReportWriter` | EXTEND by `RemoveNotesShownIn`; `DiscardPendingChanges` forgets waiting note deletions too | It already owns the one save. Today it forgets reports only: after a refused save, the next save of the same request would still delete the notes |
| `ReportNote`, its rules for text and author | EXTEND by the column, rules REUSE | |
| `StoredNotesChoice`, `ReportNotesChoice` | REUSE | Holds for all Notes sections (L4) |
| `ReportNotes.tsx` (closed row) | REPLACE by `NotesSection` | L21 |
| `ReportNoteItem`, `reportNoteByline`, notes reads of `ReportsApi` | REUSE, adding takes a section | One read for all Notes sections |
| `reportNoteRefusalCopy` | EXTEND | Three sentences |
| `ReportTypeSections`, `SectionPicker`, `SectionRow`, `SectionsStep`, the title field of `metricsReportSections` | EXTEND | "May be there more than once" becomes a property of the offered section, no longer of the type |
| `shownSectionsOf`, `thenAndNowSections`, `sectionsDraft` | EXTEND | One ordered list in place of list plus shown keys |
| `DeleteConfirmationDialog`, `WidgetBody` | REUSE | Warning, error, held-back Delete, loading and failure exist |
| `PrintedPages`, `ReportPrintNotes`, `useNotesToPrint` | EXTEND | The notes move from the end to each place |
| `ChartInAFrame` | EXTEND | One choice for its height |
| `ThenAndNowSummary`, `reportPanelRegistry`, `itemListOf`, `columnsAsDrawn`, `updatedLineOf` | REUSE | What is drawn stays as on the page |
| Dialog with `fullScreen` (as `WorkItemsDialog`) | REUSE | |
| Dashboard's spotlight window, `KeptReads` | Not used | One widget without steps; whole categories of the Metrics tab |
| `LiveMode`, `liveSteps`, `livePlace`, `liveKeys`, `useFullScreen`, `OneItem` | CREATE_NEW | No live mode and no use of the browser's full screen exists |
| `MetricsReportList` | EXTEND | One setting |

**Everybody who uses these contracts**

| Who | What happens |
|---|---|
| Web app: page, wizard, print, samples, `schema.graphql`, generated types | Changed |
| REST report routes | Shape unchanged. They name shown metrics, so D10 applies. Sections are not shown there, as today |
| REST notes routes, `openapi/v1.json` | Shape unchanged, two new values of `code` |
| Lighthouse-Clients | Unaffected: no command or tool uses notes or report sections |
| `UnitKeyedRows`, `UnitsOnLevelsTest` (use the version constant), `InstallationOfAnOlderRelease`, `ReportNoteRows`, table and wire contract tests | Rows gain the empty column; payloads written by hand as the old form get version 1 |
| Tests that put a payload into a stored row (`ReportsAcceptanceTest`, `EqualLengthReportsScenarios`, `MetricsReportsOverGraphQlTest` and others) | A1 looks at each: an old-form payload now needs version 1 beside it |
| E2E `ReportPage.addNote`, `Screenshots.spec.ts`, `metrics-reports-screen.mjs`, `report-work-screen.mjs`, `report-sections-show.py`, `report-work-show.py` | Changed in A1: all open the closed row today |
| Usage data `ReportCreated` | Its sections are the metrics of the report. B1 feeds them from the list instead of the shown keys; names and values stay |
| Usage data `ReportNoteAdded` | Unchanged |
| `docs/reports/*.md` | Changed per slice |

## Wave: DESIGN / Sketches (to review at the start of DELIVER)

**1. The report page.** Each Notes section is an outlined block like a Then & Now panel (`Paper`, heading, content). C1 adds [Present].

```
Reports / Daily                                     [Export PDF] [Edit report] [Delete]

+------------------------------------------------------------------------+
| What blocks us?                                                        |
| The test system is down since Monday                                   |
| 2027-01-02 · Ann                                       [Edit] [Delete] |
|                                                                        |
| [Add note]                                                             |
+------------------------------------------------------------------------+
| Work Item Aging                                                    (i) |
| ...                                                                    |
```

- After *Add note*: the existing field "Note" opens with *Add note* and *Cancel*; the cursor is in it. After saving it closes.
- No notes: "No notes yet." and, for an editor, the button. A reader without write access sees no button.
- Loading: heading, spinner, "Loading notes". Failure: heading, "Could not load the notes", *Retry*. Both are today's looks (`WidgetBody`).
- The section has been removed by somebody else. In each case the page does not load anew by itself, so the text stays in the field:

| Action | Message |
|---|---|
| Add | This Notes section is no longer in the report. Copy your text and open the report again. |
| Change | This note is no longer in the report. Copy your text and open the report again. |
| Delete | This note is already gone. |

**2. Then & Now.** An existing report: summary, Notes, metrics. All are sections.

```
| THEN                      NOW                       CHANGE             |   the summary, as today
| 1 Nov - 30 Nov · 30 days  1 Dec - 30 Dec · 30 days  Improved: WIP      |
+------------------------------------------------------------------------+
| Notes  ...                                                             |
+------------------------------------------------------------------------+
| How much we do at once                                             (i) |   WIP with a title of its own
```

- Without a summary nothing on the page would say which days Then and Now are. A line stands above the sections then, as in a metrics report:
  "Then 1 Nov - 30 Nov · Now 1 Dec - 30 Dec". The PDF has these words in its page header already.
- A titled metric shows its title in place of its name. The summary's "Improved: ..." uses the same words as the panel's heading, so it can be found.
- The summary with a title shows it as a heading; without one it looks as today.

**3. The wizard, Sections step.** Existing rows, order buttons, picker and title field.

```
Summary                                     [settings] [^] [v] [x]
Notes            What blocks us?            [settings] [^] [v] [x]
  | Title  [ What blocks us?            ]
WIP              How much we do at once     [settings] [^] [v] [x]
  | Title  [ ... ]   Numbers [x] Average [ ] Maximum
[+ Add sections]
```

- The picker has a group "Notes" with one entry, which can be added again and again. Summary and metrics can be added once.
- Empty title: the field shows the section's usual name in grey. At most 200 characters.
- Only Notes sections in the list: Save stays greyed out, as without any section today.
- A new Then & Now starts with the summary and the metrics as today, without Notes.
- In the slices before a stored section can be removed, its row has no [x]. A Notes row added just now and not saved yet can be removed from A3 on, without a
  question.

**4. Removing a Notes section** (`DeleteConfirmationDialog`), only when the report is stored and the section holds notes.

```
| Delete "What blocks us?"?                                   |
| ! Its 3 notes are deleted when you save the report,         |
|   those of other people too.                                |
|                                       [Cancel]  [Delete]    |
```

- The number is read anew when the dialog opens. Meanwhile: "Counting its notes ..." and Delete is greyed out. Failure: "Could not count its notes",
  *Retry*, Delete stays greyed out. No notes: the section goes at once, without the question.
- *Cancel*: the section stays where it is. *Delete*: it leaves the list; nothing is deleted before Save. Leaving the wizard keeps all.

**5. Live mode, a chart**

```
Daily · Team A                                                     2 / 4
Work Item Aging                                                      (i)
+----------------------------------------------------------------------+
|                 the chart, in all the height there is                |
+----------------------------------------------------------------------+
| its list, at most two fifths of the height, scrolls by itself        |
+----------------------------------------------------------------------+
Data updated 2 Jan 2027, 09:12                        [<] [>]    [Leave]
```

- Loading: title, place and footer stand, the chart's own spinner is in the middle. Failure: "Could not load." and *Retry* there; the arrows work.
- At the first and last step the arrow that leads nowhere is greyed out.
- Nothing to show (D21): one step with the sentence, "1 / 1".

**6. Live mode, Then & Now.** Summary and metrics are steps like any other.

```
Retro · Team A                                                     3 / 5
WIP                THEN                NOW                 CHANGE
                   Average 7.2         Average 5.1         v 2.1
As of 2 Jan 2027, 09:05                               [<] [>]    [Leave]
```

The report is there before live mode opens, so there is no loading. If reading it again fails, the page's failure look is shown in its place. Without a
summary, the line with the days of Then and Now stands in the footer before "As of".

**7. Live mode, notes**

```
Daily · Team A                                                     1 / 4
What blocks us?

  The test system is down since Monday
  2027-01-02 · Ann
Data updated 2 Jan 2027, 09:12                        [<] [>]    [Leave]
```

Loading and failure as on the page. With a title and no notes: the title alone, large. No buttons for notes (L18).

**8. Live mode, one item**

```
Daily · Team A                                                     2 / 4
Work Item Aging

  Payment fails for guests  [opens in the tracker]
  Age          23 days
  SLE risk     81 %
  State        In Review
Data updated 2 Jan 2027, 09:12     (the time of these items)
                 15 Work Items remaining [Next section]   [<] [>]  [Leave]
```

- The name is the link, as in the table. Without an address it is text.
- One item left: "1 Work Item remaining". On the last one only the button. On the last section the button is greyed out.
- List still loading or failed: the whole section stays (sketch 5); forward leads to the next section.
- Empty list: the section's one step with the list's own sentence, as today (Q17).

**9. The switch**, in the list's settings of a chart in the wizard: `[x] Go through the items one by one in live mode`.

### Visualization checklist

| Item | Answer |
|---|---|
| Question and decision | Live mode: "What do we talk about now?" One section, one topic. Item: "What does this one need?" |
| Awkward data | Nothing to show, empty list, one item, 200 items, a name of 300 characters (wraps), notes longer than the screen (scroll), a summary without any metric (Change shows a dash, as today when nothing compares) |
| Simplest form | The report's own charts and panels. Nothing new is drawn |
| Title, axes, units | A title of the user's own replaces the section's name, never an axis or unit. Columns keep their header words |
| Info button | The chart's own stays. An item needs none: it repeats the list |
| Docs | Notes and sections in A1, A3, A4 (removing deletes the notes), B1, B2; "Presenting a report" in C1 |
| Colour | No new colour. Nothing is said by colour alone |
| Zero line, dual axes, uncertainty | N/A: no chart changes |
| Loading, failure, too little data | In each sketch; too little data is the chart's own text |
| Phone, dark mode, enlarged, PDF | Phone: the same, the list below the chart. Dark mode follows the app. PDF: no live mode there |

## Wave: DESIGN / Slices

Three nwdes features, at most four slices each. Main stays usable after every slice: nothing is lost, refused without a reason or printed wrongly. **No
release is planned between A1 and B2** (L27 to L29).

**Notes sections come before the Then & Now Story.** Notes sections bring the stored form: the whole list, version 2, and the summary as an entry in it
from the first slice. Then & Now then only has to let its list decide, and takes title, adding and the warning for notes over ready. The other
way round, a report saved by the Then & Now Story would be "complete" without a Notes section, and existing reports could no longer be told apart
from those whose owner wants none. That would need a third version. For the same reason, adding several Notes sections to Then & Now is in the Then & Now Story:
built in S1, it would be built on the list of shown metrics that the next Story takes out.

**Feature `epic-6687-a-notes-sections` (S1 #7049)**

| Slice | Delivers | Main files | Tests, lowest layer that proves it | Rigor |
|---|---|---|---|---|
| **A1** | Every report opens with its notes in an open Notes section: at the top of a metrics report, below the summary in Then & Now. *Add note* opens the field. **The section can be moved in the wizard, and any save keeps it in its place.** A report of notes only cannot be saved | `StoredPayload`, `NotesSections`, both section classes, both templates, `StoredReportContent`, `ReportCommands`, `ReportQueries`, `ReportNoteQueries`, `ReportNoteCommands` (stores the section), `ReportNote`, migration, GraphQL reads and both section inputs, `NotesSection.tsx`, `ReportView`, `ReportContent`, `ReportPanels`, both wizard drafts, `sectionsStepOf`, E2E page object, examine scripts, glossary, docs | Domain: version 1 and 2, no list at all, a list that cannot be read, where a note is shown, notes only refused, the four rows under "An old browser tab". **Port, for both types: send back exactly what each wizard sends; order and notes stay.** Port: create with and without sections, the Notes section stands in front; a REST rename after a reorder keeps the order; the released page's request. `.test.ts`: both drafts, Save greyed with notes only, a hidden metric can be added again, which note in which section. Component: loading and failure; a reader without write access sees the notes and no field (Q7). Architecture row | thorough: every later step stands on the stored form |
| **A2** | The PDF prints the Notes section at its place. A report without one never waits for notes | `PrintedPages`, `ReportPrintNotes`, `useNotesToPrint`, `PrintedMetricsReport`, `ReportPrintDocument` | `.test.ts`: what is printed from sections, notes and the choice, several sections and titles included; when notes are wanted (setting and section). One component test; the failed-notes test stays | thorough: a wrong PDF is not noticed |
| **A3** | In a metrics report: add Notes sections and give them titles, each with its own notes, also for several units. One not saved yet can be removed. New metrics reports have one only if the user adds it | `MetricsReportSections`, `NotesSections`, add with a section (D15), `metricsReportDraft`, `metricsReportSections`, `SectionPicker`, `reportNoteRefusalCopy` | Domain: new ids, titles, at least one chart. Port: Q8 and both refusals. `.test.ts` for the draft, removing an unsaved one included. One wizard test | thorough: writes the stored form |
| **A4** | In a metrics report: remove a stored Notes section after a warning (Then & Now: B2). Messages for add, change and delete in a section that is gone | `NotesSections`, `IReportWriter`, `ReportRepository`, `ReportCommands`, `SectionsStep`, dialog, `ReportNoteItem`, `reportNoteRefusalCopy`, docs | Domain: which notes go, resolved before the edit, with **removal and a new order in one save**. Port: only they are deleted, a later one too; a refused edit deletes none, and **after a save with an outdated version the notes are still there, also after the next save of the same request**. `.test.ts`: the three messages. One component test: failed count, Cancel keeps the place; one that the text stays after a refusal | thorough: deletes other people's texts |

**Feature `epic-6687-b-then-and-now-sections` (S1b #7053)**

| Slice | Delivers | Main files | Tests | Rigor |
|---|---|---|---|---|
| **B1** | Add, remove and move the summary and the metrics of Then & Now, each once. From here on the list names only what is in the report | `ReportSections`, `ThenAndNowTemplate`, `ReportChangeFields`, both report inputs, `shownSections`, `thenAndNowSections`, `sectionsDraft`, `thenAndNowDraft`, `summaryLines`, `createdReportEvent`, `useBulkReportCreation`, `ReportPrintDocument`, the line with the days | Domain: the list decides; the shown list written from it, and read back after the older release changed it (property over both lists: a metric is in the report exactly when the shown list has it, once). D10 with the released page's request. Port: remove and add again, never captured stays refused, summary alone is accepted, a save that names neither sections nor shown metrics changes no section. `.test.ts`: draft, days line, the "report created" event of one and of several units names metrics only and leaves the list out when there is none | thorough: changes what decides |
| **B2** | Titles for all sections of Then & Now. Add, title and remove Notes sections there too. New Then & Now reports have one only if the user adds it | `ReportSections`, `thenAndNowSections`, panel frame and summary headings, `summaryLines`, print | Domain: titles, several Notes sections. Port: one removal with notes. `.test.ts`: names. The warning and the messages are A4's, not tested again | standard: repeats A3 and A4 |

**>>> Release point (L27 to L29): after B2.** Metrics reports, Notes sections and the new Then & Now go out together. Nothing of live mode is on main then:
**no slice of feature C is integrated before that release is cut.** If C starts earlier, it stays in a lane of its own.

**Feature `epic-6687-c-live-mode` (S2 #7050, S3 #7051)**

| Slice | Delivers | Main files | Tests | Rigor |
|---|---|---|---|---|
| **C1** (S2) | Present any report: charts, notes, summary and panels; keys; full screen or window; how current; docs | `live/LiveMode.tsx`, `LiveStep.tsx`, `liveSteps.ts`, `livePlace.ts`, `liveKeys.ts`, `useFullScreen.ts`, `ChartInAFrame`, header; the event `ReportPresented`: `UsageDataEventName` on both sides, `UsageDataEventShapes` (`EventsThatSayWhichTypeOfReport`), `docs/settings/usagedata.md` | `.test.ts`: steps of both types, skip rule, nothing to show, place when a step goes (the last one too), keys. Component tests: full screen refused; ended by the browser; page left while full screen; loading and failed steps can be passed (Q13); no field or button for notes, also for an editor (Q24); notes are shown though the PDF leaves them out (Q12); Present works without a Premium licence (L16); the event is sent once. Unit: the server takes the event with its type and refuses it without. One step in an existing E2E test | standard: changes no data |
| **C2** (S3) | Go through a list item by item, with the number left, *Next section* and the link to the tracker. In Community too (L16) | `livePlace.ts`, `OneItem.tsx`, `itemList.ts` | `.test.ts`: forward and back (property: back undoes forward), Back after *Next section*, when items are taken over, **an update in between changes neither the items nor their time**, a field read that failed, loading list, words for the number left. The same test as in C1 for the licence covers the items | standard |
| **C3** (S3) | Switch it off per section | `MetricsReportList`, GraphQL list types, the `ReportContent` fragment, `listAsStored` in `metricsReportDraft`, list settings | Domain: stored only when off, kept by an edit. `.test.ts`: switching it alone counts as a change and is sent | standard |

A1 is about two days; its parts are of no use alone. C3 is half a day, the others about a day.

Generated tests only for the two properties named, over small domains: up to 5 metrics, 6 sections, 10 items. Unit and port tests stay below the per-test
limits of the test-writing skill; no host, no container. An existing row that a new domain test makes needless goes.

**Prefactoring, each in a commit of its own before the change.** A1: both templates read the payload through `StoredPayload`, without a change in
behaviour. A2: `PrintedPages` takes the notes out of its own hands. A3: "may be there more than once" moves from the type to the offered section.
C1: the height of `ChartInAFrame` becomes a property. None for A4, B1, B2, C2, C3: they change or add members of classes that own the rule already.

**Architecture tests.** One new row in the existing rules of the Reports module, in A1: outside `StoredPayload`, nobody reads `TemplatePayloadJson`; outside
`Report.For` and `ReportCommands`, nobody writes it **or `PayloadSchemaVersion`**. No exceptions: today's direct readers, `ReportQueries.Layout` (the PDF
choice), `MetricsReportTemplate.Edit` and `.Read` and the two in `ThenAndNowTemplate`, take the payload from `StoredPayload` in A1's prefactoring. Contract between
releases: `UpgradeFromAnOlderRelease` exists; the samples of the released page serve A1 and B1.

**No formal model.** After L26 no claim is left that needs one: nothing waits for anything else, and no order of two writers is promised. The other rules are
pure functions over small lists, which the domain tests and the two properties cover. The maintainer was told and may still ask for one.

**Story texts.** S1b is #7053. In #7049, "in any report" means: every report has its Notes section and it can be moved; adding several and removing one is for metrics
reports there, and for Then & Now in #7053.

## Wave: DESIGN / Expensive tests in the area

Times come from the CI artifacts `test-timings-backend` and `test-timings-frontend` of the run of 2026-12-29, as noted in earlier feature records. "Unknown": no
record found. If the repository variable `LIGHTHOUSE_TEST_TIMINGS` is on then, they are filled in from the latest run at the start of DELIVER.

| Test | Seconds | Plan |
|---|---|---|
| `ReportNotesWireContractTest` (host) | 11.1 | Stays a wire contract. A3 moves its rows about rules (text missing, too long) to the domain test and adds one for `no-notes-section` |
| `ReportsWireContractTest` (host) | 14.5 | No row added. B1 checks that REST still works through the port test, not here |
| `ReportSectionsOverGraphQlTest` (no host) | 17.2 | B1: rows that repeat a domain rule move to the domain test. Rows on hidden sections keeping their place go: that rule ends |
| `BulkReportOwnerDeletedMidRunOnPostgresTests` (host, Postgres; on the list of tests still to move) | 8.3 | Its subject, a unit deleted during the run, does not change. Left alone |
| `ReportsTab.test.tsx`, `.createWizard` | 6.0, 4.0 | A3, B1: rules of the draft to `.test.ts` |
| `ReportView.editWizard` | 1.9 | A4: one test for the dialog, rules to `.test.ts` |
| `ReportView.exportPdf`, `.failures`, `ReportsTab.exportPdf`, `ReportPrintPage`, `ReportsPage.combinedPdf` | 5.0, 4.3, 4.9, 4.3, 4.7 | A2: rows about which notes are printed to a function; one wiring test stays per entry point |
| `ReportPrintedNotes.test.tsx` (533 lines) | unknown | A2: most becomes a `.test.ts` |
| `BulkReportWizard*.test.tsx` | 3.8 to 4.7 | A3: one row for a Notes section, on the draft. No new render |
| `ReportNotes.add`, `.change`, `.reader` (386, 310, 230 lines) | unknown | A1 rewrites them for the open section and moves texts and grouping to `.test.ts` |
| `ReportView.test.tsx` (934 lines) | unknown | A1 takes the notes out of it |
| `MetricsReport.*.test.tsx` (about 600 lines each) | unknown | C1 and C2 add no render there |

## Wave: DESIGN / Attacks on this design

Each is a walk through the design or the named source, not a run.

| Attack | What it showed |
|---|---|
| A wizard of today sends the Notes entry back as it was read | Refused as `unknown-section` in both types, and an entry left out went to the end. Hence the round trip in A1 |
| A report is saved between A1 and B1 | Without the summary in the list from A1 on, B1 would read it as removed. Hence D3 puts both entries in from the start |
| The list of sections has a shape only a later version knows, then the report is renamed | Stamped version 2, it would have no Notes section for good. Hence D4 |
| A browser tab from before the update saves a Then & Now report | It would drop summary and notes without a word. Hence D10 |
| REST renames a report whose Notes section was moved down | The first form of D10 put it back in front. Hence "keeps its place" |
| A new Then & Now report whose wizard names its metrics | `Starting` runs the edit rule, which put summary and Notes last. Hence "on create" in D10 |
| In A2, somebody adds a hidden metric again | Had the answer stopped naming it, the button would do nothing. Hence "until B1" in D9 |
| In A1, somebody removes the last chart and the Notes row remains | Save would be open. Hence D7 in A1 |
| A save is refused with an outdated version, and the same request saves something else | The waiting note deletions would be written then. Hence the row on `DiscardPendingChanges` |
| The data is refreshed while the team is at item 3 | Old items under a new time. Hence D42 |
| The older release unticks a metric that is in the list | List and column would disagree. The column wins for metrics (D9) |
| The first Notes section is removed and another moved up in one save | Notes with an empty column would count as the other section's, and stay. Hence "before the edit" in D13 |
| A note is added after the warning | Deleted with the others at Save (L26) |
| A note is stored while the save runs | Stays in the table, shown nowhere (D14) |
| An author deletes a note while its section is being removed | The save that finds it gone goes on: `SaveWithRetry` forgets rows that no longer exist. Read, covered by no test today; A4's port test adds the row |
| A removed section's number is given to a new one | A late note would land under the wrong title. Hence random ids in D2 |
| A report whose Notes sections were all removed, and notes cannot be loaded | The PDF failed although it prints none. Hence D17 |
| Summary removed | Nobody on the page knows the days of Then and Now. Hence the line in sketch 2 |
| The reader presses the browser's Back in live mode | The browser would stay in full screen on another page. Hence D24 |
| The reader leaves before full screen has started | It would start afterwards. Hence "also when it only starts after that" in D24 |
| One extra field cannot be read | The list would never be "ready". Hence D43 |
| Notes load while live mode stands on an untitled Notes section, and there are none | The step goes; D22 moves to the next one, not to the first |
| A click on a point opens the list of items on top, then an arrow key | React passes the key up to live mode although the other dialog is open. Hence "comes from another dialog" in D26 |
| A tab stays open over night and is then presented | It shows yesterday's numbers with yesterday's time (D29). Same as the page |
| The unit is refreshed while Then & Now is presented | "Data updated 09:12" over numbers of 09:05. Hence "As of" in D29 |

## Wave: DESIGN / Risks and what is not verified

| Risk | Answer |
|---|---|
| Full screen in the Standalone app | **Not verified** on any system. Read: no setting in `tauri.conf.json` or the app's rights concerns it. WebKitGTK on this machine (2.54) allows it by default when asked outside the app. Whether the Tauri window follows, and macOS (from 11.0) and Windows, is unknown. C1 tries it by hand on Linux; the filled window is the answer otherwise |
| A tracker link in full screen | In some browsers the new tab ends full screen and so live mode (L24). Coming back, the team presses Present again and starts at the first section |
| Embedded in another page | Full screen needs the other page's permission. Without it: the filled window |
| `chart` may be empty in the answer for a metrics report | Harmless: metrics reports are not released |
| From B1, the first save of a report drops the remembered place and numbers of a hidden metric | Accepted: "removed" is what the other report type does. Added again, it starts with the usual numbers. The captured values stay |
| A1 is the largest slice | Its pieces are of no use alone. Its first commit, the prefactoring, already takes out a part |

## Wave: DESIGN / Open questions for the maintainer

None that blocks. For the sketch review at the start of DELIVER: the line with the days when a Then & Now report has no summary (sketch 2), and that the
summary's "Improved: ..." names a metric by its own title.

## Wave: DEVOPS (2027-01-02)

**Platform risk: none of note.** One new column that may be empty, made with the CreateMigration script for both databases. No new process,
setting, service or external call. Rolling back to the release before works as the rollback table in DESIGN says. Live mode runs in the
browser only.

**Usage data** (confirmed by the maintainer, 2027-01-02):

| What | Decision |
|---|---|
| New event | **A report was presented**, `ReportPresented`, the next free number of `UsageDataEventName`. Counted once each time somebody chooses Present and the first section shows. It is not counted again for moving between sections or back to the first |
| What it carries | The report's type from the existing closed list (`ThenAndNow`, `Metrics`), as opening and exporting a report do. Never its name, its unit, its sections or how many were shown |
| Going through a list item by item | No event. It is on by default, so a number would mostly say that a report has a list |
| Slice | C1, which also lists the event in `docs/settings/usagedata.md` |
| Notes | "A note was added to a report" stays as it is. No title, no section and no number of sections is sent |
| Sections named in "A report was created" | The event names the metrics a Then & Now report shows, from a closed list, and the server refuses an event with a word it does not know. **The summary and Notes sections are left out of it**, and the list is left out whole when no metric is in the report, since the server refuses an empty one. Until B1 the event is made from the shown metrics, which never hold either; B1 changes its source and tests it |

What the event is for: whether live mode is used, and with which type of report. It also informs the decision on S4 (L15).
