# ADR-305: A metrics report stores what to show, and its print page may read the charts

- **Status**: Accepted (2026-12-26)
- **Feature**: Epic #6299
- **Relies on**: ADR-245 (print page), ADR-299 (sections), ADR-304 (a chart stands alone)

## Context

Then & Now keeps numbers of the past. A metrics report always shows the last N days up to today, with charts and lists the user picks. Two
questions: what does it store, and who works out its numbers? And the print page may today read only the report, its unit's name and its
notes, which holds no chart.

## Decision

```text
1. A metrics report stores its time range and its sections with their settings. It stores no number.
2. The browser asks Flow metrics for the numbers, with the same reads as the Metrics tab. The Reports module calculates nothing.
3. The server holds the closed list of charts, columns and settings, and refuses what is not on it. Values of a later version
   are skipped when read and kept when edited.
4. Every section has an id of its own. The list of shown metrics holds these ids.
5. The print page may also use the reads of the charts, of the unit and blackout periods they need, of parents' names and of the names of
   additional fields. It still may change
   nothing. In print every read asks anew, whatever is in the cache.
6. It prints when every section has an answer that arrived after the export started. One failed section fails the report, is named, and
   can be tried again.
7. A list belongs to a chart and shows the items behind it, as a plain table, the same on screen and on paper. The kind `item-list`
   that ADR-299 sketched is not used.
```

## Alternatives

- **The server reads the numbers and answers them with the report.** One request, but every chart would exist twice, once for the tab and
  once for reports, and the slowest would hold up all. **Rejected.**
- **Store the numbers, as Then & Now does.** Nobody asked for a frozen report of charts; Then & Now covers the comparison. **Rejected.**
- **Print the report page itself.** It loads sections as they come into view and shows failures one by one; a print needs all or none.
  **Rejected.**

## Consequences

- **Good**: a new chart on the Metrics tab needs one line on the server and one in the browser to be in reports.
- **Good**: no migration.
- **Cost**: an old PDF cannot be made again; opening the report shows today's numbers.
- **Cost**: the list of charts lives on both sides. A test compares them.
- Sending reports on a schedule (#5882) opens the same print page and waits for the same ready mark.
