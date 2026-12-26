# ADR-300: The print page may also read the notes of its report, and is ready only when it has them

- **Status**: Accepted (2026-12-26, by the maintainer; proposed 2026-12-23, DESIGN of epic-6707-report-parts)
- **Date**: 2026-12-23
- **Feature**: epic-6707-report-parts, Story #6958
- **Changes**: decision 2 and decision 3 of [ADR-245](./adr-245-a-printed-report-is-its-own-chrome-less-route-that-prints-once-its-fresh-answer-is-ready.md)
  (what the page may read, and when it is ready). Everything else there and in ADR-255 and ADR-267 stands.
- **Replaces**: the decision of Story #6564 that notes are never printed.

## Context

A report can now say that its notes belong in the PDF, with or without author names (ADR-299, `notesInPdf`). ADR-245
allows the print page three reads and nothing that writes: the report, and the name of its unit through `getTeam` or
`getPortfolio`. An enforcement test also keeps the on-screen notes component and its hook out of the print code, because
they can write.

## Decision

1. **The read port gains one read, `getNotes`.** It still holds nothing that writes. The on-screen notes component and
   its hook stay out of the print code.
2. **The two reads for the unit's name become one, `getUnit(level, unit)`.** It exists in `UnitService` and works for
   every level. This is a commit of its own, before the notes, and changes nothing a user sees. A missing unit counts as
   a failed read, as today.
3. **Notes are asked for only when the fresh report says they are printed, and only notes that arrived after this page
   opened are printed.** The page shares the cache entry of the notes on screen (its key moves out of the on-screen hook, which stays forbidden here), which may be five minutes old, so the rule
   for the report (`isAFreshAnswer`) applies to the notes too. An older answer is held and never drawn, and a failed read
   wins over any notes in the cache. The page's own read has `staleTime: 0`. `refetchOnMount: "always"`, which the report
   read uses, is not enough here: the notes read is switched on only once the report is in, and at that moment TanStack
   Query looks at the age of the cached answer only.
4. **The page is ready only when fresh notes are in**, when they are to be printed. The pure ready function gets the notes'
   arrival time, error and whether they are being read. It decides in this order: the report, then the notes, then the
   other parts of the page.
   - **Failed or late notes are a failed report**, not a failed part of the page: `failedRetryable`, also when time runs
     out with the report in hand and the notes missing. A 404, a 422 or "not allowed" is `failedFinal`, as for the report. So a PDF of
     several reports names the report, because `failedPart` never does.
   - **Retry reads the notes again**, and the report too when that is what is missing. Today this Retry reads only the
     report. While notes are read again, the page prepares.
5. **Names are left out when the page is drawn.** With `without-names` the browser still receives them, but the page and
   the PDF do not contain them.

## Alternatives considered

- **Notes inside the report's answer.** One read, nothing new to wait for. But every opening of a report would carry
  them, and the same notes would sit in two cache entries that must be kept in step. **Rejected.**
- **A new server answer made for printing.** One read with exactly what is printed, names already removed. It is a second
  way to read a report that must stay equal to the first. Only somebody who may read the notes on screen can export, so
  removing names on the server protects nobody. **Rejected**; a scheduled report sent by the server (#5882) can look at
  this again, because there no reader is signed in.
- **Print without the notes and say so.** The user would send an incomplete PDF without noticing. **Rejected** (Story 3).

## Consequences

- An export with notes makes two requests one after the other: first the report, then its notes. An export without notes
  is as fast as today.
- Note text is written by people and may hold characters the bundled typeface lacks. The browser then uses another
  typeface for them, as it already does for report names.

## Enforcement

- `printReadPort.test.ts` and the test of the route's port list exactly `getReport`, `getUnit` and `getNotes`.
- `reportPrint.enforcement.test.ts` keeps forbidding the on-screen notes component and its hook. Its comment, which says
  notes are never printed, changes.
- A table test of the ready function, with notes wanted: loading, only an old answer, an old answer and an error, late, in;
  and not wanted.
- A test of the page starts with notes already in the cache and a server that answers others: only the new ones are drawn.
  A second one lets the notes fail once: Retry reads them again.
- A PDF of several reports where one report's notes fail names that report.
