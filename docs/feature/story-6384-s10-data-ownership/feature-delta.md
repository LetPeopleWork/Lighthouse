# Feature: story-6384-s10-data-ownership

Story #6384 · S10 Data ownership per context (logical only) · Epic #6511 (Aggregates and data ownership)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-28-s10-data-ownership.md`](../epic-6264-modular-monolith/slices/slice-28-s10-data-ownership.md)
- Aggregates (hard dependency): [`story-6381-s08-aggregates-and-invariants/design/session-decisions.md`](../story-6381-s08-aggregates-and-invariants/design/session-decisions.md), ADR-291 (being written)
- Sibling: [`story-6395-s13-aggregate-boundaries-in-persistence/`](../story-6395-s13-aggregate-boundaries-in-persistence/) (before or alongside)
- ADRs: [ADR-270](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md),
  [ADR-290](../../product/architecture/adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md),
  [ADR-268](../../product/architecture/adr-268-a-ratchet-guard-lists-its-offenders-by-name-in-both-directions-and-only-ever-shrinks.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-13, D-6264-14, D-6264-16); waves start at DESIGN.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (S08 ==> S10; S13 before or alongside) · How to pick up a Story · Stories → S10, S13 ·
  Cross-Cutting Impact Checklist · Outcome KPIs + guardrails · Wave Decisions D-6264-13 (logical ownership only,
  FKs and cascades stay), D-6264-14 (S13), D-6264-16 (eleven contexts) · Risks 3 (migration assemblies: spike
  first), 4 (baseline drift), 6 (lazy-load trap).
- S08 decisions: Q4 (transitions and blocked spells append-only by item id), Q5 (`FeatureWork` holds the unit id;
  S13), Q6 (Forecast aggregate by item id; S13), Q7 (Delivery holds Feature ids; after S13), Q8 (units refer to the
  connection by id; additional-field and write-back tables: target owner Organisation set-up, moves with Epic 6349),
  Q11 (`Team.WorkItems` / `Portfolio.Features` go; S13 where loading, S10 otherwise), Round 6, the snapshot
  guardrail, the 6455/6349 lens (owners and boundaries named by role, level-neutral).
- ADR-270: logical ownership; downstream contexts own what they calculate in extension tables keyed by id
  (`LeafCapacity` and `ForecastFingerprint` are the precedents). ADR-290: persistence by role, `IRepository<T>`
  only in persistence adapters. ADR-268: ratchet lists name offenders, fail both ways, only shrink.
- CLAUDE.md: EF migrations only through `Create-Migration.ps1`, expand-only; migration DLLs are `HintPath`
  references, so build the migration projects first.

## Wave: DESIGN / [REF] DoR re-run (2026-12-05)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | 6 tables written by two contexts and 14 cross-context navigation pairs, no rule that names them (recount §2-§4). |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real offenders with file and line in the recount. |
| 4 UAT | PASS | Five AC in the brief; each checkable by an architecture test or by existing tests staying green. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS by slicing | Size L. Cut below into ≤ 1-day slices over two nwdes features. |
| 7 Technical notes and cross-cutting | PASS | Re-answered below. |
| 8 Dependencies | PASS | Hard: all S03* Done (Epic 6510 Released). Hard: S08, DESIGN done 2026-12-05; ADR-291 being written. The owner of each aggregate is decided in `session-decisions.md`, which is enough to start; slice S10-2 cites ADR-291 once it lands. Soft: S13, handled by a shared baseline (below). |
| 9 Outcome KPIs | PASS | KPI 12 (mutation score held); Epic DoD "ownership per table documented and enforced". |

## Wave: DESIGN / [REF] Baseline re-count

Full recount: [`design/baseline-recount.md`](design/baseline-recount.md) (2026-12-05, HEAD b354940a4). Spot-checked
here against `LighthouseAppContext.cs` and the Sqlite model snapshot.

