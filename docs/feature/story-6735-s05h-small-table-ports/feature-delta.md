# Feature: story-6735-s05h-small-table-ports

Story #6735 · S05h Role-specific ports for the remaining small tables · Epic #6507 (Narrow persistence access:
repositories by role)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-53-s05h-small-table-ports.md`](../epic-6264-modular-monolith/slices/slice-53-s05h-small-table-ports.md)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4); waves start at DESIGN.

**Maintainer, 2026-11-29:** S05h was added to #6507 the same day and picked up at once, because most of it has no
overlap with Epic 6474, which runs in parallel. The groups 6474 touches (API keys and user profiles, refresh log,
terminology) go last.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (dependency graph: `S05a ==> S05h ==> S05g`, `S05b --> S05h` soft) · How to pick up a Story ·
  Stories → S05h, S05b, S05c, S05e, S05g (extended 2026-11-29) · Cross-Cutting Impact Checklist · Outcome KPIs +
  guardrails (KPI 4, KPI 5, KPI 12) · Wave Decisions · Risks 2, 4, 5 · Improvement log (S05a: the repository guard and
  `InlineBaseline`; S05f: named reads on owner repositories, parity classes on SQLite and Postgres; S02: module rules,
  `RepositoryRecognition`).
- ADR-270 (contexts, module layout `Modules/<Context>/{Domain, Application, Adapters}`, the glossary). ADR-163
  (repository conventions). ADR-268 (ratchet convention: inline file lists, never loosened).
- S05b #6370 DESIGN (`docs/feature/story-6370-s05b-verify-func-predicate-filtering/feature-delta.md`): `GetByPredicate`
  and `Exists(Func)` read the whole table; evidence E1–E12.

## Wave: DESIGN / [REF] DoR re-run (2026-11-29)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | About 20 caller files inject the generic `IRepository<X>` for 11 small tables; 18 of their lookups go through `GetByPredicate(Func)`, which reads the whole table (S05b E1, E2). |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | The real callers in the re-count below. |
| 4 UAT | PASS (catalogue) | Four AC in the catalogue, five in the brief, all CI-observable. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS by waiver | Size M–L; DESIGN cuts it into slices of a day or less (D-6264-4), possibly two nwdes features. |
| 7 Technical notes and cross-cutting | PASS | Catalogue checklist; re-answered at DESIGN. |
| 8 Dependencies | PASS | Hard: S05a #6369 Closed. Soft: S05b #6370 (parked; not needed first). Overlap: Epic 6474 slice 3 and feature C for three groups, which go last. |
| 9 Outcome KPIs | PASS | KPI 5 (API types on repositories: `OptionalFeaturesController` and `WorkTrackingSystemConnectionsController` are among the callers), KPI 12 (mutation), the new ratchet list. |

## Wave: DESIGN / [REF] Baseline re-count (2026-11-29, new Story, so no old numbers)

| Measure | Today |
|---|---|
| `IRepository<X>` mentions for the 11 tables (production, incl. `Program.cs`) | OptionalFeature 8, OAuthCredential 8, RecurringBlackoutRule 5, Feature 5, BlackoutPeriod 3, UserProfile 3, TerminologyEntry 2, RefreshLog 2, LicenseInformation 2, AppSetting 2, ApiKeyPermission 2 |
| Caller files (outside `Program.cs`) | See the brief's table; about 20 files |
| `GetByPredicate(Func)` sites on these tables | 18 (AppSetting 7, OptionalFeature 5, OAuthCredential 5, TerminologyEntry 1), from S05b E7 |
| 6474 overlap on local `main` (unpushed) | `ApiKeyService` (via `ApiKeyServiceCreatesAllOrNothingTest`), `TeamDeletedRefreshLogCleanupHandler`; none for the other groups |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, serialized responses, UI pixels and topologies unchanged. Existing API, E2E and response tests stay green unmodified, apart from tests that move along with their code.
- [ ] **Ratchet in the same change**: an inline list of the files that still inject `IRepository<X>` for the 11 tables; it only shrinks, to empty by the end.
- [ ] **Moves separate from edits**.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code**: no touched file below its baseline.
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` (§4 module map where ports land, §8 persistence) and ADR-163 if its rule changes; in the finalize checklist.
- [ ] **Payoff measured where claimed**: N/A unless DESIGN claims one (the 18 whole-table reads are on small tables).
- [ ] **No user-facing release notes** unless the maintainer says so.
- [ ] **One context at a time**: one context or table group per slice.
- [ ] **Terminology**: names follow ADR-270's glossary.
- [ ] **Cross-cutting re-check**: RBAC, Lighthouse-Clients, Website, usage-data event, UI sketch, each answered with no silent N/A.
- [ ] **New filtering reads proven on SQLite and Postgres** (EF InMemory translates nothing).
- [ ] **Module rules hold**: ports in `Application`, EF implementations in `Adapters/Persistence`.
- [ ] **6474-overlapping groups last** and re-checked against `origin/main` before their slice starts.
- [ ] **ADR number from `origin/main`** at write time, if an ADR is added.

## Wave: DESIGN / [REF] Context-map placement (2026-11-29)

- **Contexts touched**: Organisation set-up (OptionalFeature, AppSetting, BlackoutPeriod, RecurringBlackoutRule,
  TerminologyEntry), Tracker integration (OAuthCredential), Licensing (LicenseInformation), Access (UserProfile,
  ApiKeyPermission), Work items (RefreshLog). Feature: three callers in Forecasting and Flow metrics change the type they
  inject, nothing else. Platform lane: `UsageDataMasterSwitch` and `UsageDataGate` read one optional feature, through
  an Organisation set-up contract.
- **New terms**: none in the glossary. New port names follow the existing words: "Optional feature", "App setting",
  "Blackout period", "Recurring blackout rule", "Terminology entry", "OAuth credential", "Licence", "Refresh log",
  "User profile", "API key permission". A port that only reads is a `…Reader`; a port that also writes is a `…Store`.
- **Domain events**: none published, none reacted to differently.
- **UI surface**: none. No screen changes.
- **ADR-270 / `ARCHITECTURE.md`**: ADR-270 stays as it is (no concept, context or edge is added; the one new edge
  Platform lane → Organisation set-up Contracts is of a kind the lane already has, see D-4). `ARCHITECTURE.md` §4
  (module map: the new ports) and §8 (persistence: the repositories for these tables are gone) change at finalize.
- **Improvement backlog check**: this Story is itself an improvement item under #6507: N/A, stated.

## Wave: DESIGN / [REF] Evidence (2026-11-29, ROOT = this worktree)

Method: `grep` over production code for `IRepository<X>` per table, then reading each caller to list the members it
calls. `code-fact` is refused by this session's shell allowlist, so the counts are lexical (`noisy`). Limits: a caller
that gets a repository through a variable of another type, or by reflection, would be missed; `GetRequiredService<IRepository<X>>()`
calls were searched for on purpose (two found). Counts by hand-read, not by IL.

