# Feature: story-6373-s05e-connection-ports

Story #6373 · S05e Role-specific persistence ports for WorkTrackingSystemConnection · Epic #6507 (Narrow persistence access:
repositories by role).

**Frontend change needed: none, in any slice.** No route, payload, status code, copy or layout changes. `pnpm test` and
`pnpm build` are not gates for this Story (no frontend file changes).

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-17-s05e-connection-ports.md`](../epic-6264-modular-monolith/slices/slice-17-s05e-connection-ports.md), with its
  "Update 2026-11-29" block (it wins: wait for Epic 6474 feature D, softly)
- Models followed: [`story-6371-s05c-unit-ports`](../story-6371-s05c-unit-ports/feature-delta.md) (units, delivered 2026-12-02),
  [`story-6735-s05h-small-table-ports`](../story-6735-s05h-small-table-ports/feature-delta.md) (small tables, delivered 2026-12-02)
- Boundary with S05g: [`slices/slice-19-s05g-getallbypredicate-protected.md`](../epic-6264-modular-monolith/slices/slice-19-s05g-getallbypredicate-protected.md) narrows role interfaces that inherit
  `IRepository<T>` (layer 2) and decides the generic ADR. **Not here.** This Story keeps `IRepository<WorkTrackingSystemConnection>`,
  `WorkTrackingSystemConnectionRepository` and the `Program.cs` registration (the adapters and 35 test files that seed through the
  container use them).
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md),
  ADR-163 (narrowed ports), ADR-268 (ratchet convention)

DISCUSS: covered at Epic level (Epic 6264 Wave Decisions D-6264-3, D-6264-4). Waves start at DESIGN. Route: nwdes feature, host-led,
**3 slices**. Working size assessment: **S to M** (15 production consumers, 3 slices, about 19 unit-test files re-wired).

Mode: DESIGN, AFK. Every engineering choice takes the recommended option and is recorded as a decision. Nothing changes what a user
sees, so **there is no product decision and no open question for the maintainer** (the engineering ones are listed, each reversible).
Jev: refused by configuration (`"jev": "unauthorized"`); nothing was sent; recorded as a limitation, all judgments were made locally.

Rigor profile for DELIVER (recorded, to confirm with the maintainer's usual yes at DELIVER start): **`standard`** for S1 to S3.
Crafter, acceptance designer and architect on `sonnet`; reviewers and the examiner on `haiku`. Every dispatch passes `model`
explicitly. EXAMINE observation-gap waivers as in the earlier #6507 Stories (maintainer, 2026-12-02): a behaviour-free move has
nothing a user observes, so the examiner's observation gaps are waived by the host the same way as for S05c and S05h.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (`S05a ==> S05b..S05f ==> S05g`), Cross-Cutting Impact Checklist, KPI 4, KPI 12 (mutation), Risks 2, 4, 6.
- ADR-163 (narrowed port for archived Deliveries is the model), ADR-268 (ratchet: inline lists compared both ways, never loosened),
  ADR-270 (glossary row Connection: "Lighthouse's link to one tracker instance, with its credential"; Tracker integration owns
  "Connections, credentials and OAuth, connection health").
- S05a guard `RepositoryLeakRatchetArchUnitTest` (lists: `FilesThatCallGetAllByPredicate`, `ApiTypesThatDependOnARepository`).
- S05h rule `SmallTablePortsRule.TypesDependingOnRepository(module, tableTypes)` (IL scan: constructor, field, property, signature
  or generic argument inside a method body; allowed homes are `Program` and `Services.Implementation.Repositories` /
  `Modules.<m>.Adapters.Persistence`). **Reused as is**: it already names `IRepository<WorkTrackingSystemConnection>` for any table type.
- S05c/S05h outcome: ports are `…Reader` (read-only callers) and `…Store` (callers that also write); adapters hold the repository
  and delegate; `IUnitReader`/`IUnitStore` and `IOAuthCredentialReader`/`IOAuthCredentialStore` exist and set the pattern.
- Epic 6474 feature D (connection mapping): slices S1 (08), S2 (08b), S3 (09) are in this tree (HEAD `af5ee0d35`); S4 (11, first-run
  set-up) has no commits yet. See "Feature D check" below.

**Premise check (the brief is partly out of date).** The brief names "WizardsController, WorkTrackingSystemConnection(s)Controller,
PortfoliosController, TeamsController, ConnectionSaveService and the demo gate". Measured today there are **15** production
consumers, eight of them not named in the brief (`ConnectionMappingAdministrationService`, `UnitItemTypes`, `ConnectionHealthService`,
`OAuthService`, `ForecastUpdater`, the two demo backfill handlers, `OwnerSettingRefusals`; "demo gate" is `DemoDataService`).
The S05a lists do **not** shrink as the brief says for `FilesThatCallGetAllByPredicate` (no connection file is on it; the
demo handlers on it call `GetAllByPredicate` on other tables). Only `ApiTypesThatDependOnARepository` shrinks (E5).

### Feature D check (the brief's soft dependency)

Feature D changed these files of this Story's targets, all already committed in this tree: `ConnectionMappingAdministrationService`,
`UnitItemTypes`, `ConnectionSaveService`, the two demo backfill handlers, `ForecastUpdater`, `ConnectionHealthService`, `OAuthService`,
`OwnerSettingRefusals`, `WorkTrackingSystemConnectionController(s)`, `DemoDataService` (read from `git log --since=2026-11-20 --name-only`).
Measured shape after feature D: every one of them still uses only `GetById`, `GetAll`, `Exists`, `Add`, `Update`, `Remove`, `Save`
and `ApplyConcurrencyTokenForEdit` (E2), so the ports below are built on the shape that exists, not on one about to move. The
mapping itself already has its own narrowed port, `IConnectionMappingStore` (Organisation set-up, feature A to D), and is not touched.
Feature D S4 (slice 11: first-run set-up names the two levels and offers Teams only) is read from its slice text, not from a diff, as it
has no commits: it touches the Overview and the level structure, none of the 15 consumers and neither port. **Risk R-4** below says
what to do if S4 turns out to touch one: re-run `git diff --stat` on the target list before S2 and S3.

## Wave: DESIGN / [REF] DoR re-run (2026-12-02)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | 15 production types reach the connection table through `IRepository<WorkTrackingSystemConnection>`: `GetAllByPredicate`, `Expression` members, `Remove(T)` and writes are open to every caller, and two of them (`WizardsController`, `OwnerSettingRefusals`) only read one row by id. |
| 2 Persona | PASS | `lighthouse-maintainer` plus CI; `@infrastructure`, job_id infrastructure-only. |
| 3 Domain examples | PASS | Real call sites in E2: the wizard reads one connection for its boards; the connection save reads, updates with a client token and saves; the demo reset removes every connection. |
| 4 UAT | PASS (catalogue) | AC of the brief: no production consumer outside the composition root; ports free of `IQueryable`/`Expression`/`Func`; S05a list shrinks; secrets encrypted on save; behaviour-free. Each maps to a ratchet or adapter test per slice. |
| 5 AC from UAT | PASS | Slices below. |
| 6 Right-sized | PASS | 3 slices of 11, 7 and 9 target files; mechanical type swaps apart from the ports. |
| 7 Technical notes and cross-cutting | PASS | Below, no silent N/A. |
| 8 Dependencies | PASS | S05a #6369 Closed; S05c #6371 and S05h #6735 delivered 2026-12-02 (their ports are the pattern). Feature D S1 to S3 delivered; S4 does not touch these files (above). |
| 9 Outcome KPIs | PASS | KPI 4: `ApiTypesThatDependOnARepository` 15 → 11 (E5); KPI 12 mutation per slice. |

## Wave: DESIGN / [REF] Baseline count (2026-12-02, ROOT = this worktree)

Method: `grep -rnE "IRepository<WorkTrackingSystemConnection>|WorkTrackingSystemConnectionRepository" --include='*.cs'` over
`Lighthouse.Backend/Lighthouse.Backend` without `Migrations`, `bin`, `obj`, then each file read for the members it calls on the
variable. This is **lexical (`noisy` grade)**; `code-fact` was not used (it crashed under load on 2026-11-28, and the question is one
type name). Limits: a call through a helper that takes the repository (here only `GetEntityByIdAnExecuteAction`, two callers, both
counted), a reflection or a `typeof` use is not seen. The IL ratchet of each slice is the exact check; these numbers size the plan.

**15 production consumers** (plus `Program.cs:1286`, the registration, and the repository class itself):

| # | File (under `Lighthouse.Backend/Lighthouse.Backend/`) | Line of the dependency | Members used on it |
|---|---|---|---|
| 1 | `API/WorkTrackingSystemConnectionController.cs` | 28 (ctor) | `GetById` (via `GetEntityByIdAnExecuteAction`, line 40), `Update` 84, `Save` 85 and 174, `Exists(int)` 163, `Remove(int)` 173 |
| 2 | `API/WorkTrackingSystemConnectionsController.cs` | 28, 36 (field, ctor) | `GetAll` 65 and 85, `Add` 119, `Save` 120, `GetById` 198 |
| 3 | `API/WizardsController.cs` | 19 (ctor) | `GetById` (via `GetEntityByIdAnExecuteAction`, line 48) |
| 4 | `API/Helpers/OwnerSettingRefusals.cs` | 26 (ctor) | `GetById` 164 |
| 5 | `API/TeamsController.cs` | 30 (ctor) | `GetById` 138, 193, 204; `GetAll` 152 |
| 6 | `API/PortfoliosController.cs` | 33 (ctor) | `GetById` 113, 153 |
| 7 | `Modules/OrganisationSetup/Application/Connections/ConnectionSaveService.cs` | 13 (ctor) | `GetById` 30, `Update` 59, `ApplyConcurrencyTokenForEdit` 63, `Save` 66 and 119 |
| 8 | `Modules/OrganisationSetup/Application/Mapping/ConnectionMappingAdministrationService.cs` | 18 (ctor) | `GetById` 26, 41, 108, 235, 236, 263, 282 |
| 9 | `Modules/OrganisationSetup/Application/Units/UnitItemTypes.cs` | 11 (ctor) | `GetById` 29 |
| 10 | `Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs` | 15 (ctor) | `GetAll` 47 and 91, `GetById` 58 and 151 |
| 11 | `Modules/TrackerIntegration/Application/OAuth/OAuthService.cs` | 19, 32, 57 (field, two ctors) | `GetById` 317 |
| 12 | `Modules/Forecasting/Adapters/Background/ForecastUpdater.cs` | 327 (`GetRequiredService<IRepository<…>>()` in a method body) | `GetById` 327 |
| 13 | `Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs` | 34, 47 | `GetById` 104 |
| 14 | `Modules/FlowMetrics/Application/Policies/DemoPercentilesBackfillHandler.cs` | 40, 48 | `GetById` 86 |
| 15 | `Platform/DemoData/DemoDataService.cs` | 73, 82 | `Add` 363, `Save` 365 and 385, `GetAll` 379, `Remove(int)` 382 |

| Measure | Today |
|---|---|
| Production files naming `IRepository<WorkTrackingSystemConnection>` | **16** = 15 consumers + `Program.cs` |
| Members of the 13 on `IRepository<T>` the consumers use | `GetById` 14 files, `GetAll` 4, `Save` 4, `Add` 2, `Update` 2, `Remove(int)` 2, `Exists(int)` 1, `ApplyConcurrencyTokenForEdit` 1. **Unused by any consumer:** `GetByPredicate`, `GetAllByPredicate`, both `Exists`/`Remove` overloads that take a condition or an entity. No `IQueryable` or `Expression` is needed by any consumer. |
| Consumers by owning context | API 6, Organisation set-up 3, Tracker integration 2, Flow metrics 2, Forecasting 1, Platform 1 |
| Test files naming `IRepository<WorkTrackingSystemConnection>` | 54; 19 of them build a consumer on a `Mock<IRepository<WorkTrackingSystemConnection>>` and change; **35 only resolve it from the container to seed a database** and do not change (the composition root keeps the registration) |
| `FilesThatCallGetAllByPredicate` (S05a) | 9 entries; none is a connection file: **no change** |
| `ApiTypesThatDependOnARepository` (S05a) | 15 entries. The four types that depend on **no other** repository leave: `WorkTrackingSystemConnectionController`, `WorkTrackingSystemConnectionsController`, `WizardsController`, `OwnerSettingRefusals` → **11**. `TeamsController` and `PortfoliosController` stay (they take `IPortfolioRepository`). The oracle measures the exact list; this is the plan. |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, responses, UI pixels, topologies unchanged. Same rows, same includes, same order, same tracked state for every caller. Secrets still encrypted on save, token still applied on the human-edit path.
- [ ] **Ratchet in the same change**: each slice's oracle fails while a listed consumer still injects the old repository; the S05a `ApiTypesThatDependOnARepository` entries leave in the commit that moves their type; lists only shrink.
- [ ] **Moves separate from edits**: per slice, one commit adds port members and adapter (new code), a second moves consumers (injected type and call names only), a third tidies. No behaviour edit rides along.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code**, per slice (3 slices): see "Mutation plan".
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` §4, §6, §7, §8 and ADR-270 at S3 (SSOT list).
- [ ] **No user-facing release notes.**
- [ ] **Terminology**: ports use the glossary word Connection; no new glossary word.
- [ ] **Improve the tests you touch** (D-9): a touched unit-test class swaps its mock of the repository for a mock of the port; a touched `HostUsersStillToMove` row moves to the port (`ServicePortHarness`) or unit level in the same commit, taking its line off the list.
- [ ] **Full gates once per slice before push**: `dotnet build`, filtered `dotnet test` (live-connector categories excluded), `pnpm` gates not applicable.
- [ ] **ADR number from `origin/main`** only if an ADR is added (none planned, D-8).

