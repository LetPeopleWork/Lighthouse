# S13 (#6395) baseline re-count: aggregate boundaries in persistence

Read-only recount, 2026-12-05, worktree `tingly-questing-walrus` (HEAD b354940a4). The brief
(`docs/feature/epic-6264-modular-monolith/slices/slice-39-s13-aggregate-boundaries-in-persistence.md`) was
verified in code on 2026-10-22. All paths are under `Lighthouse.Backend/Lighthouse.Backend/` unless noted.
Nothing was built or run. Counts come from `grep` over the source.

## 1. The brief's "Problem" claims, old to new

| # | Brief says | Today | Verdict |
|---|---|---|---|
| 1 | Forecasts have their own tables. `ForecastBase` holds `WhenForecast` and `StartForecast` rows. `IndividualSimulationResult` holds one row per bucket. | Still true. `Models/Forecast/ForecastBase.cs`, `WhenForecast.cs`, `StartForecast.cs`, `IndividualSimulationResult.cs`. One table (`ForecastBase`), two subtypes. The two subtypes use different column names for the same keys: `StartForecast.FeatureId` maps to `StartFeatureId` and `TeamId` to `StartTeamId` (`Data/LighthouseAppContext.cs:286-293`). | Holds. New detail: two FK column pairs on one table. |
| 2 | Cascade FKs for `Feature.Forecasts` and `Feature.StartForecasts` are in `Data/LighthouseAppContext.cs` (about l.241-281). | Lines moved. `Feature.Forecasts` cascade: 270-274. `Feature.StartForecasts` cascade: 280-284. `StartForecast` to `Team` cascade: 300-304 (a deleted Team deletes its start rows). `IndividualSimulationResult` to `Forecast` cascade: 306-310. `WhenForecast` to `Team` is `SetNull`: 519-523. | Holds, lines moved by about +29. The brief does not mention that the Team FK differs between the two subtypes (Cascade vs SetNull). Both stay as they are (D-6264-13). |
| 3 | Feature carries forecast logic (`GetLikelhoodForDate`, `AggregatedWhenForecast`). | `Models/Feature.cs` (still in the `Models` kernel, not in the WorkItems module). Members: `Forecast` 52-58 (builds `new AggregatedWhenForecast(Forecasts)` on every call), `Forecasts` 60, `StartForecasts` 66, `CanBeForecast` 133, `WhenWorkBegins` 152-173, `StartForecastFor` 176, `CompletionForecastFor` 180, `TeamsWithoutForecast` 200-228, `HasForecastRowFor` 235, `GetLikelhoodForDate` 240-256, `SetFeatureForecasts` 300, `SetStartForecasts` 318. | Holds, and it is wider than the brief says. `AggregatedWhenForecast` is a separate class (`Models/Forecast/AggregatedWhenForecast.cs`), not a Feature method. The logic to move is about 11 members, not 2. |
| 4 | `FeatureRepository.cs:59-66` includes Portfolios, FeatureWork to Team, Forecasts to SimulationResults, StartForecasts to SimulationResults, DependsOnReferences. | Lines moved. There are now **four** include sites, not one (section 2). The one the brief means is `GetFeatures()` at `Services/Implementation/Repositories/FeatureRepository.cs:202-215`. | Holds, but there are four chains. Two of them (`WholeGraphWithoutHistograms`, `FeaturesWorkedOnBy`) drop `SimulationResults` yet still load every forecast row. |
| 5 | `PortfolioRepository` includes Forecasts. | `Services/Implementation/Repositories/PortfolioRepository.cs:135`: `GetAllProjectsWithIncludes()` (129-140) loads `Features -> Forecasts -> SimulationResults`. A sibling `PortfoliosWithoutForecasts()` (116-127) already exists and does not. | Holds. The "without forecasts" shape already exists for the forecast round. |
| 6 | `DeliveryRepository` includes Forecasts. | `Services/Implementation/Repositories/DeliveryRepository.cs:149`: `GetAllDeliveriesWithIncludes()` (143-152) loads `Portfolio`, `Features -> Forecasts -> SimulationResults`, `Features -> FeatureWork -> Team`. Used at lines 13, 21, 27, 41. | Holds. |
| 7 | "Every Feature load drags in its whole forecast history." | `Forecasts` and `StartForecasts` are current state, not history: `SetFeatureForecasts` and `SetStartForecasts` clear and rewrite both lists in full on every run (`Feature.cs:300-328`). So the load is "all current forecast rows plus their histogram rows", per Feature and per Team that works it. | The word "history" is wrong. Row volume is still large because `IndividualSimulationResult` has one row per outcome bucket. |
| 8 | OUT: no FK or cascade removal. | Unchanged in code. | Holds. |

