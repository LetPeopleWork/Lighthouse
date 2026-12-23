# Feature Delta: epic-6707-report-parts

**ADO**: Epic #6707 *Choose what a report shows*, first of three under Initiative #6935. Discovery, comparison of
directions and the maintainer's decisions R1 to R20: `docs/feature/initiative-6935-reports-from-parts/`.

**Waves**: DISCUSS (2026-12-23), reviewed once: conditionally approved, all findings worked in. DESIGN is next.

**One line**: a Then & Now report is made of parts. Its creator chooses which numbers each part shows, in which order the
parts come, and whether the notes are printed.

**Job**: `job-flow-coach-put-together-the-report-a-reader-needs`. Persona: `flow-coach`, also `delivery-lead-rte`.

## Wave: DISCUSS / Request (maintainer, 2026-12-23, verbatim)

> one thought: even the now and then has already different "parts", the parts are what we can toggle on and off, and in future (epic 6707) may also more specifically configure.

> it's important that the concept exists as we need to be able to store this.

> we could use to build the "parts" and the "part-settings" already based off the existing then-and-now reports. I th ink this adds value, and givese us runway, could also be released independently if needed.

> the sketch in general works for me, seems reasoanble. notes with the author names, with an option to leave the names out?

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| P1 | The metrics of a Then & Now report are its parts. Each part has its own settings and a place in the order | Confirmed (R2, R12, R14) |
| P2 | Cycle Time, Throughput, WIP and Work Item Age let the user choose which of their numbers are shown | Confirmed (sketch) |
| P3 | Existing reports look the same until someone changes their parts. Editing something else, such as the name, changes no part | Confirmed (sketch) |
| P4 | A shown part shows at least one number | Confirmed (sketch) |
| P5 | Arrivals has no choice of numbers at first: its panel reads as a whole, started against finished | Confirmed (sketch) |
| P6 | Parts move with "move up" and "move down" | Confirmed (R10, sketch) |
| P7 | Notes can be printed. Author names are printed too, and can be left out | Confirmed |
| P8 | No items behind a number and no last-day comparison | Confirmed (R19, R20) |
| P9 | New reports start with two numbers per metric: Cycle Time 85th and 50th; Throughput total and per day; WIP and Work Item Age median and max | Confirmed |
| P10 | The header's "Improved" and "Got worse" judge only the numbers that are shown, so header and panels never disagree | Confirmed |
| P12 | When a shown metric has hidden numbers, the header says so: as information by default, as a warning when a hidden number got worse | Confirmed, including the rule "any hidden number that got worse" |
| P13 | The note is a visible line of text, never a tooltip, and reads the same on screen and in the PDF; its icon only supports the text. The warning names the metric and the number ("Not shown, but got worse: WIP (Average)"). A metric that is switched off as a whole is not mentioned, as today | Confirmed; the wording is Proposed |
| P11 | Whether notes are printed, and with names, is saved with the report. Off for existing and for new reports. Once notes are on, names are on until switched off | Confirmed |

## Wave: DISCUSS / Sketch (the wizard's existing metrics step)

```
Parts
[x] Cycle Time       [ ] 95th [x] 85th [ ] 70th [x] 50th       [up][down]
[x] Throughput       [x] Total [x] Per day                     [up][down]
[x] WIP              [ ] Average [x] Median [ ] Min [x] Max    [up][down]
[ ] Work Item Age                                              [up][down]
[x] Arrivals                                                   [up][down]

[x] Include notes in the PDF
    [x] With author names
Name  [ Then & Now, 90 days to 23 Dec 2026 ]
```

Reuses the step's checkboxes. The same step serves creating one report, creating for several Teams and Portfolios, and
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
- Given I create reports for several Teams and Portfolios, then each gets the same choice.
- Given hidden numbers and none of them got worse, then the header carries a short note that some numbers are hidden.
- Given a hidden number that got worse, then that note is a warning and names the metric and the number, on screen and in the PDF.
- Given nothing is hidden, then there is no note.
- Given no number can be compared, so the header shows only a dash, then the note about hidden numbers is still there.
- Given Throughput is hidden or shows only one number, then the header still says how many items closed, and Arrivals still
  shows Throughput per day. Both are context of their own, not a hidden number.
