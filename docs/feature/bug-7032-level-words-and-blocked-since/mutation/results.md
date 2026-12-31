# Mutation testing: Bug 7032 (level words and Blocked since)

Run 2026-12-31 on the final code, rebased on `da3ade4a2`. Gate is 80 % per module, on both stacks.

| Module | Score | Tested | Killed | Survived | On the changed lines | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, Work items with its two block repositories | **92.07 %** | 164 | 151 | 13 | 41 of 42 | 4 m 49 s |
| Backend, Flow metrics | **100 %** | 19 | 19 | 0 | 17 of 17 | |
| Frontend, changed lines, first run | 95.06 % | 81 | 77 | 4 | all | 6 m 1 s |
| Frontend, after the kill round | **98.77 %** | 81 | 80 | 1 | all | by hand, see below |

Configs: `stryker.7032-work-items.backend.json`, `stryker.7032-flow-metrics.backend.json`, `stryker.7032.frontend.json`,
`vitest.stryker.mutation.ts`.

## Backend

Accepted survivors, 13:

- `WorkItemRefreshEvents` line 99, on a changed line: the start of the block is handed over for an item that is not blocked too. The staleness
  policy reads it only for a blocked item, so nothing changes.
- `LeafItemSync` lines 45 and 46: one of two saves on the same database context is left out; the other one writes the same changes.
- `LeafItemSync`, six: the text or the call of a debug log line.
- `WorkItemRefreshEvents` line 65: an early return after which nothing would happen for a stale item.
- `FeatureSync` lines 34, 58 and 64: older code about the history of states, not touched by this Bug.

## Frontend

The delivery screens stood at 4 of 8, below the gate. All four survivors emptied the list of values a memo depends on.

Closed by a new test, each checked by making the same change by hand and seeing the test fail:

- `DeliverySection` line 170: an export uses the words of the level, although they are read after the Delivery is shown.
- `DeliveryTimelineTab` lines 131 and 234: the note above the chart and the warnings beside a bar follow words that arrive later.

Accepted: `DeliveryTimelineTab` line 190. It only decides whether the Warnings view is offered, and that does not depend on the words.
The delivery screens now stand at 7 of 8.

## Not mutated

- `Models/Feature.cs` and `API/DTO/FeatureDto.cs`: one line each in large files, and the backend tool cannot limit itself to lines. The reviewer
  made the level come from the first unit that lists the item, and a `FeatureDtoTest` row failed.
- `ReportChartCatalog.cs`: one entry of a table, compared in `ReportChartCatalogTest`.