**Contradictions and traps to note for DESIGN**

- A Feature read through `GetFeatures()` carries `StartForecasts`. A Feature reached through `PortfolioRepository.GetAllProjectsWithIncludes()` or `DeliveryRepository.GetAllDeliveriesWithIncludes()` carries **no** `StartForecasts`, so `Feature.WhenWorkBegins` answers `NotKnown` on those graphs. The comment at `FeatureRepository.cs:208-212` names this trap. A forecast read port must keep that difference or remove it on purpose.
- `Feature.TeamsWithoutForecast` reads `Forecasts` and `FeatureWork.Team`. `Models/Forecast/DeliveryCompletionForecast.cs:27-29` re-derives the same gap because "that depends on the caller's EF includes".
- Feature, Portfolio, Delivery and the forecast entities all still live in `Models/` (the kernel). Only `LeafCapacity` and `ForecastFingerprint` sit in `Modules/Forecasting/Domain/`. The forecast rows have no Forecasting-context home yet.

## 2. Catalogue of every `Include` / `ThenInclude` chain

Search: `Include(` and `ThenInclude(` over all production `.cs` outside `Migrations/` and `obj/`. About 51 call lines in 8 files. No query service or controller calls `Include` directly. Every chain is in a repository or store.

"Owner" is the ADR-270 context that owns the pulled entity. "Cross" means the chain pulls an entity across a context boundary from its root.

### 2.1 FeatureRepository (root `Feature`, owner Work Items)

| File:line | Method | Pulls | Owner of pulled entity | Cross? |
|---|---|---|---|---|
| `FeatureRepository.cs:82-85` | `WholeGraphWithoutHistograms` (`AsNoTrackingWithIdentityResolution`) | `Portfolios`; `FeatureWork -> Team`; `Forecasts` (no SimulationResults); `DependsOnReferences` | Portfolio, Team: Organisation set-up. `FeatureWork`, `DependsOnReferences`: Work Items. `Forecasts`: Forecasting. | Yes: Portfolio, Team, Forecasts |
| `FeatureRepository.cs:98-102` | `FeaturesWorkedOnBy` | `Portfolios`; `FeatureWork -> Team`; `Forecasts`; `StartForecasts`; `DependsOnReferences` | same | Yes |
| `FeatureRepository.cs:158-162` | `ListRead` (behind `FeaturesOfPortfolio`, `FeaturesOfTeam`) | `Portfolios`; `FeatureWork -> Team`; `Forecasts -> SimulationResults`; `StartForecasts` where `TeamId == null` `-> SimulationResults`; `DependsOnReferences` | same | Yes |
| `FeatureRepository.cs:207-214` | `GetFeatures()`, behind `GetAll`, `GetById`, `GetByPredicate`, `GetAllByPredicate`, `WholeFeaturesWhere`, `FeatureWithReferenceId` | `Portfolios`; `FeatureWork -> Team`; `Forecasts -> SimulationResults`; `StartForecasts -> SimulationResults`; `DependsOnReferences` | same | Yes |

Callers of those four (production only), so the blast radius is known:

