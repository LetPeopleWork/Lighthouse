# Feature: story-6395-s13-aggregate-boundaries-in-persistence

Story #6395 · S13 Aggregate boundaries in persistence · Epic #6511 (Aggregates and data ownership)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-39-s13-aggregate-boundaries-in-persistence.md`](../epic-6264-modular-monolith/slices/slice-39-s13-aggregate-boundaries-in-persistence.md)
- S08 decisions this Story carries out: [`story-6381-s08-aggregates-and-invariants/design/session-decisions.md`](../story-6381-s08-aggregates-and-invariants/design/session-decisions.md) (Q5, Q6, Q7/F4, Q11, the snapshot guardrail, the 6455/6349 lens)
- Runs alongside: [`story-6384-s10-data-ownership/`](../story-6384-s10-data-ownership/design/baseline-recount.md)
- ADRs: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md), [`adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md`](../../product/architecture/adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4, D-6264-13, D-6264-14); waves start
at DESIGN.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: How to pick up a Story · Stories → S13, S10 · Cross-Cutting Impact Checklist · Outcome KPIs + guardrails
  (KPI 12, KPI 13) · Wave Decisions (D-6264-13 FKs and cascades stay, D-6264-14 S13 itself, D-6264-16 eleven contexts)
  · Constraints (ratchet only, `CreateMigration` expand-only) · Risks 2, 4, 5, 6.
- `.claude/commands/continuous-improvement.md` §3–4 (pick-up, waves, holds).
- ADR-270: Forecasting owns "forecasts (completion and start)"; contexts talk by events; cross-context references by id.
- ADR-290: persistence is reached by role; a role port declares only what its consumers use; named reads, never a
  condition across the surface.
