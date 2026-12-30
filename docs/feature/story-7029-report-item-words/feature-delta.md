# Story 7029: reports use the item words of their own level

## Maintainer decisions (2026-12-30)

- Route: `/nw-bugfix` on nwdes, one slice, in the main checkout. DISCUSS, DESIGN and DEVOPS are skipped on the maintainer's word.
- Rigor: `standard` (author roles on sonnet, reviewers and examiner on haiku).
- In scope: the Then & Now report (page and PDF), and the "Feature Size" measure of the metrics report.
- Only words change. Layout, numbers and stored reports stay as they are, so no further UI sketch is needed.

## Cause

- `ReportPanels.tsx` and `closedLineOf` in `summaryLines.ts` read the global Work Item terms, whatever the level of the report's unit.
- `measureWords` in `sectionName.ts` reads the global Feature term, while the name of the size chart already uses the unit's level.

## Decided shape

- The words come from the existing `useLevelItemWords` / `useItemWordsOfUnit`. No new source of words.
- The size measure is worded with the existing `sizeTitleOf`, the same function that names the size chart.
- Metric names a user sets under Terminology (Cycle Time, Work Item Age, WIP, Throughput) stay instance-wide terms.
- On the lowest level the words are that level's own item words, for example Tickets where level 1 was renamed to that.
- While the levels are being read, the stand-in of `useLevelItemWords` shows, as everywhere else.
- A PDF is kept, so it never prints the stand-in: `usePrintPagePorts` counts the levels as part of the words it waits for,
  and a failed read of the levels is a failed read of the words, with the existing Retry asking for both again.
- The size measure is not offered on the lowest level, so it has no wording to decide there.

## Checklist answers

- Contexts: Reports only. No new term, event, edge or API; ADR-270 stays as it is.
- Usage data: N/A, because no new capability is added.
- RBAC and clients: N/A, because only frontend words change.
- Expensive tests in the area: only what the slice touches; the rule is tested on functions and hooks, with few renders for the wiring.
