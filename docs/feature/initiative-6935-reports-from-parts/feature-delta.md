# Feature Delta: initiative-6935-reports-from-parts

**ADO**: Initiative #6935 *Metric Reports and Support Daily Mode*, with Epics #6707 *Choose what a report shows*, #6299
*Custom Metric Reports* and #6687 *Live mode: present a report*. Planned order: #6707, #6299, #6687. Each Epic ships on
its own.

**Waves**: DISCOVER and DIVERGE (2026-12-23, docs only, shared by the three Epics; see `diverge/`). DISCUSS and
DESIGN then run per Epic.

**One line**: a report is an ordered list of parts, each part has its own settings, and live mode presents the parts in
order.

**Confidentiality**: a customer showed us their own stand-up tool. Its screenshots, the names, items and wording in them
stay out of this repository. The customer also asked that we do not build a full copy of it.

## Wave: DISCOVER / Maintainer decisions (2026-12-23)

| # | Decision |
|---|---|
| R1 | The customer's tool is inspiration. We support what they use it for and do not rebuild it one to one. |
| R2 | A report is made of parts. The metrics a Then & Now report can switch on and off today **are already its parts**; #6707 may later let each be configured further. No second concept beside them. |
| R3 | #6299 brings the existing metrics into a report as parts. A Daily could show the Work Item Aging chart and then go through the top X items in a chosen order. |
| R4 | Data such as an assignee comes through an **additional field** the user configured, not through a new built-in field. |
| R5 | "Needs attention" rules and red/amber/green elements belong to Signals (#5935) and come later. |
| R6 | ~~Opening and closing questions around a daily are interesting but not for now.~~ Replaced on 2027-01-02: Notes sections carry them, see L1 in `../epic-6687-live-mode/feature-delta.md`. |
| R7 | Reports with charts are wanted: people have asked for them, and they are often used in PowerPoint and management decks, so reports with charts bring great value there. |
| R8 | How an assignee comes out of an additional field is accepted as it is. We look again once a first version is out; it is not work for these Epics. |
| R9 | Copying a chart as a picture is not needed for now (answers D2 of the DIVERGE). |
| R10 | One new report type next to Then & Now, built from parts the user picks, configures and moves up or down. No Daily report type: a Daily is a ready-made **template** the user then changes freely. This replaces the recommendation of the DIVERGE (two fixed types). |
| R11 | One time range per report, a setting: a number of days back, always ending today. A report for a specific past period (last November) may come later and must stay possible. |
| R12 | Settings per part stay few at first, but the concept and its storage exist from the start. |
| R13 | Later idea, not now: Premium users build their own templates and share them. |
| R14 | #6707 comes first: it builds the parts and their settings on the existing Then & Now reports and can be released alone. #6299 follows and builds on it. #6299 and #6687 hold until #6707 is built. |
| R15 | Community allows one report of the new type per unit, like every report type. |
| R16 | Charts get settings too, for example whether to show the SLE and percentile lines, or outliers. This is key to making reports useful. (Built in #6299; the parts of #6707 must be able to carry such settings.) |
| R17 | Printing a report's notes is an option the user can switch on; it belongs to #6707. |
| R18 | #6707 is designed against a chart and two item lists in one report, on paper, and builds only what Then & Now needs. |
| R19 | Items behind a number are not shown in Then & Now. A list of items is a part of its own and comes in #6299, as tabular data beside a chart. |
| R20 | No comparison of the last day of Then and Now. |

To be decided (raised by the maintainer, not settled): a part that shows the **details** of a list, where the user selects
what to see of each item.

## Wave: DISCOVER / Evidence

| # | Observation | Source | Strength |
|---|---|---|---|
| E1 | A daily that goes oldest item, pace percentile, blocked, then the tracker; the table used for it is gone and the habit with it | Customer workshop 2026-11-06 (#6687) | One organisation, past behaviour |
| E2 | A customer built and runs their own stand-up tool: a short list of items with why each is there, walked through one by one, no chart, thresholds partly from Lighthouse | Comment on #6707 (2026-12-23) | Strong on the problem: they built a workaround. May be the organisation of E1 |
| E3 | The Then & Now report shows too many numbers; two measures per metric would do | One early adopter (#6625, #6649) | One informant |
| E4 | Views should start from a question and grow | One early adopter (#6253) | One informant, a wish |
| E6 | People have asked for reports with charts, and often put them into PowerPoint and management decks | Maintainer, 2026-12-23 | Several people, second hand; count and names not recorded |
| E5 | Items behind a report's numbers should be visible, so the numbers are trusted | #6699 | Stated intent, no user evidence recorded |

The questions prepared for the customer call in the week of 2026-11-30 (comment on #6687) have no recorded answers.

## Wave: DISCOVER / What exists today (code, 2026-12-23)

- **Parts are bare names.** A report stores `ShownMetricKeysJson`, a list of metric keys (`Models/Reports/Report.cs`). A
  part has no settings of its own, and the panels are listed in catalogue order (`panels/reportPanelRegistry.ts`).
- **A live report fits the stored shape.** ADR-219 already allows a template that stores only its definition and no
  captured values.
- **Frozen and live parts differ.** Then & Now cannot show a metric that was not captured when the report was created. A
  live part has no such limit. Within Then & Now only Then is frozen; Now is worked out on every read, so a list of items
  behind a Now value cannot contradict it, and one behind a Then value can.
- **The charts are tied to the Metrics tab.** One screen loads the data and one function draws every widget
  (`MetricsView/BaseMetricsView.tsx`, `widgetNodes.tsx`). The print page may ask only for the report, the Team and the
  Portfolio (`Reports/print/printReadPort.ts`), so it cannot print charts yet.
- **Community allows one report per owner and report type** (`ReportCapPolicy.cs`). ADR-219 still says two.
- **The item list has most of what a daily needs**: age, age band, SLE risk, time in state, blocked since, estimate
  (`WorkItemsDialog/workItemsDialogContexts.ts`). Of the additional
  fields it can show only the one set as the estimate; the user cannot pick others.
- **Additional fields are stored per item but are not made for people yet.** The Jira reader takes a field object's
  `value` or `name` and otherwise stores the whole object as text (`Jira/IssueExtensions.cs`, `GetObjectDisplayValue`).
  Inference, not tried: a Jira Cloud user object has neither, so an assignee would be stored as raw JSON, possibly with an
  email address. Azure DevOps stores the value's plain text form (`ExtractFieldValue`); what that gives for a person is not
  known. Community allows one additional field per connection.

## Wave: DISCOVER / Verdict

| Epic | Verdict | Why |
|---|---|---|
| #6687 Live mode | VALIDATED, medium | E1, E2: people do this today with tools of their own |
| #6707 Report-part settings | VALIDATED, low | E3 only, but small and easy to undo |
| #6299 Custom Metric Reports | VALIDATED, medium, for charts in a report (first written as MORE_EVIDENCE, corrected the same day by R7) | E6, with E1 and E2 for the parts a daily needs. Epic #6298 asked for three answers to "the last time you showed Lighthouse numbers to someone else, what did you send?" before #6299 starts DISCUSS; E6 answers it in substance (charts, in decks), without a count. To confirm at DISCUSS |

Two uses now carry the initiative: a **live** one (the daily) and a **static** one (charts taken into a deck).

Riskiest assumptions, most risky first:

1. A chart followed by the top X items serves a daily as well as a list of items with the reason each is there. Wrong if
   the customer says they would keep their own tool. Cheapest test: show them a sketch.
2. One idea of a part fits a frozen Then & Now metric, a live chart and an item list. DIVERGE tests this.
3. Data as of the last update is fresh enough for a daily. Ask the customer.

## Wave: DISCOVER / Open for DIVERGE

- What a part is, and how its settings work, for a frozen metric, a live chart and an item list alike.
- Whether the details of a list are a part of their own, a setting of the list, or what live mode shows when it steps
  through the list.
- Whether live mode steps through parts only, or also through the items inside a part.
- What the user starts from: an empty report, or a ready-made selection such as a Daily.

Earlier decision to respect: the Daily Flow Review skill (Story #6246) never names a person. R4 leaves it to the Team to
show one; nothing shows a person by default.
