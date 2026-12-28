<!-- markdownlint-disable MD024 -->
# Feature: epic-6264-modular-monolith

ADO Epic #6264, **Architecture Cleanup: Path to Modular Monolith**. Lighthouse is already a hexagonal modular monolith on paper (ARCHITECTURE.md §4, ADR-027) and partly in tests (ArchUnitNET, #5101). The code itself is still organised by technical layer. This Epic makes the modules, bounded contexts in DDD terms, visible in the folder tree on both stacks. It also enforces their boundaries by namespace and import rules, shapes ports by role instead of generic CRUD, and shrinks the shared kernel. It changes no behaviour, no topology and no part of the single-binary distribution.

ADO Epic: <https://dev.azure.com/letpeoplework/Lighthouse/_workitems/edit/6264>

This Epic is a **story catalogue** rather than a slice plan. Its Stories are picked up one at a time over months, interleaved with other work. Each one runs its own DESIGN → DEVOPS → DISTILL → DELIVER, and each must be releasable on its own (D-6264-3).

## Wave: DISCUSS / [REF] Precursor inheritance

- **Primary source**: the Epic brief (ADO description, F1–F12, goal, non-goals, guardrails, DoD, risks, open questions). Its substance is carried below. Where today's code disagrees with a number in the brief, the brief is corrected in [REF] Outcome KPIs, and the real number is the baseline.
- **ADR-027** (`docs/product/architecture/adr-027-target-architecture-modular-monolith-domain-events-cqrs-lite.md`) stands: D4 (single store, single binary, no broker), D5 (one assembly; re-examined only by S09b), D6 (CQRS-lite on one store), D7 (no Event Sourcing).
- **Epic #5121** delivered the dispatcher seam and the ArchUnitNET harness (#5101) that this Epic's ratchets build on.
- **ARCHITECTURE.md §4 lists nine modules**, including **Reports**, which was added after the brief was written. The brief says eight. This Epic adopts nine (D-6264-6).
- **DISCOVER and DIVERGE were explicitly skipped by the maintainer** (D-6264-1). There is no `diverge/` artefact. The risk is low because the Epic's direction is already fixed by ADR-027, and no user-facing choice is being made.

## Wave: DISCUSS / [REF] Persona ID

- **`lighthouse-maintainer`** (`docs/product/personas/lighthouse-maintainer.yaml`, alias `lighthouse-developer`): the core contributor who builds features and carries them through release. In this Epic they are the one who opens the repo, looks for "where does Forecasting live?", and either finds a folder or reads a table in ARCHITECTURE.md and grep-hunts. A second persona is the **CI build**, the one that says "no" when a boundary is crossed.
- No end-user persona. Every Story is `@infrastructure`.

## Wave: DISCUSS / [REF] JTBD (infrastructure-only framing)

Every Story is `job_id: infrastructure-only` and carries an `infrastructure_rationale` (D-6264-2). No entry is added to `docs/product/jobs.yaml`.

Shared rationale: the Epic is a behaviour-free refactor, and that is the whole point. Its value is observable by developers and CI only: a folder tree that names the nine contexts, ArchUnit and import-boundary rules that fail and name the offending file, ports that hand a consumer only what it needs, and shorter files. A user-visible change would be a defect against this Epic's guardrails. Each Story's own rationale names the specific developer- or CI-observable change.

## Wave: DISCUSS / [REF] DDD vocabulary used in this Epic

| DDD term | Meaning here | Where it lives in Lighthouse today |
|---|---|---|
| **Bounded context** | A part of the model with one consistent language and one owner. **One bounded context = one module.** | The nine modules of ARCHITECTURE.md §4. Today they are a table plus namespace or type-set ArchUnit rules, not folders. S01 confirms them, and S02/S03*/FE2 make them folders. |
| **Context map** | How contexts relate: upstream/downstream, customer/supplier, conformist, anti-corruption layer (ACL), shared kernel, published language. | Implicit in the §4 mermaid graph (legal cross-module edges only). S01 makes it explicit, with relationship types. |
| **Ubiquitous language** | The terms domain and code share, per context. | The seeded defaults in `TerminologySeeder.cs` (Feature, Work Item, Team, Portfolio, Delivery, Cycle Time, Throughput, WIP, Blocked, SLE). Code uses the seeded default terms, and Settings → Terminology renames only what a user sees. Drift: `Project` for Portfolio, the generic `*Service` suffix. S01 writes a glossary per context; FE6 and the backend renames follow it. |
| **Aggregate** | A consistency boundary: what must be valid within one transaction, changed only through its root. | The concurrency-tokened config roots (ARCHITECTURE.md §7): Team, Portfolio, WorkTrackingSystemConnection, Delivery, RBAC (UserProfile / RbacGroupMapping / ApiKey). Also Feature (the rich exception), WorkItem (anemic) and Report. S08 names them per context. **S13** then makes persistence follow those boundaries: today `Feature` loads drag in Forecasting-owned forecast rows (`Feature.Forecasts`/`StartForecasts` → `SimulationResults`), and the pilot makes Forecast its own aggregate referencing `FeatureId`. |
| **Value object** | An immutable, identity-less value, valid on construction. | Scattered in `Models` (e.g. `FeatureOrderKey`, `RemoteRecordStamp`, `StalenessPolicy`, `ReportOwner`, `UpdateKey`). `WorkTrackingSystemOptionsOwner` is a base class where a value object may fit (S07c). |
| **Domain event** | A fact that happened in one context, which another context reacts to. | `Models/Events/*` (15 events), published after commit via `IDomainEventDispatcher` (ARCHITECTURE.md §5). Transport only, not Event Sourcing (ADR-027 D7). S09a prefers events for cross-context reactions. |
| **Anti-corruption layer (ACL)** | A translating layer that keeps an upstream model out of ours. | **WorkTracking-Integration**: the Jira / ADO / Linear / CSV / ServiceNow connectors translate tracker issues into `WorkItem` / `Feature`. `WorkItemCategoryCrossing` and the `*WorkItemMapper`s are the translation. S06 sharpens its port by capability. |
| **Shared kernel** | Model that several contexts share by agreement, kept small. | `Models` (242 files today), which mixes the true kernel with module-owned DTOs. S04a/S04b reduce it. |
| **Published language / open host** | A stable, documented contract offered to many downstreams. | The public HTTP API consumed by the SPA and by Lighthouse-Clients (CLI/MCP). Its shapes are frozen by this Epic. |

## Wave: DISCUSS / [REF] Scope Assessment

**Oversized by every heuristic, deliberately (maintainer decision D-6264-3).** The catalogue holds 39 Stories (33 backend, 6 frontend), touches all nine contexts on both stacks, and spans months. It is not split into separate Epics. Every Story is independently releasable: finished alone, it leaves trunk greener and the structure measurably better, even if no other Story ever ships. That already satisfies the "each Epic ships on its own" rule at Story granularity, so a split would add ceremony without value.

**Elephant-carpaccio slicing is deferred to each Story's own DESIGN and roadmap** (D-6264-4). Sizes below are Story-level (S ≤ 3 days, M ≈ 1 week, L > 1 week, and L must be carpaccio-sliced at its DESIGN). They are not ≤ 1-day slices.

## Wave: DISCUSS / [REF] Journey

The developer's journey is in `docs/product/journeys/epic-6264-modular-monolith.yaml`.

- **Before**: "Where does Forecasting live?" → a table in ARCHITECTURE.md, then `grep` across `Services/Interfaces` (42 loose files), `Services/Implementation` (58 loose files) and `Models` (242 files). A new `GetAllByPredicate` call or a controller injecting `IRepository<Team>` passes review unnoticed. In the frontend, a `components/` file importing from `pages/` compiles fine.
- **After**: `Modules/Forecasting/` holds the context: its domain, application contract and adapters. `dotnet test --filter FullyQualifiedName~ArchitectureTests` fails and names the file when a boundary is crossed. `pnpm biome check ./src` (or the chosen tool) fails and names the import.
- Emotional arc: **wary** (every move is a merge-pain risk) → **steady** (each Story is small, green and ratcheted, and the tree gets clearer one context at a time) → **confident** (the structure explains itself, and the rules keep it that way).

## Wave: DISCUSS / [REF] Story Map

### Backbone (developer activities, left to right)

| Decide the shape | Guard what exists | Package the contexts | Narrow the ports | Thin the adapters & services | Strengthen the domain | Close the kernel & contracts | Frontend mirror | Keep the tests fast and lean |
|---|---|---|---|---|---|---|---|---|
| S01, S02 | S04a, S05a, S11 | S03a–h | S05b–g, S06 | S07a–d, S12a–c | S08, S13, S10 | S04b, S09a, S09b | FE1–FE6 | T1–T4, FE7 |

### Pick-up groups (an order of preference, not a schedule)