| Brief says | Today |
|---|---|
| 33 `DbSet`s | **45** `DbSet`s, plus 8 entity tables with no `DbSet` and 2 join tables (`FeaturePortfolio`, `DeliveryFeature`) |
| "Many tables written by two contexts" would disprove | **6** of 45 with a real second-context writer (Teams, Portfolios, Features, OAuthCredentials, WorkItemBlockedTransitions, FeatureBlockedTransitions), plus `TeamRepository.Remove` deleting `FeatureWork` rows. Not "many". Hypothesis holds. |
| Cross-context navigation, e.g. Feature→Forecasts | **14** mapped pairs, 2 unmapped computed (`Feature.Teams`, `Portfolio.Teams`); Feature→Forecasts still there (S13 not started) |
| Rule exists for owner-only writes | None general. Per-table single-writer or port rules cover about 15 of 45 tables. The cross-context rule exempts the `Models` kernel, where most entities live. |
| Two migration assemblies | Still two: Sqlite 165 migrations, Postgres 137. `Lighthouse.Backend/Migrations/` (the `HintPath` folder) is absent in this worktree. |
| ARCHITECTURE.md §8 | Exists ("Persistence", line 344); has no ownership table. |

## Wave: DESIGN / [REF] Cross-cutting re-check

- RBAC: N/A for behaviour. Access tables are owned by Access; writes stay behind `IRbacAdministrationService`. The
  rules only read compiled code and the EF model.
- Lighthouse-Clients (CLI, MCP): N/A, because no route, DTO shape or response changes.
- Website: N/A, because nothing a user sees changes.
- Usage-data event: N/A (see DEVOPS).
- UI sketches, loading and failure looks: N/A, because no screen changes.
- Terminology: owners are ADR-270 context names; aggregates named by role (unit, leaf unit, item, forecast of an
  item) per the S08 lens.
- Context map (ADR-270): no new context, edge, concept or domain event. ADR-270 gains one line pointing at the §8
  ownership table as the per-table form of its "Owns" column. ARCHITECTURE.md §4 unchanged; §8 gains the table.
- Continuous-improvement backlog: S10 is itself an Epic 6511 item; nothing else listed for this code.

## Checklist (ticked through DELIVER)

Improvement-work rules:

- [ ] Behaviour-free: routes, DTO shapes, responses, UI pixels and topologies unchanged; existing API, E2E and
      response tests green unmodified, apart from tests that move with their code.
- [ ] Ratchet in the same change, inline file-list baselines, never loosened.
- [ ] Moves separate from edits.
- [ ] Every brief number re-counted at pick-up (above).
- [ ] Mutation last, on frozen code; the touched area's score does not drop.
- [ ] ARCHITECTURE.md and changed ADRs updated in the same change.
- [ ] No user-facing release notes.

Epic per-Story checklist:

- [ ] One context at a time.
- [ ] Terminology follows ADR-270's glossary and the seeded default terms.
- [ ] Cross-cutting re-check answered with no silent N/A (above).
- [ ] Database FKs and cascades unchanged; single store; snapshot values unchanged.

## Wave: DESIGN / Spike: does rule (c) need navigations removed, and does that touch the schema?

**Answer from reading the code (nothing run).**

1. **Rule (c) does not need any navigation removed to be enforced.** The rule lists today's offenders inline
   (ADR-268) and fails on a new one. Removing a navigation is how the list shrinks, not a precondition.
2. **Hiding a navigation does not satisfy the rule.** A private or field-backed navigation is still in the EF model
   and still lets the entity's own methods follow it (for example `Feature.TeamsWithoutForecast` reads
   `FeatureWork.Team`). The rule reads the EF model, so hidden navigations count.
3. **Removing a reference or collection navigation changes no schema** when the FK has its own property. Every
   cross-context edge in the recount has one (`WorkItem.TeamId`, `FeatureWork.TeamId`, `Delivery.PortfolioId`,
   `LeafCapacity.TeamId`, `ForecastFingerprint.PortfolioId`, `DefaultSizeGuess.PortfolioId`,
   `WorkTrackingSystemConnectionId`, the forecast `FeatureId`/`TeamId`). The id-only form is already in use:
   `ConnectionMappingRecord` maps `HasOne<WorkTrackingSystemConnection>().WithMany().HasForeignKey(...)` with no
   navigation. The mapping line keeps the FK, column, index and delete behaviour; only the navigation argument goes.
