# Feature: story-6375-s05g-getallbypredicate-protected

Story #6375 · S05g End state: the repository conditions are protected and the role ports stop inheriting `IRepository<T>` ·
Epic #6507 (Narrow persistence access: repositories by role).

**Frontend change needed: none, in any slice.** No route, payload, status code, copy or layout changes. `pnpm test` and
`pnpm build` are not gates for this Story (no frontend file changes).

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md), section
  "S05g", with its "Extended 2026-11-29" block
- Brief: [`slices/slice-19-s05g-getallbypredicate-protected.md`](../epic-6264-modular-monolith/slices/slice-19-s05g-getallbypredicate-protected.md),
  with its "Update 2026-11-29" and "Update 2026-12-01" blocks (they win)
- Models followed: [`story-6373-s05e-connection-ports`](../story-6373-s05e-connection-ports/feature-delta.md) (shape and depth),
  [`story-6371-s05c-unit-ports`](../story-6371-s05c-unit-ports/feature-delta.md), [`story-6735-s05h-small-table-ports`](../story-6735-s05h-small-table-ports/feature-delta.md)
- ADRs: [ADR-163](../../product/architecture/adr-163-archived-deliveries-excluded-by-narrowed-port.md) (Proposed since 2026-08-21),
  ADR-268 (ratchet convention), ADR-270 (module layout), ADR-289 (one assembly), and the new
  [ADR-290](../../product/architecture/adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md) (**Proposed**, drafted here)

DISCUSS: covered at Epic level (Epic 6264 Wave Decisions D-6264-3, D-6264-4). Waves start at DESIGN.

**Route: two nwdes features, host-led, 5 slices each (10 slices).** The brief says "S, plus the remaining callers" and its
extension says "M-L, DESIGN re-sizes and may split". Measured today (below) it is **L**: 17 production files still ask a
repository for a condition and 14 role interfaces still inherit `IRepository<T>`, with 293 test files naming a role port or
`IRepository<`. The nwdes limit is 5 slices per feature, so the split is along the one clear boundary the brief already draws:

| nwdes feature | Directory | Job | Slices |
|---|---|---|---|
| **A** (this directory) | `story-6375-s05g-getallbypredicate-protected` | Nobody outside a repository asks for a condition; the three condition members are `protected` on `RepositoryBase<T>`. | A1 to A5 |
| **B** | `story-6375-s05g-b-roles-without-irepository` (created when B starts) | The role ports stop extending `IRepository<T>`; `IRepository<T>` becomes `internal` to the persistence layer. | B1 to B5 |

