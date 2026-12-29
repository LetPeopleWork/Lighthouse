# Epic 6299, first half: a report of the charts one picks

Stories 6997 (metrics report on a page) and 6998 (as PDF) of Epic 6299. Workspace: `docs/feature/epic-6299-a-charts-in-a-report/`; the
decisions stand in `docs/feature/epic-6299-metrics-report/feature-delta.md`. Decision records: ADR-299, ADR-304, ADR-305.
Delivered 2026-12-29 through the nwdes route (rigor thorough: Opus builds, Sonnet reviews).

## What shipped

- **A1:** one step "Sections" for every report type: sections are added from a picker, moved and removed. Then & Now stands on it.
- **A2:** a new report type "Metrics": the charts of the Metrics tab a user picks, in their order, for the last so many days. Each chart
  asks for its own data and has its own loading and failure look.
- **A2b:** a metrics report can be changed: name, days, charts and their order. What this version does not know stays stored.
- **A3:** a metrics report as PDF, in portrait, two charts on a page, none split, with the notes after the last chart if wanted. "Include notes
  in the PDF" is a setting of every report type.

## Gates

| Gate | Result |
|---|---|
| Tests | Backend 20,847 passed (2 more need a licence file no worktree has). Frontend 11,472 passed; one went over its time limit under load and passed alone. E2E of the reports and charts 15 of 15. All run on the first half joined with slice B1, which is pushed with it |
| Mutation | Per slice in `mutation/`: server 95.9 % (A2) and 96.7 % (A2b); browser 94.4 % (A2), 99.1 % (A2b), 90.9 % (A3); the closing run over the last repairs 93.3 % (42 of 45, three accepted) |
| Whole-candidate review | Accepted at `cd79c68b5`, after the repairs of the first EXAMINE. One finding on the way: the way back to Reports on a page that could not be read had lost its test (`2ce7c7423`) |
| EXAMINE | First round at `ee11a868d` rejected: a renamed Work Item Age kept its old word in one chart's name, and a section showed the earlier days' total on the new ones. Both repaired in `4e0d32a61`, each with a test that failed first, and with them the flash of "no longer exists" after a delete and the word of the totals on upper levels. Second round: one row unmet, and the reason was the examination command, which reopened the deleted report's address without saying so; corrected in `8e06cdfe3`. Third round: accepted, every row met (`38e9cf8ff`) |
| CI | Green on `0f8dddfe7`, both Sonar projects without open issues |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M21, E1 to E16, V1 to V6, V17 and V18 followed. V6, V9 and E13 said one chart per page and were replaced by V17. V10 to V16 belong to the second half |
| Docs prose | Done: `docs/reports/metrics.md`, `reports.md`, `thenandnow.md`, `docs/licensing/licensing.md`, `docs/settings/usagedata.md` |
| Screenshots | Deferred to the end of the Epic: the charts lose their controls and gain lists in the second half |
| Demo data | N/A, because a report is made by a user from the demo data's metrics, which show it |
| Website assets | Deferred to the end of the Epic: a section with one screenshot, as DISCUSS answered |
| Clients (CLI, MCP) | N/A, because metrics reports are offered over GraphQL only and the clients are to be removed or reworked |
| Context map, `ARCHITECTURE.md` | Done in `8e92ab500` |
| Usage-data event | Done: `Metrics` is the next number of the report types; the picked charts are not sent |
| Expensive tests in the area | See "Slow tests of the area" in the feature delta: `ReportUsageEventsTests` and `ReportPdfExportUsageEventTests` left the host; the component files that hold only wiring stay. `BulkReportsUsageEventTests` and the wizard for several units move with Story 7001 |
| Release notes | N/A; written at /release |

## Left open for the maintainer

See the summary of the hold: small changes on the Metrics tab that came with moving the charts, and landscape paper, where a chart keeps its
portrait width.