- S08 session decisions (above). ADR-291 (S08's catalogue) is not on `main` yet; S13 follows the session record.

## Wave: DESIGN / [REF] DoR re-run (2026-12-05)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | Every Feature load pulls all forecast rows and histogram rows; 6 include sites (recount §2). |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | The refresh loads each Feature with its forecasts and saves it while the round rewrites them (recount §2.1, §4). |
| 4 UAT | PASS | Six AC in the brief; each is checkable by a relational test, an architecture rule or the KPI 13 run. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS, split | Size L. Two nwdes features of at most 5 slices each (below). |
| 7 Technical notes and cross-cutting | PASS | Re-answered below. |
| 8 Dependencies | PASS | S08 decided the aggregates (session record, 2026-12-05). S03c (Forecasting packaged) Done. S05d Done. S10 alongside. |
| 9 Outcome KPIs | PASS, owed | KPI 13. Target proposed below; the before-run is owed by the maintainer before DELIVER starts. |

## Wave: DESIGN / [REF] Baseline re-count

Full recount: [`design/baseline-recount.md`](design/baseline-recount.md) (2026-12-05, HEAD b354940a4). Spot-checked
for this DESIGN: `Feature.cs:52-66`, `PortfolioRepository.cs:77, 123, 134-135`, the Sqlite model snapshot
(`WithMany("Forecasts")`, `WithMany("StartForecasts")`, `Navigation(...)` at 2632-2673) and `NoPendingModelChangesTest`.

| Brief says | Today |
|---|---|
| Cascade FKs at `LighthouseAppContext.cs` ≈ 241-281 | 270-274, 280-284; plus StartForecast→Team Cascade 300-304, WhenForecast→Team SetNull 519-523 |
| `FeatureRepository.cs:59-66` is the include | Four include chains (82-85, 98-102, 158-162, 207-214) |
| Portfolio and Delivery include Forecasts | Yes: `PortfolioRepository.cs:135`, `DeliveryRepository.cs:149` |
| Sites that include forecasts: 1 + 2 | 6 (4 Feature, 1 Portfolio, 1 Delivery); 4 also load histograms; 3 load start rows |
| Forecast logic on Feature: 2 members | About 11 members, plus `CanBeForecast`; `AggregatedWhenForecast` is its own class |
| "Whole forecast history" | Current rows only (clear and rewrite per round), plus one histogram row per outcome bucket |
| Readers: "candidates" | About 19 production files; 154 test files, 649 lines (51 files on `.Forecasts`/`.StartForecasts`) |
| Writers: `ForecastUpdater` | `ForecastService` (graph save), `FeatureRepository.ConfirmForecastsAsOf` (bulk), the fingerprint store |
| After-commit event: `PortfolioForecastsUpdated` | `PortfolioForecastsUpdated` and `ForecastRoundFinished` |
| Demo data reads forecasts | No. Demo Features get forecasts from a round afterwards |

Trap kept on purpose: a Feature reached through the Portfolio or Delivery include carries no start rows, so
`WhenWorkBegins` answers `NotKnown` there. The read port keeps that difference (decision D3).

## Wave: DESIGN / [REF] Cross-cutting re-check

- RBAC: N/A, because no route, action or access rule changes; readers keep their existing access checks.
- Lighthouse-Clients (CLI, MCP): N/A, because no route, DTO shape or response changes.
- Website: N/A, because nothing a user sees changes.
- Usage-data event: answered at DEVOPS below (N/A).
- UI sketches: N/A, because no screen changes.
- Loading look and failure look: N/A, because no view or fetch changes.
- Terminology: new names are level-neutral ("item", "forecast of an item", "leaf unit") after Q6 and ADR-270's
  glossary. Docs keep the seeded `Feature`.
- Context map: touches Forecasting (new aggregate and read port), Work Items (Feature loses forecasts), Promises
  (Delivery reads forecasts through the port), Organisation set-up (feature B: Portfolio stops navigating to its
  Features). New glossary term "forecast of an item" in ADR-270 and ARCHITECTURE.md §4, in slice A5.
- Domain events: none new. `PortfolioForecastsUpdated` and `ForecastRoundFinished` stay as they are, after the commit.
- Improvement backlog check: N/A, because this Story is itself an improvement item.

## Checklist (ticked through DELIVER)

Improvement-work rules:

- [ ] Behaviour-free: routes, DTO shapes, responses, UI pixels and topologies unchanged; existing API, E2E and
      response tests green unmodified, apart from tests that move with their code (and arrange-only edits, D9).
- [ ] Ratchet in the same change, inline file-list baselines, never loosened.
- [ ] Moves separate from edits.
- [ ] Every brief number re-counted at pick-up (above).
- [ ] Mutation last, on frozen code, per slice; the touched area's score does not drop.
- [ ] ARCHITECTURE.md and changed ADRs updated in the same change.
- [ ] No user-facing release notes.
- [x] Payoff proven: KPI 13 before and after on the restored dev database. Done for feature A: the refresh path loads 8,043 fewer rows (`design/kpi13-measurements.md`). B5 still owes its after-run for the unit side.

Epic per-Story checklist:

- [ ] One context at a time.
- [ ] Terminology follows ADR-270's glossary and the seeded default terms.
- [ ] Cross-cutting re-check answered with no silent N/A (above).
- [ ] FKs and cascades unchanged; any schema change expand-only via `CreateMigration`.

## Wave: DESIGN / [REF] Decisions

Paradigm: `object_oriented` (CLAUDE.md, settled). Each rule gets an owner that holds its data.

**D1 — The forecast of an item is its own aggregate, in Forecasting.** A new root `ItemForecast` in
`Modules/Forecasting/Domain/`. It holds the item id, the item's when-rows and start-rows (today's `WhenForecast`,
`StartForecast`, their `IndividualSimulationResult` rows). Keyed by `ItemId` (= `FeatureId` today), named
level-neutral (Q6). The row types stay in `Models/Forecast` for now; moving them is a pure move for S04b. Reason: one
owner for the rows and the rules over them; the tables exist, so no schema change.

**D2 — Forecast logic moves onto `ItemForecast`.** From `Feature`: `Forecast` (becomes `Completion`, still built with
`AggregatedWhenForecast`), `WhenWorkBegins`, `StartForecastFor`, `CompletionForecastFor`, `HasForecastRowFor`,
`GetLikelhoodForDate` (becomes `LikelihoodFor`), `SetFeatureForecasts` and `SetStartForecasts` (become one `Replace`).
`TeamsWithoutForecast` needs both the item's work and its forecast, so it becomes
`ItemForecast.LeafUnitsWithoutForecast(work)`, given the item's `FeatureWork`. `CanBeForecast` stays on Feature (it
reads only the item's own state). An item with no rows gets `ItemForecast.None(itemId)`, which answers exactly what
empty lists answer today. Reason: the rule moves with its data; no caller can meet a null.

**D3 — Read port `IItemForecastReader` in `Modules/Forecasting/Contracts`.** One batched named read:
`ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts)` returns one `ItemForecast` per asked id.
`ForecastParts` is a closed choice that names today's five include shapes exactly, so each reader keeps its shape:

