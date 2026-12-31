# Feature Delta: story-6962-work-items-on-graphql

**ADO**: Story #6962 *Work items move to GraphQL*, under Epic #6959. Builds on #6963 (Flow metrics), which is in DELIVER.

**Read first**: ADR-301 (rules for every module), `docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md` (G1 to G10) and
`docs/feature/story-6963-flow-metrics-on-graphql/feature-delta.md`.

## Wave: DISCUSS / Request (verbatim)

Maintainer, 2026-12-27:

> pls run the waves before deliver (we do deliver another day), for stories 6962 and 6964. keep commits local, we will push tomorrow.

> onte that the lfow metrics to graphql is already adding a tiny endpoint for forecasts right now (see parallel session in worktree)

Story #6962:

> Items and their dependencies, for the feature lists and the pages that show items. Also Refresh History: the refresh log belongs to the
> Work Items module, and its endpoint sits on the system info controller today (systeminfo/refreshlog). The module's frontend code lives
> in its own folder and uses the generated types; its hand-written API models and REST service go away. Its queries and mutations, with
> its own schema types and real enums, live in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST
> endpoints are marked deprecated.

## Wave: DISCUSS / What the code shows (2026-12-27)

Read on the branch of #6963 at `dc25e11db`, whose second slice is not merged yet.

- **Seven reads and one change**: the list of a unit, all Features, Features by id, Features by reference, the items below a Feature, the
  number of items of a unit and the refresh log. Three old routes for a Team or Portfolio give the same answers as the list and the number. The change is moving a Feature in the order.
- **The list logic is outside every module**: `FeatureListService`, `FeatureListOwners` and `FeatureListActiveWork` sit in `Services`, the
  rows are built in `API/FeatureListRows.cs`, and `FeaturesController` (18 dependencies) builds the same rows a second time.
- **Two row DTOs say the same**, `FeatureListRowDto` and `FeatureDto`. Only the Delivery timeline reads the difference, `teamForecasts`.
- **Three screens ask for whole Features to show a parent's name**: the item dialogs, the Refinement table and the work distribution chart.
- **The Features page never says that loading failed.** It logs the error and shows the loading look for ever.
- **The Delivery screens use the same grid columns, the same dialog for the items below a Feature and the same parent names**, and read
  Features by id.
- **Which items are worked on today comes from Flow metrics** (`IWorkOnFeatures`), which Work Items may not call.
- **#6963 adds `FlowItem.forecasts`**: completion dates, units without a forecast and the reasons. It has no start dates and does not know
  items above the ones the leaf units work on, whose dates are blended from the items below them.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| W1 | Nothing changes for the user, except W4 | Confirmed (G5 of the Epic) |
| W2 | **The forecasts shown on items in the lists move here, with the lists.** Forecasting owns the code; #6964 no longer covers them | Confirmed (maintainer, 2026-12-27) |
| W3 | **The Delivery screens' own data stays on REST until #6961**: Deliveries, Features by id, and the forecast per unit on them. **The dialogs they share with the lists move for them too**: the items below a Feature and the names of parents | Confirmed (maintainer, 2026-12-27) |
| W4 | **The Features page shows the could-not-load message with Retry**, as the unit lists do | Confirmed (maintainer, 2026-12-27) |
| W5 | Moving a Feature belongs here, because the lists offer it. The order itself stays with Organisation set-up | Confirmed (maintainer, 2026-12-27) |
| W6 | One nwdes feature with five slices. Each can be released | Confirmed (maintainer, 2026-12-27) |

## Wave: DISCUSS / Promises

| # | Promise |
|---|---|
| P1 | The list of a unit shows the same rows, values, order and notes as before, on every level |
| P2 | Someone who may not read a unit gets "not allowed" for its list, whether or not the unit exists; someone who may gets "not found" for a number that does not exist |
| P3 | A Feature the reader may not read is not in a list, and the units, parents and holders they may not read are never named |
| P4 | The items below a Feature that the reader may not open are counted, not named. A Feature they may not read answers like one that does not exist |
| P5 | The dates, the start date, the reasons for a missing forecast and the progress of an item are the same as before, also above the level the leaf units work on |
| P6 | A Feature can be moved to the top, up, down, to the bottom and next to another one, by the same people as today |
| P7 | A move that is not allowed changes nothing: no Premium licence, order taken from the tracker, no write access to every unit that holds the Feature |
| P8 | The Features page says when it could not load, and Retry asks again |
| P9 | Only a system admin reads Refresh History. It shows the same runs, findings and levels |
| P10 | Deliveries, Refinement and the Metrics tab look and work as before |
| P11 | The REST addresses answer as before. Those with a replacement are marked deprecated |

