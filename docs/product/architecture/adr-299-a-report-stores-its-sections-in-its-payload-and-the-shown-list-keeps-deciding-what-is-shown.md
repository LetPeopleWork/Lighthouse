# ADR-299: A report stores its sections, their settings and their order in its payload, and the shown list keeps deciding what is shown

- **Status**: Accepted (2026-12-26, by the maintainer; proposed 2026-12-23, DESIGN of epic-6707-report-parts)
- **Date**: 2026-12-23
- **Feature**: epic-6707-report-parts (ADO Epic #6707, Stories #6956, #6957, #6958)
- **Changed**: 2026-12-27, Arrivals offers numbers too (`total`, `perDay`), decided by the maintainer on 2026-12-26: rule 2, rule 5, rule 6 and example (b)
- **Deciders**: the maintainer (what a section is, decisions P1 to P14); the solution architect (the stored form)
- **Builds on**: [ADR-219](./adr-219-a-report-is-an-owner-scoped-record-with-a-template-payload.md) (common columns plus a payload whose
  members are only ever added)

## Context

A Then & Now report shows up to five metrics. The user can switch each one on or off, and nothing else. Epic 6707 lets
them choose the numbers inside a metric, the order of the metrics, and whether the report's notes are printed. The next
report type (#6299) will be made of charts and item lists, with other settings per kind and possibly two lists in one
report. So the stored form must know a section by something other than its metric name.

Facts from the code:

- `ShownMetricKeysJson` holds the shown metrics **in the order they were ticked**. No screen uses that order; every one
  draws in catalogue order. So it cannot be read as the order the user wants.
- `ThenAndNowTemplate.Edit` edits the stored payload as a JSON tree. Members it does not know survive. Every released
  version that has reports works like this.
- Then is captured for every metric at creation, with all of its numbers, shown or not.
- A report row has one concurrency token, checked on every edit.

Qualities, in order: a saved report never changes by itself; safe to roll back; room for #6299; small.

## Decision

1. **Two new optional members in `TemplatePayloadJson`: `sections` and `notesInPdf`.** No new column, no migration, and
   `PayloadSchemaVersion` stays 1.
2. **A section has an `id`, a `kind` and `settings`.** Its place in the list is its place in the report. For kind `metric`
   the id is the metric key and the only setting is `numbers`. Arrivals offers `total` and `perDay`; `perDay` shows or
   hides Arrivals per day and Throughput per day together, and the gap between them is always shown.
3. **A section never says whether it is shown.** `ShownMetricKeysJson` keeps deciding that. Hidden sections stay in the list,
   which is where their place is remembered.
4. **`notesInPdf` is one choice of three**: `none`, `with-names`, `without-names`. Missing, or a value this version does
   not know, reads as `none`.
5. **Reading** gives every metric this version knows exactly once: first the stored sections in their order, then the
   metrics without a stored section, in catalogue order. A section shows the stored numbers this version knows; if there are
   none, it shows all of them. A report without `sections` therefore reads as all numbers, today's order, no notes. An Arrivals entry stored without
   settings reads as both of its numbers.
6. **Creating** always writes the sections out, with the starting numbers of that day (P9) where the request names none; for Arrivals both.
   A later change of the starting numbers changes no saved report.
7. **Editing** without `sections` leaves them as stored. The same holds for `notesInPdf`, an unknown value included. With
   `sections`, the named sections come first in the order asked, then every stored section the request did not name. So a caller
   that changes the order names **every section it was given, hidden ones too**; the wizard does. A named section whose numbers
   are asked for exactly as they read now keeps its stored entry untouched. Otherwise it gets the numbers asked for, and
   the numbers and settings this version does not know stay with it.
8. **An edit also keeps shown keys this version does not know.** The answer leaves them out, so the caller cannot send
   them back. The stored shown list becomes the keys asked for, then the stored unknown ones. The template therefore
   hands back the shown list to store together with the payload; today `ReportCommands` writes the list as it was sent.
9. **Two kinds of unknown stay apart.** A section or number written by a later version is left out of the answer, logged as
   unknown metrics are today, and kept on edit. A number this version knows but the report never captured is shown with
   a dash and "Not captured for this report", as today.
   One exception: `settings` or `numbers` stored in a shape this version cannot read at all, such as a text where a list
   belongs, is kept until somebody changes the numbers of that section. The new numbers then take its place.
10. **No stored value of these two members can make a report unreadable.** In `ThenAndNowPayload` both are held as raw
    JSON (`JsonNode?`), not as a list of records, an enum or a string, so any later shape can be read. `ReportSections` takes from it
    what it understands: an entry without a text `id` and `kind` is skipped, `settings` or `numbers` of another shape
    count as naming no known number (rule 5), and a notes value that is no known word is `none`. An edit without the
    member keeps it as it was.
11. **One owner in the domain.** `ReportSections` in `Modules/Reports/Domain` holds rules 5 to 10 and the refusals:
    `no-number-shown`, `unknown-number`, `unknown-section`, `duplicate-section`. `ThenAndNowTemplate` asks it. Which numbers
    exist, and which a new report starts with, comes from each `IReportMetric`.
12. **The answer carries the finished sections.** The server sends `sections` complete, so the browser holds no copy of rule 5.
    `shownMetricKeys` stays on the wire with its meaning. All values are still sent, hidden ones too: hiding is a choice
    of what to show, not a permission, and the header needs them for its warning.

### On paper

**(a) A report from before.** Shown list `["wip","cycle-time"]`, payload without `sections`. It reads as Cycle Time, then
WIP, all numbers, no notes. Renaming it writes no `sections`.

**(b) A new Then & Now, WIP first, Work Item Age hidden, notes with names.**

Shown list: `["wip","cycle-time","throughput","arrivals"]`. Payload, beside `thenWindow` and `captures`:

```json
"sections": [
  { "id": "wip", "kind": "metric", "settings": { "numbers": ["median", "max"] } },
  { "id": "cycle-time", "kind": "metric", "settings": { "numbers": ["p85", "p50"] } },
  { "id": "work-item-age", "kind": "metric", "settings": { "numbers": ["median", "max"] } },
  { "id": "throughput", "kind": "metric", "settings": { "numbers": ["total", "perDay"] } },
  { "id": "arrivals", "kind": "metric", "settings": { "numbers": ["total", "perDay"] } }
],
"notesInPdf": "with-names"
```

**(c) A later #6299 report, one chart and two item lists.** Shown list: `["p1","p2","p3"]`. Payload:

```json
"sections": [
  { "id": "p1", "kind": "chart", "settings": { "chart": "cycle-time-scatterplot", "showSleLine": true,
      "showPercentileLines": true, "showOutliers": false } },
  { "id": "p2", "kind": "item-list", "settings": { "list": "oldest", "count": 10 } },
  { "id": "p3", "kind": "item-list", "settings": { "list": "blocked" } }
]
```

The form holds: two sections of one kind differ by id, and each kind has its own settings. **Not built now**: ids that are
not metric keys, the kinds `chart` and `item-list` and their settings, adding and removing sections, the same section twice, a
time range per report. In #6299 the column name `ShownMetricKeysJson` will be too narrow for what it holds; it can stay.

### Going back to an older version

The older version opens the report from the shown list, shows all numbers in its own order, and prints no notes. An edit
there rewrites the name and the shown list and leaves `sections` alone. After the next upgrade the shown list says what is
shown and `sections` says how and where. **Neither can contradict the other, because no fact is in both.** A report created
by the older version has no `sections` and reads by rule 5.

**What is kept depends on the version that edits.** From this version on, an edit keeps the sections, numbers, notes choice
and shown keys it does not know. The versions released before it keep the payload, but overwrite the shown list with what
they were sent. If one of them edits a report that shows a metric only a later version has, that metric is hidden after the
next upgrade. Its values, numbers and place are still there, and ticking it brings it back. Released versions cannot be
changed. This Epic adds no metric, so going back from it to any of them hides nothing.

If a version that knows more sections wrote the report and this one reorders it, the unknown sections end up last. Accepted:
the sections are still there, and the user can move them after upgrading.

## Alternatives considered

- **A column `PartsJson` of its own.** Clear to see in the table, but needs a migration on both databases for data nobody
  queries. ADR-219 put a type's own data in the payload for that reason. **Rejected.**
- **`sections` as the only truth, with "shown" inside each section**, and the old list written along for older versions. One
  list to read, but the same fact is stored twice. After a rollback an older version changes only the old list, and then
  a rule must guess which one is newer. **Rejected.**
- **A settings map beside the shown list** (`{"wip": {"numbers": [...]}}`). The smallest change for Story 1. It knows a
  section by its metric name only, so two item lists cannot exist, and it has no order. **Rejected.**
- **Order taken from the shown list.** Its stored order is the order of ticking, so existing reports would change by
  themselves; and a hidden metric would have no place. **Rejected.**
- **A child table with one row per section.** Rows can be locked and queried one by one. Nothing needs that; settings would
  be JSON anyway; and it adds a table, a cascade and a migration. **Rejected.**

## Consequences

- **Good**: no migration; a rollback loses no stored section or value; the existing token covers sections, order and the notes choice, because
  they are on the same row.
- **Good**: #6299 can add kinds without a new stored form.
- **Cost**: what a report shows is read from two places, the shown list and `sections`. `ReportSections` and one answer hide
  that from every reader.
- **Room for more**: `numbers` is the only setting now. Another one, such as a percentile the user adds in a metrics
  report (#6299), is a new member of `settings` and needs no new stored form.
- **Cost**: a stored word such as `median` is now a promise. Renaming a number of a metric needs care.
- The new members are in the GraphQL schema only (ADR-301). The REST answer and the OpenAPI document do not change.

## Enforcement

- Generated tests on `ReportSections`: an edit that names sections loses nothing a later version wrote and leaves unchanged
  numbers as stored; each known metric is read exactly once; a shown section always shows a number.
- One test at the service port edits, with name and shown list only, a stored row a "later version" wrote: an unknown
  shown key, section, number and notes value. It opens, and all of them are still on the row.
- One test reads rows whose `sections` or `notesInPdf` have another shape.
- `ReportsMembership.cs` and the layer list in `ReportsModuleBoundariesArchUnitTest.cs` name the new types.
