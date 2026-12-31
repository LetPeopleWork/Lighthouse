# Mutation testing: 7031 (Items jump levels)

Gate: 80 % kill rate on each module, on both stacks.

| Module | Score | Tested | Killed | Survived | Timeout | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, Work Items with `Feature` and `FeaturesController`, changed lines (Stryker.NET) | **90.5 %** | 21 | 19 | 2 | 0 | 14 m |
| Backend, Forecasting, changed lines | **100 %** | 2 | 2 | 0 | 0 | same run |
| Backend, Flow Metrics (`ItemSizes.cs`, whole file) | **92.3 %** | 13 | 12 | 1 | 0 | same run |
| Frontend, parent of an item (StrykerJS) | **94.74 %** | 38 | 36 | 2 | 0 | 57 s |

## Frontend

First run 86.84 %. Three new rows in `parentAddress.doubtfulLinks.test.ts` closed the three survivors of the rule: a link that
runs a script naming a web address, a server name that ends with the reference, and a reference right after the server name.

- **Accepted survivors:** two, both the `textDecoration` style of the link. It is looks only, and was there before.
- **Not mutated:** the four places that hand the item to the cell. Each is one property, and the approved test covers each place.

## Backend

One run over the eight changed files that hold logic, 247 mutants with a verdict. Scored on the lines the bug changed, because most of
`Feature.cs` and `FeaturesController.cs` is older code that other test classes prove.

| File | Whole file | Changed lines |
| --- | --- | --- |
| `FeaturesController.cs` | 53 of 69 | 5 of 5 |
| `Feature.cs` | 51 of 76 | 4 of 4 |
| `FeatureWorkReader.cs` | 11 of 18 | 7 of 9 |
| `OrphanedFeatureCleanupService.cs` | 1 of 6 | 1 of 1 |
| `FeatureSync.cs` | 19 of 19 | 1 of 1 |
| `UpperUnitRefresh.cs` | 6 of 9 | 1 of 1 |
| `UpperItemOutlooks.cs` | 32 of 37 | 2 of 2 |
| `ItemSizes.cs` | 12 of 13 | none on a changed line |

- **Accepted survivors on changed lines:** two in `FeatureWorkReader.cs`. The null check of the unit changes nothing, because the
  database answers null for the level of a missing unit anyway. The empty reference that is left out of the search could only match an
  item without a reference of its own, which no tracker delivers.
- **Survivors in older lines:** log texts, orderings and guards the bug did not touch.
- **Not mutated:** the connectors, `FeatureDownload.cs`, `ParentPlacementReport.cs`, `WorkItemsModule.cs` and the contracts. The bug only
  removed code there. The one rewritten part, the identity sweep of the Jira connector, is a parameter that became one query instead of a
  list, and `JiraIncrementalSyncTest` proves it.
