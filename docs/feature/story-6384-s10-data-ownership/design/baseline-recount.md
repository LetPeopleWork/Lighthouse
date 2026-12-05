# S10 (#6384) baseline re-count: data ownership per context (logical only)

Read-only recount, 2026-12-05, worktree `tingly-questing-walrus` (HEAD b354940a4). The brief
(`docs/feature/epic-6264-modular-monolith/slices/slice-28-s10-data-ownership.md`) says "33 `DbSet`s today".
All paths are under `Lighthouse.Backend/` unless noted. Nothing was built or run. Owners come from the "Owns"
column of ADR-270 (`docs/product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md`,
Decision 1), because S08's catalogue was not read here. Writers come from `grep` for `Add`, `Update`,
`Remove`, `ExecuteUpdate`, `ExecuteDelete` and `Set<T>()` over production code.

## 1. DbSet count

| | Brief | Today |
|---|---|---|
| `DbSet<>` properties on `LighthouseAppContext` (`Lighthouse.Backend/Data/LighthouseAppContext.cs:38-126`) | 33 | **45** |

12 more than the brief. Likely the newer tables: `LeafCapacities`, `ForecastFingerprints`, `OrganisationStructures`,
`Levels`, `ConnectionMappings`, `ConnectionLevelMappings`, `UnitTypeLossNotices`, `UpgradeNoteDismissals`, and some of
`Reports`, `ReportNotes`, `ConnectionHealthVerdicts`, `SizingLogEntries`. The exact diff against 33 cannot be rebuilt
without the brief's original list; treat this list as a guess.