| # | Finding | Consequence |
|---|---|---|
| E1 | **The brief names 11 tables, not 12** (OptionalFeature, OAuthCredential, RecurringBlackoutRule, BlackoutPeriod, AppSetting, LicenseInformation, Feature, UserProfile, ApiKeyPermission, RefreshLog, TerminologyEntry). **20 distinct caller files** outside `Program.cs` (a file that touches two tables counts once: `AppSettingService`, `WriteBackService`, `ApiKeyService`). | The ratchet list starts at 20 entries. |
| E2 | `Program.cs` registers all eleven (`IRepository<Feature>` as an alias of `IFeatureRepository`, line 1277; the others lines 1287-1299 and 1367). Test harnesses register the old concrete repositories too: `IRepository<OptionalFeature>` is named in 24 test files, OAuthCredential 14, RecurringBlackoutRule 20, BlackoutPeriod 28, AppSetting 2, LicenseInformation 1, UserProfile 2, ApiKeyPermission 1, RefreshLog 3, TerminologyEntry 3. | A move changes the registration line in each harness that resolves a changed consumer. This is a test change that moves with its code, not new behaviour. Most are one line (`services.AddScoped<IRepository<OptionalFeature>, OptionalFeatureRepository>()`). |
| E3 | **`OptionalFeature` rows all carry `Id = 0`: confirmed.** The model keys the table on `Key` (`LighthouseAppContext`: `HasKey(a => a.Key)`); `OptionalFeature.Id` is `required` and unmapped as a key. `AppSetting` is also keyed on `Key`. | No new member looks an optional feature up by id. `GetById` and `Exists(int)` are not offered. |
| E4 | **The brief's note "AppSetting writes use compare-and-set" is NOT true of the code today.** `AppSettingService` has no `ExecuteUpdateAsync`; it reads a row (`GetByPredicate`), sets the value, calls `Update`, then `Save` (change tracker). `UpsertSetting` is read-then-`Add`-or-`Update`. The `ExecuteUpdateAsync` uses in the backend are `CurrentUserProfileService`, `OidcGroupSnapshotWriter`, `FeatureRankingService`, `SecretCustodyService`, `ConnectionHealthVerdictRepository`, `EmbedSessionTokenRepository`: none of our tables except `SecretCustodyService` (OAuth credential secrets, see E6). | Behaviour-free means keep read-then-write with the change tracker. Adding compare-and-set to AppSetting would be new behaviour and is out of scope. Record the brief's note as wrong at finalize. |
| E5 | `GetByPredicate(Func)` reads the whole table (S05b E1, E2). On these tables it is called 18 times; the named reads below replace each with a translated `WHERE` on the key. The tables are small, so the payoff is correctness of the SQL shape and a smaller S05b, not speed. No speed claim is made. | The parity tests prove the same row on both providers. |
| E6 | OAuth credentials hold encrypted tokens. `OAuthService` writes them through the tracked entity and `Save`. `SecretCustodyService` re-keys them with `ExecuteUpdateAsync` directly on the context (not through the repository). | The store keeps the tracked-entity write path. The port exposes the entity as it is today (the encrypted fields are already opaque strings on it); it adds no decrypt or log member. `SecretCustodyService` is untouched. |
| E7 | **`IRepository<T>.Save()` is `Context.SaveChangesAsync()` on the request's one scoped `LighthouseAppContext`**, so a save writes every pending change of every table (WriteBackService says so in a comment: "a single save persists both"). | Each new store's `Save` must also be `context.SaveChangesAsync()` on the same scoped context, never a per-table save. A test pins that a pending change of another table is saved too. |
| E8 | **Existing owners.** `IAppSettingService` (Organisation set-up) already owns the *meaning* of settings, and `ILicenseService` the meaning of the licence. They are the only callers of `IRepository<AppSetting>` and `IRepository<LicenseInformation>`. A second service would be a duplicate authority, so the new port is not a service: it is a persistence role (`IAppSettingStore`, `ILicenseStore`) behind the existing service, with no rules in it. `UserProfileLookup` (`IUserProfileLookup.FindBySubjectAsync`) exists in Access but answers a different question (one profile by subject, no tracking), so it does not cover `GetAll`. | EXTEND nothing; CREATE_NEW stores, REUSE the services as the single owner of meaning. |
| E9 | `RepositoryBase` is the shared base of the old repositories. The FlowMetrics adapters inherit it (accepted, S05f). `OrganisationStructureStore` and `UserProfileLookup` instead use `LighthouseAppContext` directly. | The new adapters use `LighthouseAppContext` directly. Inheriting `RepositoryBase` would put `GetByPredicate(Func)` back on the adapter class. |
| E10 | **Module-rule lists name some of these edges.** For example `AccessModuleBoundariesArchUnitTest` lists `ApiKeyService -> Services.Interfaces.Repositories.IRepository'1`; the S05a ratchet lists `OptionalFeaturesController` (`ApiTypesThatDependOnARepository`, 23 entries) and `RefreshLogService` (`FilesThatCallGetAllByPredicate`, 13 entries). | In the slice that moves a caller, the matching entry leaves its list in the same commit (a stale entry fails). Expected: `ApiTypesThatDependOnARepository` 23 → 22 (OptionalFeaturesController no longer depends on a repository; `WorkTrackingSystemConnectionsController` still does for connections), `FilesThatCallGetAllByPredicate` 13 → 12 (RefreshLogService), Access boundary list −1. The crafter finds the rest by running the architecture classes after each move (E15). |
| E11 | **6474 overlap, measured.** Local `main` is 27 commits ahead of `origin/main`. `git diff --stat origin/main main` over the caller files and repositories of these tables: changed are `Modules/Access/Application/ApiKeyService.cs` (76 lines), `Modules/WorkItems/.../TeamDeletedRefreshLogCleanupHandler.cs`, `PortfolioDeletedOrphanedFeatureCleanupHandler.cs`, `RbacAdministrationService.cs`, `UnitDeletedMembershipCleanupHandler.cs` and `Program.cs` (8 lines). Not changed: `RefreshLogService`, `TerminologyService`, `ApiKeyOwnerReconciliationSeeder`, every repository of the eleven tables, `Models`. | `ApiKeyService` is the one real edit conflict. `Program.cs` conflicts are small (the registration lines). The refresh-log and terminology groups conflict only in the harness and boundary lists; they stay late because 6474 feature C and the cleanup handler will still change nearby. |
| E12 | Provider-test precedent: `Integration/Containers/TeamMetricsReadsParityOnBothProvidersTests`, `PortfolioMetricsReadsParityOnBothProvidersTests`, `FeatureListParityOnPostgresTests` (all `IntegrationFixture` + `SharedPostgresContainer`), `Services/Implementation/Repositories/FeaturesWithReferenceIdsRelationalTest` (SQLite, statement-recording interceptor). | Reused as is. |

### Caller table: members each caller really uses (read from the code, 2026-11-29)

Legend: `GetById`, `GetByPredicate` (key shown), `GetAll`, `GetAllByPredicate`, `Add`, `Update`, `Remove`, `Save`, `Exists`.
Limits: counts are of call sites in that file; a member used only in a test is not listed.

| Table | Caller (file) | Members used |
|---|---|---|
| OptionalFeature | `OrganisationSetup/Application/AppSettingService.cs` | `GetByPredicate` by Key (1) |
| | `OrganisationSetup/Application/OptionalFeatures/DefaultOptionalFeatureApplier.cs` | `Update`, `Save` |
| | `OrganisationSetup/Application/OptionalFeatures/FeatureOrderingApplier.cs` | `Update`, `Save` |
| | `OrganisationSetup/Application/FeatureOrderingPolicyProvider.cs` | `GetByPredicate` by Key (1) |
| | `API/OptionalFeaturesController.cs` | `GetAll`, `GetByPredicate` by Key (2) |
| | `Platform/UsageData/UsageDataMasterSwitch.cs` | `GetByPredicate` by Key (1) |
| | `Platform/UsageData/UsageDataGate.cs` | resolves it from a scope and hands it to the switch; no member |
| OAuthCredential | `TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs` | `GetAll` (to a dictionary by connection id), `GetByPredicate` by connection id (1) |
| | `TrackerIntegration/Application/OAuth/OAuthService.cs` | `GetByPredicate` by connection id (3), `Add`, `Update` (4), `Save` (5) |
| | `API/WorkTrackingSystemConnectionsController.cs` | `GetAll` (to a dictionary by connection id) |
| | `Forecasting/Application/WriteBack/WriteBackService.cs` | `GetByPredicate` by connection id (1) |
| BlackoutPeriod | `OrganisationSetup/Application/BlackoutPeriodService.cs` | `GetAll` (2), `GetById`, `Add`, `Exists(id)`, `Remove(id)`, `Save` (3) |
| RecurringBlackoutRule | `OrganisationSetup/Application/BlackoutPeriodService.cs` | `GetAll` (1) |
| | `OrganisationSetup/Application/RecurringBlackoutRuleService.cs` | `GetAll`, `GetById`, `Add`, `Exists(id)`, `Remove(id)`, `Save` (3) |
| AppSetting | `OrganisationSetup/Application/AppSettingService.cs` | `GetByPredicate` by Key (7), `Add` (2), `Update` (4), `Save` (3) |
| LicenseInformation | `Licensing/Application/LicenseService.cs` | `Add`, `Save` (2), `GetAll().FirstOrDefault()` (2), `Remove(id)` |
| Feature | `Forecasting/Application/Policies/FeatureRankChangedForecastTriggerHandler.cs` | `GetById` |
| | `FlowMetrics/Application/OverTimeFillTarget.cs` | `GetAllByPredicate` (closed deliveries of one Portfolio) |
| | `Forecasting/Application/WriteBack/WriteBackService.cs` | `GetAll`, `Save` |
| UserProfile | `Access/Application/ApiKeyService.cs` | `GetAll` (3) |
| | `Services/Implementation/Seeding/ApiKeyOwnerReconciliationSeeder.cs` | `GetAll` |
| ApiKeyPermission | `Access/Application/ApiKeyService.cs` | `Add`, `Save`, `GetAll` |
| RefreshLog | `WorkItems/Application/RefreshLogService.cs` | `Add`, `Save` (4), `Remove(entity)` (3), `GetAll` (2), `GetAllByPredicate` (2) |
| TerminologyEntry | `OrganisationSetup/Application/TerminologyService.cs` | `GetAll`, `GetByPredicate` by Key (1), `Save` |

