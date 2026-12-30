# Mutation testing, 7000 B3, browser (the lists)

Run 2026-12-30 on `main`: the first run at `236083216`, the kill round at `136e1c1b8`. StrykerJS. Gate: 80 %.

| run | score | mutants | killed | not killed | wall clock |
| --- | --- | --- | --- | --- | --- |
| First run, changed lines | 73.3 % | 855 | 627 | 228 | about 47 min |
| After the kill round, all mutants | **87.6 %** | 855 | 749 | 106 | about 14 min |

The score is run 1 with the verdicts of the kill round put in (matched by place, mutator and replacement; all 262 matched). The
kill round ran the survivors' lines of seven files with the specs beside them, concurrency 2.

Configs: `stryker.7000-B3.frontend.json`, `stryker.7000-B3.killround.frontend.json`, `vitest.stryker.7000-B3.mutation.ts`,
`vitest.stryker.7000-B3.killround.mutation.ts` (copy the one in use into `Lighthouse.Frontend/`).

## Closed by this pass

| test file | newly killed in | what it pins |
| --- | --- | --- |
| `listColumns.test.ts` (new) | `listColumns.ts`, 48 | header, order value and text of every column, and what an item without a value says |
| `listChoices.test.tsx` (new rows) | `listChoices.tsx`, 30 | order, direction, all or the first rows, the last column stays, the chart beside the list |
| `ItemListTable.test.tsx` (new) | `ItemListTable.tsx`, 18 | names of the parents, Features or Work Items, on its way, could not load, no empty table |
| `PrintedMetricsReport.lists.test.tsx` (new) | `PrintedMetricsReport.tsx`, 11 | the print waits for the field names, the list alone, the chart where no list stands in |
| `itemList.order.test.ts` (new rows) | `itemList.ts`, 11 | what counts as number, date or text, missing values last, what a new list starts with |
| `metricsReportDraft.test.ts`, `metricsReportSections.test.ts` (new rows) | 4 | a chart shown again is sent, one wrong count holds back the save |

## Left

- Styling and layout: most of `ChartInAFrame.tsx`, `ItemListTable.tsx` (widths, page breaks) and `listChoices.tsx`. The look on
  paper and screen was checked in Chromium and Firefox and by the maintainer.
- `ChartInAFrame.tsx` 107 and 123: a hidden chart that has a control in its header, or is asked again while its list stands
  there. 135 and 159: the list is held back until the chart is ready.
- `sectionName.ts` 147: copies that differ in something other than their list.
- `listChoices.tsx` 63 and 72: a typed count stays as typed while the number is the same.
- `itemFieldsRead.ts` 50 to 56: the wiring of the read; its rules are tested on `itemFieldsStateOf`.
- Equivalent: `listColumns.ts` 50 and 60 (a missing date gives an empty text either way), `itemList.ts` 72 and 193, the days
  handed to a read that does not depend on days, and the optional chaining on a chart that is always there.