| `ForecastParts` | Today's shape | Readers |
|---|---|---|
| `CompletionAndStarts` | `GetFeatures()` 207-214 | FeaturesController, InProgressFeatureResolution |
| `CompletionAndItemStart` | `ListRead` 158-162 | FeatureListService, FeatureListRows |
| `Completion` | Portfolio 135, Delivery 149 | Delivery readers, Portfolio views (start stays `NotKnown`) |
| `CompletionAndStartsWithoutHistograms` | `FeaturesWorkedOnBy` 98-102 | the forecast round |
| `CompletionWithoutHistograms` | `WholeGraphWithoutHistograms` 82-85 | FeatureDependencyRendering |

Readers that load forecasts today and use none (Flow metrics via `GetFeatures()`, the refresh via
`FeatureWithReferenceId`) do not call the port at all. That is where the rows go away. A choice no reader observes
can be merged later, proven by the shape tests. Reason: byte-identical by construction; batched, so no N+1; an
owner-worded read per ADR-290.

**D4 — Write port `IItemForecastStore` in `Modules/Forecasting/Application`, adapter `ItemForecastStore` in
`Modules/Forecasting/Adapters/Persistence`.** The same adapter implements the reader. `ConfirmForecastsAsOf` moves
there from `FeatureRepository` unchanged. The round loads the item rows through Work Items' `FeaturesWorkedOnBy`
(now without forecasts), loads the `ItemForecast`s tracked through the store, replaces them, and saves with one
`SaveChanges` on the same scoped context, at the same point as today (`ForecastService.cs:120-121`, after
`TryMarkRunning`). The two events fire where they fire today. Reason: same transaction boundary, same events.

**D5 — The refresh stops loading forecasts.** `FeatureWithReferenceId` (the refresh path, `WorkItemService` 954,
1255, 1402, 1445) loads the Feature without forecast rows once the navigation goes. Removing an item then leaves its
forecast rows to the database cascade (FK unchanged) instead of EF deleting tracked rows by id. Effect, checked in the
model below: the refresh no longer fails on rows the round replaced under it.

**D6 — Readers move through the port.** API: `FeatureDto`, `FeatureListDto`, `DeliveryWithLikelihoodDto` take the
`ItemForecast` as a constructor argument; `FeatureForecastWindow.EndFor` takes `ItemForecast`s; the 7 controllers ask
the port once per request, batched. This is pure mapping, in line with S12c. Promises: `Delivery`,
`DeliveryCompletionForecast` and `DeliveryMetricValuesProjector` get the forecasts as an argument
(`IReadOnlyDictionary<int, ItemForecast>`); the two handlers, `PortfolioUpdater` and `DeliveriesController` ask the
port. This is the seam #6785 (S08-F4, Delivery by Feature ids) builds on. Forecasting: `WriteBackTriggerService` asks
the port; `ForecastService`'s manual answer builds an `ItemForecast` in memory.

**D7 — Navigations S13 removes, and what is left for S10 #6384.**

| Navigation | Who | Why |
|---|---|---|
| `Feature.Forecasts`, `Feature.StartForecasts` | S13 feature A | Q6, the pilot |
| `WhenForecast.Feature`, `StartForecast.Feature` | S13 feature A | Same edge, other side; rows keep `FeatureId` |
| `WhenForecast.Team`, `StartForecast.Team` | S13 feature A | The aggregate holds the leaf unit id only (Q5 lens); rows keep `TeamId`; `Feature.cs:232` already falls back to the id |
| `FeatureWork.Team`, and `Feature.Teams` computed from it | S13 feature B | Q5; loaded at all 6 include sites |
| `Portfolio.Features` | S13 feature B | Q11, loaded at `PortfolioRepository.cs:77, 123, 134-135`; `Feature.Portfolios` and the join table stay |
| `Team.WorkItems` | S10 | Q11, but loaded nowhere (no include), so not "where it touches loading" |
| `WorkItem.Team`, `Feature.Portfolios`, `Delivery.Portfolio`, `LeafCapacity.Team`, `ForecastFingerprint.Portfolio`, `DefaultSizeGuess.Portfolio`, `ConnectionMappingRecord`→connection, `*.WorkTrackingSystemConnection` (Q8) | S10 | Rule (c); not part of an S13 load change |
| `Delivery.Features` | #6785 (after S13), then S10 | Q7/F4 |

FK mapping stays: each removed navigation is re-mapped navigation-less (`HasOne<T>().WithMany().HasForeignKey(...)`)
with the same column, constraint and delete behaviour. This also answers S10's spike question 1 for these edges.
Coordination with S10: one rule per law. If S10's cross-context-navigation rule lands first, S13 removes entries from
its inline list instead of adding its own rule for that edge.