Consequence: **the hypothesis holds.** Every `GetByPredicate` is an equality on one key (`Key` or connection id). Every
`GetAll` is a small whole-table read that the caller really wants whole. No caller needs an ad-hoc predicate, so no
read model is missing. The only filtering reads outside key lookups are `RefreshLogService` (two, by type, entity id).
`Exists` is only used by id (blackout services).

## Wave: DESIGN / [REF] Decisions

Status: all **RECOMMENDED**, for the maintainer at the DESIGN hold. Paradigm: **object_oriented** (repository authority:
ports-and-adapters with classes), unchanged.

### D-1 One persistence role per table, named after what the caller does — **RECOMMENDED**

For each table the port holds exactly the members of the table above and nothing else: no `IQueryable`, `Expression`
or `Func`, no `GetAllByPredicate`, no `GetById` for keyed tables (E3). A read-only caller gets a `…Reader`; a caller that
also writes gets a `…Store`. Where two callers in two contexts both only read, the reader sits in the owning context's
`Contracts` folder (read by other contexts and by the platform lane), and the store stays in `Application`.

| Port | Context and folder | Members | Callers | Decision and reason |
|---|---|---|---|---|
| `IOptionalFeatureReader` | OrganisationSetup `Contracts` | `IReadOnlyList<OptionalFeature> GetAll()`, `OptionalFeature? FindByKey(string key)` | OptionalFeaturesController, FeatureOrderingPolicyProvider, AppSettingService, UsageDataMasterSwitch (UsageDataGate builds the switch with it) | CREATE_NEW. Read by the API, the platform lane and two Application services; `Contracts` is where the platform lane already reads Organisation set-up (D-4). |
| `IOptionalFeatureStore` | OrganisationSetup `Application/OptionalFeatures` | `Task Save(OptionalFeature changed)` (marks it modified, then saves) | DefaultOptionalFeatureApplier, FeatureOrderingApplier | CREATE_NEW. Two writers; one member. |
| `IAppSettingStore` | OrganisationSetup `Application` | `AppSetting? FindByKey(string key)`, `void Add(AppSetting)`, `void Update(AppSetting)`, `Task Save()` | AppSettingService only | CREATE_NEW persistence role; `IAppSettingService` stays the only owner of what a setting means (E8). No compare-and-set (E4). |
| `IBlackoutPeriodStore` | OrganisationSetup `Application` | `IReadOnlyList<BlackoutPeriod> GetAll()`, `BlackoutPeriod? FindById(int)`, `void Add`, `bool Exists(int id)`, `void Remove(int id)`, `Task Save()` | BlackoutPeriodService | CREATE_NEW. Ids are real here (`Id` generated), so id lookup stays. |
| `IRecurringBlackoutRuleStore` | OrganisationSetup `Application` | same shape as above for `RecurringBlackoutRule` | RecurringBlackoutRuleService, BlackoutPeriodService (reads `GetAll`) | CREATE_NEW. `BlackoutPeriodService` also needs `GetAll`; one store, both callers. |
| `ITerminologyStore` | OrganisationSetup `Application` | `IReadOnlyList<TerminologyEntry> GetAll()` (ordered by `Id`), `TerminologyEntry? FindByKey(string)`, `Task Save()` | TerminologyService | CREATE_NEW. The ordering by `Id` moves into the store because the service sorts today and a store that returns a defined order is the smaller contract; the service keeps its own `OrderBy` as well (no behaviour change either way). |
| `IOAuthCredentialReader` | TrackerIntegration `Contracts` | `OAuthCredential? FindForConnection(int connectionId)`, `IReadOnlyDictionary<int, OAuthCredential> AllByConnection()` | ConnectionHealthService, WorkTrackingSystemConnectionsController, WriteBackService (Forecasting) | CREATE_NEW. Forecasting already reads Tracker integration through `Contracts` (`IWriteBackTarget`). The dictionary is built in the store, so both callers lose their own `ToDictionary`. |
| `IOAuthCredentialStore` | TrackerIntegration `Application/OAuth` | `OAuthCredential? FindForConnection(int)`, `void Add`, `void Update`, `Task Save()` | OAuthService | CREATE_NEW. Same tracked-entity write path as today (E6). |
| `ILicenseStore` | Licensing `Application` | `LicenseInformation? Current()` (the first row, as `GetAll().FirstOrDefault()` does today), `void Add`, `void Remove(int id)`, `Task Save()` | LicenseService | CREATE_NEW persistence role; `ILicenseService` stays the owner. |
| `IRefreshLogStore` | WorkItems `Application` | `void Add(RefreshLog)`, `void Remove(RefreshLog)`, `Task Save()`, `IReadOnlyList<RefreshLog> GetAll()`, `IReadOnlyList<RefreshLog> HistoryOf(RefreshType type, int entityId)` (newest first: `ExecutedAt` desc, then `Id` desc), `IReadOnlyList<RefreshLog> AllOf(RefreshType type, int entityId)` | RefreshLogService | CREATE_NEW. The two `GetAllByPredicate` calls become these two named reads (one more entry leaves `FilesThatCallGetAllByPredicate`). |
| `IUserProfileReader` | Access `Application` | `IReadOnlyList<UserProfile> GetAll()` | ApiKeyService, ApiKeyOwnerReconciliationSeeder | CREATE_NEW. `IUserProfileLookup` answers one profile by subject, no tracking: a different question (E8). |
| `IApiKeyPermissionStore` | Access `Application` | `IReadOnlyList<ApiKeyPermission> GetAll()`, `void Add(ApiKeyPermission)`, `Task Save()` | ApiKeyService | CREATE_NEW. |
| Feature | none new | callers inject `IFeatureRepository` instead of `IRepository<Feature>` | FeatureRankChangedForecastTriggerHandler, OverTimeFillTarget, WriteBackService | REUSE. `IFeatureRepository` is already registered and is the same instance (`Program.cs` 1277). It still inherits `IRepository<T>`; narrowing the inheritance is S05g's layer 2 (OUT here). So this is a type swap that clears the ratchet, not a narrowing. Said plainly so no reader mistakes it. |

Rejected for the whole group: a **generic `ISmallTableStore<T>`** (it would bring `GetByPredicate`-style members back and
name no role), and **one `IOrganisationSettingsStore`** for all five Organisation set-up tables (the callers share no
member set; an interface that serves five roles is the wide interface we are removing).

### D-2 Adapters are plain classes over `LighthouseAppContext` — **RECOMMENDED** (E9)

Each adapter sits in `Modules/<Context>/Adapters/Persistence` (new folders for Tracker integration, Licensing, Access and
Work items; Organisation set-up has one). Reads use `Where(key == value)`, tracked as today (D-3). `Save` is
`context.SaveChangesAsync()` (E7). The old concrete repository class and its `IRepository<X>` registration are deleted in
the slice that empties the table's ratchet entries, as a separate move commit; `RepositoryBaseTest` and
`LicenseInformationRepositoryTest` move or go with it. Registrations: each module's `Add…` method (the Organisation
set-up module already registers its services), not `Program.cs`.

### D-3 Reads stay tracked — **RECOMMENDED**

No named read uses `AsNoTracking`. Callers update the row they read (applier, OAuth service, settings) and rely on the
change tracker, so a no-tracking read would make `Update` attach a copy (see self-falsification F1).

