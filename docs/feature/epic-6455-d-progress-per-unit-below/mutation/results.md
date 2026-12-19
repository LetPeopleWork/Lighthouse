# Mutation testing — 6920 (progress per unit below)

Run 2026-12-18 against `lane/epic-6455-d-progress-per-unit-below` @ `c7c43d460`. Gate is 80 % kill rate on both stacks.

| stack | score | tested | killed | survived | timeout / no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET 4.14.1) | **85.11 %** | 47 | 38 | 7 | 2 timeout | 3 m 06 s |
| Backend, after kill round | **87.23 %** (first run, plus the one mutant the new test kills) | 47 | 39 | 6 | 2 timeout | 3 m 08 s for the narrowed round |
| Frontend, first run (StrykerJS) | **85.00 %** | 60 | 51 | 8 | 1 no coverage | 4 m 05 s |
| Frontend, after kill round (`--force`) | **93.33 %** | 60 | 56 | 3 | 1 no coverage | 4 m 06 s |

Score counts timeouts as killed. Configs: `stryker.6920.backend.json`, `stryker.6920.backend.round2.json` (kill-round narrowing),
`stryker.6920.frontend.json`, `vitest.stryker.mutation.ts` (copy it to `Lighthouse.Frontend/` for the run; it is gitignored there).
Backend runs from `Lighthouse.Backend/Lighthouse.Backend.Tests/`, frontend from `Lighthouse.Frontend/` with `TZ=Europe/Zurich`.
`perTest` coverage on both stacks; no host, acceptance or integration suite in any filter.

## Backend

Whole-file globs (Stryker.NET ignores line ranges), so untouched code of the same file is in the score.

| file | killed | survived | note |
| --- | --- | --- | --- |
| Modules/Forecasting/Application/UpperItemOutlooks.cs | 31 (29 + 2 timeout) | 6 | 4 of the 6 sit in code the Story did not change |
| API/DTO/UpperItemFacts.cs | 9 | 1 | the survivor is old code |
| Contracts/ItemsHeldByUnit.cs, Contracts/UpperItemOutlook.cs | 0 mutants | 0 | records with no logic |

Test classes: `UpperItemOutlooksTest`, `UpperItemOutlooksUnitsBelowTest`, `UpperUnitTeamsReadScopeTest`, `UpperItemRowTest`,
`FeatureListRowsAboveTheTeamsTest`, `FeatureListRowsUnitsBelowTest`.

### Closed by this pass
- `UpperItemOutlooks.cs:43` `ThenBy` to `ThenByDescending` (holders with the same name were never ordered by id): new test
  `Units_sharing_a_name_are_listed_by_their_id` in `UpperItemOutlooksUnitsBelowTest` (two units named alike, held in the order 202, 201,
  expects 201, 202). Round 2 (`stryker.6920.backend.round2.json`, that file only) shows this mutant Killed. Round 2 ran with the two
  unit classes only, so its own score (78.38 %, one file, fewer classes) is not comparable; the `OrderBy` to `OrderByDescending` mutant on the same line survives
  there and was killed in the first run by a class round 2 left out.

### Accepted survivors
- `UpperItemOutlooks.cs:46` `First()` to `FirstOrDefault()`: a group made by `GroupBy` is never empty, so both return the same unit. Equivalent.
- `UpperItemOutlooks.cs:30` (`?? []` on the children lookup), `:127` (`walking.Remove`), `:146` (`new HashSet { itemId }`), `:147` (`?? []`):
  old code, not changed by this Story. They guard cycles and missing keys that only the acceptance suites reach.
- `UpperItemFacts.cs:15` `ProgressTotal == 0` to `!= 0`: old line; only `Acceptance/UnitsOnAnyLevel` pins it, and acceptance suites are left out of the filter on purpose.

## Frontend

Changed line ranges only (see `mutate`). `UpperUnitFeatureList.tsx` ranges include the item-word terms; tests of
`UpperUnitDetail.itemsWord` are in the vitest include for that.

| file | tested | killed | survived / no coverage |
| --- | --- | --- | --- |
| src/models/Feature.ts | 34 | 33 | 0 / 1 |
| components/Common/FeatureListDataGrid/FeatureProgressIndicator.tsx | 10 | 9 | 1 |
| components/Common/ProgressIndicator/ProgressTitle.tsx | 9 | 9 | 0 |
| pages/Units/Detail/UpperUnitFeatureList.tsx | 3 | 3 | 0 |
| pages/Teams/Detail/LeafUnitFeatureList.tsx | 4 | 2 | 2 |

