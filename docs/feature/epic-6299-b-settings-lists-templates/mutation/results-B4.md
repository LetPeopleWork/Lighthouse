## B4 (slice S4: ready-made templates, and several units at once)

Run 2026-12-30 at `25ef94ed4`. Gate: 80 % on each stack.

| stack | score | tested | killed | survived or no coverage | wall clock |
| --- | --- | --- | --- | --- | --- |
| Browser, changed lines | **88.6 %** | 281 | 249 | 32 | 29 min 27 s |
| Server, 11 whole files | **91.5 %** | 111 tested | see below | 10 | 7 min 42 s |

Configs: `stryker.7001-B4.frontend.json`, `vitest.stryker.7001-B4.mutation.ts`, `stryker.7001-B4.backend.json`.
Left out: `ChartInAFrame.tsx` (a prop was renamed) and `reportsAcrossUnitsDocuments.ts` (a GraphQL document).

### Closed after the run

No second run was needed for the gate. Each new test was seen to fail against a deliberate break at the survivor's place.

- `metricsReportStarts.offered.test.ts`: a setting the level lacks is left out, a chart planned without a list gets none, no start has
  an empty key.
- `reportWizardRules.test.ts`: the starts stand on the step after Type of a new report, and nowhere else.
- `ChartSettingsPanel.unit.test.tsx`, `SectionsStep.unit.test.tsx`: the wizard of one unit asks that unit.

### Accepted survivors

- `thenAndNowOwnerLimit.ts` (9): moved from `ownerLimitOfWindow.ts` unchanged. A missing length, date or kept history ends in "no limit" by
  either way through the code.
- `StartFrom.tsx`, `listChoices.tsx`, `reportInTheMaking.ts`, `reportTypes.ts`, `BulkReportWizard.tsx`: layout values, defaults that are
  always overwritten, and optional chains whose value is always there today.
- Server: the words of exceptions and of a log line for damaged stored reports, and two mutants in older code. No survivor lies on a line
  this slice changed.
