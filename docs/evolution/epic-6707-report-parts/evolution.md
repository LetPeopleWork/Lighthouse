# Epic 6707: choose what a Then & Now report shows

Delivered 2026-12-27, in three slices, each on `main` and green in CI on its own. A Then & Now report is now made of **sections**,
one per metric. Its creator chooses which numbers each section shows, puts the sections in any order, and decides whether the PDF
prints the report's notes, with or without the names of their authors. When a hidden number of a shown metric got worse, the header
says so by name. Reports from before look as they did until somebody changes them.

## What was delivered

| Slice | What | Main commits |
|---|---|---|
| S1, #6956 | Choose the numbers of each metric; the line "Not shown, but got worse" | `3208c9cf0`, `2c7ca4d0d`, `4431c4fa2`, `fae199fc1` |
| S2, #6957 | Move sections up and down; numbers for Arrivals; clearer rows in the wizard | `a07d1e49e`, `d967d88ef`, `882d2a24e` |
| S3, #6958 | Notes in the PDF, with or without names | `a244a9520`, `7b8eb2be4`, `237a0dc65`, `8ad95b5da` |
| Whole Epic | Last refactoring, the command that shows sections from outside, architecture documents | `61660078f`, `70e64790f`, `2a9231df0` |

Decisions P1 to P15, D1 to D13 and V1 to V15 are in the feature's `feature-delta.md`; ADR-299 holds how sections are stored, ADR-300
why the print page may read notes.

The whole-candidate review was accepted in round 2. Its one finding: the architecture documents still called the sections "designed,
not built". EXAMINE clicked through a real browser and read real PDFs. It met 17 of 18 rows; E1 still said that Arrivals offers no
choice of numbers, older than V10, and was replaced by E19, which holds. No code changed in between. The full gates passed on
`79392b81d`: 20,407 backend tests, 11,363 frontend tests, 12 browser tests.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited, no departure. P3: a report made by the version before this Epic shows the same numbers in the same order, seen with a real older version. P5 was replaced by V10 to V14 and built that way. P11: off for new and existing reports; names come back on when notes are switched off and on again. P12, P13: a visible line, naming metric and number, on screen and in the PDF. P14: no link in the PDF. P15: the created event names the sections. V4: "section" everywhere. V5: settings are a shape of their own per metric, so other kinds can follow. V9: #6957 keeps its title. V10 to V14: as sketched. V15: one merge before the push of S1, no push was forced |
| Docs prose | Done: `docs/reports/reports.md`, `docs/reports/thenandnow.md`, `docs/settings/usagedata.md` |
| Screenshots | Done: `report_thenandnow`, `report_wizard` and `report_bulk_owners` taken again, because the report or the step names changed; `report_bulk_result` came out the same; new is `report_sections`, the Sections step, in `thenandnow.md`. The other report pictures show nothing that changed |
| Demo data | N/A, because the demo holds no reports; a new report on demo data shows everything this Epic adds |
| Website assets | `report_thenandnow.png` is shown on the website and was taken again under the same name. No page there needs a change |
| Clients (CLI, MCP) | N/A, because REST answers of reports did not change and the clients are to be removed or reworked (maintainer, 2026-12-22) |
| Context map, `ARCHITECTURE.md` | Done in `2a9231df0`: "Report section" and "Report note" in ADR-270's glossary, `ARCHITECTURE.md` section 4 |
| Usage-data event | Done: "A report was created" also says which sections the report shows, a closed list, never which numbers. Listed in `docs/settings/usagedata.md` |
| Expensive tests in the area | See the table below |
| Mutation | Done per slice, backend / frontend: S1 92.04 / 94.51 %, S2 100 / 90.62 %, S3 91.23 / 92.52 %. No production line changed after the runs except one comment, so none was repeated |
| Release notes | N/A; written at /release |

Tests that start a host:

| Class | Outcome |
|---|---|
| `ReportsWireContractTest`, `ReportNotesWireContractTest` | Stay: wire contracts. Not touched, because sections are answered over GraphQL only |
| `BulkReportOwnerDeletedMidRunOnPostgresTests` | Stays: a unit deleted during the run needs the real database |
| `BulkReportsUsageEventTests`, `ReportUsageEventsTests` | The rows S1 touched moved down. The rest stays on `HostUsersStillToMove` |
| `ReportPdfExportUsageEventTests` | Not touched: S3 did not change what it checks. Stays on `HostUsersStillToMove` |

## Knowingly open

- Three refusals have a text that was in no sketch (unknown number, unknown section, a section named twice). The app's own screens
  never cause them.
- Retry after a time-out can join a read of the notes that still hangs. It then waits again; it never prints without the notes.
- On paper the arrow of Arrivals sits a little above its sentence when the lines wrap.
- Older than this Epic: no test notices a wrong "was it sent" answer in `usageDataReporter.ts`.
- Older than this Epic: the wizard says "Work Item Age" and the report "Total Work Item Age"; one started item reads "1 Work Items".
- When the notes cannot be loaded, the message names the report but not the notes, and does not say that switching them off would help.
- `ThroughputPanel` and `ArrivalsPanel` hold two small helpers that are almost the same.

## After the Epic

- The info icon beside Arrivals (Story 6535) is gone, on screen and in the PDF: paper cannot show what it says, and the report and
  its PDF are to say the same (maintainer, 2026-12-27). `thenandnow.md` explains the gap, and now says which direction counts as
  improved.
