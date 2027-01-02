# ADR-310: The list of sections says what is in a report, notes included, and an older report gets its missing sections when it is read

- **Status**: Proposed (2027-01-02)
- **Feature**: Epic #6687, Stories #7049 and #7053
- **Extends**: ADR-305 (metrics report), whose sections already work this way
- **Replaces in ADR-299**: rule 3 (a section never says whether it is shown) and the part of rule 5 that lists every known metric; the part of rule 7
  that keeps sections an edit leaves out and has the wizard name hidden ones; in rule 12, that the answer holds hidden sections. Its rules on
  unknown sections, numbers and shapes, on starting numbers and on the PDF choice stay
- **Changes**: ADR-300, where the notes are printed. Its rule for when they are ready stays

## Context

A report has one list of notes today, apart from its sections. The maintainer decided that notes become a kind of section in every report type,
with a title and a place; that every existing report gets one; that a new report has one only when the user adds it; and that removing one
deletes its notes, other people's too, after a warning. He also decided that Then & Now works with the same mechanics as the metrics report: its summary
and its metrics are sections that can be added, removed, moved and titled, each at most once.

Release 26.12.28.6 stores Then & Now reports with notes. It may run again on the same database after a rollback. It decides what is shown by
`ShownMetricKeysJson` alone. Metrics reports are not released. Migrations only add.

## Decision

```text
1. What is in the payload's list of sections is in the report, in that order, for every report type. An entry has an id, a kind and perhaps a
   title. Kinds: "summary" and "metric" in Then & Now, "chart" in a metrics report, "notes" in both. Removed means: not in the list.
   An entry this version does not know is kept and left out of the answer, as before.
2. "summary" and a metric are there at most once, their id is their name. A new Notes section gets an id that is never used again.
3. No stored report is rewritten. Report.PayloadSchemaVersion tells the two forms apart. 1: read as if "summary" (Then & Now) and "notes" stood first,
   followed by the metrics shown or the charts. 2: the list is complete. Every save writes the list and version 2.
   No list at all counts as an empty one. One function gives out the payload and its version together. Where the list has a shape it cannot
   read, it adds nothing and the version stays 1.
4. ShownMetricKeysJson stays, written from the list on every save. For metrics, reading still follows it: an entry whose metric is not in it
   does not count, and a metric in it without an entry comes last.
5. A save that names shown metrics never removes a summary or Notes section. Without sections, the stored order stays, and metrics come (last) or go
   as the shown list says. With sections, those named take the asked places, and a summary or Notes section that is not named keeps its
   place in the list. Creating runs the same rule on a starting list with these in front. A save that leaves the shown metrics out says all by its
   list: what it does not name is removed. A save that names
   neither leaves the sections as stored; on create it gets the starting list.
6. A note says which section it belongs to: ReportNotes gets one new column, SectionId, which may be empty. Empty belongs to the section
   "notes", or to the first Notes section if "notes" is not there; this version always stores an id. A note whose section is not in the report is not shown.
7. An edit that leaves out a Notes section deletes its notes in the same save. Which notes are its notes is decided by the list as it was
   before the edit.
8. A report needs one section that is not a Notes section.
```

**In two steps.** Until Then & Now lets its list decide (#7053), its list and the answer go on naming hidden metrics, the shown list decides as in ADR-299, a
metric is needed, and its wizard goes on naming the shown metrics beside all sections. Until then the parts of ADR-299 named above stay in force.

**Why no lock**: a note stored in the same moment as its section goes is so rare that the maintainer accepts its loss. It stays in the table, is
shown nowhere, and goes with the report.

**Why rule 4 does not store one fact twice without an owner**: this version always writes both from the list. Only the older release changes one
without the other, and then its change is the newer one.

## Alternatives

- **Rewrite the payloads in a migration.** The data would be in one form at once. But it means changing JSON text in two SQL dialects.
  Postgres has to turn the text into `jsonb` and back, which reorders members and drops one that is named twice. And it does not help with
  reports an older release writes after a rollback: they still need a rule on read. **Rejected.**
- **Keep "hidden" in Then & Now** and only add the Notes entry. A smaller change, but then the two report types remove a section in two ways, which is what
  the maintainer does not want. **Rejected.**
- **A mark of its own in the payload** instead of the version number. Works, but would be a second mark for one fact. **Rejected.**
- **A version number per report type.** Needed only if the types changed at different times. Both change in the first slice. **Rejected.**
- **A table of Notes sections, with a foreign key from the note.** The database would refuse a note for a section that is gone. But order
  lives in the payload, so a section would be stored in two places that a rollback can set apart. **Rejected.**
- **No rule 5**, and accept that a browser tab opened before the update can delete notes by saving. It saves one rule, and the loss would be silent and
  hit notes of other people. **Rejected.**

## Consequences

- **Good**: one way to hold sections. A new report type gets notes, titles, order and removal the same way.
- **Good**: the migration adds one empty column and touches no data. An older release runs on it.
- **Good**: a removed metric can come back, since its captured values are not in the list.
- **Bad**: the numbers chosen for a hidden metric, and its place, are forgotten at the first save once its list decides (#7053).
- **Bad**: rule 3 stays as long as a report of version 1 can exist. It is one function; everything reads the payload through it.
- **Bad**: after a rollback, an older release shows the summary even where it was removed, and puts summary and Notes sections behind the metrics when somebody
  reorders them. Titles and notes are kept.
- **Bad**: a note written by an older release into a report without a Notes section is not seen until somebody adds one.
- **Changed for callers**: adding a note without naming a section still works, into the first Notes section. In a report without one it is
  refused with `no-notes-section`, in a section that is gone with `notes-section-gone`. The REST routes keep their shape.

## Enforcement

- Domain tests for rules 1 to 8, with payloads of the released version as samples.
- Port tests that send back what each wizard sends, what the released page sends, and what REST sends: a rename after a
  reorder keeps the order.
- An architecture rule: outside the function of rule 3 nobody in the Reports module reads `Report.TemplatePayloadJson`; outside creating a report and the
  save in `ReportCommands` nobody writes it or `Report.PayloadSchemaVersion`.
