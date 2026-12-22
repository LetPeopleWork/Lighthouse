# Mutation results: Bug #6950

## Backend

Stryker.NET ran once, on 2026-12-22 at `d0a095310`, in two parts: `stryker.6950.backend.answers.json` and
`stryker.6950.backend.routes.json`. The scores below are from that run. By the maintainer's rule there is no second run
after a kill round, so the state after the round is shown per mutant and not as a new score.

| Scope | Killed | Survived | No coverage | Score |
|---|---|---|---|---|
| The lines this fix changed | 47 | 18 | 0 | 72.31 % |
| The whole files | 645 | 189 | 159 | 64.95 % |

### The 18 survivors on the changed lines

9 are killed, 6 are gone with the code they changed, and 3 are accepted. Each killed one was put into the code by hand;
the test named here failed, and the code was restored.

| Where | What the mutant did | Now |
|---|---|---|
| `PortfolioMetricsController`, in progress, cycle time and size chart (3) | dropped the estimate of each Feature (and the size, on the size chart) | killed by `Every_list_of_Features_shows_the_estimate_of_each` |
| `TeamMetricsController`, in progress; `TeamFeatureSizeMetricsController`, size chart (2) | showed the size over all Teams instead of the Team asked about | killed by `The_size_of_a_Feature_counts_only_the_Work_Items_of_the_Team_asked_about` |
| `FeaturesController`, one Feature row | dropped the place and whether the Feature may be moved | killed by `GetFeatureDetails_ShowsThePlaceOfTheFeatureAndWhatStandsInTheWayOfMovingIt` |
| `FeaturesController`, children that are Features | showed every child as blocked | killed by `GetFeatureWorkItems_AChildThatIsAFeature_IsNeverShownAsBlocked` |
| `FeatureListRowDto` | lost the level a reason's items sit on | killed by `An_item_without_a_date_shows_its_reasons_with_the_level_of_the_items_and_the_Teams_it_names_and_no_dates` |
| `UnitsOpenToReaderLookup` | asked for the reader's rights when no Team name is stored | killed by `An_answer_without_stored_Team_names_asks_for_no_rights` |
| `PortfolioMetricsController` (3), `TeamMetricsController` (2), `TeamFeatureSizeMetricsController` (1) | ignored the request's cancellation token | gone: the token is read without a fallback, because a request always has a context |
| `DeliveriesController` (2), `UpperUnitCollectionEndpoints` (1) | ignored the request's cancellation token | accepted: the answer is the same, only a request the reader gave up on runs to its end; both files use the same fallback elsewhere, and many tests build them without a request |

The six mutants that emptied a Feature row's initializer did not remove the reader's rights. The rights are a required
argument of the row's constructor, so a row without them does not compile. No shared builder was added for that reason.

### Older lines of the same files

These were read only for mutants that could show a reader a name, a link or an item they may not read. One was found:
nothing in the run failed when `DeliveriesController.GetMetricsHistory` no longer refused a reader without rights on the
Portfolio. `The_history_of_a_Delivery_is_answered_only_to_a_reader_of_its_Portfolio` now fails for it (put in by hand,
then restored). The other survivors there change log lines, date-range checks, messages and settings, and were left.

## Frontend

Stryker ran once, on 2026-12-22, over the lines this fix changed, with `stryker.6950.frontend.json` and
`vitest.stryker.mutation.ts`. The score is from that run; there was no second one.

| Scope | Killed | Survived | Score |
|---|---|---|---|
| The lines this fix changed | 168 | 22 | 88.42 % |

Of the 22 survivors, 8 are killed, 7 are gone with a check nobody needed, and 7 are accepted. Each killed one was put into
the code by hand; the test named here failed, and the code was restored.

| Where | What the mutant did | Now |
|---|---|---|
| `WorkItemsDialog` 335 | showed the count of items the reader can't open while the list loads or could not be loaded | killed by `counts no items the reader can't open while the items are not in` |
| `ItemChildren` 29 (2) | lost the day a child has been blocked since | killed by `keeps the day a child has been blocked since, and has none for a child that is not blocked` |
| `ItemChildren` 15 (2) | refused the whole answer for a child in To Do or in an unknown state | killed by `reads a child whatever its state counts as` |
| `BaseMetricsView` 399 | called the number of Features left out unknown on a Portfolio too | killed by `while a new window loads, the number of Features left out of a portfolio's Feature Size is 0` |
| `widgetNodes` 345 | showed a tile without a number before the Features worked on arrive | killed by `shows no count while they have not arrived` |
| `widgetNodes` 349 | dropped the title of that tile | killed by `counts them under the instance's own word` |
| `ArchivedDeliveriesSection` 210 (4) | dropped one or both reasons for Cannot forecast | gone: the check stood in the next condition a second time. Each half of the condition that is left has a case in `shows Cannot forecast instead of a number when ...`, seen failing without it |
| `cannotForecast` 33 (2) | let a reason that counts no Team pass | gone: the server never sends one, so the check is removed |
| `FeatureLikelihoodChip` 33 | always put the chip in the tooltip | gone: the tooltip shows nothing without a reason, so the early return is removed |
| `HiddenItemsLine` 27 | dropped the space above the line | accepted: spacing only |
| `HiddenItemsLine` 16 | emptied the default word | accepted: every word but `feature` reads as items, so the text is the same |
| `ArchivedDeliveriesSection` 207, `deliveryTimelineModel` 185 (2) | joined the reasons without a space | accepted: the server sends one reason about Teams at most, so there is nothing to join |
| `cannotForecast` 30, `ArchivedDelivery` 57 (2) | put a word in the empty list of reasons | accepted: only reasons about Teams are read, and the word is not one |
| `useMetricsData` 756 | put a word in the empty list of Features | accepted: the list stands in only until there is an answer, and the chart shows its spinner or that it could not be loaded then |