4. **The many-to-many join is the trap.** Join columns are named by convention from the navigations. The snapshot
   shows it: `DeliveryFeature` has `DeliveryId` (no navigation from Feature, so the type name) and `FeaturesId`
   (named after `Delivery.Features`). `FeaturePortfolio` has `FeaturesId` and `PortfoliosId`, named after
   `Portfolio.Features` and `Feature.Portfolios`. Removing `Portfolio.Features` (Q11) would rename `FeaturesId` to
   `FeatureId`: a rename, which is not expand-only and is forbidden. **Remedy: pin both join tables explicitly
   (`UsingEntity` with today's table, column, key and delete behaviour) before any skip navigation goes.** The pin
   changes no schema.
5. **The migration assemblies are not touched.** No migration is generated for a navigation-only change. The model
   snapshots keep stale navigation names (`b.Navigation("WorkItems")`, `WithMany("WorkItems")`); EF compares the
   relational model, not navigation names, so this is harmless and the next real migration rewrites the snapshot
   text. Generating an empty migration to tidy the snapshot is rejected: it is noise in two assemblies.
6. **`HintPath` matters only for running the check.** `NoPendingModelChangesTest` loads both migration assemblies by
   name. In a fresh worktree build `Lighthouse.Migrations.Sqlite` and `.Postgres` first, or the test answers about
   a missing assembly, not about the model.

**Two counterexamples found while reading, so not every navigation is a cheap removal:**

- **Insert-time FK fix-up.** `LeafCapacity.CreateForNewTeam(Team team, ...)` sets `Team = team` on an unsaved
  Team, so EF fills `TeamId` when both rows are saved together. Removing the navigation needs the Team saved first
  inside the same transaction. It stays on the baseline until a slice shows the unit lifecycle's save order.
- **Tracked-count reader.** `TeamUpdater.cs:73, 86` logs `team.WorkItems.Count`, which counts the items tracked in
  that scope, not the items stored. On the skip path the two can differ. Removing `Team.WorkItems` must keep the
  logged number; a characterisation test comes first.
  **Done in S10-5 (2026-12-06):** the count now comes from the Work Items port `ITrackedWorkItemCount`, whose
  persistence adapter counts the Work Items of the Team that the refresh's own context tracks (added, unchanged,
  modified and removed-but-not-saved), which is what EF's relationship fix-up put into `Team.WorkItems`. The
  characterisation oracle passed before and after the edit. `Team.WorkItems` is gone; the mapping now runs from the
  Work Item side, with the same foreign key and delete behaviour, and `NoPendingModelChangesTest` stays green on both
  providers. With it gone no kept Models type references `WorkItem`, so the kernel catalogue's WorkItem row lost
  `HeldBy`.
- **`DefaultSizeGuess.Portfolio` stays.** `DefaultSizeGuessStore.StageForNewPortfolio` keys the guess through the
  unsaved Portfolio, so EF fills `PortfolioId` in the save that creates the Portfolio. It stays on the rule (c)
  baseline until a slice changes that save order.
- **Rule (c) baseline re-measured after S10-5: 11 entries** (12 before; S13 feature A had already removed the forecast
  navigations). The two-way check in `NoNavigationIntoAnotherContextsEntityArchUnitTest` passes with that list.

**What still needs a run (slice S10-1):**

| # | Question | Check | Result |
|---|---|---|---|
| R1 | A navigation-only removal leaves both providers' relational model equal to its snapshot | `NoPendingModelChangesTest` (both providers) green, unmodified, after removing `ForecastFingerprint.Portfolio` | **Yes** (S10-1, 2026-12-06): both providers green, no migration, snapshots untouched. Measured in one run together with R2's pin; each edit was not run alone. |
| R2 | The explicit `UsingEntity` pin of `FeaturePortfolio` and `DeliveryFeature` equals today's schema | same test, after the pin | **Yes** (S10-1, 2026-12-06): both providers green with `UsingEntity` stating today's table, columns, key, index and cascade. The check can fail: renaming the pinned `DeliveryFeature` table turned both provider rows red, then restored. |
| R3 | Start-up `Migrate()` accepts the model (same `HasPendingModelChanges` comparison) | the existing migration container tests and one dev start | **Yes for the tests** (S10-1, 2026-12-06): the filtered full `dotnet test` (container migration tests on Postgres with Docker, host start-ups on SQLite) passed 17910, failed 0, skipped 2. The dev start: **yes** (finalize, 2026-12-06, after S10-5): `Start-DevServer.ps1` on the dev database logged "Migrating Database", then "Application started" on :5169, with no error; `GET /api/latest/teams` answered 200. |