| Repository method | Called from |
|---|---|
| `WholeGraphWithoutHistograms` | `Modules/WorkItems/Application/Dependencies/FeatureDependencyRendering.cs` |
| `FeaturesWorkedOnBy` | `Modules/Forecasting/Application/ForecastService.cs:135` |
| `ListRead` via `FeaturesOfPortfolio` / `FeaturesOfTeam` | `Services/Implementation/FeatureListService.cs`; `FeaturesOfPortfolio` also in `Modules/Forecasting/Adapters/Background/ForecastUpdater.cs` |
| `GetFeatures()` via `FeaturesWithRealWorkForTeam` | `Modules/FlowMetrics/Application/TeamMetricsService.cs` |
| `GetFeatures()` via `DoneFeaturesOfPortfolio`, `DoingOrDoneFeaturesOfPortfolio`, `ToDoOrDoingFeaturesOfPortfolio`, `ToDoDoingOrDoneFeaturesOfPortfolio`, `EveryFeatureOfPortfolio` | `Modules/FlowMetrics/Application/PortfolioMetricsService.cs` |
| `GetFeatures()` via `FeaturesWithReferenceIds`, `FeaturesWithIds` | `API/FeaturesController.cs`; `Services/Implementation/InProgressFeatureResolution.cs` |
| `GetFeatures()` via `FeatureWithReferenceId` | `Modules/WorkItems/Application/WorkItemService.cs` (the refresh path: lines 954, 1255, 1402, 1445) |

The last row matters for the "refresh and forecast in parallel" goal: the **refresh** loads each existing Feature together with all its forecast rows and histogram rows, then saves the Feature graph. The forecast round rewrites the same rows. That is the conflict surface to measure.

### 2.2 PortfolioRepository (root `Portfolio`, owner Organisation set-up)

| File:line | Method | Pulls | Owner | Cross? |
|---|---|---|---|---|
| `PortfolioRepository.cs:77` | `Remove` | `Features` | Work Items | Yes (to cascade the join rows) |
| `PortfolioRepository.cs:89` | `StoredOnConnection` | `WorkTrackingSystemConnection.AdditionalFieldDefinitions` | Tracker integration | Yes |
| `PortfolioRepository.cs:122-125` | `PortfoliosWithoutForecasts` (`AsNoTrackingWithIdentityResolution`) | `OwningTeam`; `Features -> FeatureWork -> Team.WorkTrackingSystemConnection.Options`; `WorkTrackingSystemConnection.Options`; `WorkTrackingSystemConnection.AdditionalFieldDefinitions` | Team: Org set-up (same). Features, FeatureWork: Work Items. Connection and options: Tracker integration. | Yes: Features, Connection |
| `PortfolioRepository.cs:134-138` | `GetAllProjectsWithIncludes`, behind `GetAll`, `GetById` | `Features -> FeatureWork -> Team.WorkTrackingSystemConnection.Options`; `Features -> Forecasts -> SimulationResults`; `WorkTrackingSystemConnection.Options`, `.AdditionalFieldDefinitions`, `.WriteBackMappingDefinitions` | Features: Work Items. Forecasts: Forecasting. Connection and children: Tracker integration. | Yes: Features, Forecasts, Connection |

Consumers of `OneWithoutForecasts` / `AllWithoutForecasts`: `ForecastUpdater.cs`, `API/PortfolioController.cs`, `API/PortfoliosController.cs`, `API/TeamController.cs`, `API/TeamsController.cs`.

### 2.3 DeliveryRepository (root `Delivery`, owner Promises)

| File:line | Method | Pulls | Owner | Cross? |
|---|---|---|---|---|
| `DeliveryRepository.cs:88` | `GetByIdForUpdate` | `Features` | Work Items | Yes (Delivery to Feature join) |
| `DeliveryRepository.cs:96` | `GetFeaturesByIds` (root is `Feature`) | `Portfolios` | Org set-up | Yes |
| `DeliveryRepository.cs:148-150` | `GetAllDeliveriesWithIncludes` | `Portfolio`; `Features -> Forecasts -> SimulationResults`; `Features -> FeatureWork -> Team` | Portfolio, Team: Org set-up. Features: Work Items. Forecasts: Forecasting. | Yes: Portfolio, Features, Forecasts, Team |

Consumers of `GetRecordableByPortfolio`: `Modules/Promises/Application/Policies/DeliveryForecastPublishingHandler.cs`, `DeliveryMetricSnapshotRecordingHandler.cs`, `Services/Implementation/BackgroundServices/Update/PortfolioUpdater.cs`. `GetByPortfolioAsync`: `API/DeliveriesController.cs`.

