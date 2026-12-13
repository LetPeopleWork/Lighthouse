# Mutation testing — 6838 (A3: one holder per item above the leaf units)

Run 2026-12-13 against `main` @ `b9a1a4c3d`. Gate is 80 % kill rate on each stack touched. Stryker.NET 5.2.0 with
`perTest` coverage and concurrency 4; StrykerJS with `perTest` coverage and incremental mode.

Scope: the production files the slice's `levels`/`workitems` commits changed since `46bc976cb`. The Swagger filters,
`VersionController.cs` and the `Program.cs` Swagger lines in the same range belong to Story 6714, which has its own run.

**Status: frontend gate met; backend kill-round tests committed, the narrowed backend re-run is still open.**

| run | config | scope | tests | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 holding | `stryker.6838.backend.json` | 9 files | 1363 | **77.83 %** | 212 | 165 | 28 | 19 | 4 m 40 s |
| 2 lists | `stryker.6838.lists.backend.json` | 10 files | 134 | **42.17 %** | 230 | 97 | 28 | 105 | 2 m 30 s |
| frontend | `stryker.6838.frontend.json` | 6 files, changed lines | narrowed | **80.65 %** | 62 | 50 | 12 | 0 | 2 m 30 s |

Backend, whole files: 262 of 442, 59.3 %. Over the lines the slice added or changed (mutants whose span touches a line of
`git diff 46bc976cb..HEAD`): 42 of 118, **35.6 %** before the kill round. Run 2's whole-file figure is dominated by
untouched code in `DeliveryRepository.cs`, `WorkItemRepository.cs` and `FeatureRepository.cs` that only host or
acceptance tests reach.

## Backend, slice lines, first runs

| file | tested | killed | unkilled after first run |
| --- | --- | --- | --- |
| `Models/Feature.cs` | 1 | 0 | L120 `IsHeldByAnotherUpperUnitThan` |
| `Modules/WorkItems/Adapters/Persistence/ItemHolderStore.cs` | 17 | 3 | take, release, mirror on the loaded item |
| `Modules/WorkItems/Application/FeatureBlockedEvents.cs` | 1 | 0 | L85 publish of `ItemLeftUpperUnit` |
| `Modules/WorkItems/Application/FeatureSync.cs` | 15 | 14 | L65 `continue` for an item another unit holds |
| `Modules/WorkItems/Application/RemainingWorkRefresh.cs` | 2 | 2 | |
| `Modules/WorkItems/Application/TeamItemSync.cs` | 7 | 3 | the shared-items warning (L46, L109, L111) |
| `Modules/WorkItems/Application/UpperUnitHolding.cs` | 9 | 4 | L18, L31, L37, L40, L42 |
| `Modules/WorkItems/Application/UpperUnitStartsOver.cs` | 2 | 0 | both statements |
| `API/FeatureListRows.cs` | 2 | 0 | L26, L27 `AddRange` |
| `API/PortfolioController.cs` | 6 | 5 | L133 `startsOver = false` |
| `Modules/OrganisationSetup/Adapters/Persistence/UpgradeNoteSources.cs` | 4 | 0 | moved-item ordering and grouping |
| `Modules/OrganisationSetup/Application/Structure/OrganisationStructureQuery.cs` | 3 | 2 | L68 ordering (line touched by a comma only) |
| `Modules/Promises/Application/Policies/ItemLeftUpperUnitDeliveryHandler.cs` | 5 | 0 | all |
| `Services/Implementation/FeatureListService.cs` | 5 | 2 | L56 ordering, L58 holder name |
| `Services/Implementation/Repositories/DeliveryRepository.cs` | 8 | 0 | `RemoveItemFromActiveDeliveriesOf` |
| `Services/Implementation/Repositories/FeatureRepository.cs` | 25 | 7 | state reads, `ClaimedButHeldElsewhere`, `OfAnyUpperUnit` |
| `Services/Implementation/Repositories/WorkItemRepository.cs` | 6 | 0 | `CountItemsOfLeafUnitAlsoReadByAnother` |

## Kill round (tests committed, re-run open)

| test (class) | scenario it pins | aims at |
| --- | --- | --- |
| `ItemHolderStoreTest` (new) | an unheld item goes to the taker and no other item does; an item another unit holds stays; taking one already held answers true; a loaded item answers its new holder and the other loaded item does not change; the holder lets go of one item and keeps the other; a unit cannot release another's item | every `ItemHolderStore` mutant, `Feature.cs` L120 |
| `UpperUnitHoldingTest` (new) | a refresh releases only what the query dropped, publishes only real departures, keeps claiming what another unit holds, stores the claims once | L31, L37, L40, L42 |
| `UpperUnitStartsOverTest` (new) | starting over drops every claim and publishes each departure | both statements, `FeatureBlockedEvents.cs` L85 |
| `ItemLeftUpperUnitDeliveryHandlerTest` (new) | the item leaves the unit's active Deliveries; the log tells only when it was in one | all five |
| `DeliveryRepositoryTest` | only the unit's active Deliveries lose the item; an archived one and another unit's keep it | all eight |
| `WorkItemRepositoryTest` | the shared count is per leaf unit; zero for a unit nobody shares with | all six |
| `FeatureRepositoryTest` | the claimed-but-held-elsewhere read names only items another unit holds; the four state reads read only held items in their categories | the state reads, L123 |
| `TeamWorkItemRefreshTest` | a leaf unit with shared items warns once, with none it does not | L46, L109, L111 |