B depends on A (hard: once no caller uses a condition, a role port does not have to declare one). Both features are one ADO Story
(#6375) in the catalogue; see OQ-1 for whether the maintainer wants a child Story for B.

Working size assessment: **L** (10 slices, about 60 production files, a few hundred test files re-wired by compile). It is
behaviour-free, so the route is the same as S05e: nwdes feature, host-led, oracle before code, mutation per slice.

Mode: DESIGN, AFK, propose. Every engineering choice takes the recommended option and is recorded as a decision (D-n), each
reversible. Nothing changes what a user sees, so **there is no product decision**. Jev: refused by configuration
(`"jev": "unauthorized"`); nothing was sent; recorded as a limitation, every judgment was made locally.

Rigor profile for DELIVER (recorded, to confirm with the maintainer's usual yes at DELIVER start):

| Slice | Profile | Why |
|---|---|---|
| A1 | **`thorough`** | `WorkItemService` holds 8 of the 33 call sites; `GetByPredicate` is `SingleOrDefault` and the two overrides add includes, so a careless named read changes behaviour (R-1, R-2). |
| A2, A3, A4, A5 | `standard` | Mechanical type and call swaps; the named reads are covered by adapter tests with an independent oracle. |
| B1 to B4 | `standard` | Interface declarations and compile-driven test re-wiring. |
| B5 | **`thorough`** | Accessibility change on a type 14 interfaces and four public adapters touch; the DynamicProxy limit for mocks; generic callers; seven boundary lists (R-4, R-6). |

`standard` = crafter, acceptance designer and architect on `sonnet`, reviewers on `haiku`; `thorough` = `opus` and `sonnet`.
Every dispatch passes `model` explicitly. EXAMINE (reviewer model) observation-gap waivers as in S05c, S05e and S05h
(maintainer, 2026-12-02): a behaviour-free move has nothing a user observes.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (`S05a ==> S05b..S05f ==> S05g`, `S05a ==> S05h ==> S05g`), Cross-Cutting Impact Checklist, KPI 4, KPI 12 (mutation), Risks 2, 4, 6.
- S05a guard `RepositoryLeakRatchetArchUnitTest`: `FilesThatCallGetAllByPredicate` (9 entries, a source scan) and
  `ApiTypesThatDependOnARepository` (11 entries, an IL scan).
- S05b outcome: `GetByPredicate` and `Exists(condition)` take an `Expression` and translate.
- S05h/S05e/S05c outcome: ports are `...Reader` and `...Store`; adapters in `Modules/<m>/Adapters/Persistence` delegate to the
  repository; `SmallTablePortsRule` and its IL scan exist. S05e kept `IRepository<WorkTrackingSystemConnection>` behind the adapters
  "for S05g".
- ADR-163 (a narrowed port instead of a global filter) and its own admission that `internal` is reachable from the whole assembly.
- ADR-289: the modules stay in one assembly. This bounds what a compiler can enforce (D-3, "Guarantee ceiling").

**Premise check (the brief and catalogue are partly out of date).**

| Brief or catalogue says | Measured today |
|---|---|
| Remaining callers: FeaturesController, TeamMetricsController, WorkItemService, OverTimeFillTarget, BlockedCountSeriesBuilder, RefreshLogService, WriteBackTriggerService, RefinementList, WorkTrackingSystemConnectionUsage, demo handlers | `RefreshLogService` (`Modules/WorkItems/Application/RefreshLogService.cs`, 10 production files name it) and `WorkTrackingSystemConnectionUsage` (`Modules/OrganisationSetup/Application/Connections/`) **still exist**; neither calls a condition member any more (the first reads through its store port, the second through the unit and connection ports; grep finds no `GetAllByPredicate` or `GetByPredicate` in either), so they leave the work. The S05a list holds **9** files: the 7 above that remain plus the two demo handlers. |
| Only `GetAllByPredicate` is the leak | `GetByPredicate` is the same leak (a whole-table lookup built from a condition) and has **8 more callers** that S05a never listed: `PortfolioMetricsController`, `BlockedCountSnapshotRecordingHandler`, the three snapshot writers, the two Work Items blocked-transition handlers, `ConnectionHealthService`. `Exists(condition)` has no production caller. |
| Callers sit in services and controllers | Also **one persistence adapter**: `UnitReader` calls `GetAllByPredicate` 11 times through `IRepository<Team>` and `IRepository<Portfolio>`. It is allowed to hold a repository, but not to call a member that becomes `protected`. |
| `IRepository<T>` is held by role interfaces | Also by three **generic** users no table rule sees: `UpdateServiceBase<TEntity>` (resolves `IRepository<TEntity>` and calls `GetAll`), `LicenseGuardAttribute` (resolves `IRepository<TEntity>` and calls `GetAll().Count()`), `ApiHelpers` (two generic overloads with **no remaining caller**). |
| The four Forecasting readers of `IPortfolioRepository` (S05c OQ-2) may need a read port | Decided in D-9: they stay. |

## Wave: DESIGN / [REF] DoR re-run (2026-12-03)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | 17 production files and one adapter ask a repository for a condition; any caller of a role port gets `GetAll`, `Remove`, `Update` and a condition for free. |
| 2 Persona | PASS | `lighthouse-maintainer` plus CI; `@infrastructure`, job_id infrastructure-only. |
| 3 Domain examples | PASS | Real call sites in E1: `ConnectionHealthService` reads one verdict by connection id; `WorkItemService` reads a team's items by `TeamId`; the demo handlers read a snapshot per owner and day. |
| 4 UAT | PASS (catalogue) | Brief AC: list empty; an outside call does not compile; ADR written; new code uses intention-revealing reads. Each maps to an oracle below. |
| 5 AC from UAT | PASS | Slices below. |
| 6 Right-sized | PASS with a flag | Two features of 5 slices; A3 (6 consumers) and B5 (about 14 files) are the largest (R-5). |
| 7 Technical notes and cross-cutting | PASS | Below, no silent N/A. |
| 8 Dependencies | PASS | S05a, S05b, S05c, S05e, S05f, S05h delivered (HEAD `b2ddf2db0`); S05d absorbed by S05c. No open predecessor. |
| 9 Outcome KPIs | PASS | KPI 4: `FilesThatCallGetAllByPredicate` 9 to 0 (and the 8 unlisted `GetByPredicate` files to 0); `ApiTypesThatDependOnARepository` 11 to 10 at B5; Epic DoD "no production code depends on `IRepository<T>`" holds at B5; KPI 12 mutation per slice. |

## Wave: DESIGN / [REF] Baseline count (2026-12-03, ROOT = main checkout, HEAD `b2ddf2db0`)

Method: `grep -rnE "GetAllByPredicate|GetByPredicate|IRepository<"` over `Lighthouse.Backend/Lighthouse.Backend` without
`Migrations`, `bin`, `obj`; then a Python script (`scratchpad/measure.py`, `scratchpad/types.py`) that finds each file naming a
role port, resolves the variable names by declaration (`<Port> name`), counts `name.Member(`, and lists the top-level types of
every touched file. **Lexical (`noisy` grade); `code-fact` was not used** (it crashed under load on 2026-11-28, and the question is
a handful of names). Limits, stated: a call through `GetRequiredService<Port>()` with no named variable (`ForecastUpdater`,
`OverTimeFillTarget`) and a method group (`ForEach(repo.Remove)` in `WorkItemService`, lines 667 and 1345) are not counted by the
script and were read by hand. **The compiler is the exact check**: B1 to B4 start by removing the base and reading the errors.
No compile or test run was made at DESIGN (the host owns runs; a throwaway compile would need the migration DLLs built first).

**Production callers of a condition member outside a repository class (33 call sites, 17 files + 1 adapter):**

| File (under `Lighthouse.Backend/Lighthouse.Backend/`) | `GetAllByPredicate` | `GetByPredicate` | On S05a list | Slice |
|---|---|---|---|---|
| `Modules/WorkItems/Application/WorkItemService.cs` | 4 (164, 648, 755, 1326) | 4 (956, 1257, 1406, 1449) | yes | A1 |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCaptureHandler.cs` | | 1 | no | A1 |
| `Modules/WorkItems/Application/Policies/WorkItemBlockedTransitionCloseHandler.cs` | | 1 | no | A1 |
| `Modules/Refinement/Application/RefinementList.cs` | 1 | | yes | A2 |
| `Modules/Forecasting/Application/WriteBack/WriteBackTriggerService.cs` | 1 | | yes | A2 |
| `Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs` | | 1 (222, the verdict repository) | no | A2 |
| `API/FeaturesController.cs` | 2 (125, 232 with a predicate variable) | | yes | A2 |
| `API/TeamMetricsController.cs` | 1 | 1 | yes | A2 |
| `API/PortfolioMetricsController.cs` | | 1 | no | A2 |
| `Modules/FlowMetrics/Application/BlockedCountSeriesBuilder.cs` | 1 | | yes | A3 |
| `Modules/FlowMetrics/Application/OverTimeFillTarget.cs` | 2 (65, 92) | | yes | A3 |
| `Modules/FlowMetrics/Application/Policies/BlockedCountSnapshotRecordingHandler.cs` | | 1 | no | A3 |
| `Modules/FlowMetrics/Application/PercentileSnapshotWriter.cs` | | 1 | no | A3 |
| `Modules/FlowMetrics/Application/ProcessBehaviorSnapshotWriter.cs` | | 1 | no | A3 |
| `Modules/FlowMetrics/Application/WithinSleSnapshotWriter.cs` | | 1 | no | A3 |
| `Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs` | 1 | 3 | yes | A4 |
| `Modules/FlowMetrics/Application/Policies/DemoPercentilesBackfillHandler.cs` | 2 | 2 | yes | A4 |
| `Modules/OrganisationSetup/Adapters/Persistence/UnitReader.cs` (adapter, 11 lines) | 11 | | no (allowed home today) | A5 |

Inside the repository classes (allowed, become `protected` calls): `WorkItemBlockedTransitionRepository` 2, `FeatureBlockedTransitionRepository` 4,
the four snapshot repositories 8, the overrides in `FeatureRepository` (both members) and `WorkItemRepository` (`GetAllByPredicate`).

| Measure | Today |
|---|---|
| `FilesThatCallGetAllByPredicate` (S05a) | 9 entries; equals the 9 files marked "yes" above (verified) |
| Production files calling either condition member, outside repository classes | 17 (+ `UnitReader`) |
| Role interfaces extending `IRepository<T>` | **14**: `IApiKeyRepository`, `IWorkItemRepository`, `IWorkItemStateTransitionRepository`, `IFeatureStateTransitionRepository`, `IWorkItemBlockedTransitionRepository`, `IFeatureBlockedTransitionRepository`, `IDeliveryRepository`, `IDeliveryMetricSnapshotRepository`, `IFeatureRepository`, `IPortfolioRepository`, and the four Flow metrics snapshot ports. (`IEmbedSessionTokenRepository` and `IUsageDataConsentRepository` already say "deliberately not `IRepository<T>`".) |
| Other holders of `IRepository<T>` | Adapters `UnitReader`, `UnitStore`, `ConnectionReader`, `ConnectionStore` (public sealed, constructor parameter); generic users `UpdateServiceBase<TEntity>` (+ `TeamUpdater`, `PortfolioUpdater`, `ForecastUpdater`), `LicenseGuardAttribute`, `ApiHelpers` (2 overloads, no caller); `RepositoryBase<T>`; `Program.cs` lines 1273, 1275, 1277, 1286, 1290 |
| Inherited members that production consumers still use after the A slices (lexical) | see D-5 table; **unused by any production consumer**: `ApplyConcurrencyTokenForEdit` except `DeliveriesController`; `Exists(int)` except `ApiKeyService`; `Remove(T)` as a call (used only as a method group in `WorkItemService`); `IPortfolioRepository` consumers (11 files) use **no** inherited member |
| `ApiTypesThatDependOnARepository` (S05a) | 11 entries; `ApiHelpers` leaves at B5 (its generic overloads have no caller) -> **10** |
| Boundary lists that name `IRepository`1` as an edge (must be edited two-way when the edge disappears) | `AccessModuleBoundariesArchUnitTest` (`ApiKeyService`), `PlatformLaneBoundariesArchUnitTest` (`DemoDataService`), `PromisesModuleBoundariesArchUnitTest` (`DeliveryMetricSnapshotRecordingHandler`), `RefinementModuleBoundariesArchUnitTest` (`RefinementList`), `TrackerIntegrationModuleBoundariesArchUnitTest` (`RepositoryContract`), `ReportsModuleArchUnitTest` (`RepositoryPortPattern`), `FlowMetricsModuleLayoutArchUnitTest` (a `RepositoryContract` assertion): 7 files |
| Test files naming a role port or `IRepository<` | **293** files under `Lighthouse.Backend.Tests` (without `bin` and `obj`) match `IFeatureRepository\|IWorkItemRepository\|IWorkItemStateTransitionRepository\|IFeatureStateTransitionRepository\|IWorkItemBlockedTransitionRepository\|IFeatureBlockedTransitionRepository\|IDeliveryRepository\|IDeliveryMetricSnapshotRepository\|IApiKeyRepository\|IPortfolioRepository\|IBlockedCountSnapshotRepository\|IPercentilesOverTimeSnapshotRepository\|IProcessBehaviorSnapshotRepository\|IWithinSleSnapshotRepository\|IRepository<` (extended regex, `grep -rlE`). Adding `ConnectionHealthVerdictRepository` (a concrete class, not a port) gives 296; the first draft used that wider regex. Of the 293, **94** match `Mock<` followed by one of the same names; **162** call `GetRequiredService<` or `GetService<` with one of `IFeatureRepository`, `IWorkItemRepository`, `IWorkItemStateTransitionRepository`, `IFeatureStateTransitionRepository`, `IDeliveryRepository`, `IPortfolioRepository`, `IApiKeyRepository`, `IRepository<` (mostly to seed; that regex names fewer ports than the first, so it undercounts). Files naming `IRepository<Team>` 141, `<Portfolio>` 103, `<Feature>` 45; `Mock<IRepository<` in 22 files. |
| Test files calling a condition member | `RepositoryLeakRatchetArchUnitTest` (29 lines, made-up sources), `ConnectionSaveServiceTest` (19), `TeamMetricsControllerTest` (14), `WorkItemServiceTest` (13), `PortfolioMetricsControllerTests` (9), three container parity tests (8, 8, 7), `FeatureRepositoryTest` (6), `RepositoryBaseTest` (4) and about 20 more with 1 to 5 each |

## Wave: DESIGN / [REF] Composition on the condition members (re-measured 2026-12-03, every call site read)

A condition member returns an `IQueryable`, so a caller may chain more on it and have the database do that work. The first draft said no caller
does; that was wrong (`BlockedCountSeriesBuilder` orders on the query). Every one of the 33 call sites was read for what is chained on it.

| Call site | Chained on the query | How its named read keeps it |
|---|---|---|
| `BlockedCountSeriesBuilder` line 24 | `.OrderBy(s => s.RecordedAt)` in the database, then `.AsEnumerable().ToDictionary(s => s.RecordedAt, ...)` | A read on `IBlockedCountSnapshotRepository` of the owner's snapshots between two days, ordered in the database query by `RecordedAt` ascending, then by `Id` ascending. The caller keeps its own `ToDictionary`, so it still throws on a repeated day. **Ties:** today `OrderBy(RecordedAt)` gives `ORDER BY RecordedAt` with no second key, so the order of tied rows is whatever the provider returns. A tie cannot occur for one owner: `LighthouseAppContext` declares a unique index on (`OwnerId`, `OwnerType`, `RecordedAt`) for this table. The `Id` second key is a belt: it makes the order total, and changes no result. |
| `OverTimeFillTarget` line 65 | `.Select(item => item.ClosedDate)` then `.Min()`, both in the database (`EarliestFinishedDay` takes an `IQueryable<DateTime?>` and its comment says it is asked of the database as one aggregate) | A read on `IWorkItemRepository` that returns the earliest closed instant of a team, `DateTime?`, computed as `MIN` in the database; it loads no rows. `EarliestFinishedDay` then takes the `DateTime?`. |
| `OverTimeFillTarget` line 92 | Same `Select` then `Min`, on Features; the condition holds `Portfolios.Any(...)` | The same kind of read on `IFeatureRepository`: the earliest closed instant of the Features of a Portfolio, `MIN` in the database. |
| `DemoBlockedHistoryBackfillHandler` line 144; `DemoPercentilesBackfillHandler` lines 113 and 192 | `.Any()` in the database (a whole-window existence test, not `SingleOrDefault`) | A `bool` read per port ("has this owner a snapshot before this day", with the metric type where the call has one), answered by `Any` in the database. It must not become a lookup of one row. |
| `FeaturesController` line 125; `TeamMetricsController` line 669; `RefinementList` line 24 | `.AsEnumerable()` first, then in memory: `FeaturesController` `.Select(...).ToList()`; `TeamMetricsController` `.ToList()` only; `RefinementList` `.Where(...).OrderBy(...)` | A read that returns the matching rows as a list (with the includes the override adds: `FeaturesController` reads `w.Team`); the caller's in-memory chain is unchanged. |
| `FeaturesController` line 232 | `.ToList()`; the predicate is a parameter, with three callers: every Feature (`_ => true`), Features by id (`featureIds.Contains(f.Id)`), Features by reference id (`featureReferences.Contains(f.ReferenceId)`) | Three reads on `IFeatureRepository` (all, by ids, by reference ids), each through the protected override so the Feature includes are the same; `FeaturesWithReferenceIds` is reused only if its includes and order equal this path's (it is described as read whole in forecast order). |
| `WriteBackTriggerService` line 47; `WorkItemService` lines 164, 648, 755, 1326 | `.ToList()` | A read that returns the list (`ItemsOfTeam` reused for line 164 and `WriteBackTriggerService` if includes, order and tracking match; new reads by work item, by parent reference, by feature). |
| The 17 `GetByPredicate` calls in production outside the repository classes (`ConnectionHealthService` 1, the two Work Items blocked-transition handlers 1 each, `WorkItemService` 4, `PortfolioMetricsController` 1, `TeamMetricsController` 1, `BlockedCountSnapshotRecordingHandler` 1, the three snapshot writers 1 each, `DemoBlockedHistoryBackfillHandler` 2, `DemoPercentilesBackfillHandler` 2) | Nothing; each consumes the single row or `null` directly (checked at every site) | A read returning `T?` that keeps `SingleOrDefault` (R-1). |

Consequence: D-2's "a materialised list removes lazy composition" holds only for the `AsEnumerable` and `ToList` rows; the six rows above that compose on
the query keep that work in the database, and A3's and A4's adapter tests assert it (see the slice oracles).

## Wave: DESIGN / [REF] Architecture tests that name `IRepository` (disposition for each)

25 files under `Lighthouse.Backend.Tests/Architecture` contain `IRepository` (found with `grep -rlE IRepository`). `IRepository<T>` stays visible to the
test assembly after B5 (`InternalsVisibleTo`), so a file that only names it compiles unchanged. A fixture class that is `public` and exposes it in a
public signature would stop compiling (CS0051); every such fixture read here is `internal`, except the two nested fixtures named below.

| File | What it does with `IRepository` | Disposition |
|---|---|---|
| `RepositoryLeakRatchetArchUnitTest.cs` | the S05a guard (names `IRepository` in text and in the source-scan helpers) | **A1 to A5**: list entries leave per slice; the source scan and its tests are deleted at A5. |
| `RepositoryLeakRatchetFixtures.cs` | `internal` fixture types that hold `IRepository<Team>` | No edit; read by the retained controller-dependency half. |
| `RepositoryConditionsAreExpressionsArchUnitTest.cs` | scans `typeof(IRepository<>)` and the repository classes for public `Func` members | No edit (still finds the internal interface through `GetTypes()`); **B5 check**: the scan uses `typeof(Team).Assembly.GetTypes()`, which includes internal types. |
| `SmallTablePorts/SmallTablePortsRule.cs` | `typeof(IRepository<>)` | No edit. |
| `SmallTablePorts/SmallTablePortsFixtures.cs` | fixture constructors take `IRepository<ControlTableRow>` | **B5, only if the compiler reports CS0051** (line 23 is a `public` constructor): make the nested fixture `internal`. |
| `SmallTablePorts/OAuthCredentialAndFeaturePortsArchUnitTest.cs` | `typeof(IRepository<>)` and an `internal` interface that extends it | No edit. |
| `ConnectionPorts/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest.cs` | `typeof(IRepository<>)` and `internal` holder fixtures | No edit. |
| `ConnectionPorts/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest.cs` | nested fixtures with a `public` constructor taking `IRepository<WorkTrackingSystemConnection>` | **B5, only if CS0051**: make the nested fixture `internal`. |
| `UnitRepositoryRecognition.cs` | `internal sealed` fixtures holding `IRepository<Team>` and `<Feature>`, a `GetRequiredService<IRepository<Portfolio>>` | No edit. |
| `PortGivensGuardTest.cs`, `PortFixtureLifetimesTest.cs` | `typeof(IRepository<>)`, a seeding `GetRequiredService<IRepository<Team>>()`, a registration lookalike for `IRepository<Portfolio>` | **A5**: `PortFixtureLifetimesTest` mirrors the production registration of `IRepository<Portfolio>`; it follows D-7's registration change (the compiler or its run shows it). No edit otherwise. |
| `RuleEvaluatorPurityTest.cs`, `DependencySingleDecisionArchUnitTest.cs` | `typeof(IRepository<>)` named as a whole | No edit. |
| `AccessAndLicensingRulesSeeTheModulesArchUnitTest.cs`, `PromisesRulesSeeTheModuleArchUnitTest.cs` | made-up `internal static` fixture classes with `Reaches(IRepository<...>)` | No edit (the classes are `internal`). |
| `AccessModuleBoundariesArchUnitTest.cs` | listed edge `ApiKeyService -> IRepository`1` | **B4**: entry leaves when `IApiKeyRepository` stops extending it and the service stops reaching the contract. |
| `PlatformLaneBoundariesArchUnitTest.cs` | listed edge `DemoDataService -> IRepository`1` | **B4**: same, for `DemoDataService`. |
| `PromisesModuleBoundariesArchUnitTest.cs` | listed edge `DeliveryMetricSnapshotRecordingHandler -> IRepository`1` | **B4**. |
| `RefinementModuleBoundariesArchUnitTest.cs` | listed edge `RefinementList -> IRepository`1` | **A2** if `RefinementList` stops reaching it there (its only use is `GetAllByPredicate`); else B2. |
| `TrackerIntegrationModuleBoundariesArchUnitTest.cs` | `RepositoryContract` string; two `public static` fixtures with `IRepository<Feature>` parameters (lines 990, 998) | **B5 check** for CS0051 on the two fixtures (make `internal` if their class is public); list rows edited two-way where an edge vanishes (A2, B3). |
| `ReportsModuleArchUnitTest.cs` | `RepositoryPortPattern` for the Reports rule | **B5 check**: the pattern names the interface; no edit unless the rule's own assertion changes. |
| `FlowMetricsModuleLayoutArchUnitTest.cs` | asserts `IsRepositoryContract` of `IRepository`1` | No edit (the interface keeps its name and namespace). |
| `FastWithManyFeaturesArchUnitTest.cs` | name scan for types ending `Repository` or starting `IRepository`` | No edit. |
| `PlatformLaneMembership.cs`, `PlatformLaneUnitTestPlacementTest.cs` | a description string and a file-path entry for `IRepository.cs` | No edit (the file stays in place). |

"Only if the compiler reports CS0051" is stated because the fixtures were read for their class visibility, not compiled; B5's first compile decides.

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTOs, responses, UI pixels, topologies unchanged. Same rows, same includes, same order (including the order a caller composed on the query, see the composition table), same tracked state, same `SingleOrDefault` failure for every named read that replaces a condition, and the same work done in the database (an `Any`, a `Min` or an `OrderBy` the caller put on the query stays in the database query).
- [ ] **Ratchet in the same change**: each slice's oracle fails while a listed type still offends; entries leave in the commit that moves their type; lists only shrink (ADR-268).
- [ ] **Moves separate from edits**: per slice, one commit adds the named reads and adapter tests (new code), a second moves callers (injected type and call names only), a third tidies.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code**, per slice (10 slices): see "Mutation plan".
- [ ] **Architecture docs in the same Story**: `ARCHITECTURE.md` and ADR-270 at A5 and B5, ADR-163 status and ADR-290 at B5 finalize (SSOT list).
- [ ] **No user-facing release notes.**
- [ ] **Terminology**: no new glossary word; named reads use the owner's words (Team, Feature, Work Item, Delivery).
- [ ] **Improve the tests you touch** (D-10).
- [ ] **Full gates once per feature push, not per slice**: `Program.cs` is edited at A5 and in B1 to B5, which forces the full backend integration suite on that push (a `Program.cs` edit changes how every integration host is built, so the host must run the whole backend integration suite before the push; this is the project's standing rule for that file). A: gates after A5. B: gates after B5. Slice-level fast loop in between.
- [ ] **ADR number from `origin/main`**: highest on `origin/main` is 289; ADR-290 is drafted. Re-check `git ls-tree origin/main docs/product/architecture/` before the merge.

## Wave: DESIGN / [REF] Context-map placement (2026-12-03)

- **Contexts touched.** Persistence platform (`Services/Implementation/Repositories`, ADR-270 "stay outside, with an owner":
  `IRepository<T>` and `RepositoryBase<T>`); Work Items (A1, B2); Refinement, Forecasting write-back, Tracker integration connection
  health (A2); Flow metrics (A3, A4, B1); Organisation set-up (`UnitReader` A5, `IUnitReader` B5); Licensing (`LicenseGuardAttribute`
  B5); Access (`ApiKeyService` B4); Promises (`DeliveryMetricSnapshotRecordingHandler` B4); Platform (`DemoDataService` B4,
  `UpdateServiceBase` B5). Every change is a type or a call name inside the file's own context.
- **New edges.** None. B5 adds two members to Organisation set-up's published `IUnitReader` (`Contracts`) and makes `LicenseGuardAttribute`
  read them. The Licensing -> Organisation set-up `Contracts` edge **already exists**: `LicenseGuardAttribute.cs` line 4 uses
  `Modules.OrganisationSetup.Contracts` for `IOrganisationStructureQuery`. B5 therefore adds a new type on an existing edge, not a new edge.
  The Licensing boundary test is still run at B5 to confirm that it counts edges by namespace and not by type (R-7).
- **New terms**: none. **Domain events**: publishes none, reacts to none differently. **UI surface**: none.
- **ADR-270 / `ARCHITECTURE.md` edits**: yes, A5 and B5 (SSOT list). No "target only" mark changes.
- **Improvement backlog check** (`/continuous-improvement before <epic>`): N/A, because this Story is an item of Epic 6507, not a new feature Epic.

## Wave: DESIGN / [REF] Evidence (2026-12-03, ROOT = main checkout)

All by reading source; nothing was compiled or run (the host owns runs). Marked `read`.

| # | Finding | Consequence |
|---|---|---|
| E1 | `RepositoryBase<T>` is `abstract`, public, implements `IRepository<T>`; `GetByPredicate` is `SingleOrDefault(predicate)`, `GetAllByPredicate` is `Where(predicate)` (a lazy `IQueryable`), `Exists(condition)` is `GetByPredicate(...) != null`. `FeatureRepository` overrides `GetAllByPredicate` and `GetByPredicate` (with includes); `WorkItemRepository` overrides `GetAllByPredicate`. (read) | A named read that calls the protected member **inside** the repository inherits the include shape by construction (D-2). `GetByPredicate` throws on two matches; a named read keeps `SingleOrDefault` (R-1). |
| E2 | The S05a source scan finds only `GetAllByPredicate` and only by text; it cannot see a call through `GetByPredicate` or `Exists`. `RepositoryLeakRatchetArchUnitTest.RepositoryDependentsIn` already reads IL with Mono.Cecil (`IlDependencies.DependentsIn`). (read) | The A oracles read IL for **all three** members; the source scan retires at A5 (D-6). |
| E3 | In IL, a call through any role port emits the **declaring** type of the member: `IRepository<T>::GetAllByPredicate` (or `RepositoryBase<T>::...` on a concrete class). (read, C# rule; confirmed by the existing IL tests on `ForecastUpdater` style generic arguments) | One IL rule over the member reference catches a call through `IWorkItemRepository`, `IRepository<WorkItem>`, a method group (`ldftn`) and a concrete class. |
| E4 | `UnitReader` (public sealed, constructor `IRepository<Team>`, `IRepository<Portfolio>`) calls `GetAllByPredicate` 11 times, `CountByConnection<TOwner>(IRepository<TOwner>)` generically; `UnitStore` uses the same two for writes. `Program.cs` registers `IRepository<Team>` as `TeamRepository` and `IRepository<Portfolio>` as a forward of `IPortfolioRepository`. (read) | `UnitReader` needs named reads on the two repositories (D-7). A public class with an `internal` parameter type does not compile (CS0051), so the four adapters become `internal sealed` at B5. |
| E5 | `UpdateServiceBase<TEntity>.UpdateAll` resolves `IRepository<TEntity>` and does `GetAll().ToList()`; subclasses are `TeamUpdater`, `PortfolioUpdater`, `ForecastUpdater` (Team and Portfolio only). `LicenseGuardAttribute.RefuseAboveTheLimit<TEntity>` resolves `IRepository<TEntity>` and does `GetAll().Count()`, for Team and Portfolio only. (read) | Both are production callers the table rules cannot name (the type is a generic argument). B5 moves them to `IUnitReader` (D-8). |
| E6 | `ApiHelpers.GetEntityByIdAnExecuteAction<TResult, TRepo>(IRepository<TRepo> ...)` has no caller; only the `IConnectionReader` overload is used (`WizardsController`, `WorkTrackingSystemConnectionController`). (read) | Delete the two generic overloads at B5; `ApiHelpers` leaves `ApiTypesThatDependOnARepository`. |
| E7 | `Lighthouse.Backend.csproj` has `InternalsVisibleTo Lighthouse.Backend.Tests` and **no** `DynamicProxyGenAssembly2`. 22 test files `Mock<IRepository<...>>`. (read) | An `internal IRepository<T>` can be named by tests but not proxied by Moq without that one attribute (D-4, R-4). |
| E8 | `IPortfolioRepository` has 11 production consumers and none uses an inherited member; the four Forecasting files use only its named reads. (lexical, read) | `IPortfolioRepository` stops extending `IRepository<Portfolio>` with **no consumer change** (B3). |
| E9 | Seven architecture tests name `IRepository`1` as a listed edge or a recognised contract. (read) | They are edited two-way in the slice that removes the edge (R-6). |
| E10 | 25 files under `Tests/Architecture` contain the text `IRepository` (16 contain `IRepository<`); each is given a disposition in "Architecture tests that name `IRepository`" below. (read, `grep -rlE IRepository`) | No file is left unclassified. |
| E11 | Six call sites compose more on the query than a filter (an `OrderBy`, a `Select` then `Min`, an `Any`); the others materialise at once (`ToList`, `AsEnumerable`). See the composition table. (read, every site) | Each named read carries that composition into the database query (D-2). |

## Wave: DESIGN / [REF] Decisions

Paradigm: **object_oriented**, ports and adapters (project authority; `construction:design-paradigm-projection`). Ports are
interfaces, repositories are the driven adapters that hold their entity's queries, decisions about one entity's data stay on the
entity. No decision moves into an application service: a named read is a data-access question and lives on the repository that
owns the table. Status: all **RECOMMENDED** (AFK).

| # | Decision | Reason, alternatives rejected |
|---|---|---|
| D-1 | **Two features, ten slices (A: five, B: five).** Split on "no caller asks for a condition" (A) versus "ports do not inherit the generic interface" (B). | The nwdes limit is 5 slices a feature. A ends in a state that stands alone (the condition members are protected, the compiler enforces it); B needs A but A needs nothing from B. Rejected: one feature of five coarse slices, each over a day (A1 alone has 13 files; B5 has 14). |
| D-2 | **A named read is a public method on the owning repository that calls the protected condition member inside the class.** It returns the same type the caller used (materialised `IReadOnlyList<T>`, or `T?`, or `bool`/`int` where only that is read), never `IQueryable`, `Expression`, `Func` or `Action`. A read that replaces `GetByPredicate` keeps `SingleOrDefault`. **A read keeps in the database whatever the caller chained on the query**: an ordering, a `Select` then `Min`, an `Any` (composition table; six call sites). Names come from the owner's words (`TransitionsOfWorkItem`, `OpenSpellOf`, `SnapshotOfOwnerAt`), chosen by the crafter from the call site, not listed here. Where an existing named read already returns what the caller needs (`IWorkItemRepository.ItemsOfTeam`, `IFeatureRepository.FeaturesWithReferenceIds`, `IFeatureBlockedTransitionRepository.GetOpenSpell`), **reuse it** after checking includes, order and tracking. | One owner of the include shape (E1); equality with today by construction (the S05e D-2 idea). Where a caller materialised at once (`ToList`, `AsEnumerable`) a returned list is equivalent; where it chained `OrderBy`, `Min` or `Any` on the query (composition table), the read performs that in the database, so rows loaded, order and cost stay as they are. Rejected: a query object or `Specification<T>` per capability (a renamed predicate, brings `Expression` back to the port); a read per call site without reuse (duplicates `ItemsOfTeam`). |
| D-3 | **End state of the condition members: removed from `IRepository<T>` and `protected` on `RepositoryBase<T>`**, for all three: `GetAllByPredicate`, `GetByPredicate` and `Exists(Expression)`. The two `FeatureRepository` and the one `WorkItemRepository` overrides become `protected override`. | The brief names only `GetAllByPredicate`; the other two are the same leak (E1, premise check), and `Exists(condition)` has no production caller, so protecting it costs nothing. **Guarantee ceiling, stated:** `protected` is enforced by the compiler for every type that does not derive from `RepositoryBase<T>`; that is the one law here that is a compile error. Everything else (who may hold `IRepository<T>`) stays an architecture test, because ADR-289 keeps one assembly and `internal` is visible to all of it (ADR-163 said the same). Rejected: removing the members outright (the repositories use them; protected keeps one owner); leaving `GetByPredicate` public (a second door to the same table). |
| D-4 | **`IRepository<T>` becomes `internal`, not deleted**, at B5, with the nine remaining members (`Add`, `ApplyConcurrencyTokenForEdit`, `GetAll`, `GetById`, `Remove(int)`, `Remove(T?)`, `Update`, `Save`, `Exists(int)`). It stays the contract of `RepositoryBase<T>`, the four persistence adapters and the composition root, and tests reach it through the existing `InternalsVisibleTo`. One line is added to the csproj: `InternalsVisibleTo DynamicProxyGenAssembly2`, so Moq can proxy it (22 test files mock it today). | Deleting it forces 141 + 103 + 45 test files that seed through `IRepository<Team>`, `<Portfolio>`, `<Feature>` onto some other route with no consumer benefit and a risk of changing the tracked state they seed with. `internal` makes it unnameable outside the assembly (so `Lighthouse.Clients` or a future assembly cannot depend on it) and removes the public inheritance path. Rejected: delete it (cost without benefit); keep it public (the Epic DoD line would hold only by a test). Epic DoD wording "no production code depends on generic `IRepository<T>`" is read, as in S05e, as "no production code outside the composition root, the repository classes and the persistence adapters" (B5 oracle). |
| D-5 | **Each role port declares only the members its production consumers use, by the same signature; nothing else is inherited.** Target (lexical, from the measured consumers; the compiler decides at B1 to B4): `IFeatureRepository`: `GetAll`, `GetById`, `Save`, `Add`. `IWorkItemRepository`: `GetAll`, `Add`, `Update`, `Remove(int)`, `Save`. `IWorkItemStateTransitionRepository` and `IFeatureStateTransitionRepository`: `Remove(T)` (the method-group use), `Save`. `IWorkItemBlockedTransitionRepository` and `IFeatureBlockedTransitionRepository`: `Add`, `Update`, `Save`. `IDeliveryRepository`: `GetById`, `Add`, `Remove(int)`, `Save`, `ApplyConcurrencyTokenForEdit`. `IDeliveryMetricSnapshotRepository`: `Save`. `IApiKeyRepository`: `GetAll`, `GetById`, `Add`, `Remove(int)`, `Exists(int)`, `Save`. The four snapshot ports: `Add`, `Save`. `IPortfolioRepository`: none. A repository class keeps its public `RepositoryBase<T>` members, which implement the declared ones implicitly. | The point of the Story is that a read-only caller cannot write and that no caller can remove what it never removes. A member a consumer does not use is not declared (no speculative fat port: a member is declared only when a consumer needs it). Production consumers keep compiling without edits where they use declared members; the churn is in tests that used an undeclared member (D-11). Rejected: re-declaring all nine on every port (a renamed `IRepository<T>`, the S05e rejection). |
| D-6 | **Ratchet shape: one shared IL rule per feature, one oracle file per slice, a fixture per way of depending.** A: `RepositoryConditionCallRule` finds a call, `callvirt` or `ldftn` to `GetAllByPredicate`, `GetByPredicate` or `Exists(Expression)` declared on `IRepository<>` or `RepositoryBase<>` in any type that is not a `RepositoryBase<>` subclass; the slice's oracle runs it over the slice's types and asserts none. B: `RolePortRule.InheritsTheGenericRepository(type)` (assignable to any `IRepository<>` instance, directly, through another interface or through two bases). The S05a source scan (`FilesThatCallGetAllByPredicate` and its 14 scan tests) **retires at A5** because the compiler now enforces it; `ApiTypesThatDependOnARepository` stays (controllers on role ports are not this Story). The A1 to A4 oracles stay as approved history and are named removal candidates at the Epic wrap-up: once the compiler enforces the same law, a check that no longer earns its test-host cost is better deleted than kept (the project's rule that a test which proves nothing the build does not already prove is deleted rather than kept). | The shape the previous Story used for connections, and the existing `SmallTablePortsRule`. Retiring the source scan and keeping the IL rule per slice avoids both an unenforced list and a duplicate of the compiler. Architecture classes load a very large test host (about 13 GB): the A and B rules share one module read per class and run one at a time. |
| D-7 | **`UnitReader` reads through named methods on `TeamRepository` and `PortfolioRepository`, taken as the concrete classes.** The 11 lines become `TeamsOnConnection`, `PortfoliosOnConnection`, `AnyOnConnection`, `CountsByConnection`, `All` style reads on the repositories (names by the crafter); `Program.cs` registers the two classes by type and forwards `IRepository<Team>`, `IRepository<Portfolio>` and `IPortfolioRepository` to the same scoped instance, as `ConnectionHealthVerdictRepository` is registered today. `UnitStore` is unchanged (it writes through `IRepository<>`, an allowed home). | The adapter is the allowed holder of a repository; it must not hold a member that becomes `protected`. A new `ITeamRepository` would be an interface with one caller (rejected, `nw-code-design-oo` 1.8). Plain `LighthouseAppContext` queries in the adapter would copy the include shape and leave two owners (S05e rejection of the same option). |
| D-8 | **Generic users move onto `IUnitReader`.** `UpdateServiceBase<TEntity>` gets one new method, `protected abstract IReadOnlyList<TEntity> StoredEntities(IServiceScope scope);`. `UpdateAll()` keeps creating its own scope with `CreateServiceScope()` (today it resolves `IRepository<TEntity>` from that scope with `GetServiceFromServiceScope<IRepository<TEntity>>(scope)`); it now calls `StoredEntities(scope)` with that same scope and iterates the result as it iterates `repository.GetAll().ToList()` today. Each subclass resolves `IUnitReader` from the scope it is handed and returns the entities: `TeamUpdater` returns `GetServiceFromServiceScope<IUnitReader>(scope).AllTeams()`, `PortfolioUpdater` and `ForecastUpdater` return `...AllPortfolios()`. The base class then holds no repository; `LicenseGuardAttribute` reads `IUnitReader.TeamCount()` and `PortfolioCount()` (two **new** members on the published `IUnitReader`, counted by the database). `ApiHelpers`' generic overloads are deleted. | Consumer need, not a speculative member (E5). `AllTeams()` may load more than `GetAll()` does today (includes): checked at B5 (R-3); if it does, the updaters get a narrower `Ids and LastUpdatedOn` read instead of widening. Rejected: `AllTeams().Count` for the guard (loads a graph to count); `TeamCountsByConnection().Values.Sum()` (drops units with no connection if any exist; unmeasured). |
| D-9 | **The four Forecasting readers of `IPortfolioRepository` stay on it** (S05c OQ-2). | They already use only named reads (E8); once `IPortfolioRepository` stops extending `IRepository<Portfolio>` (B3) they are narrowed by role with no edit. A Forecasting-owned read port would copy four signatures and add a registration for no consumer gain. Follow-up improvement item, not this Story: "portfolio graph reads as a Forecasting or Work Items read port", to weigh at S09a when the contracts are drawn. |
| D-10 | **Improve the tests you touch.** A touched unit-test class mocks the narrowed port, not `IRepository<T>`; a touched `HostUsersStillToMove` row moves down to the service port (`ServicePortHarness`) or unit level in the same commit. The repository tests that called a condition member directly (`RepositoryBaseTest`, `FeatureRepositoryTest`, the three container parity tests, `RepositoryConditionLookupOnBothProvidersTests`) become tests of the named reads plus **one test-owned subclass** exposing the protected member where the base behaviour itself is the subject. Parity tests use LINQ over `LighthouseAppContext` as the independent oracle, not the repository. | Skill rule 7; "A check that cannot fail is not a check" (an oracle must not call the member it checks). |
| D-11 | **Test seeding after B.** A test that needs a member its role port no longer declares resolves the same scoped instance as `IRepository<T>` (internal, `InternalsVisibleTo`). For entity types with no `IRepository<T>` registration today (`WorkItem`, the four transitions, `Delivery`, `DeliveryMetricSnapshot`, `ApiKey`, the four snapshots), `Program.cs` or the module registers the repository class by type and forwards **both** the role port and `IRepository<T>` to it, one instance per scope (the pattern at `Program.cs` 1273 to 1290). Added only when a compile error asks for it. | The 162 container-resolving test files stay container-driven and keep the scoped unit of work. Rejected: a seeding helper over `LighthouseAppContext` (changes tracked state, a few hundred edits); declaring the test's members on the port (tests would dictate the port). |
| D-12 | **ADR: a new ADR-290, Proposed, plus a status change on ADR-163 at finalize.** ADR-163 stays as it is in substance (its decision, the `RecordableDeliveries` marker, is one instance); at B5 finalize its Status moves from Proposed to **Accepted** with one added line pointing to ADR-290. ADR-290 moves to Accepted with the maintainer's yes at the same step. | ADR-163 decides one feature's question (archived Deliveries) and its Context, Decision and Consequences are specific to it; the brief's rule is a different decision (the condition members are protected, the role ports declare only what they use, the generic interface is a persistence detail) with different alternatives. A generalising note on ADR-163 would bury it. Rejected: edit ADR-163 only (the catalogue allowed it; loses the alternatives and the guarantee ceiling). |
| D-13 | **Formal verification: no model** (see "Self-falsification, formal"). | Every claim is a structural law over compiled IL or a pure data equality; no shared state, protocol, concurrency or crash window is added. |
| D-14 | **Pushes.** A: one push after A5 (gates once). B: one push after B5. `Program.cs` is edited at A5 and across B, which forces the full backend integration suite; B1 to B4 do not push alone. | One full run per feature instead of five. A slice that is GREEN on the fast loop and its oracle is committed locally. |

## Wave: DESIGN / [REF] Slices

Two nwdes features, **five slices each** (at most 5; each one consumer group, shippable and green; commits local until the push in D-14).
Oracle files are new `Architecture` tests, one file per slice, under `Lighthouse.Backend.Tests/Architecture/RepositoryConditions/` (A) and
`.../RolePorts/` (B). Shared test support (owner: the acceptance designer, because they are test files): `RepositoryConditionCallRule` and its
fixtures (A1, extended, never edited after approval), `RolePortRule` and its fixtures (B1).

Test commands share one prefix, from the checkout root: `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~<one term>"`
(a single term, no OR, never a bare `TestCategory=Integration`). Architecture classes load a very large test host: run them plainly, as a
background job per the long-command rule, then `dotnet build-server shutdown`. Fast loop: `Lighthouse.Backend/Test-Fast.ps1` (builds first).

### Feature A: `story-6375-s05g-getallbypredicate-protected`

| Id | Delivers (plain words) | Production targets (files; **count**) | Oracle (RED before: a listed type still asks for a condition) |
|---|---|---|---|
| **A1** (walking skeleton) | The Work Items module reads its work items, features and transitions by name; the shared IL rule and its fixtures exist. | **13.** EXTEND `Modules/WorkItems/Application/WorkItemService.cs`, `.../Policies/WorkItemBlockedTransitionCaptureHandler.cs`, `.../Policies/WorkItemBlockedTransitionCloseHandler.cs`, `Services/Interfaces/Repositories/IWorkItemRepository.cs`, `IFeatureRepository.cs`, `IWorkItemStateTransitionRepository.cs`, `IFeatureStateTransitionRepository.cs`, `IWorkItemBlockedTransitionRepository.cs` and the five matching repository classes in `Services/Implementation/Repositories/`; the entries of `FilesThatCallGetAllByPredicate` for `WorkItemService.cs` leave `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` (9 to 8). Reuse first: `ItemsOfTeam`, `FeaturesWithReferenceIds`. | `<arch>.RepositoryConditions.WorkItemsAskTheirRepositoriesByNameArchUnitTest`: `RepositoryConditionCallRule` over the Work Items `Application` namespace finds no call; fixtures name each way (call on a role port, on `IRepository<T>`, inside a lambda, inside an async method, on a `GetRequiredService<>` result, a method group, a concrete class). |
| **A2** | Refinement, write-back, connection health and the three metrics and feature controllers read by name. | **9.** EXTEND `Modules/Refinement/Application/RefinementList.cs`, `Modules/Forecasting/Application/WriteBack/WriteBackTriggerService.cs`, `Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs`, `API/FeaturesController.cs`, `API/TeamMetricsController.cs`, `API/PortfolioMetricsController.cs`, `Services/Implementation/Repositories/ConnectionHealthVerdictRepository.cs`, `Modules/FlowMetrics/Application/IBlockedCountSnapshotRepository.cs` + its repository (a read of the snapshot of an owner at a date). Edit: four entries leave the S05a list (8 to 4: `RefinementList`, `WriteBackTriggerService`, `FeaturesController`, `TeamMetricsController`). | `<arch>.RepositoryConditions.ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest`: the rule over the six types, none calls; a fixture per way as in A1 is reused, not copied. |
| **A3** | Flow metrics reads snapshots, work items and features by name. | **15.** EXTEND `Modules/FlowMetrics/Application/BlockedCountSeriesBuilder.cs`, `OverTimeFillTarget.cs`, `.../Policies/BlockedCountSnapshotRecordingHandler.cs`, `PercentileSnapshotWriter.cs`, `ProcessBehaviorSnapshotWriter.cs`, `WithinSleSnapshotWriter.cs`; the four snapshot ports in `Modules/FlowMetrics/Application/` and their four repositories in `.../Adapters/Persistence/` (a find-by-owner-and-day read each; the series reads exist; `IBlockedCountSnapshotRepository` also gets the ordered between-two-days read for `BlockedCountSeriesBuilder`); `IWorkItemRepository` and `IFeatureRepository` for the two `OverTimeFillTarget` reads (two `MIN`-in-the-database reads: the earliest closed instant of a team's work items, and of a Portfolio's Features; see the composition table). Edit: two entries leave the S05a list (4 to 2: `BlockedCountSeriesBuilder`, `OverTimeFillTarget`). | `<arch>.RepositoryConditions.FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest`: the rule over Flow metrics' `Application` namespace minus the two demo handlers; none calls. **Adapter test (the observable behaviour):** the between-two-days read of `IBlockedCountSnapshotRepository` is asserted on SQLite with rows inserted out of day order, rows of another owner and another owner type on the same days (they must not appear), and a same-day second row for the same owner, which the unique index must refuse (a tie cannot be stored; the test asserts the refusal, so a regression to an unordered or tie-tolerant query shows as a wrong order or an accepted duplicate); the expected order is built from the seeded days, not from the repository. The earliest-closed reads are asserted against `MIN` computed in memory over the seed, with no closed item (`null`) and with items of another team or Portfolio excluded. |
| **A4** | The two demo backfill handlers read by name. | **4.** EXTEND `Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs`, `DemoPercentilesBackfillHandler.cs` and the reads their ports lack (a series of one owner within a window; the existing `GetSeries`/`GetLatestAtOrBefore` are reused where the rows match). Edit: the last two entries leave the S05a list (2 to 0 on the source scan). | `<arch>.RepositoryConditions.DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest`: the rule over the two types; none calls. The comment in the handler about `SingleOrDefault` versus a whole-window `Any` is the behaviour the crafter must keep: each existence read stays an `Any` in the database, and an adapter test seeds two matching rows and asserts `true` without an exception (a `SingleOrDefault`-based read would throw). |
| **A5** | **The condition members are protected.** `GetAllByPredicate`, `GetByPredicate` and `Exists(Expression)` leave `IRepository<T>` and are `protected` on `RepositoryBase<T>`; `UnitReader` reads by name; the source scan retires. | **8 plus tests.** EXTEND `Services/Interfaces/Repositories/IRepository.cs`, `Services/Implementation/Repositories/RepositoryBase.cs`, `FeatureRepository.cs` and `WorkItemRepository.cs` (`protected override`), `TeamRepository.cs`, `PortfolioRepository.cs` (named reads for `UnitReader`), `Modules/OrganisationSetup/Adapters/Persistence/UnitReader.cs`, `Program.cs` (register the two classes by type, forward the interfaces, D-7). Test edits: delete `FilesThatCallGetAllByPredicate`, its scan helpers and its 14 scan tests from `RepositoryLeakRatchetArchUnitTest`; re-wire the repository tests in D-10. | `<arch>.RepositoryConditions.ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest`: by reflection, `RepositoryBase<>` has the three members as `IsFamily` (protected) and no public one; `IRepository<>` declares none; the IL rule over the whole assembly finds no call outside `RepositoryBase<>` subclasses. The compile of the production project is the primary check ("calling it outside a repository does not compile"). |

S05a bookkeeping: `FilesThatCallGetAllByPredicate` holds 9 entries now; the crafter deletes each entry in the commit that moves its file, so the
list reads 9 -> 8 (A1, `WorkItemService`) -> 4 (A2: `RefinementList`, `WriteBackTriggerService`, `FeaturesController`, `TeamMetricsController` leave)
-> 2 (A3: `BlockedCountSeriesBuilder`, `OverTimeFillTarget` leave) -> 0 (A4: the two demo handlers leave) -> the whole source scan is deleted (A5).
The oracle measures the exact list; these are the plan numbers.

### Feature B: `story-6375-s05g-b-roles-without-irepository`

| Id | Delivers (plain words) | Production targets (files; **count**) | Oracle (RED before: the port still extends `IRepository<T>`) |
|---|---|---|---|
| **B1** (walking skeleton) | The four Flow metrics snapshot ports no longer inherit the generic interface; `RolePortRule` and its fixtures exist. | **5.** EXTEND `Modules/FlowMetrics/Application/IBlockedCountSnapshotRepository.cs`, `IPercentilesOverTimeSnapshotRepository.cs`, `IProcessBehaviorSnapshotRepository.cs`, `IWithinSleSnapshotRepository.cs` (declare `Add`, `Save`), `Modules/FlowMetrics/FlowMetricsModule.cs` (forward `IRepository<T>` where tests need it, D-11). | `<arch>.RolePorts.FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest`: none of the four is assignable to any `IRepository<>`; fixtures: a direct base, a base through another interface, two bases (as `IFeatureRepository` has), a generic constraint. |
| **B2** | The Work Items family of ports declares what it uses. | **6.** EXTEND `IWorkItemRepository.cs`, `IWorkItemStateTransitionRepository.cs`, `IFeatureStateTransitionRepository.cs`, `IWorkItemBlockedTransitionRepository.cs`, `IFeatureBlockedTransitionRepository.cs`, `Program.cs` (forwards, D-11). | `<arch>.RolePorts.WorkItemPortsAreNotTheGenericRepositoryArchUnitTest`: the five ports. |
| **B3** | The Feature and Portfolio ports declare what they use; the four Forecasting readers are unchanged. | **3.** EXTEND `IFeatureRepository.cs` (keeps `IFeatureListReader`), `IPortfolioRepository.cs` (no inherited member), `Program.cs` (forward `IRepository<Feature>` and `IRepository<Portfolio>` to the class). | `<arch>.RolePorts.FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest`: the two ports. |
| **B4** | The Delivery, API-key and snapshot ports declare what they use. | **4.** EXTEND `IDeliveryRepository.cs`, `IDeliveryMetricSnapshotRepository.cs`, `IApiKeyRepository.cs`, `Program.cs`. Edit: boundary lists lose the `IRepository`1` rows for `ApiKeyService`, `DeliveryMetricSnapshotRecordingHandler`, `DemoDataService` if the type no longer reaches the contract (E9). `ConnectionHealthVerdictRepository` stays a concrete class (R-T8, S09a). | `<arch>.RolePorts.DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest`: the three ports. |
| **B5** | **`IRepository<T>` is `internal`**; the generic users and the four adapters are brought in line; the global guard is the end state. | **14.** EXTEND `IRepository.cs` (`internal`), `Services/Implementation/BackgroundServices/Update/UpdateServiceBase.cs`, `TeamUpdater.cs`, `PortfolioUpdater.cs`, `Modules/Forecasting/Adapters/Background/ForecastUpdater.cs`, `Modules/Licensing/Adapters/Http/LicenseGuardAttribute.cs`, `Modules/OrganisationSetup/Contracts/IUnitReader.cs` (`TeamCount`, `PortfolioCount`) and `Adapters/Persistence/UnitReader.cs`, `UnitStore.cs` (`internal sealed`), `Modules/TrackerIntegration/Adapters/Persistence/ConnectionReader.cs`, `ConnectionStore.cs` (`internal sealed`), `API/APIHelpers.cs` (delete two overloads), `Lighthouse.Backend.csproj` (`DynamicProxyGenAssembly2`), plus the boundary lists of E9 (`ApiTypesThatDependOnARepository` 11 to 10). | `<arch>.RolePorts.NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest`: assembly-wide, for **any** `T`, only `Program`, the repository classes and `Modules.<m>.Adapters.Persistence` types reference `IRepository<>`; `IRepository<>.IsNotPublic`; no public type has a public member whose signature names it; the ports are still free of `IQueryable`, `Expression`, `Func`. |

Which tests move: found by the compile in each slice. A test using only declared members does not change. Expected shape (lexical): of the 293 files, the
94 that build a `Mock<` of a role port change only if the mocked setup names an undeclared member; the 162 that resolve a role port to seed change
only where they call an undeclared member (they resolve `IRepository<T>` instead, D-11); the 22 that mock `IRepository<` itself keep working with the
`DynamicProxyGenAssembly2` line. Every test edit is mechanical (a type name and a registration); none changes what a test asserts.

### Prefactoring (one decision per touched file; "touched" = a file a slice edits)

Every production target was read for its top-level types (regex over type declarations, then read for the two files that showed more than one).

| File | Slice | Decision |
|---|---|---|
| `Modules/WorkItems/Application/WorkItemService.cs` | A1 | **not-applicable**: one top-level type, `WorkItemService`; the eight records at the end are nested and private (`FetchShape`, `SettledParents`, `RemoteFetch`, `IdentityScan`, `SyncedItem`, `RemoteFeatureFetch`, `SyncedFeature`, `FeatureWithTransitions`) and belong to its sync logic, left as they are. |
| `Modules/FlowMetrics/Application/PercentileSnapshotWriter.cs` | A3 | **not-applicable**: one top-level type; `PercentileReadings` is a nested private record. |
| Every other production target (the 12 repository classes and 14 ports in `Services/` and `Modules/FlowMetrics`, `RefinementList`, `WriteBackTriggerService`, `ConnectionHealthService`, `ConnectionHealthVerdictRepository`, the three controllers, `BlockedCountSeriesBuilder`, `OverTimeFillTarget`, `BlockedCountSnapshotRecordingHandler`, `ProcessBehaviorSnapshotWriter`, `WithinSleSnapshotWriter`, the two demo handlers, `IRepository`, `RepositoryBase`, `TeamRepository`, `PortfolioRepository`, `UnitReader`, `UnitStore`, `UpdateServiceBase`, `TeamUpdater`, `PortfolioUpdater`, `ForecastUpdater`, `LicenseGuardAttribute`, `ApiHelpers` (static class), `ConnectionReader`, `ConnectionStore`, `IUnitReader`, `Program`) | A1 to B5 | **not-applicable**, each: it holds one top-level type (read). No split-now, no sum-type, no generated file. |
| `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` | A1, A5 | **not-applicable**: one top-level type (its fixtures already sit in `RepositoryLeakRatchetFixtures.cs`, `RatchetFixtures` namespace); at A5 it shrinks by deleting the source scan half. |
| New files (ports' new methods are not files; the oracle files, `RepositoryConditionCallRule`, `RolePortRule` and their fixtures) | A1 to B5 | one type per file by construction; never an entry of their own. |
| Re-wired test files (compile-found; counts above) | A1 to B5 | **per file, decided by the acceptance designer or crafter on reading it at the touch**, default `not-applicable` (one test class per file is the repository norm). A touched test file that holds several top-level types is `split-now` for that file, in a separate commit before the edit. A set found by the compiler cannot be listed at DESIGN; this is named, not skipped. |

No prefactoring move is declared: nothing the slices touch needs reshaping first, and no existing oracle is selected for one.

## Wave: DESIGN / [REF] Cross-cutting, no silent N/A

| Item | Answer |
|---|---|
| RBAC | N/A, because no route, policy, claim or `IRbacAdministrationService` call changes (`[RbacGuard]` attributes untouched) and nothing fetches `/api/latest/authorization/my-summary`. Checked by `EveryActionDeclaresItsAccessArchitectureTest` and the RBAC `Tests.API` classes staying green. |
| Lighthouse-Clients (CLI, MCP) | N/A: no route, payload or error code changes. |
| Website marketing surface | N/A: no user-visible capability; no asset under `docs/assets/` changes. |
| Usage data (DEVOPS question) | N/A, because the Story changes nothing a user sees or uses, so no event could count use. No `UsageDataEventName` is appended; `docs/settings/usagedata.md` is untouched. |
| UI sketch | N/A: no view, no copy, no layout. The loading and failure looks rule applies to views that fetch data: none is new or changed. |
| Frontend | **None** in any slice. |
| Docs prose (`docs/`) | N/A for user docs. Architecture docs yes (A5, B5): see SSOT list. |
| Screenshots, demo data | N/A: no screen changes; `DemoDataService` writes through the same members (covered by `DemoDataServiceTest`); the two demo backfill handlers change in A4 and keep their output (their tests are the proof). |
| Migrations | N/A: no entity, mapping or column changes; no EF migration; the `CreateMigration` script is not run. |
| Context map / glossary | Done above. No new term; ADR-270 edit at A5 and B5. |
| Release notes | N/A; written at /release. |
| Platform, deployment | N/A: no configuration key, endpoint, background job or runtime topology changes. |
| Mutation | See "Mutation plan". |

### Wave: DEVOPS

No platform risk: a behaviour-free in-process refactor, no deployable, pipeline, configuration or topology changes (the platform lens is not
applied, and the wave is only this section). **Usage-data event: N/A**, because the Story changes nothing a user can see or use, so no event would show a
feature being used (same answer as S05c, S05e and S05h). Rollback is a revert of the slice commits; no persisted data changes. The one
build-metadata change is the `InternalsVisibleTo DynamicProxyGenAssembly2` line at B5; it exposes internals only to Moq's proxy assembly, which
already runs in the test process.

### Mutation plan

Per slice (10 slices; "mutation per slice for multi-slice features"), on frozen code, last, after the slice's review is accepted. Backend
Stryker.NET only (frontend N/A: no frontend file changes). Config under `docs/feature/<feature>/mutation/<slice>.json`; the mutate list is the
slice's changed production files; `test-case-filter` names the slice's unit-test namespaces plus the adapter tests and keeps
`FullyQualifiedName!~API.Integration`; the acceptance suite is left out except the port-level classes the slice names. The named reads carry the
real mutants in A1 to A4 and are killed by adapter tests with an independent oracle (D-10); A5 and B1 to B5 are declarations and type swaps with few
mutants. Minimum kill rate 80 %. A `CompileError` mutant counts as untested, not killed. Survivors are killed with targeted tests, not repeated
long runs. Check `ps` for an orphaned Stryker or `testhost` process before each run.

## Wave: DESIGN / [REF] Self-falsification (counterexamples attempted against this design)

| # | Counterexample tried | Result |
|---|---|---|
| 1 | "`protected` on `RepositoryBase<T>` is the same as `internal` ADR-163 distrusted: anything in the assembly can reach it." | Refuted for the condition members: `protected` is not `internal`; a type that does not derive from the repository cannot call it, in the same assembly (compile error CS0122). Confirmed **not** true for `IRepository<T>` being `internal` (D-4): there the guard is the B5 test, and the guarantee ceiling says so. |
| 2 | "Making `GetByPredicate` protected changes behaviour for a caller that relied on `SingleOrDefault` throwing." | A real risk, kept visible (R-1): the named read keeps `SingleOrDefault`; the adapter test seeds two matching rows and asserts the same exception. The demo handler comment about `GetAllByPredicate` versus `GetByPredicate` (`SingleOrDefault`) is the known case. |
| 3 | "A named read that calls `Where` itself bypasses the `FeatureRepository` override and loses includes." | Refuted by D-2: the read calls the protected virtual member, so the override (with its includes) answers; the adapter test asserts a navigation is loaded where today it is. |
| 4 | "The IL rule misses a call through a method group or a delegate." | The rule reads `ldftn` and `call`/`callvirt` operands (E3); fixtures include a method group. If a fixture is not named, the first RED is the fixture, and support is extended before anything moves. |
| 5 | "A generic caller (`UpdateServiceBase`, `LicenseGuardAttribute`) hides the table type, so a per-table rule never sees it." | Real, and why B5's guard is for any `T` (E5). The A oracles are keyed on the **member**, not the table, so a generic caller of a condition member would be named too. |
| 6 | "`internal IRepository<T>` breaks 22 test files that mock it." | Refuted by the one attribute (E7), not by hope: the first run of B5 mocks one `IRepository<Team>` fixture; if Moq cannot proxy it the line is wrong and B5 stops (R-4). Not executed at DESIGN. |
| 7 | "A role port that no longer declares `Remove` breaks a consumer the lexical script missed (a method group, a `GetRequiredService` result)." | Plausible (limits above); the compiler is the exact check and the first act of B1 to B4 is removing the base and reading the errors; a missed member is declared where it is used, never inherited. |
| 8 | "Dropping `Exists(Expression)` and `ApplyConcurrencyTokenForEdit` from ports hides a still-needed path." | `Exists(Expression)` has no production caller (measured). `ApplyConcurrencyTokenForEdit` stays on `IDeliveryRepository` (used by `DeliveriesController`), and on the S05e connection store (unchanged). |
| 9 | "Registering the repository class by type and forwarding creates two instances per scope and two units of work." | Refuted by design: `AddScoped<Class>()` plus forwards that resolve the class give one instance per scope; this is how `ConnectionHealthVerdictRepository` and `IFeatureListReader` are registered today (Program comment: a second `FeatureRepository` would be a second unit of work). |
| 10 | "The behaviour-free promise is false somewhere." | Every named read delegates to the same protected member on the same scoped context (E1, D-2); the deliberate differences are a materialised list instead of a lazy query (equivalent only where the caller materialised at once; the six call sites that compose an ordering, a minimum or an existence test on the query keep that work in the database, composition table) and `UpdateServiceBase`'s source (R-3). The first draft claimed that no caller composes; it was wrong for `BlockedCountSeriesBuilder` and found by the review. Not executed: read, and proven by the existing tests plus the adapter tests the host runs. |

**Formal verification (per claim).** Skill `nw-solution-architect-formal-verification` read this turn. No checker was run and none is needed; the reason is stated per claim.

| Claim | Model? | Reason / checker |
|---|---|---|
| Each named read equals the condition read it replaces (rows, includes, order including any ordering the caller composed on the query, tracked state, `SingleOrDefault` failure on two matches, existence and minimum computed in the database) | No model for it: no shared state, protocol, concurrency or crash window is added; one call to the same protected member on the same scoped context. | Adapter tests on SQLite in memory, and on Postgres where a provider-parity class exists, with an independent oracle: LINQ over the seeded full set. Broad-law form: a seeded `Random` generator over 0 to 30 rows of the entity, with key collisions across owners and days, expected = the filter applied in memory to the seed, never the repository; the seed is printed on failure for replay; the test project has no property library, so the shrinking is a halving loop written in the test (not executed at design time). |
| No type outside a `RepositoryBase<>` subclass calls a condition member (A) | A structural law over compiled IL, not over runtime states. | The IL scan (Mono.Cecil, `IlDependencies`) with a fixture per way of depending; at A5 the **compiler** is the checker and the test is a reflection check of member accessibility. |
| No role port is assignable to any `IRepository<>` (B1 to B4); no production type outside the allowed homes references it (B5) | A structural law over types. | `RolePortRule` by reflection and the assembly-wide IL scan; fixtures per way of extending. |
| Liveness | No liveness claim: no new scheduling, queue or background work. | n/a |

Runtime status of each claim: `DESIGNED_NOT_BUILT` (named reads, rules and tests do not exist yet). DESIGN axis: PASS for structure; proof axis:
`INDETERMINATE` until the host runs the oracles. **Type strength:** after A5, a condition crossing a repository's public surface does not compile;
after B5, `IRepository<T>` cannot be named outside the assembly and no role port inherits it. **Constructive exclusions:** `protected` for the conditions; the
declared member lists of the ports. **Property-based testing:** one broad law per named-read family (above). **Bypasses left open:** same-assembly
`internal` visibility of `IRepository<T>` (guarded by the B5 test only, ADR-289), reflection, direct `LighthouseAppContext` use by services (out of scope:
`DbContextComesFromAScopeGuardTest` exists and they are not repository consumers), raw SQL, and `ConnectionHealthVerdictRepository`, a concrete class held by an
Application service (Tracker integration's boundary list keeps one entry for its own verdict records, R-T8 in ADR-270). Test time: default per-test budgets, no derogation requested, none needed (SQLite in memory; the architecture classes share one
module read each; they are the heavy ones).

## Wave: DESIGN / [REF] Public-oracle chains (one per slice)

Observer for every row: the maintainer and CI. Stimulus: the quoted `dotnet test` argv (prefix above). No slice needs unrelated stimuli or independent results.

| Slice | User observation | Stimulus (`--filter "FullyQualifiedName~..."`) | Independent expected observation | Falsifier |
|---|---|---|---|---|
| A1 | The Work Items module asks no repository for a condition. | `WorkItemsAskTheirRepositoriesByNameArchUnitTest` | IL rule lists no call from the Work Items `Application` types; fixture types are each named. | Re-adding `workItemRepository.GetAllByPredicate(...)` to `WorkItemService` fails the scan naming it. Replacing a named read with `Where` over `GetAll` is caught by the adapter test (rows or includes differ). |
| A2 | Six readers and controllers ask by name. | `ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest` | None of the six calls a condition member. | Re-adding a `GetByPredicate` to `ConnectionHealthService` fails it. |
| A3 | Flow metrics asks by name. | `FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest` | None of the six types calls. | A `GetByPredicate` in a snapshot writer fails it. Dropping the `ORDER BY` from the between-two-days read fails the adapter test on the out-of-order rows. |
| A4 | The demo handlers ask by name. | `DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest` | The two types do not call; the demo-data tests stay green. | Re-adding a call fails it. |
| A5 | Calling a condition member outside a repository does not compile; `UnitReader` answers as before. | `ConditionMembersAreProtectedOnTheRepositoryBaseArchUnitTest`, plus `dotnet build` | `RepositoryBase<>` members are `IsFamily`; `IRepository<>` declares none; the assembly scan is empty. | Making `GetByPredicate` public again, or declaring it on `IRepository<T>`, fails it; `UnitReader` calling `teams.GetAllByPredicate` fails the build. |
| B1 | The four snapshot ports do not inherit the generic interface. | `FlowMetricsSnapshotPortsAreNotTheGenericRepositoryArchUnitTest` | None assignable to `IRepository<>`. | Re-adding `: IRepository<BlockedCountSnapshot>` fails it naming the port. |
| B2 | The Work Items ports do not. | `WorkItemPortsAreNotTheGenericRepositoryArchUnitTest` | Same for five ports. | As B1. |
| B3 | The Feature and Portfolio ports do not. | `FeatureAndPortfolioPortsAreNotTheGenericRepositoryArchUnitTest` | Same for two ports. | As B1. |
| B4 | The Delivery, API-key and snapshot ports do not. | `DeliveryApiKeyAndSnapshotPortsAreNotTheGenericRepositoryArchUnitTest` | Same for three ports. | As B1. |
| B5 | Only start-up, the repository classes and the persistence adapters reach `IRepository<T>`, for any `T`; the interface is not public. | `NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest` | Assembly scan equals the allowed homes (empty list); `IRepository<>.IsNotPublic`. | A `GetRequiredService<IRepository<Team>>()` in `LicenseGuardAttribute`, or making the interface public, fails it. |

Behaviour-free moves are proven by the existing GREEN tests plus the ratchets, per the backend test rules, and by the adapter tests for the named reads.

## Wave: DESIGN / [REF] Impact closure (consumers, tests, exports, metadata)

| Item | Disposition |
|---|---|
| Production callers of a condition member (17 files + `UnitReader`) | `CHANGED` per slice table. |
| 14 role ports | `CHANGED` in B1 to B4 (base removed, members declared, D-5). Their ~30 production consumers: `UNCHANGED_COMPATIBLE` where they use only declared members (measured lexically; the compiler decides). |
| `IRepository<T>`, `RepositoryBase<T>` | `CHANGED`: A5 removes and protects the three condition members; B5 makes the interface `internal`. |
| `UnitReader`, `UnitStore`, `ConnectionReader`, `ConnectionStore` | `UnitReader` `CHANGED` A5 and B5; the other three `CHANGED` at B5 (`internal sealed`). |
| `UpdateServiceBase<TEntity>`, `TeamUpdater`, `PortfolioUpdater`, `ForecastUpdater`, `LicenseGuardAttribute` | `CHANGED` B5 (D-8). |
| `IUnitReader` (`Contracts`, published) | `CHANGED` B5: two added members (`TeamCount`, `PortfolioCount`); implementer `UnitReader`; test doubles of `IUnitReader` (found by compile) `MIGRATED`. |
| `ApiHelpers` | `CHANGED` B5: two dead overloads deleted; `UNCHANGED_COMPATIBLE` for the `IConnectionReader` and `IUnitReader` overloads. |
| `Program.cs` | `CHANGED` A5 and B2 to B4 (class registered by type, interfaces forwarded, D-7, D-11). |
| `FlowMetricsModule.cs` | `CHANGED` B1 only if a forward is needed (D-11). |
| `Lighthouse.Backend.csproj` | `CHANGED` B5: one `InternalsVisibleTo DynamicProxyGenAssembly2` item. No package, project reference or manifest/lock change. |
| Exports, public API surface, DTOs, routes | `UNCHANGED_COMPATIBLE`. `IRepository<T>` leaves the public surface of the assembly at B5 (no consumer outside the assembly: `Lighthouse.Clients` is a separate repository and uses the HTTP API). |
| Tests naming a role port or `IRepository<` (293) | Re-wired by compile, mechanical (D-10, D-11); exact set is what each slice's compile shows. |
| Test builders / support | `TestHelpers/PortDoubles.cs`, `UnitPorts`, `FeatureRepositoryDoubles.cs`, `CapturedWorkItemWrites.cs` (3 condition-member lines) are test files owned by the acceptance designer; they follow the compile. `ServicePortHarness` registers through the module registration methods, so a forward added in `Program.cs` or a module reaches it only if the harness mirrors it (B2 to B4 check this first). |
| Architecture lists | `RepositoryLeakRatchetArchUnitTest` (`FilesThatCallGetAllByPredicate` 9 to 0 then deleted; `ApiTypesThatDependOnARepository` 11 to 10), seven boundary tests that name `IRepository`1` (E9), each edited two-way in its slice; every list only shrinks. |
| Build and package metadata, manifest, lock | `UNCHANGED_COMPATIBLE` apart from the csproj item above: no project reference, package or migration change; no schema change. |
| Agreement analysis | Shared contracts touched: `IRepository<T>` (producer: `RepositoryBase<T>`; consumers: the repository classes, four adapters, `Program`, tests: `Migrated` or `UnchangedCompatible` per slice); the 14 role ports (producer: repository classes; consumers: the production types above and tests); `IUnitReader` (producer: `UnitReader`; consumers: set-up, forecasting, API, the updaters, the licence guard: `Migrated`). No wire or persisted format changes. Recorded in `nwdes` with `agreement add` per contract at A1 and B1. |
| Architectural tests | Applicable: one oracle per slice (D-6) and the A5 and B5 end-state guards. |
| Contract tests | N/A: producer and consumers sit in one deployable and change in the same commits; the primary oracle covers them. No persisted or wire data changes. |
| Test substrate | Driving port: the architecture tests read the compiled production assembly through `IlDependencies.ReadModule(typeof(Team).Assembly)` and reflection; adapter tests build `LighthouseAppContext` on SQLite in memory through `ServicePortHarness`; runner `dotnet test` (NUnit, no new package). Declared and present: Mono.Cecil via `IlDependencies`, ArchUnitNET, NUnit, Moq. Per-test budget: default, no derogation. Feature share of the 300 s default suite: the architecture classes are the heavy ones (one module read each; run beside EXAMINE per the host rule); the rest are SQLite in memory. |

## Wave: DESIGN / [REF] Risks

| # | Risk | Mitigation |
|---|---|---|
| R-1 | `GetByPredicate` is `SingleOrDefault`: a named read written with `FirstOrDefault` hides a duplicate the old code would throw on. | D-2 keeps `SingleOrDefault`; an adapter test seeds two matches and asserts the same exception. A1 is `thorough`. |
| R-2 | Includes and tracking: `FeatureRepository` and `WorkItemRepository` override the condition members with includes; tracked reads matter for `Save` (`ForecastService`, `WorkItemService`). | A named read calls the protected virtual member (D-2); the adapter test asserts a navigation is loaded and the entity is tracked. |
| R-3 | `UpdateServiceBase` swapping `GetAll()` for `IUnitReader.AllTeams()` changes what is loaded per refresh scan. | Checked at B5 before the swap; if the includes differ, a narrower read of id and last-updated is added instead of widening. |
| R-4 | `internal IRepository<T>` is not proxyable by Moq without the `DynamicProxyGenAssembly2` attribute (E7); the attribute is untested here. | B5 starts by adding the attribute and running one fixture that mocks `IRepository<Team>`; if it fails, B5 stops and returns to DESIGN (fallback: keep the interface public and keep only the B5 guard as the law). |
| R-5 | Size: A3 has 6 consumers over 15 files; B5 has 14 files across five owners. | Mechanical (a type, a call name, a declaration); B5 `thorough`; if A3 runs over a day the crafter splits the four snapshot repositories into their own commit, not a new slice. |
| R-6 | Seven architecture tests list `IRepository`1` as an edge or recognise it; they are two-way ratchets, so a vanished edge fails until the entry is deleted. | E9 names them; each is edited in the slice that removes the edge, stated in the commit. |
| R-7 | `LicenseGuardAttribute` reads a new type, `IUnitReader`, on the Licensing -> Organisation set-up `Contracts` edge that already exists (it reads `IOrganisationStructureQuery` there). | Run the Licensing boundary test at B5. `Contracts` is the published surface, so it is legal by namespace; if that test lists edges by type and fails, add the one type to its list in the same commit, or move the count behind `IOrganisationStructureQuery` (already read there); a consumer-side change only. |
| R-8 | Architecture classes load a very large test host (about 13 GB, no memory cap). | Plain `dotnet test` argv above, background job, one at a time, `dotnet build-server shutdown` between; one oracle class per slice. |
| R-9 | `Program.cs` is edited at A5 and B2 to B4, which forces the full backend integration suite on the push (a `Program.cs` edit changes how every integration host is built). | D-14: two pushes only (after A5 and after B5); fast loop and the slice oracle in between. |
| R-10 | The lexical consumer measure misses `GetRequiredService<Port>()` results and method groups. | Stated; the compiler is the exact check at B1 to B4 and at A5. |
| R-11 | A new nwdes feature B needs its own directory, `handoff.json` and ADO Story. | OQ-1; nothing is created before B starts. |

## Wave: DESIGN / [REF] SSOT edits pending (applied at A5 and B5, in the same Story)

- `ARCHITECTURE.md` section 6, the line "Reads go through the owner's named reads, not ad-hoc predicates" (line 275 area): add that the condition
  members are `protected` on `RepositoryBase<T>` and that ports declare only what they use (A5); the `GetAllByPredicate` allow-list sentence goes
  (A5). Section 8 (persistence): one line, `IRepository<T>` is internal to the persistence layer (B5). Section 4: no row changes.
- ADR-270: line 509 "Stay outside, each with an owner: ... every repository with `IRepository<T>` and `RepositoryBase<T>`" (B5: the interface is internal);
  the sentence "repositories stay until the repository Stories"; every listed-edge row that names `IRepository`1` (R-P6, R-R6, R-RP6, R-T-lists, R-A6) as
  the seven tests are edited; the Licensing boundary list only if R-7 shows it lists types.
- ADR-163: Status Proposed -> **Accepted**, one added line "Generalised by ADR-290" (B5 finalize, with the maintainer's yes). ADR-290: Proposed -> Accepted at the same step.
- Catalogue `epic-6264-modular-monolith/feature-delta.md`: S05g row and "done" note after A and after B (consumer counts, the two features), and the
  brief's slice-19 list of remaining callers (the premise corrections above).
- Evolution records `docs/evolution/story-6375-s05g-getallbypredicate-protected/evolution.md` and the B one at finalize (the finalize checklist of
  `.claude/skills/feature-checklists/SKILL.md`, every item answered).

## Wave: DESIGN / [REF] Open questions

None blocks DELIVER. One for the maintainer, with a default taken:

- **OQ-1: does feature B get its own ADO Story?** The catalogue has one Story (#6375) and nwdes allows 5 slices a feature. Recommended: a child Story
  "S05g-B role ports stop extending `IRepository<T>`" under Epic 6507, created at B's start (`/ado-sync` pauses before creating). Default if no answer:
  A runs under #6375; B waits for the answer before its `handoff.json` is written. Not a product decision; no ADO item was created.

Engineering choices taken as recommended and reversible (each in the decision table): D-1 split, D-3 protect all three members, D-4 `internal` instead of delete,
D-5 declared members per port, D-7 `UnitReader` on the concrete repositories, D-8 `IUnitReader` counts, D-9 Forecasting readers stay, D-12 new ADR-290,
D-14 two pushes.

## Wave: DELIVER / [REF] Maintainer decisions at DELIVER start (2026-12-04)

- **Rigor profile: as proposed.** A1 and B5 `thorough` (crafter, acceptance designer, architect on `opus`; reviewers on `sonnet`);
  A2 to A4 and B1 to B4 `standard` (`sonnet` / `haiku`). EXAMINE uses the reviewer model of the feature's strictest slice.
- **OQ-1: no child Story for feature B.** Both nwdes features run under Story #6375; #6375 stays Active until B ships.
- **UI sketch review: N/A**, no slice changes anything a user sees (frontend change: none).
- AFK options carried over from 2026-12-02: refactor + review + mutation per slice, push per slice, conflict-free rebase allowed.

## Wave: DESIGN / [REF] Architecture summary (for the maintainer)

**1. The feature's shape in hexagonal terms.**

```
 DRIVING ADAPTERS (API)                APPLICATION (modules)                         DOMAIN (Models)
 ----------------------                ---------------------                         ---------------
 FeaturesController            *M      WorkItemService *M, blocked handlers *M       entities unchanged
 TeamMetricsController         *M      RefinementList *M, WriteBackTriggerService *M
 PortfolioMetricsController    *M      ConnectionHealthService *M
 ApiHelpers (2 dead overloads) -B5     Flow metrics: series builder, fill target,
 LicenseGuardAttribute         *M B5     snapshot writers, 2 demo handlers *M
        |                              UpdateServiceBase + 3 updaters *M B5
        +------------------+---------------------+
                           v
              ROLE PORTS (Services/Interfaces, Flow metrics Application)
              IWorkItemRepository, IFeatureRepository, IDeliveryRepository, IApiKeyRepository,
              4 snapshot ports ...   *M  : named reads added (A), generic base removed (B)
              IUnitReader (Contracts) *M B5: + TeamCount, PortfolioCount
                           |
 DRIVEN ADAPTERS           v
   Repository classes (Services/Implementation/Repositories, Flow metrics Adapters/Persistence)
      RepositoryBase<T>  : IRepository<T>  [internal at B5]
         GetAllByPredicate / GetByPredicate / Exists(Expression)  -> PROTECTED (A5), no interface member
      named reads NEW (public, call the protected member inside the class)
   Persistence adapters UnitReader *M, UnitStore, ConnectionReader, ConnectionStore  -> internal sealed (B5)
                           |
                           v
              LighthouseAppContext (UNCHANGED)  --> database
```

New: named read methods on about 12 repositories, two `IUnitReader` members, two shared architecture rules, ten oracle files, ADR-290 (Proposed).
Modified (`*M`): the 17 callers, 14 role ports, `RepositoryBase<T>`, `IRepository<T>`, `UnitReader`, the generic users, `Program.cs`, one csproj item. Removed: the
S05a source scan, two dead `ApiHelpers` overloads. Unchanged: every route, DTO, entity, migration, the context and its save path, the frontend.
**No new external call; no new context edge** (one new type on the existing Licensing -> Organisation set-up `Contracts` edge, checked at B5, R-7).

**2. Design patterns weighed.**

| Pattern / principle | Verdict | One line of why |
|---|---|---|
| Interface segregation (a port declares only what it uses) | **Chosen** | A read-only caller cannot remove; 11 of 11 `IPortfolioRepository` consumers already use no inherited member. |
| Dependency inversion (role ports, repository as adapter) | **Chosen** | Consumers depend on a port named for their need, not on an EF-shaped generic. |
| Encapsulation by `protected` (compiler-enforced) | **Chosen** | The only law here the compiler enforces; a type outside the repository cannot reach the condition. |
| Named read on the owning repository, delegating to the protected member | **Chosen** | One owner of the include shape; equality with today by construction (as S05e). |
| Narrowed port instead of a global filter (ADR-163) | **Kept, generalised in ADR-290** | The same capability-restriction idea, now the rule. |
| `internal` generic interface for adapters and tests (not deleted) | **Chosen** | No consumer benefit from deleting it; hundreds of seeding tests keep their route. |
| Specification / `Expression` parameters / query object | **Rejected** | A renamed predicate; brings the problem back to the port. |
| Deleting `IRepository<T>` | **Rejected** | 141 + 103 + 45 seeding test files re-routed for no consumer gain; risk to tracked state. |
| `ITeamRepository` for `UnitReader` | **Rejected** | An interface with one caller; the adapter may hold the concrete class. |
| Plain adapter over `LighthouseAppContext` (S05h style) | **Rejected here** | Would copy includes and leave two owners; fine only where the repository was deleted. |
| Repository per aggregate root (`nw-code-design-oo` section 3) | **Kept** | Each named read lives on the repository of the entity it returns. |
| Domain events, outbox, unit of work, optimistic concurrency, JSON column versus child table | **Not applicable** | No cross-context reaction, write side effect or schema change; the concurrency token path (`ApplyConcurrencyTokenForEdit`) is a delegation and stays on `IDeliveryRepository`. |
| Ratchet with an inline list shrinking to empty, then the compiler (ADR-268) | **Chosen** | A newcomer fails during A; at A5 the compiler replaces the list. |