### 2.4 Other repositories and stores

| File:line | Root | Pulls | Owner of pulled | Cross? |
|---|---|---|---|---|
| `TeamRepository.cs:22-24` | `Team` | `WorkTrackingSystemConnection.Options`, `.AdditionalFieldDefinitions`, `.WriteBackMappingDefinitions` | Tracker integration | Yes |
| `TeamRepository.cs:59` | `Team` | `WorkTrackingSystemConnection.AdditionalFieldDefinitions` | Tracker integration | Yes |
| `WorkItemRepository.cs:15`, `:20` | `WorkItem` | `Team` | Org set-up | Yes |
| `WorkTrackingSystemConnectionRepository.cs:18-20` | `WorkTrackingSystemConnection` | `Options`, `AdditionalFieldDefinitions`, `WriteBackMappingDefinitions` | Tracker integration (same) | No |
| `Modules/OrganisationSetup/Adapters/Persistence/ConnectionMappingStore.cs:29, 41, 59, 159` | `ConnectionMappingRecord` | `Levels` | Org set-up (same) | No |
| `Modules/OrganisationSetup/Adapters/Persistence/OrganisationStructureStore.cs:44, 56, 104` | `OrganisationStructureRecord` | `Levels` | Org set-up (same) | No |

Totals: 8 files. Cross-context chains in 5 of them (FeatureRepository, PortfolioRepository, DeliveryRepository, TeamRepository, WorkItemRepository). Chains that load `Forecasts`: 4 in FeatureRepository, 1 in PortfolioRepository, 1 in DeliveryRepository, so **6 sites**. 4 of those 6 also load `SimulationResults` (FeatureRepository 158-162 and 207-214, PortfolioRepository 135, DeliveryRepository 149). `StartForecasts` is loaded at 3 sites, all in FeatureRepository (98-102, 158-162, 207-214).

## 3. Readers of `Feature.Forecasts`, `Feature.StartForecasts` and the forecast logic

Production code. File:line is where the member is used. Searched: `.Forecasts`, `.StartForecasts`, `.Forecast` (singular, the aggregate), `GetLikelhoodForDate`, `WhenWorkBegins`, `CompletionForecastFor`, `StartForecastFor`, `TeamsWithoutForecast`, `CanBeForecast`, `SetFeatureForecasts`, `SetStartForecasts`.

### 3.1 Inside the Feature itself and the forecast model

| File:line | What it does |
|---|---|
| `Models/Feature.cs:56` | `Forecast` getter: folds `Forecasts` into one `AggregatedWhenForecast` on every access. |
| `Models/Feature.cs:167` | `WhenWorkBegins`: `StartForecasts.Find(TeamId is null)`. |
| `Models/Feature.cs:177`, `:181` | `StartForecastFor(team)`, `CompletionForecastFor(team)`. |
| `Models/Feature.cs:209`, `:237` | `TeamsWithoutForecast`, `HasForecastRowFor`: read `Forecasts`. |
| `Models/Feature.cs:240-256` | `GetLikelhoodForDate`: reads `Forecast`. |
| `Models/Feature.cs:300-328` | `SetFeatureForecasts`, `SetStartForecasts`: write (clear and refill). |
| `Models/Forecast/DeliveryCompletionForecast.cs:55` | `feature.Forecasts.FirstOrDefault(...)`: per-Team row for a Delivery's joint forecast. `Build` is at :22. |
| `Models/Forecast/FeatureForecastWindow.cs:12` | `feature.Forecast`: worst-case days for the chart window. |
| `Models/Delivery.cs:66-67` | `TeamsWithoutForecast` over its Features. |
| `Models/Delivery.cs:627` | `feature.Forecasts.TrueForAll(HasSufficientData)`. |
| `Models/Delivery.cs:664` | `feature.GetLikelhoodForDate(...)` for the per-Feature metric. |

### 3.2 DTO mapping and views (API)