**D8 — Schema: expected none.** Removing navigations changes the model snapshot text (`WithMany("Forecasts")`,
`Navigation("Forecasts")`) but no table, column, FK or cascade. `NoPendingModelChangesTest` decides it in A5: if it
reports no pending change, no migration; if it does, one migration through `Create-Migration.ps1` with an empty
`Up`/`Down` (expand-only by definition; `ExpandOnlyMigrationGuard` checks it). Build the migration DLLs first.

**D9 — Test arrange edits.** Tests that seed forecasts through `feature.Forecasts` must seed through the store once
the navigation goes. The test builder is extended first (one seeding helper keyed by item id); arrange lines change,
assertions and expected values never do. Unit tests of the moved logic move with it to `ItemForecastTest`.

**D10 — InMemory cascade.** The EF InMemory provider applies a cascade only to tracked rows. A test that deletes a
Feature on InMemory and expects its forecasts gone moves to the relational SQLite substrate. Production uses SQLite
(foreign keys on by default in Microsoft.Data.Sqlite) and Postgres, which both cascade in the database.

## Wave: DESIGN / [REF] Formal model and claims

Model: [`design/refresh-forecast-writes.qnt`](design/refresh-forecast-writes.qnt) (Quint 0.33.1). Run from a copy in
the scratchpad, 2026-12-05. Atom-to-symbol map is in the file header.

| Claim | Checker | Result | Runtime |
|---|---|---|---|
| C1 After S13 the refresh never fails because the round replaced the forecast rows under it (`NoRefreshConflict`) | Quint | `quint run --max-samples=2000 --max-steps=8`: no violation; `quint verify --invariant=NoRefreshConflict,NoOrphanRows --max-steps=8`: `NoError`, exit 0. Mutant `NAV_LOADED = true` (the include is back): violated, trace ends `refreshConflicts: 1` | DESIGNED_NOT_BUILT |
| C2 No forecast row outlives its item; FK and cascade stay (`NoOrphanRows`) | Quint | Same runs: holds. Mutant `FK_ENFORCED = false`: violated | DESIGNED_NOT_BUILT |
| C3 Forecast reads byte-identical | none | No model for read equivalence: no shared state, no multi-step protocol, no concurrency or crash window; the risk is EF query translation, which only a relational test on the real provider observes | Pinned by A2 shape tests |
| C4 Past snapshot values read back unchanged | none | No model: S13 adds no writer of snapshot rows and no concurrent step on them; snapshots are written once by the recording handler, unchanged | Pinned by a read-back test |

Residue the model shows (exists today too): a round for an item the refresh removed mid-round is refused by the FK
(`roundRefusals`). Allowed degradation: that item's forecast is not written; the next round skips it. Forbidden: an
orphan row. Model assumption, not yet read in code: the refresh removes an item through a tracked save. The KPI 13
overlap run is the discriminator. Liveness: no liveness claim, because S13 changes no retry or scheduling step.

Executable projections in the default suite (relational SQLite, Postgres parity under `Integration/Containers`):
C1 — load an item through the refresh read in one context, replace its forecasts in a second, remove the item in the
first and save: no `DbUpdateConcurrencyException`, rows gone. C2 — delete a Feature: its forecast and histogram rows go.

## Wave: DESIGN / [REF] KPI 13 measurement plan

**Who:** the maintainer restores the database and starts the instance (`Restore-DbBackup.ps1` asks for `y` and
overwrites the live dev files). The agent then drives the timed calls and the read-only counts against it, and
records the numbers in `design/kpi13-measurements.md`. Before-run: before DELIVER starts. After-runs: in A5 and B5.

**Steps** (from recount §5):

1. In the main checkout, run `Restore-DbBackup.ps1` (the backup is not in worktrees).
2. Start with `pwsh ./Start-DevServer.ps1` and
   `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Information`. Build the migration DLLs first.
3. Record the context: database file size, number of Features, Portfolios, rows in `ForecastBase` and
   `IndividualSimulationResult` (read-only `sqlite3` on the file the API uses).
4. Rows loaded: for each call below, sum the rows of every split-query SELECT, and the rows of the forecast tables
   alone. Same Feature ids and Portfolio ids before and after.
5. Query time: 1 cold run and 9 warm runs; report the median and the maximum, and the machine load.
   - Feature load, refresh path (`FeatureWithReferenceId`, via a refresh of one Team);
   - Feature list (`ListRead`, via the Feature list endpoint);
   - Portfolio load (`GetById`, via the Portfolio endpoint);
   - Portfolio metrics (`GetFeatures()` via `PortfolioMetricsService`);
   - Delivery list (`GetByPortfolioAsync`).
6. Overlap: start a refresh and a forecast round on the same Portfolio together, 10 times. Count concurrency
   failures and retries in the log; time each write transaction. SQLite queues writes, so the claim is short,
   conflict-free writes, not parallel ones.