- **G0. Independent and cheap; can go first**: S04a, S05a, S11, FE1. Each one adds a ratchet or fixes housekeeping, depends on nothing, and is useful even if the Epic stops there.
- **G0b. Next up (maintainer, 2026-10-31): the test-infrastructure track.** Slow test runs, and test runs that exhaust memory when sessions run in parallel, slow every other item down, so this track goes before the rest of the Epic. Suggested order: T3 (worker caps, immediate relief) → T1 (the test-host memory leak) → T2 (host per fixture + guard), with FE7 alongside → T4 last (budgets calibrated on the faster suite).
- **G1. Decide**: S01 (bounded contexts, context map and layout ADR) → S02 (Metrics pilot). **S02 is a gate**: its lessons-learned amend the ADR and decide whether and how S03* continue (risk: churn without payoff).
- **G2. Can run before or alongside packaging** (they narrow and thin, so packaging moves less): S12c (before any S03 moves that context's DTOs), S12a, S12b, S05b, S05c, S05d, S05e, S06, S07a–d, S08 (catalogue step), FE4, FE5, FE6, FE7.
- **G3. Packaging, one context per Story, after S02's gate**: S03a–h, FE2 (per module), FE3.
- **G4. End states**: S04b (after all S03*), S05g (after S05a–f and the remaining callers), S09a (after all S03*).
- **G4b. After S08's catalogue**: S13 (aggregate boundaries in persistence; the Forecast pilot can start as soon as S08 has named the Forecast aggregate, before or alongside S10).
- **G5. Deliberately last**: S10 (spike first), then S09b (an ADR decision once its preconditions hold; it may conclude "no").

### Dependency graph

`==>` is a hard dependency (cannot start before). `-->` is soft (better after, not blocking).

```text
G0  S04a   S05a   S11   FE1
                          \
G1  S01 ==> S02 (pilot gate) ======================+
     \\                                             \\
      ==> FE2 <== FE1                                ==> S03a..S03h (one per context)
                                                         ^    ^
    S12c -------- before that context's DTO move -------+    |
    S05c/d/e, S06, S07a-d, S12a/b --- soft (less to move) ---+

    S05a ==> S05b..S05f ==> S05g
    6474 slice 03 ==> S05c (Unit ports; S05d absorbed);   6474 feature D --> S05e
    S05a ==> S05h ==> S05g;   S05b --> S05h (soft);   6474 slice 3 / feature C --> S05h's last groups
    S02 -?-> S05f            (S02's DESIGN decides whether it absorbs S05f)
    S03a..h ==> S04b
    S03a..h ==> S09a ==> S09b (also needs: no cycles between contexts)
    S08 (catalogue) ==> S13 (aggregate boundaries in persistence; Forecast pilot)
    S08 (catalogue) ==> S10 (table ownership follows aggregate ownership)
    S13 --> S10   (before or alongside; S13 removes cross-context navigation S10 then forbids)
    S03c (Forecasting packaged) --> S13 (soft; the Forecast aggregate's home)
    S03a..h ==> S10 (spike first)
    S01 (glossary) --> FE6, backend renames in S06/S03*
    FE1 --> FE3, FE4, FE5, FE7;   FE4 --> FE2 per module (soft)
    FE5 <-> FE7 (soft, either order: smaller units are easier to test directly)
    T3 (independent)   T1 --> T2 (soft: name the leak before reducing hosts)
    T2, FE7 --> T4 (soft: calibrate budgets on the faster suite);   FE7 <-> T4 share the frontend budget
```

### Priority Rationale

1. **G0 first**: four ratchets that cost a day or two each, stop drift today, and are worth having even if nothing else ships. FE1 is the frontend's only enforcement baseline. Nothing exists there now.
2. **S01 before any move**: without the layout and the context map, every later Story would invent its own folder shape.
3. **S02 as the explicit go/no-go**: the brief's own risk mitigation. Metrics has the most `GetAllByPredicate` calls and no namespace of its own, so it tests the layout hardest.
4. **G2 before G3 where possible**: thinning and narrowing first means packaging moves smaller, cleaner code. S12c is a hard precondition for moving DTOs.
5. **End states and S10/S09b last**: they need the whole codebase ready (all contexts packaged, contracts in place, no cycles), and S10 carries the EF-migration risk.
6. **The test-infrastructure track (G0b) before the rest, added 2026-10-31**: every other item pays for a slow and memory-hungry suite on each run, and parallel sessions currently kill each other's test runs. See [REF] Stories → Test-infrastructure track.

## Wave: DISCUSS / [REF] How to pick up a Story

When a Story is picked up, possibly months from now:

1. **Read**: this feature-delta's [REF] sections (DDD vocabulary, Story Map, Cross-Cutting Impact Checklist, Outcome KPIs + guardrails, Wave Decisions, Risks), the Story's brief in `slices/`, and, once S01 has landed, the bounded-context and layout ADR with its context map and glossary. Re-check the brief's numbers against the code, because baselines drift.
2. **Run the waves for that Story only**: DESIGN → DEVOPS → DISTILL → DELIVER. DESIGN produces the carpaccio slices (≤ 1 day each) and the roadmap. Re-run the 9-item DoR on the Story itself at pick-up.
3. **Recurring per-Story checklist** (every Story, every PR):
   - [ ] **Ratchet in the same PR**: the ArchUnit or import-boundary rule that the Story makes pass is added or tightened in that PR. Baselines are inline file lists, not counts, so the failure names the file. A rule is never loosened.
   - [ ] **Behaviour-free**: routes, DTO shapes, serialized responses, UI pixels and topologies are unchanged. The existing API, E2E and response tests stay green unmodified, apart from tests that move along with the logic they cover.
   - [ ] **Mutation score in the touched area does not drop** (Stryker.NET / Stryker, CLAUDE.md minimum 80% for new code). Run it last, on frozen code.
   - [ ] **Moves separate from edits**: a pure move or rename commit (`refactor(<module>): move …`) and a separate edit commit, so review and `git log --follow` stay readable.
   - [ ] **ARCHITECTURE.md updated in the same change** (§4 module map, anchors and diagram; §6 for read-side ports; §12 for frontend). The ADRs are updated where a decision changes.
   - [ ] **One context at a time**: old and new layouts coexist until that context is fully migrated.
   - [ ] **Terminology**: new names follow S01's glossary and the seeded default terms.
   - [ ] **Cross-cutting re-check**: RBAC, Lighthouse-Clients, Website, usage-data event and UI sketch, answered for this Story with no silent N/A (default answers are in [REF] Cross-Cutting Impact Checklist).

## Wave: DISCUSS / [REF] Stories

Conventions for every Story: `@infrastructure` · `job_id: infrastructure-only` · behaviour-free. AC are developer- or CI-observable. Each brief is at `slices/slice-NN-<id>-<name>.md`.

### Backend track

#### S01 — Bounded contexts, context map and layout (ADR)

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: none · Brief: `slices/slice-01-s01-bounded-contexts-context-map-layout.md` · Natural DESIGN owner: **nw-ddd-architect**

- infrastructure_rationale: docs-only. It records the target shape every later Story moves towards. Without it, each Story would invent its own layout.
- Narrative: the maintainer sees nine modules in a table but no agreed folder shape, no relationship types between them, and drifting names. One ADR, covering both stacks, frames the nine modules as bounded contexts. It draws the context map, sets the layout (backend `Modules/<Context>/…`, frontend feature folders), the shared-kernel allowed content and the naming conventions, and gives a ubiquitous-language glossary per context.
- Elevator Pitch. **Before**: "Where should a new Forecasting policy go, and may Reports call Metrics?" Answer: read §4, guess. **After**: open the new ADR and see the nine contexts, a context map that shows WorkTracking-Integration as the ACL in front of Jira/ADO/Linear/CSV/ServiceNow and Reports as a conformist downstream of Metrics, the folder template, and a glossary row `Portfolio → a set of Features tracked together → Portfolio (code drift: Project)`. **Decision enabled**: S02 pilots exactly this layout. Every later Story cites the ADR rather than re-deciding.
- AC:
  - [ ] ADR (Status Accepted) confirms **nine** contexts and records the correction from the brief's eight (Reports).
  - [ ] Context map, both an ASCII or mermaid picture and a table: each edge is typed (customer/supplier, conformist, ACL, shared kernel, published language). External upstreams (trackers, OIDC IdP) and downstreams (Lighthouse-Clients, PostHog) are shown. WorkTracking-Integration is named the ACL.
  - [ ] Ubiquitous-language glossary per context (term → meaning → code name) that flags drift: Project vs Portfolio, `*Service` suffixes, configurable Terminology display terms vs the seeded-default code names.
  - [ ] Layout for both stacks, interfaces co-located with implementations, shared-kernel allowed content, naming conventions (use case / policy / calculator / projector / query instead of `*Service`).
  - [ ] Resolves the brief's open questions "Is Platform/Persistence a module or composition-root infrastructure?" and "`Domain/Application/Adapters` vs vertical slices per use case", with reasons. Records an answer to "order of F5/F6 vs F3", or leaves it to S02.
  - [ ] ARCHITECTURE.md §4 links the ADR and states nine bounded contexts.

#### S02 — Metrics pilot (the go/no-go gate)

`@infrastructure` · job_id: infrastructure-only · **Size L** · Depends on: **S01 (hard)**; S05a (soft) · Brief: `slices/slice-02-s02-metrics-pilot.md`

- infrastructure_rationale: Metrics is the context with no namespace of its own (a type-set rule today) and the heaviest `GetAllByPredicate` user. Packaging it proves or disproves the layout before the remaining eight contexts move.
- Elevator Pitch. **Before**: Metrics is "`*MetricsService`, `Percentile*`, `XmR*`, `Baseline*`" flat in `Services/Implementation`. **After**: `Modules/Metrics/` exists. `dotnet test --filter FullyQualifiedName~ArchitectureTests` runs a namespace-based Metrics rule in place of the type-set rule. The ADR carries a dated "lessons from the pilot" amendment. **Decision enabled**: continue with S03* as-is, continue with an amended ADR, or stop the packaging track.
- AC:
  - [ ] Metrics types live under the ADR's folder and namespace. The type-set ArchUnit rules are replaced by namespace rules in the same PR.
  - [ ] Metrics reads persistence through read ports, not `IRepository<T>`, or S02's DESIGN explicitly hands that to S05f.
  - [ ] All tests green, API responses unchanged, mutation score in Metrics not lower.
  - [x] ADR amended with lessons learned and an explicit **go / go-with-changes / stop** for S03*: go-with-changes (2026-11-09).

#### S03a–S03h — Package each remaining context (one Story per context)

`@infrastructure` · job_id: infrastructure-only · **Size M–L each** · Depends on: **S01 (hard), S02 gate (hard)**; S12c for that context's DTOs (hard before moving them); S05c/d/e, S06, S07* (soft) · Briefs: `slices/slice-03…10-…`

| Story | Context | Brief |
|---|---|---|
| S03a | Tracker integration (was WorkTracking-Integration; done 2026-11-17) | `slice-03-s03a-package-worktracking-integration.md` |
| S03b | WorkItems / Sync | `slice-04-s03b-package-workitems-sync.md` |
| S03c | Forecasting | `slice-05-s03c-package-forecasting.md` |
| S03d | Promises (was Portfolio / Delivery; done 2026-11-17) | `slice-06-s03d-package-portfolio-delivery.md` |
| S03e | Access and Licensing (was RBAC / Identity; done 2026-11-22) | `slice-07-s03e-package-rbac-identity.md` |
| S03f | Platform / Persistence (or composition-root infrastructure, per S01) | `slice-08-s03f-package-platform-persistence.md` |
| S03g | Refinement | `slice-09-s03g-package-refinement.md` |
| S03h | Reports | `slice-10-s03h-package-reports.md` |

- infrastructure_rationale: each Story moves one context out of the layer-first folders into its own, so the tree names it. Behaviour is unchanged.
- Elevator Pitch (template). **Before**: the context is spread over `Services/Interfaces/<X>`, `Services/Implementation/<X>`, loose files and `Models`. **After**: `Modules/<Context>/` holds it. Its ArchUnit rule is namespace-based. The count of files left in `Services/Interfaces` + `Services/Implementation` drops by that context's files. **Decision enabled**: the next context can be packaged, and S04b/S09a get one step closer.
- AC (each):
  - [ ] No file of that context remains in `Services/Interfaces` or `Services/Implementation`. Interfaces are co-located with their implementations.
  - [ ] Context-owned DTOs move from `Models` into the context's Application contract, after S12c has made them pure mapping.
  - [ ] The context's ArchUnit rule is by namespace. Existing rules (e.g. "Tracker integration is a leaf input adapter", "Refinement depends down only") are preserved in the new namespaces.
  - [ ] Move commits separate from edit commits. ARCHITECTURE.md §4 row, anchors and diagram updated in the same change.
  - [ ] Behaviour-free, all tests green, mutation score held.
- **Notes from S02 (2026-11-09), for every S03\*** (the full lessons are in ADR-270, "Lessons from the Flow metrics pilot"; the gate is go-with-changes, decided 2026-11-09):
  - Use the settled names: `Modules/<Context>` with the ADR-270 glossary name in PascalCase (`WorkItems`, `TrackerIntegration`, `OrganisationSetup`, `Forecasting`, `Promises`, `Refinement`, `Reports`, `Access`, `Licensing`); sub-folders `Application/Policies`, `Adapters/Background`, `Adapters/Persistence`; tests under `Lighthouse.Backend.Tests/Modules/<Context>/`.
  - Start with a rules-first feature: search the rule files for the context's namespace and folder strings, widen them, and prove it with a made-up type under `Modules`.
  - Measure inbound and outbound edges from the IL before writing baselines. S02's design counts were low twice.
  - One oracle file per slice; ADR, `ARCHITECTURE.md` and catalogue edits in the finalize checklist, not in an nwdes slice.
  - Declare EXAMINE commands up front (reuse `Scripts/examine`), and add an answer comparison for the context's own endpoints.
  - Mutation bar for a move: no survivor or no-coverage mutant added in the moved code, same filter, old paths against new paths (confirmed by the maintainer on 2026-11-14; it replaces "no file lower than its baseline", which fails when better-covered code moves out of a file).
  - Each move edits `Program.cs`, which forces the full CI backend suite on the push.
  - Reuse the module rules: the shared class exists since S03c (2026-11-15). `ModuleRules` in `Lighthouse.Backend.Tests/Architecture/` holds the Domain, Adapters and Application inbound rules, the Application outbound edges, the layout rule and the Domain rule, with the module's namespaces as parameters; a `ModuleWording` makes a failing rule name its module. `ForecastingModuleBoundariesArchUnitTest` is the example of a second module using it. Copy no rule.
  - S03b (Work Items): shrinks the Flow metrics lists. `TeamDataService` and `WorkItemService` sit in R3 and R4; S03b's DESIGN decides the Work Items edge. *S03c done (2026-11-15):* the Flow metrics ↔ Forecasting cycle is gone; Forecasting depends on Flow metrics, Flow metrics asks through three ports of its own, R4 is 5 and R5 is empty. *S03b done (2026-11-16):* the Team metrics update is a Flow metrics reaction to `TeamDataRefreshed`, so `TeamDataService` left R4 (5 → 4); `WorkItemService`'s two default-size-guess queries stay listed in R3, R4 and Work Items' own outbound list. `WorkItemsModuleBoundariesArchUnitTest` is the third module on `ModuleRules`.
  - Where a context the rules need has no namespace of its own yet (Organisation set-up, Promises), list its types by name: S03b's outbound list holds the settings and the clock beside `IFeatureOrdering`, and its inbound list holds `DeliveryRuleService`. Stricter than designed, never looser.
  - A type a connector calls stays outside the module (the leaf rule): S03b left the parent and dependency source selectors in `Services` for Tracker integration (S03a).
  - *S03a done (2026-11-17):* Tracker integration is packaged in `Modules/TrackerIntegration`; `TrackerIntegrationModuleBoundariesArchUnitTest` is the fourth module on `ModuleRules`. Notes for later Stories: **S05e** (connection ports): the three connection repositories wait for it, and `ConnectionHealthService` and `OAuthService` take them (4 listed edges, R-T8). **S03d** (Promises): two edges are listed, the port edge (`DeliverySourceResolver` and `DeliveryForecastPublishingService` read the connector factory, legal, leave the Application inbound list when Promises has a namespace) and the Jira connector's edge to Promises' forecast block renderer (the one entry of the leaf rule; goes in S03d's C2 slice). S03d also files the ADO item for where the write-back round lives. **S03i** (Organisation set-up): the connection save and the connection usage stay for it. **S09a**: the factories and the auth schema name connectors (5 listed edges) until the composition root builds them.
  - *S03d done (2026-11-17):* Promises is packaged in `Modules/Promises`; `PromisesModuleBoundariesArchUnitTest` is the fifth module on `ModuleRules`. Both Promises edges of S03a are settled: Promises' `Application` reaches Work Items' and Tracker integration's `Application` by namespace (their lists lost 3 entries), and the Jira connector merges the forecast block through Tracker integration's own port `IDescriptionBlockMerger`, so S03a's R-T7 is empty. Notes for later Stories: **S05d** (Portfolio ports): the two Delivery repositories and `RecordableDeliveries` stay with the platform and wait for it (19 listed platform edges in R-P6). **S03i** (Organisation set-up): Feature ordering and ranking (9 files) and `ManualRank` go to it; the Portfolio as a unit too. **#6657**: places the write-back round (8 files; candidate Forecasting `Application/WriteBack`). **Epic 6474 slice 12**: `PortfolioUpdater` is the one listed caller of the Promises Application (R-P4). **S09a**: no `AddPromises` yet.
  - *S03e done (2026-11-22):* Access is packaged in `Modules/Access` and Licensing in `Modules/Licensing`; `AccessModuleBoundariesArchUnitTest` and `LicensingModuleBoundariesArchUnitTest` are the sixth and seventh module rule sets on `ModuleRules`, and a new shared rule, `ModuleRules.HttpAdaptersAreReachedFromOutsideOnlyBy`, guards who may reach a module's new `Adapters/Http` folder. Notes for later Stories: **S05 (repositories by role, Epic 6507)**: the six Access and Licensing repositories stay with the platform, and three Access services use the database context directly (R-A6, 21 listed edges; no item filed). **Epic 6474 and #6657**: the 11 outside types that ask `ILicenseService` are listed in R-L3 (ratchet candidate 2). **S03g** (Refinement): `VoterIdentityResolver` stays and is one of Access's 5 listed callers. **S12**: the controllers and DTOs stay in `API`. **S09a**: the two seeders and `Program.cs` registrations stay; no `AddAccess` or `AddLicensing`. The old `RbacIdentityPattern` is retired.
  - S03f (Platform): `DatabaseMaintenanceGate` reaches the Flow metrics Application (R4 list).
  - *S03g done (2026-11-24):* Refinement is packaged in `Modules/Refinement` (`NeedBand` in `Domain`, everything else, the three port files whole, in `Application`); `RefinementModuleBoundariesArchUnitTest` is the eighth module rule set on `ModuleRules` (R-R1 to R-R6, 14 listed edges into Access, the platform and the repositories). Every rule names Refinement by `Modules.Refinement` alone, and the Refinement preservation law retired once the move was done. Notes for later Stories: **S05 (repositories by role, Epic 6507)**: the sizing-log repository pair stays with the platform, and `RefinementList`, `RefinementViewQuery` and `SizingLogCommands` reach it and `IRepository<T>` along listed edges. **S03h (Reports)**: Reports keeps its `Services` alternative in the Access, Licensing and Tracker integration lists; narrow it the same way. **Shared law:** `NamespaceMoveLaw`'s `RoleBreak.KeepsAPlatformAlternativeAsAnOldLocation` still carries a platform name; rename it with the next Story that uses the law (its users are in the approved platform oracle).
  - *S03h done (2026-11-25):* Reports is packaged in `Modules/Reports` (`ReportCapPolicy`, `ReportSeriesReading` and `ReportWindowPolicy` in `Domain`; 25 types in `Application`; 8 in `Application/Metrics`); `ReportsModuleBoundariesArchUnitTest` is the ninth module rule set on `ModuleRules` (R-RP1 to R-RP6: 3 listed EF Core edges, 12 listed edges into Flow metrics, Licensing, the repositories and the clock). Every rule names Reports by `Modules.Reports` alone; the joint Tracker integration pattern dropped Reports from its `Services` alternative but keeps Auth, Authorization and Licensing there (a host decision in AFK mode; revisit if the old places are confirmed empty for good). The IL reader now reads `catch` clauses, which made one EF Core edge visible. Notes for later Stories: **S05 (repositories by role, Epic 6507)**: `ReportRepository` stays with the platform repositories, and Reports reaches `IRepository<T>` along listed edges. **S04b / S12**: `Models/Reports` (7 types, among them `ReportOwnerGoneException`) stays in the kernel until they move it. **S09a**: no `AddReports` yet; the registrations stay in `Program.cs`.

#### S04a — Close the `Models ↛ Services` gap

`@infrastructure` · job_id: infrastructure-only · **Size S** · Depends on: none (G0) · Brief: `slices/slice-11-s04a-close-models-services-gap.md`

- infrastructure_rationale: the kernel must not depend on the core. Two types (`IEntity`, `WorkTrackingSystems`) keep a documented gap open, and closing it turns a prose caveat into an enforced rule.
- Elevator Pitch. **Before**: ARCHITECTURE.md §4 carries "`Models ↛ Services` is a known, documented gap". **After**: `dotnet test --filter FullyQualifiedName~ArchitectureTests` runs `Models ↛ Services` and it is green, and the caveat is deleted from §4. **Decision enabled**: the kernel can now be shrunk safely (S04b).
- AC:
  - [ ] `IEntity` (today `Services/Interfaces/IEntity.cs`) and `WorkTrackingSystems` (today `Services/Implementation/WorkTrackingConnectors/WorkTrackingSystems.cs`) relocated into the kernel, behaviour unchanged.
  - [ ] ArchUnit rule `Models ↛ Services` added in the same PR and green. Any further violation the rule finds is fixed or baselined by inline file list in that PR.
  - [ ] ARCHITECTURE.md §4 gap note removed.

#### S04b — Reduce `Models` to the shared kernel + kernel-size rule

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: **all S03* (hard)**, S04a (hard) · Brief: `slices/slice-12-s04b-reduce-models-to-kernel.md`

- infrastructure_rationale: once every context owns its DTOs, `Models` should hold only what is truly shared (IDs, value objects, domain-event base types) and a rule should keep it that way.
- Elevator Pitch. **Before**: `Models` holds 242 files, entities and module DTOs alike. **After**: `Models` holds only the kernel types the S01 ADR allows. An ArchUnit rule fails naming any context-specific type added there. **Decision enabled**: S09a can define contracts on top of a small kernel.
- AC:
  - [ ] Every type left in `Models` is on the ADR's allowed-content list. The rest has moved to its owning context.
  - [ ] Kernel rule (e.g. "no type in `Models` is referenced by only one context", or an allow-list) added in the same PR.
  - [ ] Behaviour-free, tests green.

#### S05a — Ratchet guard: `GetAllByPredicate` callers and controllers on repositories

`@infrastructure` · job_id: infrastructure-only · **Size S** · Depends on: none (G0) · Brief: `slices/slice-13-s05a-ratchet-getallbypredicate-and-controller-repos.md`

- infrastructure_rationale: stops the generic-repository leak from growing today, and makes every later port Story's progress visible as a shrinking list.
- Elevator Pitch. **Before**: a new `workItemRepository.GetAllByPredicate(...)` in a service passes review. **After**: `dotnet test --filter FullyQualifiedName~ArchitectureTests` fails with "`Services/Implementation/Foo.cs` calls `GetAllByPredicate` outside the persistence adapters and is not on the baseline". When a listed file stops calling it, the test fails until the file is removed from the list. **Decision enabled**: S05b–g can each delete lines from a visible list.
- AC:
  - [ ] Given the inline baseline of **14** files (verified 2026-10-22; the brief said 12), when a file outside the persistence adapters that is not on the list calls `GetAllByPredicate`, then the guard fails naming that file.
  - [ ] Given a listed file no longer calls it, then the guard fails until the file is removed from the list (the list only shrinks).
  - [ ] Sibling rule in the same guard: controllers may not depend on `IRepository<>` / `I*Repository`. It is baselined by inline list (≈ **20** controllers verified 2026-10-22; the brief said 5; the DESIGN re-counts, including multi-line constructors) and works the same both ways.
  - [ ] Baseline 14: TeamMetricsService (14 calls), PortfolioMetricsService (13), ConnectionSaveService (5), WorkItemService (4), FeaturesController (3), WorkTrackingSystemConnectionUsage (3), OverTimeFillTarget (2), DemoPercentilesBackfillHandler (2), RefreshLogService (2), TeamMetricsController, BlockedCountSeriesBuilder, DemoBlockedHistoryBackfillHandler, RefinementList, WriteBackTriggerService.

#### S05b — Verify in-memory filtering through `Func` predicates; fix if confirmed

`@infrastructure` · job_id: infrastructure-only · **Size S–M** · Depends on: S05a (soft) · Brief: `slices/slice-14-s05b-verify-func-predicate-filtering.md`

- infrastructure_rationale: `GetByPredicate` / `Exists` take `Func<T,bool>`, which likely loads every row and filters in memory. If confirmed, this is the one Story with a possibly observable effect (performance), so results must stay byte-identical.
- Elevator Pitch. **Before**: nobody knows whether `teamRepository.Exists(t => t.Name == name)` loads all Teams. **After**: a test against SQLite (not EF InMemory, which translates nothing) shows the generated SQL has a `WHERE`, or, if the suspicion was wrong, a recorded "verified: translated" note closes the question. **Decision enabled**: whether S05c–e must change signatures urgently or only for ISP reasons.
- AC:
  - [ ] Evidence recorded (generated SQL or row counts on a provider-backed test) for `GetByPredicate` and `Exists`.
  - [ ] If confirmed: the signatures take `Expression<Func<…>>`, or callers move to intention-revealing methods. Results are identical (same rows, same order), proven by existing tests plus a provider-backed one.
  - [ ] If refuted: the brief's claim is closed in ARCHITECTURE.md §8 or the Story's own record, with no code change.

#### S05c / S05d / S05e — Role-specific persistence ports for Team, Portfolio, WorkTrackingSystemConnection

`@infrastructure` · job_id: infrastructure-only · **Size M each** · Depends on: S05a (hard: the ratchet shrinks); S01 (soft, for naming) · Briefs: `slice-15-s05c-team-ports.md`, `slice-16-s05d-portfolio-ports.md`, `slice-17-s05e-connection-ports.md`

- infrastructure_rationale: `IRepository<Team>` (~37 injections) and `IRepository<Portfolio>` (~35) hand every consumer full CRUD plus `IQueryable`/`Expression`. Intention-revealing readers and stores state what each consumer actually needs and keep EF semantics in the adapter.
- Elevator Pitch. **Before**: `ConnectionSaveService` calls `teamRepository.GetAllByPredicate(team => team.WorkTrackingSystemConnectionId == connectionId)`. **After**: it calls `teamReader.ForConnection(connectionId)`. The S05a baseline loses that file, and `grep -c "IRepository<Team>"` drops to 0 in production code. **Decision enabled**: the next aggregate's ports, and finally S05g.
- AC (each):
  - [ ] Production code injects no `IRepository<Team>` (resp. `<Portfolio>`, `<WorkTrackingSystemConnection>`). It injects role-specific readers and stores (names per the S01 glossary).
  - [ ] No `IQueryable`, `Expression` or `Func` in those port signatures.
  - [ ] Affected files are removed from both S05a baselines in the same PR.
  - [ ] Behaviour-free, tests green, mutation score held.
- *Re-scoped 2026-11-29 (maintainer):* Epic 6474 slice 03 builds `IUnitReader`/`IUnitStore` for every unit, so **S05c and S05d wait for it**. Then they move the remaining `IRepository<Team>`/`<Portfolio>` consumers onto the Unit ports and remove the `ITeamUpdater`/`IPortfolioUpdater` facades that 6474 keeps. **Merged the same day (maintainer):** Team and Portfolio become units, so S05c #6371 does both halves and S05d #6372 is Removed. **S05e waits for 6474 feature D** (soft), because that feature changes connection mapping. See each brief's update block.
- *S05e done (2026-12-03):* the 15 consumers of `IRepository<WorkTrackingSystemConnection>` moved onto Tracker integration's `IConnectionReader` and `IConnectionStore` (its `Contracts`) in 3 slices; `NoOneReachesTheConnectionTableExceptThePortsArchUnitTest` keeps only `Program`, Tracker integration's persistence adapters and the repository class on the connection repository. R-T8 went from 4 edges to 2 (connection health's own verdict records), and the Tracker integration boundaries test leaves out an edge into the two ports, so its Application list lost 7 entries. Note for **S05g**: the connection repository and its `Program.cs` registration stay, behind the adapters. Record: `docs/evolution/story-6373-s05e-connection-ports/evolution.md`.

#### S05f — Move the two metrics services off `GetAllByPredicate`

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: S05a (hard); **may be absorbed by S02, and S02's DESIGN decides and records it** · Brief: `slices/slice-18-s05f-metrics-services-off-getallbypredicate.md`

- infrastructure_rationale: 27 of the 52 calls outside the persistence adapters are in `TeamMetricsService` / `PortfolioMetricsService`, including `.Any()` evaluated per Feature. EF InMemory in tests translates nothing, so a predicate SQLite or Postgres cannot translate still passes there.
- Elevator Pitch. **Before**: `PortfolioMetricsService` chains `.Where/.Any` on `featureRepository.GetAllByPredicate(...)` 13 times. **After**: it calls named read-port methods (e.g. `featuresOf(portfolio).closedBetween(from, to)`), and both files leave the S05a baseline. **Decision enabled**: S05g can protect `GetAllByPredicate`.
- AC:
  - [ ] Both metrics services leave the S05a baseline. The read ports are provider-translatable, proven on a provider-backed test.
  - [ ] Metrics API responses unchanged (existing tests plus response snapshots green).

#### S05g — End state: `GetAllByPredicate` protected; ADR-163 generalised

`@infrastructure` · job_id: infrastructure-only · **Size S** · Depends on: **S05a–S05f and the remaining baseline callers (hard)** · Brief: `slices/slice-19-s05g-getallbypredicate-protected.md`

- infrastructure_rationale: once the baseline list is empty, the compiler can enforce it, and the narrowed-port approach becomes the written rule.
- Elevator Pitch. **Before**: the S05a guard holds a short list. **After**: `GetAllByPredicate` is `protected` on `RepositoryBase`, the S05a guard's list is empty (or the guard is deleted as redundant), and ADR-163 reads Accepted with a generalising note (or a new ADR supersedes it). **Decision enabled**: new code can only use intention-revealing methods.
- AC:
  - [ ] Remaining callers (FeaturesController, TeamMetricsController, WorkItemService, OverTimeFillTarget, BlockedCountSeriesBuilder, RefreshLogService, WriteBackTriggerService, RefinementList, WorkTrackingSystemConnectionUsage, demo backfill handlers last) migrated, possibly as sub-slices.
  - [ ] `IRepository<T>.GetAllByPredicate` removed from the interface and `protected` on `RepositoryBase`. The build fails on any outside call.
  - [ ] ADR-163 → Accepted with a generalising note, or a new ADR.
- *Extended 2026-11-29 (maintainer):* S05g also ends the inheritance: role interfaces (`IFeatureRepository`, `IWorkItemRepository`, `IDeliveryRepository`, `IApiKeyRepository`, the snapshot ports …) stop extending `IRepository<T>`, and the generic interface is deleted or becomes internal to the persistence adapters. Then the Epic DoD line "no production code depends on generic `IRepository<T>`" holds.
- *S05g done (2026-12-05):* two nwdes features. A: every condition call moved to a named read on the owning repository; `GetAllByPredicate`, `GetByPredicate` and `Exists(Expression)` are `protected` on `RepositoryBase<T>` and the source scan retired. B: the fourteen role ports stop extending `IRepository<T>` and declare only what their consumers use; `IRepository<T>` is `internal` (repository classes, persistence adapters, `Program` and the module registrations), kept so by `NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest`; the updaters and the licence guard read through `IUnitReader`. ADR-290 and ADR-163 Accepted. The Epic 6507 DoD line holds. Record: `docs/evolution/story-6375-s05g-getallbypredicate-protected/evolution.md`.

#### S05h — Role-specific ports for the remaining small tables

`@infrastructure` · job_id: infrastructure-only · **Size M–L** · Depends on: S05a (hard, done); S05b (soft) · Brief: `slices/slice-53-s05h-small-table-ports.md` · Added 2026-11-29 (maintainer)

- infrastructure_rationale: about 20 caller files inject the generic `IRepository<X>` for 11 small tables (optional features, OAuth credentials, blackouts, settings, licence, user profiles, API-key permissions, refresh log, terminology, generic Feature uses). No other Story covered them, so the Epic DoD could not be met.
- Elevator Pitch. **Before**: `UsageDataMasterSwitch` injects `IRepository<OptionalFeature>` and calls `GetByPredicate(f => f.Key == …)`, which reads the whole table. **After**: it calls a named reader of one optional feature by key, the file leaves the new inline ratchet list, and `grep "IRepository<OptionalFeature>"` finds only the composition root and the adapter. **Decision enabled**: S05g can end the inheritance from `IRepository<T>`.
- AC:
  - [ ] No production caller outside the composition root and the persistence adapters injects `IRepository<X>` for the 11 tables.
  - [ ] No `IQueryable`, `Expression` or `Func` in the new port signatures. A ratchet list of the remaining files shrinks to empty.
  - [ ] Behaviour-free; new filtering reads proven on SQLite and Postgres; mutation score held.
  - [ ] The groups Epic 6474 touches (API keys and user profiles, refresh log, terminology) go last.

#### S06 — Connector capability interfaces

`@infrastructure` · job_id: infrastructure-only · **Size L** · Depends on: S01 (soft) · Brief: `slices/slice-20-s06-connector-capability-interfaces.md`

- infrastructure_rationale: `IWorkTrackingConnector` (15 members) forces connectors to throw `NotSupportedException` for capabilities they lack, which is an ISP/LSP smell papered over by `Supports*` flags. Capability belongs in the type system, and this is the ACL's port.
- Elevator Pitch. **Before**: the CSV connector throws `NotSupportedException` from 6 members, Linear from 6, ServiceNow from 8. Callers check `Supports*` flags. **After**: `grep -rn "throw new NotSupportedException" …/WorkTrackingConnectors` finds no throw from a member of an interface the connector implements. Callers test `connector is IIncrementalSource`. Jira Cloud vs Data Center (ADR-139) is documented as the remaining runtime capability. **Decision enabled**: new connectors implement only what they can do.
- AC:
  - [ ] Capability interfaces (e.g. `IWorkItemSource`, `IIncrementalSource`, `IWriteBackTarget`, `IConnectionValidator`, final names per S01). Callers check capability by type.
  - [ ] No connector throws `NotSupportedException` for a member of an interface it implements. Baseline **20** member throws (CSV 6, Linear 6, ServiceNow 8, verified 2026-10-22; the brief said CSV 5).
  - [ ] Jira Cloud vs Data Center runtime capability (ADR-139) mapped onto the interfaces and documented.
  - [ ] Backend naming drift fixed in the same Story: `GetFeaturesForProject(Portfolio project)` gets the S01 glossary name (internal-only, no wire change).

#### S07a — Split `WorkItemService` along use cases

`@infrastructure` · job_id: infrastructure-only · **Size L** · Depends on: S05a (soft) · Brief: `slices/slice-21-s07a-split-workitemservice.md`

- infrastructure_rationale: `WorkItemService` takes 20+ dependencies and carries an S107 suppression. Splitting it along use cases (refresh, transition sync, remaining work, Feature sync) makes each part testable alone.
- Elevator Pitch. **Before**: one `WorkItemService` with an S107 pragma. **After**: `grep -c "disable S107" WorkItems/` = 0, there are N named use-case classes each under the threshold, and the ArchUnit rule "`WorkItemService` is the sole writer of transitions" is restated for its successor. **Decision enabled**: S03b packages smaller pieces.
- AC:
  - [ ] Split by use case, not by parameter bundling. No `[FromServices]`, no parameter objects.
  - [ ] Its S107 suppression removed. The seam rules that name it are preserved for the successor type(s).
  - [ ] Behaviour-free, mutation score held.

#### S07b — `BaseMetricsService` inheritance → composition

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: S02 (soft) · Brief: `slices/slice-22-s07b-metrics-composition.md`

- infrastructure_rationale: Team and Portfolio metrics share behaviour through a base class, so a change to the base silently changes both. Composition makes the shared parts named collaborators.
- Elevator Pitch. **Before**: `TeamMetricsService : BaseMetricsService`. **After**: no `BaseMetricsService`. Team and Portfolio metrics compose shared calculators and queries, and `TeamMetricsService`'s S107 suppression is gone. **Decision enabled**: the frontend mirror (FE4 `BaseMetricsService` split) follows the same shape.
- AC:
  - [x] `BaseMetricsService` deleted, with shared behaviour in composed collaborators. The two services per level are gone as well (2026-12-27).
  - [x] Metrics responses unchanged. Mutation score held. The answers the maintainer called errors were changed on purpose in part A.

#### S07c — Evaluate `WorkTrackingSystemOptionsOwner` → `WorkTrackingOptions` value object

`@infrastructure` · job_id: infrastructure-only · **Size S** (evaluation) / M (if adopted) · Depends on: S08 catalogue (soft) · Brief: `slices/slice-23-s07c-worktracking-options-value-object.md`

- infrastructure_rationale: Team and Portfolio inherit tracker options from a base class. A value object might model that better. **"No" is a valid outcome.**
- Elevator Pitch. **Before**: `Team : WorkTrackingSystemOptionsOwner`. **After**: either an ADR records "keep the base class, because …", or `Team` and `Portfolio` hold a `WorkTrackingOptions` value object with an unchanged EF mapping. **Decision enabled**: S03d/S05c–d know the aggregate shape.
- AC:
  - [ ] A recorded decision with reasons, including the EF mapping and migration cost.
  - [ ] If adopted: no schema change unless expand-only and done via `CreateMigration`, and behaviour-free.

#### S07d — Remove the remaining S107 suppressions on services

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: S07a, S07b (soft: they remove two) · Brief: `slices/slice-24-s07d-remove-s107-on-services.md`

- infrastructure_rationale: an S107 suppression marks a class doing too much. Removing it by splitting, never by bundling parameters, is the SRP payoff.
- Elevator Pitch. **Before**: 9 non-API types carry `#pragma warning disable S107`. **After**: `grep -rn "disable S107" Lighthouse.Backend/Lighthouse.Backend --include=*.cs` lists only API types (handled by S12). **Decision enabled**: Sonar's S107 can be held at zero.
- AC:
  - [x] Verified list at start (2026-10-22): WorkItemService, TeamMetricsService, ForecastRunPlan, OAuthService, ConnectionHealthService, DemoDataService, WorkTrackingAuthStrategyFactory, BlockedCountSnapshotRecordingHandler, DemoBlockedHistoryBackfillHandler. (**StubOAuthProvider in the brief is wrong**: its pragma is S1075, not S107.)
  - [x] Each suppression removed by splitting. No `[FromServices]`, no parameter objects.

#### S08 — Aggregates and invariants

`@infrastructure` · job_id: infrastructure-only · **Size M (catalogue step)**, follow-ups sized at its DESIGN · Depends on: S01 (soft) · Brief: `slices/slice-25-s08-aggregates-and-invariants.md`

- infrastructure_rationale: `Team` has 1 method and `WorkItem` has 0. Invariants live in services, so any caller can skip them. Naming the aggregate roots and their consistency boundaries per context, then moving the invariants that belong to an aggregate onto it, makes invalid states unrepresentable. Pure calculators and policies stay as they are (brief non-goal).
- Elevator Pitch. **Before**: "a Team's throughput history must be ≥ 1 day" is checked somewhere in a service, maybe. **After**: a catalogue in the S01 ADR (or its own) lists, per context, the aggregate roots, what must hold within one transaction, and each service-enforced invariant with its target. The first follow-ups move invariants into `Team`/`Portfolio` constructors and mutators, and a unit test on the entity proves the invalid state cannot be built. **Decision enabled**: S10 derives table ownership from the aggregate boundaries, and per-aggregate follow-up Stories are created from the catalogue.
- AC:
  - [ ] Catalogue: for each context, the aggregate roots, consistency boundary, and service-enforced invariants (file, rule, proposed home: aggregate / value object / stays a policy).
  - [ ] Cross-aggregate references go **by ID**. The catalogue lists today's object references that cross an aggregate boundary.
  - [ ] Per-aggregate follow-ups are decided at S08's DESIGN (new Stories as needed, each releasable alone).
  - [ ] Pure calculators and policies explicitly left alone.

#### S09a — Context contracts + contracts-only cross-context rule

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: **all S03* (hard)**, S04b (soft) · Brief: `slices/slice-26-s09a-context-contracts.md`

- infrastructure_rationale: once contexts are folders, each one exposes a `Contracts` namespace (facade, DTOs, events) and everything else is off-limits to other contexts, enforced by ArchUnit. Cross-context reactions prefer domain events.
- Elevator Pitch. **Before**: Refinement may call any public type in Forecasting. **After**: `dotnet test --filter FullyQualifiedName~ArchitectureTests` fails naming the offender when `Modules/Refinement/...` references `Modules/Forecasting/Domain/...` instead of `Modules/Forecasting/Contracts`. **Decision enabled**: S09b can weigh assemblies on a codebase with clean seams.
- AC:
  - [ ] Each context has a `Contracts` namespace. A cross-context ArchUnit rule allows only `Contracts` (with a ratchet baseline if needed, by inline file list).
  - [ ] Direct cross-context service calls that are reactions are listed. Those moved to domain events are done via the existing dispatcher (transport only, ADR-027 D7).
  - [ ] Payoff noted: CI test selection by module path (extending today's path-based connector selection) becomes possible. It is sound only as far as the rules are enforced. CI speed work itself is Story #6302.
- **Notes from S02 (2026-11-09):**
  - Registration extensions (`AddFlowMetrics` and the like) land here, not in S03*: S02 kept every registration line in `Program.cs` in place. The handler-order pin (`DomainEventHandlerOrderPinTest`) is the safety net: the dispatcher runs handlers in registration order, and the Flow metrics handlers interleave with the Forecasting trigger of the Team refresh.
  - The inline edge lists of each module (R3, R4, R5 for Flow metrics) are the starting list of direct cross-context calls this Story sorts into contracts and domain events.
  - Module tests now sit under `Lighthouse.Backend.Tests/Modules/<Context>/`, which a per-module CI test selection can key on.

#### S09b — Decision: one assembly per context?

`@infrastructure` · job_id: infrastructure-only · **Size S–M (an ADR; may conclude "no")** · Depends on: **S09a (hard), all S03* (hard), no cycles between contexts (hard)** · Brief: `slices/slice-27-s09b-assembly-per-context-decision.md`

- infrastructure_rationale: re-checks ADR-027 D5 once the codebase is ready. Deliberately deferred.
- Elevator Pitch. **Before**: D5 says one assembly because of the single-binary publish. **After**: an ADR records "assembly per context: yes / no / partial", weighing compiler-enforced `internal`, sound CI test selection, Stryker scoped per context, and module test assemblies against one `DbContext` referencing everything, the migration-DLL `HintPath` setup, and Sonar coverage gaps from skipped assemblies. **Decision enabled**: whether a physical split Story exists at all.
- AC:
  - [x] ADR with every weigh-point from the brief, including the #6302 note (measured CI slowness comes from test bodies, so a split helps only by skipping unaffected tests).
  - [x] If "yes": a follow-up Story outline that keeps the single binary and topologies unchanged. Not applicable: the answer is no.
  - *S09b decided (2026-11-26):* no, not now (ADR-289). The design's cycle rule and build measurements were not run; the decision rests on text measurements (ADR-289, Context).

#### S10 — Data ownership per context (logical only)

`@infrastructure` · job_id: infrastructure-only · **Size L, spike first** · Depends on: **all S03* (hard)**; **S08 (hard: table ownership follows aggregate ownership)** · Brief: `slices/slice-28-s10-data-ownership.md`

- infrastructure_rationale: one `DbContext` with 33 `DbSet`s and no recorded owner means any context can write any table. Ownership follows the aggregate boundaries from S08: the context that owns an aggregate owns its tables and is their only writer. **Logical ownership only, in three parts**: (a) document which context owns each `DbSet`/table; (b) enforce that only the owner writes it; (c) in code, cross-context references go by ID and never navigate into another context's entities. **Database foreign keys and cascading deletes stay** (D-6264-13). No database, schema, table prefix or file per module (decided 2026-10-14).
- Elevator Pitch. **Before**: `WorkItems` rows are written from several contexts, and code navigates from one context's entity into another's. **After**: an ownership table (`DbSet` → owning context → aggregate) is in ARCHITECTURE.md §8. An ArchUnit or repository-level rule fails naming any non-owner writer, and another fails naming code that navigates across a context boundary instead of holding an ID. The database's FKs and cascades are untouched. **Decision enabled**: contexts can evolve their models independently in code, while the single store keeps its free integrity checks.
- AC:
  - [ ] Spike first: entity configuration per context, with the two migration assemblies (`Lighthouse.Migrations.Sqlite` / `.Postgres`) and `HintPath` build order, before any move.
  - [ ] Ownership documented for all `DbSet`s and derived from S08's aggregates. Owner-only writes enforced.
  - [ ] In code, cross-context references go by ID. No navigation property is followed into another context's entities, enforced by a rule naming the offender.
  - [ ] Database FKs and cascading deletes unchanged (e.g. a Report still goes when its Team or Portfolio goes). No schema change is needed. Any EF mapping change that becomes unavoidable is expand-only via `CreateMigration`.
  - [ ] Single store, Standalone with zero external dependencies, unchanged.

#### S13 — Aggregate boundaries in persistence

`@infrastructure` · job_id: infrastructure-only · **Size L** · Depends on: **S08 (hard: decides the aggregates)**; S03c (soft); related to but separate from S10 (before or alongside) · Brief: `slices/slice-39-s13-aggregate-boundaries-in-persistence.md`

- infrastructure_rationale: S08 names the aggregate boundaries, and S13 makes persistence follow them. Verified 2026-10-22: forecasts already have their own tables (`ForecastBase` holds `WhenForecast` and `StartForecast` rows, and `IndividualSimulationResult` holds one row per outcome bucket). But they are modelled as child collections of the Feature aggregate: `Feature.Forecasts` / `Feature.StartForecasts` are cascade FKs configured in `Data/LighthouseAppContext.cs` (≈ l.241–281), and Feature carries forecast logic (`GetLikelhoodForDate`, `AggregatedWhenForecast`). So every Feature load drags in its whole forecast history: `FeatureRepository.cs:59–66` includes Portfolios, FeatureWork→Team, Forecasts→SimulationResults, StartForecasts→SimulationResults and DependsOnReferences, and `PortfolioRepository` and `DeliveryRepository` include Forecasts too. **This is the one Story in the Epic with a measurable performance payoff** (alongside a possible S05b effect).
- Elevator Pitch. **Before**: loading one Portfolio's Features loads every forecast row and simulation bucket behind them. **After**: Forecast is its own aggregate in the Forecasting context, referencing `FeatureId`. Feature no longer navigates to it, readers go through a forecast read port, and the S13 measurement shows rows loaded and query time for a Feature and a Portfolio load, before vs after, on the dev database restored from a production-like backup (`Restore-DbBackup.ps1`). **Decision enabled**: which further candidates (FeatureWork/Team, the Portfolio and Delivery includes, S08 findings) are worth the same treatment, judged by measured payoff.
- AC:
  - [ ] Catalogue of every aggregate whose load pulls in data owned by another bounded context: Forecasts on Feature (pilot), FeatureWork/Team, the Portfolio and Delivery includes, plus whatever S08's catalogue finds. Each with a before measurement.
  - [ ] Pilot: Forecast is an aggregate in the Forecasting context referencing `FeatureId`. `Feature` has no navigation to forecasts and no forecast logic. Readers use a forecast read port.
  - [ ] The table already exists, so the pilot is mostly a code change. Any schema change is expand-only via `CreateMigration`. **Database FKs and cascades stay** (D-6264-13): deleting a Feature still deletes its forecasts.
  - [ ] Forecast results, behaviour, API and DTO shapes unchanged (response snapshots, E2E).
  - [ ] Rows loaded and query time measured before and after for each candidate done, against the restored dev database. The KPI target is set at DESIGN.

#### S11 — `PublishDir` outside the project folder

`@infrastructure` · job_id: infrastructure-only · **Size S** · Depends on: none (G0) · Brief: `slices/slice-29-s11-publishdir-outside-project.md`

- infrastructure_rationale: publish output nests recursively inside the project (`Lighthouse.Backend/Lighthouse.Backend/publish/linux-x64/publish/...`, ~151 MB locally) and pollutes globbing, search and builds.
- Elevator Pitch. **Before**: `dotnet publish` writes inside the project folder. **After**: the publish output lands outside the project, and a second publish does not nest. **Decision enabled**: none needed. Housekeeping.
- AC:
  - [ ] `PublishDir` outside the project. CI, release workflows and Docker builds that read the old path updated in the same PR.
  - [ ] Published binary unchanged (size within noise, same files).

#### S12a — Metrics controllers → read-side query ports per capability

`@infrastructure` · job_id: infrastructure-only · **Size L** · Depends on: S07b (soft); S02 (soft) · Brief: `slices/slice-30-s12a-metrics-controllers-query-ports.md`

- infrastructure_rationale: `TeamMetricsController` (661 lines) and `PortfolioMetricsController` (675) hold view selection (`Get*ForView`), blackout-day annotation (`GetBlackoutDayIndicesArray`, `AnnotateBlackoutDays`) and `ReconcileReconstructedCountWithSnapshot`. That logic can only be tested through HTTP today.
- Elevator Pitch. **Before**: each behaviour case boots a `WebApplicationFactory` host (~1 s each). **After**: the logic lives in query ports per capability (following `IPercentilesOverTimeSeriesQuery` / `IProcessBehaviorSeriesQuery` / `IRefinementViewQuery`), and each behaviour is a plain unit test. Each endpoint keeps one HTTP test. Portfolio uses the shared ports, and its private copies are deleted. **Decision enabled**: S12b follows the same pattern.
- AC:
  - [ ] Team first, then Portfolio onto the same ports, with Portfolio's private copies deleted.
  - [ ] Recorded rule for what lives in query ports vs `I*MetricsService`, so there are never two read layers. ARCHITECTURE.md §6 describes the convention.
  - [ ] Both controllers' S107 suppressions removed.
  - [ ] Routes, DTO shapes and serialized responses unchanged. One HTTP test per endpoint kept, and per-behaviour cases moved to unit tests.

#### S12b — Other wide controllers: split by capability or move logic to a query port

`@infrastructure` · job_id: infrastructure-only · **Size M–L** (per-controller sub-slices at DESIGN) · Depends on: S12a (soft: pattern) · Brief: `slices/slice-31-s12b-split-wide-controllers.md`

- infrastructure_rationale: DeliveriesController, FeaturesController, PortfolioController and PortfoliosController suppress S107, so non-HTTP behaviour is reachable only through HTTP.
- Elevator Pitch. **Before**: 4 controllers carry S107 pragmas. **After**: sibling controllers per capability (same route prefix, same `RbacGuard`), or logic moved into query ports. `grep "disable S107" API/*Controller.cs` = 0. **Decision enabled**: S05a's controller-on-repository baseline shrinks too.
- AC:
  - [ ] No `[FromServices]` action injection, no parameter-object bundling.
  - [ ] Same routes, same `RbacGuard` on every action (RBAC ArchUnit rules preserved), same responses.

#### S12c — DTOs become pure mapping

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: none hard. **Must precede any S03* that moves that context's DTOs** · Brief: `slices/slice-32-s12c-dtos-pure-mapping.md`

- infrastructure_rationale: `FeatureDto` and `WorkItemDto` compute derived values (age, blackout-adjusted figures, blocked state) and suppress S107. Moving the derivation to the read side makes DTOs safe to relocate into context contracts.
- Elevator Pitch. **Before**: `new WorkItemDto(workItem, calendar, …)` computes age inside the DTO. **After**: a small read model or factory computes the values and the DTO only maps. Both S107 pragmas are gone. **Decision enabled**: S03* may move these DTOs.
- AC:
  - [ ] Derived values computed on the application or read side and passed in as plain values. DTOs hold data only.
  - [ ] Serialized JSON byte-identical (response snapshots), and the derivation is unit-tested without HTTP.

### Frontend track (`Lighthouse.Frontend/src`)

#### FE1 — Import-boundary enforcement + ratcheting allow-list

`@infrastructure` · job_id: infrastructure-only · **Size S–M** · Depends on: none (G0; should go first on the frontend) · Brief: `slices/slice-33-fe1-import-boundary-enforcement.md`

- infrastructure_rationale: no layer-boundary rule exists (Biome is configured in `biome.json` but has no import-graph rule; no ESLint, verified 2026-10-22), so layer leaks compile silently. The baseline makes them visible and stops new ones.
- Elevator Pitch. **Before**: `components/Common/ModifyTeamSettings` importing `pages/Teams/Edit/ForecastSettingsComponent` compiles fine. **After** (as settled at Story 6389 DESIGN): the Vitest enforcement test `src/layerBoundaries.enforcement.test.ts`, run by `pnpm test`, fails with "components → pages: ModifyTeamSettings.tsx imports pages/Teams/…", unless the file is on the allow-list. Removing a leak forces the list to shrink. **Decision enabled**: FE2 can move features into folders inside an enforced boundary.
- AC:
  - [ ] Tool chosen at DESIGN: Biome `noRestrictedImports` in the existing `biome.json`, dependency-cruiser, or Fallow (a short read-only trial first; see the Story brief). It runs in `pnpm build` or `pnpm test` so CI enforces it. *Settled at Story 6389 DESIGN: Fallow, checked by an enforcement test in the Vitest suite (`pnpm test`), not Biome or dependency-cruiser in `prebuild` (ADR-269). The Story's pick-up restates these AC in Given/When/Then.*
  - [ ] Allow-list baseline of **16** violations (survey 2026-10-22, re-counted by the tool at DESIGN): components→pages 7, hooks→pages/components 5, services→hooks 2, models→pages 1, utils→services 1. *Re-counted 2026-10-29: 21 file pairs in 16 files (components→pages 12 in 8, hooks 5 in 4, services→hooks 2, models→pages 1, utils→services 1); the list holds file pairs (`from → to`). See the Story 6389 workspace.*
  - [ ] A new violation fails naming file and import. A fixed one fails until removed from the list.
  - [ ] Zero Biome errors and warnings stays true. The build is not slower beyond noise. *Made testable in the Story 6389 pick-up, acceptance criterion 4.*

#### FE2 — Package by module (pilot: Delivery, then one Story per module)

`@infrastructure` · job_id: infrastructure-only · **Size L** (pilot); further modules split at FE2's DESIGN · Depends on: **S01 (hard: layout covers frontend), FE1 (hard)**; FE4 (soft) · Brief: `slices/slice-34-fe2-package-by-module.md`

- infrastructure_rationale: the frontend is layer-first. `components/Common` holds 308 of 375 component files and `pages/Common` holds 166. Delivery (~40 files spread over `models/Delivery*`, `services/Api/DeliveryService.ts`, `pages/Portfolios/Detail/Components/DeliveryGrid` (31), `components/Common/DeliveryRuleBuilder`, `utils/deliveries`) is the pilot.
- Elevator Pitch. **Before**: Delivery lives in five top-level folders. **After**: `src/modules/delivery/` (name per S01) holds it, and the FE1 rule enforces that other modules import only its public entry. **Decision enabled**: the next module is packaged the same way.
- AC:
  - [ ] Delivery files moved per the S01 layout, with move commits separate from edits.
  - [ ] FE1 rule extended to "only the module's public entry is importable from outside", in the same PR.
  - [ ] Pixel- and behaviour-preserving: Vitest, Playwright and `@screenshot` tests green and unchanged.
  - [ ] DESIGN lists the per-module follow-up Stories.

#### FE3 — Shrink `src/models`

`@infrastructure` · job_id: infrastructure-only · **Size M–L** · Depends on: FE2 per module (soft), FE1 (hard) · Brief: `slices/slice-35-fe3-shrink-models.md`

- infrastructure_rationale: `src/models` (82 production files, verified; 317 importing files per survey) mixes zod wire schemas, view-logic classes, request/response types and UI row types, and even an `IDemoDataService`. It is the frontend's catch-all kernel.
- Elevator Pitch. **Before**: `models/Metrics/InfoWidgetData.ts` imports from `pages/`. **After**: module-owned API types live in their module. `src/models` holds only the small shared core (WorkItem, Feature, EntityReference, IFeatureOwner, confirmed at DESIGN), and an FE1 rule keeps it that way. **Decision enabled**: FE4's per-module ports have a home for their types.
- AC:
  - [ ] Shared-core list confirmed at DESIGN. Everything else moved to its owning module.
  - [ ] `IDemoDataService` out of `models`. Zod schemas stay at the trust boundary (§12, schema-first).
  - [ ] FE1 rule for `models` in the same PR. Behaviour-free.

#### FE4 — Per-module API ports

`@infrastructure` · job_id: infrastructure-only · **Size L** (split per module at DESIGN) · Depends on: FE1 (soft); mirrors S05 and S07b · Brief: `slices/slice-36-fe4-per-module-api-ports.md`

- infrastructure_rationale: `IApiServiceContext` has 33 members and 75 production consumers via `useContext` (verified 2026-10-22). The test double `MockApiServiceProvider.ts` (518 lines, 196 `vi.fn`) is imported by 133 test files. Narrow per-module ports state what each consumer needs, the same way S05 does on the backend.
- Elevator Pitch. **Before**: `useContext(ApiServiceContext)` gives a component all 33 services. **After**: `grep -rn "useContext(ApiServiceContext)" src --include=*.tsx --include=*.ts | grep -v test` count falls per module towards 0. `deserializeTeam/Portfolio/Features` have left `BaseApiService`. The generic `IMetricsService<T>` (~33 methods, `MetricsService.ts` 964 lines) and its `BaseMetricsService` inheritance are split. **Decision enabled**: FE2 modules own their ports.
- AC:
  - [ ] Per-module port hooks or contexts. Test doubles per port, so a test mocks only what it uses.
  - [ ] Metrics service split. Composition instead of inheritance, mirroring S07b.
  - [ ] The print route's `Pick`-based ports (§12) keep their runtime key tests.
  - [ ] Behaviour-free. No TanStack Query migration (out of scope).

#### FE5 — Split wide units

`@infrastructure` · job_id: infrastructure-only · **Size L** (split per unit at DESIGN) · Depends on: FE1 (soft), FE4 (soft) · Brief: `slices/slice-37-fe5-split-wide-units.md`

- infrastructure_rationale: very large files resist review and change. `BaseMetricsView.tsx` (2034 lines, 87 imports), `hooks/useMetricsData.ts` (970), `ModifyConnectionSettings.tsx` (1201), `DeliverySection` (993), `DeliveryCreateModal` (914). The RBAC member and group-mapping handlers are duplicated in `TeamDetail.tsx` (≈ l.144–211) and `PortfolioDetail.tsx` (≈ l.114–185).
- Elevator Pitch. **Before**: `BaseMetricsView.tsx` has 2034 lines. **After**: the count of production files over 1000 lines (`find src -name '*.ts*' ! -name '*.test.*' | xargs wc -l | awk '$1>1000'`) is 0, or each remaining file carries a recorded justification. The duplicated RBAC handlers are one shared hook that still goes through `useRbac` / `RbacService`. **Decision enabled**: FE2 moves smaller units.
- AC:
  - [ ] Each unit split by responsibility, pixel- and behaviour-preserving (`@screenshot` and Playwright unchanged).
  - [ ] Shared RBAC-handler hook. All RBAC gating still derives from `useRbac()`, and no component fetches `/api/latest/authorization/my-summary` directly.
  - [ ] DESIGN counts the >1000-line baseline exactly.

#### FE6 — "Project" → Portfolio naming in the frontend

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: **S01 glossary (hard: the source of truth for names)** · Brief: `slices/slice-38-fe6-project-to-portfolio-naming.md`

- infrastructure_rationale: about 21 production and 17 test files still call a Portfolio "Project" (`ModifyProjectSettings`, `ProjectMetricsService`/`IProjectMetricsService`, `projectSettings`, `getProjectSettings…`, `projectId` in `UpdateSubscriptionService`/`MetricsService`). The ubiquitous language in code drifts from the domain.
- Elevator Pitch. **Before**: `ModifyProjectSettings` edits a Portfolio. **After**: the code names match the S01 glossary, and `grep -rnwi "project" src --include=*.ts* | grep -v test` lists only the documented exceptions. **Decision enabled**: new code reads in one language.
- AC:
  - [ ] Renames follow the S01 glossary. User-visible copy unchanged (it comes from Terminology anyway).
  - [ ] **Out of FE6**: the wire field `Feature.projects`. It is an API contract read by Lighthouse-Clients CLI/MCP and needs a versioned-API decision, recorded as out of scope. Also not drift: Jira `projectKey`, `getStatesForProjects`, `/suggestions/*/projects` (tracker-native "project").
  - [ ] Backend counterpart (`GetFeaturesForProject`) is handled in S06 (connector port) or in the owning context's S03 Story, not here.

#### FE7 — Frontend tests run in milliseconds: fix the slow ones, keep them fast

`@infrastructure` · job_id: infrastructure-only · **Size L** (split per hotspot at DESIGN) · Depends on: FE1 (soft, done), FE5 (soft, either order) · Brief: `slices/slice-40-fe7-fast-frontend-tests.md` · Added 2026-10-31 (maintainer)

- infrastructure_rationale: on PR #1977 the frontend suite took 438 s, 71 % of it in the tests themselves. `ReportsPage.removal.test.tsx` took 48 s for 22 tests, and one of them now times out at random on a loaded runner. Many tests render a whole page in jsdom to check plain logic that would test in milliseconds as a function or hook.
- Elevator Pitch. **Before**: a page-level test of a pick limit takes seconds and flakes under load. **After**: `pnpm test` fails, naming the test, when a test exceeds the time budget, and the allow-list of slow tests only shrinks. **Decision enabled**: CI stops failing at random on frontend timeouts.
- AC:
  - [ ] DESIGN profiles the suite and records which cost dominates, before any fix.
  - [ ] Time-budget ratchet with a named allow-list (ADR-268 / ADR-269 style), failing on a newcomer and on a stale entry.
  - [ ] Coverage and the Stryker kill rate of the touched area do not drop; production behaviour and pixels unchanged. Tests themselves change by design (see the brief's note on "behaviour-free").
- Update 2026-10-31: FE7 moved into the test-infrastructure track (G0b). The baseline has moved on: the CI frontend build-and-test step went from about 11 to 16–21 min in October, and the test files grew from 403 to 577. The analysis also records the peak memory of `pnpm test`, which T3 uses to choose the local worker cap. FE7 absorbs #6302's two frontend follow-ups (the DataGrid and dialog render cost in jsdom, and the real 600 ms sleep in `ModifyTeamSettings.refinement.test.tsx`). FE7's ratchet and T4 share the frontend budget.

### Test-infrastructure track (added 2026-10-31, maintainer: next up)

From the 2026-10-31 analysis of slow and memory-hungry test runs (`/nw-buddy`). Evidence: CI step durations on main since June, test counts from git, and a read-only memory sample of a running backend suite. Story #6302 (Closed) did the first round; its owed follow-ups are folded in here and in FE7.

#### T1 — Backend test run keeps its memory flat: find and fix the test-host leak

`@infrastructure` · job_id: infrastructure-only · **Size M** · Depends on: none · ADO #6459 · Brief: `slices/slice-41-t1-backend-test-memory-flat.md`

- infrastructure_rationale: one standard-filter backend run grew its test host from 2.0 to 18.3 GB in 8 minutes without levelling off, with only 0–10 test databases open at a time. That is retention, not parallelism. The 31 GB machine fell to 1.8 GB available, so parallel sessions kill each other's runs.
- Elevator Pitch. **Before**: two sessions running the backend suite at once exhaust the machine. **After**: a full run levels off under about 3 GB, and a check fails when the leak returns. **Decision enabled**: test runs can run side by side again.
- AC:
  - [ ] Retaining roots named from heap snapshots before any fix (suspects: EF's internal service-provider cache fed by per-test interceptor instances, undisposed factories, static captures).
  - [ ] Peak memory before and after, same machine; a check fails when it regresses.

#### T2 — Backend tests build one host per fixture, and a guard keeps it that way

`@infrastructure` · job_id: infrastructure-only · **Size L** (split per harness group at DESIGN) · Depends on: T1 (soft) · ADO #6460 · Brief: `slices/slice-42-t2-backend-host-per-fixture.md`

- infrastructure_rationale: 95 test files boot a whole app host, recreate the database and run every seeder for each test. #6302 fixed three harnesses, and the pattern came back in 20 new files in October. The backend CI test step went from about 7 to 9–14 min.
- Elevator Pitch. **Before**: a new acceptance test with a host in `[SetUp]` passes review. **After**: `dotnet test --filter FullyQualifiedName~ArchitectureTests` fails, naming the file, unless it is on a shrinking allow-list. Per-test databases are copied from a seeded template. **Decision enabled**: test count can grow without CI time growing in step.
- AC:
  - [ ] Set-up share measured per harness first; set-up-bound harnesses move to `[OneTimeSetUp]`; template-database copy per test.
  - [ ] Allow-list guard, failing on a newcomer and on a stale entry. Includes #6302 leftovers `ClusterSubstrateProbeRegistrationTest` and the 60 s deadline in `ReconstructOverTimeHistoryAcceptanceTest`.

#### T3 — Test runs leave room for parallel sessions: local worker caps

`@infrastructure` · job_id: infrastructure-only · **Size S** · Depends on: none · ADO #6461 · Brief: `slices/slice-43-t3-test-runs-leave-room.md`

- infrastructure_rationale: Vitest (11 thread workers) and NUnit (one fixture worker per core) are uncapped, and every parallel session adds a full set. The compiler server stays resident at about 5.3 GB.
- Elevator Pitch. **Before**: each `pnpm test` / `dotnet test` takes every core. **After**: a local run uses a measured default (one variable, for example `LIGHTHOUSE_TEST_WORKERS`) and CI keeps each tool's own default. **Decision enabled**: immediate relief while T1 and T2 land.
- AC:
  - [ ] A local run uses the local default and CI is unchanged (each tool's own default), shown by the resolver's unit tests and `dotnet msbuild -getProperty:VSTestCLIRunSettings` output; IDE NUnit runners are an accepted exception.
  - [ ] Default chosen from measured wall time and peak memory at both settings; CI unchanged; documented.
  - Revised 2026-11-01 at DESIGN of #6461: AC1 re-scoped from "CI uses the full count, shown by the worker count in the logs" (Vitest prints no worker count, and an explicit full count would change CI). When `CI` is set and no explicit value is given, nothing is configured, so CI keeps each tool's default.

#### T4 — Test-time budgets fail the build instead of warning

`@infrastructure` · job_id: infrastructure-only · **Size S** (+ calibration runs) · Depends on: T2, FE7 (soft) · ADO #6462 · Brief: `slices/slice-44-t4-test-budgets-fail-the-build.md`

- infrastructure_rationale: #6302's budgets still run `--warn-only` on both stacks, so the frontend step doubling after #6302 closed went unflagged.
- Elevator Pitch. **Before**: a slow file only shows up as a trend weeks later. **After**: CI fails on the commit that adds it. **Decision enabled**: the gains from T2 and FE7 stay.
- AC:
  - [ ] Budgets re-derived on at least 5 main runs after the fixes; `--warn-only` removed on both stacks; a planted slow file fails.
- Hand-off from FE7 #6457 (2026-11-04): both frontend budgets already fail the build, so the frontend half of this Story is done and is to be removed from the brief at pick-up. What stays is the backend half, plus one recalibration of the frontend limits on the plain CI run after T7 #6513.

## Wave: DISCUSS / [REF] Out of scope

- **CI test speed notes from the brief** (template DB per scenario, one Postgres container per run, Vitest `isolate: false`, frontend change-based selection): **Story #6302**. The one exception kept: module-based CI test selection is noted as a payoff under S09a/S09b.
- **TanStack Query migration** of frontend data fetching (47+ `useEffect` fetchers vs 14 `useQuery`, 0 `useMutation`). It is a behaviour change (caching, refetch timing), so it is its own future Epic. Candidate item for that Epic: `useRbac` re-fetches my-summary per mount.
- **Frontend test layout**: already co-located and healthy.
- **Team/Portfolio metrics view duplication** in the frontend: already generic via `BaseMetricsView`. Splitting that file is FE5.
- **`Feature.projects` wire rename**: needs a versioned-API decision with Lighthouse-Clients. Not this Epic.
- **Removing or replacing cross-module foreign keys or joins in the database.** A single store makes FKs free integrity checks, and some contexts rely on cascading deletes: Reports, for example, go when their owner goes. Removing FKs only pays off with physically separate stores, which are a non-goal (no database, schema, table prefix or file per module; decided 2026-10-14). S10 enforces ID-only references in code, not in the schema.
- From the brief's non-goals: no microservices, no extra deployables, no broker, no physical database or schema separation, no big-bang restructure, no forcing calculation logic onto entities.

## Wave: DISCUSS / [REF] Cross-Cutting Impact Checklist

Defaults for every Story. Each Story re-confirms at pick-up (step 3 of How to pick up a Story).

### RBAC

**No change to authorization behaviour.** The RBAC/Identity context is moved in **S03e**. `IRbacAdministrationService` stays the single entry for all RBAC business logic (ARCHITECTURE.md, CLAUDE.md). `RbacGuard` is unchanged on every action, including controllers split in S12b, which keep the same guard. `useRbac()` stays the only source of UI gating, and FE5's shared RBAC-handler hook goes through it, with no direct `/api/latest/authorization/my-summary` fetch. The existing RBAC ArchUnit and enforcement rules are preserved and re-pointed to the new namespaces in the same PR as each move.

### Lighthouse-Clients (CLI + MCP)

**N/A for every Story, because no route, DTO shape or serialized response changes** (S12* and S03* DTO moves are byte-identical by AC). No client release, no `FEATURE_REQUIRES_SERVER_NEWER_THAN` bump. **Explicitly out**: renaming the wire field `Feature.projects`, which clients read. That needs its own versioned-API decision.

### Website (marketing surface)

**N/A, because nothing user-visible changes.** A behaviour-free internal refactor has no marketable surface and no screenshot drift.

### Usage-data event (for DEVOPS)

**Provisional: N/A, because no Story adds a user-facing feature** whose use could be counted. Each Story's DEVOPS wave confirms.

### UI sketches

**N/A.** No Story changes anything a user sees, and every frontend Story is behaviour- and pixel-preserving (`@screenshot` tests unchanged). If a Story's DESIGN finds a visible change, it must sketch it and ask the maintainer then.

### Terminology

All docs in this Epic use the seeded default terms (Feature, Work Item, Team, Portfolio, Delivery, Cycle Time, Throughput, WIP, Blocked, SLE). S01's glossary makes the code-name vs display-term relation explicit.

## Wave: DISCUSS / [REF] Outcome KPIs + guardrails

### Objective

Anyone opening the repo can see the nine bounded contexts, what each one owns and what it exposes. Boundaries are enforced by namespace and import rules, ports are shaped by role, and the shared kernel is small, on both stacks, with no change in behaviour.

### KPI table (baselines verified 2026-10-22 unless marked "survey")

| # | Measure | Baseline (brief → verified) | Target | Measured by | Story |
|---|---|---|---|---|---|
| 1 | Files under `Services/Interfaces` + `Services/Implementation` | loose: brief 41 + 56 → **42 + 58**; total **155 + 352 = 507** | **0** | `find Lighthouse.Backend/Lighthouse.Backend/Services/{Interfaces,Implementation} -name '*.cs' \| wc -l` (2026-11-17, after S03a: 115 + 217 = **332** on disk; the design projected 328; after S03d: 110 + 210 = **320**; after S03e: 100 + 188 = **288**) | S02, S03a–h |
| 2 | Contexts packaged under their own folder with namespace rules | **0 of 9** (Metrics is a type-set); **4 of 11** after S03a (2026-11-17: Flow metrics, Forecasting, Work Items, Tracker integration); **5 of 11** after S03d (2026-11-17, Promises); **7 of 11** after S03e (2026-11-22, Access and Licensing) | **9 of 9** (or 8 + Platform as composition root, per S01) | ArchUnit rule count per context, folder tree | S02, S03* |
| 3 | `Models` file count | brief ~218 → **242** (2026-10-22) → **246** (2026-10-27); S04a will add 6 kernel files, S04b reduces; **263** after S03a (2026-11-17, four OAuth value types moved out); **262** after S03d (2026-11-17, the forecast block moved out); **258** after S03e (2026-11-22, four Access value types moved out); **253 → 236** with Story 6368 (2026-11-28; measured with `git ls-files "Lighthouse.Backend/Lighthouse.Backend/Models/*.cs" | wc -l` on the commit before the Story's first move and on HEAD after it; S04b is not done: 328 owned rows remain in the kernel catalogue) | only S01's kernel allow-list | `find …/Models -name '*.cs' \| wc -l` + kernel rule | S04b |
| 4 | Files calling `GetAllByPredicate` outside persistence adapters | brief 12 → **14** (52 calls; 2026-10-22 counted a comment) → **15** at landing (Epic 6350 added `ReportOwnerLookup`) | **0**, then `protected` | S05a guard list length | S05a–g |
| 5 | `API` types depending on `IRepository<>` / `I*Repository` | brief 5 → ≈20 → **23** (20 controllers + 3 API helpers, verified 2026-10-27) | **0** | S05a sibling-rule list length | S05c–e, S12* |
| 6 | Production `S107` suppressions | brief 18 → **17** (8 API + 9 others; StubOAuthProvider is S1075) | **0** | `grep -rln "disable S107" --include=*.cs Lighthouse.Backend/Lighthouse.Backend` | S07*, S12* |
| 7 | Connector `NotSupportedException` from members of implemented interfaces | brief 5 (CSV) → **20** (CSV 6, Linear 6, ServiceNow 8) → **0** in the CSV, Linear and ServiceNow folders (2026-11-16, Story 6376; 2 genuine runtime cases stay in Jira and Azure DevOps, listed by `ConnectorsDeclareNoUnsupportedMembersArchUnitTest`) | **0** | `grep -rn "throw new NotSupportedException" …/WorkTrackingConnectors/{Csv,Linear,ServiceNow}` | S06 |
| 8 | Frontend import-boundary violations | **16** (survey) → **21 file pairs in 16 files**, guarded by FE1 since 2026-10-29 (Fallow, 2026-10-29; FE1 lists importing-file → imported-file pairs, not files or import statements) | **0** | FE1 allow-list length | FE1, FE2, FE3 |
| 9 | `useContext(ApiServiceContext)` production consumers | **75** files | **0** (per-module ports) | `grep -rln "useContext(ApiServiceContext)" src \| grep -v test \| wc -l` | FE4 |
| 10 | Production files where "Project" means Portfolio | **≈21** (survey) | **0** (documented exceptions excluded) | grep per FE6 AC | FE6 |
| 11 | Frontend production files > 1000 lines | ≥ 2 known (2034, 1201), exact count at FE5 DESIGN | **0** or each justified | `wc -l` sweep | FE5 |
| 13 | Rows loaded and query time for a Feature load and a Portfolio load (restored production-like dev DB) | measured at S13's DESIGN (today every Feature load includes Forecasts→SimulationResults and StartForecasts→SimulationResults) | set at S13's DESIGN (pilot: no forecast rows loaded by a Feature load) | before/after measurement on `Restore-DbBackup.ps1` data (EF query logging + timing) | S13 |
| 14 | Frontend test time | suite **438 s** on CI, 71 % in tests; slowest file 48 s for 22 tests (PR #1977, survey); exact per-test baseline at FE7 DESIGN | no test over the budget set at FE7 DESIGN, apart from a shrinking named allow-list | Vitest JSON reporter durations | FE7 |
| 15 | Peak memory of one backend test run (standard filter) | **18.3 GB** and still rising when the run ended (2026-10-31, sampled read-only) | under **3 GB**, levelling off | test-host working set sampled every 15 s, or T1's check | T1 |
| 16 | CI test step minutes on main (median of ≥ 5 runs) | frontend build+test **16–21** (late Oct, from ~11 early Oct); backend test **9–14** (from ~7 mid-Sep) | set at T2 / FE7 DESIGN; T4 keeps it there | GitHub Actions step timings | T2, T4, FE7 |
| 12 | Mutation score on touched code | per area at pick-up | **not lower**; ≥ 80% on new code | Stryker.NET / Stryker | all |

### Guardrails (must NOT degrade)

- All tests green (backend NUnit filter per CLAUDE.md, Vitest, Playwright E2E twice in CI).
- Mutation score per touched area.
- API responses unchanged (response snapshots and E2E unchanged). Pixels unchanged (`@screenshot`).
- Single binary and the deployment topologies (Standalone, Docker, Helm/cluster) unchanged. ADR-027 D4.
- CI wall time not worse beyond noise.
- Published binary size within noise.
- Zero new SonarCloud issues, `TreatWarningsAsErrors` clean, Biome zero warnings.

## Wave: DISCUSS / [REF] Definition of Done (Epic)

From the brief, extended for the frontend:

- Every context has its own namespace and folder. No code is left in `Services/Interfaces` or `Services/Implementation`.
- ArchUnit enforces context boundaries by namespace, including the contracts-only rule between contexts.
- `Models` contains only shared-kernel types, and `Models ↛ Services` is green.
- No production code depends on generic `IRepository<T>`. Nothing outside the persistence adapters calls `GetAllByPredicate`, and no controller depends on a repository.
- No S107 suppression remains in production code (controllers, DTOs, services).
- No connector throws `NotSupportedException` for a member of an interface it implements.
- Aggregate roots and their invariants are catalogued per context. Persistence follows the aggregate boundaries: no aggregate load pulls in another context's data (S13), with the payoff measured. Table ownership per context is documented, derived from them, and enforced.
- The bounded-context and layout ADR, context map and glossary exist, and ARCHITECTURE.md and the ADRs reflect the new structure.
- **Frontend**: import boundaries enforced with an empty allow-list. Modules packaged per the ADR. `src/models` is the small shared core. No `useContext(ApiServiceContext)` outside the provider. No "Project" meaning Portfolio in code (outside documented exceptions). No unjustified file > 1000 lines.
- Behaviour, topologies and single-binary distribution are unchanged. All tests green, mutation scores hold.
- The S09b ADR is recorded (whatever its answer).

## Wave: DISCUSS / [REF] DoR Validation

Validated at **catalogue level** (D-6264-3). Every Story's DoR is **re-checked when it is picked up**, against the code as it is then, because baselines drift over months.

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement, domain language | PASS | Every Story has an `infrastructure_rationale` naming the concrete smell (file, count, rule). |
| 2 Persona with specifics | PASS | `lighthouse-maintainer` (existing persona) plus the CI build. All Stories `@infrastructure`. |
| 3 ≥ 3 domain examples, real data | PASS (catalogue) | Real file and type names and verified counts in AC and briefs (e.g. the 14 `GetAllByPredicate` files, the 20 connector throws, the 16 frontend violations). The per-Story DESIGN adds slice-level examples. |
| 4 UAT Given/When/Then (3–7) | PASS (catalogue) | 2–6 testable AC per Story, CI-observable. Ratchet Stories phrased Given/When/Then (FE1's are restated in the Story 6389 pick-up; other ratchet Stories are checked at their own pick-up). Full G/W/T scenarios are written at each Story's DISTILL. |
| 5 AC derived from UAT | PASS | AC map 1:1 to the Elevator Pitch "After". |
| 6 Right-sized | PASS **by waiver** | Stories sized S/M/L, and carpaccio into ≤ 1-day slices happens at each Story's DESIGN (D-6264-4). L Stories flagged. FE1: cut into two half-day slices at its DESIGN; its test count waived by the maintainer at pick-up (2026-10-29). |
| 7 Technical notes + cross-cutting | PASS | Cross-Cutting Impact Checklist (RBAC, Clients, Website, usage data, sketches, Terminology) answered explicitly. Constraints in Wave Decisions. |
| 8 Dependencies tracked | PASS | Hard and soft dependencies per Story plus the ASCII graph. |
| 9 Outcome KPIs, measurable | PASS | KPI table with baselines, targets and commands. |

**DoR status: PASSED at catalogue level. Per-Story re-check at pick-up is mandatory.**

Elevator-Pitch gate: all 39 Stories carry Before / After / Decision-enabled. "After" is concrete CI or developer output (`dotnet test --filter …ArchitectureTests` naming a file, `grep` counts, folder tree, `pnpm build` failure). **Slice-composition gate: knowingly waived** (D-6264-5): every Story is `@infrastructure` by design.

## Wave: DISCUSS / [REF] Wave Decisions

### Key Decisions

- **D-6264-1**: DISCOVER and DIVERGE explicitly skipped by the maintainer. Direction comes from ADR-027 and the Epic brief.
- **D-6264-2**: **infrastructure-only framing.** Every Story `job_id: infrastructure-only` + `infrastructure_rationale`. No `jobs.yaml` entry.
- **D-6264-3**: **Story catalogue, not a slice plan.** DESIGN and later waves run per Story, picked up one at a time over months and interleaved with other work. Each Story is independently releasable. One brief per Story.
- **D-6264-4**: **Carpaccio deferred** to each Story's own DESIGN and roadmap. DoR item 6 is satisfied by S/M/L sizing plus that deferral.
- **D-6264-5**: **Slice-composition gate knowingly waived** for this Epic by maintainer decision. A behaviour-free refactor has no user-visible slice by definition. That is the point, not a gap.
- **D-6264-6**: **Nine modules, not eight.** Reports (ARCHITECTURE.md §4 row 9) postdates the brief. S01 confirms the map.
- **D-6264-7**: CI test-speed notes out → Story #6302. Module-based CI test selection kept as a noted payoff of S09a/S09b.
- **D-6264-8**: Frontend track **in** (FE1–FE6), mirroring the backend. TanStack Query migration **out** (behaviour change, own Epic).
- **D-6264-9**: **DDD made explicit** (maintainer amendment). S01 becomes "Bounded contexts, context map and layout" (context map with relationship types, WorkTracking-Integration as the ACL, glossary per context; DESIGN owner nw-ddd-architect). S08 becomes "Aggregates and invariants". S10 derives table ownership from S08's aggregates. FE6 takes its names from S01's glossary. A [REF] DDD vocabulary section was added.
- **D-6264-10**: Backend `GetFeaturesForProject` rename goes into **S06** (it is a connector-port member reshaped there), not FE6.
- **D-6264-11**: **S05f stays a catalogue entry**, but S02's DESIGN may absorb it and must record whether it did.
- **D-6264-12**: Brief numbers corrected against code (2026-10-22): see KPI table (loose files 42/58, `Models` 242, `GetAllByPredicate` 14 files, controllers on repositories ≈ 20, S107 17, connector throws 20). Ratchet baselines use the verified lists.
- **D-6264-13**: **Database per module rejected; data ownership is logical only** (maintainer amendment 2). The reasons:
  - Cross-module transactions: sync writes Work Items and snapshots together.
  - The single-file Standalone store.
  - Backup and restore of one store.
  - No independent scaling need inside a single binary.

  S10 therefore (a) documents ownership per `DbSet`/table, (b) enforces owner-only writes, and (c) keeps cross-module references by ID in code, with no navigation into another module's entities. **Database FKs and cascading deletes stay.** Table ownership follows aggregate ownership (S08).

- **D-6264-14**: **New Story S13, "Aggregate boundaries in persistence"** (maintainer amendment 3). It depends on S08, is related to S10 but separate from it, and sits before or alongside S10. Pilot: Forecast becomes its own aggregate in the Forecasting context, referencing `FeatureId`, and Feature stops navigating to it. Each candidate is measured before and after on the restored production-like dev database. KPI 13 added; baseline and target are set at S13's DESIGN. FKs and cascades stay, and any schema change is expand-only.
- **D-6264-15**: **Event Storming drives the DDD Stories, run together with the maintainer.** S01's DESIGN opens with a Big Picture session: a draft board is seeded from the code (domain events, state transitions, commands, policies, read models, external systems), walked section by section in chat, and published as a visual board. The context map and glossary come out of that session rather than being assumed from the nine modules. S08's DESIGN opens with a design-level session per context, building on that board, to find the aggregate boundaries that S13 then applies to persistence.

- **D-6264-16**: **Eleven contexts, from the S01 Event Storming (maintainer, 2026-11-01).** ADR-270 supersedes the nine modules as the target: Organisation set-up (with the units), Tracker integration (ACL), Work Items, Flow metrics, Forecasting, Promises, Signals (target only), Refinement, Reports, Access, Licensing; Platform is composition-root infrastructure, not a context. Portfolio/Delivery splits into Organisation set-up and Promises. The packaging Stories follow it: S03a, S03b, S03d, S03e, S03f retitled, S03i added (#6468). D-6264-6 ("nine modules") is amended by this.

### Constraints (inherited / cross-cutting)

- ADR-027 D4 (single store, single binary, no broker) and D7 (no Event Sourcing) stand. D5 is re-examined only by S09b.
- Ownership is logical only. No database, schema, prefix or file per module (decided 2026-10-14). Database FKs and cascades stay (D-6264-13).
- Ratchet only: rules are tightened in the same PR that makes them pass, never loosened. Baselines are inline file lists.
- EF migrations only via `CreateMigration`, expand-only per release. Migration DLLs are `HintPath` references (build first).
- RBAC via `IRbacAdministrationService`. UI gating via `useRbac()`.
- Comments: no internal references as explanations (CLAUDE.md).

### Upstream changes

- `docs/product/journeys/epic-6264-modular-monolith.yaml`: NEW (developer journey).
- No `jobs.yaml` change. No new persona.

## Wave: DISCUSS / [REF] Risks / Open questions for per-Story DESIGN

1. **Churn without payoff** (HIGH). Mitigation: the S02 pilot is an explicit go / go-with-changes / stop gate. G0 ratchets pay off even if the gate says stop.
2. **Merge pain from large moves** (MEDIUM, months of interleaved work). Mitigation: one context per Story, moves separate from edits, short-lived branches (trunk-based). Never autonomously rebase.
3. **EF Core migrations and the two migration assemblies** (S10, S03f) (HIGH). Mitigation: S10 last, spike first.
4. **Baseline drift over months** (MEDIUM). The verified numbers here will move. Every Story re-counts at pick-up, and the ratchets make drift visible rather than silent.
5. **Stryker staleness on moved files** (LOW–MEDIUM). Line-range mutate configs break on moves. Run mutation last, on frozen code.
6. **S05b and S13 change runtime cost** (MEDIUM). S13 is the Story with a deliberate, measured performance payoff, and S05b may have one. Results must stay identical in both: forecast results unchanged, API shapes unchanged. S13 also carries a lazy-load risk: a caller that relied on `Feature.Forecasts` being included must move to the read port, or it silently sees an empty list. Its DESIGN finds every reader before removing the navigation.
7. Open for S01: Platform/Persistence a module or composition-root infrastructure? `Domain/Application/Adapters` vs vertical slices? Frontend folder naming (`modules/` vs `features/`)?
8. Open for S01/S02: order of S05/S06 vs S03 (before, during or after packaging each context). The default here is G2 before G3 where possible.
9. Open for S09b: assembly per context. Deliberately deferred, may be "no".
10. Open for FE1 DESIGN: Biome `noRestrictedImports` (no new dependency, but path-pattern expressiveness is limited) vs dependency-cruiser (expressive, but a new dev dependency, which must respect pnpm's minimum release age). *Resolved at Story 6389 DESIGN: Fallow (ADR-269); dependency-cruiser does not support TypeScript 7.*
11. `Feature.projects` wire rename needs a versioned-API decision with Lighthouse-Clients. Flagged, not owned here.

## Wave: DISCUSS / [REF] ADO Stories

Created 2026-10-22 as children of Epic #6264, all in state New. The Story ID in the title matches the catalogue above and the brief in `slices/`.

| ADO | Story |
|---|---|
| #6357 | S01 Bounded contexts, context map and layout (ADR) |
| #6358 | S02 Metrics pilot (go/no-go gate) |
| #6359 | S03a Package Tracker integration (ACL) (retitled 2026-11-01, ADR-270) |
| #6360 | S03b Package Work Items (retitled 2026-11-01, ADR-270) |
| #6361 | S03c Package Forecasting |
| #6362 | S03d Package Promises (Deliveries) (retitled 2026-11-01, ADR-270) |
| #6363 | S03e Package Access and Licensing (retitled 2026-11-01, ADR-270) |
| #6364 | S03f Platform → composition-root infrastructure, no module (retitled 2026-11-01, ADR-270) |
| #6365 | S03g Package Refinement |
| #6366 | S03h Package Reports |
| #6367 | S04a Close the `Models ↛ Services` gap |
| #6368 | S04b Reduce `Models` to the shared kernel + kernel-size rule |
| #6369 | S05a Ratchet guard: `GetAllByPredicate` callers + controllers on repositories |
| #6370 | S05b Verify in-memory filtering via `Func` predicates; fix if confirmed |
| #6371 | S05c Move the remaining Team and Portfolio repository callers onto the Unit ports (absorbs S05d) |
| #6372 | ~~S05d Role-specific persistence ports for Portfolio~~ Removed 2026-11-29, absorbed into S05c #6371 |
| #6373 | S05e Role-specific persistence ports for WorkTrackingSystemConnection |
| #6374 | S05f Move the two metrics services off `GetAllByPredicate` |
| #6375 | S05g End state: `GetAllByPredicate` protected; ADR-163 generalised |
| #6735 | S05h Role-specific ports for the remaining small tables (added 2026-11-29) |
| #6376 | S06 Connector capability interfaces |
| #6377 | S07a Split `WorkItemService` along use cases |
| #6378 | S07b `BaseMetricsService` inheritance → composition |
| #6379 | S07c Evaluate `WorkTrackingSystemOptionsOwner` → `WorkTrackingOptions` value object |
| #6380 | S07d Remove the remaining S107 suppressions on services |
| #6381 | S08 Aggregates and invariants |
| #6382 | S09a Context contracts + contracts-only cross-context rule |
| #6383 | S09b Decision: one assembly per context? |
| #6384 | S10 Data ownership per context (logical only) |
| #6385 | S11 `PublishDir` outside the project folder |
| #6386 | S12a Metrics controllers → read-side query ports per capability |
| #6387 | S12b Other wide controllers: split by capability or move logic to a query port |
| #6388 | S12c DTOs become pure mapping |
| #6389 | FE1 Import-boundary enforcement + ratcheting allow-list |
| #6390 | FE2 Package the frontend by module (pilot: Delivery) |
| #6391 | FE3 Shrink `src/models` |
| #6392 | FE4 Per-module API ports |
| #6393 | FE5 Split wide units |
| #6394 | FE6 "Project" → Portfolio naming in the frontend |
| #6395 | S13 Aggregate boundaries in persistence |
| #6457 | FE7 Frontend tests run in milliseconds: fix the slow ones, keep them fast (created 2026-10-31; description extended the same day) |
| #6459 | T1 Backend test run keeps its memory flat: find and fix the test-host leak (created 2026-10-31) |
| #6460 | T2 Backend tests build one host per fixture, and a guard keeps it that way (created 2026-10-31) |
| #6461 | T3 Test runs leave room for parallel sessions: local worker caps (created 2026-10-31) |
| #6462 | T4 Test-time budgets fail the build instead of warning (created 2026-10-31) |
| #6539 | T12 Frontend tests that do not depend on order or a quiet machine, brief `slices/slice-47-t12-frontend-tests-order-and-load.md` |
| #6512 | T6 Speed tiers from the code's structure, and a fast-only local loop, brief `slices/slice-48-t6-speed-tiers-and-fast-local-loop.md` |
| #6469 | T5 Acceptance scenarios at the application-service port, brief `slices/slice-49-t5-acceptance-at-the-service-port.md` |
| #6561 | T13 The slowest frontend test files run faster, brief `slices/slice-46-t13-slowest-frontend-test-files.md` |
| #6536 | T9 Per-tier ratchets, brief `slices/slice-50-t9-per-tier-ratchets.md` |
| #6537 | T10 Backend rules pinned by unit tests, brief `slices/slice-51-t10-backend-rules-at-unit-level.md` |
| #6538 | T11 Test-writing guidance, brief `slices/slice-52-t11-test-writing-guidance.md` |
| #6468 | S03i Package Organisation set-up (created 2026-11-01 from ADR-270; brief `slices/slice-45-s03i-package-organisation-set-up.md`) |

## Wave: DISCUSS / [REF] Improvement log

One entry per item closed, removed or gated, newest last. Read it at every pick-up: it is where a lesson from one
item changes the plan for the others.

### 2026-10-29 — S04a #6367 Close the `Models ↛ Services` gap — Done
- Commits: `e3ac351d4..93139eca0` (shared with S05a) · archive: `docs/evolution/2026-10-29-stories-6367-6369-kernel-and-repository-ratchets.md`
- Ratchet: `Models` does not depend on `Services`, exception list **empty**; the update-queue rule lost its `UpdateType` exception.
- KPIs re-measured: KPI 3 `Models` files 246 → 252 (six kernel types moved in; S04b brings it down).
- Changes the plan: the brief's two-type gap was eight types (seven moved, `LegacyDefaultEncryptionKey` inverted into a `Services` extension). New ADR-268 (ratchet convention); ADR-027 status note. Dependency rules now read the compiled IL (`IlDependencies`, Mono.Cecil), because ArchUnitNET drops edges written inside `async` bodies in the Release build CI tests: later dependency ratchets (S02, S03*, S04b, S09a) should use `IlDependencies` for type-dependency questions, not ArchUnitNET's graph alone.

### 2026-10-29 — S05a #6369 Ratchet guard: `GetAllByPredicate` callers + `API` on repositories — Done
- Commits: `e3ac351d4..93139eca0` (shared with S04a) · archive: `docs/evolution/2026-10-29-stories-6367-6369-kernel-and-repository-ratchets.md`
- Ratchet: `GetAllByPredicate` called only from **15** listed files (`file:line` on failure); the `API` namespace depends on a repository only in **23** listed types (20 controllers + 3 helpers). Both fail on a newcomer and on a stale entry.
- KPIs re-measured: KPI 4 14 → 15 files, now guarded (`ReportOwnerLookup` from Epic 6350 arrived between DESIGN and landing); KPI 5 ≈20 → 23 types, now guarded; KPI 12 mutation 91.30 % on touched code.
- Changes the plan: scope widened from controllers to the whole `API` namespace (maintainer, 2026-10-27), so S05c–e and S12* shrink a 23-entry list. `ProductionSource` is the shared source-scan helper; moving the five private copies onto it is an open housekeeping follow-up, not yet in the catalogue. FE1's brief now weighs Fallow as a tool candidate (`6530cab2d`).

### 2026-10-29 — FE1 #6389 Import-boundary enforcement + ratcheting allow-list — Done
- Commits: `0a14f4d31..190c68193` · archive: `docs/evolution/2026-10-29-story-6389-fe1-import-boundary-enforcement.md`
- Ratchet: Fallow checks five frontend layer rules from `Lighthouse.Frontend/.fallowrc.json`; the enforcement test `src/layerBoundaries.enforcement.test.ts` lists **21** leaking file pairs (components → pages 12, hooks → pages/components 5, services → hooks 2, models → pages 1, utils → services 1), counted, failing on a newcomer and on a stale entry.
- KPIs re-measured: KPI 8 16 (survey, files) → **21 file pairs in 16 files**, now guarded; target 0. `pnpm test` not slower (medians within noise, alternating runs).
- Changes the plan: the list unit is the file pair, not the file, so FE2, FE3 and FE5 shrink a 21-entry list. ADR-269 (Fallow, list in an enforcement test); ADR-268 status note. FE2 adds module zones to the same `.fallowrc.json`. Fallow, unlike Biome's `noRestrictedImports`, reports the zone a resolved import lands in, a lazy `import()` and a file no entry reaches; later frontend ratchets should use it rather than a hand-written scan. **Proposed, not yet created** (maintainer's call): a catalogue item for Fallow's dead-code findings — unused dependencies `camelcase-keys`, `lodash.debounce`, `lorem-ipsum`, and `ImageComponent` / `LicenseStatusDialog` used only by their own tests.

### 2026-10-31 — S11 #6385 `PublishDir` outside the project folder — Done
- Commits: `10ab64036..d71b03f2c` (with the FE7 catalogue entry `1f387f4f1`) · archive: `docs/evolution/2026-10-31-story-6385-s11-publishdir-outside-project.md`
- Ratchet: `PublishOutputOutsideProjectGuardTest` fails on any workflow, action, Dockerfile, `package.json`, shell or MSBuild file naming the in-project publish path; list **empty**, proven to see its known consumers. The CI `backend` rule moved into `path-classifier.sh`, covers `.github/actions/`, and the classifier tests now run on every CI run.
- KPIs re-measured: none touched (G0 housekeeping). Guardrail "published binary size within noise": every shared file sha256-identical; the old CI order also shipped 6 (linux-x64) and 18 (osx-arm64) nested JSON files, including `appsettings.Development.json`, which the new path no longer ships.
- Changes the plan: none to other items. Lesson for every later "behaviour-free" claim about build output: reproduce CI's own publish sequence, in one tree, with checksums. Bug candidate outside the Epic: a second publish into the same folder drops the demo CSVs and the certificate.

### 2026-11-01 — S01 #6357 Bounded contexts, context map and layout (ADR) — Done
- Commits: `78e53285e..` (close-out commit) · workspace: `docs/feature/story-6357-s01-bounded-contexts-context-map/` (Event Storming boards, seed and visual board)
- Ratchet: none added (docs only). ADR-270 lists seven ratchet candidates, now written into the S03a, S03b, S03e and S03i briefs.
- KPIs re-measured: none touched (baseline re-count in the workspace: 14 event types, 20 handler classes, 254 `Models` files, 41/61 loose service files).
- Changes the plan:
  - ADR-270 accepted: eleven target contexts (D-6264-16), typed context map, domain events between contexts (pipelines may stay inside one), glossary, `Modules/<Context>/{Domain, Application, Adapters}` and `src/modules/`, shared kernel limited to IDs, shared value objects and the event base, logical data ownership per context with extension tables keyed by ID, one item model with a level.
  - Catalogue: S03a/S03b/S03d/S03e/S03f retitled; S03i #6468 "Package Organisation set-up" added (hard: S02); S03c moves Feature WIP and the throughput window into Forecasting; S13 gets an explicit parallel-write goal; S02 settles folder spelling.
  - CLAUDE.md: every feature is placed on the context map at DISCUSS, or at the latest at DESIGN, and updates ADR-270 and ARCHITECTURE.md §4 in the same feature.
  - Epic 6455 input: levels per installation, paired with an owning unit; leaf vs non-leaf; Deliveries on non-leaf levels holding items of their own level; both reverse the DIVERGE recommendation (per-Portfolio levels, work-only stack).
  - Order after S01: test-infrastructure track (G0b) as planned, then S02 (the gate).

### 2026-11-02 — T2 #6460 Backend test host per fixture — Done
- Commits: `12419728b..208926f7b` (five slices plus final gates) · workspace: `docs/feature/story-6460-t2-backend-host-per-fixture/`
- Ratchet: `TestHostPerFixtureGuardTest` allow-list 115 → 53 entries, each with a written reason, ceiling exact; new `DbContextComesFromAScopeGuardTest` (empty list) and `SharedHostsDrainTheUpdateQueueGuardTest` (fixtures that never start a refresh listed by name).
- KPIs re-measured: local standard-filter run 400 → ~350 s at 6 workers, peak 4,524 → ~3,650 MB; CI summed backend test time 2,806 → 2,253 s (overstates by one host build per moved fixture); CI test step not yet readable (runner-bimodal), re-read after 7 `main` runs.
- Changes the plan:
  - FE7 and T4: a per-file frontend budget already exists in CI, warn-only; FE7 takes the per-test ratchet, T4 keeps the per-file budget and drops `--warn-only`.
  - Follow-up candidates, not filed: per-test seeding cost in seeded acceptance suites (~210 ms per test with the schema template); two usage-data fixtures leave database files behind; `A_cancelled_refresh_still_lets_go_of_the_work_held_behind_it` cannot fail on a no-op cancel; test names that embed today's date drift the id list daily; a test-writing guidance skill for DISTILL and DELIVER once T4/T5 settle the convention.

### 2026-11-09 — S02 #6358 Metrics pilot (the go/no-go gate) — Delivered, gate: go-with-changes
- Commits: `a0be163c2` (DESIGN) `..d8b1ea4a2` (slice 8 mutation), in three nwdes features: A rules first, B the move, C the module rules and the test move · workspace: `docs/feature/story-6358-s02-metrics-pilot/` · archive: `docs/evolution/story-6358-s02-metrics-pilot/evolution.md`
- Ratchet: Flow metrics lives in `Modules/FlowMetrics/{Domain, Application, Application/Policies, Adapters/Background, Adapters/Persistence}`. New rules from the IL: Domain → kernel only; outside → Domain from **6** listed types, → Adapters from the composition root only; outside → Application from API, the composition root, Reports, Refinement and **10** listed types (design: 8); Application → no EF Core, `Data`, `Adapters` or `API`, → Forecasting along **3** listed edges (design: 1 plus 1 invisible). The type-set rule's opcode scanner is deleted. `ApplicationCore` (`Services` or `Modules`) and `RepositoryRecognition` widened first; handler order of the two refresh events pinned.
- KPIs re-measured: KPI 1 loose files 41 + 61 → **34 + 44**, total 527 → **485**; KPI 2 contexts packaged **1 of 11**; KPI 4 `GetAllByPredicate` allow-list stays 15 files (S05f kept separate, D-7); KPI 12 mutation **64.31 %** before and after, identical file by file (five files below 80 % before the Story). Behaviour capture: 366 metrics API answers and 3 snapshot tables identical; EF model unchanged on both providers.
- Changes the plan (lessons, in full in ADR-270 "Lessons from the Flow metrics pilot, 2026-11-09"):
  - Rules first: widen every rule that keys on the context's namespace or folder before any type moves.
  - One oracle file per slice; a shared file made the earlier approvals stale and forced a re-approval of five slices.
  - nwdes refuses a prose-only slice outside its own doc folders: ADR and catalogue edits go in the finalize checklist.
  - Repository recognition already includes a module's `Adapters/Persistence`; nothing more to widen.
  - Log categories change with the namespace; check configuration for namespace strings first.
  - `Program.cs` edits force the full CI suite, live tracker tests included.
  - The generic service-locator call is visible in the IL; measure edges from the IL, not from the design.
  - The examiner needs public commands (`.nwave/examine.json`, `Scripts/examine`) to observe "no behaviour change".
  - Mutation cannot rise in a move: the bar is "no file lower than its baseline".
  - Gate: **go-with-changes, decided by the maintainer on 2026-11-09** (ADR-270, "Gate decision"). Changes 1, 2 and 4 apply to every S03* from its start; the next Story that touches the module rules lifts them into a shared class first; S03b decides the Work Items → Flow metrics edge and S03c the Flow metrics ↔ Forecasting cycle. Open: questions 3 and 4 of S02's design (a migration spike for the snapshot entities before S04b; `UpdateTeamMetrics` writing through `IWorkItemRepository.Save`), survivor-killing for the metrics services.

### 2026-11-10 — S05f #6374 Move the two metrics services off `GetAllByPredicate` — Done
- Commits: `a86e3f8b4` (pick-up) `..898c5a8b2`, in two nwdes features: A Team reads, B Portfolio reads · workspace: `docs/feature/story-6374-s05f-metrics-services-off-getallbypredicate/` · archive: `docs/evolution/story-6374-s05f-metrics-reads/evolution.md`
- Ratchet: the `GetAllByPredicate` allow-list **15 → 13** files; two parity classes prove each of the 13 named reads equal to the predicate it replaces on SQLite and Postgres.
- KPIs re-measured: KPI 4 15 → **13** files (calls outside the persistence adapters 55 → 28); KPI 12: new reads 97.4 % / 94.7 %, `TeamMetricsService` 31.67 % (baseline 30.58 %), `PortfolioMetricsService` 22.17 % (baseline 27.60 %, its well-covered predicates moved out; no survivor or no-coverage mutant added).
- Changes the plan:
  - The 27 calls collapsed to 13 named reads on the owner repositories (ADR-270 Decision 8), not Flow-metrics ports and not a query object per capability. S05g inherits two surviving mutants, a Portfolio query-count test, one shared helper for the two parity classes, and `WorkItemRepository.GetAllByPredicate` still spelling its own `Include(Team)`.
  - S02 open question 4 (`UpdateTeamMetrics` writing through `IWorkItemRepository.Save`) stays with S07b or S03b.
  - Lesson: two nwdes features that edit one oracle file (here the allow-list) force a re-approval of the first one's oracle at candidate review; give each feature its own oracle file.
  - Lesson for the mutation bar of a move: "no file lower than its baseline" fails when better-covered code moves out of a file; "no survivor or no-coverage mutant added" is the bar that measures what a move can lose (maintainer to confirm).
  - EXAMINE ran in WSL; `metrics-answers-compare` needs a production-like `DB_Backup` database that is on neither the laptop nor the WSL clone, so feature B's "answers and query count unchanged" stayed an observation gap.

### 2026-11-15 — S03c #6361 Package Forecasting — Delivered
- Commits: `a449aa146` (pick-up) `..1bcea3c1f` (feature C examined), in three nwdes features: A rules first, B the move, C the cycle, the module rules and the test move · workspaces: `docs/feature/story-6361-s03c-package-forecasting/` (design), `story-6361-s03c-a-rules-first`, `story-6361-s03c-b-move`, `story-6361-s03c-c-cycle-and-rules`.
- Ratchet: Forecasting lives in `Modules/Forecasting/{Domain (16), Application (10), Application/Policies (4), Adapters/Background (2)}`, with the forecast updater, the four forecast triggers and the start-up seeder. New rules from the IL: Domain → kernel only; outside → Domain from **1** listed type (`Program`), → Adapters from the composition root only; outside → Application from API, the composition root, Refinement and **1** listed type (`PortfolioUpdater`); Application → no EF Core, `Data`, `API` or `Adapters`, → the licence along **1** listed edge; Adapters → the shared update code along **3** listed edges (`UpdateCancellationContext`, `UpdateKey`, `UpdateServiceBase<T>`; a candidate for S09a). Flow metrics R4 **10 → 12 → 5** (the ports first added two implementers, then every Forecasting entry left), R5 **3 → 0**, kept as an empty list. The module rules are one shared class, `ModuleRules`, with a `ModuleWording` parameter. 24 unit-test files moved under `Lighthouse.Backend.Tests/Modules/Forecasting`, kept there by `ForecastingUnitTestPlacementTest`.
- KPIs re-measured (git-tracked files): KPI 1 loose files **34 + 44** (unchanged: Forecasting had its own sub-folders), total under `Services/Interfaces` + `Services/Implementation` 487 → **456**; KPI 2 contexts packaged **2 of 11**; KPI 3 `Models` files 267 (unchanged, no entity or DTO moved). KPI 12: mutation on frozen code against the bar "no survivor or no-coverage mutant added in the moved code", confirmed by the maintainer on 2026-11-14 (the S05f proposal); the new ports and `ForecastingAnswersToFlowMetrics` as new code at 80 % or more. Result (scope chosen by the maintainer on 2026-11-15): met. 30 of the 32 moved files are byte-identical apart from `using` and `namespace` lines, proved mechanically, so no survivor can be added; the adapter has one tested mutant, an equivalent survivor (`??=` to `=` on a scoped lookup); `docs/feature/story-6361-s03c-c-cycle-and-rules/mutation/results.md`. Behaviour: 128 forecast answers and 366 metrics answers with 3 snapshot tables identical on demo data; filtered forecasts identical; the pinned-seed forecast check green before and after; no entity, migration or `DbSet` touched. EXAMINE: features A and C met in full; feature B's "the updater, the seeder and the triggers still fire" was waived by the maintainer as an observation gap, and feature C closed it with the public command `forecast-triggers-show`.
- Changes the plan:
  - Size corrected **M → L** (maintainer, 2026-11-14): rules first, the cycle and the test move added about 4 days to a 2-day move; all 9 slices kept.
  - No schema change (maintainer, 2026-11-14): Feature WIP, the throughput window and the filter rules stay on `Team`; Epic 6474 slice 07 moves them into Forecasting's own extension. This corrects the S01 entry above and the slice-05 brief.
  - The map changed, not the code: Forecasting → Flow metrics is legal (ADR-270 "Every edge", "Edges measured by packaging Forecasting"); gate changes 3 and 5 are done.
  - Lesson: a namespace move renames every `ILogger<T>` category, and a test harness that raises a category by name goes quiet. Search for full type names in strings, not only in `using` lines.
  - Lesson: an Adapter built on a generic base made the rule count its own type parameter as a second edge; `ModuleRules` now skips generic parameters.
  - Lesson: replacing a direct dependency with a port can close a cycle in the DI container; the answering class looks the forecast service up on first use until S07b.
  - Lesson for EXAMINE: "the triggers still fire" needs a public command, not the producer's tests; add one before the context's first EXAMINE.
  - Follow-up candidate, not filed: `IlDependencies` does not read catch-clause types, events or named attribute arguments; no current code relies on it.
  - Later, not this Story: `ForecastSimulationLimits` and `ForecastHorizon` to the module (S04b); the licence reads of `ForecastUpdater` and `ForecastFilterRuleService` (ratchet candidate 2).

### 2026-11-16 — S03b #6360 Package Work Items — Delivered
- Commits: `32e6675a2` (DESIGN) `..db1cb9512` (feature C's EXAMINE command), in three nwdes features: A rules first, B the move, C the metrics edge, the module rules and the test move · workspaces: `docs/feature/story-6360-s03b-package-work-items/` (design), `story-6360-s03b-a-rules-first`, `story-6360-s03b-b-move`, `story-6360-s03b-c-edge-and-rules` · record: `docs/evolution/2026-11-16-story-6360-s03b-package-work-items/evolution.md`.
- Ratchet: Work Items lives in `Modules/WorkItems/{Domain (2), Domain/Dependencies (4), Application (14), Application/Dependencies (9), Application/Policies (6)}`. New rules from the IL (`WorkItemsModuleBoundariesArchUnitTest`, on `ModuleRules`): each type in its layer, none left in `Services`; Domain → kernel only; outside → Domain from **3** listed types; outside → Application from API, the composition root, Flow metrics, Forecasting, Refinement and **7** listed types; Application → no EF Core, `Data`, `API` or `Adapters`, → Flow metrics along **2** listed edges, → Access, Licensing, Organisation set-up and the update queue along **6** listed edges (the design expected 4; see below); Policies hold only domain-event handlers; no connector reaches a Work Items type. Flow metrics R4 5 → **4** (`TeamDataService` left). 29 unit-test files under `Lighthouse.Backend.Tests/Modules/WorkItems`, kept there by `WorkItemsUnitTestPlacementTest`; three of them left `HostUsersStillToMove`.
- KPIs re-measured (git-tracked files): total under `Services/Interfaces` + `Services/Implementation` 456 → **421**; KPI 2 contexts packaged **3 of 11**; KPI 3 `Models` files 267 (unchanged, no entity, event or DTO moved). KPI 12: mutation bar met. Feature C's changed code 4 of 4, 100 % (first run 25 %, two unit tests added for the new reaction); feature A changed no production code; feature B's production edits are namespace and `using` lines, one doc `cref` and shortened `Program.cs` registration names.
- Changes the plan:
  - Ratchet candidate 1 closed by an event, not a port (maintainer, hold 1, 2026-11-15): Flow metrics updates a Team's metrics in a `TeamDataRefreshed` handler, registered first. The failure path changed and the maintainer accepted it (2026-11-16): a failed metrics save is logged by the dispatcher, the refresh counts as done, and the Team keeps its old update time and is due again.
  - The refresh pipelines stay in the update code (maintainer, hold 1): Epic 6474 slice 12 builds `UnitUpdater` in `Modules/WorkItems` (noted in the 6474 delta). Ratchet candidate 4 is left to that slice.
  - The slice-04 brief's criterion "context-owned `Models` types have moved" is rewritten: no `Models` type moves, the list goes to S04b.
  - Lesson: where a context has no namespace yet, a rule lists its types by name. Organisation set-up's `IFeatureOrdering` shares the top-level `Services` namespaces with the settings and the clock, so their edges are listed too; Promises' `DeliveryRuleService` is a listed caller.
  - Lesson: a type that connectors call cannot move into a module the leaf rule protects. The parent and dependency source selectors stay for S03a.
  - Lesson: a rule-only slice passes by design; its RED is observed by breaking the oracle on purpose and restoring it byte for byte.
  - Lesson: turning a command into an event can change the failure path even when the success path is identical, because the dispatcher isolates handler errors. Model or pin the failure path before choosing (here a Quint model and a port oracle).
  - Lesson for EXAMINE: blocked-period reactions open on the day no public answer shows them; judge such reactions on what a user can observe and keep the rest with the order pin and the candidate review.
  - Later, not this Story: `WorkItemService`'s two Flow metrics queries (Epic 6474 slice 10 or S07a); `UpdateTeamMetrics` writing through `IWorkItemRepository` (S07b); the selectors (S03a); Work Items' `Models` types (S04b) and DTOs (S12c); `AddWorkItems` (S09a).

### 2026-11-15 — #6648 Clean as we go: slowest frontend page and dialog tests — Done
- Commits: `439d282ef` (pick-up) `..` finalize on `main` · workspace: `docs/feature/story-6648-frontend-clean-as-we-go/` · archive: `docs/evolution/story-6648-frontend-clean-as-we-go/evolution.md`
- Ratchet: the frontend per-file budget (54 s) unchanged until the post-push medians allow it; no `slowTests.ts` entry added. T13's slice B (both Reports page files) is delivered; slice C (`OverviewDashboard`, `BaseMetricsView.loading`) is not.
- KPIs re-measured: `ReportsPage.removal` 21 → 6 tests, `RefinementView.comments` 24 → 7, `ReportsPage.combinedPdf` 18 → 13; local per-test ratios 0.375, 0.362, 0.790 (S2 short of its 0.75). First CI runs: removal 8.0 / 6.7 s and comments 9.4 / 5.8 s against medians of about 14.5 and 13.3 s.
- Changes the plan:
  - Follow-up #6652 takes the next three: `BaseMetricsView.loading` (15.0 s), `ReportsTab.createWizard` (14.3 s), `ReportsTab.test` (14.3 s), re-counted over 5 main runs.
  - Lesson: oracle scripts that name a before commit by SHA break on the first rebase; name it by commit subject.
  - Lesson for EXAMINE: a test-only story needs its mapping notes and breaks reachable through a public examine command (`feature-proof` only knows the `s<N>_compare_ids.py` layout), otherwise every expectation ends as an observation gap.
  - Lesson: StrykerJS's initial run can time out a page test under heavy machine load; rerun with lower `--concurrency` before suspecting the test.

### 2026-11-16 — S06 #6376 Connector capability interfaces — Delivered
- Commits: `2bfe80bc4` (pick-up) `..7feabab6f` (mutation record), in two nwdes features: A the ratchet and the rename, B the capabilities · workspaces: `docs/feature/story-6376-s06-connector-capability-interfaces/` (design), `story-6376-s06-a-ratchet-and-rename`, `story-6376-s06-b-capabilities` · record: `docs/evolution/story-6376-s06-connector-capability-interfaces/evolution.md` · ADR-285 (amends ADR-139).
- Ratchet: `ConnectorsDeclareNoUnsupportedMembersArchUnitTest` reads the compiled code of every connector-port type and fails on any method that creates a `NotSupportedException` unless listed; list 22 → **2** genuine cases (Jira's sweep before the deployment is known, Azure DevOps' unknown authorization header). The base port keeps 6 members all five connectors serve; `IWriteBackTarget` (Jira, Azure DevOps), `IFeatureSource` (Jira, Azure DevOps, Linear, CSV), `IIncrementalSource` with its per-connection probe (Jira, Azure DevOps).
- KPIs re-measured: KPI 7 20 → **0** in the CSV, Linear and ServiceNow folders (`connector-throws-count`). KPI 10's backend part: `GetFeaturesForProject` is now `GetFeaturesForPortfolio`. KPI 12: the lines this Story changed, 3 of 3 killable mutants killed; the whole files score below 80 % on old code.
- Changes the plan:
  - One incremental capability, not one per level (maintainer): Epic 6474 makes Teams and Portfolios units, and the port must not fix a two-level shape that Epic undoes.
  - The S06 brief's "Jira Cloud vs Data Center" is outdated: Data Center sweeps too, and the runtime case is "deployment not yet known".
  - Lesson: Stryker.NET cannot mutate a guard that declares a pattern variable (`is not IIncrementalSource source`); it reports CompileError and tests none. Hand-mutate such guards. Doing so found that no test checked the probe was honoured, older than this Story; three service-port tests now do.
  - Later, not this Story: the S07a pick-ups (Portfolio parameters still named `project` in `WorkItemService`, two oracle files to move), the port leaks for S03a/S09a (`IBoardInformationProvider`'s implementation types, the factory's split namespaces), a read refusal with a user sentence for a ServiceNow Portfolio, `SupportsDeliveryForecastPublishing`.

### 2026-11-17 — S03a #6359 Package Tracker integration — Delivered
- Commits: `175daeeec` (base) `..b08c6f99c` (feature C's EXAMINE accepted), in three nwdes features: A rules first, B the move, C the edges and the module rules · workspaces: `docs/feature/story-6359-s03a-package-tracker-integration/` (design), `story-6359-s03a-a-rules-first`, `story-6359-s03a-b-move`, `story-6359-s03a-c-edges-and-rules` · record: `docs/evolution/2026-11-17-story-6359-s03a-package-tracker-integration/evolution.md`.
- Ratchet: Tracker integration lives in `Modules/TrackerIntegration/{Domain (3), Application (25), Application/OAuth (19), Application/ConnectionHealth (3), Adapters/Connectors (52), Adapters/OAuth (3), Adapters/Background (1)}`, 106 files. New rules from the IL (`TrackerIntegrationModuleBoundariesArchUnitTest`, on `ModuleRules`): Domain → kernel only; outside → Domain from **1** listed type; outside → Application from API, the composition root, Work Items and **7** listed types; outside → Adapters from the composition root and **2** listed controllers; Application → no EF Core, `Data`, `API` or `Adapters`, platform along **11** listed edges; the module reaches no other context except **1** listed edge (Jira connector → Promises' renderer); no repository except **4** listed edges. 99 unit-test files under `Lighthouse.Backend.Tests/Modules/TrackerIntegration`, kept there by `TrackerIntegrationUnitTestPlacementTest`. The old leaf pattern and its two rules are retired.
- KPIs re-measured: KPI 1 under `Services/Interfaces` + `Services/Implementation` **332** (115 + 217; design projected 328); KPI 2 **4 of 11**; KPI 3 `Models` 267 → **263**. KPI 12: see `docs/feature/story-6359-s03a-package-tracker-integration/mutation/`.
- Changes the plan:
  - The slice-03 brief's criterion "context-owned `Models` types have moved" is rewritten (D-2, amended): only the four OAuth value types moved; entities, wire types, the connector port's vocabulary and types used by staying code stay.
  - Application types that name connectors stay in `Application`, listed by exact type name (D-14, owner S09a); two translation types live in `Application`, not `Domain`, because they call `Extensions` helpers.
  - Feature B's EXAMINE was waived by the maintainer after two attempts (2026-11-17).
  - The IL lists differ from the design's guesses, each difference an edge that exists today (R-T3 to R-T8).
  - Lesson: a rule list keyed by short type name cannot tell the moved AzureDevOps `WorkItemExtensions` from the unmoved one in `Extensions`; key by full name.
  - Later, not this Story: S05e (repositories), S03d (the two Promises edges, write-back round), S03i (connection save and usage), S09a (factories naming connectors, `AddTrackerIntegration`), the connection entities and DTOs (S04b, S12c).

### 2026-11-26 — #6657 Place the write-back round: note for the catalogue
- S03d's last named exception is closed: the eight write-back files sit in `Modules/Forecasting/Application/WriteBack`, and every rule names the round by that namespace only. Forecasting's inbound list holds 5 entries, its licence-edge list 2, Tracker integration is reached along 3 listed edges from `WriteBackService`, and Flow metrics' inbound list holds 3.
- S09a note: four of Forecasting's five inbound entries (`UpdateQueueService`, `UpdateQueueService+HeldUpdate`, `TeamUpdater`, `UpdateServiceBase`1`) exist only because the update queue flushes the write-back round; inverting the flush removes them.

### 2026-11-17 — S03d #6362 Package Promises (Deliveries) — Delivered
- Commits: `f68f65cf1` (DESIGN and DEVOPS) `..dd8d8f94d` (feature C's EXAMINE accepted), in three nwdes features: A rules first, B the move, C the edges and the module rules · workspaces: `docs/feature/story-6362-s03d-package-promises-deliveries/` (design), `story-6362-s03d-a-rules-first`, `story-6362-s03d-b-move`, `story-6362-s03d-c-edges-and-rules` · record: `docs/evolution/2026-11-17-story-6362-s03d-package-promises-deliveries/evolution.md`.
- Ratchet: Promises lives in `Modules/Promises/{Domain (1), Application (11), Application/Policies (2)}`, 14 files (13 from `Services`, 1 from `Models`). New rules from the IL (`PromisesModuleBoundariesArchUnitTest`, on `ModuleRules`, R-P1 to R-P7): Domain → kernel only; outside → Domain none; outside → Application from API, the composition root and **1** listed type (`PortfolioUpdater`); outside → Policies none; Application → no EF Core, `Data`, `API` or `Adapters`, platform along **19** listed edges; the module reaches no other module's adapters, update code, write-back round, Access or Licensing (empty). Work Items' inbound list 7 → **6**; Tracker integration's R-T4 7 → **5** and R-T7 1 → **0** (C2 inverted the Jira edge through `IDescriptionBlockMerger`). A new order pin for `PortfolioForecastsUpdated`: snapshot recorded before forecasts published. 9 unit-test files under `Lighthouse.Backend.Tests/Modules/Promises`, kept there by `PromisesUnitTestPlacementTest` with 22 named exceptions.
- KPIs re-measured: KPI 1 under `Services/Interfaces` + `Services/Implementation` 332 → **320** (110 + 210); KPI 2 **5 of 11**; KPI 3 `Models` 263 → **262**. KPI 12: see `docs/feature/story-6362-s03d-package-promises-deliveries/mutation/`.
- Changes the plan:
  - The slice-06 brief's IN list shrinks to Promises: the update code (platform lane, Epic 6474 slice 12), the write-back round (#6657, filed 2026-11-17) and Feature ordering and ranking (Organisation set-up, S03i) leave it. Size L → M.
  - The "context-owned `Models` types" criterion follows S03a's four conditions: only the forecast block (2 types) moved.
  - A4 (CI selection) and C3 (test placement) were dropped as slices because they had no RED; C3's check stays as a guard.
  - Feature B's EXAMINE took four rounds; the maintainer chose to reword E5 (a probe argument with dots was refused) and E7 (four blocked-period reactions are not observable on any revision). What was promised did not change.
  - Lesson: write each EXAMINE expectation against the exact probe and argument that shows it, and check the argument passes nwdes' path check, before the expectations are recorded.
  - Later, not this Story: S05d (Delivery repositories), #6657 (write-back round), S03i (ordering and ranking, `ManualRank`), Epic 6474 (`PortfolioUpdater`'s two calls), S04b and S12c (entities and DTOs), the host-backed `DeliveryMetricSnapshotRecordingHandlerTest`.

### 2026-11-22 — S03e #6363 Package Access and Licensing — Delivered
- Commits: `e6ad93130` (DESIGN and DEVOPS) `..df9e227cc` (feature C's whole-candidate review accepted), in three nwdes features: A rules first, B the move, C edges and rules · workspaces: `docs/feature/story-6363-s03e-package-access-licensing/` (design), `story-6363-s03e-a-rules-first`, `story-6363-s03e-b-move`, `story-6363-s03e-c-edges-and-rules` · record: `docs/evolution/2026-11-22-story-6363-s03e-package-access-licensing/evolution.md`.
- Ratchet: Access lives in `Modules/Access/{Domain (8), Application (16), Adapters/Http (8)}`, 32 files (27 from `Services`, 4 from `Models`, 1 split out of the embed-session file); Licensing in `Modules/Licensing/{Application (4 and `public_key.pem`), Adapters/Http (1)}`. New rules from the IL (R-A1 to R-A7, R-L1 to R-L5): Access's Domain reaches the kernel only; outside → Domain from `API`, the composition root and **1** listed type; outside → Application from `API`, the composition root and **5** listed types; outside → `Adapters/Http` from `API` and `Program`; Application → no `API` or module `Adapters`, EF Core, data and platform along **21** listed edges; Access reaches no other context (empty). Licensing: outside → Application from `API`, the composition root, Access and **11** listed types (ratchet candidate 2); Application → platform along **2** edges; reaches no Access type and no other context (empty). The module map's `RbacIdentityPattern` is retired. Unit tests moved to `Tests/Modules/{Access (14 files), Licensing (3 files)}`, with the licence test data, kept there by `AccessAndLicensingUnitTestPlacementTest`.
- KPIs re-measured: KPI 1 under `Services/Interfaces` + `Services/Implementation` 320 → **288** (100 + 188); KPI 2 **7 of 11**; KPI 3 `Models` 262 → **258**. KPI 12: pending, the mutation run on the moved code is not recorded yet.
- Changes the plan:
  - The slice-07 brief's acceptance criteria are ticked and corrected: "no file of this context remains" holds for both contexts with no named exception; the repositories, seeders, controllers and DTOs were never in the move.
  - The Licensing rules slice (C2) was folded into the first slice of feature C: it had no failing test of its own, because its adapter rule needs the shared rule that slice adds.
  - The licence test data moved too (a fourth slice of feature B, at the maintainer's request), and six end-to-end specs still built the old path until a follow-up fix (`e72e8f1ec`).
  - EXAMINE could not run on the Windows laptop (nwdes refuses it there); recorded for all three features, see the evolution record.
  - Lesson: when test data moves, grep the end-to-end project and the CI workflows for its old path in the same slice; the build and the unit tests do not read them.
  - Later, not this Story: S05 repositories by role (Epic 6507), Epic 6474 and #6657 (the licence reads), S03g, S09a, S12, S04b and S12c (entities and DTOs), and the follow-ups in the evolution record's "Knowingly left open".

### 2026-11-29 — S05d #6372 Role-specific persistence ports for Portfolio — Removed
- Commits: none (catalogue only) · S05b #6370 DESIGN pushed and parked: `docs/feature/story-6370-s05b-verify-func-predicate-filtering/`
- Ratchet: none touched.
- KPIs re-measured: none touched.
- Changes the plan: Epic 6474 makes Team and Portfolio units behind one `IUnitReader`/`IUnitStore` (its slice 03), so a Team pair and a Portfolio pair of ports would only be merged. S05d is absorbed into S05c #6371, retitled "Move the remaining Team and Portfolio repository callers onto the Unit ports"; it waits for 6474 feature A. S05e waits softly for 6474 feature D. S05b is parked after DESIGN (whole-table read confirmed) and resumes as fix and test together after 6474 feature A.

### 2026-12-11 — Epic #6511 Aggregates and data ownership — Done (all Stories closed or removed)
- Stories: S07c #6379, S08 #6381, S10 #6384, S13 #6395, #6781, #6782, #6784, #6785, #6786, #6787, #6788; #6783 Removed · record: `docs/evolution/epic-6511-aggregates-and-data-ownership/evolution.md`, which links each Story's own.
- Ratchet: one owner per table, only the owner writes, no navigation into another context's entity (ADR-292). Baselines: navigations 12 → **4**, writes into another context's table 26 → **20**.
- KPIs re-measured: KPI 13, rows loaded by a Team refresh 24,544 → **13,970**, by a Portfolio load 516 → **233**; no item or unit load carries a forecast row. The target of a 20 % lower warm median is not met as a whole. Not measured again after the last measurement on 2026-12-10. KPI 12: per Story, 80 % or more on the changed lines, except S10 C at 79.1 %.
- Changes the plan:
  - Epic 6455 takes the four navigations left, and `Portfolio.OwningTeam`. Epic 6349 takes the parent-sources check (ADR-291 row 15).
  - Open for the maintainer: whether ADR-291 rows 8 and 10 (the throughput window, the rule sets) ever move.
  - Lesson: removing a navigation hides its cost in the reader. Count the calls of every new read, per round, in the slice that adds it.
  - Lesson: pin the biggest risk before changing it. #6785's pin found a defect that shipped code already had.

### 2026-12-28 — S07d #6380 Remove the remaining S107 suppressions on services — Delivered
- Records: `docs/evolution/story-6380-a-no-s107-access-and-connections/evolution.md` and `docs/evolution/story-6380-b-no-s107-forecast-and-demo/evolution.md`.
- Ratchet: the files that silence S107 are down to **7**, all of them API files. No service is among them.
- KPIs re-measured: KPI 12, per slice of part B 93.3 % to 100 %.
- Changes the plan: nothing. S107 on controllers, endpoint files and DTOs goes with the GraphQL move (Epic 6959).
  - Lesson: run every `*GuardTest` class in a slice's focused runs. A guard over test classes found a wrong set-up only in the full fast run.
  - Lesson: a forecast test on a fixed dataset needs fixed draws too; one missed its range by chance in about 1 run of 400.
  - Lesson: write the oracle approvals of slices that share a list file so that they can be renewed; each slice and each merge of main makes them stale.

## Wave: DISCUSS / [REF] Split into improvement Epics (2026-11-03)

Epic 6264 grew to 46 Stories with five separate goals, so the maintainer split it. ADO #6264 is Closed with no
children; every Story moved, the closed ones with their theme. This workspace stays the shared catalogue for all six
Epics: briefs, dependency graph and Improvement log stay here, and each Story keeps its ADO id. The Epics carry the ADO
tag `Continuous Improvement`; `/continuous-improvement` finds them by that tag and takes their order from the Epic
backlog order in ADO.

| Order | Epic | Stories | Builds on |
|---|---|---|---|
| 1 | #6506 Fast, reliable test suites (Active) | T1 #6459, T2 #6460, T3 #6461 (done); FE7 #6457, T4 #6462, T5 #6469 | nothing |
| 2 | #6507 Narrow persistence access: repositories by role | S05a #6369 (done); S05b-g #6370-6375; S05h #6735 | nothing |
| 3 | #6508 Thin services and controllers | S06 #6376, S07a #6377, S07b #6378, S07d #6380, S12a-c #6386-6388 | #6507, softly |
| 4 | #6509 Frontend packaged by module | FE1 #6389 (done); FE2-FE6 #6390-6394 | #6508, softly (FE4) |
| 5 | #6510 Modules: package the bounded contexts | S01 #6357, S04a #6367, S11 #6385 (done); S02 #6358, S03a-h #6359-6366, S03i #6468, S04b #6368, S09a #6382, S09b #6383 | #6508 hard (S12c before the DTO moves of S02 and S03a-d), #6507 softly |
| 6 | #6511 Aggregates and data ownership | S07c #6379, S08 #6381, S10 #6384, S13 #6395 | #6510 (S10 needs every S03 done) |

Cross-Epic edges, from the briefs (all one direction): S12c ==> S02/S03a-d DTO moves (`slice-32` line 30, `slice-04`
line 33); S06 and S07a "ideally before" S03a/S03b; S07b and S12a soft on S02 (with #6508 first they do not wait);
S12b and S07b soft on S05c/d/f; S03d, S03i and S13 soft on S05c/d; S05f "S02 may absorb this" (decided 2026-11-08 at
S02's DESIGN: S05f is kept separate, stays in #6507 and is Next after the pilot); FE4 soft on S07b. S07c was in a soft loop with S05c and S08 and says its decision goes
in S08's catalogue, so it moved to #6511. Risk: S02 is the go/no-go gate of #6510; a "stop" leaves that Epic almost
empty, by design.

Stale briefs found at the split (fix at each Story's pick-up, during its baseline re-count): `slice-08` (S03f) title
and goal still offer a Platform context (only its update says "no module"); `slice-10` (S03h) still names "Platform"
and "RBAC/licence" in its namespace rule; `slice-09` (S03g) has no update block; `slice-02` to `slice-07` bodies and
file names keep the pre-ADR-270 context names (their update blocks are right); "all S03*" in S04b, S09a, S09b and S10
now includes S03i and S03f (no longer a module); enumerations "S03a-S03h" in this file miss S03i.