| File:line | What it does |
|---|---|
| `API/DTO/FeatureDto.cs:25, 33, 37, 40, 46-47` | `LastUpdated` from `Forecast.CreationTime`; `TeamsWithoutForecast`; `Forecast.CreateForecastDtos`; `WhenWorkBegins`; per-Team `StartForecastFor` and `CompletionForecastFor`. |
| `API/DTO/FeatureListDto.cs:53, 59, 63, 66` | Same four for the Feature list row. |
| `API/DTO/DeliveryWithLikelihoodDto.cs:97, 162, 165, 172, 174` | Delivery `TeamsWithoutForecast`; per-Feature `GetLikelhoodForDate`; `feature.Forecast.CreateForecastDtos`; `HasSufficientData`. |
| `API/DTO/FeatureStartDto.cs:22` | Reads `FeatureStart.Forecast` (the start record, not `Feature.Forecast`). Indirect reader. |
| 7 API files call `FeatureForecastWindow.EndFor(start, features)` (9 call sites) | `API/DeliveryRulesController.cs:64`, `DeliverySourcesController.cs:164`, `FeatureListRows.cs:32`, `FeaturesController.cs:234`, `PortfolioMetricsController.cs:131, 284, 302`, `TeamFeatureSizeMetricsController.cs:51`, `TeamMetricsController.cs:143`. Each reads `Feature.Forecast` through the helper. |
| `API/ForecastController.cs:124` | Uses the helper for a manual forecast (no Feature entity). |

### 3.3 Delivery forecast publishing and other module readers

| File:line | What it does |
|---|---|
| `Modules/Promises/Application/DeliveryMetricValuesProjector.cs:82, 122-127` | `delivery.TeamsWithoutForecast`; `FeatureForecastWindow.EndFor`; `DeliveryCompletionForecast.Build(delivery.Features)`. |
| `Modules/Promises/Application/Policies/DeliveryForecastPublishingHandler.cs:34-50` | Loads Deliveries (with forecasts) and publishes. Skips the load when the Portfolio has no Delivery (comment at :36). |
| `Modules/Forecasting/Application/WriteBack/WriteBackTriggerService.cs:296, 307, 317` | `feature.Forecast` and `feature.WhenWorkBegins` for date write-back to the tracker. |
| `Modules/Forecasting/Application/ForecastService.cs:78` | `fakeFeature.Forecast` for a manual "when" answer (in-memory Feature, no database). |
| `Modules/Forecasting/Application/ForecastService.cs:401, 414` | **Writers**: `SetStartForecasts`, `SetFeatureForecasts`. |
| `Modules/WorkItems/Application/Dependencies/FeatureDependencyRendering.cs` | Gets `WholeGraphWithoutHistograms`. Not a direct member reader in the grep; confirm in DESIGN whether it uses `Forecast`. |

Distinct production files that read or write the forecast members, counting the seven window-helper callers: about 19.

### 3.4 Repository-level write: ConfirmForecastsAsOf

`FeatureRepository.cs:29-39` `ConfirmForecastsAsOf` runs two `ExecuteUpdateAsync` over `Set<WhenForecast>()` and `Set<StartForecast>()` (forecast tables, written from the Feature repository). Called from `ForecastUpdater.cs:351-358`.

### 3.5 Demo data, E2E

- Demo data (`Platform/DemoData/`, `Models/DemoData/`): **no** reference to `Forecasts`, `StartForecasts`, `WhenForecast`, `StartForecast` or `SimulationResults`. Demo Features get forecasts only because a forecast round runs afterwards. So "demo data" is not a reader today.
- E2E (`Lighthouse.EndToEndTests`): matches are UI text only. No link to the backend entity.

### 3.6 Tests (counted separately)

In `Lighthouse.Backend/Lighthouse.Backend.Tests`, `.cs` files, excluding `obj/`:

| Pattern | Files | Lines |
|---|---|---|
| `.Forecasts` or `.StartForecasts` | 51 | 172 |
| `Forecasts =` or `StartForecasts =` (initialiser) | 2 | 2 |
| `SetFeatureForecasts` or `SetStartForecasts` | 30 | 89 |
| `GetLikelhoodForDate` | 7 | 17 |
| `.Forecast` (singular aggregate) | 142 | 296 |
| `WhenWorkBegins` | 3 | 16 |
| `CompletionForecastFor` / `StartForecastFor` | 2 | 9 |
| `TeamsWithoutForecast` | 12 | 42 |
| Union of all of the above | **154 files** | **649 lines** |

