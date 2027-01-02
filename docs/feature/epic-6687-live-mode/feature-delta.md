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
| L9 | A report can have several Notes sections. They do not count as the one section a report needs: a report of notes only is refused | Proposed |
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
| Q1 | After the update, every existing report has a Notes section at the top. It holds every note written before, with its text, day, author and edit day | Confirmed (L3, L13) |
| Q2 | A Notes section can be added, titled, moved and removed in every report type | Confirmed (L2, L5) |
| Q3 | A report shows each Notes section at its place, with its own notes | Confirmed |
| Q4 | The PDF prints all Notes sections that hold notes, or none, as the report is set | Confirmed (L4, L19) |
| Q5 | A note added, changed or deleted in a section that somebody else has just removed is refused with a reason, and the typed text stays in the field | Proposed |
| Q6 | When the notes of a section cannot be loaded, that section says so and offers Retry. The other sections still show. A PDF that should print them is not made | Proposed, as today |
| Q7 | Whoever may read but not change the report sees the notes and no field to write one | Proposed, as today |
| Q8 | A caller that adds a note without naming a section still succeeds as long as the report has a Notes section. It goes into the first one. Without a Notes section in the report it is refused with a reason | Proposed, keeps the existing API working |
| Q20 | Removing a Notes section that holds notes asks first and names their number. If the number cannot be read, the section cannot be removed; the wizard says so and offers Retry. Nothing is deleted until the report is saved | Confirmed (L14); the moment of deletion and the failure are Proposed |
| Q21 | A note added to the section after the wizard was opened is not deleted unseen: saving is refused and the wizard shows the new number | Proposed |
| Q22 | A new report without a Notes section shows nothing about notes on its page or in its PDF. This holds for reports started from a template too: the ready-made ones bring no Notes section | Confirmed (L13) |

**Live mode**

| # | Promise | Status |
|---|---|---|
| Q9 | Present shows the report's sections full screen, one at a time, in the report's order | Confirmed (Epic) |
| Q23 | It starts with the first section. A Notes section without notes and without a title is skipped and not counted in "2 / 4" | Confirmed (L17); the start and the count are Proposed |
| Q24 | Live mode offers no field or button to write, change or delete a note | Confirmed (L18) |
| Q25 | On a Then & Now report the summary of both windows comes first, before the sections. It is no section of its own | Proposed |
| Q10 | Keys and buttons go forwards and back. Leaving full screen in any way, Escape included, leaves live mode and returns to the report. Forward on the last section stays there | Proposed |
| Q11 | A section fits the screen without scrolling, except a list or notes longer than the screen, which scroll inside the section | Proposed |
| Q12 | Notes are shown in live mode whatever the PDF setting says | Proposed |
| Q13 | A section still loading shows that. One that cannot be loaded says so, offers Retry, and does not stop the reader from moving on. A Notes section whose notes are loading or failed is shown, not skipped | Proposed |
| Q14 | Live mode always says how current the data is | Proposed (R3 of DISCOVER: freshness matters for a daily) |
| Q15 | If the browser refuses full screen, live mode fills the window instead | Proposed |
| Q16 | A section with a list is first shown whole, chart and list, then item by item, one item large, in the list's order, with the columns the list has. This can be switched off per section. Only metrics reports have lists (R19) | The steps are Confirmed in DIVERGE; the switch is Proposed |
| Q26 | The items and their order stay as they were when the list was first shown, so an update in the background never changes the item in front of the team | Proposed |
| Q17 | A list without items is one step that says so | Proposed |
| Q18 | No person from the data of an item is shown unless the list has a column that holds one. The author of a note is shown (L20) | Confirmed (R4) |
| Q19 | A report that runs by itself moves on after a set time, starts again after the last section and fetches new data. When new data cannot be fetched, the old stays with its time and a warning, never as if it were current | Not promised yet (L15) |

**Exploration judgment:** no model run. The places with an order of their own are a note written while its section is being removed
(Q5, Q21); DESIGN settles them with one check when saving. S4 would need a model (timer, refresh and key press at once), if it is taken up.

## Wave: DISCUSS / Slices (proposed; S4 as the last one is confirmed)

| Slice | What the user can do | Needs | Size |
|---|---|---|---|
| **S1** | Put Notes sections with a title anywhere in any report, and find earlier notes in one at the top. The PDF follows | nothing | L |
| **S2** | Present a report full screen, one section at a time, with the keys | S1 | M |
| **S3** | Go through a list item by item | S2 | M |
| **S4** | Let a report run by itself, with fresh data and "as of" | S2 | Not sized; decided after S3 (L15). No DESIGN before that |

ADO Stories: S1 #7049, S2 #7050, S3 #7051, S4 #7052 (created 2027-01-02).

**Notes come first.** The draft of 2027-01-01 had full screen first. Since L3 the notes of a whole report disappear. With S1 done, live mode
knows sections only and never has to place the old notes. S1 is of use without live mode. It also lets metrics reports ship with
Notes sections from their first release, if S1 is done before that release.

S1 is large because it holds the move of the notes: taking them out of the page and putting them into a section cannot be released apart.
The walking skeleton of live mode is S2.

## Wave: DISCUSS / Not in this Epic

A screen that stays signed in without a person (no request known); anything for AI beyond L6; notes attached to a chart; titles for the
metrics of Then & Now, which have none today; writing notes in live mode; "needs attention" rules (R5, Signals #5935); sending reports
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
