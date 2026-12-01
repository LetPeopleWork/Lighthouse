# Feature: story-6371-s05c-unit-ports

Story #6371 · S05c Move the remaining Team and Portfolio repository callers onto the Unit ports · Epic #6507 (Narrow
persistence access: repositories by role). Absorbs S05d (ADO #6372, removed 2026-11-29).

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-15-s05c-team-ports.md`](../epic-6264-modular-monolith/slices/slice-15-s05c-team-ports.md), with its two
  "Update 2026-11-29" blocks (they win). Absorbed: [`slice-16-s05d-portfolio-ports.md`](../epic-6264-modular-monolith/slices/slice-16-s05d-portfolio-ports.md)
- Prior record: [`story-6370-s05b-verify-func-predicate-filtering`](../story-6370-s05b-verify-func-predicate-filtering/feature-delta.md)
  (delivered 2026-12-01; `GetByPredicate` and `Exists(condition)` now take an `Expression`)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)

DISCUSS: covered at Epic level (Epic 6264 Wave Decisions D-6264-3, D-6264-4; Epic 6474 DESIGN "Domain Model — Epic 6264 re-cut").
Waves start at DESIGN. Route: nwdes feature, host-led, 5 slices. Rigor to propose at DELIVER start: `standard`
(behaviour-free moves, no UI). Working size assessment: **M** (47 production files, 5 slices, about 90 unit-test files re-wired).

Mode: DESIGN, propose, AFK. Every engineering choice below takes the recommended option and is recorded as a decision.
Nothing here changes what a user sees. One finding (F1 below) is a pre-existing defect that the move would otherwise copy;
it is the only item that needs the maintainer.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (`S05a ==> S05b..S05f ==> S05g`) · Stories → S05c, S05d · Cross-Cutting Impact Checklist · KPI 4 (the
  `GetAllByPredicate` allow-list), KPI 12 (mutation) · Risks 2, 4, 6 · Improvement log.
- Epic 6474 DESIGN: S05c/S05d "collapse into `IUnitReader`/`IUnitStore` (slice 03)"; `ITeamUpdater`/`IPortfolioUpdater` "stay as
  facades with a caller ratchet; 6264 removes them" (Application — Epic 6264 re-cut, line 1309).
- ADR-163 (repository conventions; narrowed port for archived Deliveries is the model), ADR-268 (ratchet convention: inline
  lists compared both ways, never loosened), ADR-270 (glossary: Unit, Level, Team, Portfolio; Organisation set-up owns the units).
- `ARCHITECTURE.md` §6 (named reads, not ad-hoc predicates), §7 (concurrency tokens on Team and Portfolio; `SaveWithRetry` scope),
  §8 (persistence; S05b finding: conditions are `Expression`s).
- S05b outcome: the repository members take `Expression`, translate, and answer from stored rows. Decision on the Unit ports: D-3.

**Premise correction (the brief is out of date, measured today).** `IUnitReader` and `IUnitStore` **do not exist**. Epic 6474
feature A built `IUnitDirectory` (`Contracts`, one method, no consumer besides its registration), `IUnitLifecycle`, `IUnitSettings`
and `IUnitItemTypes` (`Application/Units`), which all still take `Team` and `Portfolio` entities and still sit on
`IRepository<Team>` and `IPortfolioRepository`. `ITeamUpdater`/`IPortfolioUpdater` have **no caller ratchet** (see E7). One entity
type for a unit is "target only" (ADR-270 glossary row Unit). So this Story **creates** the two ports; it does not move onto
existing ones. `IUnitRefresh.TriggerUpdate(UnitId)` (Work Items `Contracts`) does exist and is the target of the updater removal.

## Wave: DESIGN / [REF] DoR re-run (2026-12-01)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | 47 production files reach the Team and Portfolio tables through `IRepository<T>`: `IQueryable`, `Expression` and writes all open to every caller (E1, E2). |
| 2 Persona | PASS | `lighthouse-maintainer` plus CI; `@infrastructure`, job_id infrastructure-only. |
| 3 Domain examples | PASS | Real call sites in E3 to E5 (handler reads a Team by id; connection save reads units of a connection; controller deletes a connection). |
| 4 UAT | PASS (catalogue) | AC of the brief: grep finds no consumer; ports free of `IQueryable`/`Expression`/`Func`; S05a lists shrink; behaviour-free, mutation held. |
| 5 AC from UAT | PASS | Each AC maps to a ratchet test per slice and a final global guard (slices below). |
| 6 Right-sized | PASS with a flag | 5 slices, none over a day by file count (6, 11, 13, 12, 5 files); S3 and S4 are the largest (see Risks). |
| 7 Technical notes and cross-cutting | PASS | Answered below, no silent N/A. |
| 8 Dependencies | PASS | S05a #6369 and S05b #6370 Closed; Epic 6474 feature A delivered (`fa045eb95`), feature B delivered. Brief's "wait for slice 03" is satisfied. |
| 9 Outcome KPIs | PASS | KPI 4 (allow-list shrinks 12 to 9, E6); KPI 12 mutation per slice. |

## Wave: DESIGN / [REF] Baseline re-count (old → new, 2026-12-01)

Method: a Python script (`scratchpad/s05c_count.py`) over `Lighthouse.Backend/Lighthouse.Backend/**/*.cs` without `Migrations`,
`bin`, `obj`. It finds a file naming the type, resolves the variable names by their declaration (`<Type> name`, and
`name = x.GetRequiredService<Type>`), then counts `name.Member(`. Lexical (`noisy` grade); `code-fact` was not used.
Limits: it misses a member reached through a helper that takes the repository (counted as 0 members for those files), a delegate,
or reflection. The IL-based ratchets in the slices are the exact check; these numbers are the plan's sizing.

| Measure | Brief / catalogue | Today |
|---|---|---|
| Production files naming `IRepository<Team>` | "~37 injections" | **40** files = 39 consumers + `Program.cs` |
| Production files naming `IRepository<Portfolio>` | "~35 injections" | **31** files = 29 consumers + `Program.cs` + `IPortfolioRepository.cs` (its declaration) |
| Union (consumers only) | — | **47** files (22 name both). By area: API 16 (one of them, `WorkTrackingSystemConnectionController`, moves in S1), Flow metrics 11, Organisation set-up 5, Services 4, Work Items 3, Reports 3, Refinement 2, Platform 2, Promises 1 |
| Production files naming `ITeamUpdater` | — | 8: 4 callers (`DemoController`, `TeamsController`, `UnitSettingsService`, `ConnectionFetchShapeChangedUpdateTriggerHandler`), `WorkItemsModule` and `Program.cs` (registration), `TeamUpdater`, `ITeamUpdater.cs` |
| Production files naming `IPortfolioUpdater` | — | 9: 5 callers (`DemoController`, `PortfoliosController`, `UnitSettingsService`, `ConnectionFetchShapeChangedUpdateTriggerHandler`, `TeamDeletedForecastRetriggerHandler`), the same 2 registrations, `PortfolioUpdater`, `IPortfolioUpdater.cs`. Union of caller files: **6** |
| Members used on the updaters | — | `TriggerUpdate(int id)` only (4 + 5 uses). `IUnitRefresh.TriggerUpdate(UnitId)` is the same effect: `UnitUpdater.TriggerUpdate` calls `StepsOf(role).TriggerUpdate(number)` on the same `TeamUpdater`/`PortfolioUpdater` (they implement `IUnitRefreshSteps`) |
| Test files naming `IRepository<Team>` / `IRepository<Portfolio>` / `ITeamUpdater` / `IPortfolioUpdater` | — | 178 / 126 / 32 / 29 (union with `IPortfolioRepository`: **220** files). Of these, files that build a consumer on a `Mock<IRepository<Team>>`: 54, on `Mock<IRepository<Portfolio>>`: 37, on `Mock<IPortfolioRepository>`: 13, on a mocked updater: 10. **113** files only resolve `IRepository<Team>` from the container to seed a database: they do not change (the composition root keeps the registration) |
| `GetAllByPredicate` allow-list (S05a, `RepositoryLeakRatchetArchUnitTest`) | 13 (catalogue) | **12** entries in the test (`Has.Length.EqualTo(12)`); §6 of `ARCHITECTURE.md` says 13: a stale number, fixed at finalize. Entries that leave: `ConnectionSaveService`, `WorkTrackingSystemConnectionUsage`, `ReportOwnerLookup` (their query moves into the adapter under `Modules/*/Adapters/Persistence/`, which the ratchet exempts) → **9** |
| `ApiTypesThatDependOnARepository` (S05a) | 22 | 22. Several types depend on other repositories too (Deliveries, Features, connections), so only the types that depend on no other repository leave; the exact number is what the S4 oracle measures, not estimated here |
| Members of `IRepository<T>` the consumers use (lexical lower bound, files) | — | Team: `GetById` 18, `GetAll` 9, `Exists` 3 (2 by id, 1 by condition), `GetAllByPredicate` 3, `Save` 3, `Add` 2, `ApplyConcurrencyTokenForEdit` 1, `Remove` 1. Portfolio: `GetById` 15, `GetAll` 7, `Exists` 2, `GetAllByPredicate` 3, `Save` 1, `Add` 1, `Remove` 1 (`ApplyConcurrencyTokenForEdit` on a Portfolio goes through `IPortfolioRepository` in `PortfolioController`) |
| `IPortfolioRepository` consumers (it extends `IRepository<Portfolio>`) | "plus the existing" | 12 production consumers. 4 of them (`ForecastUpdater`, three Forecasting handlers) use **only its own named reads** (`TeamIdsOf`, `OneWithoutForecasts`, `AllIds`, `GetPortfolioIdsForTeam`) |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, responses, UI pixels and topologies unchanged. Same rows, same order, same tracked or untracked state for every caller. The one exception is F1, held for the maintainer.
- [ ] **Ratchets in the same change**: each slice adds its oracle (an arch test that fails while a listed consumer still injects the old port) and takes its entries off the S05a lists in the same commit. Lists only shrink.
- [ ] **Moves separate from edits**: in every slice, one commit adds port members and adapters (new code), a second commit moves consumers (change of injected type and call names only), a third commit tidies. No behaviour edit rides along.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code**, per slice (5 slices, multi-module): see "Mutation plan".
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` §4 row (Organisation set-up), §6 (allow-list number), §7 (store keeps the token), §8; ADR-270 Decision 1 row and ratchet list. At S5.
- [ ] **No user-facing release notes.**
- [ ] **Terminology**: names follow ADR-270's glossary (Unit, Team, Portfolio). No new glossary word (D-1).
- [ ] **Cross-cutting re-check**: answered below with no silent N/A.
- [ ] **Improve the tests you touch**: every touched test class on `HostUsersStillToMove` moves its rows to the port or unit level where cheap, and the line leaves the list (D-9).
- [ ] **Full gates once per slice before push**: `dotnet build`, filtered `dotnet test` (the live-connector categories excluded), `pnpm test` only if a frontend file changed (none planned).
- [ ] **ADR number from `origin/main`** at write time, if an ADR is added (none planned, D-10).

## Wave: DESIGN / [REF] Context-map placement (2026-12-01)

- **Contexts touched**: Organisation set-up owns the two new ports and their adapters (it owns the units, ADR-270 Decision 1).
  Consumers sit in Flow metrics, Reports, Refinement, Promises, Work Items, Platform (demo data, update queue naming) and the
  driving adapters in `API`. No context boundary changes; the edge "Organisation set-up → every other context" stays an open host
  and now goes through `Contracts` for unit reads and writes (before: the kernel `Team`/`Portfolio` repositories).
- **New terms**: none. `IUnitReader`/`IUnitStore` are code names. They use the glossary's Unit, Team, Portfolio, Level.
- **Domain events**: publishes none, reacts to none differently. `UnitCreated`/`UnitDeleted` keep their single publisher
  (`UnitLifecycleService`).
- **UI surface**: none.
- **ADR-270 / `ARCHITECTURE.md` edits**: yes, at S5 (see the SSOT list below). "Target only" marks: the one-entity-type Unit stays target.
- **Improvement backlog check**: this Story is itself an improvement item under #6507, not a new feature Epic: N/A, stated.

## Wave: DESIGN / [REF] Evidence from the design-time measurements (2026-12-01, ROOT = this worktree)

All by reading source; nothing was compiled or run (the host owns test runs). Marked `read` accordingly.

| # | Finding | Consequence |
|---|---|---|
| E1 | `IRepository<T>` exposes 13 members, among them `GetAllByPredicate` (returns `IQueryable<T>`) and the two `Expression` members (`Services/Interfaces/Repositories/IRepository.cs`). `IPortfolioRepository : IRepository<Portfolio>` adds 7 named reads and **inherits all 13**. (read) | A consumer of `IPortfolioRepository` can still call every inherited member. The guard must treat a call to an inherited member as a dependency (D-5), or 4 files would look clean and not be. |
| E2 | `ConnectionSaveService.TeamsAsStoredOn` composes `GetAllByPredicate(...).AsNoTracking().Include(...AdditionalFieldDefinitions)` in the caller (lines 321–328). (read) | The `IQueryable` leaks into Organisation set-up. The port member returns a **materialised, untracked** list with those includes, so the composition moves into the adapter (D-4). |
| E3 | `WorkTrackingSystemConnectionUsage` runs `GetAllByPredicate(_ => true).GroupBy(...).Select(...)` (a SQL count per connection) and reads whole unit rows "in memory" for the follower groups. (read) | Two different needs: counts by connection (stay a column-level query) and bare unit rows. Two members, not one `GetAll` (D-4): `GetAll()` carries the connection includes and would read more. |
| E4 | `RefreshLogService` calls `GetAll().Select(t => t.Id)` and `ReportOwnerLookup.All` calls `GetAllByPredicate(_ => true).Select(new {Id, Name, DoneItemsCutoffDays})`; both are projections EF turns into a column read. (read) | A port that returned entities (`AllTeams()`) would make these read every Team graph: a cost regression with identical output. They get id and summary members (D-4). Self-falsification #3. |
| E5 | `UnitLifecycleService.RemoveAndSave<TUnit>` and `UnitSettingsService.Saved<TUnit>` are generic over `IRepository<TUnit>`; `UnitUpdater.UnitsOf`, `OverTimeFillTarget`, `TeamUpdater` and `PortfolioUpdater` resolve `IRepository<Team>` from a `serviceProvider` scope. (read) | A text grep for `IRepository<Team>` misses the generic ones; the IL scan sees only the closed generic instances. The generic helpers are replaced by `UnitId`-dispatching members, which removes the hole (self-falsification #4). |
| E6 | The S05a ratchet treats a type in `Modules/<m>/Adapters/Persistence/` as a repository (`RepositoryRecognition.IsRepository`) and exempts its own source files from the `GetAllByPredicate` rule (`IsInRepositoriesFolder`). Contracts named `IUnit…Reader/Store` are not matched by `RepositoryContractName` (`I\w*Repository`). (read) | The adapters sit in `Modules/OrganisationSetup/Adapters/Persistence/`; the ports sit in `Contracts`; consumers of the ports are not "repository dependents". |
| E7 | **No caller ratchet exists for `ITeamUpdater`/`IPortfolioUpdater`.** `grep` over `Tests/Architecture` finds the updater *classes* in membership and boundary lists (`PlatformLaneMembership`, `OrganisationSetupMembership`, five `*ModuleBoundariesArchUnitTest`, `WriteBackMembership`, `PlatformLaneUnitTestPlacementTest`) and the interface names only in `PlatformLaneMembership` (lines 302–303). (read) | The updater removal is oracled by a new test (S5) and edits those lists. The classes stay (they are the `IUnitRefreshSteps` implementations); only the two interfaces go. |
| E8 | `TeamRepository.Remove(int)` also removes the Team's `FeatureWork` rows; `PortfolioRepository.Remove` has its own override. `TeamRepository.GetAll/GetById` include the connection, its options, field definitions and write-back mappings. (read) | The adapter delegates to these members unchanged: no behaviour is re-implemented in the adapter. |
| E9 | `RepositoryBase.Save()` is a `SaveChangesAsync` on the scoped `LighthouseAppContext`, shared by every repository of the scope; `ApplyConcurrencyTokenForEdit` delegates to the context (`RepositoryBase.cs:30–33`, `ARCHITECTURE.md` §7). (read) | `IUnitStore.SaveChanges()` and `.ApplyConcurrencyTokenForEdit(...)` are one-line delegations; the token advances only on the human-edit path exactly as today (D-6). |
| E10 | `IUnitDirectory` has one method, one implementation over the two repositories, and **no consumer** (only `OrganisationSetupModule` registers it). (read) | Left in place; its implementation moves onto `IUnitReader` in S1. Removing it is not this Story (D-8). |
| E11 | **F1, a pre-existing defect.** `WorkTrackingSystemConnectionController.DeleteWorkTrackingSystemConnectionAsync` asks `teamRepository.Exists(t => t.WorkTrackingSystemConnectionId == id)`. `Exists(condition)` is `GetByPredicate(...) != null`, and `GetByPredicate` is `SingleOrDefault(predicate)` (`RepositoryBase.cs:41–44`, `:56–59`; neither `TeamRepository` nor `PortfolioRepository` overrides it). With two or more Teams (or two Portfolios) on the connection, `SingleOrDefault` throws `InvalidOperationException`, so the delete answers a server error where it should answer the documented 409 "currently used by one or more teams or portfolios". With exactly one it answers 409. The tests mock `Exists`, so none sees it. (read; not executed) | A port member `AnyOnConnection` would copy the throw if it reused `Exists(condition)`. See open question OQ-1 and D-7. |
| E12 | Provider-test precedent from S05b: `RepositoryConditionLookupOnBothProvidersTests`, `FeatureListParityOnPostgresTests`, `FeaturesWithReferenceIdsRelationalTest` (SQLite in memory, statement interceptor). (S05b record E12) | Adapter tests for connection lookups reuse the SQLite-in-memory shape; Postgres parity is not needed because the adapter adds no SQL of its own (it calls the existing members). |

## Wave: DESIGN / [REF] Decisions

| # | Decision | Reason, alternatives rejected |
|---|---|---|
| D-1 | **Two new ports in Organisation set-up `Contracts`: `IUnitReader` and `IUnitStore`.** Adapters `UnitReader` and `UnitStore` in `Modules/OrganisationSetup/Adapters/Persistence/`, scoped, registered in `OrganisationSetupModule`. Members are typed by role where the consumer needs the entity (`FindTeam`, `FindPortfolio`) and take a `UnitId` where it does not (`Exists`, `NameOf`, `Remove`): `UnitId` carries the level, so a Team id and a Portfolio id (or a Feature id) can never be confused (the id-collision note). Sync, because the repository members are sync and the callers are sync. | The brief and Epic 6474 name exactly this pair. Rejected: **per-role pairs** (`ITeamReader`/`IPortfolioReader`, the original S05c/S05d): built only to be merged, and the Unit is the glossary word. Rejected: **making the port async** to match `IUnitDirectory`: it would change 47 call chains for no gain in a behaviour-free move. Rejected: **one generic `IUnitRepository<T>`**: a renamed `IRepository<T>`. Contracts, not Application: units are read and written from six other contexts. |
| D-2 | **The port grows by consumer need, per slice.** S1 creates the ports with only the members the Organisation set-up group needs; each later slice adds the members its group needs and no others. | Avoids a speculative fat port. The member names below are the target; each slice's oracle fixes the ones it uses. Rejected: designing all members up front (guesses, and a changed port rewrites the earlier oracle). |
| D-3 | **S05b check on the Unit ports: no `IQueryable`, `Expression`, `Func`, `Action` or `IEnumerable`-over-a-query in any public signature; a test pins it (S1 oracle).** Condition lookups live inside the adapter and call the S05b `Expression` members, so they translate to a `WHERE`. `AnyOnConnection` and `…OnConnection` are named members, not predicates. Nothing else is needed from S05b: the ports take no condition. | The brief asks whether the Unit ports are checked for it. A port that takes a condition would re-open the predicate question; a named member cannot. |
| D-4 | **Target members, by the consumers' needs** (table "Consumer groups"): `FindTeam(int)`, `FindPortfolio(int)` (tracked, as `GetById`); `AllTeams()`, `AllPortfolios()` (`GetAll().ToList()`); `TeamIds()`, `PortfolioIds()` (id projection, S05b's `AllIds` shape); `Exists(UnitId)`; `NameOf(UnitId)` (name projection); `Summaries()` (id, name, `DoneItemsCutoffDays` projection); `TeamsStoredOnConnection(int)`, `PortfoliosStoredOnConnection(int)` (untracked, with the connection's `AdditionalFieldDefinitions`, materialised: E2); `AnyOnConnection(int)`; `TeamCountsByConnection()`, `PortfolioCountsByConnection()` (column-level group count: E3); `AllUnits()` (bare rows of both levels, no included graph: E3). `IUnitStore`: `Add(Team)`, `Add(Portfolio)`, `Remove(UnitId)`, `SaveChanges()`, `ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity, Guid)`. | Each member is a delegation to a repository member that exists today (E8, E9), with the loading shape the caller had (E3, E4). Rejected: one `AllTeams()` for every list consumer (cost regression, E4). |
| D-5 | **The port rule is "no production type reads or writes a Team or a Portfolio through `IRepository<Team>`, `IRepository<Portfolio>`, `TeamRepository` or `PortfolioRepository`, including through an inherited member of `IPortfolioRepository`", not "no type names `IPortfolioRepository`".** The four Forecasting files that use only `IPortfolioRepository`'s own named reads (`TeamIdsOf`, `OneWithoutForecasts`, `AllIds`, `GetPortfolioIdsForTeam`) stay as they are: they already use a narrowed read port (ADR-163's shape). Allowed holders: `Program.cs`, the repositories folder, and the two adapters. | The AC speaks of `IRepository<Portfolio>`; `IPortfolioRepository` *is* one, so only the inherited calls count. Folding the four files in would add portfolio-graph reads (`OneWithoutForecasts`, `TeamIdsOf`) to a port about units, which is a Forecasting read concern (candidate follow-up, OQ-2). The IL scan must see an inherited call as a dependency; the S1 oracle includes a fixture for it (self-falsification #5). |
| D-6 | **Concurrency and save scope are kept by delegation, not re-implemented.** `UnitStore.ApplyConcurrencyTokenForEdit` calls the same repository member; the token still advances only on the human-edit path (TeamController, PortfolioController), never on system saves; `SaveWithRetry` in `LighthouseAppContext` is untouched; `UnitStore.SaveChanges()` is the scoped context's save, as `Save()` is today. A queued delete resolves `IUnitStore` from the queue's own scope, as it resolves the repository today. Team and Portfolio ids are numbers per level; the ports key by `UnitId`, and no adapter or consumer adds a cache keyed by a bare id. | ARCHITECTURE.md §7; E9. Rejected: moving token handling into a domain method (a behaviour change). |
| D-7 | **`AnyOnConnection` is implemented as an existence query (`Any`), and the controller's delete check uses it.** This is the one place where a move cannot be exact (E11/F1): copying `Exists(condition)` would copy a throw. It ships as **its own commit with its own test** (two Teams on one connection → 409), separate from the move, announced here. If the maintainer prefers a strictly identical move, flip the commit out and the member keeps `Exists(condition)` (OQ-1). | A port member named "any" that throws on two rows is a trap for the next caller. The change is on an error path (500 → the documented 409). Authority: this is a pre-existing defect found by the move; per `delivery:trustworthy-baseline-and-repair-scope` it needs the maintainer's yes; until then the recommendation stands as the default. |
| D-8 | **`IUnitDirectory` stays** and is re-implemented over `IUnitReader` in S1 (no behaviour change). Not removed: it has a Contracts address the Epic 6474 design named, and removal is not in the brief. | E10. Note for the maintainer: it has no consumer today. |
| D-9 | **Improve the tests you touch.** A touched unit-test class swaps its `Mock<IRepository<Team|Portfolio>>` for a `Mock<IUnitReader>` (or `IUnitStore`), and any touched row of `HostUsersStillToMove` moves to the port (`ServicePortHarness`) or unit level in the same commit, taking its line off the list. Container-seeding uses (113 files) are left alone. | Skill rule 7. `TeamDeleteSerialisationTests`, `PortfolioDeleteSerialisationTests` and the 10 mocked-updater classes are the ones S5 touches. |
| D-10 | **No new ADR.** The decisions are Story-scale, recorded here and in the `ARCHITECTURE.md`/ADR-270 edits. | If the maintainer wants the ports recorded as an ADR (the S05g generalisation), it is S05g's job. |
| D-11 | **Updater removal: callers move to `IUnitRefresh.TriggerUpdate(UnitId)`; `ITeamUpdater` and `IPortfolioUpdater` are deleted; `TeamUpdater` and `PortfolioUpdater` stay as the `IUnitRefreshSteps` implementations and are registered by their class.** `UnitSettingsService` keeps using `IUnitSettings.RequestRefresh`'s own path; its two updater fields become one `IUnitRefresh`. | E7, measured effect equality (re-count table). Rejected: keeping a facade with a ratchet (that is the state Epic 6474 left). |
| D-12 | **Paradigm: object-oriented, ports and adapters** (project authority, CLAUDE.md). Adapters are classes holding the repositories; ports are interfaces; decisions about one unit's data stay on `Team`/`Portfolio`/`WorkTrackingSystemOptionsOwner`; no decision moves into the adapter. | `construction:design-paradigm-projection`: settled `object_oriented`. |

### Consumer groups (target port member per group)

| Group | Files (production) | Target member(s) | Notes |
|---|---|---|---|
| G1 Organisation set-up | `ConnectionSaveService`, `WorkTrackingSystemConnectionUsage`, `UnitDirectory`, `UnitLifecycleService`, `UnitSettingsService`; plus `API/WorkTrackingSystemConnectionController` | `TeamsStoredOnConnection`, `PortfoliosStoredOnConnection`, `TeamCountsByConnection`, `PortfolioCountsByConnection`, `AllUnits`, `AllTeams`, `AllPortfolios` (directory), `FindTeam`, `FindPortfolio`, `Exists(UnitId)`, `Add`, `Remove(UnitId)`, `SaveChanges`, `AnyOnConnection` | Generic helpers (`Saved<TUnit>`, `RemoveAndSave<TUnit>`) become `UnitId`-dispatching; keeps `IPortfolioRepository.GetPortfolioIdsForTeam` use (named read, D-5). |
| G2 Flow metrics | `OverTimeFillTarget`, `WithinSleOverTimeSeriesQuery`, `BlackoutConfigurationChangedMetricsInvalidationHandler`, `BlockedCountSnapshotRecordingHandler`, `DemoBlockedHistoryBackfillHandler`, `DemoPercentilesBackfillHandler`, `PercentilesOverTimeRecordingHandler`, `PortfolioFeaturesRefreshedMetricsInvalidationHandler`, `ProcessBehaviorRecordingHandler`, `TeamDataRefreshedTeamMetricsUpdateHandler`, `WithinSleRecordingHandler` (11) | `FindTeam`, `FindPortfolio`, `TeamIds`/`PortfolioIds` (blackout handler) | Read-only; `OverTimeFillTarget` resolves from a scope: it resolves `IUnitReader`. Over-time caches stay keyed by (owner type, id). |
| G3 Other readers | `ReportOwnerLookup`, `TeamReportMetricSeries`, `PortfolioReportMetricSeries`, `RefinementViewQuery`, `SizingLogCommands`, `DeliveryForecastPublishingHandler`, `UpdateTaskNaming`, `DemoDataService`, `FeatureListOwners`, `CategoryListNormalisationSeeder`, `DeliveriesController`, `DeliveryRulesController`, `DeliverySourcesController` (13) | `FindTeam`, `FindPortfolio`, `Summaries`, `NameOf`, `Exists(UnitId)`, `AllTeams`, `AllPortfolios`; `DemoDataService` also `Add`, `Remove`, `SaveChanges` | `UpdateTaskNaming` and `DemoDataService` are Platform-lane edges listed in R-PL4 (`TheLanesEdgesIntoServices`): the edge moves from the repository port to `OrganisationSetup.Contracts`, so that inline list shrinks. |
| G4 API driving adapters | `TeamController`, `TeamsController`, `PortfolioController`, `PortfoliosController`, `DemoController`, `ForecastController`, `ForecastRealityCheckController`, `SuggestionsController`, `TeamMetricsController`, `PortfolioMetricsController`, `TeamFeatureSizeMetricsController`, `API/Helpers/PortfolioExtensions`, `API/APIHelpers` (12; `WorkTrackingSystemConnectionController` is in G1) | `FindTeam`, `FindPortfolio`, `AllTeams`, `AllPortfolios`, `Exists(UnitId)`, `IUnitStore.ApplyConcurrencyTokenForEdit` | The generic `GetEntityByIdAnExecuteAction<T>(IRepository<T>…)` stays for other entity types; Team and Portfolio call sites move to variants over `IUnitReader` (about 85 call sites in the two metrics controllers: one token each, mechanical). Four controllers inject an unused `IRepository<Team>` (read, 0 members): the parameter is deleted. |
| G5 Refresh pipeline and updater facades | `UnitUpdater`, `RefreshLogService`, `WorkItemService`, `TeamUpdater`, `PortfolioUpdater`; updater callers `ConnectionFetchShapeChangedUpdateTriggerHandler`, `TeamDeletedForecastRetriggerHandler`, `DemoController`, `TeamsController`, `PortfoliosController`, `UnitSettingsService` (the last four already edited in G1/G4: only the updater line changes); `WorkItemsModule`, `Program.cs` (registration); `ITeamUpdater.cs`, `IPortfolioUpdater.cs` (deleted) | `FindTeam`, `FindPortfolio`, `AllTeams`, `AllPortfolios`, `TeamIds`, `PortfolioIds`, `SaveChanges`; `IUnitRefresh.TriggerUpdate(UnitId)` | `WorkItemService.Save` is a unit-of-work save in disguise (note for S05g). |

## Wave: DESIGN / [REF] Slices

One nwdes feature, 5 slices, one consumer group each, in this order (each independently shippable and green; the ports exist from S1).
Oracle files are new `Architecture` tests: one file per slice (a shared oracle file would go stale at each approval).
Support `Architecture/UnitRepositoryRecognition.cs` is written once, in S1, complete: it answers "does this type depend on
`IRepository<Team>`/`IRepository<Portfolio>`/`TeamRepository`/`PortfolioRepository`, counting an inherited-member call". It reuses
`IlDependencies.DependentsIn` (Mono.Cecil), or extends it if that scan does not see an inherited call (acceptance-designer's call).

Test commands share one prefix, `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "<one term>"`
(from the checkout root; a single `FullyQualifiedName~` term, no OR, never a bare `TestCategory=Integration`). `<arch>` below is
`Lighthouse.Backend.Tests.Architecture`.

| Id | Delivers (plain words) | Production targets (files) | Oracle (RED before: the consumer still injects the old port) | Existing GREEN proof |
|---|---|---|---|---|
| S1 | The two ports exist and Organisation set-up and the connection delete check use them. | CREATE_NEW `Modules/OrganisationSetup/Contracts/IUnitReader.cs`, `…/Contracts/IUnitStore.cs`, `…/Adapters/Persistence/UnitReader.cs`, `…/Adapters/Persistence/UnitStore.cs`. EXTEND `…/Application/Connections/ConnectionSaveService.cs`, `…/Application/Connections/WorkTrackingSystemConnectionUsage.cs`, `…/Application/Units/UnitDirectory.cs`, `…/Application/Units/UnitLifecycleService.cs`, `…/Application/Units/UnitSettingsService.cs`, `…/OrganisationSetupModule.cs`, `API/WorkTrackingSystemConnectionController.cs`. Edits (moves of list entries): `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` (3 entries leave the allow-list, 12→9). | `<arch>.OrganisationSetupReadsUnitsThroughThePortsArchUnitTest` (no Organisation set-up `Application` type and not `WorkTrackingSystemConnectionController` depends on a unit repository; both ports exist with no `IQueryable`/`Expression`/`Func`/`Action` in a public signature; fixture: an inherited-member call counts). Adapter tests `Tests.Modules.OrganisationSetup.Adapters.Persistence.UnitReaderTest` and `…UnitStoreTest` (SQLite in memory: each member returns what the repository member returns, same rows, order and tracked state; seeded Team 7 and Portfolio 7 and a Feature 7 prove `UnitId` keeps them apart). F1 regression (if OQ-1 = fix): `Tests.API.WorkTrackingSystemConnectionControllerTest` row "two Teams on the connection → 409" is RED on today's code with the real repository only if it runs through the adapter, so the row sits on `UnitReaderTest.AnyOnConnection` (two Teams → true) | `Tests.Modules.OrganisationSetup.Application` (ConnectionSaveServiceTest, WorkTrackingSystemConnectionUsageTest, UnitDirectoryTest, UnitLifecycleServiceTest, UnitSettingsServiceTest), `Tests.API.WorkTrackingSystemConnectionControllerTest`, `Tests.Acceptance.OneStructure`, `Tests.API.Integration.TeamDeleteSerialisationTests`, `…PortfolioDeleteSerialisationTests`, `…ConfigureOncePerConnection`, `…ConnectionFieldChange`, whole `<arch>` namespace |
| S2 | Flow metrics reads Teams and Portfolios through the reader. | EXTEND the 11 files of G2 (paths under `Modules/FlowMetrics/Application/`: `OverTimeFillTarget.cs`, `WithinSleOverTimeSeriesQuery.cs`, `Policies/BlackoutConfigurationChangedMetricsInvalidationHandler.cs`, `Policies/BlockedCountSnapshotRecordingHandler.cs`, `Policies/DemoBlockedHistoryBackfillHandler.cs`, `Policies/DemoPercentilesBackfillHandler.cs`, `Policies/PercentilesOverTimeRecordingHandler.cs`, `Policies/PortfolioFeaturesRefreshedMetricsInvalidationHandler.cs`, `Policies/ProcessBehaviorRecordingHandler.cs`, `Policies/TeamDataRefreshedTeamMetricsUpdateHandler.cs`, `Policies/WithinSleRecordingHandler.cs`); `IUnitReader.cs`/`UnitReader.cs` gain `TeamIds`/`PortfolioIds` if not in S1. | `<arch>.FlowMetricsReadsUnitsThroughThePortsArchUnitTest` (no `…FlowMetrics` type depends on a unit repository) | `Tests.Modules.FlowMetrics` (the eleven handler/query test classes), `Tests.Acceptance.OneStructure.NumbersStayTheSameTest`, whole `<arch>` |
| S3 | Reports, Refinement, Promises, demo data, update-queue naming, list owners, seeders and the Delivery controllers read units through the reader. | EXTEND the 13 files of G3 (`Modules/Reports/Application/ReportOwnerLookup.cs`, `…/TeamReportMetricSeries.cs`, `…/PortfolioReportMetricSeries.cs`; `Modules/Refinement/Application/RefinementViewQuery.cs`, `…/SizingLogCommands.cs`; `Modules/Promises/Application/Policies/DeliveryForecastPublishingHandler.cs`; `Platform/UpdateQueue/UpdateTaskNaming.cs`; `Platform/DemoData/DemoDataService.cs`; `Services/Implementation/FeatureListOwners.cs`; `Services/Implementation/Seeding/CategoryListNormalisationSeeder.cs`; `API/DeliveriesController.cs`, `API/DeliveryRulesController.cs`, `API/DeliverySourcesController.cs`); `Tests/Architecture/PlatformLaneBoundariesArchUnitTest.cs` (`TheLanesEdgesIntoServices` entries for the two Platform types move/leave, shrink only). | `<arch>.OtherModulesReadUnitsThroughThePortsArchUnitTest` (Reports, Refinement, Promises, the two Platform types, `FeatureListOwners`, the seeder and the three Delivery controllers do not depend on a unit repository) | `Tests.Modules.Reports`, `Tests.Modules.Refinement`, `Tests.Modules.Promises`, `Tests.Platform.DemoData.DemoDataServiceTest`, `Tests.Services.Implementation.Seeding.CategoryListNormalisationSeederTests`, `Tests.API.DeliveriesControllerTest`, `…DeliveryRulesControllerTest`, `…DeliverySourcesControllerTest`, whole `<arch>` |
| S4 | The Team, Portfolio and metrics controllers use the reader and the store. | EXTEND the 12 files of G4 (`API/TeamController.cs`, `TeamsController.cs`, `PortfolioController.cs`, `PortfoliosController.cs`, `DemoController.cs`, `ForecastController.cs`, `ForecastRealityCheckController.cs`, `SuggestionsController.cs`, `TeamMetricsController.cs`, `PortfolioMetricsController.cs`, `TeamFeatureSizeMetricsController.cs`, `API/Helpers/PortfolioExtensions.cs`, `API/APIHelpers.cs`); `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` (`ApiTypesThatDependOnARepository` entries of types that depend on no other repository leave; exact set measured by the oracle). | `<arch>.ApiReadsUnitsThroughThePortsArchUnitTest` (no `API` type depends on a unit repository) | `Tests.API.TeamControllerTest`, `…PortfolioControllerTest`, `…ForecastControllerTest`, `…SuggestionsControllerTest`, `…TeamMetricsControllerTest`, `…PortfolioMetricsControllerTests`, `Tests.API.Integration` classes of the touched controllers (run per class, below), whole `<arch>` |
| S5 | Refresh pipeline reads through the reader; the two updater facades are gone; one guard keeps it so. | EXTEND `Modules/WorkItems/Adapters/Background/UnitUpdater.cs`, `Modules/WorkItems/Application/RefreshLogService.cs`, `Modules/WorkItems/Application/WorkItemService.cs`, `Services/Implementation/BackgroundServices/Update/TeamUpdater.cs`, `…/PortfolioUpdater.cs`, `Modules/WorkItems/Application/Policies/ConnectionFetchShapeChangedUpdateTriggerHandler.cs`, `Modules/Forecasting/Application/Policies/TeamDeletedForecastRetriggerHandler.cs`, `Modules/OrganisationSetup/Application/Units/UnitSettingsService.cs`, `API/DemoController.cs`, `API/TeamsController.cs`, `API/PortfoliosController.cs`, `Modules/WorkItems/WorkItemsModule.cs`, `Program.cs`. DELETE `Services/Interfaces/Update/ITeamUpdater.cs`, `…/IPortfolioUpdater.cs`. Edits to inline lists: `Tests/Architecture/PlatformLaneMembership.cs` (lines naming the two interfaces), `ARCHITECTURE.md`, `docs/product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md`. | `<arch>.NoOneReachesTheUnitTablesExceptThePortsArchUnitTest` (global: only `Program`, the repositories folder and the two adapters depend on a unit repository, repeated for the whole production assembly; no type named `ITeamUpdater` or `IPortfolioUpdater` exists; no production type except `UnitUpdater` calls `TriggerUpdate` on a refresh-steps type) | `Tests.Modules.WorkItems`, `Tests.Services.Implementation.BackgroundServices.Update`, `Tests.Modules.Forecasting.Application.Policies.TeamDeletedForecastRetriggerHandlerTest`, `Tests.Modules.WorkItems.Application.Policies.ConnectionFetchShapeChangedUpdateTriggerHandlerTest`, `Tests.Acceptance.OneStructure`, `Tests.Modules.OrganisationSetup.Application.Units`, whole `<arch>` |

Literal argv per slice (all with prefix above; one command per row of a list, run serially):

- S1: `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OrganisationSetupReadsUnitsThroughThePortsArchUnitTest"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.WorkTrackingSystemConnectionControllerTest"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.OneStructure"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"`.
- S2: `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.FlowMetricsReadsUnitsThroughThePortsArchUnitTest"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.FlowMetrics"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture"`.
- S3: `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OtherModulesReadUnitsThroughThePortsArchUnitTest"`; `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Modules.Reports"`; `…Tests.Modules.Refinement`; `…Tests.Modules.Promises`; `…Tests.Platform`; `…Tests.Services.Implementation.Seeding`; `…Tests.API.DeliveriesControllerTest`; `…Tests.API.DeliveryRulesControllerTest`; `…Tests.API.DeliverySourcesControllerTest`; `…Tests.Architecture`.
- S4: `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.ApiReadsUnitsThroughThePortsArchUnitTest"`; one `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.API.<Controller>Test"` per touched controller test class (`TeamControllerTest`, `PortfolioControllerTest`, `ForecastControllerTest`, `SuggestionsControllerTest`, `TeamMetricsControllerTest`, `PortfolioMetricsControllerTests`); `…Tests.Architecture`.
- S5: `--filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.NoOneReachesTheUnitTablesExceptThePortsArchUnitTest"`; `…Tests.Modules.WorkItems`; `…Tests.Services.Implementation.BackgroundServices.Update`; `…Tests.Modules.Forecasting.Application.Policies`; `…Tests.Acceptance.OneStructure`; `…Tests.Architecture`.
- Before every push (host-owned, not a slice step): `dotnet build` and `dotnet test --filter "TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"`.

Slice-level notes. **Every slice commits in three steps** (D-moves): (1) add port members and adapter code with their adapter tests, (2) move the group's consumers and rewire their unit tests (`Mock<IRepository<Team>>` → `Mock<IUnitReader>`), (3) tidy; the ratchet oracle goes in with step 2. **Prefactoring** (nw-design item 3): none needed for S1–S4; S1's step 1 is itself the preparatory addition. Files touched that hold several types: none of the listed production files was found to hold several top-level types in the reading pass (not measured file by file with `code-fact`; `code-fact` was not run): the crafter re-checks per touched file and records `split-now`, `sum-type` or `not-applicable` per file in the slice record. **S3 and S4 are the largest** (13 and 12 files, roughly 25 and 40 unit-test files re-wired); if either runs past a day, the next slice does not wait on it, because the groups are independent after S1.

## Wave: DESIGN / [REF] Cross-cutting, no silent N/A

| Item | Answer |
|---|---|
| RBAC | N/A, because no route, policy, claim or `IRbacAdministrationService` call changes and nothing fetches `/api/latest/authorization/my-summary`. The unit-scoped permission check reads the unit id, not the repository. Checked by the existing `Tests.API` RBAC classes staying green in S4. |
| Lighthouse-Clients (CLI, MCP) | N/A: no API surface, route, payload or error code changes. The one candidate (F1: delete of a connection with two Teams, 500 → 409) is a bug fix on an error path whose documented answer is already 409; if shipped, it is a note for the client changelog only (the CLI shows the server's message). Stated, not silently skipped. |
| Website marketing surface | N/A: no user-visible capability; no asset under `docs/assets/` changes. |
| Usage data (DEVOPS question) | N/A, because nothing user-visible is added, so no event could count use (same answer as Epic 6474 feature A, D13). No `UsageDataEventName` is appended. |
| UI sketch | N/A: no view, no copy, no layout. The loading and failure looks rule applies to views that fetch data: none is new or changed (the endpoints answer the same bodies). |
| Docs prose (`docs/`) | N/A for user docs. Architecture docs yes: `ARCHITECTURE.md` §4 (Organisation set-up row: units reached through `IUnitReader`/`IUnitStore`), §6 (allow-list 13 → 9 and its stale 13), §7 (the store keeps the token), §8 (a line: unit access goes through the two ports); ADR-270 Decision 1 row of Organisation set-up and its ratchet notes, and the sentence "their repositories and controllers stay where they are until the repository Stories (S05c to S05e)". At S5. |
| Screenshots, demo data | N/A: no screen changes; demo data is written by `DemoDataService` through the same members (covered by `DemoDataServiceTest` and `NumbersStayTheSameTest` DemoData case). |
| Context map / glossary | Done above. No new term. ADR-270 edit at S5. |
| Release notes | N/A; written at /release. |
| Mutation | See "Mutation plan". |

### Mutation plan

Per slice (5 slices over several modules; "mutation per slice for multi-slice features"), on frozen code, last. Backend Stryker.NET
only (frontend N/A: no frontend file changes). Config under `docs/feature/story-6371-s05c-unit-ports/mutation/s<N>.json`; the
mutate list is the slice's changed production files (the files in each slice row); the `test-case-filter` names the
slice's unit-test namespaces plus the adapter tests, and keeps `FullyQualifiedName!~API.Integration`; the acceptance suite is left out
except `Tests.Acceptance.OneStructure` for the database-backed Organisation set-up files (as feature A's recorded deviation). Moved
consumers have few mutants (a constructor type and a call name); the adapter members carry the real mutants and are killed by
`UnitReaderTest`/`UnitStoreTest`. Minimum kill rate 80 %. A `CompileError` mutant counts as untested, not killed (it has no survivor to read).

## Wave: DESIGN / [REF] Self-falsification (counterexamples attempted against this design)

| # | Counterexample tried | Result |
|---|---|---|
| 1 | "Delegating members make the port a renamed repository." | True for delivery shape, deliberate: the value is the closed, role-named surface (no condition, no `IQueryable`, no `Remove(T)`/`Update(T)`) and a ratchet that stops a newcomer; the S05g ADR generalises. If a later Story wants a domain method per use, the member names already say the use. |
| 2 | "A Team id equals a Portfolio id equals a Feature id (they collide)." | `Exists(UnitId)`, `NameOf(UnitId)`, `Remove(UnitId)` take `UnitId`; no `int` overload exists on those, so a bare id cannot reach the wrong table. `FindTeam(int)`/`FindPortfolio(int)` are typed by name. The S1 adapter test seeds Team 7, Portfolio 7 and Feature 7. Over-time caches in Flow metrics are keyed by (owner type, id) today and stay (E: G2 note). |
| 3 | "`AllTeams()` for the id-only callers." | Refuted by E4: `RefreshLogService` reads one column today; `AllTeams()` would read the graph. `TeamIds()`/`PortfolioIds()`/`Summaries()` exist for this. A test cannot see the cost; the adapter test asserts the statement reads no `Include`d table for `TeamIds()` (SQLite interceptor, the E12 precedent). |
| 4 | "The grep finds no `IRepository<Team>`, yet generic helpers still hold it." | E5: `Saved<TUnit>`, `RemoveAndSave<TUnit>`, `CountByConnection<TOwner>` hold the repository open-generically. The first two are replaced in S1 by `UnitId`-dispatch; `CountByConnection<TOwner>` by the count members. The global guard (S5) also fails on any production type outside the three holders that mentions the *concrete* repositories. Residual: a future `IRepository<T>` generic helper called with a Team repository would hide in IL; the guard's repository fixtures include a generic-argument case (`GenericArgumentDependent` exists today), and the port is the only registered way to get a Team. |
| 5 | "Four Forecasting files use `IPortfolioRepository` and look clean." | D-5: only inherited-member calls count; those four use only their own named reads (measured by grep above: `TeamIdsOf`, `OneWithoutForecasts`, `AllIds`, `GetPortfolioIdsForTeam`). If the IL scan does not report an inherited call, the S1 fixture is RED and the support is extended before anything is moved: a guard blind to inheritance would pass while `PortfolioController` still calls `GetById` on the repository. |
| 6 | "`TeamUpdater` removal breaks the refresh trigger." | The updater classes remain; `UnitUpdater.TriggerUpdate(UnitId)` calls `StepsOf(role).TriggerUpdate(number)` on the very same registered instances (`WorkItemsModule` lines 32–33). No new dependency cycle: `UnitUpdater` depends on the steps, the steps on the scope factory. The 10 mocked-updater tests move to a mocked `IUnitRefresh`, verifying `TriggerUpdate(UnitId.ForTeam(id))`. |
| 7 | "A concurrency token is lost when the controller no longer holds the repository." | E9, D-6: `ApplyConcurrencyTokenForEdit` is a delegation to the same context call; `TeamControllerTest`/`PortfolioControllerTest` rows for the token and the existing integration tests for 409 stay green; the adapter test pins that the call reaches the context. Not claimed: that a token-less caller changes nothing else (it does not touch it). |
| 8 | "A queued delete (separate scope) resolves a different store." | `IUnitStore` is scoped; the queue builds a scope and the work resolves from it, as `GetRequiredService<IRepository<TUnit>>()` does today (`UnitLifecycleService.RemoveAndSave`). `TeamDeleteSerialisationTests`/`PortfolioDeleteSerialisationTests` stay as the proof. |
| 9 | "Rows on `HostUsersStillToMove` break when their consumer's constructor changes." | They resolve consumers from the host's container, so the new registrations carry them; a class that mocks the constructor changes with it (D-9). The guard's own test `TestHostUseGuardTest` names any newcomer. |
| 10 | "The behaviour-free promise is false at F1." | True and stated: F1 is the only observable difference, held as OQ-1. Everything else equals the repository member it replaces, by delegation (E8, E9) with the same loading shape (E3, E4). Not executed: the equality is read, and proven by the existing tests and the adapter tests the host runs. |

**Formal verification (per claim; no checker needed, with the reason).** Skill `nw-solution-architect-formal-verification` read this turn.

| Claim | Model? | Reason / checker |
|---|---|---|
| Each port member equals the repository member it delegates to (same rows, order, tracked state) | No model for it: no shared state, protocol, concurrency or crash window is added; the member is a call to the same method on the same scoped context. | Adapter tests with independently built expectations (seeded set, including colliding ids). Broad-law form: seeded generator over 0 to 20 Teams and 0 to 20 Portfolios with overlapping ids, expected = a dictionary built from the seed; seed printed on failure for replay. There is no property-testing library in the test project (NUnit 5, Moq, ArchUnitNET, Testcontainers), so shrinking is **not** available and is stated as a limitation, not simulated. |
| Dependency law: after slice N no listed type depends on a unit repository; at S5 only the three holders do | The law is a structural property of compiled IL, not of runtime states. | ArchUnit-style IL scan (Mono.Cecil) in the S05a ratchet's style, with a fixture per way of depending (constructor, generic argument, lambda, async, inherited member). Checker = the test itself. |
| Token advances only on the human-edit path; `SaveWithRetry` still skips tokened conflicts | No model for it: the path is unchanged code (E9); the ports add no write path. | Existing token tests and integration 409 tests. |
| Liveness (a refresh requested through `IUnitRefresh` is eventually run) | No liveness claim: the trigger is the same enqueue call on the same instance as before; no new scheduling. | — |

Runtime status of each claim: `DESIGNED_NOT_BUILT` (ports and tests do not exist yet). Nothing here was executed; the DESIGN
axis is PASS for the structure and BLOCKED for nothing; the proof axis is the tests above, `INDETERMINATE` until the host runs them.

## Wave: DESIGN / [REF] Public-oracle chains (one per slice)

| Slice | User observation (the maintainer/CI) | Stimulus through the public port | Independent expected observation | Falsifier |
|---|---|---|---|---|
| S1 | The listed Organisation set-up types and the connection controller no longer depend on a unit repository; the connection save, usage and delete answer as before. | `dotnet test … --filter "FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.OrganisationSetupReadsUnitsThroughThePortsArchUnitTest"` | The scan lists no dependent; port signatures hold none of the banned types; adapter members return the seeded rows. | Re-injecting `IRepository<Team>` into `UnitDirectory` fails it, naming the type. |
| S2–S4 | Same, for the group's types. | The group's `…ReadsUnitsThroughThePortsArchUnitTest` | No dependent in the group's namespaces. | Re-injecting into one type of the group fails it. |
| S5 | Only `Program`, the repositories and the two adapters touch the unit tables; the two updater interfaces do not exist. | `…NoOneReachesTheUnitTablesExceptThePortsArchUnitTest` | Assembly-wide scan equals the three holders; no `ITeamUpdater`/`IPortfolioUpdater` type. | Adding a `GetRequiredService<IRepository<Team>>()` anywhere fails it. |

No slice needs unrelated stimuli or independent results. Behaviour-free moves are proven by the existing GREEN tests and the
ratchets, per the backend test rules (no new acceptance scenario is needed: nothing a user can observe changes, except F1 if
OQ-1 = fix, whose scenario is the adapter test above and a controller row on the mocked port).

## Wave: DESIGN / [REF] Impact closure (consumers, tests, exports, metadata)

| Item | Disposition |
|---|---|
| Production consumers (47 files) | `CHANGED` per slice table. |
| `Program.cs` | `CHANGED` in S5 (updater registrations); keeps `IRepository<Team>`, `IPortfolioRepository`, `IRepository<Portfolio>` registrations (the adapters use them). The registration of `IUnitReader`/`IUnitStore` is in `OrganisationSetupModule`. |
| `IUnitDirectory` | `UNCHANGED_COMPATIBLE` (same signature; implementation moves). |
| `IUnitRefresh`, `IUnitRefreshSteps`, `TeamUpdater`, `PortfolioUpdater`, `UpdateServiceBase<T>` | `UNCHANGED_COMPATIBLE` (classes stay; only the two interfaces go). |
| `IRepository<T>`, `IPortfolioRepository`, repositories | `UNCHANGED_COMPATIBLE` (other entity types use them; the adapters use these two). `IPortfolioRepository` stays an extender of `IRepository<Portfolio>`. |
| Tests naming the old ports (220 files) | 90 re-wired (mocks), 113 unchanged (container seeding), the rest touch only names in strings or other entities; the exact set is what each slice's compile shows. |
| Architecture lists | `RepositoryLeakRatchetArchUnitTest` (both lists shrink), `PlatformLaneBoundariesArchUnitTest.TheLanesEdgesIntoServices`, `PlatformLaneMembership` (two names), per-module boundary lists that name a moved consumer's edge; every one only shrinks. New types in `OrganisationSetup` may need rows in `OrganisationSetupMembership` and the kernel catalogue test: the crafter runs the whole `<arch>` namespace after each slice. |
| Build and package metadata, manifest, lock | `UNCHANGED_COMPATIBLE`: no project reference, package or migration changes; no schema change (no EF migration). |
| Agreement analysis | The shared contracts touched are the two new ports (producer: the adapters; consumers: the 47 files, each `Migrated` in its slice) and `IRepository<T>` for the other entities (`UnchangedCompatible`). No wire or persisted format changes. Recorded in `nwdes` with `agreement add` per port at S1. |
| Architectural tests | Applicable: one ratchet per slice plus the S5 global guard (above). |
| Contract tests | N/A: producer and consumers sit in one deployable and change in the same commits; the primary oracle covers them. No persisted or wire data changes. |
| Test substrate | Driving port: the arch tests read the compiled production assembly through `IlDependencies.ReadModule(typeof(Team).Assembly)`; adapter tests build `LighthouseAppContext` on SQLite in memory as `FeaturesWithReferenceIdsRelationalTest` does; runner `dotnet test` (NUnit 5, no new package). Declared and present: Mono.Cecil via the existing `IlDependencies`, ArchUnitNET 0.13.5. Per-test budget: default (no derogation requested, none needed: arch scans share one module read; adapter tests are SQLite-in-memory). Feature share of the 300 s default suite: the five arch classes and two adapter classes are small; not measured. |

## Wave: DESIGN / [REF] Risks

| Risk | Handling |
|---|---|
| S3 (13 files) and S4 (12 files, about 85 helper call sites) run long | Groups are independent after S1; mechanical edits; no behaviour step. Flag at the DELIVER start. |
| ~90 unit-test files re-wired by hand | Moves are separate commits; the compiler finds every site; a test that cannot stay green is a finding for the crafter, not a reason to skip. |
| The IL scan misses a way of depending | Self-falsification #4, #5; one fixture per way. |
| Epic 6474 feature C/D overlap | Feature A and B are on `main`; C and D change UI and clients. If a later Epic changes `Team`/`Portfolio` into one `Unit` entity, only the adapters and the typed finders change. |
| F1 | OQ-1. |

## Wave: DESIGN / [REF] SSOT edits pending (applied at S5, in the same Story)

- `ARCHITECTURE.md` §4 Organisation set-up row ("their repositories and controllers stay where they are until S05c to S05e" becomes: units are reached through `IUnitReader`/`IUnitStore`); §6 (the allow-list is 9 entries, fixing the stale 13); §7 (one line: the store keeps the token handling); §8 (one line).
- ADR-270: Decision 1, Organisation set-up row ("Packaged"), the open-host edge row, and the S05c/S05d mention in the ratchet candidates. No glossary change.
- Catalogue (`epic-6264-modular-monolith/feature-delta.md`): S05c and S05d rows closed together; S05d already marked absorbed.

## Wave: DESIGN / [REF] Open questions

| # | Question | Recommendation | Default if no answer |
|---|---|---|---|
| OQ-1 | **Fix F1 inside S1?** Deleting a connection that two or more Teams (or two Portfolios) use throws `InvalidOperationException` (E11). Moving it as is would copy the throw into a new port member. | **Yes, as its own commit with its own test**, announced in the S1 record. | Fix (D-7). Strict move, if you prefer: say so and the member keeps `Exists(condition)`; the defect then goes on the board as a Bug. |
| OQ-2 | The four Forecasting files that use only `IPortfolioRepository`'s own named reads stay (D-5). Fold them into a later Story? | A follow-up improvement item ("portfolio graph reads as a Forecasting/Work Items read port"), not this Story. | Stay as they are; named in the S5 guard's explanation, not on a list (they no longer depend on the unit repositories as the guard defines). |

No other question needs the maintainer; every other choice took the recommended option above.

## Wave: DESIGN / [REF] Architecture summary (for the maintainer)

**1. Shape, in hexagonal terms.**

```
 Driving adapters (API)            Application services / handlers              Driven adapters
 --------------------------        ------------------------------------         --------------------------
 Team/Portfolio/Metrics ctrl  -->  Flow metrics handlers, Reports, Refinement,   UnitReader   (NEW)  --\
 (MODIFIED: inject ports)          Promises, Work Items, Org set-up services     UnitStore    (NEW)  ---+-> TeamRepository
                                   (MODIFIED: inject ports)                                           |   PortfolioRepository
                       \                    |                                                        |   (UNCHANGED, EF)
                        +-----> IUnitReader / IUnitStore (NEW, OrganisationSetup.Contracts) --------/
                                  IUnitRefresh (UNCHANGED)  --> TeamUpdater / PortfolioUpdater (UNCHANGED classes)
                                  ITeamUpdater, IPortfolioUpdater  (REMOVED)
 Domain (Models kernel): Team, Portfolio, UnitId, WorkTrackingSystemOptionsOwner  (UNCHANGED)
 External calls: none new. Persistence schema: none changed.
```

New: `IUnitReader`, `IUnitStore`, `UnitReader`, `UnitStore`, five ratchet tests, one test support. Modified: 47 consumers. Removed: two
interfaces. Unchanged: the repositories, `IPortfolioRepository` and its named reads, the domain entities, the refresh classes, the schema.

**2. Design patterns weighed.**

| Pattern / principle | Verdict | Why (one line) |
|---|---|---|
| Ports and adapters (dependency inversion) | Chosen | Consumers depend on an interface in `Contracts`; EF stays in the adapter. |
| Interface segregation: reader and store apart | Chosen | A read-only handler cannot call `Add`/`Remove`; the store is the only write surface. |
| Repository per role / named reads (ADR-163) | Chosen | A named member cannot carry a condition, so S05b's whole-table worry cannot return. |
| Adapter / facade over the existing repository | Chosen | Delegation keeps E8/E9 behaviour (cascade remove, includes, token, save scope) without re-implementing it. |
| Value object for the id (`UnitId`) | Chosen (already exists) | Prevents Team/Portfolio/Feature id collisions at the signature. |
| Ratchet (inline lists, both directions) | Chosen | The way S05a already stops regressions; one per slice, then a global guard. |
| Query object / specification | Rejected | Re-introduces a caller-supplied condition; the needs fit eight named reads. |
| Per-role pairs (`ITeamReader`, `IPortfolioReader`) | Rejected | Built only to be merged into the Unit pair (Epic 6474's own finding). |
| Single generic `IUnitRepository<T>` | Rejected | A renamed `IRepository<T>`; changes nothing. |
| Domain events / outbox | Not needed | No cross-context reaction changes; `UnitCreated`/`UnitDeleted` keep their one publisher. |
| Unit of work | Kept as is | The scoped context is the unit of work; `SaveChanges()` delegates (note for S05g: `WorkItemService.Save` is one in disguise). |
| Strategy per level | Rejected | `UnitId` dispatch inside the adapter is two lines; a strategy per level is machinery for two cases. |
| Optimistic concurrency | Kept | Token handling delegated unchanged (§7). |
| JSON column / child table, CQRS read store | N/A | No schema change; ARCHITECTURE.md §6 already rejects a read store. |

## Quoted for the record

Test-writing skill last lines, read in full mode, fresh: `End of SKILL.md` and `End of backend.md`.

## Wave: DEVOPS (2026-12-01, AFK)

- **Platform risk**: none. No new workflow, environment, deployment or observability need; no schema change.
- **Usage-data event**: N/A, because the change is behaviour-free for users (the only visible difference, if OQ-1 is
  taken, is a 500 becoming the documented 409 on an error path, which is not a feature anyone "uses").

## Wave: DELIVER / [REF] Start (2026-12-01, AFK)

- Rigor **standard** for all five slices (builders `sonnet`, reviewers and examiner `haiku`), as agreed for Epic 6507
  on 2026-12-01; per-slice wrap-up refactor + review + mutation; per-slice push with CI watched; rebase before a push
  allowed.
- UI sketch walk-through: N/A, because nothing a user sees changes.

## Wave: DELIVER / [REF] Maintainer answers (2026-12-01, 09:25)

- **OQ-1: yes.** F1 (connection delete with two or more Teams or Portfolios on the connection throws instead of
  answering 409) is fixed inside S1 as its own commit with its own test; D-7 stands.
- **OQ-2: the four Forecasting files stay in S05c** and are looked at in S05g #6375, which opens `IPortfolioRepository`
  anyway (pick-up note added to its brief, slice-19).
- **S05b test-time warning** (`RepositoryConditionLookupOnBothProvidersTests` 35.4 s against the 34 s class budget):
  left as is.

## Resume — held 2026-12-01 22:30, before the finalize push

Pushed and green on main: S1 to S5 and Bug #6746 (`57ea13aa4`, CI 46736809528; Bug #6746 Closed). Local, not
pushed (6 commits): the candidate rework (`862a4b25e`: the by-hand forecast flag travels with its run; the Work
Items rule names its four Organisation set-up contracts), the S1 to S4 oracle re-approvals, the accepted
whole-candidate review, and the examination record. Full backend gates green on `7953d6f3e` (17,177 passed).

Next, in order:
1. EXAMINE closed with the derived outcome rejected, on one expectation defect: E7 claims a connection used by one
   Team can still be deleted (it answers 409). nwdes keeps published rows append-only, so the examiner removes E7
   (its verdict is now unmet expectation_defect) and adds a new row: "Deleting a connection used by two or more
   teams or portfolios answers the documented 409, not a server error." Then re-examine: that row is met by the
   examiner's observation of the connection controller (two Teams and two Portfolios answer a conflict). E1 to E4,
   E6 and E8 carry the maintainer's observation-gap waivers. The examiner's accepted close needs the maintainer's
   explicit OK each time (the permission classifier blocks it otherwise).
2. Finalize commit: `ARCHITECTURE.md` §4 (Organisation set-up row: other contexts reach Teams and Portfolios only
   through `IUnitReader`/`IUnitStore`, and start a refresh through `IUnitRefresh`), §7 (the edit path applies the
   token through `IUnitStore.ApplyConcurrencyTokenForEdit`), §8 (one line on the unit ports and their guard), and
   `docs/evolution/story-6371-s05c-unit-ports/evolution.md` with the finalize checklist.
3. Rebase if main moved, gates, push, Story 6371 → Resolved, then Closed on green CI.
4. Then S05h B2 #6735 (check readiness first), then hold for 6474 feature D.

Follow-ups to raise: the queue keeps only the newest parked follow-up while a forecast runs, so a later automatic
request can replace a parked by-hand one (queue owner); `WorkItemService.cs:122` fetch-fingerprint save has no test
that reads it back (mutation survivor).