Biggest: `Modules/Forecasting/Application/ForecastServiceTest.cs` (86 lines), `Models/FeatureWhenWorkBeginsTest.cs` (54), `Models/FeatureUnknownForecastTest.cs` (33), `Models/FeatureMissingForecastRowTest.cs` (19), `Models/Forecast/DeliveryCompletionForecastTest.cs` (18), `Models/FeatureTest.cs` (15), `API/DTO/DeliveryUnknownForecastDtoTest.cs` (15), `API/DTO/FeatureDtoStartForecastTest.cs` (14). The 51 files that touch `.Forecasts` / `.StartForecasts` sit in: API/Integration 10, Services/Implementation 8, Modules/Forecasting 8, Integration/Containers 6, Models 6, API/DTO 5, other 8.

Relational tests that pin the include shapes today (real SQLite, so the queries translate): `Services/Implementation/Repositories/FeatureGraphReaderRelationalTest.cs`, `ForecastGatherReaderRelationalTest.cs`, `FeatureListReaderRelationalTest.cs`, `PortfolioCatalogueReaderRelationalTest.cs`, `ForecastConfirmationRepositoryRelationalTest.cs`. Postgres parity: `Integration/Containers/FeatureListParityOnPostgresTests.cs`, `TeamMetricsReadsParityOnBothProvidersTests.cs`, `PortfolioMetricsReadsParityOnBothProvidersTests.cs`, `LighterRoundsOnPostgresTests.cs`.

## 4. Where forecasts are written, and which events follow

Write path for one Portfolio (`Modules/Forecasting/Adapters/Background/ForecastUpdater.cs`):

1. `ForecastOnTheLane` (:216) loads the Portfolio with `OneWithoutForecasts` (:218).
2. `ForecastPortfolio` (:265) calls `IForecastService.UpdateForecastsForPortfolio` (`Modules/Forecasting/Application/ForecastService.cs:93`).
3. The service loads Features with `featureRepository.FeaturesWorkedOnBy` (:101, :135), simulates, then calls `UpdateFeatureForecasts` (:386-418). That calls `feature.SetStartForecasts` (:401) and `feature.SetFeatureForecasts` (:414), which clear and refill both child lists.
4. `fingerprintStore.TryMarkRunning`, then `featureRepository.Save()` (:120-121) commits the graph. This is the one transaction that writes `ForecastBase` and `IndividualSimulationResult` rows.
5. If inputs were unchanged, no simulation runs. `ConfirmTheForecastsAreCurrent` (:236, :351) calls `FeatureRepository.ConfirmForecastsAsOf`: two bulk `ExecuteUpdate` statements on the forecast tables (`CreationTime` only).
6. After the commit, `PassTheForecastOn` (:237, :278) stages the write-back and publishes **`PortfolioForecastsUpdated(portfolioId)`** (:295; `Modules/Forecasting/Contracts/PortfolioForecastsUpdated.cs`). Handlers (registered in `Program.cs:1447-1449`):
   - `Modules/Promises/Application/Policies/DeliveryMetricSnapshotRecordingHandler.cs`
   - `Modules/Promises/Application/Policies/DeliveryForecastPublishingHandler.cs`
7. `RecordWhatTheForecastWasComputedFrom` (:238) writes the fingerprint (`ForecastInputFingerprintStore`: the `ForecastFingerprints` table and the `Portfolio.ForecastInputFingerprint` column).
8. In `finally` (:258) it publishes **`ForecastRoundFinished`** (`Modules/Forecasting/Contracts/ForecastRoundFinished.cs`), handled by `Modules/WorkItems/Application/Policies/ForecastRoundFinishedRefreshLogHandler.cs` (writes a refresh-log row).

The brief says "keep the after-commit domain events (`PortfolioForecastsUpdated`) unchanged". Today there are two events, and `PortfolioForecastsUpdated` fires after step 4 or 5, never inside the transaction. The round is **not** one aggregate write: it is a Feature graph save, a fingerprint write and a Portfolio column write.