### D-4 The platform lane reads one optional feature through a contract — **RECOMMENDED**

`UsageDataMasterSwitch` and `UsageDataGate` take `IOptionalFeatureReader` from OrganisationSetup `Contracts`. The lane
already reads Organisation set-up `Contracts` in three places (`using …OrganisationSetup.Contracts`), so no new kind of edge
appears. `UsageDataGate` currently builds the switch from a scope-resolved repository; after the move it resolves the
reader from the same scope.

### D-5 Ratchet: one new test, inline type list, shrinks to empty (see "Ratchet design")

### D-6 Formal verification: **no model** — see "Formal verification".

## Wave: DESIGN / [REF] Ratchet design

| # | Rule | Change |
|---|---|---|
| new | **`SmallTablePortsRatchetArchUnitTest`** in `Lighthouse.Backend.Tests/Architecture/SmallTablePortsRatchetArchUnitTest.cs` (own file; the style of `RepositoryLeakRatchetArchUnitTest`: a `static readonly string[]` list, `Has.Length.EqualTo(n).And.Unique`, `InlineBaseline.AssertMatches`) | Added in slice A1 with 20 type names; shrinks every slice; empty and kept as a guard after B3 |
| S05a | `ApiTypesThatDependOnARepository` | 23 → 22 in A1 (`OptionalFeaturesController` leaves) |
| S05a | `FilesThatCallGetAllByPredicate` | 13 → 12 in B1 (`RefreshLogService` leaves) |
| module rules | Access boundary list names `ApiKeyService -> IRepository'1` | −1 in B3; others found by running the architecture classes after each move |

**What the new rule finds.** Every production type (the production assembly, names by full type name, nested types counted
under their declaring type) whose constructor parameter, field, or method body refers to `IRepository<X>` for X in the 11
tables (the eleven types of E1). A method body counts because `UsageDataGate` and `OverTimeFillTarget` take the repository
through `GetRequiredService<IRepository<X>>()`, a generic argument and not a parameter. Excluded by namespace: the
composition root (`Program`), `Lighthouse.Backend.Services.Implementation.Repositories` (the old concrete repositories,
which implement the interface). The crafter checks that `IlDependencies` reads generic arguments of calls in method
bodies; if it does not, the first RED is a made-up fixture type under `RatchetFixtures` that resolves a repository through
`GetRequiredService`, and the rule must name it. Without that fixture the ratchet would miss the two cases above.

**Start list (20 types, inline).** `API.OptionalFeaturesController`, `API.WorkTrackingSystemConnectionsController`,
`Modules.Access.Application.ApiKeyService`, `Services.Implementation.Seeding.ApiKeyOwnerReconciliationSeeder`,
`Modules.FlowMetrics.Application.OverTimeFillTarget`, `Modules.Forecasting.Application.Policies.FeatureRankChangedForecastTriggerHandler`,
`Modules.Forecasting.Application.WriteBack.WriteBackService`, `Modules.Licensing.Application.LicenseService`,
`Modules.OrganisationSetup.Application.OptionalFeatures.DefaultOptionalFeatureApplier`, `…FeatureOrderingApplier`,
`Modules.OrganisationSetup.Application.AppSettingService`, `…BlackoutPeriodService`, `…FeatureOrderingPolicyProvider`,
`…RecurringBlackoutRuleService`, `…TerminologyService`, `Modules.TrackerIntegration.Application.ConnectionHealth.ConnectionHealthService`,
`Modules.TrackerIntegration.Application.OAuth.OAuthService`, `Modules.WorkItems.Application.RefreshLogService`,
`Platform.UsageData.UsageDataGate`, `Platform.UsageData.UsageDataMasterSwitch`.

**Literal argv** (from the repository root; the architecture classes load a very large test host, so cap memory and shut the build server down afterwards):

`systemd-run --user --scope -p MemoryMax=14G dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SmallTablePortsRatchetArchUnitTest"`

The crafter confirms the project file name before the first run. Falsifier of the ratchet, kept as two made-up-list tests as in the sibling class: a newcomer not on the list fails and is named, and an entry that no longer offends fails until deleted.

| After slice | A1 | A2 | A3 | A4 | A5 | B1 | B2 | B3 |
|---|---|---|---|---|---|---|---|---|
| List length | 14 | 13 | 11 | 5 | 4 | 3 | 2 | 0 |

## Wave: DESIGN / [REF] Slices

At most 5 slices per nwdes feature, so **two features**. A slice is at most one day, one context or table group, a move commit
(registrations, harness lines, deleting the old repository) separate from the edit commit (the port, the adapter, the caller),
a separate commit for each list shrink only if the crafter prefers; all lists shrink in the edit commit that moves the caller.

**Feature A, `story-6735-s05h-small-table-ports`: no overlap with Epic 6474.** Can start now.

| Slice | Delivers | Context | Callers moved (ratchet) | Existing tests that guard behaviour | Oracle (what it drives) |
|---|---|---|---|---|---|
| A1 | The ratchet, and the optional-feature ports | Organisation set-up (reader in `Contracts`, store in `Application`), consumers in API and Platform lane | 6: DefaultOptionalFeatureApplier, FeatureOrderingApplier, FeatureOrderingPolicyProvider, OptionalFeaturesController, UsageDataMasterSwitch, UsageDataGate (list 20 → 14; `AppSettingService` takes the reader here for its one optional-feature read but stays on the list for AppSetting) | `OptionalFeaturesControllerTest`, `BehaviourSettingsAcceptanceTest`, `Story5913AlwaysFasterUpdatesSpecifications`, `UsageDataVetoEmitTests`, `UsageDataCollectorObservationTest`, unit tests of the appliers and the policy provider | Ratchet with the six entries deleted (RED until moved). Provider test `OptionalFeatureReadsParityOnBothProvidersTests`: `FindByKey` returns the same single row on SQLite and Postgres as a filter over `GetAll`, the recorded statement carries a `WHERE` on `Key`, a missing key answers null, and several rows with `Id = 0` are told apart by key. |
| A2 | The app-setting store | Organisation set-up | `AppSettingService` (14 → 13). Its 7 `GetByPredicate` sites become `FindByKey` | `AppSettingServiceTest` (found by name), `BehaviourSettingsAcceptanceTest` | Ratchet minus `AppSettingService`. Provider test: `FindByKey` parity on both providers, `Add` then `Update` then `Save` round trip, and a pending change of another table is saved by the same `Save` (E7). Scenario at the port `IAppSettingService`: install timestamp written once, survey nudge upsert, refresh settings update (the existing behaviour), driven with `ServicePortHarness` if no existing test already does it. |
| A3 | The blackout stores | Organisation set-up | `BlackoutPeriodService`, `RecurringBlackoutRuleService` (13 → 11) | `BlackoutPeriodServiceTest`, `RecurringBlackoutRuleServiceTest` (by name); the blackout seam test `BlackoutForecastShiftSeamArchUnitTest` (its text names `IRepository<BlackoutPeriod>`; the crafter checks the rule still reads true and corrects the wording if not) | Ratchet minus two. Provider test: `Exists(id)`, `FindById`, `Remove(id)` of an absent id leaves the table unchanged (as today). |
| A4 | The OAuth-credential ports, and the Feature type swap | Tracker integration (reader in `Contracts`, store in `Application/OAuth`); consumers in API and Forecasting; Feature swap in Forecasting and Flow metrics | `ConnectionHealthService`, `OAuthService`, `WorkTrackingSystemConnectionsController`, `WriteBackService` (both tables), `FeatureRankChangedForecastTriggerHandler`, `OverTimeFillTarget` (11 → 5) | OAuth service, connection health and write-back unit tests; `WorkTrackingSystemConnectionsController` tests; `SecretCustodyService` tests (untouched, must stay green) | Ratchet minus six. Provider test `OAuthCredentialReadsParityOnBothProvidersTests`: `FindForConnection` and `AllByConnection` parity, the encrypted token strings round-trip byte for byte, a write through the store is read back by the reader in a second scope. |
| A5 | The licence store | Licensing | `LicenseService` (5 → 4) | `LicenseInformationRepositoryTest` (moves with the repository), `LicenseService` tests, licence acceptance tests | Ratchet minus one. Provider test: `Current()` returns the first row as `GetAll().FirstOrDefault()` does, `Remove(id)` then `Save`. |

