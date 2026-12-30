## Whole candidate (the repairs of its review)

Run 2026-12-30 over the lines commit `41f98c938` changed. Gate: 80 %.

| stack | score | tested | killed | survived or no coverage |
| --- | --- | --- | --- | --- |
| Browser, changed lines | **89.7 %** | 58 | 52 | 6 |

Configs: `stryker.6299-Bcand.frontend.json`, `vitest.stryker.6299-Bcand.mutation.ts`. The server did not change.

### Closed after the run

- `PrintedChart.tsx`, whether the unit has an SLE (3): `WhatStandsBelow.test.tsx` now asks it on paper too. The new rows were seen to fail
  with the condition turned round. No second run.

### Accepted survivors

- `sectionName.ts` (2): optional chains whose value is always there today.
- `ItemListTable.tsx` (1): a line without a test.