- Given someone else changed the report since I opened it, then my save is refused as today and nothing of theirs is lost.
- Given a report saved by a later version with a number this one does not know, then the report opens without it.
- Given a reader without write access, then they see the chosen numbers and no control to change them.

This is the first end-to-end slice: it brings the part, its settings and where they are stored.

### Story 2 (#6957): Put the parts of a report in the order I want

As a flow coach I move the parts up and down, so the report starts with what the meeting is about.

- Given a report, when I move WIP above Cycle Time and save, then the report and its PDF use that order. The header keeps its groups
  (Improved, Got worse, ...) and uses the order within each.
- Given the first part, then it cannot move up; given the last, it cannot move down.
- Given I use only the keyboard or a screen reader, then I can move a part and hear where it is now.
- Given a report made before this change, then it keeps today's order until someone changes it.
- Given a hidden part, when I show it again, then it returns to its place.
- Given I create reports for several Teams and Portfolios, then each gets the order I set.

Depends on Story 1.

### Story 3 (#6958): Print the notes of a report in its PDF

As a flow coach I add the notes to the PDF, so a reader outside Lighthouse gets the context with the numbers.

- Given "Include notes in the PDF" is on, when I export the report, then its notes follow the parts, each with its date and
  its author's name.
- Given "With author names" is off, then the notes carry their date and no name.
- Given the option is off, or the report has no notes, then the PDF has no notes section.
- Given I export several reports as one PDF, then each report follows its own setting and its notes stay with it.
- Given the notes cannot be loaded, then no PDF without them is printed; the export says that it failed. In a PDF of several
  reports the whole PDF fails and names the report, as today when a report cannot be read.
- Given a note without a known author, then it is printed with its date only.
- Given I create reports for several Teams and Portfolios, then each gets the notes options I set.

Replaces the decision of Story #6564 to leave notes out of the PDF. Independent of Stories 1 and 2 apart from the shared step.

## Wave: DISCUSS / What DESIGN must check (R18)

Then & Now is the easy case: every metric appears once and all settings are alike. The stored form of a part must also hold,
on paper, one report with **a chart** (show the SLE line, show percentile lines, show outliers) and **two item lists**
(oldest ten; blocked), in a chosen order. So a part cannot be known by its metric name alone, and settings differ by kind of
part. Build only what Then & Now needs.

Also for DESIGN:
- **A missing setting means "all numbers, today's order, no notes".** New reports get two numbers, so their settings are
  written out when they are created, never derived later.
- An edit that does not mention the settings keeps the stored ones (an open older tab, an older client).
- Two people editing: the report's existing concurrency check must also cover part settings, order and the notes option,
  wherever they are stored.
- Expand-only: today's list of shown metrics stays readable, and an older version must still open the report.
- The print page may read only the report, the Team and the Portfolio (ADR-245 decision 2). Notes need one more read.
- The header reads a metric's lines from the panel definition (`ThenAndNowSummary.tsx`); it needs the chosen numbers.

## Wave: DISCUSS / Not in this Epic

Items behind a number and item lists, charts, templates, the same part twice, a new report type (#6299); live mode (#6687);
last-day values; a link from the PDF back to Lighthouse (in the Epic's text, not part of the agreed sketch; ask at DESIGN).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. Changing parts and the notes option is editing the report: write access on its Team or Portfolio, as today. Reading and exporting stay with read access. Whoever can export can already read the notes on screen |
| Lighthouse-Clients CLI / MCP | The report answer grows by the parts and their settings. Additive, so existing clients keep working. No client work: the clients are to be removed or reworked (maintainer, 2026-12-22) |
| Website marketing surface | N/A for now, because this refines an existing report. Revisit with #6299 |
| Context map (ADR-270) | Touches Reports only. New term: **Report part**, one block of a report with its own settings and place. No new edge and no domain event |
| UI surface (ADR-271) | The Reports tab of a unit and the wizard, already in their target place |
| Improvement backlog | Checked 2026-12-23 across Epics #6508, #6509, #6713 and #6808 by title. No open item needs to come first; #6715 (closed sets of values become enums) touches the same kind of code and can follow |