**Feature B, `story-6735-s05h-small-table-ports-b`: the groups Epic 6474 touches.** Start only after 6474 has pushed those paths; re-run `git diff --stat origin/main main -- <paths>` first.

| Slice | Delivers | Context | Callers moved | Existing tests | Oracle |
|---|---|---|---|---|---|
| B1 | The refresh-log store | Work items | `RefreshLogService` (4 → 3; also `FilesThatCallGetAllByPredicate` 13 → 12) | `RefreshLogServiceTest`, `ForecastRoundsKeepTheirRefreshLogEntryTest`, `RefreshesStayTheSameTest` | Ratchet minus one. Provider test: `HistoryOf` order (`ExecutedAt` desc then `Id` desc) and `AllOf` parity on both providers. |
| B2 | The terminology store | Organisation set-up | `TerminologyService` (3 → 2) | `TwoLevelsFromTerminologyTest`, terminology service tests | Ratchet minus one. Provider test: `FindByKey`, `GetAll` order by `Id`. Start after 6474 feature C or re-check against it. |
| B3 | The user-profile reader and API-key-permission store | Access | `ApiKeyService`, `ApiKeyOwnerReconciliationSeeder` (2 → 0); module boundary list −1 | `ApiKeyServiceCreatesAllOrNothingTest` (6474 changes it: re-read it first), API key controller tests | Ratchet empty. Provider test: `GetAll` parity, an `Add` of permissions then `Save` is all-or-nothing together with the key save (E7). |

Feature B overlaps: `ApiKeyService` (B3, medium), `Program.cs` registration lines (all slices, small).

### Which tests move

Test classes that name the old repository change their set-up only: a `Mock<IRepository<X>>` becomes a mock of the new port
(`FindByKey` instead of `GetByPredicate(It.IsAny<Func<…>>)`), and a harness line registers the new adapter. No assertion changes.
Counts per table are in E2. A test that cannot keep its assertion unchanged is a signal that behaviour changed: stop and report.

## Wave: DESIGN / [REF] Cross-cutting (no silent N/A)

