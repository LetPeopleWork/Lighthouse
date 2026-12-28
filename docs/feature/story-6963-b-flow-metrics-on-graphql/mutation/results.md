# Mutation testing: Story 6963, part B

## B1 (slice S1: time per state, flow efficiency, blocked items)

Run 2026-12-28 on branch `story-6963-b`, slice base `6b48f9edb`. The backend ran on `43cd1c1f1`; the frontend ran on the same
commit plus the X22 change (not yet committed). Gate: 80 % per stack.

| stack | whole files | lines the slice changed, files that existed before | tested | killed |
| --- | --- | --- | --- | --- |
| Backend (Stryker.NET), first run, 32 min | 81.71 % | 4/5 | 410 run, 421 scored | 344 |
| Backend after the kill round | 81.95 % (345/421) | 5/5 | | 345 |
| Frontend (StrykerJS), first run, 18 min | 80.41 % (197/245) | 37/42 (88.1 %) | 245 | 197 |
| Frontend after the kill round | 87.76 % (215/245) | 40/42 (95.2 %) | | 215 |

The after-figures add the mutants the narrowed kill round killed to the first run. The narrowed runs' own scores
(backend 42.86 %, frontend 86.86 %) are not comparable and are not the result.

Configs: `stryker.6963-B1.{backend,frontend}.json`, the two `killround` ones, and their vitest configs.

### Closed by this pass

| test | scenario it pins |
| --- | --- |
| `WorkItemRepositoryTest.ItemsOfLeafUnitWithIds_ReadsNeitherAnotherUnitsItemNorOneNotAskedFor` | asked by id, an item of another unit never comes back |
| `useBlockedCharts.test.ts` | the tile counts and titles the blocked items, the history is rated by the unit's threshold, nothing is drawn or dimmed before the answers are there |
| `useFlowEfficiencyTile.test.ts` | nothing to dim before the answer |
| `useChartUnit.test.ts` | blocked work is set up only with a rule that has a condition |
| `useTimePerState.test.ts` | the median days reach the chart |
| `useTimePerStateChart.test.tsx` | the list of a bar closes again |

After the kill round `useBlockedCharts.test.ts` was tightened (both hooks share one cache, so the counts have arrived when
"nothing to dim" is checked). Shown by a deliberate break of that line (`&&` to `||`): the test fails, and passes restored.
No second Stryker round, so the table does not count it.

### Accepted survivors

Backend (76):

- Debug log statements and their texts in the controllers and in `LeafUnitItems` / `UpperUnitItems`.
- Service registrations in `FlowMetricsModule` (17): the filtered tests start no host.
- Older code the slice did not change: the block removals and `Open to` filter in the controllers, the other queries of
  `WorkItemRepository`, one null fallback in `LeafUnitItems`.

Frontend (30, less the `&&` mutants of `hasContentToDim` and `body` now caught):

- Query names and failure messages of the reads (query texts).
- `?? []` and `?? false` fallbacks for settings a unit always has.
- `useTimePerState` line 27: with nothing chosen both branches ask the same question (equivalent).
- `useBlockedCharts` line 98: equivalent for the footer age. `BlockedItemsOverTimeChart` `++` to `--`: the click number only has
  to differ (equivalent).
- `useScopeChoice` line 26 and `useMetricsData` line 104: no difference a reader can see was found; not proved equivalent.
- `useTimePerStateChart` lines 88, 90 and 120: the dimming of an empty chart, the fallback of the rating before the first
  answer, and an empty-string fallback of the dialog title that is never shown (styling or unreachable).

### Not mutated

Interfaces and contracts, `index.ts`, test helpers and samples.
