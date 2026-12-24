# Story 6870: move the writers outside a module into the context that owns the table

ADO Story #6870, tagged Continuous Improvement, no parent Epic. It follows up on Epic #6511, which left these writers open
(`docs/evolution/epic-6511-aggregates-and-data-ownership/evolution.md`, "Left open").

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | DISCUSS is skipped; the waves start at DESIGN. The Story gives before, after and the behaviour-free limit, and ADR-292 holds the rule. | 2026-12-23 |
| M2 | `ApiKeyOwnerReconciliationSeeder -> ApiKey` is out of scope for now, because Story 6757 (find API keys by ID) is being worked on in `main`. The other 29 lines go ahead. Look at this line again once 6757 is in. | 2026-12-23 |
| M3 | The session that delivers Story 6757 in `main` also moves `ApiKeyOwnerReconciliationSeeder` into Access. This Story does not touch it. Before DELIVER: check that the move is in `main` and its line is gone. The list then ends one lower than the DESIGN section says, and slices A2 and C1 start from the changed `Program.cs` and `AccessModule.cs`. | 2026-12-23 |
| M4 | The seven slices A1 to C1 are approved. | 2026-12-23 |
| M5 | Q1: yes. The ownership rule may take the context of a `Models` type from `KernelCatalogue`. | 2026-12-23 |
| M6 | Q3: yes. The connection's option merge moves onto the connection. | 2026-12-23 |
| M7 | Q2: yes. The new-Delivery line and the three unit-settings lines stay on purpose, each with a comment that says why. Look at them again when a second way to create a Delivery or to save unit settings appears. | 2026-12-23 |
| M8 | Each of the three nwdes features (A, B, C) is pushed once it is closed, EXAMINE included. The next feature then starts without a hold. | 2026-12-24 |

## Inherited [REF]

- ADR-292: every table has one owning context, and only that context writes it. The rule (b) list is what this Story shrinks.
- ADR-291: the aggregates and their rules. ADR-290: persistence is reached by role.
- ADR-270: the contexts, the context map, the glossary and the module layout.
- The rule: `Lighthouse.Backend.Tests/Architecture/DataOwnership/OnlyTheOwnerWritesItsTablesArchUnitTest.cs`; the lists:
  `WritesIntoAnotherContextsTable.cs`; the owners: `TableOwnership.cs`.

## Ready to start

| Question | Answer |
|---|---|
| Problem and outcome clear | Yes: the list `WritersNotYetInAModule` shrinks to nothing, or to entries kept on purpose with a reason. |
| Dependencies met | Yes: Epics #6511 and #6455 are finished. |
| Behaviour-free | Yes: routes, answers and stored data stay the same. |
| Slices | To be settled at DESIGN. |

## Baseline re-count (2026-12-23, commit b1728b954)

| List | Story / ADR-292 (2026-12-11) | Today |
|---|---|---|
| Writers not yet in a module | 38 | **30** |
| Writes into another context's table | 20 | **17** |
| Platform writes by design | 6 | **5** |