| Item | Answer |
|---|---|
| **Behaviour-free** | Routes, DTOs and responses are untouched. The one visible difference is none. Named reads keep tracking (D-3) and one `Save` (E7). |
| **RBAC** | N/A, because no endpoint, role or guard is added, removed or changed. `OptionalFeaturesController` keeps its `[SignedInOnly]` and `[RbacGuard]` attributes; only the type it injects changes. The UI gating through `useRbac()` is not touched. |
| **Lighthouse-Clients (CLI, MCP)** | N/A, because no API route or payload changes (agreement analysis below). |
| **Website** | N/A, because nothing a user sees or reads about changes. |
| **Usage-data event** | N/A, because the Story adds no user-facing capability, so there is nothing whose use an event could show. The existing `UsageDataMasterSwitch` behaviour is pinned by the usage-data tests listed in A1. |
| **UI sketch, loading and failure look** | N/A, because no screen, chart or widget is added or changed. |
| **Context map** | See "Context-map placement". |
| **Terminology** | No user-visible word. Code names follow the glossary (the port names in D-1). |
| **Docs** | `ARCHITECTURE.md` §4 and §8 at finalize. ADR-163 gets one line: new stores do not inherit `IRepository<T>`. No new ADR (no new rule; ADR-268 already covers the ratchet). |
| **Release notes** | None. |
| **Formal verification** | No model. Reason per claim: *the move keeps every read and write the same*: there is no shared state between actors, no multi-step protocol, no concurrency or crash window in the moved code (it is the same tracked-entity read-then-save inside one request's scoped context). *Save writes all pending changes of the scoped context*: a property of EF's `SaveChangesAsync` that the moved code does not change; pinned by an executable provider test (E7), not a model. No Quint, TLA+ or Agda run; nothing is claimed as checked by a model. The runtime axis is `DESIGNED_NOT_BUILT`. |
| **Property-based tests** | None. Every read is on a finite, small domain (a key or an id): native examples with a written-out expected row. A generated test would add nothing the example table does not. |
| **Prefactoring** | Per touched file, one decision each: every one of the 20 caller files holds one top-level type (`WriteBackService.cs` has a second, nested private record, not a separate type), so for each: `not-applicable`, nothing to split. No file needs a move before the behaviour change. The old repository files each hold one type and are deleted whole. |
| **Agreement analysis** | The shared contracts this touches are in-process interfaces inside one deployable that change in the same commit as their callers: `IRepository<X>` (consumers: the 20 files; decision `Migrated`) and the new ports (producer: the adapter; consumers: the callers; one commit). The JSON of `OptionalFeature` is unchanged (the controller still returns the entity). No wire format, schema, persisted data or release-schedule contract changes: **no contract test applies** (callers share one deployable and one commit; the primary oracle covers them). The database schema is untouched (no migration). |
| **Architectural tests** | Applicable: the new ratchet (a deliberate dependency law: callers reach these tables only through named ports, over the whole production assembly, newcomers included) and the module-boundary lists named in E10. |
| **Test time** | Per-test budget and 300 s suite default unchanged. New classes: one provider parity class per slice, each in the order of the existing parity classes (SQLite plus the shared Postgres container); one new architecture class. No derogation requested: no infrastructure path is added. Every claim is on the pure read path, so no fault-injection suite. |
| **Test substrate** | Driving port: the new reader/store ports for the provider tests and the existing services for scenarios; native runner NUnit 4.6; fixtures `IntegrationFixture`, `SharedPostgresContainer`, `ServicePortHarness`; argv of the ratchet above; each parity class: `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~<ClassName>"`. Docker is needed for the Postgres half. |
| **Mutation** | Last, on frozen code, per slice group: touched files not below baseline; the new adapters at least 80 %, killed by the parity classes. The stryker config of Organisation set-up names the new test folders if scenarios are added under `Tests/Acceptance/<Feature>/`. |

## Wave: DESIGN / [REF] Self-falsification

| # | Counterexample | Result |
|---|---|---|
| F1 | **A caller relies on the change tracker holding a row that `GetByPredicate` loaded.** The optional-feature controller reads a row, an applier calls `Update(feature)` and `Save`. `OAuthService` reads a credential, sets fields, then `Update` and `Save`. A named read with `AsNoTracking` would hand out a detached copy: `Update` would then attach and mark every column modified, and an unchanged-but-stale column could overwrite a concurrent change. | Real risk. D-3 keeps every read tracked, and the A1 provider test reads a row through the reader, changes a field, saves through the store, and reads it again in a second scope. Not claimed beyond that. |
| F2 | **`GetByPredicate(Func)` and `FindByKey` answer differently when two rows match.** `SingleOrDefault` throws on two rows. For `OptionalFeature` the key is the primary key, so two rows cannot exist. For `OAuthCredential`, is `WorkTrackingSystemConnectionId` unique? If it is not, the old code threw on a duplicate and a `Where(...).SingleOrDefault()` throws the same way; a `FirstOrDefault` would hide it. | Use `SingleOrDefault` in every named read so a duplicate still throws as before. The crafter checks the unique index on `WorkTrackingSystemConnectionId` in the model and notes the answer in the A4 provider test. |
| F3 | **Order.** `LicenseService` takes `GetAll().FirstOrDefault()` with no `ORDER BY`. A `Current()` that adds an ordering would pick a different row when two licence rows exist. | `Current()` must not add an ordering; same unspecified order as today, pinned by the A5 test with one row and noted as "no order promised". If the maintainer wants a defined order that is a behaviour change, out of scope. |
| F4 | **One `Save` per table.** A store that saved only its own table would split what is one unit of work today: `ApiKeyService` adds a key through `IApiKeyRepository.Save` and permissions through the permission repository's `Save`, and `WriteBackService` says one save persists both features and work items. | E7: every store's `Save` is `SaveChangesAsync` on the shared scoped context; a provider test with two pending changes of different tables pins it (A2, B3). |
| F5 | **A method-body dependency the ratchet cannot see.** `UsageDataGate` and `OverTimeFillTarget` resolve repositories through `GetRequiredService<IRepository<X>>()`. A ratchet that only reads constructors would list 18 and never see these two. | The rule counts method-body generic arguments, and the first RED is a fixture type that does it (Ratchet design). |
| F6 | **Test harnesses still register the old repository and not the new port.** A scenario then fails at resolve time with a missing-service error. | Not a behaviour change, a visible failure: each slice's move commit changes the harness lines for the consumers it resolves (E2); the full backend suite catches the rest before the push. |
| F7 | **The brief's hypothesis, "disproved if a caller needs ad-hoc predicates".** | Not disproved: all 18 `GetByPredicate` sites are equality on one key, and `RefreshLogService`'s two `GetAllByPredicate` calls filter on type and entity id (caller table). |
| F8 | **The Feature swap is cosmetic.** `IFeatureRepository` still inherits `IRepository<Feature>`, so the three callers can still call `GetByPredicate`. | Accepted and stated: the ratchet is satisfied by the type name, the narrowing is S05g. The ratchet is not a claim that those three callers are narrow. |
| F9 | **Ratchet drifts to empty and then rots.** | An empty list is kept as a guard (`Has.Length.EqualTo(0)` and the same comparison), so a new `IRepository<X>` injection for these tables fails. |

## Wave: DESIGN / [REF] Open questions (for the maintainer)

1. **Two features or one?** Eight slices need two nwdes features (5 maximum). Feature A starts now; feature B (refresh log,
   terminology, API keys and user profiles) waits for Epic 6474 to push. Recommendation: two features, as set out. Alternative:
   one feature of five slices that leaves B for a later Story. Consequence: the Story stays open until B ships.
2. **The brief's compare-and-set note** (E4) is wrong for AppSetting today. Recommendation: keep read-then-write, correct the
   note at finalize. Alternative: add compare-and-set now, which is new behaviour and a design change for a separate item.
3. **Feature callers** (F8): accept the type swap to `IFeatureRepository` and leave narrowing to S05g? Recommendation: yes.
4. **The brief says 12 tables; it names 11.** Is a twelfth table intended (for example `ApiKey` itself, which `IApiKeyRepository` already covers)? Recommendation: no, the 11 stand.
5. **Platform lane edge** (D-4): reading Organisation set-up `Contracts` from `UsageDataMasterSwitch`. Recommendation: accept; the lane already does it three times.

## Wave: DESIGN / [REF] SSOT edits pending (finalize checklist)

`ARCHITECTURE.md` §4 (new ports per context) and §8 (no generic repository for these tables), ADR-163 (one line), the
catalogue's S05h row (counts, the compare-and-set correction), Improvement log (named ports per role; harness lines).

## Wave: DESIGN / [REF] Architecture summary

**Shape in hexagonal terms (before → after).**

```
BEFORE                                         AFTER
API controllers ──┐                            API controllers ──► I…Reader (Contracts)   new
Application svc ──┼─► IRepository<X> (generic) Application svc ──► I…Store (Application)  new
Platform lane   ──┘     GetById/GetByPredicate Platform lane   ──► IOptionalFeatureReader  new
                        (Func: whole table)                              │
                              │                                  Adapters/Persistence    new
                        RepositoryBase<T>                        (LighthouseAppContext,
                        (Services/…/Repositories)                 Where(key == v), tracked)
                              │                                          │
                        LighthouseAppContext                      LighthouseAppContext     unchanged
```

| Part | Marked |
|---|---|
| Driving adapters: `OptionalFeaturesController`, `WorkTrackingSystemConnectionsController` | modified (constructor type only); routes, DTOs, guards unchanged |
| Application services: AppSettingService, BlackoutPeriodService, RecurringBlackoutRuleService, TerminologyService, OAuthService, ConnectionHealthService, WriteBackService, LicenseService, RefreshLogService, ApiKeyService, the appliers, the policy provider, the handler, `OverTimeFillTarget`, the seeder | modified (constructor type, `FindByKey` instead of the `Func` read); no rule moves |
| Ports | new: 12 role ports (D-1); no `IQueryable`, `Expression` or `Func` |
| Domain (Models) | unchanged |
| Driven adapters | new: 12 classes in `Modules/<Context>/Adapters/Persistence`; old concrete repositories for the 11 tables deleted at the end of their slice |
| Composition root | modified: module `Add…` methods register the ports; the 11 `IRepository<X>` lines leave `Program.cs` |
| External calls | none new |
| Unchanged | EF model, schema (no migration), wire shapes, the other repositories, S05b's `GetByPredicate` itself |

**Patterns weighed.**

| Pattern | Decision |
|---|---|
| Interface segregation, one port per role (reader or store) | Chosen: each caller sees only the members it calls (caller table). |
| Dependency inversion, port in `Application` or `Contracts`, adapter in `Adapters/Persistence` | Chosen: matches ADR-270's layout and the module rules. |
| Reader in `Contracts` for cross-context reads | Chosen for optional features and OAuth credentials, because other contexts and the platform lane read them. Rejected elsewhere: no other reader exists. |
| Keep the services as the single owner of meaning (AppSetting, Licence) | Chosen: the store has no rule. Rejected: a second settings service (duplicate authority). |
| Adapter over `LighthouseAppContext`, not `RepositoryBase` | Chosen: `RepositoryBase` would bring the whole-table `Func` reads back. |
| Generic `IStore<T>` for all small tables | Rejected: a wide interface again, and no role. |
| One interface per context for all its small tables | Rejected: callers share no member set. |
| Read model / CQRS split | Rejected: tables are tiny and every caller reads by key; no query shape needs its own model. |
| Domain events | Not applicable: no cross-context reaction is added. |
| Compare-and-set (optimistic concurrency) for AppSetting | Rejected for this Story: not today's behaviour (E4), and it would change it. |
| `AsNoTracking` named reads | Rejected: callers update what they read (F1). |
| Specification objects | Rejected: no caller needs a composable filter. |
| Ratchet (inline list) over a one-off rule | Chosen: ADR-268, the same convention as S05a, shrinks to empty. |

## Wave: DESIGN / [REF] Maintainer decisions on the DESIGN (2026-11-29)

1. Two nwdes features: **A** (A1–A5, no overlap with Epic 6474) now; **B** (B1–B3) after Epic 6474 has pushed
   `ApiKeyService`, the refresh-log files and the terminology files.
2. AppSetting keeps read, then `Add`/`Update`, then `Save` (no compare-and-set). Brief corrected.
3. The three generic `Feature` callers switch to `IFeatureRepository`; narrowing it is S05g's.
4. 11 tables (the "12" was a miscount).
5. `UsageDataMasterSwitch` and `UsageDataGate` read `IOptionalFeatureReader` from Organisation set-up `Contracts`.

## Wave: DEVOPS / [REF] Platform lens (2026-11-29)

- **Platform risk: none material.** No new workflow, job, container, config key, migration, installer or Docker
  change. The new provider tests reuse `SharedPostgresContainer`, which CI already starts for the container classes.
- **Usage-data event: N/A, because the Story is behaviour-free.** No feature becomes usable or used differently;
  nothing is added to `UsageDataEventName` or `docs/settings/usagedata.md`.
- **Rollback**: revert the slice's commits; no data or schema to restore.
- **CI cost**: one architecture ratchet class (cheap, IL read) and one provider parity class per slice that adds a
  filtering read. `Program.cs` changes in several slices, so the full backend Integration suite runs on those pushes
  (expected, not new).

## Wave: DELIVER / [REF] Maintainer decisions at DELIVER start (2026-11-29, AFK entry)

- **AFK mode**: slice wrap-up = refactor + review (mutation once at the end, on frozen code); **push per slice**,
  CI watched with `/clean-ci`; a rebase onto `origin/main` is authorised for this Story if the trunk moved.
- **Rigor profile: `standard`** for feature A (A1–A5): acceptance designer and crafter on `sonnet`, reviewers and
  the examiner on `haiku`.
- **No review window** between slices: behaviour-free Story (project memory), so the next slice starts after the
  wrap-up and the push.
- UI sketches: **N/A, because nothing a user sees changes.**
- **Push changed (maintainer, 2026-11-29 19:47):** S1 and S2 were pushed per slice; from S3 on, feature A is pushed
  once, after the final gates. Today's goal is feature A; feature B starts on 2026-11-30.

## Wave: DELIVER / [REF] Host decisions during DELIVER

- **Consequential test edits are not slice supports (host, engineering choice, 2026-11-29).** Deleting a repository
  file forces two kinds of test edits outside a slice's declared oracle and supports: (1) its line leaves the
  existing file lists that name it (`OrganisationSetupMembership.cs` `FilesThatStay`,
  `PlatformLaneUnitTestPlacementTest.cs`), which only tightens them; (2) test infrastructure that recognises a
  persistence write (`PortGivensGuardTest`) learns the new stores, so a planted given through a store is still
  caught. Declaring them as supports after the craft would stale the slice's oracle approval, whose RED can no
  longer be observed. They are covered instead by the existing tests that hold them, which stay green, and by the
  whole-candidate review. Raised by the S3 embedded review (F2).
- **Boundary lists swap an edge one for one (host, engineering choice, 2026-11-29).** Where an existing module or
  lane boundary list names an edge to a repository a slice removes, the crafter replaces that edge with the edge to
  its replacement port (for example `IRepository<Feature>` → `IFeatureRepository`, `IRepository<OAuthCredential>` →
  `IOAuthCredentialReader`), and adds nothing else. This is the same consequential edit as above, and the
  candidate review checks each one. Raised by the S4 acceptance designer.
- **New port and adapter types join the membership maps (host, engineering choice, 2026-11-29).** The module
  membership and published-contract maps (`TrackerIntegrationMembership.cs`, `ContextContractsMembership.cs`,
  `TrackerIntegrationPublishesItsContractsArchUnitTest.cs`) list every type a module owns, and their tests fail on
  an unlisted one. A slice that creates a port or an adapter adds exactly those types there. Raised by the S4 crafter.
- **The licence overwrite moves into the licence service (host, engineering choice, 2026-11-30).** Today
  `LicenseInformationRepository.Add` is an upsert: with a row present it copies the imported fields onto the first
  row and updates it. The design keeps `ILicenseStore` free of rules (`Current`, `Add`, `Remove`, `Save`) and leaves
  what a licence means to `ILicenseService`. So `LicenseService` does the overwrite itself: `Current()`, then copy the
  fields onto it, or `Add` when there is none, then `Save`. Behaviour stays the same. The overwrite pin that lives in
  `LicenseInformationRepositoryTest` (`Add_ExistingLicense_OverwritesLicense`, `Add_NoLicense_AddsNewLicense`) moves
  down to `LicenseServiceTest` on a fake store, in the same commit that deletes the repository test. Raised by the S5
  acceptance designer.

## Resume here (written 2026-11-29 for the next session: new worktree, maybe another machine, all on `main`)

**State on `main`.** Story #6735 stays **Active**. Feature A (`docs/feature/story-6735-s05h-a-small-table-ports/`)
has S1 to S4 crafted, committed and pushed:
- **S1, optional features:** reviewed. Its CI was green after a re-run of a flaky Monte Carlo forecast test.
- **S2, app settings:** reviewed. Its CI run failed only on runner problems: the GitHub API rate limit and the
  release-update tests.
- **S3, blackouts:** embedded review rejected. F1 is fixed in `ad4be5074`. F2 is answered by the host decisions
  above. F3 is open (see below).
- **S4, OAuth credentials and the Feature swap:** the oracle was revised and re-approved, and the craft was accepted.
  **Its embedded review has not run yet.**

**Next, in order:**
1. S4 embedded review: `nwdes prompt --role nw-software-crafter-reviewer --slice S4`, with the diff from the S4
   slice base (the commit before the S4 oracle) and `--commit HEAD`.
2. S5, the licence store: acceptance designer, oracle review, craft, then the two commits (caller move, then
   removal), then the embedded review.
3. The feature A final gates:
   - the final refactor (list below);
   - `dotnet build` and the full filtered backend suite;
   - the whole-candidate review (`--subject candidate`);
   - EXAMINE;
   - mutation testing on the touched backend files, at 80 % or more;
   - then push and watch CI.
4. Feature B (`story-6735-s05h-small-table-ports-b`):
   - B1, the refresh log, and B3, the user profile and API-key permission: ready now.
   - B2, terminology: only once Epic 6474 feature C is on `origin/main`.
5. Then the rest of Epic 6507, in this order: S05b #6370 (unparked), S05c #6371, S05e #6373 (after 6474 feature D),
   S05g #6375. After that, Epic 6511, before production Epic 6455.

Rigor stays `standard`: builders on `sonnet`, reviewers and the examiner on `haiku`.

**Final-refactor and open list for feature A:**
- Shorten the 14 fully qualified optional-feature harness registrations (S1 review F1).
- Rename `AppSettingServiceTest.SetupRepositoryForKeys` and the `SurveyNudgeSettingsTest` lambda parameter
  `repository` to store names (S2 review note).
- `docs/product/architecture/adr-045-per-instance-nudge-settings.md:16` still says `AppSettingService` is
  `IRepository<AppSetting>`-backed. Update it at finalize.
- `PortGivensGuardTest` hard-codes the store types it recognises (S3 review note). Make it recognise every store port
  (the S4 OAuth store, the S5 licence store), or extend the list in each slice.
- **Design item, before the candidate review (S3 oracle review F2/F3, owner design):** the parity observation
  `Removing_an_id_nobody_holds_leaves_the_table_unchanged` cites L1 and L3. Neither states that removing an absent id
  changes no row. Declare one law for it and cite only that id.
- **Follow-up (S4 oracle review, owner oracle, T5, non-blocking):** the local Feature check in
  `OAuthCredentialAndFeaturePortsArchUnitTest` does not read `typeof` / `castclass` / `isinst` operands or method
  locals. Production has no such form today.
- **Traceability note (S4 re-review, owner design):** the S4 obligation map omits the byte-for-byte and the
  protected-once parity tests.
- **S4 embedded review (2026-11-30), owner oracle, non-blocking:** F1 is the local Feature walk above (reuse the shared
  `SmallTablePortsRule.TypesInOperand`/`TypesInMethod` and add typeof and local-variable controls); F2 maps L3 to the
  round-trip stimulus F351 instead of the connection-condition test.
- **Done 2026-11-30 (feature A final refactor, maintainer option A):** the harness registrations, the store
  renames, `PortGivensGuardTest` (now finds every `I*Store` port by name), ADR-045, two licence-service tests for the
  mutation gaps, and every record item below: design 2c49682e0 (laws L5 and L6, constraint K6), acceptance re-binds
  1d6eb3c30 and 1936a8b7a (each shared case is cited by the slice whose test observes it). **Deferred to a follow-up,
  by the maintainer's choice:** S4 F1, the local Feature walk in `OAuthCredentialAndFeaturePortsArchUnitTest`
  (changing it reopens S4's approved oracle), and the connection-condition test having no law of its own.
- **Whole-candidate review (2026-11-30):** first pass rejected, because the licence overwrite was never driven through
  the service on a real database. Fixed by the oracle case
  `Importing_a_second_licence_over_the_stored_one_leaves_one_row_with_the_imported_fields` (964cbabee). The second
  pass accepted it. Its one note asked for the falsifier evidence. The host re-ran it: with the service forced to
  always add, that case alone failed on SQLite and Postgres ("Failed: 2, Passed: 12, Total: 14"), and the file was
  restored.
- **S5 oracle review (2026-11-30), close before the candidate review:** F1 (design) L1/F47 claims several rows, but
  the licence parity test only ever stores one: drop F47 for the licence with its reason, or add an order-free
  membership check. F3 (design) L3/F55 (a field change) has no path on a store with only Add/Remove/Save: mark it
  not applicable with its reason. F2 (oracle) L4/F59 has no positive case in `LicensePortsArchUnitTest`: bind it to
  `OptionalFeaturePortsArchUnitTest`, which observes it.

**Lessons for the agents:**
- Keep each agent's turn count low: batch edits with a script, and batch test runs into one filtered call. Agents
  stop at 40 turns.
- `systemd-run` is blocked by the shell allowlist. Run architecture tests with `DOTNET_GCHeapHardLimit=0x300000000`,
  then `dotnet build-server shutdown`. Never run two heavy architecture runs at once.
- Approval freezes the bytes of the oracle and its supports. Give the crafter the list of consequential test edits up
  front, under the host decisions above.
- Commit each slice in two parts: the caller move, then the removal of the old repository (S2 review).
- When a craft is blocked by its oracle, park the craft on a local WIP branch with hooks on. Revise and re-approve the
  oracle on a clean tree, then bring the craft back with `git cherry-pick --no-commit`.
- In a worktree, exactly 2 Licensing tests fail because of the gitignored licence fixture.

## Resume here (updated 2026-11-30, after feature A)

**Feature A is done and pushed** (`f7e7cda0e`): S1–S5 crafted and reviewed, final refactor, whole-candidate review
accepted, EXAMINE accepted under the maintainer's waivers of E1–E6 (observation gaps), mutation 89.5 % over the
backend, finalize record in `docs/evolution/story-6735-s05h-a-small-table-ports/evolution.md`. Story #6735 stays
**Active** for feature B.

**Next, in order (feature B is on hold at the maintainer's word, 2026-11-30):**
1. Feature B (`story-6735-s05h-small-table-ports-b`), on the maintainer's go: B1 the refresh log and B3 the user
   profile and API-key permission; B2 terminology only once Epic 6474 feature C is on `origin/main`.
2. Then the rest of Epic 6507: S05b #6370 and S05c #6371 (both unblocked), S05e #6373 (after 6474 feature D),
   S05g #6375 last. Then Epic 6511, before production Epic 6455.

**Follow-ups found in feature A:** the S4 Feature-walk gap and the connection-condition law (deferred by the
maintainer); the four parity test classes run over the 34 s CI time budget (blackout 122 s).

**Lessons from feature A, for the agents:**
- A reviewer that runs the full suite itself may write an OR (`|`) filter, which selects the live tracker tests.
  Give every reviewer the host's full-gate result and forbid `|` filters.
- For an oracle case added after the craft, its RED is a falsifier probe: break the production line by hand, see
  the case fail on both providers, restore the file exactly, and keep the log.
- nwdes discharges a shared law case only through a Tested row that binds its exact key (`L1/F47`, not `L1`).
  Bind each case in the slice whose test observes it; the design cannot mark it not owed.
- EXAMINE in a fresh worktree needs `Scripts/examine/build-examine-commands` first. The examiner's test probes take
  minutes: tell it to run them from the checkout as background jobs. A behaviour-free move ends in observation gaps
  that only the maintainer can waive.

## Feature B start of DELIVER (2026-11-30)

Maintainer decision (2026-11-30): option 1. nwdes feature `story-6735-s05h-b-small-table-ports` runs now with two
slices, S1 = B1 (refresh-log store) and S2 = B3 (user-profile reader and API-key-permission store). B2 (terminology)
becomes its own one-slice feature once Epic 6474 feature C is on `origin/main`; the AFK run holds there.

- Rigor profile: `standard` for S1 and S2 (crafter, acceptance designer and architect on sonnet; reviewers and
  examiner on haiku), as agreed for the Story.
- UI sketch review: N/A, because neither slice changes anything a user sees (no screen, route, DTO or event).
- Re-check against Epic 6474 before S2: `ApiKeyService` and `ApiKeyServiceCreatesAllOrNothingTest` changed on
  2026-11-29; the S2 design keeps the all-or-nothing create by registering the store over the service's own context.

### Host decision during feature B S2 (2026-11-30): the seeder reads profiles through Access

`ApiKeyOwnerReconciliationSeeder` (in `Services.Implementation.Seeding`) asks for the new `IUserProfileReader`.
Moving the reader to Access `Contracts` does not avoid it, because the Access boundary rule covers both
`Application` and `Contracts`. The seeder is listed in `AccessModuleBoundariesArchUnitTest`'s
`OtherOutsideTypesReachingTheApplication`, with its reason, in the S2 craft commit. This follows the existing
entries for `FeatureListService` and `VoterIdentityResolver`. The list grows by one until the seeder moves into
Access itself, which is outside this Story. The P3 promise ("no user sees a change") stays a completion obligation,
observed at EXAMINE (E5), as the oracle review proposed.

## Resume here (updated 2026-11-30, after feature B)

**Feature B is done and pushed** (`e19613c63`): S1 (refresh log) and S2 (user profiles, API-key permissions)
crafted, reviewed, mutation-tested (87.10 %, 91.51 %), whole-candidate review accepted after one design revision,
EXAMINE accepted under the maintainer's waivers. Record: `docs/evolution/story-6735-s05h-b-small-table-ports/evolution.md`.
Story #6735 stays **Active** for B2.

**Next, in order:**
1. S05b #6370, once Epic 6474 feature B's finalize commit is on `origin/main` (not there at 16:00 on 2026-11-30).
2. B2 (terminology) as its own nwdes feature, once Epic 6474 feature C is on `origin/main`.
3. S05c #6371, S05e #6373 (after 6474 feature D), S05g #6375. Then Epic 6511, before production Epic 6455.

**Follow-ups found in feature B:** the 23 oracle summaries that start with internal ids (`L7/F175:`); the seeder
tests do not pin "no read or save when nothing to reconcile"; the parity classes still run over the CI time budget.

**Lessons from feature B:**
- nwdes approval hashes are taken over the worktree bytes. An oracle file left CRLF in the worktree (git stores LF)
  makes every later candidate close refuse `OracleChanged` with an empty `git diff`. Check with `file` before an
  approval close; fix with `git checkout -- <file>`.
- An acceptance row whose locator is a test the crafter edits (here `RefreshLogServiceTest`) goes stale at craft.
- A host decision that changes a test list (the seeder in the Access boundary list) belongs in the design (K6),
  not only in this file, or the candidate review rejects it.
- `refresh-answers-compare` defaults to a base from 2026-11-15. Give the examiner the feature's own range, or it
  attributes other features' changes to this one.

## Feature B2 start of DELIVER (2026-12-02, AFK)

Epic 6474 feature C is on `origin/main`, so B2 runs as its own one-slice nwdes feature,
`story-6735-s05h-b2-terminology-store`. Re-checked against feature C: it added a second caller of the terminology
table, `LevelTerminologyRows` (the level words kept in step with a level write), so the slice moves both callers onto
one `ITerminologyStore` and deletes `TerminologyRepository`.

- Rigor profile: `standard` (crafter, acceptance designer and architect on sonnet; reviewers and examiner on haiku),
  as agreed for the Story. Slice wrap-up refactor + review + mutation; push with CI watched (maintainer, 2026-12-02:
  push autonomously, rebase before a push if needed).
- UI sketch review: N/A, because nothing a user sees changes.
- DEVOPS: no platform risk; usage-data event N/A, because the move is behaviour-free for users.

## Story 6735 done (2026-12-02, AFK)

All three features are delivered and pushed to `main`: A (optional features, app settings, blackout stores,
OAuth credentials and the Feature type swap, licence), B (refresh log; user profiles and API-key permissions) and
B2 (Terminology, through `ITerminologyRows` and `ITerminologyStore`; `TerminologyRepository` deleted). None of
the eleven small tables is reached through a generic repository outside the composition root and the persistence
adapters, and `Architecture/SmallTablePorts` holds one rule per table. Records:
`docs/evolution/story-6735-s05h-a-small-table-ports/`, `docs/evolution/story-6735-s05h-b-small-table-ports/`,
`docs/evolution/story-6735-s05h-b2-terminology-store/`.

**Follow-ups to raise (none blocks the Story):**
- The small-table parity classes run over the 34 s per-class CI budget (BlackoutStores 126 s, the others 43 to
  48 s, now one more); one shared Postgres fixture across them would fix most of it.
- 23 oracle test summaries in feature B start with internal ids (`L7/F175:`); clean them on the next change.
- The seeder tests do not pin "no read or save when nothing to reconcile".

**Resume here (next session: new worktree, maybe another machine, all on `main`).** The maintainer holds after
this Story. Next, in order: Epic 6474 feature D; then the rest of Epic 6507, S05e #6373 and S05g #6375 (S05g also
looks at the four Forecasting files that still read Portfolios through `IPortfolioRepository`), and the Epic's
wrap-up; then Epic 6511, before production Epic 6455.