`ForecastFingerprint.Portfolio` is the spike's navigation because its only reader is the mapping line, and its row
is inserted by raw SQL with the id (`ForecastInputFingerprintStore.cs`), so no fix-up depends on it. If R1 or R2
fails, the hypothesis's own exit applies: stop at (a) + (b), keep rule (c) as a list with no removals, and record why.

## Wave: DESIGN / Ownership table

**Where:** ARCHITECTURE.md §8 "Persistence", a new sub-section "Who owns each table", after the bullet on the small
tables. The authority the rules read is one test-side catalogue, `Architecture/DataOwnership/TableOwnership.cs`
(entity type → owning context → aggregate). §8 is its human view; when they disagree, the code is right and §8 is
fixed in the same change. No test reads the prose.

**Columns:** Table (DbSet or mapped name) · Entity · Owning context · Aggregate (S08) · Writers today · Target note.

Owners below follow S08's aggregates. The writers column is the recount's; only exceptions are spelled out.

| Context | Tables (DbSet unless marked) | Aggregate (S08) |
|---|---|---|
| Organisation set-up | `Teams`, `Portfolios` | unit roots (Q1: two roots until Epic 6455) |
| | `AppSettings`, `OptionalFeatures`, `TerminologyEntries` | single-row settings roots |
| | `BlackoutPeriods`, `RecurringBlackoutRules` | own roots (F7) |
| | `OrganisationStructures`, `Levels`, `UnitTypeLossNotices`, `UpgradeNoteDismissals` | organisation structure |
| | `ConnectionMappings`, `ConnectionLevelMappings` | read/write configuration per connection and level (Q8) |
| Tracker integration | `WorkTrackingSystemConnections`, `WorkTrackingSystemConnectionOption` (no DbSet) | Connection (Q8) |
| | `AdditionalFieldDefinition`, `WriteBackMappingDefinition` (no DbSet) | Connection today. **Target: Organisation set-up, moves with Epic 6349** (Q8) |
| | `OAuthCredentials`, `ConnectionHealthVerdicts` | own roots keyed by connection id (Q8) |
| Work Items | `Features`, `FeatureWork` (no DbSet), `FeatureDependencyReference` (no DbSet), join `FeaturePortfolio` | item (Q5; the item points at its units, Q11) |
| | `WorkItems` | item |
| | `WorkItemStateTransitions`, `FeatureStateTransitions`, `WorkItemBlockedTransitions`, `FeatureBlockedTransitions` | append-only records by item id (Q4) |
| | `RefreshLogs`, `DefaultSizeGuess` (no DbSet) | own records |
| Forecasting | `ForecastBase` (`WhenForecast`, `StartForecast`), `IndividualSimulationResult` (no DbSets) | forecast of an item (Q6; S13) |
| | `LeafCapacities`, `ForecastFingerprints` | single-row roots keyed by unit id (Round 6) |
| Promises | `Deliveries`, join `DeliveryFeature` | Delivery (holds Feature ids, Q7) |
| | `DeliveryClosureRecords`, `DeliveryNotes` | records keyed by Delivery id |
| | `DeliveryMetricSnapshots` | append-only value rows (snapshot guardrail) |
| Flow metrics | `BlockedCountSnapshots`, `PercentilesOverTimeSnapshots`, `ProcessBehaviorSnapshots`, `WithinSleSnapshots` | append-only read models (Round 6) |
| Access | `UserProfiles`+`UserPermissions`, `ApiKeys`+`ApiKeyPermissions`, `RbacGroupMappings`, `EveryoneSignedInSettings` | Q10 |
| | `EmbedSessionTokens` | record keyed by API key id (not named by S08; proposed) |
| Licensing | `LicenseInformation` | single-row root |
| Refinement | `SizingLogEntries` | append-only by unit id |
| Reports | `Reports`, `ReportNotes` | Report; note by report id |
| Platform lane (no context) | `UsageDataConsents` | none; composition-root infrastructure |