Other writers of forecast tables: none found. Writers of `Feature` rows that run while a forecast graph can be loaded: `WorkItemService` (refresh, `featureRepository.Save()` at :740, :978, :991, :1406) and `FeatureRankingService` (`ExecuteUpdateAsync` on `ManualRank`, `Modules/OrganisationSetup/Application/FeatureRankingService.cs:111`, which loads no forecasts).

## 5. What the KPI baseline on the restored dev DB needs (steps only, not run)

Brief: "rows loaded and query time for a Feature load and a Portfolio load", plus the refresh-and-forecast overlap. Measured at this Story's DESIGN.

1. Real history lives in `Lighthouse.Backend/Lighthouse.Backend/DB_Backup/` (`LighthouseAppContext.db`, `-shm`, `-wal`). It exists in the main checkout `/storage/repos/Lighthouse/` and is **absent from this worktree**. Run from the main checkout or copy it in. The files are untracked.
2. `Lighthouse.Backend/Restore-DbBackup.ps1` copies `DB_Backup/*.db*` over the project directory after a `y` prompt. It is interactive and it overwrites the live dev files. `Create-DbBackup.ps1` is its pair.
3. The dev connection string is relative (`Data Source=LighthouseAppContext.db`), so the file in use depends on the working directory of the process. Ask the API, not the file.
4. Start with `pwsh ./Start-DevServer.ps1` (port 5169, auth off, key ring outside the repo). It builds the two migration projects when `Lighthouse.Backend/Migrations/*.dll` is missing. That folder does not exist in this worktree, so expect a build first. `.claude/commands/run-dev.md` lists the key-ring failure signatures. If stored credentials are unreadable, start with `Encryption__StartEvenIfNothingStoredCanBeRead=true`.
5. EF query logging is off: `appsettings.json` and `appsettings.Development.json` set `Microsoft.EntityFrameworkCore` to `Warning`. For the run, set `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Information`. Split queries are on globally (`DatabaseConfigurator`), so one Feature load is several SELECTs; count each.
6. Rows loaded: count the rows each SELECT returns for `ForecastBase` and `IndividualSimulationResult`, for the same Feature ids and Portfolio ids. A read-only `sqlite3` count over the restored file gives the totals: rows in `ForecastBase`, in `IndividualSimulationResult`, and per Feature.
7. Query time: time the calls that matter, driven through the API: Feature list (`ListRead`), Feature by reference id (the refresh path), Portfolio `GetById`, Delivery list (`GetByPortfolioAsync`). Take several warm runs and one cold run. Record the file size, the number of Features and the forecast row counts next to the times.
8. Overlap goal: run a refresh and a forecast round on the same Portfolio together, and record how many saves retry or fail on the concurrency token and how long each write waits. SQLite serialises writes, so the claim is short, conflict-free writes, not parallel ones.
9. Postgres only if needed: `Integration/Containers/` needs Docker and one shared Postgres. Do not run it under load.
10. Record the before-numbers in this folder. The after-numbers go beside them at the end of the pilot.

## 6. Quick numbers

| Quantity | Brief (2026-10-22) | Today (2026-12-05) |
|---|---|---|
| Sites that include forecasts | 1 named, plus Portfolio and Delivery | 6 (4 Feature, 1 Portfolio, 1 Delivery) |
| Sites that include `StartForecasts` | 1 | 3 (all FeatureRepository; none in Portfolio or Delivery) |
| Feature members tied to forecasts | 2 named | about 11 (plus `CanBeForecast`) |
| Production files that read or write the forecast members | "candidates" | about 19 |
| Forecast writers | `ForecastUpdater` | `ForecastService` (graph save), `FeatureRepository.ConfirmForecastsAsOf` (bulk), `ForecastInputFingerprintStore` (fingerprint) |
| Tests touching forecast members | not counted | 154 files, 649 lines (51 files on `.Forecasts` / `.StartForecasts`) |
| Domain events after the write | `PortfolioForecastsUpdated` | `PortfolioForecastsUpdated` and `ForecastRoundFinished` |
