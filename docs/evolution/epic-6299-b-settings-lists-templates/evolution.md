# Epic 6299, second half: settings, lists, ready-made templates and several units

Stories 6999 (settings and titles of a section), 7000 (lists behind the charts) and 7001 (templates, several units) of Epic 6299.
Workspace: `docs/feature/epic-6299-b-settings-lists-templates/`; the decisions stand in `docs/feature/epic-6299-metrics-report/feature-delta.md`.
Decision records: ADR-299, ADR-304, ADR-305. Delivered through the nwdes route (rigor standard: Sonnet builds, Haiku reviews; the
whole-candidate review by Sonnet).

## What shipped

- **B1, B2:** every section has settings and may have a title of its own: SLE line, percentiles, outliers, which measure, horizon or named
  Cycle Time, WIP limit line, trend line, Filtered Throughput and more. What a chart in a report shows comes from the report alone.
- **B3:** a section shows its chart, the list of the items behind it, or both. The user picks columns (additional fields included), order and
  how many. Blocked Over Time has View Data on the Metrics tab too.
- **B4:** a new report can start from Daily, Are we predictable? or How are we doing?, and a metrics report can be created for several units.

## Gates

| Gate | Result |
|---|---|
| Tests | Two full frontend runs of the final code, 11,744 tests: 11,742 and 11,743 passed. The three others ran into their 5 s limit while something else loaded the machine; each passed in the other full run and alone. `pnpm build` without a warning. The backend is unchanged since `343f24b37`, whose full gates were green |
| Mutation | Per slice in `mutation/`, each at least 80 % on each stack; the closing run over the repairs of the review 89.7 % (52 of 58, three of the six closed by a test afterwards) |
| Whole-candidate review | First round rejected with four findings: the list of filtered throughput held unfiltered items, a list whose chart had lost its source never ended loading, copies of a chart were not told apart in the step, Daily made no sense on a unit without an SLE. Repaired in `41f98c938`, accepted at `b0bd574a2` and again after each later change, last at `2ad4da403` |
| EXAMINE | **Not passed; ended by the maintainer (V22).** The first round saw nothing, because the built pages were too old. The second was rejected: 7 expectations met, 10 not seen whole, one worded against a decision (replaced), and one called a violation that was a blind spot of the command (the chart does say "No data available"). While its findings were followed up, one wrong word was found and mended (`2524283d1`): a list of Features the reader may not open said Work Items. The command was then extended and showed several of the missing parts in the host's trials, which are no examination |
| CI | Watched on the push of this commit; the Stories are closed only when it is green |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M21, E1 to E16 and V1 to V22 followed, as replaced by later ones: M8 by V10; V6, V9 and E13 (one chart per page, landscape) by V17 and V6; the words Asc and Desc by V20. V17 (two charts per page) is for the maintainer to judge on the finished report, as V9 says |
| Host decisions, for the maintainer | A unit without an SLE leaves the SLE Risk column out and orders by Work Item Age. The limit of the free version is no longer named in the promise about several units |
| Docs prose | Done: `docs/reports/metrics.md`, `reports.md`, `docs/metrics/flow-metrics.md` |
| Screenshots | Done: new `report_metrics.png` and `report_metrics_sections.png`; taken again `report_sections.png`, `report_notes.png`, `metrics/blockedCountHistory.png`. The wizard, the Reports tab, the owners step and the dialog behind Blocked Over Time were taken again without a difference worth a new file |
| Demo data | N/A, because a report is made by a user from the demo data's metrics, which show it; the pictures above are made from it |
| Website assets | `report_metrics.png` is there for the section DISCUSS answered; the page itself is changed with the release |
| Clients (CLI, MCP) | N/A, because the clients are being retired |
| Context map, `ARCHITECTURE.md` | Done in `4c974f48d` |
| Usage-data event | Done in the first half: `Metrics` is one of the report types; settings, lists and templates are not sent |
| Expensive tests in the area | `BulkReportsUsageEventTests` left the host (`40d0861ac`). `BulkReportOwnerDeletedMidRunOnPostgresTests` has one row and stays, because it is about concurrency on Postgres. `BulkReportWizard.ownerLimits`: the two rows about the first day of the kept history repeated `ownerLimitOfWindow.test.ts` and are gone (`50c430435`); the others prove the wiring and stay. `BulkReportWizard` and `.upperUnits` lost no row: B4 changed what types they offer, not the rules they prove. `ReportsPage.usageData` and `.removal` were touched by no slice |
| Release notes | N/A; written at /release |

## What the examination taught

- The examine command was built after the last slice and took about an hour. It is now built beside the last slice, on the E2E page objects.
- A round costs half an hour, so the pages are built and every topic is tried before it starts. Both rules stand in `CLAUDE.md`.