45 DbSets, 10 entity tables without a DbSet, 2 joins: every one has exactly one owner. The completeness test enumerates
the EF model's entity types (its own enumerator, not a name list) and fails both ways: a mapped type with no owner, or
an owner entry with no mapped type. An entity that already lives in `Modules/<C>/Domain` must have owner C.

**Cross-context writers and their resolution** (domain events where order and atomicity allow; otherwise a named
command on the owner's port, so the owner's code does the write):

| # | Table (owner) | Second writer | Resolution |
|---|---|---|---|
| W1 | `Features.ManualRank` (Work Items) | Org set-up `FeatureRankingService.cs:111` `ExecuteUpdate` | Named command port in Work Items' Contracts (set manual ranks). An event is rejected: the ranking request reads its own write in the same request. Slice S10-6. |
| W2 | `FeatureWork` (Work Items) | Org set-up `TeamRepository.Remove` deletes the rows | Work Items reacts to the unit-deleted event; the FK cascade stays as the database's guarantee. Slice S10-7 if the event exists for Teams, else baseline with a follow-up. |
| W3 | `WorkItemBlockedTransitions`, `FeatureBlockedTransitions` (Work Items) | Flow metrics `DemoBlockedHistoryBackfillHandler` | Named Work Items port for the demo backfill. An event split is rejected: the same handler then writes snapshots that read those transitions, so the order must hold. Slice S10-7. |
| W4 | `Teams.FetchFingerprint` (Org set-up) | Work Items `WorkItemService.cs:120` sets it and saves through `IUnitStore` | Work Items state on a unit row. Target: Work Items extension table keyed by unit id (like `LeafCapacity`). That is a schema change, so out of S10: stays on the baseline; follow-up Story proposed. |
| W5 | `Portfolios.ForecastInputFingerprint` (Org set-up) | Forecasting `ForecastInputFingerprintStore.cs:48-88` | The old home of `ForecastFingerprint`, still written beside the new table (expand phase of Epic 6474 slice 10). Retires with that contract step; stays on the baseline. |
| W6 | `OAuthCredentials` (Tracker integration) | Platform `SecretCustodyService.cs:205-211` key rotation | Platform writes inside contexts by design; already pinned by `SecretRotationWriteSurfaceTest`. On the Platform list. |

The demo loader (`DemoDataService`) and the start-up seeders also write several contexts' tables; they are the
Platform lane and go on the Platform list, one entry per type and table.

## Wave: DESIGN / Rules (b) and (c)

Both are architecture tests in `Lighthouse.Backend.Tests/Architecture/DataOwnership/`, one type per file, reading
`TableOwnership`. Repository-level enforcement is rejected: writes bypass repositories (`ExecuteUpdate` on the
context, controllers holding the `DbContext`, raw SQL), and a runtime check would cost every save and risk behaviour.

**Rule (b): only the owner writes.** Compiled IL with Mono.Cecil through `IlDependencies` (ADR-268's method; same
walk as `AccessTablesSingleReaderArchUnitTest`, lambdas and async state machines counted against their writer).

- A write of table T is a call to: a `DbSet<T>` or `Set<T>()` mutator (`Add*`, `Update*`, `Remove*`, `Attach*`);
  `ExecuteUpdate*` / `ExecuteDelete*` over `IQueryable<T>`; a write member of `IRepository<T>`; a property setter of
  T.
- The writer's context comes from its namespace `Modules.<C>`. A repository class deriving `RepositoryBase<T>` is
  T's owner's adapter. `LighthouseAppContext` itself is exempt (save preprocessing).
