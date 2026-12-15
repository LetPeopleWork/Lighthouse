# Mutation testing: 6842 (dates, reasons and progress above the Teams)

Run 2026-12-15 against `main`. Gate is 80 % on each stack. Backend: Stryker.NET, `perTest`, class-name filters, no host,
container or acceptance suite (`check-stryker-config.py` said OK for both configs). Frontend: StrykerJS, `perTest`.

| stack / part | first run | after the kill round | tested | killed | survived or uncovered |
| --- | --- | --- | --- | --- | --- |
| Backend, forecasting part (7 files) | 85.07 % | **88.06 %** | 130 | 118 | 16 |
| Backend, api part (8 files), all files | 63.29 % | **67.09 %** | 135 | 106 | 52 |
| Backend, api part, without `Feature.cs` and `DeliveryWithLikelihoodDto.cs` | not measured | **91.67 %** | 84 | 77 | 7 |
| Frontend (6 scopes) | 91.67 % | **94.44 %** | 72 | 68 | 4 |

Configs: `stryker.6842.forecasting.backend.json`, `stryker.6842.api.backend.json`, `stryker.6842.frontend.json`,
`vitest.stryker.6842.ts`. Wall clock: each backend part about 1 to 2 minutes, the frontend run 51 s.

## Backend

### Closed by this pass (tests added, each able to fail)
- `ItemOutlookTest`: the rule of an item's outlook per Team (row, no row, empty row, nothing left, no Work Items, default size), `OfAll`, `OfUpper`, the Teams an outlook names, the likelihood, and a Team with nothing left and an empty row that must not be named (killed the `RemainingWorkItems > 0` survivor in `ItemForecast`).
- `UpperItemOutlooksTest`: blend of children, a level in between, no children, a left-out id, a cycle of parents.
- `OutlookReasonDtoTest`, `UpperItemRowTest`, `FeatureListRowsAboveTheTeamsTest`: grouping, naming only readable Teams, dates an upper item is given, the reader asked only for upper rows, the reason Teams added to the names.
- `FeatureAboveTheTeamsTest`: `Feature.IsAboveTheItemsOfLeafUnits`, Work Item sums, `StructureRead.Of` and `IsRightAboveTheLeaf`.
- `FeatureWorkReaderChildrenTest`: the children read on a relational SQLite database.

### Accepted survivors
- `ItemForecast.cs:90` (`<= 0` to `< 0`): equivalent, both branches return the same empty list because the later filter keeps only Teams with work left.
- `ItemForecast.cs:65,70`: `StartOf`, untouched by S4, not covered by the filtered tests.
- `UpperItemOutlooks.cs:26` (`?? []`) and `:84` (`walking.Remove`): the reader answers every id it is asked for, and a memoized item is found before the walking set is read, so neither changes an answer.
- `OutlookDates.cs:55`: the empty summary and null are treated alike by the aggregate that reads them.
- `DeliveryMetrics.cs` 65 and 98 to 102: pre-existing Delivery numbers S4 did not change.
- `FeatureDto.cs:26`, `FeatureListRows.cs:27,79`, `FeatureWorkReader.cs` block removals of the other readers: pre-existing lines.

### Not mutated or scored apart
`Feature.cs` (about 230 lines, S4 changed 13) and `DeliveryWithLikelihoodDto.cs` (S4 changed 3 lines) are mutated whole, so their untouched code buries the score. Every mutant on the S4 members (`IsAboveTheItemsOfLeafUnits`, `WorkItemsDone`, `WorkItemsTotal`, the `OutlookReasons` assignment, the per-feature likelihood) was killed; all survivors in those two files are pre-existing lines. The score without them is given above. `UpperItemOutlook.cs` and `UpperItemFacts.cs` hold no logic beyond a constructor call.

The S4 acceptance class `UpperItemDatesAndProgressTest` stayed out of the filters, as asked.

## Frontend
Mutated: `outlookReasonLines.ts`, `CannotForecastTooltip.tsx`, the changed ranges of `FeatureProgressIndicator.tsx`, `cannotForecast.ts` and `ProgressIndicator.tsx`.
New tests: `outlookReasonLines.test.ts`, `FeatureProgressIndicator.itemsBelow.test.tsx` (a bar for items below, its fill, a dash, Work Items kept for a Team).
Accepted survivors: `FeatureProgressIndicator.tsx:34,42` (the `?? {}` and `?? 0` defaults of a row the backend always fills) and `CannotForecastTooltip.tsx:18,34` (the default empty array and the joining space of the tooltip text).
`git status` after the run showed no stray mutant.