The Story covers the first list only. Units on levels (Epic #6455) is released, so there is nothing left to wait for.

## Checklist

- [ ] Behaviour-free: existing API, E2E and response tests green, unmodified apart from tests that move with their code
- [ ] Ratchet: each slice deletes its lines from `WritersNotYetInAModule`; no other list grows; no rule is loosened
- [ ] Moves and edits in separate commits
- [ ] Baseline re-counted (above)
- [ ] Mutation last, on frozen code; the touched area's score does not drop
- [ ] `ARCHITECTURE.md`, ADR-292's state table and ADR-270 updated with the code
- [ ] Host-starting test classes of the area listed, each moved down or with a reason to stay
- [ ] No release notes

## DESIGN (2026-12-23)

**Result.** 25 of the 30 lines go away, in seven slices of at most one day. Four lines stay on purpose, because a fix costs more code than
it saves. One line waits for Story 6757. The list ends at 5.

Everything here comes from reading and text search. No build, test or code-graph tool ran. Text search misses calls by reflection and by
name; each slice's build and architecture tests settle those.

Paths are under `Lighthouse.Backend/Lighthouse.Backend/`, and rule files under `Lighthouse.Backend/Lighthouse.Backend.Tests/Architecture/`.

### Decisions for the maintainer

| # | Question | Recommendation |
|---|---|---|
| Q1 | Four lines are an aggregate in `Models` that writes its own rows. May the rule take the context of a `Models` type from `KernelCatalogue`, which already names it? | **Yes.** The rule gets more exact, not weaker: an aggregate that writes a table of another context would then show on the cross-context list. The checklist says "no rule is loosened", so this needs your yes. If no, the four lines stay with a reason and the list ends at 9. |
| Q2 | Keep the new-Delivery line and the three unit-settings lines on purpose? | **Yes.** See "Kept on purpose". |
| Q3 | Move the connection's option merge onto the connection (line 10)? | **Yes, but it is the weakest case.** The rule cannot see writes in an entity's own methods, so the line also goes away for a formal reason. The real gain is that the rule for stored secrets gets its owner and direct tests. If no, the list ends one higher. |

### The 30 lines

"Move" means that only the place and the registration change.

| # | Writer -> table | Write site | Owner | Fix | Target | Slice |
|---|---|---|---|---|---|---|
| 1 | `API.DeliveriesController -> Delivery` | `API/DeliveriesController.cs:193` | Promises | Keep | – | – |
| 2 | `API.DeliveriesController -> DeliveryClosureRecord` | `API/DeliveriesController.cs:421-434` | Promises | Owner writes | A method on the existing `DeliveryMetricValues` that fills the record; no new type | A3 |
| 3 | `API.DeliveryNotesController -> DeliveryNote` | `API/DeliveryNotesController.cs:66`, `:125` | Promises | Owner writes | New `DeliveryNoteCommands`, port `IDeliveryNoteStore` and its adapter, after the pattern of `ReportNoteCommands`; Promises has nothing for notes today | B1 |
| 4 | `API.Helpers.NewAdditionalFieldTargets -> WriteBackMappingDefinition` | `API/Helpers/NewAdditionalFieldTargets.cs:39-40` | Tracker integration | Build the new object whole | `WriteBackMappingDefinitionDto.ToModel` takes the new field | A3 |
| 5 | `API.Helpers.PortfolioExtensions -> Portfolio` | `API/Helpers/PortfolioExtensions.cs`, `SyncWithPortfolioSettings` and its helpers | Organisation set-up | Keep | – | – |
| 6 | `API.Helpers.PortfolioExtensions -> Unit` | the same | Organisation set-up | Keep | – | – |
| 7 | `API.Helpers.TeamExtensions -> Unit` | `API/Helpers/TeamExtensions.cs`, `SyncTeamWithTeamSettings` and its helpers | Organisation set-up | Keep | – | – |
| 8 | `API.UpperUnitEndpoints -> Unit` | `API/UpperUnitEndpoints.cs:163` | Organisation set-up | Delete a repeated write | `:162` already writes the same value (`PortfolioExtensions.cs:69`) | A3 |
| 9 | `API.LeafUnitEndpoints -> Unit` | `API/LeafUnitEndpoints.cs:171` | Organisation set-up | Delete a repeated write | `:165` already writes the same value (`TeamExtensions.cs:98`) | A3 |
| 10 | `API.WorkTrackingSystemConnectionController -> WorkTrackingSystemConnection` | `API/WorkTrackingSystemConnectionController.cs:77-78`, options `:172-210` | Tracker integration | Owner writes | A method on the existing `WorkTrackingSystemConnection`, beside `ChangeAdditionalFields` | B2 |
| 11 | `Factories.DemoDataFactory -> WorkTrackingSystemConnection` | `Factories/DemoDataFactory.cs:112-113` | Tracker integration | Owner writes | A method on the existing `IWorkTrackingSystemFactory` that builds the demo connection | B2 |
| 12 | `Factories.DemoDataFactory -> WorkTrackingSystemConnectionOption` | `Factories/DemoDataFactory.cs:115-122` | Tracker integration | Owner writes | the same method | B2 |
| 13 | `Models.Forecast.ItemForecast -> StartForecast` | `Models/Forecast/ItemForecast.cs:133` | Forecasting | The rule reads the owner from the catalogue (Q1) | `KernelCatalogue` | A4 |
| 14 | `Models.Forecast.ItemForecast -> WhenForecast` | `Models/Forecast/ItemForecast.cs:121` | Forecasting | the same | the same | A4 |
| 15 | `Models.WorkTrackingSystemConnection -> AdditionalFieldDefinition` | `Models/WorkTrackingSystemConnection.cs`, `ChangeAdditionalFields`, `RegisterPredefinedFields`, `AdditionalFieldsAsServed` | Tracker integration | the same | the same | A4 |
| 16 | `Models.WorkTrackingSystemConnection -> WriteBackMappingDefinition` | `Models/WorkTrackingSystemConnection.cs`, `ReplaceWriteBackMappingsOf`, `Merge`, `Update` | Tracker integration | the same | the same | A4 |
| 17 | `Services.Implementation.InProgressFeatureResolution -> WorkItem` | `Services/Implementation/InProgressFeatureResolution.cs:49-59` | Work Items | Build the new object in its own type | A static factory on `Feature` for "not tracked". No stored row and no Work Item is written today: the rule counts setters of the shared base class for both tables | A3 |
| 18 | `Services.Implementation.OrphanedFeatureCleanupService -> Feature` | `Services/Implementation/OrphanedFeatureCleanupService.cs:31`, `:41` | Work Items | Move | `Modules/WorkItems/Adapters/Persistence` | A1 |
| 19 | `Services.Implementation.OrphanedFeatureCleanupService -> FeatureWork` | the same two deletes | Work Items | Move | the same | A1 |
| 20 | `Services.Implementation.Repositories.EmbedSessionTokenRepository -> EmbedSessionToken` | the class | Access | Move | `Modules/Access/Adapters/Persistence` | C1 |
| 21 | `Services.Implementation.Repositories.ReportRepository -> Report` | the class | Reports | Move | New folder `Modules/Reports/Adapters/Persistence` | A1 |
| 22 | `Services.Implementation.Repositories.ReportRepository -> ReportNote` | the class | Reports | Move | the same | A1 |
| 23 | `Services.Implementation.Repositories.SizingLogRepository -> SizingLogEntry` | the class | Refinement | Move | `Modules/Refinement/Adapters/Persistence` | A1 |
| 24 | `Services.Implementation.Repositories.UsageDataConsentRepository -> UsageDataConsent` | the class | Platform lane | Move, with its port | `Platform/UsageData` | A1 |
| 25 | `Services.Implementation.Seeding.ApiKeyOwnerReconciliationSeeder -> ApiKey` | – | Access | **Out of scope, waits for Story 6757** | – | – |
| 26 | `Services.Implementation.Seeding.AppSettingSeeder -> AppSetting` | the class | Organisation set-up | Move | `Modules/OrganisationSetup/Adapters/Startup` | A2 |
| 27 | `Services.Implementation.Seeding.CategoryListNormalisationSeeder+ListsSnapshot -> Unit` | the nested record | Organisation set-up | Move | the same | A2 |
| 28 | `Services.Implementation.Seeding.EveryoneSignedInSeeder -> EveryoneSignedInSetting` | the class, `:21` | Access | Move | New folder `Modules/Access/Adapters/Startup` | C1 |
| 29 | `Services.Implementation.Seeding.OptionalFeatureSeeder -> OptionalFeature` | the class | Organisation set-up | Move | `Modules/OrganisationSetup/Adapters/Startup` | A2 |
| 30 | `Services.Implementation.Seeding.TerminologySeeder -> TerminologyEntry` | the class | Organisation set-up | Move | the same | A2 |

### Kept on purpose

Each gets a comment above its line in `WritesIntoAnotherContextsTable.cs`, in plain words.

| Line | Why it does not pay |
|---|---|
| 1, a new Delivery | The controller adds and saves in two calls. A service in Promises would only pass them on, because the Delivery is built from request types that a module may not know. It would also add an entry to a Promises list that may only shrink (`EdgesOfTheApplicationBelowItOrIntoThePlatform`: the service would reach `IDeliveryRepository`). |
| 5, 6, 7, unit settings | The helpers copy about 25 fields from a request type to the unit, and the rules already live on the unit (`TakeStaleness`, `NormalisedStatesFor`). A module may not know request types, so a move needs a second settings type with the same fields and a second copy step. Story 6869 was dropped on 2026-12-21 for the same reason. |

### Slices

Each slice begins by deleting its lines. `OnlyTheOwnerWritesItsTablesArchUnitTest` then fails and names exactly those writers. That is the RED.
Slice A4 also needs a made-up writer (below). Moves and edits are separate commits.

| Slice | What it delivers | Lines | Left | Commits | Main risk |
|---|---|---|---|---|---|
| **A1** | Four contexts and the platform keep their own database code in their own folder | 18, 19, 21-24 | **24** | One move commit per class, with its test and its rule lists | A registration that changes its lifetime: the clean-up service is a singleton, the others are scoped |
| **A2** | Organisation set-up fills its own tables at the start | 26, 27, 29, 30 | **20** | First the order pin, then the moves | The order of the start-up seeders |
| **A3** | No setting is written twice, new objects are built whole, and Promises fills its closure record | 2, 4, 8, 9, 17 | **15** | Edits only, one per topic | A field left out of the closure record |
| **A4** | An aggregate counts as part of the context that owns it (needs Q1) | 13-16 | **11** | Edits in the rule only, no production code | A rule that sees less than before |
| **B1** | Promises writes delivery notes; no API type holds the database context | 3 | **10** | First the pins, then the edits | The order of checks, and a user profile created for nothing |
| **B2** | The connection merges its own settings; Tracker integration builds the demo connection | 10-12 | **7** | Edits | A stored secret that is lost or overwritten |
| **C1** | Access keeps its embed tokens and its start-up setting in its own folder | 20, 28 | **5** | Moves, start-up order kept | Merge conflicts with Story 6757 |

Three nwdes features, each complete alone: **A** (A1-A4), **B** (B1, B2), **C** (C1, after Story 6757 is in `main`).
If only part is done, A gives most of the result for the least risk. C1 is cheap but has the least value.

### What each slice must keep

| Slice | Keep exactly | Pinned by | Missing pin, written first |
|---|---|---|---|
| A1 | Queries, conditional updates, saves, lifetimes | The classes' own tests, which move with them; `OrphanedFeatureCleanupServiceTests` | None |
| A2 | The order in which seeders run | No test names the full order (text search over `ISeeder`); many tests run all seeders and would see only some mistakes | **The full seeder order**, read from the start-up registrations without a host, as `DomainEventHandlerOrderPinTest` does for handlers |
| A3, closure record | Contents are read, values are worked out, the record is fetched, then filled; one save after it | `DeliveriesControllerArchiveTest.ArchiveDelivery_PinsWhatTheProjectorReadsForToday` (13 fields); the 14th, `ArchivedOn`, in the same class and in `DeliveryClosureRecordTest` | None |
| A3, blocked rule | The value stored on a settings save | `BlockedRuleSetSyncTest`, `TeamControllerTest`, `PortfolioControllerTest` name the field | Break the remaining write once and see an endpoint-level test fail; if none does, write one |
| A3, new field target | An unmatched placeholder stays, so that the validator refuses it | `WriteBackMappingForNewAdditionalFieldIntegrationTest` | None |
| A3, not tracked | The eight values and the text of the placeholder | `InProgressFeatureResolutionTest` | None |
| B1 | See "Delivery notes" | `DeliveryNoteTextRefusalTest`, `DeliveryNoteAuthorshipTest`, `DeliveryNotesControllerTest` | **Editing or deleting a missing note, and writing on an archived Delivery, creates no user profile.** Only adding a blank note is pinned today |
| B2 | The version check first, then the refusals, then the merge; one commit at the end | `ConnectionSaveOptionsTest`, `WorkTrackingSystemConnectionControllerTest`, `DemoDataFactoryTest` | **A stored secret that the list leaves out stays.** Only a secret sent blank and a new secret are pinned by name today |
| C1 | Conditional updates and their row counts; seeder order | `EmbedSessionTokenRepositoryTest`, `EmbedSessionSingleUseConcurrencyTests`, `EveryoneSignedInSeederTest`; the order pin of A2 | None |

"Unmodified" has limits. Tests that move with a class change their namespace. B1 also changes the set-up lines that create the notes
controller, but no assertion. The other slices change no controller constructor.

### Details that decide behaviour

**Seeder order (A2, C1).** The start runs all seeders in registration order (`Data/DatabaseConfigurator.cs`, `SeedDatabase`). Terminology must run
before the levels are made from it. `Program` may not name a type inside a module, so each group gets a small registration method on its module,
called at the same place as today; `AddLeafCapacity` and `AddDefaultSizeGuess` do the same.

| `Program.cs` today | After |
|---|---|
| 1324 app settings | A method of Organisation set-up |
| 1325 install time (Platform) | Unchanged |
| 1326, 1327 optional features, terminology | A second method of Organisation set-up. Not inside `AddOrganisationStructure`: several tests call that method, and would then run two more seeders |
| 1328-1334, with the refresh-log and API-key seeders at 1329 and 1330 | Unchanged |
| 1335 category lists | A third method of Organisation set-up |
| 1336 everyone signed in | C1: a method of Access |

`ApiKeyOwnerReconciliationSeeder` and `RefreshLogSeeder` stay in `Services/Implementation/Seeding`, with their code and registration unchanged.

**Orphaned Features (A1).** Only the class moves. Its interface stays in `Services/Interfaces`, because `Program.cs:665` asks for it by name; a move
would add an entry to the list of module types `Program` may look up.

**Closure record (A3).** The controller keeps every step and its order. Only the block of assignments becomes one call on
`DeliveryMetricValues`, which gets the record and the day of archiving.

**Delivery notes (B1).** The controller keeps the rights check, the archived check and the author lookup. The service finds, writes, edits and removes.

| Call | Order today, to keep |
|---|---|
| Add | rights, archived, text refusal, author, write, save |
| Edit | rights, archived, note not found, author, not the author, text refusal, save |
| Delete | rights, archived, note not found, author, not the author, remove, save |

The author lookup can create a user profile. So "find" and "edit or remove" are two calls with the lookup between them; the one-call form of
`ReportNoteCommands` would change this. The controller passes the time, the author's ID and name, and the request's cancellation token. The
service therefore needs no clock and no Access type, and adds no entry to a Promises list. A store that the controller calls directly would only
hide the write, because the controller would still decide it.

**Connection settings (B2).** The merge rule stays as it is:

- Remove options that were not sent, except secrets.
- Keep the stored value when a secret arrives blank.
- Add new options and overwrite the others.

The controller first cleans a Jira address (`JiraSiteAddress.ForOption`), because `Models` may not reach a module. The move does not go
into `ConnectionSaveService`: that is Organisation set-up, so the line would only change lists. If Q1 is refused, adding and
overwriting an option must stay in one method, or the rule reports a new line.

**The rule for aggregates (A4).** Only a writer in `Models` is looked up in `KernelCatalogue`. A type with no owner there stays on the "not yet in a
module" list. Two made-up writers prove it: an owned type that writes its own table is allowed, and one that writes another context's table
is reported as cross-context. Today `ItemForecast` and `WorkTrackingSystemConnection` are the only `Models` writers on any list.

### Rules and lists to update

No new edge between contexts appears, so the context map stays as it is.

| Slice | Files in `Architecture/` |
|---|---|
| A1 | `PlatformLaneMembership`, `PlatformLaneUnitTestPlacementTest`, `PlatformLaneBoundariesArchUnitTest` (three usage-data edges go), `RefinementMembership`, `RefinementMembershipArchUnitTest`, `RefinementLivesInItsModuleArchUnitTest`, `RefinementModuleArchUnitTest`, `RefinementModuleBoundariesArchUnitTest`, `ReportsMembership` (gets a layer for adapters), `ReportsMembershipArchUnitTest`, `ReportsLivesInItsModuleArchUnitTest`, `ReportsModuleArchUnitTest`, `ReportsModuleBoundariesArchUnitTest` (its list of outside types becomes empty), `WorkItemsMembershipArchUnitTest`, `WorkItemsModuleBoundariesArchUnitTest` |
| A2 | `PlatformDatabaseAndSeedingLayoutArchUnitTest` (seven seeders that stay become three), `PlatformLaneMembership`, `PlatformLaneUnitTestPlacementTest`, `OrganisationSetupMembership`, `OrganisationSetupModuleBoundariesArchUnitTest`, `CategoryListOwnershipGuardTest` (names a file path) |
| A3 | None expected |
| A4 | `DataOwnership/OwnerOnlyWriteFixtures`, `DataOwnership/OnlyTheOwnerWritesItsTablesArchUnitTest` |
| B1 | `PromisesMembership`, `PromisesMembershipArchUnitTest`, `PromisesLayoutArchUnitTest`, `PromisesModuleBoundariesArchUnitTest` |
| B2 | None expected |
| C1 | `AccessAndLicensingMembership`, `AccessModuleBoundariesArchUnitTest`, `PlatformLaneMembership`, `PlatformLaneUnitTestPlacementTest`, `PlatformDatabaseAndSeedingLayoutArchUnitTest` (three become two) |

Fixes that only move or hide a line, and are avoided:

| Fix | What happens |
|---|---|
| Move `DemoDataFactory` to the Platform lane | The platform list grows |
| Move `InProgressFeatureResolution` to Flow metrics, its only user | The cross-context list grows |
| Merge connection settings in `ConnectionSaveService` | The cross-context list grows |
| Name a port "Store" and let the controller call it | The rule sees nothing, and the API still decides the write |

### Other questions

| Question | Answer |
|---|---|
| Dead code left by Epic 6455 | None found among these writers. The short `SyncTeamWithTeamSettings` and `SyncWithPortfolioSettings` look unused but are called by `LeafUnitCollectionEndpoints.cs:170` and `UpperUnitCollectionEndpoints.cs:169`. Lines 8 and 9 are repeated writes, not dead code. |
| A second place with the same rule | Connection options are also mapped on create (`API/WorkTrackingSystemConnectionsController.cs:190-207`). That is a plain copy with no stored secret to protect, so it stays. Notes, closure records and orphaned Features have one place each. |
| Overlap with Story 6757 | Only C1 shares its subject: `AccessModule.cs`, `AccessAndLicensingMembership.cs`, `AccessModuleBoundariesArchUnitTest.cs`. No class that writes is shared. `Program.cs`, ADR-270 and `ARCHITECTURE.md` are touched by both Stories in different places, also in A1 and A2. |
| ADR | No new one. Updates below. |
| Formal model | None. No slice adds shared state, a protocol or a new save. Saves and conditional updates stay as they are. |
| UI, loading and failure look | None: nothing a user sees changes. |
| Contexts, terms, events | Promises, Tracker integration, Organisation set-up, Work Items, Refinement, Reports, Access and the Platform lane. No new term and no domain event. |

### Host-starting test classes of the area

Cost not looked up. "Cheap" means a repository or seeder test that can run on the in-process SQLite harness.

| Slice | Class on the list | Plan |
|---|---|---|
| A1 | `SizingLogRepositoryTest` | Move down, cheap: it uses only the database context |
| A1 | `UsageDataConsentRepositoryTests` | Move down, probably cheap; not read in full |
| A1 | `UsageDataConsentEndpointsTests`, `UsageDataConsentRateLimitTests`, `ReportUsageEventsTests`, `BulkReportsUsageEventTests`, `ReportPdfExportUsageEventTests`, `BulkReportOwnerDeletedMidRunOnPostgresTests` | Stay: about endpoints, usage events or PostgreSQL, not about where the class lives |
| A2 | `OptionalFeatureSeederTests`, `TerminologySeederTests` | Move down, probably cheap: `AppSettingSeederTests` already runs on the harness |
| A3 | `DeliveriesControllerIntegrationTest`, `DeliveryFeatureSelectionScopeIntegrationTest`, `ArchivedDeliveryReadStabilityIntegrationTest`, `S4_DeliveriesDeleteGuardInversionTests` | Stay for now: one assignment block moves, their subject does not change |
| A3 | `WriteBackMappingForNewAdditionalFieldIntegrationTest` | Move to the service port if cheap; it needs a database that enforces foreign keys |
| B1 | `ArchivedDeliveryWriteRefusalIntegrationTest` | Move the rows about notes to the service port |
| B2 | The `ConfigureOncePerConnection` classes | Stay: they are about defaults, not about options |
| C1 | `EmbedSessionTokenRepositoryTest` | Move down, cheap |
| C1 | `ViewerEmbedSessionJourneyTests`, `EmbedSessionSingleUseConcurrencyTests` | Stay: a journey, and a race on a real database |

### Proposed document edits, made with the code

| Document | Edit |
|---|---|
| ADR-292, state table | A new column for this Story: writers not yet in a module end at 5. Also correct the older counts: 17 cross-context, 5 platform |
| ADR-292, decision 4 | With A4: "A type in `Models` counts as part of the context that `KernelCatalogue` gives it." Name the four kept lines and why |
| ADR-270 | The new folders `Promises/Adapters/Persistence`, `Reports/Adapters/Persistence` and `Access/Adapters/Startup`; in the "Stay outside" notes, take out each repository and seeder a slice moves; empty the Reports list of outside types |
| `ARCHITECTURE.md` | The context rows and boundary-rule paragraphs that name the moved classes, such as `ReportRepository` as the one outside type of Reports |

### Architecture summary

```
 driving adapters (API)              contexts                              driven adapters
 DeliveryNotesController ----> Promises: DeliveryNoteCommands (new) ---> DeliveryNoteStore (new) ---+
 DeliveriesController -------> Promises: DeliveryMetricValues (changed)                             |
 Connection controller ------> connection aggregate in Models (changed)                             v
 DemoDataFactory ------------> Tracker integration: connection factory (changed)                 database
 start-up -------------------> Organisation set-up, Access: seeders (moved) ----------------------->^
 services of each context ---> Reports, Refinement, Work Items, Access, Platform: repositories (moved)
```

No external call is new. Routes, answers, events and the database schema stay the same.

| Pattern | Decision | Why |
|---|---|---|
| Port and adapter for notes | Chosen | The controller holds the database context today; Reports already works this way |
| Behaviour on the aggregate | Chosen for connection options | The rule about secrets belongs beside the data |
| Factory | Extended for the demo connection and the "not tracked" Feature | Each new object is complete when it leaves its owner |
| Unit of work | Unchanged | Every save stays where it is, so nothing is stored earlier or later |
| Domain events | Rejected | An event would turn one save into two steps and could change behaviour |
| Command object with a copy of all unit settings | Rejected | About 25 fields twice, and no rule moves |

## DEVOPS (2026-12-23)

| Question | Answer |
|---|---|
| Platform risk | None: no new service, setting, migration, workflow or external call. |
| Usage-data event | N/A, because the Story is behaviour-free and adds no user action to count. |

## Wave: DELIVER / [REF] Where it stands (2026-12-24, morning)

All four slices of feature A are done and their slice reviews accepted. `WritersNotYetInAModule` went from 30 to 10 lines:
19 with feature A, one with the API key seeder move on `main`. Four of the 10 stay on purpose, with a comment each, so the list
ends at 4 after features B and C, not at the 5 that DESIGN names.

A4 also repaired a blind spot found in A2: the rule could not tell which module a nested type is in.

Next: whole-candidate review of A, full gates beside EXAMINE, mutation testing, finalize checklist, push (M8). Then feature B.

Open for the maintainer, found by the A4 review: the two catalogues name different owners for the write-back mapping.
`KernelCatalogue` says Forecasting, `TableOwnership` says Tracker integration. The ownership rule now reads the first one for types in
`Models`. Nothing is hidden today, because the type only holds properties.

For every dispatch: a test filter never selects connector tests. On 2026-12-23 a filter on `TrackerIntegration` ran the
live Azure DevOps, Jira and Linear tests by accident; end each filter with the five category exclusions.

## Wave: DELIVER / [REF] Where it stands (2026-12-24, evening)

Features A, B and C are done: reviewed, examined and mutation tested. `WritersNotYetInAModule` went from 30 to 4 lines. The four
that are left stay on purpose, each with a comment that says why. What was learnt is in `docs/evolution/story-6870-*`.

Open for the maintainer: the two catalogues still name different owners for the write-back mapping. `KernelCatalogue` says
Forecasting, `TableOwnership` says Tracker integration.