- Three inline lists, by type and table, compared both ways: **cross-context writers** (W1-W5 today); **Platform
  writes by design** (W6, demo loader, seeders; may only shrink); **writers not yet in a module** (API controllers
  that write, `OrphanedFeatureCleanupService`; leave as packaging continues).
- Ceiling, stated in the test's summary: raw SQL text is not parsed (the one raw insert is listed by type), and a
  method on another context's entity (for example `Feature.SetFeatureForecasts` called by Forecasting) is not seen as
  a write. S13 removes that case; rule (c) and the contracts rule cover the rest once entities move into modules.
- The existing per-table single-writer and port rules stay. They are stricter for their tables.

**Rule (c): no navigation into another context's entity.** Reads the EF model (built the way
`NoPendingModelChangesTest` builds it, no connection opened): every navigation and skip navigation whose declaring
and target entity have different owners is an offender, named `Type.Navigation`. A reflection pass adds unmapped
properties of entity types that return another context's entity (`Feature.Teams`, `Portfolio.Teams`).

- Inline baseline, today about 20 entries: `Feature.Forecasts`, `Feature.StartForecasts`, `WhenForecast.Feature`,
  `StartForecast.Feature`, `WhenForecast.Team`, `StartForecast.Team`, `FeatureWork.Team`, `Feature.Portfolios`,
  `Portfolio.Features`, `Team.WorkItems`, `WorkItem.Team`, `Team.WorkTrackingSystemConnection`,
  `Portfolio.WorkTrackingSystemConnection`, `Delivery.Portfolio`, `Delivery.Features`, `LeafCapacity.Team`,
  `ForecastFingerprint.Portfolio`, `DefaultSizeGuess.Portfolio`, `Feature.Teams`, `Portfolio.Teams`. The two-way
  check makes the exact list come out of the first RED run.
- **S13 shares this list.** S13's slices delete their entries (forecast navigations, `FeatureWork.Team`, the
  loading half of Q11) in the same change that removes them. If S13 lands first, the two-way check simply starts
  without them. Neither Story waits for the other.
- `SimulationResult` (in-memory, holds a Team and a Feature) is not an entity and not in scope; S13's forecast
  aggregate owns it.

**Interaction with the Models-kernel exemption.** `ContextContractsArchUnitTest` exempts `Models` because the kernel
is shared vocabulary, so it cannot see entity ownership. Rules (b) and (c) do not use namespaces for the owner of an
entity; they use `TableOwnership`. So kernel entities are checked by their owner, kernel to kernel included. When an
entity moves into `Modules/<C>/Domain`, the completeness test checks that its namespace agrees with its owner. The
kernel exemption itself is unchanged.

## Wave: DESIGN / Guardrails

- Database FKs and cascading deletes unchanged (a Report still goes when its unit goes; deleting a unit still deletes
  its items). Single store; Standalone with zero external dependencies; backup and restore unchanged.
- Behaviour-free: routes, DTO shapes, responses, UI and topologies unchanged.
- Snapshot values unchanged: no snapshot table gains or loses a reference; past snapshot values read back unchanged
  (existing snapshot tests green, unmodified).
- No schema change expected. Any mapping change that turns out unavoidable is expand-only through
  `Create-Migration.ps1`, passes `ExpandOnlyMigrationGuard`, and adds any new `Deliveries` column to
  `HistoricalSchemaPatch`. A rename (the join-column case) is never allowed; pin it instead.
- Migration projects are built before any test that reads the model.

## Wave: DESIGN / Slices

Two nwdes features, because the Story has more than five slices. Each slice ≤ 1 day.

**Feature A `story-6384-s10-data-ownership`** (can run before or alongside S13):