## Wave: DESIGN / [REF] Context-map placement (2026-12-02)

- **Contexts touched**: **Tracker integration** owns the two new ports and their adapters (ADR-270: it holds "Connections,
  credentials and OAuth"; glossary Connection; the OAuth credential ports of S05h already sit there). Consumers sit in Organisation
  set-up (3), Tracker integration (2), Flow metrics (2), Forecasting (1), Platform (1) and the driving adapters in `API` (6).
  Edges that exist today and stay: API, Flow metrics, Forecasting and Platform already read Tracker integration `Contracts`
  (`IWorkTrackingConnectorFactory`, `IOAuthCredentialReader`, `IWriteBackTarget`). **One edge is new in code**: Organisation set-up
  (`ConnectionSaveService`, `ConnectionMappingAdministrationService`, `UnitItemTypes`) → Tracker integration `Contracts`. ADR-270 already
  draws "Organisation set-up → Tracker integration" (conformist, "new edge, in meaning only"); this makes it real, through `Contracts` only.
  See D-1 for why not the other direction and risk R-1 for the fallback.
- **New terms**: none. `IConnectionReader`/`IConnectionStore` are code names built on the glossary's Connection.
- **Domain events**: publishes none, reacts to none differently. `ConnectionFetchShapeChanged` keeps its single publisher (`ConnectionSaveService`).
- **UI surface**: none.
- **ADR-270 / `ARCHITECTURE.md` edits**: yes, at S3 (SSOT list). No "target only" mark changes.
- **Improvement backlog check** (`/continuous-improvement before <epic>`): N/A, because this Story is itself an improvement item of Epic 6507, not a new feature Epic.

## Wave: DESIGN / [REF] Evidence (2026-12-02, ROOT = this worktree)

All by reading source; nothing was compiled or run (the host owns test runs). Marked `read`.

| # | Finding | Consequence |
|---|---|---|
| E1 | `WorkTrackingSystemConnectionRepository` overrides `GetAll` and `GetById`: both load `Options`, `AdditionalFieldDefinitions` and `WriteBackMappingDefinitions` (split queries globally), tracked. `Add`, `Update`, `Remove(int)` (`Find`, then remove: no includes), `Exists(int)` (`Find`), `Save` (`Context.SaveChangesAsync()`) and `ApplyConcurrencyTokenForEdit` come from `RepositoryBase<T>`. (read) | The loading shape lives in one place. The adapters **delegate** to the repository so there is one owner of it (D-2), and every member equals the repository member by construction. |
| E2 | The 15 consumers use eight members (baseline table). None calls `GetByPredicate`, `GetAllByPredicate` or a condition overload. (read) | The ports need no condition, no `IQueryable`, no `Expression` and no `Func`: nothing to translate (D-3). |
| E3 | `LighthouseAppContext.SaveChangesAsync` runs `PreprocessDataBeforeSave` (regenerate tokens of added rows, `EncryptSecrets`: a secret `WorkTrackingSystemConnectionOption` that is added or modified and not yet protected is encrypted, and OAuth tokens likewise) and then `SaveWithRetry`. It encrypts what the **change tracker** holds as `Added` or `Modified`. `ApplyConcurrencyTokenForEdit` sets a new token and the client's token as the original value. (read) | Secrets stay encrypted only if (a) the connection is read **tracked** and (b) the store saves through the same scoped context's `SaveChangesAsync`. Both are D-4 constraints. A no-tracking read, a sync `SaveChanges()` or a second context would store plaintext or skip the token check. |
| E4 | `ConnectionHealthService` creates a scope per connection for a pass over the stale ones (`serviceScopeFactory.CreateScope()` then `GetRequiredService<ConnectionHealthService>()`), so each gets its own context. `ForecastUpdater` and the demo handlers also resolve from a scope. (read) | Both ports are **scoped** and share the scope's context, exactly as the repository does. Nothing is cached in a singleton. |
| E5 | `ApiTypesThatDependOnARepository` lists 15 types; `WorkTrackingSystemConnectionController`, `WorkTrackingSystemConnectionsController`, `WizardsController` and `OwnerSettingRefusals` have no other repository in their constructors; `TeamsController` and `PortfoliosController` also take `IPortfolioRepository`. (read) | 15 → 11, in the slice that moves each type (S1: one; S3: three). |
| E6 | `ApiHelpers.GetEntityByIdAnExecuteAction<TResult, TRepo>(IRepository<TRepo>, …)` has two callers for connections (`WizardsController`, `WorkTrackingSystemConnectionController`) and is generic over every entity. `ApiHelpers` already has Unit-reader variants (`GetTeamByIdAnExecuteAction`). (read) | One added variant over `IConnectionReader`; the generic one stays for the other entities. `ApiHelpers` stays on the S05a list (other repositories). |
| E7 | `SmallTablePortsRule` takes any table type and allows `Modules.<m>.Adapters.Persistence`. The module `TrackerIntegration/Adapters/Persistence/` exists (`OAuthCredentialReader`, `OAuthCredentialStore`). (read) | No new support for the rule; the adapters sit in the allowed home. |
| E8 | `TrackerIntegrationModuleBoundariesArchUnitTest` lists `OAuthService -> IRepository`1` (line 143) and `ConnectionHealthService -> IRepository`1` (line 139), and has `OnlyTheOAuthAndConnectionHealthServices_ReachARepository_AndBothAreListed` (line 270). (read) | S2 shrinks that list where a type stops reaching a repository; `ConnectionHealthService` still holds `ConnectionHealthVerdictRepository`, so its entry may stay. The crafter runs the whole `Architecture` namespace after each slice. |
| E9 | The three Organisation set-up consumers do not reference `Modules.TrackerIntegration` today (no `using` hit under `OrganisationSetup`). (read) | The new set-up → Tracker integration edge is real; the module-boundary tests of Organisation set-up decide whether it needs a row (R-1). Not measured: whether a rule already forbids it. |

## Wave: DESIGN / [REF] Decisions

Paradigm: **object_oriented**, ports and adapters (project authority; `construction:design-paradigm-projection`). Ports are interfaces,
adapters are classes holding the repository, decisions about one connection's data stay on `WorkTrackingSystemConnection` and its
options. No decision moves into an adapter. Status: all **RECOMMENDED** (AFK).

| # | Decision | Reason, alternatives rejected |
|---|---|---|
| D-1 | **Two ports in Tracker integration `Contracts`: `IConnectionReader` and `IConnectionStore`** (names per S01/S05c/S05h: a caller that only reads gets a `…Reader`; one that also writes gets the store as well). Adapters `ConnectionReader` and `ConnectionStore` in `Modules/TrackerIntegration/Adapters/Persistence/`, scoped, registered in `TrackerIntegrationModule`. Members are named reads and writes: no id-keyed generic access. | ADR-270 gives connections to Tracker integration; six of the 15 consumers already reach its `Contracts`. Rejected: **in Organisation set-up `Contracts`** (the `IUnitReader` place): it would make Tracker integration (`ConnectionHealthService`, `OAuthService`) reach set-up, and ADR-270 R-OS4 lets Tracker integration reach set-up along one listed edge only; the ADR-270 direction "set-up upstream, ACL conformist" is kept by the mapping staying handed in as data. Rejected: **one `IConnectionRepository`** (a renamed `IRepository<T>`). Rejected: **a generic `ISmallTableStore<T>`** (S05h rejected the same). A store in `Contracts`, not `Application`, because writers sit in four contexts (Organisation set-up, API, Platform demo). |
| D-2 | **Adapters delegate to the repository.** `ConnectionReader` and `ConnectionStore` hold `IRepository<WorkTrackingSystemConnection>` (allowed: a persistence adapter) and call the same member. The repository class and its registration stay. | The include shape (`Options`, `AdditionalFieldDefinitions`, `WriteBackMappingDefinitions`) has one owner (E1); equality with today is by construction, not by copy. Rejected: **plain adapters over `LighthouseAppContext`** (S05h's choice for tables whose repository was deleted): it would copy the include shape and force S05g to reconcile two owners. Removing the repository is S05g. |
| D-3 | **Ports hand out answers only: no `IQueryable`, `Expression`, `Func`, `Action` or delegate in any public signature; a test pins it (S1 oracle).** | Brief AC; E2 shows no consumer needs one. A condition would reopen the predicate question. |
| D-4 | **Target members, grown by consumer need, per slice.** `IConnectionReader`: `WorkTrackingSystemConnection? Find(int connectionId)` (tracked, with the three includes: `GetById`) and `bool Exists(int connectionId)` (S1); `IReadOnlyList<WorkTrackingSystemConnection> All()` (`GetAll().ToList()`, tracked, same includes; S2). `IConnectionStore`: `void Update(WorkTrackingSystemConnection)`, `void Remove(int connectionId)`, `void ApplyConcurrencyTokenForEdit(IConcurrencyTokenEntity, Guid)`, `Task SaveChanges()` (S1); `void Add(WorkTrackingSystemConnection)` (S3). No `Remove(T)`, no condition members. **Reads are tracked** (E3). `SaveChanges()` is the scoped context's `SaveChangesAsync` through the repository's `Save()`; `ApplyConcurrencyTokenForEdit` is the same call as today. | Avoids a speculative fat port (S05c D-2). `All()` returns a **materialised** list: today's `GetAll()` is a lazy query enumerated by each caller (`DemoDataService` removes rows while it loops; `ConnectionHealthService` enumerates twice); a list reads once, returns the same rows in the same order. Rejected: designing all members up front. Rejected: an untracked `All()` for the list endpoints (it would give the callers copies that `Update` re-attaches: self-falsification #2). |
| D-5 | **Secrets and token path unchanged (brief AC).** Nothing in `LighthouseAppContext` (`PreprocessDataBeforeSave`, `EncryptSecrets`, `SaveWithRetry`, `ApplyConcurrencyTokenForEdit`) or `RepositoryBase` changes. The token still advances only on the human-edit path (`ConnectionSaveService.Commit` with a client token); system saves (`ConnectionHealthService`, `OAuthService`) never apply one. | E3. Pinned by an oracle at the port (S1: `ConnectionSaveAtThePortTest`). Rejected: moving token handling into a domain method (a behaviour change). |
| D-6 | **Ratchet: one oracle file per slice, one shared rule, the final one assembly-wide with an empty list.** Each slice's oracle runs `SmallTablePortsRule.TypesDependingOnRepository(production module, typeof(WorkTrackingSystemConnection))` over its group's namespace and asserts no dependent. The S3 oracle runs it over the whole assembly and the allow-list is empty (only `Program` and persistence adapters hold the repository). A fixture type per way of depending (constructor, field, generic argument in a method body) proves the rule names them: reuse `SmallTablePortsFixtures` if it can name this table, else one test-owned fixture file. | S05h and S05c precedent; the rule exists (E7). A separate file per slice avoids a shared oracle that goes stale at each approval. |
| D-7 | **`IRepository<WorkTrackingSystemConnection>` registration, `WorkTrackingSystemConnectionRepository` and `WorkTrackingSystemConnectionRepositoryTest` stay.** | The 35 seeding test files and the adapters use them; removal and layer-2 narrowing are S05g (brief OUT: connector capability split is S06). |
| D-8 | **No new ADR.** Decisions are Story-scale, recorded here and in the `ARCHITECTURE.md`/ADR-270 edits at S3. | S05g generalises. |
| D-9 | **Improve the tests you touch.** Per slice, a touched class swaps `Mock<IRepository<WorkTrackingSystemConnection>>` for `Mock<IConnectionReader>`/`Mock<IConnectionStore>`; a touched `HostUsersStillToMove` row moves down in the same commit. The 35 container-seeding files stay. | Skill rule 7. |
| D-10 | **Formal verification: no model** (see "Self-falsification, formal"). | `No model for the delegation law: no shared state, protocol, concurrency or crash window is added; each member is one call to the same method on the same scoped context.` |

## Wave: DESIGN / [REF] Slices

One nwdes feature, **3 slices** (at most 5; each one consumer group, each shippable and green; the ports exist from S1). Oracle files
are new `Architecture` tests, one file per slice, under `Lighthouse.Backend.Tests/Architecture/ConnectionPorts/`.

Test commands share one prefix, from the checkout root: `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~<one term>"`
(a single term, no OR, never a bare `TestCategory=Integration`). Architecture classes load a very large test host
(MEMORY: about 13 GB): run them plainly as `dotnet test … --filter "FullyQualifiedName~<term>"`,
as a background job per the long-command rule, and `dotnet build-server shutdown` afterwards.

| Id | Delivers (plain words) | Production targets (files; **count**) | Oracle (RED before: the consumer still injects the repository) | Existing GREEN proof |
|---|---|---|---|---|
| **S1** (walking skeleton) | The two ports exist, and the connection save, the mapping administration, the item-type read and the single-connection controller use them. | **11.** CREATE_NEW `Modules/TrackerIntegration/Contracts/IConnectionReader.cs`, `…/Contracts/IConnectionStore.cs`, `…/Adapters/Persistence/ConnectionReader.cs`, `…/Adapters/Persistence/ConnectionStore.cs`. EXTEND `Modules/TrackerIntegration/TrackerIntegrationModule.cs` (two scoped registrations), `API/APIHelpers.cs` (one variant over `IConnectionReader`), `API/WorkTrackingSystemConnectionController.cs`, `Modules/OrganisationSetup/Application/Connections/ConnectionSaveService.cs`, `…/Application/Mapping/ConnectionMappingAdministrationService.cs`, `…/Application/Units/UnitItemTypes.cs`. Edit (list entry leaves) `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` (`ApiTypesThatDependOnARepository` 15 → 14). | `<arch>.ConnectionPorts.SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest`: no Organisation set-up `Application` type and not `WorkTrackingSystemConnectionController` depends on the connection repository; both ports exist, each public signature free of `IQueryable`/`Expression`/`Func`/`Action`/delegates; the rule names the three kinds of fixture. Adapter tests `Tests.Modules.TrackerIntegration.Adapters.Persistence.ConnectionReaderTest` and `…ConnectionStoreTest` (SQLite in memory via `ServicePortHarness`): `Find` returns the seeded connection with its options, additional fields and write-back mappings loaded and tracked; a missing id is null; `Exists` true/false; `Remove` of an absent id leaves the table unchanged; `Update` then `SaveChanges` persists a changed option. Scenario at the application-service port `Tests.Modules.OrganisationSetup.Application.Connections.ConnectionSaveAtThePortTest` (driven through `ConnectionSaveService.Open`/`Commit` on the harness): a changed secret option is stored encrypted (the raw column differs from the plaintext and decrypts to it); a commit with a stale client token is refused and the row is unchanged; a commit with the current token succeeds and the token moves. | `Tests.Modules.OrganisationSetup.Application` (`ConnectionSaveServiceTest`, `ConnectionMappingAdministrationServiceTest`, `Units.UnitItemTypesTest`), `Tests.API.WorkTrackingSystemConnectionControllerTest`, `Tests.API.WriteBack` (`WorkTrackingSystemConnectionControllerWriteBackTest`, `WriteBackLicenseGateTest`), `Tests.API.Integration.WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest`, `…ConnectionSecretStatePayloadTests`, `…ConnectionValidationUnreadableSecretTests`, `…ConfigureOncePerConnection`, `…ConnectionFieldChange`, `Tests.Acceptance.OneStructure`, whole `<arch>` namespace |
| **S2** | Tracker integration, Forecasting and Flow metrics read connections through the reader. | **7.** EXTEND `Modules/TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs`, `…/Application/OAuth/OAuthService.cs`, `Modules/Forecasting/Adapters/Background/ForecastUpdater.cs` (resolves `IConnectionReader` from its scope, as it resolves the repository today), `Modules/FlowMetrics/Application/Policies/DemoBlockedHistoryBackfillHandler.cs`, `…/Policies/DemoPercentilesBackfillHandler.cs`; `IConnectionReader.cs` and `ConnectionReader.cs` gain `All()`. Edit: `TrackerIntegrationModuleBoundariesArchUnitTest` list line for `OAuthService -> IRepository`1` leaves if the type no longer reaches a repository (E8). | `<arch>.ConnectionPorts.ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest`: none of the five types depends on the connection repository (the `ForecastUpdater` case is a generic argument in a method body). Adapter test row: `All()` returns every seeded connection with its three includes, tracked, in the repository's order, and a connection added after the call is not in the earlier list (materialised). | `Tests.Modules.TrackerIntegration.Application.OAuth` (`OAuthServiceTest`, `OAuthRefreshSingleFlightTest`), the connection-health tests and `Tests.API.Integration.TaskManager` (`Slice08HealthThatChecksItselfSpecifications`, `Slice05AnyBrokenCredentialSaysSoSpecifications`), `Tests.Modules.Forecasting.Adapters.Background.ForecastUpdaterTest`, `Tests.Modules.FlowMetrics.Application.Policies` (the two backfill test classes), whole `<arch>` namespace |
| **S3** | The driving adapters and the demo reset use the ports; nothing but the composition root and the adapters holds the connection repository. | **9.** EXTEND `API/WorkTrackingSystemConnectionsController.cs` (reader and store), `API/WizardsController.cs`, `API/Helpers/OwnerSettingRefusals.cs`, `API/TeamsController.cs`, `API/PortfoliosController.cs`, `Platform/DemoData/DemoDataService.cs` (`All`, `Add`, `Remove`, `SaveChanges`); `IConnectionStore.cs` and `ConnectionStore.cs` gain `Add`; edit `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` (`ApiTypesThatDependOnARepository` 14 → 11). | `<arch>.ConnectionPorts.NoOneReachesTheConnectionTableExceptThePortsArchUnitTest` (the final guard, assembly-wide, empty list): over the whole production assembly only `Program` and the persistence adapters depend on `IRepository<WorkTrackingSystemConnection>`; ports still free of the banned types. Adapter test row: `Add` then `SaveChanges` stores a new connection with its secrets encrypted and a generated id. | `Tests.API.WorkTrackingSystemConnectionsControllerTest`, `WizardsControllerTest`, `Helpers.OwnerSettingRefusalsTest`, `TeamsControllerTest`, `PortfoliosControllerTest`, `Tests.Platform.DemoData.DemoDataServiceTest`, `Tests.API.Integration.ConnectionDefaultsAcceptanceTest`, the board-read failure tests of Jira and Azure DevOps, `Tests.API.Security` (`S2_ConnectionListPayloadShapeTests`, `S16_ValidateEndpointAccessTests`), whole `<arch>` namespace |

Which tests move: the 19 test files that build a consumer on a mock of the repository (list under the baseline), each in the slice that
moves the type it constructs, found by the compile; `PortfolioControllerTest` and `TeamControllerTest` appear in that list and the crafter
resolves by the compile whether their subject still takes the repository (then it moves with S3). The 35 seeding files do not move.
Test-support deltas (owner: the acceptance designer, because they are test files): the container the harness builds (`TestHelpers/UnitPorts.Register`
or a sibling) registers the two ports through the module's own registration method, so a test mirrors production.

### Prefactoring (one decision per touched file; "touched" = a file a slice edits)

Every production target and the one edited test file were read for their top-level types (regex over type declarations, then read).

| File | Slice | Decision |
|---|---|---|
| `API/Helpers/OwnerSettingRefusals.cs` | S3 | **split-now**: it holds `SettingsOwnerKind` (a value record with its own codes) and `OwnerSettingRefusals`; they are not variants of one sum type. Move `SettingsOwnerKind` to `API/Helpers/SettingsOwnerKind.cs`, same namespace, behaviour unchanged, as a separate commit **before** the type swap. The nested private record `SourcedSetting` stays with its owner. Verification: `Tests.API.Helpers.OwnerSettingRefusalsTest` GREEN before and after the move, unchanged oracle. |
| `Tests/Architecture/RepositoryLeakRatchetArchUnitTest.cs` | S1, S3 | **split-now**: it holds the ratchet class and nine fixture types (`ConstructorDependent`, `GenericArgumentDependent`, `ConcreteRepositoryDependent`, `LambdaDependent`, `AsyncDependent`, `ReadContractDependent`, `OuterWithAnInnerType`, `UnrelatedType`, and the nested `Inner`). Move the fixture types into one file of their own beside it, namespace and names unchanged, as a separate commit before the list edit in S1. If the move proves impossible (the fixtures are read by name from the same assembly scan and the crafter finds a reason it changes what the ratchet scans), record `not-applicable` for this file with that reason; the owner reads that reason. |
| `API/WorkTrackingSystemConnectionController.cs`, `…ConnectionsController.cs`, `WizardsController.cs`, `TeamsController.cs`, `PortfoliosController.cs`, `API/APIHelpers.cs` (static class) | S1, S3 | **not-applicable**, each: one top-level type. |
| `ConnectionSaveService.cs`, `ConnectionMappingAdministrationService.cs`, `UnitItemTypes.cs`, `ConnectionHealthService.cs`, `OAuthService.cs`, `ForecastUpdater.cs`, `DemoBlockedHistoryBackfillHandler.cs`, `DemoPercentilesBackfillHandler.cs`, `TrackerIntegrationModule.cs` (static class) | S1, S2 | **not-applicable**, each: one top-level type. |
| `Platform/DemoData/DemoDataService.cs` | S3 | **not-applicable**: one top-level type; the two private records at its end (`DemoVoter`, `DemoSizingVote`) are nested, private and unrelated to the slice, left as they are. |
| New files (`IConnectionReader.cs`, `IConnectionStore.cs`, `ConnectionReader.cs`, `ConnectionStore.cs`, the oracle files) | S1 to S3 | one type per file by construction; never an entry of their own. |
| Test files re-wired (19; all hold one class, read) | S1 to S3 | **not-applicable**, each: one top-level type. |

## Wave: DESIGN / [REF] Cross-cutting, no silent N/A

| Item | Answer |
|---|---|
| RBAC | N/A, because no route, policy, claim or `IRbacAdministrationService` call changes (`[RbacGuard]` attributes on the connection controllers stay untouched) and nothing fetches `/api/latest/authorization/my-summary`. Checked by `EveryActionDeclaresItsAccessArchitectureTest` and the RBAC `Tests.API` classes staying green. |
| Lighthouse-Clients (CLI, MCP) | N/A: no route, payload or error code changes; the connection endpoints answer the same bodies and statuses. |
| Website marketing surface | N/A: no user-visible capability; no asset under `docs/assets/` changes. |
| Usage data (DEVOPS question) | N/A, because nothing user-visible is added, so no event could count use. No `UsageDataEventName` is appended, `docs/settings/usagedata.md` is untouched. |
| UI sketch | N/A: no view, no copy, no layout. The loading and failure looks rule applies to views that fetch data: none is new or changed. |
| Frontend | **None** in any slice. `pnpm test` / `pnpm build` are not gates for this Story. |
| Docs prose (`docs/`) | N/A for user docs. Architecture docs yes, at S3: see SSOT list. |
| Screenshots, demo data | N/A: no screen changes; demo data is written by `DemoDataService` through the same members (covered by `DemoDataServiceTest`). |
| Migrations | N/A: no entity, mapping or column changes; no EF migration; the `CreateMigration` script is not run. |
| Context map / glossary | Done above. No new term; ADR-270 edit at S3. |
| Release notes | N/A; written at /release. |
| Platform, deployment | N/A: no configuration key, endpoint, background job or runtime topology changes. |
| Mutation | See "Mutation plan". |

### Wave: DEVOPS

No platform risk: a behaviour-free in-process refactor, no deployable, pipeline, configuration or topology changes (the platform lens is
not applied, and the wave is only this section). Usage-data event: **N/A**, because the Story adds nothing a user can see or use, so no
event would show a feature being used (same answer as S05c and S05h). Rollback is a revert of the slice commits; no persisted data changes.

### Mutation plan

Per slice (3 slices; "mutation per slice for multi-slice features"), on frozen code, last, after the whole-candidate review of the
slice is accepted. Backend Stryker.NET only (frontend N/A: no frontend file changes). Config under
`docs/feature/story-6373-s05e-connection-ports/mutation/s<N>.json`; the mutate list is the slice's changed production files (the files in
the slice row); the `test-case-filter` names the slice's unit-test namespaces plus the adapter tests and keeps
`FullyQualifiedName!~API.Integration`; the acceptance suite is left out except the port-level `ConnectionSaveAtThePortTest` and
`Tests.Acceptance.OneStructure` (Stryker must skip the acceptance suite otherwise). Moved consumers have few mutants (a constructor type
and a call name); the adapter members carry the real mutants and are killed by `ConnectionReaderTest`/`ConnectionStoreTest`.
Minimum kill rate 80 %. A `CompileError` mutant counts as untested, not killed. Survivors are killed with targeted tests, not with
repeated long runs. Config traps (line ranges ignored by .NET, aborted sandboxes breaking Biome) are in the maintainer's notes: check
`ps` for an orphaned Stryker or `testhost` process before each run.

## Wave: DESIGN / [REF] Self-falsification (counterexamples attempted against this design)

| # | Counterexample tried | Result |
|---|---|---|
| 1 | "A delegating adapter makes the port a renamed repository." | True for delivery shape, deliberate: the value is the closed, role-named surface (no condition, no `IQueryable`, no `Remove(T)`) and a ratchet that stops a newcomer. S05g generalises. |
| 2 | "A no-tracking `All()` is cheaper for the list endpoints." | Refuted by E3: `ConnectionsController` and `DemoDataService` mutate or remove what they read, and `EncryptSecrets` looks only at tracked `Added`/`Modified` options; an untracked copy re-attached by `Update` marks the whole graph `Modified` and changes what is encrypted and written. D-4 keeps reads tracked. The adapter test asserts the returned entity is tracked. |
| 3 | "A port `SaveChanges()` that calls the sync `SaveChanges` is equivalent." | Refuted: the async path runs `SaveWithRetry` and the sync one does not (E3). `ConnectionStore.SaveChanges` calls the repository `Save()`, which awaits `SaveChangesAsync`. The port-level scenario (S1) fails if the secret is stored plaintext or the stale token is accepted. |
| 4 | "`ForecastUpdater` takes the repository from a generic argument in a method body, so a constructor-only scan misses it." | The shared rule reads generic arguments inside method bodies (E7, S05h `ForecastUpdater`-style fixture); the S2 oracle includes that case and a fixture. If the rule did not see it, the first RED is the fixture, and the support is extended before anything moves. |
| 5 | "Materialising `All()` changes behaviour where a caller relied on laziness." | Checked per caller (E2): `ConnectionHealthService` calls `.ToList()` itself on one path and projects on the other; `DemoDataService` removes while looping, which a list makes safer; `TeamsController` filters the result in memory; `ConnectionsController` reads it twice in two actions. No caller depends on a query composing. Same rows, same order. |
| 6 | "A connection id collides with a Team or Portfolio id." | `Find(int)`/`Exists(int)` are on `IConnectionReader` only and cannot be called with a unit id by a type that holds no unit port for that purpose; the name carries the entity. Rejected: a `ConnectionId` value type (it would touch every DTO and the wizard routes for no measured confusion). Not claimed: that a caller passing the wrong int is prevented. |
| 7 | "A scope-per-connection pass (`ConnectionHealthService`) or a queued job resolves a different store." | Both ports are scoped; a new scope resolves its own reader and store over its own context, as the repository does today (E4). `OAuth`/health tests stay as the proof. |
| 8 | "Moving the ports to Tracker integration breaks a module rule." | Possible, and unmeasured (E9): the new set-up → Tracker integration edge and the new ports in a module's `Contracts` may need rows in membership lists. The S1 oracle run is the whole `Architecture` namespace, so a missing row fails there and is added in the same commit; the fallback is R-1. |
| 9 | "The behaviour-free promise is false somewhere." | Every member equals the repository member it replaces by delegation (E1, D-2); the only deliberate difference is `All()` returning a list, shown equivalent in #5. Not executed: the equality is read, and proven by the existing tests and the adapter tests the host runs. |

**Formal verification (per claim).** Skill `nw-solution-architect-formal-verification` read this turn. No checker was run and none is needed for the claims below; the reason is stated per claim (a missing reason would be `INDETERMINATE`, never PASS).

| Claim | Model? | Reason / checker |
|---|---|---|
| Each port member equals the repository member it delegates to (same rows, includes, order, tracked state) | No model for it: no shared state, protocol, concurrency or crash window is added; one call to the same method on the same scoped context. | Adapter tests with independently built expectations (seeded connections with options, fields and mappings). Broad-law form: a seeded generator over 0 to 15 connections with 0 to 6 options each and a mix of secret and plain options; expected = built from the seed, never from the repository; seed printed on failure for replay; no property library in the test project, so a seeded `Random` generator with a halving shrink loop written in the test (shrinking not executed at design time). |
| Dependency law: after slice N no listed type depends on the connection repository; at S3 only the composition root and persistence adapters do | The law is a structural property of compiled IL, not of runtime states. | The IL scan (Mono.Cecil, `SmallTablePortsRule`) with a fixture per way of depending; the test is the checker. |
| Secrets encrypted and token applied through the store | No model for it: unchanged code (E3); the ports add no write path of their own. | Port-level scenario `ConnectionSaveAtThePortTest` and the existing integration tests. |
| Liveness | No liveness claim: no new scheduling, queue or background work. | — |

Runtime status of each claim: `DESIGNED_NOT_BUILT` (ports and tests do not exist yet). DESIGN axis: PASS for structure; proof axis:
the tests above, `INDETERMINATE` until the host runs them. Type strength: ports expose entities as the repository does (no new value
type); constructive exclusion is the closed member list and the ratchet; bypasses left open: the repository registration (D-7), any
reflection use, and direct `LighthouseAppContext` use by seeders (out of scope: they are not repository consumers).
Test time: default per-test budgets; no derogation requested, none needed (SQLite in memory, one module read per architecture class).

## Wave: DESIGN / [REF] Public-oracle chains (one per slice)

| Slice | User observation (maintainer/CI) | Stimulus through the public port | Independent expected observation | Falsifier |
|---|---|---|---|---|
| S1 | The set-up types and the connection controller no longer depend on the connection repository; a connection save still stores secrets encrypted and refuses a stale token. | `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest"`; and `--filter "FullyQualifiedName~ConnectionSaveAtThePortTest"` (the application-service port, `ConnectionSaveService`, on `ServicePortHarness`) | IL scan lists no dependent; the port signatures hold none of the banned types; the raw secret column differs from the plaintext and decrypts to it; a stale token leaves the row unchanged. | Re-injecting `IRepository<WorkTrackingSystemConnection>` into `UnitItemTypes` fails the scan naming the type; making `ConnectionStore.SaveChanges` skip `SaveChangesAsync`, or reading untracked, fails the scenario. |
| S2 | Tracker integration, Forecasting and Flow metrics read connections through the reader. | `… --filter "FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest"` | No dependent among the five types; `All()` equals the seeded set, tracked, materialised. | Resolving `IRepository<WorkTrackingSystemConnection>` in `ForecastUpdater` again fails it. |
| S3 | Only `Program` and the persistence adapters touch the connection repository; the connection list, wizard and demo reset answer as before. | `… --filter "FullyQualifiedName~NoOneReachesTheConnectionTableExceptThePortsArchUnitTest"` | Assembly-wide scan equals the allowed homes; `Add` then `SaveChanges` stores an encrypted new connection. | Adding a `GetRequiredService<IRepository<WorkTrackingSystemConnection>>()` anywhere fails it. |

No slice needs unrelated stimuli or independent results. Behaviour-free moves are proven by the existing GREEN tests plus the
ratchets, per the backend test rules; the one port-level scenario (S1) pins the save path the brief singles out.

## Wave: DESIGN / [REF] Impact closure (consumers, tests, exports, metadata)

| Item | Disposition |
|---|---|
| Production consumers (15 files) | `CHANGED` per slice table. |
| `Program.cs` | `UNCHANGED_COMPATIBLE`: keeps `IRepository<WorkTrackingSystemConnection>` (line 1286); the two ports are registered in `TrackerIntegrationModule` (S1), not here. |
| `IRepository<T>`, `WorkTrackingSystemConnectionRepository`, `RepositoryBase<T>` | `UNCHANGED_COMPATIBLE` (the adapters and other entities use them). |
| `LighthouseAppContext` (`PreprocessDataBeforeSave`, `SaveWithRetry`) | `UNCHANGED_COMPATIBLE`. |
| `IConnectionMappingStore`, `ConnectionMappingStore` (feature D) | `UNCHANGED_COMPATIBLE` (a separate narrowed port for the mapping). |
| `ApiHelpers` | `CHANGED` in S1 (one variant); the generic `GetEntityByIdAnExecuteAction` stays. |
| Exports, public API surface, DTOs, routes | `UNCHANGED_COMPATIBLE`. The new ports are public interfaces in `Contracts`; no consumer outside the 15. |
| Tests naming the old port (54 files) | 19 re-wired (mocks, per slice), 35 unchanged (container seeding). Exact set is what each slice's compile shows. |
| Test builders / support | `TestHelpers/UnitPorts` (or sibling) registers the ports in the harness container (acceptance designer, S1). The harness builds `WorkTrackingSystemConnection` through `WorkTrackingSystemFactory` already (`UnitPorts.AConnection`): reused. |
| Architecture lists | `RepositoryLeakRatchetArchUnitTest.ApiTypesThatDependOnARepository` (15 → 11 over S1 and S3; `FilesThatCallGetAllByPredicate` unchanged), `TrackerIntegrationModuleBoundariesArchUnitTest` (S2: lines naming `OAuthService`/`ConnectionHealthService -> IRepository`1`, and the test at line 270), module-membership and context-contract lists for the new ports and the set-up → Tracker integration edge (S1). Every list only shrinks: the boundaries test does not count an edge into the two ports, so no edge row is added (AFK decision 2026-12-03 19:50). |
| Build and package metadata, manifest, lock | `UNCHANGED_COMPATIBLE`: no project reference, package or migration change; no schema change. |
| Agreement analysis | The shared contracts touched are the two new ports (producer: the adapters; consumers: the 15 files, each `Migrated` in its slice) and `IRepository<WorkTrackingSystemConnection>` (consumers: the adapters and 35 seeding test files, `UnchangedCompatible`). Recorded in `nwdes` with `agreement add` per port at S1. No wire or persisted format changes. |
| Architectural tests | Applicable: one ratchet per slice plus the S3 final guard (D-6). |
| Contract tests | N/A: producer and consumers sit in one deployable and change in the same commits; the primary oracle covers them. No persisted or wire data changes. |
| Test substrate | Driving port: the arch tests read the compiled production assembly through `IlDependencies.ReadModule(typeof(Team).Assembly)`; adapter and scenario tests build `LighthouseAppContext` on SQLite in memory through `ServicePortHarness`; runner `dotnet test` (NUnit, no new package). Declared and present: Mono.Cecil via `IlDependencies`, ArchUnitNET. Per-test budget: default (no derogation). Feature share of the 300 s default suite: the three arch classes share one module read (they are the heavy ones; run beside EXAMINE per the host rule), the rest are SQLite-in-memory. |

## Wave: DESIGN / [REF] Risks

| # | Risk | Mitigation |
|---|---|---|
| R-1 | The new set-up → Tracker integration edge and the new `Contracts` types may need rows in module-boundary or membership lists (E9: unmeasured). | The S1 oracle run is the whole `Architecture` namespace: a failing list fails in S1 and the row is added there, stated in the commit. Fallback if a rule forbids the edge: move the two ports to Organisation set-up `Contracts` and add the two Tracker integration edges to R-OS4's list, as ADR-270 allows by amendment; the consumers' code changes only by a `using`. Engineering choice, no product impact. |
| R-2 | Reads must stay tracked or secrets are stored in the clear or the token check is skipped (E3). | D-4, D-5, the port-level scenario and the adapter's tracked assertion. |
| R-3 | `All()` materialises (a list), which changes query count for `ConnectionHealthService` (one read instead of two on one path). | Output equal; fewer reads; recorded as equivalent (self-falsification #5). |
| R-4 | Feature D S4 (slice 11) is not yet written and could touch a target. | Before S2 and S3 re-run `git diff --stat <S1 base>..HEAD -- <the target list>`; a change to a target is rebased over, never copied. S4 is first-run set-up and levels (Overview, structure), so none is expected. |
| R-5 | Size: S3 has 6 consumer files, 3 of which are controllers with many call sites. | Mechanical: a constructor type and about 9 call names; `OwnerSettingRefusals` split first as its own commit. |
| R-6 | Architecture classes load a very large test host. | Plain `dotnet test` argv above (no memory cap), background job, one slice's gates at a time, build server shut down between. |
| R-7 | The brief and catalogue are out of date (names 7 consumers, claims two lists shrink). | Corrected here; the catalogue row for S05e is updated at finalize (SSOT list). |

## Wave: DESIGN / [REF] SSOT edits pending (applied at S3, in the same Story)

- `ARCHITECTURE.md` §4 (Tracker integration row: connections reached through `IConnectionReader`/`IConnectionStore`; the new Organisation set-up → Tracker integration edge if R-1 holds), §6 (the `ApiTypesThatDependOnARepository` count 15 → 11; the `GetAllByPredicate` allow-list number is stale in §6 and is 9, fixed if S05c did not), §7 (the store keeps the token and the encryption on the same `SaveChangesAsync` path), §8 (one line: connection access goes through the two ports).
- ADR-270: Decision 1 row of Tracker integration and the ratchet list (R-T8 connection edges gone), the "Organisation set-up → Tracker integration" row (edge now real, through `Contracts`), and the sentence "repositories stay until the repository Stories (S05c to S05e)" (S05e done).
- Catalogue `epic-6264-modular-monolith/feature-delta.md`: S05e row (15 consumers, 3 slices) and the brief's slice-17 consumer list.
- Evolution record `docs/evolution/story-6373-s05e-connection-ports/evolution.md` at finalize (the finalize checklist of `.claude/skills/feature-checklists/SKILL.md`, every item answered).

## Wave: DESIGN / [REF] Open questions

None for the maintainer: no product decision. Engineering questions, taken as recommended and reversible:
OQ-1 port placement (D-1; fallback R-1), OQ-2 `All()` as a materialised list (D-4), OQ-3 adapters delegate to the repository (D-2),
OQ-4 whether `IConnectionStore` should one day also carry `Find` for write-then-read callers (not needed by any consumer today; S05g).

## Wave: DESIGN / [REF] Architecture summary (for the maintainer)

**1. The feature's shape in hexagonal terms.**

```
 DRIVING ADAPTERS (API)                       APPLICATION / DOMAIN
 ----------------------                       --------------------
 WorkTrackingSystemConnectionController *M    ConnectionSaveService *M  (Organisation set-up)
 WorkTrackingSystemConnectionsController *M   ConnectionMappingAdministrationService *M
 WizardsController *M                         UnitItemTypes *M
 OwnerSettingRefusals *M  (split first)       ConnectionHealthService *M, OAuthService *M (Tracker integration)
 TeamsController *M, PortfoliosController *M  DemoBlockedHistory/PercentilesBackfillHandler *M (Flow metrics)
 DemoDataService *M (Platform)                ForecastUpdater *M (Forecasting adapter)
          |                                              |
          +-------------> PORTS (Tracker integration Contracts) <-----+
                         IConnectionReader  NEW  Find / Exists / All
                         IConnectionStore   NEW  Add / Update / Remove(id) / ApplyConcurrencyTokenForEdit / SaveChanges
                                           |
 DRIVEN ADAPTERS (Tracker integration/Adapters/Persistence)
   ConnectionReader NEW, ConnectionStore NEW  --delegate-->  IRepository<WorkTrackingSystemConnection>
                                           |                  (WorkTrackingSystemConnectionRepository, UNCHANGED)
                                           v
                              LighthouseAppContext (UNCHANGED: encrypts secrets, SaveWithRetry)  -->  database
```

New: two ports, two adapters, three architecture oracles, one port-level scenario. Modified (`*M`): the 15 consumers (a constructor type and
call names), `TrackerIntegrationModule` (registrations), `ApiHelpers` (one variant). Unchanged: the repository, its registration, the
context and its save path, every DTO and route, `IConnectionMappingStore`, the frontend. **No new external call.** One new
edge in code: Organisation set-up → Tracker integration `Contracts` (R-1).

**2. Design patterns weighed.**

| Pattern / principle | Verdict | One line of why |
|---|---|---|
| Interface segregation (reader vs store) | **Chosen** | A read-only caller (`WizardsController`, the demo handlers, `ForecastUpdater`) cannot write; 11 of 15 consumers only read. |
| Dependency inversion through `Contracts` ports | **Chosen** | Consumers in six contexts depend on an interface in the owning context, not on EF-shaped `IRepository<T>`. |
| Adapter over the existing repository (delegation) | **Chosen** | One owner of the include shape and the save path; the equality with today is by construction. |
| Optimistic concurrency token | **Kept, unchanged** | `ApplyConcurrencyTokenForEdit` is a delegation; the token advances only on the human-edit path. |
| Unit of work | **Kept, not re-modelled** | `SaveChanges()` is the scoped context's save; a separate unit-of-work type would add a layer for no consumer. |
| Plain adapter over `LighthouseAppContext` (S05h style) | **Rejected** | Would copy the include shape and force S05g to reconcile two owners; the repository still exists here. |
| One `IConnectionRepository` / generic `ISmallTableStore<T>` | **Rejected** | A renamed `IRepository<T>`; names no role and brings conditions back. |
| Port placement in Organisation set-up (as `IUnitReader`) | **Rejected** (fallback R-1) | Tracker integration owns connections (ADR-270) and R-OS4 limits its reach into set-up to one edge. |
| Value object `ConnectionId` | **Rejected** | No measured id confusion; it would touch every DTO and route. |
| Domain events, outbox, CQRS | **Not applicable** | No cross-context reaction changes; no new write side effect; a read/write split is the reader/store already. |
| Specification / `Expression` parameters | **Rejected** | Zero consumers need a condition (E2); a named member cannot reopen the question. |
| JSON column versus child table | **Not applicable** | No schema change. |
| Ratchet with an inline list shrinking to empty (ADR-268) | **Chosen** | Stops a newcomer and shows progress; ends as a permanent guard. |

## Wave: DELIVER / [REF] Start (2026-12-02, AFK)

- Trigger: Story 6491 Resolved on main (maintainer: 6493 is frontend-only and does not block this backend-only Story).
- Rigor profile `standard` for S1–S3 (acceptance designer, crafter and architect on sonnet; reviewers and examiner on
  haiku). EXAMINE observation-gap waivers as for the earlier Stories of Epic 6507 (maintainer, 2026-12-02).
- Slice wrap-up: refactor, review and mutation per slice. Architecture tests run plainly with `dotnet test`
  (the memory-cap wrapper the first design draft named was removed from the declared commands, 2026-12-02).

## Resume here (2026-12-02 evening; S1 and S2 done and pushed, S3 next)

**Done.** S1 (the two ports; set-up and the single-connection controller) and S2 (connection health, OAuth, the
forecast updater and the two demo backfill handlers read through `IConnectionReader`, which gained `All()`): each
oracle approved with its RED observed, crafted GREEN, refactored, slice review accepted, mutation gate met (see
`mutation/results.md`). Pushed to main at the end of the evening with the full gates green.

**Next, in order.**
1. S3 (#6373 stays Active): the connections and wizards controllers, `OwnerSettingRefusals`, the Team and Portfolio
   controllers and `DemoDataService` onto the ports; `IConnectionStore` gains `Add`; the global guard
   `NoOneReachesTheConnectionTableExceptThePortsArchUnitTest`; `ApiTypesThatDependOnARepository` 14 → 11. Prefactoring
   first, as its own commit: `SettingsOwnerKind` out of `API/Helpers/OwnerSettingRefusals.cs`. Build the prompts with
   `nwdes prompt` (acceptance designer → oracle reviewer → crafter), as for S1 and S2.
2. Final refactor across S1–S3, then the whole-candidate review (`--subject candidate`, haiku), EXAMINE (haiku,
   observation-gap waivers as before), the final mutation run on files changed after their slice's run, the full
   gates, the finalize checklist (`feature-checklists`), and the SSOT edits listed above (ARCHITECTURE.md §4/§6/§7/§8,
   ADR-270 Tracker integration row).
3. Then S05g #6375 (DESIGN first), then the Epic 6507 wrap-up; then Epic 6511.

**Residuals for the final refactor (from the slice reviews).**
- `ConnectionSaveService` holds six collaborators (one more than before S1): state the break or group the reader and
  store behind one collaborator.
- `TestHelpers/UnitPorts.cs` calls the ports by reflection on member names (needed for the RED before the ports
  existed): switch to typed calls once S3's `Add` exists.
- The S2 oracle's comments start with internal labels (`T2:`, `L1:`): keep the sentence, drop the label (a comment-only
  oracle edit needs the oracle re-approved).
- R-1 says "one edge row"; S1 added three per-type rows to `OtherOutsideTypesReachingTheApplication` (the three set-up
  services) and S2 three more (the demo handlers, `ForecastUpdater`): reconcile the wording, or move the set-up →
  Tracker integration edge to the contracts rule.
- S2 changed `WriteBackRoundBoundariesArchUnitTest`: Forecasting may now reach Tracker integration's `Contracts`
  (the cross-context edge is owned by the contracts rule). Confirm at the candidate review.

- `TrackerIntegrationModuleBoundariesArchUnitTest.OtherOutsideTypesReachingTheApplication` grew by exact types (S1: the
  three set-up services; S2: the two demo handlers and `ForecastUpdater`), each admitting every edge of that type into
  Tracker integration's Application and Contracts. Narrow each to its `IConnectionReader`/`IConnectionStore` edge, as
  `WriteBackRoundBoundariesArchUnitTest` now does, and fix the "The list only shrinks" comment.
- `ConnectionHealthService` has no fast test (only the host-level `API/Integration/TaskManager` specs reach it), so the
  S2 mutation run could not see its changed lines: move its rows down to the service port.

**Not run locally before the push (maintainer's call, 2026-12-02 21:35).** The full filtered `dotnet test` never ran
on S1 or S2; Test-Fast, the whole `Architecture` namespace, the slices' named classes and the
`API/Integration/TaskManager` specs did. After the rebase onto main only `dotnet build`, `pnpm build` and the two
classes next to the one conflict ran. CI is the first full run: check it before starting S3.

**Environment notes.** Agents on `standard` hit their 40-turn limit on craft; resume them with a short "finish and
report" message. A whole `Architecture` namespace run takes about 7 minutes on an idle machine.

### AFK decision (host, 2026-12-03 19:50): S3 slice review finding 1

The S3 slice review rejected the growth of `TrackerIntegrationModuleBoundariesArchUnitTest.OtherOutsideTypesReachingTheApplication` (a list that only shrinks) by `DemoDataService`. Decision, taking the residual the S1 and S2 reviews left for the final refactor now instead: the two connection ports `IConnectionReader` and `IConnectionStore` are Tracker integration's published contracts for other contexts, so the boundaries test stops counting an edge into either of them, the same way `WriteBackRoundBoundariesArchUnitTest` already excludes `IConnectionReader`. Every list entry whose only edge was a connection port (S1's set-up services, S2's demo handlers and `ForecastUpdater`, S3's `DemoDataService`) then comes off the list, which the test's own "entry with no edge" check enforces. The comment "The list only shrinks" stays true. Rejected: moving the ports to Organisation set-up's Contracts (the approved oracles name the Tracker integration ports, and the table belongs to Tracker integration).

### Candidate review finding (2026-12-03 20:50): SSOT reconciliation

ADR-270 updated to what shipped: the Tracker integration row (connections only through the two ports), the Organisation set-up → Tracker integration edge (now a code edge through the published ports), R-T4 (5 entries, edges into the two ports not counted), R-T6 (11 edges, `ConnectionHealthService` no longer reaches `IRepository<T>`; `ICryptoService` named) and R-T8 (2 edges, its own verdict records). `ARCHITECTURE.md` §6 needed no edit: it names no `ApiTypesThatDependOnARepository` count, and its `GetAllByPredicate` allow-list already reads 9. §7 already stated the shared `SaveChangesAsync` path.