Tables with **no `DbSet`** that also need an owner (the brief's "every table" is wider than every `DbSet`):

| Entity | Declared in | Mapped at (`LighthouseAppContext.cs`) | Candidate owner |
|---|---|---|---|
| `FeatureWork` | `Models/FeatureWork.cs` | 254-268 | Work Items |
| `ForecastBase` table: `WhenForecast`, `StartForecast` | `Models/Forecast/` | 270-310, 519-523 | Forecasting |
| `IndividualSimulationResult` | `Models/Forecast/IndividualSimulationResult.cs` | 306-310 | Forecasting |
| `FeatureDependencyReference` | `Models/FeatureDependencyReference.cs` | 316-337 | Work Items |
| `DefaultSizeGuess` | `Modules/WorkItems/Domain/DefaultSizeGuess.cs` (written through `context.Set<>()`) | `Modules/WorkItems/Adapters/Persistence/DefaultSizeGuessConfiguration.cs` | Work Items |
| `WorkTrackingSystemConnectionOption` | `Models/WorkTrackingSystemConnectionOption.cs` | 525-540 | Tracker integration |
| `AdditionalFieldDefinition` | `Models/AdditionalFieldDefinition.cs` | 525-540 | Tracker integration |
| `WriteBackMappingDefinition` | `Models/WriteBack/WriteBackMappingDefinition.cs` | 537-570 | Tracker integration |
| Join `Feature` to `Portfolio` | none | 312-314 | Work Items and Org set-up share it (see section 3) |
| Join `Delivery` to `Feature` | none | 603-605 | Promises |

That is at least 8 entity tables plus 2 joins beside the 45.

## 2. Table, entity, owner, writers

Owner: ADR-270 "Owns" cell. Entity files live in `Models/` (the kernel) unless the Location column says otherwise: the context packaging
stories moved only a few entities into modules. "Writers" are files that add, update or remove rows, through a repository, a port, a store or
the context directly. **Bold** in the last column means more than one context writes the table.

| # | DbSet | Entity (location) | Owner | Writers | More than one context? |
|---|---|---|---|---|---|
| 1 | `Teams` | `Team` (`Models/Team.cs`) | Org set-up | `Modules/OrganisationSetup/Application/Units/UnitLifecycleService.cs:40, 181`, `UnitSettingsService.cs:20` via `UnitStore`; `Platform/DemoData/DemoDataService.cs:354, 396`; **`Modules/WorkItems/Application/WorkItemService.cs:120-122` sets `team.FetchFingerprint` and saves through `IUnitStore.SaveChanges`**; `Services/Implementation/Repositories/TeamRepository.cs:39-52` (`Remove` also deletes `FeatureWork`) | **Yes: Org set-up, Work Items** (and Platform demo) |
| 2 | `LeafCapacities` | `LeafCapacity` (`Modules/Forecasting/Domain/`) | Forecasting | `Modules/Forecasting/Adapters/Persistence/LeafCapacityStore.cs:62, 69`; `Adapters/Startup/LeafCapacitySeeder.cs:27` | No |
| 3 | `ForecastFingerprints` | `ForecastFingerprint` (`Modules/Forecasting/Domain/`) | Forecasting | `ForecastInputFingerprintStore.cs:43-88`; `ForecastFingerprintSeeder.cs:27` | No |
| 4 | `Features` | `Feature` (`Models/Feature.cs`) | Work Items | `Modules/WorkItems/Application/WorkItemService.cs:1364` (add), `:740, :978, :991, :1406` (save); `Modules/OrganisationSetup/Application/FeatureRankingService.cs:111` (`ExecuteUpdate` of `ManualRank`); `Services/Implementation/OrphanedFeatureCleanupService.cs:31` (`ExecuteDelete`, run by a Work Items handler); the forecast round mutates the loaded Feature graph (`ForecastService.cs:401, 414`) | **Yes: Work Items, Org set-up** (rank); Forecasting writes children through the same graph |
| 5 | `Portfolios` | `Portfolio` (`Models/Portfolio.cs`) | Org set-up | `UnitLifecycleService.cs:59, 181`, `UnitSettingsService.cs:23`; `DemoDataService.cs:174, 407`; `PortfolioRepository.cs:82` (`Remove`); **`Modules/Forecasting/Adapters/Persistence/ForecastInputFingerprintStore.cs:48-53, 88` writes the column `Portfolio.ForecastInputFingerprint`** | **Yes: Org set-up, Forecasting** |
| 6 | `WorkTrackingSystemConnections` | `WorkTrackingSystemConnection` (`Models/`) | Tracker integration | `Modules/TrackerIntegration/Adapters/Persistence/ConnectionStore.cs` (the only adapter); callers through `IConnectionStore`: `Modules/OrganisationSetup/Application/Connections/ConnectionSaveService.cs`, `API/WorkTrackingSystemConnectionController.cs`, `API/WorkTrackingSystemConnectionsController.cs`, `DemoDataService.cs` | No (one adapter; callers use the port) |
| 7 | `AppSettings` | `AppSetting` | Org set-up | `Modules/OrganisationSetup/Adapters/Persistence/AppSettingStore.cs:20, 25`; `Services/Implementation/Seeding/AppSettingSeeder.cs:38, 66` | No (seeder is start-up) |
| 8 | `OptionalFeatures` | `OptionalFeature` (`Models/OptionalFeatures/`) | Org set-up | `OptionalFeatureStore.cs:11`; `Services/Implementation/Seeding/OptionalFeatureSeeder.cs:46, 105` | No |
| 9 | `WorkItems` | `WorkItem` | Work Items | `WorkItemService.cs:332, 630, 636` via `IWorkItemRepository`; `WorkItemRepository.cs:54` | No |
| 10 | `WorkItemStateTransitions` | `WorkItemStateTransition` | Work Items | Rows are built by the connectors (`Modules/TrackerIntegration/.../AzureDevOpsWorkTrackingConnector.cs:1406`, `ServiceNow/ServiceNowStateSpanMapper.cs:127`) and stored by `WorkItemService` (reads at :647). No direct `Add` on the repository port found. Unresolved. | Unclear: Tracker builds, Work Items stores |
| 11 | `FeatureStateTransitions` | `FeatureStateTransition` | Work Items | Same pattern as row 10 (`WorkItemService.cs:1323`). | Unclear |
| 12 | `TerminologyEntries` | `TerminologyEntry` | Org set-up | `TerminologyStore.cs`; `OrganisationStructureMigrator.cs`; `Seeding/TerminologySeeder.cs:174, 197` | No |
| 13 | `LicenseInformation` | `LicenseInformation` | Licensing | `Modules/Licensing/Adapters/Persistence/LicenseStore.cs:16, 25` | No |
| 14 | `Deliveries` | `Delivery` (`Models/Delivery.cs`) | Promises | `API/DeliveriesController.cs:168, 323`; `Modules/Promises/Application/DeliveryRuleService.cs:84` (`ReplaceFeatures`); `DemoDataService.cs:190, 209`; `DeliveryRepository.cs` | No (API and demo reach it through the repository) |
| 15 | `DeliveryMetricSnapshots` | `DeliveryMetricSnapshot` | Promises | `Modules/Promises/Application/Policies/DeliveryMetricSnapshotRecordingHandler.cs`; `DemoDataService.cs`; `DeliveryMetricSnapshotRepository.cs` | No |
| 16 | `DeliveryClosureRecords` | `DeliveryClosureRecord` | Promises | `DeliveryRepository.cs:119-131`; `API/DeliveriesController.cs:404` | No |
| 17 | `DeliveryNotes` | `DeliveryNote` | Promises | `API/DeliveryNotesController.cs:77, 143` (**the controller writes through the `DbContext` directly**) | No, but no port |
| 18 | `BlackoutPeriods` | `BlackoutPeriod` | Org set-up | `BlackoutPeriodStore.cs:26, 35` | No |
| 19 | `RecurringBlackoutRules` | `RecurringBlackoutRule` | Org set-up | `RecurringBlackoutRuleStore.cs:26, 35` | No |
| 20 | `RefreshLogs` | `RefreshLog` | Work Items | `Modules/WorkItems/Adapters/Persistence/RefreshLogStore.cs:10, 12`; `Services/Implementation/Seeding/RefreshLogSeeder.cs`; the Forecasting event `ForecastRoundFinished` is handled in Work Items (`ForecastRoundFinishedRefreshLogHandler.cs`) | No (event reaction, Work Items writes) |
| 21 | `ApiKeys` | `ApiKey` (`Models/Auth/`) | Access | `Modules/Access/Application/ApiKeyService.cs:90, 187`; `RbacAdministrationService.cs:915-924` | No |
| 22 | `UserProfiles` | `UserProfile` (`Models/Auth/`) | Access | `CurrentUserProfileService.cs:48, 59`; `OidcGroupSnapshotWriter.cs:41, 48`; `RbacAdministrationService.cs:590` | No |
| 23 | `UserPermissions` | `UserPermission` (`Models/Authorization/`) | Access | `RbacAdministrationService.cs:525, 564, 587, 750, 755, 796, 801, 829, 848, 1556` | No |
| 24 | `RbacGroupMappings` | `RbacGroupMapping` | Access | `RbacAdministrationService.cs:1105, 1135` | No |
| 25 | `EveryoneSignedInSettings` | `EveryoneSignedInSetting` | Access | `RbacAdministrationService.cs:1052`; `Seeding/EveryoneSignedInSeeder.cs:21` | No |
| 26 | `ApiKeyPermissions` | `ApiKeyPermission` | Access | `Modules/Access/Adapters/Persistence/ApiKeyPermissionStore.cs:11`; `RbacAdministrationService.cs` | No |
| 27 | `EmbedSessionTokens` | `EmbedSessionToken` (`Models/Auth/`) | Access | `Services/Implementation/Repositories/EmbedSessionTokenRepository.cs:12-73` | No |
| 28 | `OAuthCredentials` | `OAuthCredential` (`Models/OAuth/`) | Tracker integration | `Modules/TrackerIntegration/Adapters/Persistence/OAuthCredentialStore.cs:16, 21`; **`Platform/Encryption/SecretCustodyService.cs:205-211` (`ExecuteUpdate` of `AccessToken`, `RefreshToken` during key rotation)** | **Yes: Tracker integration, Platform lane** (named, guarded by `SecretRotationWriteSurfaceTest`) |
| 29 | `WorkItemBlockedTransitions` | `WorkItemBlockedTransition` | Work Items (blocked periods) | `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCaptureHandler.cs:33`, `...CloseHandler.cs:26`; **`Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs:215`** | **Yes: Work Items, Flow metrics** (demo backfill) |
| 30 | `FeatureBlockedTransitions` | `FeatureBlockedTransition` | Work Items | `FeatureBlockedTransitionCaptureHandler.cs:35`, `...CloseHandler.cs:27`; **`DemoBlockedHistoryBackfillHandler.cs:233`** | **Yes: Work Items, Flow metrics** |
| 31 | `BlockedCountSnapshots` | `BlockedCountSnapshot` | Flow metrics | `Modules/FlowMetrics/Application/Policies/BlockedCountSnapshotRecordingHandler.cs:99`; `DemoBlockedHistoryBackfillHandler.cs:252` | No |
| 32 | `PercentilesOverTimeSnapshots` | `PercentilesOverTimeSnapshot` | Flow metrics | `Modules/FlowMetrics/Application/PercentileSnapshotWriter.cs:89`; `DemoPercentilesBackfillHandler.cs:233` | No |
| 33 | `ProcessBehaviorSnapshots` | `ProcessBehaviorSnapshot` | Flow metrics | `ProcessBehaviorSnapshotWriter.cs:137`; `DemoPercentilesBackfillHandler.cs:160` | No |
| 34 | `WithinSleSnapshots` | `WithinSleSnapshot` | Flow metrics | `WithinSleRecordingHandler` is the likely writer; the grep found no `Add(` call on the port. Unresolved. | Unclear |
| 35 | `UsageDataConsents` | `UsageDataConsent` (`Models/UsageData/`) | Platform lane (not a context) | `Services/Implementation/Repositories/UsageDataConsentRepository.cs:12-99`, used by `Platform/UsageData/*` | No (no context owner; the Platform lane) |
| 36 | `ConnectionHealthVerdicts` | `ConnectionHealthVerdict` (`Models/ConnectionHealth/`) | Tracker integration | `Services/Implementation/Repositories/ConnectionHealthVerdictRepository.cs:30`, reached only through `ConnectionHealthService` (rule exists) | No |
| 37 | `SizingLogEntries` | `SizingLogEntry` (`Models/Refinement/`) | Refinement | `Modules/Refinement/Application/SizingLogCommands.cs` via `SizingLogRepository.cs:12`; **`Platform/DemoData/DemoDataService.cs:130` appends entries** | Platform demo only |
| 38 | `Reports` | `Report` (`Models/Reports/`) | Reports | `Modules/Reports/Application/ReportCommands.cs:52, 95` via `ReportRepository.cs:84, 95` | No |
| 39 | `ReportNotes` | `ReportNote` (`Models/Reports/`) | Reports | `ReportNoteCommands.cs:29, 60` via `ReportRepository.cs:19, 27` | No |
| 40 | `OrganisationStructures` | `OrganisationStructureRecord` (`Modules/OrganisationSetup/Adapters/Persistence/`) | Org set-up | `OrganisationStructureStore.cs:37, 62`; `OrganisationStructureMigrator.cs` | No |
| 41 | `Levels` | `LevelRecord` (same folder) | Org set-up | `OrganisationStructureStore.cs`; `ConnectionMappingStore.cs` | No |
| 42 | `ConnectionMappings` | `ConnectionMappingRecord` (same folder) | Org set-up | `ConnectionMappingStore.cs:139, 167` | No (FK points at a Tracker table; see section 3) |
| 43 | `ConnectionLevelMappings` | `ConnectionLevelMappingRecord` (same folder) | Org set-up | `ConnectionMappingStore.cs` | No |
| 44 | `UnitTypeLossNotices` | `UnitTypeLossNotice` (`Modules/OrganisationSetup/Domain/`) | Org set-up | `OrganisationStructureMigrator.cs:157` | No |
| 45 | `UpgradeNoteDismissals` | `UpgradeNoteDismissalRecord` (`Modules/OrganisationSetup/Adapters/Persistence/`) | Org set-up | `UpgradeNoteDismissalStore.cs:26` | No |

**Tables with a writer from a second context: 6 clear cases** (Teams, Features, Portfolios, OAuthCredentials, WorkItemBlockedTransitions, FeatureBlockedTransitions). The Platform demo loader also writes Deliveries, DeliveryMetricSnapshots and SizingLogEntries, but the Platform lane is not a context. **Unclear: 3** (WorkItemStateTransitions, FeatureStateTransitions, WithinSleSnapshots). So 6 of 45 DbSets have a real cross-context writer. That does not disprove the hypothesis ("many tables written by two contexts"), but Teams, Portfolios and Features are the three tables the rest of the product hangs off.

Reasons seen in code for the cross-writes:

- Team `FetchFingerprint` (WorkItems writes a Team column) and Portfolio `ForecastInputFingerprint` (Forecasting writes a Portfolio column) are per-context state stored on an Org-set-up entity. The Forecasting side already moved its capacity inputs to `LeafCapacity` (ADR-270, Epic 6474 slice 07). The same split is open for these two columns.
- `Feature.ManualRank` is written by Org set-up's ranking service on a Work Items table.
- Key rotation (`SecretCustodyService`) and the demo loaders are Platform lane code that writes inside several contexts by design.

## 3. Navigation properties that cross context boundaries

Mapping: `Data/LighthouseAppContext.cs`. A "navigation" here is a CLR property of entity type or a collection of it; foreign-key-only relationships (id column, no property) are listed after.

| Navigation | From (owner) to (owner) | Declared at | Mapped at |
|---|---|---|---|
| `Feature.Forecasts`, `Feature.StartForecasts` | Work Items to Forecasting | `Models/Feature.cs:60, 66` | 270-284 |
| `WhenForecast.Feature`, `StartForecast.Feature` | Forecasting to Work Items | `Models/Forecast/WhenForecast.cs:27`, `StartForecast.cs:53` | 270-284 |
| `WhenForecast.Team`, `StartForecast.Team` | Forecasting to Org set-up | `WhenForecast.cs:31`, `StartForecast.cs:57` | 300-304 (Cascade), 519-523 (SetNull) |
| `Feature.FeatureWork` / `FeatureWork.Team` | Work Items to Org set-up | `Models/Feature.cs:68`, `Models/FeatureWork.cs:21` | 254-268 |
| `Feature.Portfolios` / `Portfolio.Features` | Work Items to Org set-up (both ways) | `Models/Feature.cs:70`, `Models/Portfolio.cs:13` | 312-314 |
| `Feature.Teams` (computed from `FeatureWork.Team`) | Work Items to Org set-up | `Models/Feature.cs:130` | none (not mapped) |
| `Portfolio.Teams` (computed) | Org set-up to Org set-up via Work Items | `Models/Portfolio.cs:11` | none |
| `Portfolio.OwningTeam` | Org set-up (same context) | `Models/Portfolio.cs:27` | 513-517 |
| `Team.WorkItems` / `WorkItem.Team` | Org set-up to Work Items; Work Items to Org set-up | `Models/Team.cs:31`, `Models/WorkItem.cs:16` | 432-434 |
| `Team.WorkTrackingSystemConnection`, `Portfolio.WorkTrackingSystemConnection` (via `WorkTrackingSystemOptionsOwner`) | Org set-up to Tracker integration | `Models/WorkTrackingSystemOptionsOwner.cs:99`, `Models/IWorkTrackingSystemOptionsOwner.cs:7` | 355-366, 825-840 |
| `Delivery.Portfolio` | Promises to Org set-up | `Models/Delivery.cs:56` | 597-601 |
| `Delivery.Features` | Promises to Work Items | `Models/Delivery.cs:61` | 603-605 |
| `LeafCapacity.Team` | Forecasting to Org set-up | `Modules/Forecasting/Domain/LeafCapacity.cs:14` | 339-343 |
| `ForecastFingerprint.Portfolio` | Forecasting to Org set-up | `Modules/Forecasting/Domain/ForecastFingerprint.cs:14` | 348-352 |
| `DefaultSizeGuess.Portfolio` | Work Items to Org set-up | `Modules/WorkItems/Domain/DefaultSizeGuess.cs:14` | `DefaultSizeGuessConfiguration.cs` |
| `ConnectionMappingRecord` to `WorkTrackingSystemConnection` (FK, `HasOne`) | Org set-up to Tracker integration | `ConnectionMappingRecord.cs`, mapped at 770-778 | 770-778 |
| `SimulationResult.Team`, `SimulationResult.Feature` | Forecasting to Org set-up and Work Items (in-memory, not mapped) | `Models/SimulationResult.cs:22, 24` | none |

Foreign keys with **no** navigation property (already ID-only in code, shadow or id column only):

`ApiKey.OwnerUserProfileId`, `UserPermission.UserProfileId`, `ApiKeyPermission.ApiKeyId`, `EmbedSessionToken.ApiKeyId` (lines 162-235, Access only). `WorkItemStateTransition.WorkItemId`, `WorkItemBlockedTransition.WorkItemId`, `FeatureStateTransition.FeatureId`, `FeatureBlockedTransition.FeatureId` and `.PortfolioId` (lines 436-505, Work Items to Work Items and Org set-up). `Report.TeamId`, `Report.PortfolioId` (891-909, Reports to Org set-up). `ReportNote.AuthorUserProfileId` (Reports to Access, 932-934). `SizingLogEntry.TeamId`, `.VoterProfileId` (943-957, Refinement to Org set-up and Access). `DeliveryNote.AuthorUserProfileId` (653-655, Promises to Access). `DeliveryMetricSnapshot.DeliveryId`, `DeliveryClosureRecord.DeliveryId`, `DeliveryNote.DeliveryId` (612-648). `OAuthCredential`, `ConnectionHealthVerdict` to connection (543-560, same context). These hold an id and no entity reference, which is the shape rule (c) wants. They are the model for the rest.

Counts: **14 cross-context navigation pairs** among mapped relationships (rows 1-4 and 6-15 above), 2 more unmapped computed ones (`Feature.Teams`, `Portfolio.Teams`), and 1 in-memory (`SimulationResult`). Six more FK-only edges already run across contexts without a navigation.

Cascades and `SetNull` behaviours on these edges (all stay): FeatureWork to Team Cascade (254-258), StartForecast to Team Cascade (300-304), WhenForecast to Team SetNull (519-523), LeafCapacity to Team Cascade (343), ForecastFingerprint to Portfolio Cascade (352), Delivery to Portfolio Cascade (597-601), Report to Team and Portfolio Cascade (891-909).

## 4. Existing ArchUnit and architecture rules that already touch ownership

Project: `Lighthouse.Backend/Lighthouse.Backend.Tests/Architecture/` (223 files). The suite has no rule titled "table ownership". The rules below are the ones S10 can tighten instead of duplicating. No rule today forbids a type of one context from using another context's DbSet or entity navigation. The cross-context rule runs on namespaces (`Modules.<Context>`), and the entities mostly sit in `Models`, which is the kernel and so is allowed.

| File | Rule or test name | What it holds today |
|---|---|---|
| `ContextContractsArchUnitTest.cs` | `EveryEdgeFromOneContextIntoAnotherOutsideItsContracts_IsListed_AndEveryListedEdgeIsStillMade`; `TheSurfaceCheck_NamesEdgesIntoAnotherContextsDomain...`; `NoContractsTypeReachesBeyondTheKernel...` | Contexts reach each other only through `Contracts` or along a listed edge. Reads the compiled code. Kernel (`Models`) is exempt, which is why entities escape it. |
| `EachCrossContextEdgeHasOneOwningRuleArchUnitTest.cs` | `NoPerModuleBoundaryListNamesAnEdgeFromOneContextIntoAnother` | One list owns cross-context edges. S10 should add its table rule there, not as a new list. |
| `ModuleBoundariesArchUnitTest.cs`, `ModuleRules.cs`, `KernelRules.cs`, `KernelCatalogueArchUnitTest.cs` | `SharedKernel_DoesNotDependUpwardOnApi`, `SharedKernel_DoesNotDependOnServices`, `NamedModules_AreNonEmpty` | The `Models` kernel catalogue. A new rule on entity navigation would read this catalogue. |
| `ContextOwnedModelsTypesLiveInTheirModuleArchUnitTest.cs` | `TheContextType_IsFoundOnlyInTheDomainOfItsOwner` | Entity moves into the owning module's Domain, by name list. This is the lever that makes "owner" visible in the namespace. Today only `LeafCapacity` and `ForecastFingerprint` (Forecasting) and `DefaultSizeGuess` and `UnitTypeLossNotice` moved. |
| `RolePorts/NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest.cs` | `No_type_outside_the_composition_root_the_repository_classes_and_the_persistence_adapters_holds_the_generic_repository` | Only the composition root, the repository classes and persistence adapters hold `IRepository<T>`. Every other caller uses a role port. This is the choke point for "only the owner writes". |
| `RolePorts/FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest.cs`, `WorkItemPorts...`, `DeliveryApiKeyAndSnapshotPorts...`, `FlowMetricsSnapshotPorts...` | one per port group | The role ports do not inherit the generic repository. |
| `RepositoryLeakRatchetArchUnitTest.cs` | `TheApi_DependsOnARepositoryOnlyInTheTypesOnTheList` (plus 12 fixture tests) | The API names a repository only from a listed set (a ratchet that only shrinks). Controllers that still write (for example `DeliveryNotesController`) show up here. |
| `ConnectionPorts/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest.cs` | `No_production_type_outside_start_up_and_the_connection_adapters_reaches_connections_through_a_repository` | **The closest thing to owner-only writes today, for one table**: only Tracker integration's adapters and start-up hold the connection repository. Siblings: `ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest.cs`, `SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.cs`. |
| `SmallTablePorts/*.cs` (8 test files: Access, AppSetting, Blackout, License, OAuthCredentialAndFeature, OptionalFeature, RefreshLog, Terminology) | `No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_<table>_repository` | One rule per small table: only the composition root and the owner's persistence adapter ask for the repository. 10 tables are covered this way: user profile, API key permission, app setting, blackout, licence, OAuth credential, feature (generic), optional feature, refresh log, terminology. |
| `AccessTablesSingleReaderArchUnitTest.cs` | `Only_the_access_service_reads_the_permission_and_group_rule_tables` | `UserPermissions` and `RbacGroupMappings` read by one service only. Checks the `DbContext` use in IL. |
| `ConnectionHealthSingleWriterArchUnitTest.cs` | `NoProductionTypeButTheHealthServiceKnowsHowAVerdictIsRecorded` | Only `ConnectionHealthService`, its repository and the context may depend on `ConnectionHealthVerdict`. A single-writer rule for one table. |
| `SecretCustodySeamArchUnitTest.cs`, `SecretRotationWriteSurfaceTest.cs`, `SecretReadPathSourceStructureTest.cs` | e.g. `TheCryptoService_TouchesNoDatabaseAndNoNetwork` | Names the Platform key-rotation write surface on `OAuthCredentials` and connection options. This is the second writer found at row 28 and it is already pinned. |
| `ReportsModuleArchUnitTest.cs` | `Only_the_composition_root_names_the_report_repository`, `Only_the_single_report_commands_add_or_remove_a_report`, `A_read_port_offers_no_way_to_write` | Reports table: one write surface. |
| `RefinementModuleArchUnitTest.cs` | `Nothing_that_touches_the_sizing_log_table_updates_or_deletes_in_it`, `The_sizing_log_port_offers_no_way_to_edit_an_entry`, `The_sizing_log_migration_makes_the_database_clean_up_after_a_deleted_Team_or_profile` | Sizing log: append-only, and the FK cascade is pinned in both migration assemblies. |
| `ForecastingModuleBoundariesArchUnitTest.cs`, `WorkItemsModuleBoundariesArchUnitTest.cs`, `OrganisationSetupModuleBoundariesArchUnitTest.cs`, `LicensingModuleBoundariesArchUnitTest.cs`, `WriteBackRound*ArchUnitTest.cs` | per-module boundary lists | What each module may depend on. `WorkItemsModuleBoundariesArchUnitTest.cs:379, 749` plant a made-up type reading `LighthouseAppContext`, so a rule that bars the data layer from Work Items' Application exists. |
| `CalendarOrderingAndOptionalFeaturesLiveInOrganisationSetupArchUnitTest.cs`, `FeatureOrderingSingleSourceArchUnitTest.cs` | single-source rules | The ranking and ordering rule is Org set-up's. Relevant to row 4 (`ManualRank`). |
| `CategoryListOwnershipGuardTest.cs` | `OnlyTheSettingsSyncAndTheSeederPutAListOnAnOwner` | The one rule that uses the word "ownership": who may set a list on a Team or Portfolio. |
| `RepositoryConditions/*.cs` (6 files) | `...AskTheirRepositoriesByName...` | No caller passes a condition to a repository; relevant to rule (c) wording. |
| `DbContextComesFromAScopeGuardTest.cs` | `NoTestCodeTakesADatabaseContextFromAHostsRootProviderWithoutAScope` | Tests only; not about ownership. |
| `ExpandOnlyMigrationGuard.cs` / `ExpandOnlyMigrationGuardTest.cs` | expand-only migration guard | Any mapping change from rule (c) must pass this. |

What is missing, for S10 (b) and (c):

1. No rule says "table T is written only by context C". The nearest are the per-table single-writer or single-port rules above. By count they cover about 15 of the 45 `DbSet`s, and the 8 extra entity tables not at all. A general rule needs an owner table (the ADR-270 map made code) and a scan for `Add`, `Update`, `Remove`, `ExecuteUpdate`, `ExecuteDelete` per entity type, the same IL scan that `AccessTablesSingleReader` uses.
2. No rule says "a type of context A does not follow a navigation into context B's entity". `ContextContractsArchUnitTest` stops at namespaces, and the kernel catalogue exempts `Models`.
3. The entities mostly still live in `Models`. Until they move (`ContextOwnedModelsTypesLiveInTheirModule` shows the pattern), the owner of an entity has to come from a table in the test, not from its namespace.

## 5. Migration assemblies and `HintPath` setup, current state

| Item | Today |
|---|---|
| Projects | `Lighthouse.Backend/Lighthouse.Migrations.Sqlite` and `Lighthouse.Backend/Lighthouse.Migrations.Postgres`, each `net11.0`, each with a `ProjectReference` to `..\Lighthouse.Backend\Lighthouse.Backend.csproj` (`Lighthouse.Migrations.Sqlite.csproj:15-17`). |
| Reverse reference | `Lighthouse.Backend/Lighthouse.Backend/Lighthouse.Backend.csproj:88-95` references the two **built DLLs** by `HintPath` `..\Migrations\Lighthouse.Migrations.Postgres.dll` and `..\Migrations\Lighthouse.Migrations.Sqlite.dll`, `Private=True`. `..\Migrations` resolves to `Lighthouse.Backend/Migrations/`. |
| How the DLLs get there | The migration projects have a `PostBuild` target that copies their DLL into `..\Migrations` (`Lighthouse.Migrations.Sqlite.csproj`, `Copy` task). The folder is git-ignored (`.gitignore:418-419`). |
| This worktree | `Lighthouse.Backend/Migrations/` **does not exist**, so the backend cannot load the migrations until the two migration projects are built first (build order: migrations, then backend). `Start-DevServer.ps1` builds them when missing. |
| Migration counts | Sqlite: 165 migrations (165 `.Designer.cs` files) plus `LighthouseAppContextModelSnapshot.cs`; newest `20261201083435_AddUpgradeNoteDismissals`. Postgres: 137 migrations. |
| Creation path | `Lighthouse.Backend/Create-Migration.ps1` only (never `dotnet ef migrations add`). It builds, starts a Postgres container (port 5432 must be free) and generates for both providers. |
| Guards | `Architecture/ExpandOnlyMigrationGuard.cs` and `ExpandOnlyMigrationGuardTest.cs` (additive only). `HistoricalSchemaPatch` exists in the backend and needs any new column on the `Deliveries` table. |
| Effect on S10 | Any removal or hiding of a navigation property changes `LighthouseAppContext` model metadata. If the mapping (FK, column, cascade) stays the same, the model snapshot in both migration assemblies stays unchanged and no migration is needed. If a mapping line changes, the snapshot differs, `dotnet ef` reports pending changes, and the migration DLLs must be built **first** and then regenerated through `Create-Migration.ps1`. Spike question 1: can navigations be dropped from the CLR types while the `HasOne<T>().WithMany().HasForeignKey(...)` mapping keeps the same FK name, column and delete behaviour (shadow or id-only form). The FK-only relationships in section 3 already work that way in the snapshot. |

## 6. Brief claims that do not match today

- "33 `DbSet`s": today **45**, plus at least 8 entity tables with no `DbSet` and 2 join tables.
- "S13 removes the cross-context navigation such as Feature to Forecasts": it is still there; S13 has not started.
- "Ownership table in ARCHITECTURE.md section 8": ARCHITECTURE.md has `## 8. Persistence` at line 344. Section content was not read here.
- The brief names "two migration assemblies"; they are still two, 165 and 137 migrations.
- "Table ownership follows aggregate ownership from S08": S08's catalogue was not read for this recount. Owners above are ADR-270 owners, which can differ for shared kernel entities (Feature, Team, Portfolio).