**Target proposal (maintainer to confirm):**

| Measure | Target |
|---|---|
| Forecast and histogram rows loaded by a Feature load (refresh path) and a Portfolio load | **0** (by construction) |
| Rows loaded by Portfolio metrics and the refresh path | baseline minus the forecast rows, nothing else changes |
| Rows loaded by the Feature list and Delivery list | equal to baseline (they still need the forecasts; now one batched read) |
| Warm median query time, refresh path and Portfolio load | at least 20 % lower; below that the hypothesis counts as disproved |
| Overlap: refresh failures caused by forecast rows | **0** of 10 runs |
| Forecast round write time | not longer than baseline beyond noise |

If the hypothesis is disproved, record it, keep feature A for modelling (it is the seam #6785 needs), and decide
feature B on modelling grounds only (question for the maintainer).

## Wave: DESIGN / [REF] Guardrails

- Forecast results byte-identical: same rows read for each reader (D3), same logic (D2 moves, it does not edit).
- API routes, DTO shapes, responses and E2E unchanged.
- FKs and cascades unchanged (D7, D8). Deleting a Feature still deletes its forecasts; a Team delete still cascades
  start rows and nulls when-rows.
- Any schema change expand-only via `Create-Migration.ps1` (D8).
- Snapshot values unchanged: `DeliveryMetricSnapshot` and the four Flow metrics snapshots keep their values; no
  snapshot row gains a reference. Only how *today's* value is computed moves to the port.
- Events unchanged: `PortfolioForecastsUpdated` and `ForecastRoundFinished`, after the commit, same order.
- Mutation score held in the touched area.

## Wave: DESIGN / [REF] Slices

Two nwdes features, because the work is more than 5 slices. Feature A is releasable alone. Feature B starts after
A's after-run and the maintainer's go (question below). Each slice: one move commit (`refactor(forecasting): move …`)
where code moves, then one edit commit. Each ratchet lands in the same slice, as an inline file list compared both ways.

### nwdes feature A — `story-6395-s13a-forecast-of-an-item`

| Slice | Delivers | Ratchet (Architecture/) | Commits |
|---|---|---|---|
| A1 | `ItemForecast` holds the forecast logic; Feature's forecast members become one-line delegates to it | NEW `ForecastLogicLivesInForecastingArchUnitTest`: only `ItemForecast` builds `AggregatedWhenForecast`; list `[Feature]` | move: logic and its unit tests to `ItemForecast`/`ItemForecastTest`; edit: delegates |
| A2 | `IItemForecastReader`, `IItemForecastStore` and `ItemForecastStore` beside the navigation; shape tests | NEW `ForecastRowsAreReadThroughTheForecastStoreArchUnitTest`: types that name the forecast row sets or include them; list `[FeatureRepository, PortfolioRepository, DeliveryRepository, ItemForecastStore]` | edit only |
| A3 | API readers (3 DTOs, `FeatureForecastWindow`, 7 controllers) ask the port | NEW `ReadersAskForTheForecastOfAnItemArchUnitTest`: production types using Feature's forecast members; list of today's ≈19 files, API entries removed | edit; delegates with no reader left are removed |
| A4 | Promises, Work Items and write-back readers ask the port; the round writes through the store; `ConfirmForecastsAsOf` moves | same rule, list empty; A2's list loses nothing yet | move: `ConfirmForecastsAsOf`; edit: callers |
| A5 | Navigations and includes removed (D7, feature A rows); delegates gone; after-run; ADR and ARCHITECTURE.md | NEW `ItemsHoldNoForecastArchUnitTest`: Feature names no forecast type, forecast rows no `Feature`/`Team` navigation (empty lists); A2's list shrinks to `[ItemForecastStore]` | edit; migration only if D8 says so |

A5 is the riskiest (test arrange churn, D9). If the crafter's estimate at DELIVER is over a day, the arrange move
through the seeding helper goes first as its own slice, and A5 becomes B1's first entry (say so and repost the table).

### nwdes feature B — `story-6395-s13b-units-by-id-in-loads` (after A, maintainer go)

| Slice | Delivers | Ratchet |
|---|---|---|
| B1 | Readers of `FeatureWork.Team` and `Feature.Teams` use the leaf unit id; names through `IUnitReader` | NEW `FeatureWorkHoldsTheLeafUnitIdArchUnitTest`: users of `FeatureWork.Team`; list shrinks to empty |
| B2 | `FeatureWork.Team` removed; `FeatureWork → Team` includes dropped at 6 sites | same rule: no navigation (empty) |
| B3 | Readers of `Portfolio.Features` ask Work Items' `FeaturesOfPortfolio`; Portfolio's own rules over its Features move to Work Items | NEW `UnitsDoNotNavigateToTheirItemsArchUnitTest`: list `[Portfolio.Features, Team.WorkItems]` |
| B4 | `Portfolio.Features` removed (one-sided many-to-many, join table unchanged); includes dropped | list `[Team.WorkItems]`, left for S10 |
| B5 | After-run for B; KPI 13 updated; catalogue entries closed | — |

B is sized from today's counts (25 files on `Feature.Teams`, 26 on `.Features`); its DESIGN re-checks the sizes
before its first slice.

## Wave: DESIGN / [REF] Behaviour-free oracle plan (DISTILL inside DELIVER)

Stay green **unmodified** (assertions and expected values), apart from tests that move with their code and D9 arrange edits:

- API response and DTO tests: `API/DTO/FeatureDto*`, `DeliveryUnknownForecastDtoTest`, `FeatureDtoStartForecastTest`,
  the 10 API/Integration files on forecasts.
- Relational readers: `FeatureGraphReaderRelationalTest`, `ForecastGatherReaderRelationalTest`,
  `FeatureListReaderRelationalTest`, `PortfolioCatalogueReaderRelationalTest`, `ForecastConfirmationRepositoryRelationalTest`,
  `FeaturesWithReferenceIdsRelationalTest`.
- Postgres parity: `FeatureListParityOnPostgresTests`, `TeamMetricsReadsParityOnBothProvidersTests`,
  `PortfolioMetricsReadsParityOnBothProvidersTests`, `LighterRoundsOnPostgresTests`.
- `ForecastServiceTest`, `DeliveryCompletionForecastTest`, the event-order pin `DomainEventHandlerOrderPinTest`,
  `NoPendingModelChangesTest`, the E2E suite, the `@screenshot` tests.

New tests that pin the boundary (driving the application-service port per the test-writing skill; no nWave tags):

- A2: per `ForecastParts` value, on the same seeded rows, the port returns exactly the rows the old include returned
  (SQLite; Postgres parity in `Integration/Containers`).
- A4/A5: C1 and C2 projections (above); a seeded `DeliveryMetricSnapshot` and Flow metrics snapshot read back unchanged
  after a round and a refresh.
- A5: a Feature load on the refresh path and a Portfolio load issue no SELECT on the forecast tables (EF command
  log in a relational test). This is the AC "no forecast rows loaded unless a reader asks".
- The ratchet rules above, each with its inline list.

Substrate: NUnit 4.6, relational SQLite fixtures, `Integration/Containers` for Postgres (one shared Postgres),
ArchUnitNET in `Lighthouse.Backend.Tests/Architecture`. Fast loop: `Lighthouse.Backend/Test-Fast.ps1` plus the slice's
oracle. Budgets: the test-writing skill's; no feature derogation, because no infrastructure-only test is added.
Mutation: Stryker.NET per slice, last, on frozen code, on `ItemForecast`, `ItemForecastStore` and the moved readers.

## Wave: DESIGN / [REF] Architecture summary for the maintainer

**Before:** Work Items' Feature owns its forecasts. Every Feature load drags them in, and the refresh holds them.

```
 API / ForecastUpdater / Refresh
          |
   FeatureRepository --Include--> Feature --Forecasts/StartForecasts--> forecast rows + histograms
   PortfolioRepository / DeliveryRepository --Include--> Features --> forecast rows + histograms
          (forecast logic lives on Feature)
```

**After (feature A):** Forecasting owns the forecast of an item. Readers who need it ask for it by item id.

```
 API controllers --(item ids)--> IItemForecastReader [Forecasting Contracts, NEW]
 Promises handlers ------------/          |
 ForecastService --> IItemForecastStore [NEW] --> ItemForecastStore [Adapters/Persistence, NEW] --> forecast rows
 Refresh, Flow metrics --> FeatureRepository --> Feature (no forecasts)
                           ItemForecast [Forecasting Domain, NEW]: completion, start, likelihood, replace
```

| Part | Change |
|---|---|
| Driving adapters | Feature, Delivery and metrics controllers: MODIFIED (ask the port). `ForecastUpdater`: UNCHANGED. Refresh entry: UNCHANGED |
| Application services and ports | `IItemForecastReader`, `IItemForecastStore`: NEW. `ForecastService`, Promises handlers, `DeliveryMetricValuesProjector`, `WriteBackTriggerService`: MODIFIED. `WorkItemService`: UNCHANGED code, lighter load |
| Domain | `ItemForecast`: NEW. `Feature`: MODIFIED (loses forecasts). `Delivery`, `DeliveryCompletionForecast`: MODIFIED (forecasts as argument). `WhenForecast`, `StartForecast`: MODIFIED (no navigations). `AggregatedWhenForecast`, Monte Carlo: UNCHANGED |
| Driven adapters | `ItemForecastStore`: NEW. `FeatureRepository`, `PortfolioRepository`, `DeliveryRepository`: MODIFIED (includes go). `LighthouseAppContext`: MODIFIED mapping, same FKs. Trackers: UNCHANGED. No new external call |

Feature B then turns `FeatureWork → Team` into a unit id and drops `Portfolio → Features`.

**Patterns weighed:**

| Pattern | Verdict | Why |
|---|---|---|
| Separate aggregate keyed by item id | Chosen | Q6; the rows already have their own tables |
| Repository per aggregate, role ports (ADR-290) | Chosen | Each context reads its own rows through its owner |
| Batched read by ids | Chosen | One query per request, no N+1 |
| Closed `ForecastParts` choice mirroring today's shapes | Chosen | Byte-identical by construction; merge later only with proof |
| Unit of work: one `SaveChanges` in the round | Chosen | Same transaction boundary and event timing as today |
| Domain events | Kept as is | Both events already exist and stay after the commit |
| Keep the navigation, drop the `Include` | Rejected | A forgotten reader silently sees an empty list (Risk 6) |
| Lazy-loading proxies or explicit `Entry().Collection().Load()` | Rejected | Hidden I/O and N+1; Work Items still names Forecasting types |
| EF owned types or table splitting | Rejected | Owned data still loads with its owner |
| Forecast as a JSON column or a denormalised read model | Rejected | Schema change and a second copy of the facts |
| Concurrency token on forecast rows | Rejected | Not needed; the conflict goes away by not loading the rows (C1) |
| Moving the row entity files to `Modules/Forecasting` now | Deferred | A pure move for S04b; not needed for the boundary |

## Wave: DEVOPS

- Platform risk: none material. No deployment, topology, configuration or schema change (at most an empty,
  snapshot-only migration, D8); single store and single binary unchanged.
- Usage-data event: N/A, because S13 is behaviour-free; nothing a user does changes, so no event can show use.

## Open questions for the maintainer

1. KPI 13 targets: confirm the table above (0 forecast rows on the Feature and Portfolio loads; ≥ 20 % lower warm
   median on the refresh path and the Portfolio load; 0 refresh failures in 10 overlap runs).
2. Feature B: run it regardless of the measured payoff (Q5 and Q11 are decided modelling moves that S13 owns), or
   only if feature A proves the payoff? Recommendation: run it regardless, but re-size it at its own start.
3. Baseline run: when can you restore the backup and start the instance, so the before-numbers exist before A5?

## Maintainer decisions at the DESIGN hold (2026-12-05)

- KPI 13 targets agreed: 0 forecast rows on a Feature load and a Portfolio load; warm median at least 20 % lower on the
  refresh path and the Portfolio load; 0 refresh failures in 10 parallel refresh and forecast runs.
- Feature B runs whatever the measured payoff (it carries S08's Q5 and Q11); sizes re-checked when it starts.
- Order across Stories: S10 #6384 slice A1 (pin both join tables) runs before B4 (removes `Portfolio.Features`), because
  EF names the join columns after the navigations; otherwise B4 renames a column.
- Open: when the maintainer restores the backup and starts the dev instance for the before-measurement (needed before
  DELIVER starts).
- DESIGN and DEVOPS closed. DELIVER opens with the rigor profile per slice.

## Maintainer decisions at the start of DELIVER (2026-12-05)

- Rigor profile per slice: `thorough` (crafter and acceptance designer `opus`, reviewers `sonnet`) for A4, A5, B2
  and B4, the slices that change the EF mapping or remove navigations. `standard` (`sonnet`, reviewers `haiku`) for
  A1, A2, A3, B1, B3 and B5.
- AFK chain: S13 A → S10 A → S13 B → S10 B, then hold before the S08 follow-ups (#6781–#6788 have no DESIGN yet).
- Slice wrap-up: refactor, review and mutation per slice. Each slice is pushed on its own and CI is watched.
- No 5-minute review window: the work is behaviour-free, so no UI sketch and no review window.
- KPI 13 before-measurement taken on the restored dev database, after a full refresh: `design/kpi13-measurements.md`.

## Host decisions during DELIVER (AFK, engineering)

- A1 ratchet list (2026-12-05): the IL shows a second builder of `AggregatedWhenForecast`, `DeliveryCompletionForecast.Build`,
  which combines the forecasts of several items into one Delivery completion. It is a legitimate builder, not Feature
  logic, so it stays on the list for good: the list is `[Feature, DeliveryCompletionForecast]`, and only `Feature` leaves
  it (A5).
- Placement of `ItemForecast` (2026-12-05, after two blocked crafts): the shared kernel (`Models`) may not depend on a
  module, and a context's Contracts may not reach its Domain. Readers in Models (`Feature`, `Delivery`,
  `DeliveryCompletionForecast`) and the port in Forecasting's Contracts both need the type. So `ItemForecast` lives in
  `Models/Forecast` beside its row types for now, catalogued as owned by Forecasting, and moves to `Modules/Forecasting/
  Domain` with the row entity files later. No rule list is loosened; the temporary Feature-to-module edge S1 added is
  removed again in A2.
- Tests move down (maintainer, 2026-12-05, for the rest of Epic 6511): from S13 A4 on, and in S10 A, S13 B and S10 B, a
  slice that touches a test class checking forecast values or forecast loading through a host or a seeded graph moves
  those rows down to the forecast port (a fake `IItemForecastReader`) or to unit level, in a separate `test(...)`
  commit. A1 to A3 need no catch-up: of the 28 test classes they touched, none is on `HostUsersStillToMove`, and A1
  already moved the forecast rules to `ItemForecastTest`. The one database-backed class A3 touched,
  `DeliveryJointForecastIntegrationTest`, is A4's first candidate, because A4 changes the delivery readers it covers.
- Load guard for the routes A3 moves to the forecast port (2026-12-05, host): A3's full gate showed the moved routes
  read every forecast row twice (their repository read still included the forecast navigations, and the port read
  them again; the store also loaded each histogram twice, fixed in `56c1df868`). Design decision D11: the existing
  reads keep their includes until A5; the moved routes call new reads without forecasts. A3 gained
  `MovedRoutesLoadForecastRowsOnceScenarios` (forecast rows read once per route family). DeliverySources' preview is
  not covered: the test harness has no fake delivery-source provider, and building one is more than the guard is
  worth for a route that reads the same Features as DeliveryRules. Accepted as covered by D11's rule and review only.

## Resume here (S13 B, hold of 2026-12-07)

S13 feature B (`docs/feature/story-6395-s13b-units-by-id-in-loads/`) holds after S3; nothing of it is pushed (push is
per feature, after S5 and the feature gates). Everything is committed on `main` locally.

Done, each with refactor and an accepted slice review:

- **S1** Feature work names its unit by id; unit names come from one batched read per request.
- **S2** `FeatureWork.Team`, `Feature.Teams` and `Portfolio.Teams` removed; schema unchanged.
- **S3** Every reader of `Portfolio.Features` goes through Work Items. Full filtered run at `8d9611dfa`: 17977 passed,
  0 failed; the only later change is a test in `ForecastUpdaterTest`.

Next, in order:

1. **S4** removes `Portfolio.Features`, its mapping and `Portfolio.UpdateFeatures` (join table unchanged; thorough:
   opus crafter, sonnet reviewers). Before its oracle, the architect applies the removal for real in a scratch worktree,
   builds, and runs `Test-Fast.ps1` **and the full filtered `dotnet test`** there, then declares every failing file.
2. **S5** KPI 13 after-run on a fresh copy of `/storage/repos/Lighthouse-kpi13-baseline/` (standard).
3. Feature gates: narrow mutation run on the lasting-logic files, whole-candidate review (sonnet), EXAMINE (sonnet),
   finalize checklist, pre-push gates, push, `/clean-ci`.
4. Then S10 feature B (Story 6384), which closes the Story.

Lessons from S1–S3 (apply them to S4):

- A scratch compile with `[Obsolete]` under-declares a slice; apply the real change and run the tests in scratch.
- **Run the full filtered `dotnet test` before a slice closes.** Test-Fast was green for S3 while 63 host-started
  tests failed: an identity clash when a Delivery was created, and a Portfolio built twice on its own page.
- Writers read the Portfolio's Features tracked (`IFeatureRepository.EveryFeatureOfPortfolio`); views and counts read
  them untracked (`IFeatureListReader`). An untracked Feature attached to a tracked graph fails on save.
- Without a navigation, EF no longer fills a foreign key from an unsaved principal: tests save the Team first.
- The S1–S3 crafters ran out of turns often; give each a progress note and continue with a fresh crafter.

Open notes (not findings): the batched `FeaturesOfPortfolios` read has no one-query row (the reader test class has no
query-count helper); `WorkItemService.HeldBy` queries once per call, up to four times per refresh.