**Exploration judgment:** skipped. The only new behaviour is P8, and it copies a look that exists.

## Wave: DISCUSS / Not in this Story

Delivery screens (#6961); the Forecast tab and forecast updates (#6964); refreshing a unit and its settings (#6966); one item model for
all levels in the database; paging of the lists; removing REST (#6969).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. The unit read guard on the list and the number of items; every other entry checks for itself and says why. Moving keeps its rule: write access to every unit that holds the Feature |
| Lighthouse-Clients CLI / MCP | None. The clients go away; REST stays until #6969 |
| Website marketing surface | N/A, because users see no change worth telling |
| Context map (ADR-270) | Work Items. New schema name `Item`, already in the glossary. No new event. Adding up the items below an item moves from Forecasting to Work Items, which owns the roll-up |
| UI surface (ADR-271) | N/A, because no screen moves |
| Improvement backlog | Checked 2026-12-27. #6380 (remaining long constructors) is in progress in its own worktree and may touch `FeaturesController`; no other open item touches this code. Nothing to do first |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-27)

| # | Decision | Why |
|---|---|---|
| D1 | **Own row type `Item`**, for items of every level. Fields only a Feature has are null on a Work Item | `FlowItem` belongs to Flow metrics, and it is a row of a metric on a past day. A module refers to others by key only (ADR-301, rule 1) |
| D2 | **Forecasting adds `forecasts` and `startForecast` to `Item`**, loaded for all rows at once. It reads the row through `IItemKey` in Work Items' `Contracts`, which gives the Feature's id or none | Same way as `FlowItem.forecasts` in #6963. The answer types (`ForecastDate`, `OutlookReason`) are the same ones |
| D3 | `FlowItem.forecasts` keeps its answer. Only the code that builds an answer is shared | It must equal the REST metrics answer, which does not blend dates from items below |
| D4 | **Walking the items below an item becomes a reader of Work Items** (`IItemsBelowReader`): children, progress, size, units below, level numbers. The three `LeafUnitsWorkingOn…` methods and `ItemsRightAboveTheTeamsBelowEach` go there with it, and their callers in `API` and the active work use it. `OutlookOfEach` stays in Forecasting, fills `UpperItemOutlook` from the new reader and keeps its shape, so Promises does not change | The list needs the numbers and Forecasting needs the tree. Otherwise the list would blend all dates twice |
| D5 | **The logic moves first, behaviour-free**: list service, the facts of a row that are not forecasts, children, readability and the newest findings go into the module, and REST and GraphQL both use them. The forecasts of a row stay with Forecasting; over REST, `API` puts the two together. `FeatureDto` and its builder stay for REST, because Deliveries still read `teamForecasts` | ADR-301. Work Items may not use Forecasting's `Application`. The callers hand in the day and the time zone, so no new entry on the list of allowed edges to the clock is needed |
| D6 | The ports the list needs move into `Contracts`: `IFeatureMoveAuthorization` and `FeatureReadability` (Access), `IFeatureRankingService`, `IFeatureOrderingPolicyProvider` and `IFeaturePositionMap` (Organisation set-up), `IFeatureListReader` (Work Items) | A module may use another one only through its `Contracts` |
| D7 | **Parents get a small read of their own**, `itemNames(references)`: reference, name, address | Three screens load whole Features with forecasts for a name. Also asked for by #6299 |
| D8 | **The move is one mutation, `moveItem(itemId, to)`**, where `to` is exactly one of `before`, `after` or `last: true` | The three cases of today, without the "both or none" case that REST has to refuse |
| D9 | Refusals of a move that the app can run into are reasons in the answer: `NOT_PREMIUM`, `ORDER_FOLLOWS_TRACKER`, `TARGET_NOT_FOUND`. No write access is the error `not-allowed`, an unknown or unreadable Feature is `not-found` | ADR-301 rules 6 and 7, and the choice of #6970 for denied writes. The checks keep their order: Premium, Feature, ordering, write access, target. So the answer never tells about a target the reader may not see |
| D10 | An empty list of references is the error `invalid-request` | The app never sends it |
| D11 | Fields no moved screen reads are not added (`teamForecasts`, `lastUpdated`, `approximate`, named Cycle Times) | #6961 adds what Deliveries need |
| D12 | **The class `Feature` stays as the view model** of the shared grid, and the reads map to it, until #6961. Its REST schema stays for Features by id only | The Delivery grid uses the same columns. Changing 50 files twice gains nothing |
| D13 | `refreshHistory` and all list fields are marked safe to compress. `moveItem` is not, as no change is | None holds a secret. The refresh log is compressed over REST today |
| D14 | **Active work comes through a port of Work Items**, `IItemsInProgress` in its `Contracts`: the references a leaf unit has in progress on a day. Flow metrics implements it | Work Items must not depend on Flow metrics (ADR-270). It takes `FeatureListActiveWork` off the list of exceptions |
| D15 | **The frontend turns a refused move into a failed one**, as a REST refusal is today | The menu announces the new place to screen readers once the move is through; a refusal in the answer would otherwise be announced as a move |
| D16 | **`src/modules/work-items` is used only through its `index.ts`, from its first slice on.** `ApiServiceContext` alone names a port of the module by its file (added 2026-12-31, Story #7036) | ADR-301 rule 10, checked by the layer check |

### Schema (shape, not every field)

```graphql
type Query {
  items: [Item!]!                                  # every Feature the caller may read, in forecast order
  itemNames(references: [String!]!): [ItemName!]!
  itemsBelow(itemId: Int!): ItemsBelow!            # items, hiddenCount
  refreshHistory: [RefreshRun!]!
}
type Unit {
  itemList: ItemList!
  itemCount: ItemCount                             # count, threshold, isOverThreshold; null on the leaf level
}
type ItemList {
  items: [Item!]!  parents: [ItemName!]!  activeWork: [ActiveWork!]!  activeThroughUnreadableUnits: [String!]!
  heldElsewhere: [ItemHeldElsewhere!]!  withoutParent: Int
}
type Item {
  id: Int!  referenceId: String!  name: String!  stateCategory: StateCategory!  estimate: ItemEstimate  # and the other common fields
  size: Int  progress: ItemProgress  units: [NamedUnit!]  unitsBelow: [UnitBelow!]  workPerUnit: [UnitWork!]
  position: Int  move: MoveVerdict  dependsOn: [ItemDependency!]
  forecasts: ItemForecastAnswer  startForecast: ItemStartForecast                                        # added by Forecasting
}
type Mutation { moveItem(itemId: Int!, to: MoveTarget!): MoveItemPayload! }
```

`StateCategory`, the kind of a refresh, the sync mode, the kind of a finding, why a move is blocked and why a dependency is not honoured are
enums. `StateCategory` and `ItemEstimate` are in the schema already: an enum in Flow metrics' `Adapters/GraphQl` and the record `FlowItemEstimate` in its
`Application`. An item is Work Items' concept, so both move to its `Contracts` as a plain enum and a plain record, without GraphQL attributes, which `Contracts`
may not have. Work Items' GraphQl code registers them once under their names (`ItemEstimate`, and `TODO` for one value). The schema file must not change.

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| `FeatureListService`, its owners and active work, `FeatureDependencyRendering`, `RefreshLogService` | EXTEND (move, D5) | They hold the rules already |
| `FeatureListRows`, row building in `FeaturesController`, `RefreshLogDto.ListFor` | EXTEND (move) | Logic in HTTP code |
| `UpperItemOutlooks` | EXTEND (split, D4) | The walk goes to Work Items, the blending stays |
| Loader pattern, `ForecastDate`, `OutlookReason`, `IUnitsOpenToReaderQuery` | REUSE | From #6963 |
| `IFeatureListReader.ParentsOf` | REUSE | It reads names only and tells which units hold the parent |
| `[UnitRead]`, `[ChecksAccessItself]`, `[SafeToCompress]`, `[ReplacedByGraphQl]`, `RequestCaller`, `askGraphQl`, `ServicePortHarness` | REUSE | From #6960, #6970 and #6963 |
| `FeatureListDataGrid`, `WidgetBody`, `useFeatureList`, `useFeatureChildItems` | REUSE (move into the frontend module) | They take plain data or are keyed already |
| `Item`, `ItemList`, `IItemKey`, `IItemsBelowReader`, `IItemsInProgress`, `ItemMoves` | CREATE_NEW | Nothing answers a row or a move outside HTTP |
| `FeatureService.ts`, `getRefreshLogs`, `getUnitSize`, `models/FeatureList.ts`, `ItemChildren.ts`, `RefreshLog.ts` | REPLACE | By the reads and generated types. `getFeaturesByIds` stays in a small service for Deliveries (W3) |

## Wave: DESIGN / Boundaries

```text
                      Unit.itemList · Query.items · itemsBelow · itemNames · refreshHistory · moveItem
                                                    │
        Modules/WorkItems/Adapters/GraphQl ─────────┤◄──── "Item" by name ──── Modules/Forecasting/Adapters/GraphQl
                                                    ▼                                        │ IItemKey, IItemsBelowReader
        Modules/WorkItems/Application   ItemLists · ItemsBelow · ItemMoves · RefreshLogService ◄┘ (Work Items Contracts)
                 │ Contracts only
                 ├─► Access             who may read and move
                 ├─► Organisation set-up  units, positions, ordering policy, placing
                 ├─► Licensing          Premium for a move
                 └─► Forecasting        dates for the dependency decision (as today)

        Flow metrics ──implements──► IItemsInProgress (Work Items Contracts)
```

- **Contexts:** no new edge between contexts, and one exception fewer (D14). S3 updates ADR-270 (roll-up, glossary code names) and
  `ARCHITECTURE.md` section 4.
- **Kernel classes:** checked. `RefreshFinding*`, `RefreshType`, `SyncMode` and `NotHonouredReason` are still held by REST and move with #6978.
- **Frontend:** `src/modules/work-items` with `reads/`, `list/`, `refresh-history/` and one public entry, which the Delivery screens,
  Refinement and Flow metrics import the columns and names from.
- **External calls:** none.

## Wave: DESIGN / Looks

| View | Data on its way | Could not be loaded |
|---|---|---|
| List of a unit | As today: dimmed under a spinner, or a lone spinner | As today: message and Retry |
| **Features page** | As the list of a unit | **New (W4)**, sketch below |
| Items below a Feature | As today, in the dialog | As today, in the dialog |
| Name of a parent | The reference, as today | The reference, as today |
| Number of items in the settings | As today | As today |
| Refresh History | As today | As today |

```text
 Features
 Lighthouse forecasts Features in this order.
┌──────────────────────────────────────────────────────────┐
│                               ( ) Hide Completed Features │
│                                                          │
│            The Features couldn't be loaded.              │
│                        [ Retry ]                         │
└──────────────────────────────────────────────────────────┘
```

It reuses `FeatureListDataGrid` with its `status`, `failureMessage` and `onRetry`, and takes the exact words from the list of a unit. After a move the
Features page keeps its rows undimmed until the new order is there, and the list of a unit dims them, both as today. So the page does not take
over the unit list's rule for "loading" unchanged.

## Wave: DESIGN / Slices

Every slice starts with behaviour-free commits that move the logic it needs (D4 to D6). The small slices come first, so that the item row, the
readability rule and the estimate exist before the large one.

| Slice | Delivers | Promises | Rigor (accepted, 2026-12-27) |
|---|---|---|---|
| **S1** (skeleton) | Refresh History over GraphQL. Brings the module's schema part and the frontend folder | P9 | `standard` |
| **S2** | The items below a Feature, and the names of parents: in dialogs, Refinement and the work distribution chart. Brings `Item` with its common fields | P4, P10 | `standard` |
| **S3** | The list of a unit on any level, with forecasts, start dates, dependencies and active work. D2 to D4 | P1, P2, P3, P5 | `thorough` |
| **S4** | The Features page with its failure look, and moving a Feature, there and on the list of an upper unit | P3, P6, P7, P8 | `thorough` |
| **S5** | The number of items of a unit. The old frontend services and models go; REST is marked deprecated | P10, P11 | `standard` |

S3 is the largest. Its tests that move down (below) go in a test lane beside S4, not into the slice, except the ones it breaks.

### Where every REST address goes

| REST | GraphQL | Slice |
|---|---|---|
| `GET systeminfo/refreshlog` | `refreshHistory` | S1 |
| `GET features/{id}/workitems` | `itemsBelow` | S2 |
| `GET features/references` | `itemNames` | S2 |
| `GET levels/{l}/units/{u}/items`, `GET teams/{id}/feature-list`, `GET portfolios/{id}/feature-list` | `unit.itemList` | S3 |
| `GET features` | `items` | S4 |
| `PATCH features/{id}/rank` | `moveItem` | S4 |
| `GET levels/{l}/units/{u}/size`, `GET portfolios/{id}/size` | `unit.itemCount` | S5 |
| `GET features/ids` | none yet: #6961 (W3). Not marked deprecated here | |

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, no web host. One row per promise, on a leaf unit, a unit above it and a
  unit two levels above it (P5).
- **Same answers (P1, P5):** a test per read compares GraphQL with REST on the demo data. It goes when REST goes.
- **No query per row:** S3 pins that the number of database commands is the same for a list of 5 and of 50 Features on the same units and levels.
- **Moves:** one row per reason of D9, one that a hidden target and an unknown one answer the same, and a frontend test that a refused move
  is not announced (D15).
- **Shared dialogs (P10):** the Delivery component tests mock the new reads instead of `getFeatureWorkItems`, and one of them opens the
  dialog and checks its items and the name of a parent.
- **Frontend:** mapping, gates and columns in `.test.ts`; one or two component tests per screen, with loading and failure pinned.
- **Formal model:** not used. No new state or concurrency; placing keeps its transaction.
- **E2E:** `FeaturesPage.moveToTop` waits for the `PATCH` to `/rank`; S4 makes it wait for the `moveItem` answer and runs the spec
  `ManualSortingMove`. `perf/helpers/rounds.ts` reads the refresh log over REST and keeps doing so until #6969.

### Slow tests in the area (CI run 52131958339)

"Host" means: on the list of tests that still start a web host.

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| S1 | `RefreshLogFindingsPersistenceTest` | 7 | 24.4 s | Read first; keep what needs the database, move the choice of the newest findings to unit level |
| S3 | `Dependencies.Slice02DependencyDetailTest` (host) | 23 | 25.9 s | Service port |
| S3 | `Dependencies.Slice01DependencyCountTest`, `Slice04DependencySettingsTest` (host) | 18 | 13.3 s | Service port |
| S3 | `FastWithManyFeatures.Slice04OneListPerOwnerScenarios` (host) | 10 | 16.7 s | Service port |
| S3 | `Acceptance.OneKindOfUnit.OneHolderPerItemTest` | 13 | 24.3 s | Starts no host. Only the rows that read the list; most is about the refresh |
| S4 | `ManualSorting.Slice01FeaturesViewTest`, `Slice02ManualRankTest`, `Slice03RelativeMovesTest` (host) | 62 | 45.8 s | Service port, on the list and `ItemMoves` |
| S4 | `FeatureMoveAuthOffIntegrationTest`, `FastWithManyFeatures.Slice01WalkingSkeletonScenarios` (host) | 4 | 2.8 s | Service port |
| S2 | `WorkItemEstimateApiIntegrationTest` (host) | 26 | 15.2 s | Service port; rows about Features by id stay for #6961 |
| S5 | `FastWithManyFeatures.Slice06PortfolioSizeScenarios` (host) | 6 | 8.0 s | Service port |
| stay | `FeatureListParityOnPostgresTests`, `RefreshLogStoreParityOnBothProvidersTests`, the two migration tests | 27 | 43.6 s | Their subject is the database |
| S3 | `UpperUnitFeatureList.*` and `LeafUnitFeatureList.*` component tests | 63 | 25 s | Rules onto the read's mapping; keep one or two per screen |
| S2 | `featureChildItemsDialog*.test.tsx` | 23 | 19.6 s | Onto the hook |

## Wave: DESIGN / Risks

1. **#6963 is not finished.** Its second slice brings the loader and the readable units this design uses. Before DELIVER: a check of the
   names in this file against the merged code.
2. **Dates above the leaf units' items** change if the walk is split wrongly (D4). S3 pins them on data with three levels first, then splits.
3. **The same grid serves REST and GraphQL rows** until #6961. The mapping test compares both for one Feature.
4. **"Exactly one of" inputs** (D8) are read from the library's documentation, not tried here. If the type generator cannot handle them, `to`
   becomes an enum plus an optional number, and the "wrong pair" case is `invalid-request`.

## Wave: DEVOPS (2026-12-27)

- **Platform risk:** none. Same process, port and database; no migration, no new secret, no new pipeline stage.
- **Rollback:** the previous release. REST stays, so an old browser tab keeps working during an update.
- **What to watch:** size and time of the largest list on the demo data before and after S3, in the slice record.
- **OpenAPI contract (ADR-297):** eight more addresses become deprecated in `openapi/v1.json` (the two old list routes are already); that is no breaking change.
- **Usage data:** N/A, because users get nothing new to use. The existing events come from the browser and stay.

## Wave: DESIGN / Review (2026-12-27)

An independent review took two rounds: 18 findings, four of them blockers, all worked in above. The second round approved the design with three
corrections of the text, which are applied. The review read the code; nothing was built or run.

## Before DELIVER

1. Done: the maintainer accepted the design and the rigor per slice on 2026-12-27.
2. #6963 is merged up to its second slice at least, and the names in this file are checked against the merged code.
3. The maintainer says so. The Story stays in `Next` until then.