### Closed by this pass
- `ProgressTitle.tsx` (3 survivors: link at default size, `stopPropagation` on the details icon, the icon's margin): two new tests in
  `ProgressTitle.test.tsx` (a link with no button at default size; link plus details icon, the click does not reach the row).
- `Feature.ts:34` the `UnitBelowSchema` shape (a schema that strips every field passed): two new tests in `Feature.decode.test.ts`
  (units keep id, name, level, done, total; absent list decodes to `[]`).
- `UpperUnitFeatureList.tsx:58` the item-word terms: killed once `UpperUnitDetail.itemsWord.test.tsx` joined the vitest include
  (the test existed; the config did not select it).

### Accepted survivors
- `Feature.ts:203` `?? []` to `["Stryker was here"]` (no coverage): a unit-less string has no `total`, the filter drops it, so the answer is the same. Equivalent.
- `FeatureProgressIndicator.tsx:94` React `key` template to an empty string: a key has no visible effect. Equivalent.
- `LeafUnitFeatureList.tsx:127-128` the two storage-key strings: the Story only renamed the variable inside them; no test in the repo pins these keys for any list, and the values are unchanged from before.

### Not mutated
- `UpperUnitOnItsLevel.tsx`: a move out of `UpperUnitDetail.tsx`, no new logic.
- `ItemsHeldByUnit.cs`, `UpperItemOutlook.cs`: no mutable logic (records), reported 0 mutants.

## S3 (the fixes after the first candidate review)

Run 2026-12-18 against `lane/epic-6455-d-progress-per-unit-below` @ `bc28972f7`. Gate is 80 % kill rate on both stacks.
Configs: `stryker.6920-s3.backend.json`, `stryker.6920-s3.backend.round2.json` (kill-round narrowing), `stryker.6920-s3.frontend.json`
(same `vitest.stryker.mutation.ts` as above). `perTest` coverage; filters list unit and port classes only (no host, no `API.Integration`);
`check-stryker-config.py` said OK for both backend configs.

| stack | score | tested | killed | survived / no coverage | wall clock |
| --- | --- | --- | --- | --- | --- |
| Backend, first run, 10 files whole (Stryker.NET) | 67.09 % | 158 | 106 | 52 | 5 m 36 s |
| Backend, the same without `WorkItemExtensions.cs` | 84.7 % (94 of 111, with the 3 kills below) | 111 | 94 | 17 | |
| Backend, after kill round, 10 files whole | 69.0 % (109 of 158) | 158 | 109 | 49 | 2 m 18 s for the narrowed round |
| Frontend (StrykerJS, `:57` and `:164` only) | **100 %** | 3 | 3 | 0 | under 1 min |

Why two backend figures: `WorkItemExtensions.cs` is a whole-file glob (Stryker.NET ignores line ranges) and S3 added one 4-line method,
`ExtractParentFieldFromWorkItem`, to a file of about 15 extension methods. The other 47 mutants of that file (32 of them survived or
without coverage) are old code that only the connector's host tests reach, so they drown the S3 lines. Every one of the S3 lines is
accounted for below. The first-run score of the other nine files is 91 of 111 = 82.0 % before the kill round and 84.7 % after.
The gate figure is the nine-file one; the whole-file 69.0 % is kept so nobody reads it as hidden.

Test classes in the filter: `FeatureDtoTest`, `UpperItemRowTest`, `FeatureListRowsTest`, `FeatureListRowsUnitsBelowTest`,
`FeatureListRowsAboveTheTeamsTest`, `FeatureListServiceTest`, `UpperItemsReadTheirUnitsBelowTest` (a port test with no host),
`AzureDevOpsIncrementalSyncTest`, `RefreshFetchDecisionTest`, `UpperUnitRefreshTest`, `LeafUnitRefreshTest`, `WorkItemExtensionsTest`.
`FeatureDtoReadings.cs` and `FeatureListRead.cs` are records without logic (0 mutants).

### Closed by this pass
- `FeatureDto.cs:84` (`readableUnitsBelowIds ?? readableUpperUnitIds`, both coalescing mutants) and `UpperItemFacts.cs:27` (`?? []` on an item
  with no units below): three new tests in `UpperItemRowTest`: the units below follow the set given for them and not the set of the units
  the item sits in (row and item); the fall back to the item's own units when no set is given; `UnitIdsBelowIn` over an item with and an
  item without units below. The first-run mutants are Killed in round 2.
- `WorkItemExtensions.cs:135` `ExtractParentFieldFromWorkItem`: new class `AzureDevOpsParentFieldReadTest` (parent as text; field absent;
  field null). Before it, no unit test read this method (its only caller is the connector sweep, reached by host tests).

### Accepted survivors, S3 lines
- `WorkItemExtensions.cs:135` `&&` to `||`: when the field is absent `parent` is null, so both forms give an empty text; when it is present
  and null the `Convert.ToString` branch also gives an empty text. Equivalent.
- `WorkItemExtensions.cs:136` `?? string.Empty` to `"Stryker was here!"` (no coverage): `Convert.ToString` of a non-null object never returns null. Equivalent.

### Accepted survivors, old code (not changed by S3)
- `FeatureDto.cs:26,30,31,42,54` and `FeatureListRowDto.cs:33,34,43` (`?? ` fallbacks on `upperItem`, `namedCycleTimes`, the team forecast loop),
  `UpperItemFacts.cs:15`, `FeatureListRows.cs:67` (`DependsOn.AddRange`), `IncrementalSync.cs:20`, `FeatureListService.cs:42,60,63,97`
  and 32 survivors / no-coverage mutants in the old methods of `WorkItemExtensions.cs`: lines untouched by S3, pinned (if at all) by the
  acceptance and host suites that the filter leaves out on purpose.

### Not mutated
- `AzureDevOpsWorkTrackingConnector.cs` (17 changed lines in a very large file): the stamp's parent is pinned by three S3 oracle rows in
  `UpperItemsReadTheirUnitsBelowTest` (a parent link added from the parent's side is read again and gets its parent; it is not read again
  on the update after; the parent the sweep names is the one the update stores).
- `FeaturesController.cs` (16 changed lines in a very large file): the set of units below the reader may open is pinned by the
  `FeaturesControllerTest` row `An_item_above_the_Teams_read_singly_names_the_unit_below_that_the_reader_may_open_and_not_the_one_they_may_not`
  (added in S3). The single read of the children through `IFeatureWorkReader` has no mutation evidence; `not measured`.
- Frontend: `UpperUnitFeatureList.tsx:57` and `:164` only (the `childItemsTerm` line and its use): 3 of 3 killed.