| Slice | Deliverable | Ratchet | Move / edit |
|---|---|---|---|
| S10-1 | Spike made real: both join tables pinned with `UsingEntity`; `ForecastFingerprint.Portfolio` removed (id-only mapping). R1-R3 recorded in this file. | none yet (rule (c) arrives in S10-4) | edit only |
| S10-2 | `TableOwnership` catalogue + completeness test (both ways, enumerates the EF model); §8 ownership table; ADR (number from `origin/main` at write time); one line in ADR-270. | completeness test | new files + docs |
| S10-3 | Rule (b) with its three inline lists. | rule (b) | new test files only |
| S10-4 | Rule (c) with its baseline. | rule (c) | new test files only |
| S10-5 | `Team.WorkItems` removed (Q11, the non-loading half): characterise the `TeamUpdater` logged count first, then read the count without the navigation; `DefaultSizeGuess.Portfolio` too if it has no fix-up use. | entries leave rule (c) | test-first commit, then edit |

**Feature B `story-6384-s10-data-ownership-shrink`** (after S13's navigation-removal slice, because both edit
`LighthouseAppContext.cs` and the unit loads). Re-cut at its start with the counts S10-3/4 produce.

| Slice | Deliverable | Ratchet | Move / edit |
|---|---|---|---|
| S10-6 | W1: manual rank written through a Work Items command port. | W1 leaves rule (b) | port add, then caller edit |
| S10-7 | W3 (and W2 if the unit-deleted event exists): demo blocked-history backfill and `FeatureWork` clean-up done by Work Items. | entries leave rule (b) | edit |
| S10-8 | Q8 part 1: callers in Work Items and Tracker integration read the connection through `IConnectionReader` by id. | none (list unchanged) | edit |
| S10-9 | Q8 part 2: remaining callers moved; the unit→connection navigation removed (id-only mapping). | 2 entries leave rule (c) | edit |

Q8 touches about 116 lines in 29 files (text count, noisy). Feature B's re-cut may split S10-8/9 into three. Every
caller that relied on the connection being loaded must be found first (Risk 6: a missing include gives null).

## Wave: DESIGN / Behaviour-free oracle plan

- **Port:** the developer's architecture-test run (an in-process boundary). Nearest argv, after building the
  migration projects: `dotnet build Lighthouse.Backend/Lighthouse.Migrations.Sqlite` and `.Postgres`, then
  `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Architecture.DataOwnership|FullyQualifiedName~NoPendingModelChangesTest"`.
  Use the filter: the full Architecture testhost needs about 13 GB.
- **Per rule, the oracle is the rule itself:** RED is the rule with an empty list naming today's offenders; GREEN is
  the inline list from that output. Falsifiers: planted fixture types in a made-up context (as
  `ContextContractsFixtures` does) that write another context's table or declare a navigation into it must be named;
  a listed entry that no longer offends must be named.
- **Schema:** `NoPendingModelChangesTest` (both providers) green and unmodified after every mapping edit. This is the
  checker for "no schema change".
- **Behaviour:** existing API, response-snapshot, E2E, cascade and migration tests green and unmodified; snapshot
  tests prove past values read back unchanged. S10-5 adds a characterisation test of the logged item count before
  the edit.
- **Time:** the new tests are compiled-code and model scans that share one loaded module per fixture; they fit the
  default per-test budget. No derogation, no infrastructure suite.
- **Formal models:** none. No model for rules (b) and (c): they are static facts about compiled code and EF metadata,
  with no shared state, multi-step protocol, concurrency or crash window. No model for schema equality: EF's own
  model differ (`HasPendingModelChanges`) is the checker; R1-R3 stay INDETERMINATE until S10-1 runs it.
- Jev: not used (refused in `~/.nwave/config.json`).

## Wave: DESIGN / Architecture summary for the maintainer

**Shape.** Nothing new at run time. Driving adapters, application services and driven adapters keep their behaviour.
New: one catalogue and three architecture tests. Modified (Feature A): two join mappings pinned, two navigations
removed. Feature B: one Work Items command port (rank), one Work Items backfill port, unit→connection by id.

**Before → after (what depends on what):**