Each new row was seen red on a deliberate break, then the production code restored: the mirror call in
`ItemHolderStore`, `removed > 0` to `>= 0`, the archived condition in `DeliveryRepository`, `shared > 0` to `>= 0`, and
the negation in `UpperUnitHolding` made eight rows red (`dotnet test` over the eight classes: 97 tests, 8 failed; green
before the breaks and after the restore, 97 passed).

## Accepted or open survivors

| file:line | mutant | triage |
| --- | --- | --- |
| `UpperUnitHolding.cs:18` | `false` → `true` in `ClaimedBy` | equivalent: the claimed set is only replaced, never extrapolated |
| `PortfolioController.cs:133` | `startsOver = false` → `true` | equivalent: the save callback always sets it before it is read |
| `FeatureRepository.cs:119, 122` | `AsEnumerable` → `Reverse` | equivalent: ordered afterwards, or turned into a dictionary |
| `FeatureRepository.cs:138` | `&&` → `\|\|` in `OfAnyUpperUnit` | equivalent: each unit's list is filtered by its holder afterwards |
| `FeatureSync.cs:65` | `continue` removed | open: a Feature with a holder cannot be built without the store, so `FeatureSyncTest` (mocks) cannot reach it; pinned by `Tests.Acceptance.OneKindOfUnit.OneHolderPerItemTest` |
| `UpgradeNoteSources.cs` | ordering, grouping | open: needs a fast store test over `ItemsMovedAtUpgrade` rows |
| `FeatureListService.cs:56, 58` | ordering, holder name | open: one `FeatureListServiceTest` row |
| `FeatureListRows.cs:26, 27` | `AddRange` | open: one `FeatureListRowsTest` row |
| `OrganisationStructureQuery.cs:68` | ordering | pre-existing logic on a line the slice touched with a comma |

## Frontend survivors

| file:line | mutant | triage |
| --- | --- | --- |
| `ItemsHeldElsewhereNote.tsx:26` | default list → `["Stryker was here"]` | open: the default is used only when the answer omits the field |
| `ItemsHeldElsewhereNote.tsx:47, 67, 70` | `sx` objects and strings emptied | styling, not behaviour |
| `ItemsHeldElsewhereNote.tsx:62` | a condition → `false`, a string emptied | open: check before the next round |
| `UpperUnitFeatureList.tsx:101` | Retry handler → `() => undefined` | open: the note's Retry wiring is not clicked in the list test |
| `UpgradeNotesBox.tsx:189` | React `key` emptied | equivalent for one line |
| `models/FeatureList.ts:15, 17` | `heldElsewhere` item schema `{}`, default list | open: the schema tests do not parse a `heldElsewhere` answer |

## Not mutated

- Migrations, Designer and snapshot files; `LighthouseAppContext.cs` (EF model, pinned by `NoPendingModelChangesTest`).
- Records, interfaces and DTOs with no logic: `MovedItemNote`, `ItemLeftUpperUnit`, `LeafUnitAtWork`, `ItemHeldElsewhere`,
  `UpperItemsSynced`, `LeafItemSyncResult`, `FeatureListRead`, `UpgradeNotesView`, `ItemMovedAtUpgradeRecord`,
  `FeatureListDto`, `UpgradeNotesDto`, `IItemHolders`, `IUpperUnitStartsOver`, `IUpgradeNoteSources` and the repository
  interfaces.
- DI registration: `Program.cs`, `WorkItemsModule.cs`, `PromisesModule.cs`.
- A changed argument or name only: `PortfolioFeatureRefresh.cs`, `PortfoliosFedByTeam.cs`, `FeatureListActiveWork.cs`,
  `PortfolioForecastView.tsx`, the renames in `UpperUnitFeatureList.tsx`.
- The frontend run needed `/src-tauri/target` in `ignorePatterns`: the first attempt copied 33 GB of Rust build output
  into the sandbox and node ran out of heap after 3 m 24 s.

## Still to do

A narrowed backend kill-round run (the files with unkilled slice lines, the class filters of runs 1 and 2 plus the four
new classes) to record the score after this round, and the open rows above.