```
BEFORE                                   AFTER
Org set-up --ExecuteUpdate--> Features   Org set-up --port--> Work Items --> Features
Forecasting --sets col--> Portfolios     (listed W5, retires with 6474 contract step)
Work Items --sets col--> Teams           (listed W4, follow-up: extension table)
Flow metrics --Add--> Blocked*Trans.     Flow metrics --port--> Work Items --> Blocked*Trans.
Team ----nav----> WorkItems              Team  (no nav)   WorkItem.TeamId --FK--> Team
Team/Portfolio --nav--> Connection       Team/Portfolio.ConnectionId --> IConnectionReader
Feature --nav--> Forecasts (S13)         Forecast.FeatureId --FK--> Feature (S13)
          database FKs + cascades: unchanged in both columns
```

**Patterns weighed:**

| Pattern | Verdict | Why |
|---|---|---|
| Reference by id between aggregates | chosen | S08's boundaries; already the shape of the FK-only edges. |
| Architecture-test ratchet, inline lists (ADR-268) | chosen | Names each offender; S10 and S13 shrink one list. |
| One ownership catalogue in code, §8 as its view | chosen | One authority for three tests; prose is not tested. |
| Owner's command port for a cross-context write | chosen (W1, W3) | Same transaction and order as today; the owner does the write. |
| Domain event for a cross-context write | chosen where order allows (W2); rejected for W1, W3 | Events are the default, but W1 reads its own write and W3 needs its order. |
| Hide navigations (private, field-backed) | rejected | Still in the model and still followed by entity methods. |
| Repository-level or runtime write check | rejected | Writes bypass repositories; costs every save. |
| Remove FKs / database or schema per context | rejected | D-6264-13: single store, cascades, Standalone, backup. |
| Extension table for W4/W5 now | rejected for S10 | Schema change; separate follow-up, like `LeafCapacity`. |
| Empty migration to tidy snapshots | rejected | Noise in two assemblies; the next real migration rewrites them. |

## Wave: DEVOPS

- Platform risk: low. The migration assemblies get no new migration; the only exposure is the `HintPath` build order
  for running `NoPendingModelChangesTest`, and a mapping slip, which that test and `ExpandOnlyMigrationGuard` catch.
- Usage-data event: N/A, because S10 is behaviour-free: nothing a user does changes, so no event can show use.

## Maintainer decisions at the DESIGN hold (2026-12-05)

- Two nwdes features, feature B after S13 #6395 removes its navigations: yes.
- W4 `Teams.FetchFingerprint`: stays on the rule (b) exception list; resolved by Epic 6455, which reshapes the unit
  tables (recorded as input in `docs/feature/epic-6455-deeper-hierarchies/feature-delta.md`). No separate follow-up Story.
  W5 `Portfolios.ForecastInputFingerprint`: goes with the contract step of Epic 6474.
- A new ADR for the ownership rules (number from `origin/main` when written), not folded into ADR-291.
- Order across Stories: S10 A1 (pin both join tables) runs before S13 B4 (removes `Portfolio.Features`), because EF names
  join columns after the navigations.
- DESIGN and DEVOPS closed. DELIVER opens with the rigor profile per slice.

## Maintainer decisions at the start of DELIVER (2026-12-05)

- Rigor profile per slice: `thorough` (crafter and acceptance designer `opus`, reviewers `sonnet`) for S10-1, S10-5
  and S10-9, the slices that change the EF mapping or remove navigations. `standard` (`sonnet`, reviewers `haiku`)
  for S10-2, S10-3, S10-4, S10-6, S10-7 and S10-8.
- AFK chain: S13 A → S10 A → S13 B → S10 B, then hold. Feature A runs after S13 feature A; S10-1 still lands before
  S13 B4.
- Slice wrap-up: refactor, review and mutation per slice. Each slice is pushed on its own and CI is watched.
- No 5-minute review window: the work is behaviour-free.

## Maintainer decisions during feature B (2026-12-10)

On the two questions of `design/feature-b-recut.md`:

- **M1, option a.** The navigation from a unit to its connection goes. A small "unit on its connection" value answers an
  inherited setting, and ADR-241 rule 4 is amended (in feature C). So slices B3 and B4 and feature C (C1 to C3) all run.
- **M2, fix it within this Story, no Bug.** A Feature's child items show their estimate when the Team inherits its
  estimation field from the connection. It becomes the fifth slice of feature B, before feature C. It is the Story's
  one change a user can see.
