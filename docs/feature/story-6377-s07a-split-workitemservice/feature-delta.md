# Feature: story-6377-s07a-split-workitemservice

Story #6377 · S07a Split `WorkItemService` along use cases · Epic #6508 (Thin services and controllers) · catalogue Epic #6264

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-21-s07a-split-workitemservice.md`](../epic-6264-modular-monolith/slices/slice-21-s07a-split-workitemservice.md) (with its two update sections)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)
- Why the timing: Epic #6455 (deeper hierarchies), [`feature-delta.md`](../epic-6455-deeper-hierarchies/feature-delta.md) (DD1, DD9, DD24, DD25, "Improvement items") and [`design/design.md`](../epic-6455-deeper-hierarchies/design/design.md) (sections 2, 3, 8, 15). This Story is a prerequisite of that Epic's slice A3 and comes after A2.
- Model: [`models/refresh_caches.qnt`](models/refresh_caches.qnt) (Quint, see "Claims and checkers")

DISCUSS: covered at Epic level (Wave Decisions D-6264-3 "Story catalogue, not a slice plan: DESIGN and later waves run per Story" and D-6264-4 "Carpaccio deferred to each Story's own DESIGN"; D-6264-2 and D-6264-5 for the infrastructure-only framing); waves start at DESIGN.

DESIGN run 2026-12-12 on `main` at `ab21bad53`, in a worktree, docs only. Every decision below is **RECOMMENDED** for the maintainer's DESIGN hold; none is decided. Nothing was built and no test was run; every code fact below was read from the files (no `code-fact`: it is not used on this machine, so reference counts come from `git grep` and are text matches, not binding-resolved).

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: How to pick up a Story (and its per-Story checklist, copied below because it is ticked per item), Stories S07a, S06 and S03b, Cross-Cutting Impact Checklist, Outcome KPIs (KPI 6, KPI 12), Wave Decisions, Improvement log (S03b, S06, S03c, Epic #6511 entries).
- ADR-270: Decision 3 (events for reactions, contracts for queries), "Role names instead of `*Service`", Decision 6 (layout), the Flow metrics → Work Items edge row, ratchet candidates. ADR-268 (ratchet convention: inline lists, both ways, never loosened).
- `continuous-improvement.md`: "What makes improvement work different", "Run the item's waves".
- Epic #6455 DD1, DD4, DD6, DD9, DD21, DD24, DD25, DD28 and design sections 2 (A2), 3 (A3), 8 (slices), 15 (improvement items).

## Wave: DESIGN / [REF] DoR re-run (2026-12-12)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | One class of 1,572 lines, 20 constructor parameters, one S107 suppression, runs the Team sync and the Portfolio sync, and is the single place the next Epic changes three times (A3, B-slices). |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real methods and line numbers below. |
| 4 UAT | PASS (catalogue) | Three AC in the brief, CI-observable. The acceptance designer writes the scenarios in DELIVER. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS by waiver | Brief says L; DESIGN confirms L: five slices of at most a day, one nwdes feature (at most 5 slices). |
| 7 Technical notes + cross-cutting | PASS | Answered below (RBAC, Clients, Website, usage data, sketches, terminology, context map). |
| 8 Dependencies | PASS with one correction | Soft S05a (Closed); "ideally before S03b" is moot, S03b is Delivered and `WorkItemService` already lives in `Modules/WorkItems/Application`. The timing against Epic #6455 is **unsettled**: see open question Q1. |
| 9 Outcome KPIs | PASS | KPI 6 (S107 suppressions) and KPI 12 (mutation). |

## Wave: DESIGN / [REF] Baseline re-count (2026-12-12, `main` at `ab21bad53`)

Counted with `git ls-files` / `git grep` (tracked files only), text matches.

| Measure | Brief / catalogue | Today |
|---|---|---|
| `WorkItemService.cs` lines | 1,572 (brief title in Epic #6455: "1,570") | **1,572** |
| Constructor parameters | "20+" | **exactly 20** (S107 fires above 7; no override in `.editorconfig`) |
| Public members | "refresh Work Items, sync state transitions, refresh remaining work, sync Feature state transitions" as use cases | **2 public methods** (`UpdateFeaturesForPortfolio`, `UpdateWorkItemsForTeam`) on `IWorkItemService`. The four named things are steps inside them; see the use-case table. |
| S107 suppression in Work Items | 1 | **1**, `WorkItemService.cs:22` |
| Production files carrying `disable S107` (KPI 6) | 17 (8 API + 9 others) | **19** (8 API, 11 others: Flow metrics 3, Forecasting 2, Tracker integration 4, Work Items 1, demo data 1). KPI 6 baseline drifted up by 2. |
| Flow metrics query edges | "ratcheted by name in Flow metrics' R3 and R4 lists and in Work Items' own outbound list" | **Changed.** Work Items' own outbound list `EdgesOfTheApplicationIntoFlowMetrics` is **empty** (`WorkItemsModuleBoundariesArchUnitTest.cs:153`): `IPortfolioMetricsService` is a published Flow metrics contract and a legal edge. What is still listed: `WorkItemService → FlowMetrics.Domain.PercentileCalculator` in `ContextContractsArchUnitTest.cs:59`, and `WorkItemService` in `FlowMetricsInboundApplicationArchUnitTest.cs:56` and `FlowMetricsInboundDomainAndAdaptersArchUnitTest.cs:51` (not read beyond the entry; open question Q6). |
| Other listed edges owned by the class | not in brief | `WorkItemService → TrackerIntegration.Domain.ParentSourceSelector` (`ContextContractsArchUnitTest.cs:60`); `→ UpdateCancellationContext`, `→ ILighthouseClock` (`WorkItemsModuleBoundariesArchUnitTest.cs:162-163`); `→ IFeatureOrdering` (`OrganisationSetupIsAnOpenHostArchUnitTest.cs:71`, `EachCrossContextEdgeHasOneOwningRuleArchUnitTest.cs:37`); writes into `Portfolio` and `Team` tables (`DataOwnership/WritesIntoAnotherContextsTable.cs:28-29`) |
| Seam rule that names it | "sole writer of transitions" | `TimeInStateSeamArchUnitTest.WorkItemService_IsSoleWriter_OfTransitionsAndCurrentStateEnteredAt` (`:48`): every type except `WorkItemService`, `WorkItemStateTransitionRepository`, `TeamMetricsService`, `Program` may not depend on `IWorkItemStateTransitionRepository`. |
| Files naming `WorkItemService` or `IWorkItemService` | not in brief | **65** (`git grep -c`): 7 production (`IWorkItemService`, `TeamDataService`, `WorkItemsModule`, `PortfolioUpdater`, two ServiceNow comments, the class), **58 test files**, of which about 24 are Architecture files (rule lists, fixtures). |
| Test files for the class | not in brief | `Modules/WorkItems/Application/WorkItemService*Test.cs`: 6 files, 5,298 lines, 141 test attributes; `WorkItemServiceTest.cs` alone 3,443 lines, 126 tests. Gold test `Services/Implementation/DomainEvents/WorkItemDomainEventsGoldTest.cs`; builder `TestHelpers/WorkItemServiceTestBuilder.cs` (constructs the class for 7 fixtures). |
| S06 pick-up: private methods whose `Portfolio` parameter is named `project` | 4 (`RefreshRemainingWork`, `GetExtrapolatedRemainingWork`, `GetDefaultRemainingWork`, `RefreshParentFeatures`) | **3**: `GetExtrapolatedRemainingWork:906`, `GetDefaultRemainingWork:916`, `RefreshParentFeatures:1423` (`RefreshRemainingWork` already takes `portfolioFeatures`). Also a local named `workItemService` at `:1425` and `:1439` that holds a connector. |
| S06 pick-up: the three capability oracles | `FeatureSourceCapabilityArchUnitTest`, `WriteBackTargetCapabilityArchUnitTest` under `Tests/Architecture`; `IncrementalSourceCapabilityTest` under `Tests/Services/Implementation/WorkTrackingConnectors` | The first two are under `Tests/Architecture` (240 and 217 lines). **The third has moved** (Story 6359) to `Tests/Modules/TrackerIntegration/Application/IncrementalSourceCapabilityTest.cs`, and `TrackerIntegrationUnitTestPlacementTest.cs:159` pins it there. |
| Loose files at the top of `Services/Interfaces` + `Services/Implementation` (KPI 1) | 34 + 44 (S03b) | **3 + 7**; total under both folders **57** |
| `Models` files (KPI 3) | 267 | **253** |
| Contexts packaged | 2 of 11 (S03b) | **10 packaged** (`ContextContractsArchUnitTest.TheTenPackagedContexts`); Work Items module has **75** tracked files |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

Improvement rules (`/continuous-improvement`, "What makes improvement work different"):

- [ ] Behavior-free: routes, DTO shapes, serialized responses, sync outcomes and published domain events unchanged; existing tests green *unmodified* apart from tests that move with the code (construction sites and file moves only).
- [ ] Ratchet in the same commit range that makes it pass; inline file lists, never loosened; every re-keyed list entry leaves its old key in the same commit.
- [ ] Moves separate from edits (`refactor(workitems): move …` and a separate edit commit).
- [ ] Re-count done before designing (this file).
- [ ] Mutation last, on frozen code; bar "no survivor or no-coverage mutant added in the moved code" (S05f/S03b convention, maintainer confirmed 2026-11-14); touched area's score not lower.
- [ ] `ARCHITECTURE.md` and ADR-270 (the Flow metrics edge row, the refresh glossary row, "Role names" example) updated in the same change.
- [ ] No payoff claimed by performance, so no before/after measurement.
- [ ] No user-facing release notes.

Epic 6264's per-Story checklist:

- [ ] Ratchet in the same PR (see the ratchet section).
- [ ] Behavior-free (same as above).
- [ ] Mutation score in the touched area does not drop; run last on frozen code.
- [ ] Moves separate from edits.
- [ ] `ARCHITECTURE.md` updated in the same change (§4 module map; ADRs where a decision changes).
- [ ] One context at a time: this Story touches Work Items only; the other contexts' rule files change only where they list a Work Items type by name.
- [ ] Terminology: new names follow S01's glossary and ADR-270 "Role names"; docs use the seeded default terms.
- [ ] Cross-cutting re-check, no silent N/A: RBAC N/A (no authorization behavior, no route); Lighthouse-Clients N/A (no route, DTO or serialized response changes); Website N/A (nothing user-visible); usage-data event N/A (see DEVOPS); UI sketch N/A (nothing a user sees); context map: Work Items only, no new edge, no new event (see DEVOPS section).

## Wave: DESIGN / What `WorkItemService` does today

### The use cases and the dependencies each uses

Two public entry points call five clusters. Dependency use was counted from the constructor parameter names against the file (line numbers are `WorkItemService.cs` today).

| Cluster | Lines | Dependencies it uses |
|---|---|---|
| E1 Portfolio entry `UpdateFeaturesForPortfolio` | 65-95 | logger, clock, `dependencyRefreshReporter`; calls C3, C4, C5 |
| E2 Team entry `UpdateWorkItemsForTeam` | 97-135 | logger, `portfolioRepository` (`GetPortfolioIdsForTeam`), `unitReader` (`FindPortfolio`), `unitStore` (`SaveChanges`); calls C2, C5 |
| C2 Team Work Items: fetch, parent placement, sync, transitions, events | 165-735 | logger, `workTrackingConnectorFactory`, `workItemRepository`, `stateTransitionRepository`, `blockedItemService`, `domainEventDispatcher`, clock, `featureRepository` (parent placement reads stored Features, `:285`), `cancellationContext` |
| C3 Portfolio Features: fetch, sync, transitions, blocked events, sweep | 976-1415 | logger, connector factory, `featureRepository`, `featureStateTransitionRepository`, `featureBlockedTransitionRepository`, `blockedItemService`, `domainEventDispatcher`, `featureOrdering`, `dependencyReconciler`, `cancellationContext` |
| C4 Parent Features | 1423-1572 | logger, connector factory, `featureRepository`, `cancellationContext` |
| C5 Remaining work and default size | 740-975 | logger, `defaultSizeGuessStore`, `cancellationContext`, `featureRepository`, `workItemRepository`, `unitReader` (`AllTeams`), `connectionReader`, `portfolioMetricsService`, clock |
| Shared, logger-only helpers | 241-310, 1095-1216 | logger (parent placement also `featureRepository`) |

Per dependency, number of clusters that use it:

| Used by | Dependencies |
|---|---|
| exactly one cluster (13) | `portfolioRepository` (E2), `unitStore` (E2), `stateTransitionRepository` (C2), `featureStateTransitionRepository`, `featureBlockedTransitionRepository`, `featureOrdering`, `dependencyReconciler` (C3), `dependencyRefreshReporter` (E1), `portfolioMetricsService`, `defaultSizeGuessStore`, `connectionReader` (C5), `workTrackingConnectorFactory` (3 clusters, but only behind each cluster's download step, see below), `domainEventDispatcher` (C2 and C3 through two publish helpers) |
| two clusters | `workItemRepository` (C2, C5), `blockedItemService` (C2, C3), `unitReader` (E2, C5), `domainEventDispatcher` (C2, C3) |
| three or more | `featureRepository` (C2 placement, C3, C4, C5), clock (E1, C2, C5), `cancellationContext` (C2, C3, C4, C5), logger (all) |

**Verdict on the brief's hypothesis: holds, with two corrections.** It is disproved only if most dependencies are needed by every use case. Only the logger is. Thirteen of twenty belong to one cluster. But (a) the real use cases are two entry points plus a remaining-work pass that both call, not the four the brief names: "sync state transitions" and "sync Feature state transitions" are steps (about 80 lines each, two near-copies of one diff rule) inside C2 and C3, and "refresh remaining work" is C5; (b) four dependencies cut across clusters (`featureRepository`, clock, `cancellationContext`, `workItemRepository`). They are not a missing collaborator: each is a narrow port that two or three of the successors legitimately need. The one hidden coupling is below.

### The hidden coupling: two per-instance caches

`WorkItemService` is registered scoped (`WorkItemsModule.cs:28`) and holds two dictionaries, `defaultSizeGuesses` and `defaultWorkItemsBasedOnPercentile`. C5 fills them. `HeldBy(portfolio)` (`:772`) reads `defaultSizeGuesses` to decide `infersDefaultFeatureSize`, and C3 (`:987`) and C4 (`:1426`) also call `HeldBy`, but use only `.All` and `.Replace`, never the flag. In production one scope runs one refresh (`UpdateServiceBase.cs:276` creates the scope), and the Portfolio entry runs C3 and C4 before C5, so C3 and C4 always see an empty cache. After the split the cache lives in the remaining-work class and C3/C4 pass `false`. The two differ only for a sequence "remaining work for P, then the Feature half for P on one instance", which no production path produces. `models/refresh_caches.qnt` checks exactly this (below); the design consequence is that the successors are registered scoped, and C3/C4 build `PortfolioFeatures` with `false`.

## Wave: DESIGN / [REF] Proposed successors

All named by ADR-270 role (use case, calculator, policy, reader/store), not `*Service`. Parameter counts are constructor parameters after the split, each under S107's limit of 7; the recommendation keeps every class at 6 or fewer. All are `AddScoped`. One type per file, nested records travel with their owner.

| # | Class (port) | Role | Takes over | Dependencies (count) |
|---|---|---|---|---|
| 1 | `TeamWorkItemRefresh` (`ITeamWorkItemRefresh`) | use case, public port | E2, `FetchShape`, `KeptBecauseItNeedsItemTypes` | logger, `TeamItemSync`, `PortfoliosFedByTeam`, `unitStore` (4) |
| 2 | `TeamItemSync` | use case step | `RefreshWorkItems`, `SyncDownloadedItems`, `RemoveItemsThatLeftTheQuery`, `SyncWorkItem` | logger, clock, `workItemRepository`, `TeamItemDownload`, `WorkItemTransitionWriter`, `WorkItemRefreshEvents` (6) |
| 3 | `TeamItemDownload` | query | `ResolveRemoteFetch`, scan, `FetchEverything`, `FetchOnlyWhatMoved`, `HasMoved`, dedupe | logger, `cancellationContext`, connector factory, `ParentPlacement`, `RefreshFindingsReporter` (5) |
| 4 | `WorkItemTransitionWriter` | store, **the sole writer** | `SyncStateTransitions`, `WithoutCorrections`, `DeriveCurrentStateEnteredAt(WorkItem)`, `WithSyncDeltaTransition` | `stateTransitionRepository` (1) |
| 5 | `WorkItemRefreshEvents` | policy | `CollectDomainEvents`, `CollectStalenessEvents`, `JudgeStaleness`, `WasBlocked`, publish switch | `blockedItemService`, clock, `domainEventDispatcher` (3) |
| 6 | `PortfolioFeatureRefresh` (`IPortfolioFeatureRefresh`) | use case, public port | E1, `FetchShape` use | logger, clock, `FeatureSync`, `ParentFeatureRefresh`, `RemainingWorkRefresh`, `dependencyRefreshReporter` (6) |
| 7 | `FeatureSync` | use case step | `RefreshFeatures`, `TheFeaturesTheQueryStillReturns`, `AddOrUpdateFeature` caller | `featureRepository`, `featureOrdering`, `FeatureDownload`, `FeatureTransitionWriter`, `FeatureBlockedEvents`, `StoredFeatureUpdate` (6) |
| 8 | `FeatureDownload` | query | `ResolveRemoteFeatureFetch`, feature scan, `FetchEveryFeature`, `FetchOnlyTheFeaturesThatMoved`, and the parent variants | logger, `cancellationContext`, connector factory, `ParentPlacement`, `RefreshFindingsReporter` (5) |
| 9 | `FeatureTransitionWriter` | store, sole writer of Feature transitions | `SyncFeatureStateTransitions`, `DeriveCurrentStateEnteredAt(Feature)` | `featureStateTransitionRepository` (1) |
| 10 | `FeatureBlockedEvents` | policy | `CollectFeatureBlockedEvents`, `SweepDepartedFeatureSpells`, publish | `blockedItemService`, `featureBlockedTransitionRepository`, `domainEventDispatcher` (3) |
| 11 | `StoredFeatureUpdate` | store step | `AddOrUpdateFeature`, `TheStoredFeatureFor` | logger, `featureRepository`, `dependencyReconciler` (3) |
| 12 | `ParentFeatureRefresh` | use case step | `RefreshParentFeatures` | logger, `featureRepository`, `FeatureDownload`, `StoredFeatureUpdate` (4) |
| 13 | `RemainingWorkRefresh` | use case step | `UpdateRemainingWorkForPortfolio`, roll-up, extrapolation, `SplitIntoBuckets` | logger, `featureRepository`, `workItemRepository`, `unitReader`, `DefaultFeatureSize` (5) |
| 14 | `DefaultFeatureSize` | calculator | `GetDefaultRemainingWork`, `GetExtrapolatedRemainingWork`, both caches, the guess load | logger, clock, `cancellationContext`, `defaultSizeGuessStore`, `portfolioMetricsService` (5) |
| 15 | `PortfoliosFedByTeam` | query | the loop after a Team refresh, `OnItsConnection` | `portfolioRepository`, `unitReader`, `connectionReader`, `RemainingWorkRefresh` (4) |
| 16 | `ParentPlacement` | policy | `PlaceWhatTheLinksLeftOpen`, `PlaceByTheirReadings`, `WriteWhereTheParentsCameFrom`, `CountingThePlacements` | logger, `featureRepository` (2) |
| 17 | `RefreshFindingsReporter` | policy | `ReportWhatTheSettingsLeftUnread`, `WarnAbout*`, `TheSettingIsRead` | logger (1) |

Dependencies form a DAG: public ports → steps → downloads, writers, events, shared policies; nothing points back up, so no DI cycle (the S03c lesson). Acyclicity is a ratchet rule (below), not a hope.

**Trade-off, and the choice for the maintainer (Q2).** Seventeen classes is more files than the brief's mental picture ("N named use-case classes"). It is what the 7-parameter limit allows without parameter objects: merging the team writer and events into `TeamItemSync` gives it 8 to 9 parameters, and merging the downloaders gives the same. The recommendation keeps the table. Cheaper alternatives, each a deliberate loss: (A) fold 4, 5 and 16/17 into `TeamItemSync` and `TeamItemDownload` and accept a 8-parameter step with a narrow suppression (breaks the AC); (B) one nested "bundle" type (breaks "no parameter objects"); (C) 12 classes by merging 9 into 7 and 10 into 7 (7 has then 8 dependencies, no). So the real alternative to 17 is not fewer classes but more suppression, which the Story exists to remove.

The same counts hold only if A2 does not add a dependency (see the A2 section).

**What stays and what changes at the callers.**

| Caller | Today | Proposed |
|---|---|---|
| `TeamDataService` (`ITeamDataService`) | `IWorkItemService.UpdateWorkItemsForTeam` | `ITeamWorkItemRefresh.UpdateWorkItemsForTeam` (same signature) |
| `PortfolioUpdater` (`:124`, service locator) | `IWorkItemService.UpdateFeaturesForPortfolio` | `IPortfolioFeatureRefresh.UpdateFeaturesForPortfolio` (same signature) |
| `IWorkItemService`, `WorkItemService` | public | **deleted** in slice 4. Slices 1 to 3 keep `WorkItemService` as the shrinking owner so every slice is green and releasable; a permanent facade would be a pass-through layer (decision D-3). |

## Wave: DESIGN / The seam rules, restated

| Rule today | Restated for the successors |
|---|---|
| `TimeInStateSeamArchUnitTest`: only `WorkItemService` (plus the repository adapter, `TeamMetricsService`, `Program`) depends on `IWorkItemStateTransitionRepository` | `WorkItemTransitionWriter` is the sole type allowed. The same rule gets a twin: only `FeatureTransitionWriter` depends on `IFeatureStateTransitionRepository` (a new law the split makes expressible; today the Feature half is unguarded). The rule's name and `.Because` text name the writer and the public command (`ITeamWorkItemRefresh.UpdateWorkItemsForTeam`). |
| `WorkItemsModuleBoundariesArchUnitTest.TypesByLayer`: lists `WorkItemService`, `IWorkItemService` under Application | The 17 classes and the 2 ports are listed under Application, both ways. |
| Application → platform edges: `WorkItemService → UpdateCancellationContext`, `→ ILighthouseClock` | Re-keyed to the classes that hold them: `cancellationContext` in 3, 8, 14; clock in 2, 5, 6, 14. Each old entry leaves in the commit that moves the field. |
| `ContextContractsArchUnitTest`: `WorkItemService → FlowMetrics.Domain.PercentileCalculator`, `→ TrackerIntegration.Domain.ParentSourceSelector` | `DefaultFeatureSize → PercentileCalculator`; `ParentPlacement → ParentSourceSelector`. |
| Flow metrics inbound lists name `WorkItemService` (R3 `:51`, R4 `:56`) | `DefaultFeatureSize` (read both entries before moving; Q6). |
| `OrganisationSetupIsAnOpenHost…:71`, `EachCrossContextEdgeHasOneOwningRule…:37`, `…StringsTheMoveRenames:55-56`: `WorkItemService → IFeatureOrdering` | `FeatureSync → IFeatureOrdering`. |
| `WritesIntoAnotherContextsTable.cs:28-29`: `WorkItemService -> Portfolio` and `-> Team` | The writer is the class that touches `FetchFingerprint` and `RefreshUpdateTime`: `PortfolioFeatureRefresh → Portfolio`, `TeamWorkItemRefresh → Team`; `FeatureSync` (via `PortfolioFeatures.Replace`) and `RemainingWorkRefresh` (via feature work) are checked when the rule is re-run. Baseline stays **20**; it must not grow. |
| `WorkItemsApplicationLayoutArchUnitTest` (`:57-58,94-95`), `WorkItemsMembershipArchUnitTest:26`, `WorkItemsRulesSeeTheModuleArchUnitTest:280`, `TrackerIntegrationUnitTestPlacementTest:281`, `CalendarDayAnchorSeamArchUnitTest:152,156` (file name `WorkItemService.cs`, clock cut-offs) | Re-keyed to the new file names. The calendar-day seam names `WorkItemRefreshEvents.cs` (staleness uses `clock.Today` and `clock.Zone`) and `DefaultFeatureSize.cs` (percentile window); both comments' cut-off lines move with the code. |
| Licensing and Access fixtures `ALicenceServiceAskingWorkItems`, `AnAccessServiceAskingWorkItems` name `IWorkItemService` as "a type of another context asked" | Re-point to `ITeamWorkItemRefresh`. They test the rule, not the class. |

## The two Flow metrics query edges

| Edge | Today | After the split |
|---|---|---|
| `WorkItemService → IPortfolioMetricsService` | A legal contract edge (the Work Items outbound list is empty). Used only at `:937`. | **Not removed, concentrated**: only `DefaultFeatureSize` holds it. It stays legal. |
| `WorkItemService → PercentileCalculator` (Flow metrics Domain) | Listed in the contracts rule and in the Flow metrics inbound lists. Used only at `:946`. | **Not removed, concentrated and re-keyed** to `DefaultFeatureSize`. |

**The split does not remove either edge**; it makes the edge belong to one small calculator that Epic #6455 DD9 ("no default size above level 2") then owns anyway. Removing the `PercentileCalculator` edge needs Flow metrics to answer "the percentile of closed Feature sizes in a window" itself, a new member on a published contract in another context. That is a cross-context change, not a split, and the catalogue already gives it to "Epic 6474 slice 10". Recommended: leave it, record the edge re-keyed, amend ADR-270's row (it says "until … `WorkItemService` is split (S07a)"; after the split it says "until Flow metrics answers the default-size guess"). If the maintainer wants it in this Story instead, it is one extra slice (6) and one Flow metrics contract member (Q5).

## What Epic #6455 changes in this file first (A2), and how the design builds on it

A2 is not on `main` (the preparation feature P is in review at this commit; A2 #6850 is `Next`). Everything below is read from `design/design.md` section 2 and the DD list, not from code, so each "likely" is an expectation, not a fact. The Story is designed so each A2 edit lands in few classes.

| What A2 changes | Where it touches `WorkItemService` today | Where it lands after the split | Confidence |
|---|---|---|---|
| One `Units` table keyed (level id, unit id); `Team`/`Portfolio` stay as empty subclasses of one `Unit` (DD1, DD24) | `Portfolio`/`Team` as parameters and fields throughout; `portfolio.Id`, `team.Id` stay bare numbers (about 220 files pass them; one counter keeps them right) | unchanged type names in every class | **high** (design text says so) |
| `UnitId` becomes two integers | `UnitId.ForPortfolio(portfolio.Id)` at `:758` | `DefaultFeatureSize` only | high |
| "Joins and `Find(id)` calls a two-column key breaks" (A2 commit 1) | In this file: `unitReader.FindPortfolio(id)` (`:119`), `portfolioRepository.GetPortfolioIdsForTeam(team.Id)` (`:117`), `featureRepository.EveryFeatureOfPortfolio`, `featureBlockedTransitionRepository.GetOpenSpellsForPortfolio`. `connectionReader.Find` is a connection, not a unit, so unaffected. | `PortfoliosFedByTeam` (the first two), `RemainingWorkRefresh`/`FeatureSync` (the others) | **unsure**: I did not read the port bodies, and A2 may change signatures or names of `IUnitReader`/`IUnitStore`. |
| `InfersDefaultFeatureSize` moves into `DefaultSizeGuess` ("not there yet") | already read from `DefaultSizeGuessValues` at `:774` | `DefaultFeatureSize` | unsure whether the value type changes |
| Fingerprint and `RefreshUpdateTime` writes on the unit (`FetchFingerprint`) | `:90-93`, `:129-131` | the two entry classes | unsure: if `FetchFingerprint` moves to a per-module record, the two entry classes read it through a port, adding 1 parameter each (4 and 7, see risk R3) |
| `TeamOnItsConnection`/`PortfolioOnItsConnection` | the entry signatures | unchanged unless DD24 merges them into one `UnitOnItsConnection`; if so, only the two port signatures and the callers change | unsure |
| DD9 default size level 2 only | `DefaultFeatureSize` already isolates it | one class to guard by level | high |

Two consequences for the design. (1) The split is easier **after** A2's commit 1 and 2: the mechanical edits land once, in classes that are small, and not twice (once in the big file, once more when the code moves). But A2 is `L` and has not started, so this DESIGN is ready before A2 and DELIVER waits for A2's commit 2 (Q1). (2) The part of this design that is independent of A2 is the cluster split; the part that depends on it is the exact constructor of the five classes in the table above. The parameter counts leave one spare parameter in every class except 2, 6 and 7, which are at 6. If A2 adds a dependency to one of those three, split off a small class first, never suppress.

A3 (holder's queries out of `FeatureRepository` into Work Items, one holder per Feature, "the holder's refresh writes the item", "a parent refresh skips rows that are held", the two-Teams warning, `ItemLeftUnit`) lands in these classes, one concern each: the claim and the left-out-of-the-download rule in `FeatureSync` and `FeatureDownload`; the parent-row rule in `ParentFeatureRefresh`; the warning at the end of `TeamItemSync`; `ItemLeftUnit` in `FeatureBlockedEvents`' sibling (a new `FeatureHolderEvents`, not decided here). That is the payoff the Epic's "refresh of every level goes through it" asks for.

## Wave: DESIGN / [REF] S06 pick-ups

1. **Parameters named `project`.** Rename as the code moves: `GetExtrapolatedRemainingWork(Portfolio project, …)` and `GetDefaultRemainingWork(Portfolio project)` become `DefaultFeatureSize` members taking `portfolio`; `RefreshParentFeatures(PortfolioOnItsConnection project, …)` becomes `ParentFeatureRefresh` taking `portfolio`; the local `workItemService` that holds a connector (`:1425`, `:1439`) becomes `connector`. Log message templates ("for Project {Project}", "No Parent Features found for Project …", "Feature Owner Field for Project …") keep their text: tests assert logs by fragment, and changing them is a behavior change; file them as a separate fix if the maintainer wants them said as "Portfolio".
2. **The oracle files.** `FeatureSourceCapabilityArchUnitTest` and `WriteBackTargetCapabilityArchUnitTest` stay under `Tests/Architecture`; `IncrementalSourceCapabilityTest` is under `Tests/Modules/TrackerIntegration/Application` (the brief's old path is gone). Recommended: bring the two Architecture files to that module folder (`git mv`, plus the namespace line; no assertion changed) as slice 5's pure-move commit, because they test Tracker integration's connector port by reflection, not an architecture law (they carry the `ArchUnitTest` suffix but use reflection and Moq). Two things to settle first, listed as Q4: the placement test (`TrackerIntegrationUnitTestPlacementTest`) pins a list of file/folder pairs and must gain the two entries in the same commit; the `…ArchUnitTest` file names probably become `…Test`, a rename the brief does not mention. If the maintainer prefers the other direction (all three into `Architecture`), the move is the same size. (Delivered at S5: the move also renamed each class after its file, because the placement rule requires it; the design record said "namespace line only".)

## Wave: DESIGN / [REF] Commit split and ratchet

Each slice is one move commit and one edit commit, then the ratchet commit:

- **Move** (`refactor(workitems): move <what> into <Class>`): methods are cut verbatim into a new class file; the comments, `Stryker disable` lines and log text travel unchanged; the old class calls the new one. Not a `git mv` (the file does not move), so reviewers diff method bodies; the commit body lists the method names moved.
- **Edit** (`refactor(workitems): …`): constructor wiring, `WorkItemsModule` registrations, the builder, and the renames from the S06 pick-up.
- **Ratchet** (same range): the rule lists re-keyed as the table above says, both ways.

New or tightened rules that make the Story provable:

| Rule | Form | Baseline |
|---|---|---|
| No S107 pragma in Work Items | the build analyzer itself plus an inline list of production files carrying `disable S107`, two-way (19 → **18**; whether such a list exists already is unread, Q7) | 18 |
| Every class under `Modules/WorkItems/Application` has at most 6 constructor parameters | IL rule over the module (reflection on constructors is enough) | none over 6, no list |
| Sole writer of Work Item transitions is `WorkItemTransitionWriter`; sole writer of Feature transitions is `FeatureTransitionWriter` | the restated `TimeInStateSeam` rule and its new twin | listed types, 1 each |
| The successors form a DAG | rule: a use-case step depends on no public port; a download, writer, event or placement class depends on no step | no list |
| No `IWorkItemService` or `WorkItemService` left | existing layout rule's "old home" cases | 0 |

The two entry classes' scoped lifetime is checked by a small test (two resolutions in one scope give the same instance for `RemainingWorkRefresh`, because it owns the caches); the claim is what the model below states.

## Wave: DESIGN / [REF] Claims and checkers

| # | Claim | Checker | Result |
|---|---|---|---|
| C1 | Moving the two default-size caches out of the shared instance changes no answer, because the Feature half never reads the flag in any production call sequence and the pass resets the percentile cache on entry | **Quint** (`quint 0.33.1`; `java` is `openjdk 27.0.1.1`, so the TLC backend would run, but no temporal claim needs it) on `models/refresh_caches.qnt` | `quint typecheck` ok; `quint run --invariant=theSplitChangesNoAnswer --max-samples=2000 --max-steps=12`: no violation; `quint verify --max-steps=8`: NoError (4.6 s, well under the 180 s budget). **Mutant**: removing the guard "one entry point per scope" (`entryRan == false` replaced by `true`) makes `quint run` report a violation in 12 ms: a team entry then a Portfolio entry on one instance reads `true` before and `false` after. So the model is not vacuous, and the registration must be scoped, with one entry point per scope as today. Runs were made from a copy in the scratchpad; the file in the workspace is the source only. |
| C2 | The order of effects (fetch, save, transitions, save, publish) and the failure path (an exception propagates and nothing is caught) are the same | **No model**: the protocol is moved, not changed, and runs sequentially in one scope; the move adds no concurrency window, retry or `try/catch`. Pinned instead by the existing gold test (`WorkItemDomainEventsGoldTest`) and `Acceptance/WorkItems/RefreshesStayTheSameTest`, which the acceptance designer reads in DELIVER and extends only if a gap shows (Q8). | not run |
| C3 | Sole writers, no DI cycle, at most 6 parameters | **IL ArchUnit rules** in the ratchet table (type-dependency questions, per ADR-268) | to be written in DELIVER |
| C4 | `UpdateTeam…` and `UpdateFeatures…` return identical `SyncOutcome` and publish identical events | **Property of the existing tests**: they run unmodified through the public methods | not run |

Atom → symbol: `guessCached` is `WorkItemService.defaultSizeGuesses` (keys); `inferring` is `DefaultSizeGuessValues.InfersDefaultFeatureSize`; `portfolioEntry` is `UpdateFeaturesForPortfolio`; `teamEntry` is `UpdateWorkItemsForTeam`; `newScope` is `UpdateServiceBase`'s scope. `entryRan` is `model-only` (it stands for "one entry point per scope"). Not covered: the percentile cache beyond its reset, timing, the connector fetch.

Type strength: constructor arity and the layering are checked by IL rules, not by a type; there is no invalid state to make unrepresentable here (the Story is behavior-free). A public-surface property test is not needed: the domain values are untouched.

## Wave: DESIGN / [REF] Carpaccio slices

At most 5, each at most a day, one nwdes feature. Every slice's public oracle chain: **observation** (CI and the maintainer: sync outcomes and published events are identical); **stimulus** (the real public driving port: `UpdateWorkItemsForTeam` / `UpdateFeaturesForPortfolio` through the in-process SQLite service-port harness, which is what `RefreshesStayTheSameTest` does today); **expected** (the outcomes and recorded dispatcher calls the existing tests already derive from the fixtures, plus the rule baselines); **falsifier** (drop or reorder an event, a save or a transition write in the moved code, or leave an old rule key behind, and the oracle fails).

| Id | What it delivers, in plain words | Oracle pins | Size |
|---|---|---|---|
| S07a-1 | The remaining-work pass and its default-size guess become their own classes (`RemainingWorkRefresh`, `DefaultFeatureSize`, `PortfoliosFedByTeam`), still called from `WorkItemService`. The two Flow metrics edges are re-keyed to `DefaultFeatureSize`; `project` becomes `portfolio` there. | The existing remaining-work tests (`DefaultFeatureSizing*`, `DefaultSizedWorkReadsThePortfolioOnceTest`, `ZeroDefaultFeatureSizeTest`, the 126-test class) green unmodified except construction; the re-keyed edge lists; a scoped-lifetime test for the cache holder. | M |
| S07a-2 | The Portfolio Feature half becomes its own classes (`PortfolioFeatureRefresh`, `FeatureSync`, `FeatureDownload`, `FeatureTransitionWriter`, `FeatureBlockedEvents`, `StoredFeatureUpdate`, `ParentFeatureRefresh`) with `ParentPlacement` and `RefreshFindingsReporter` extracted for both halves. | Feature-half tests and `WorkItemServiceFeatureTransitionIntegrationTest` unmodified; the Feature-transition sole-writer rule; `FeatureSync → IFeatureOrdering` and `ParentPlacement → ParentSourceSelector` re-keyed. | L (about a day; the largest slice) |
| S07a-3 | The Team Work Item half becomes its own classes (`TeamWorkItemRefresh`, `TeamItemSync`, `TeamItemDownload`, `WorkItemTransitionWriter`, `WorkItemRefreshEvents`). | The transition-sync and fallback integration tests, the CSV and ServiceNow seam tests, the gold test, unmodified; the restated sole-writer rule. | L |
| S07a-4 | Callers use the two ports; `WorkItemService` and `IWorkItemService` are deleted; the S107 pragma goes; test files are split to follow the classes. | All rule files re-keyed; baseline "no `WorkItemService`"; S107 file list 19 → 18; at most 6 parameters rule; DAG rule; the whole existing suite unmodified apart from construction and file moves. | M |
| S07a-5 | The three connector-capability oracle files sit in one folder (S06 pick-up), and ADR-270 and `ARCHITECTURE.md` say the new shape. | The three files green with no assertion changed; the placement test two-way list. | S |

The slices are ordered so the ones the shared helpers depend on (1, then 2 which creates `ParentPlacement`) come before the one that uses them again (3). A slice 6 (Flow metrics answers the percentile itself) is **not** in this plan (Q5).

## Wave: DEVOPS

- **Usage data: N/A, because the Story is behavior-free.** No user-visible feature, nothing to count. No `UsageDataEventName` entry.
- **Platform risk: none.** No new service, setting, environment variable, migration, route or configuration; the update loop, the queue and the Helm chart are untouched. One check for the run: the DI registrations in `WorkItemsModule.AddWorkItems` must resolve (a missing registration fails at first refresh, not at build), which the existing host-backed refresh test and the slice-4 lifetime test cover.
- **Context map (CLAUDE.md DESIGN rule):** touches Work Items only; no new term, event or edge; the Flow metrics edge is re-keyed, not changed. ADR-270's edge row (line 191, 302-303) and `ARCHITECTURE.md` §4 are updated in slice 5.

## Architecture summary for the maintainer

### Hexagonal shape, before → after

Before: one application service, two public methods, 20 collaborators.

```
driving                      application                         driven
UnitUpdater loop             WorkItemService   (20 params, S107)
 -> TeamUpdater ->            ├ Team items: fetch, parents,       IWorkTrackingConnector(Factory)
    TeamDataService ->        │   sync, transitions, events       IWorkItemRepository, IFeatureRepository
 -> PortfolioUpdater ---->    ├ Features + parent Features        IWorkItemStateTransitionRepository
    (service locator)         ├ remaining work + default size     IFeatureStateTransitionRepository ...
                              └ caches (2 dictionaries)           IPortfolioMetricsService (Flow metrics)
```

After: two public use-case ports, small steps, one owner per writer (new classes in the Application layer; the driven ports are the same ones, none new, none removed):

```
TeamDataService ----> ITeamWorkItemRefresh ----> TeamWorkItemRefresh
                                                   ├ TeamItemSync -> TeamItemDownload, WorkItemTransitionWriter*, WorkItemRefreshEvents
                                                   └ PortfoliosFedByTeam -> RemainingWorkRefresh -> DefaultFeatureSize -> (Flow metrics)
PortfolioUpdater ---> IPortfolioFeatureRefresh -> PortfolioFeatureRefresh
                                                   ├ FeatureSync -> FeatureDownload, FeatureTransitionWriter*, FeatureBlockedEvents, StoredFeatureUpdate
                                                   ├ ParentFeatureRefresh -> FeatureDownload, StoredFeatureUpdate
                                                   └ RemainingWorkRefresh
shared: ParentPlacement, RefreshFindingsReporter      (* = sole writer, one IL rule each)
```

Domain: unchanged (`SyncModeResolver`, `FetchFingerprint`, `PortfolioFeatures`, dependencies). New external calls: none. Unchanged: connectors, repositories, `UnitUpdater`, events (`TeamDataRefreshed`, `PortfolioFeaturesRefreshed`, blocked and stale events), DTOs and routes.

### Patterns weighed

| Pattern | Verdict | Why, one line |
|---|---|---|
| Split by use case with narrow collaborators (SRP, ISP) | **chosen** | Thirteen of twenty dependencies belong to one cluster; the split follows the data. |
| Parameter object / options bundle | rejected | Forbidden by the AC and hides the coupling instead of removing it. |
| Keep `IWorkItemService` as a facade over the parts | rejected (kept only during slices 1-3) | A pass-through layer with two callers; the callers can name the use case. |
| One generic transition writer for items and Features | rejected for now | The two diffs are one rule written twice, but making them generic touches the sole-writer seam and entities; behavior-free first, merge later as its own change. |
| Replace the follow-on remaining-work call with a domain event | rejected | Turns a command into a reaction and changes the failure path (the S03b lesson: the dispatcher isolates handler errors). |
| Strategy per level (Team, Portfolio, higher levels) | rejected now | Epic #6455 decides the level shape in A3/B; the split makes it one class to generalize. |
| Template method / base class for the three downloaders | rejected | Inheritance for reuse; the scan, delta and full variants differ in entity and connector call, and S07b is removing a base class already. |
| Calculator for the default size | **chosen** | It is a pure computation plus a cache; a named class owns the one Flow metrics edge. |
| Policy classes for events | **chosen** | "Whenever X, then Y" matches ADR-270's policy role; no dispatcher change. |
| Move the guess cache into scoped state and check by model | **chosen** | The only shared mutable state; checked by C1. |

## Open questions for the maintainer

| # | Question | Recommendation |
|---|---|---|
| Q1 | **Timing.** The sources disagree: Epic #6455's delta says "During A3 or B1", its design says "Before A3", and the request says after A2 and before A3. Run the Story after A2's commit 2 (the `Unit` class), before A3? | Yes. The mechanical A2 edits land once, in small classes. DELIVER waits for A2. |
| Q2 | 17 classes (most with 1 to 5 parameters), or accept fewer classes with a suppression? | 17. The alternative is the suppression the Story removes. |
| Q3 | Delete `IWorkItemService` in slice 4, or keep a facade? | Delete. |
| Q4 | Move the two Architecture capability oracles to the Tracker integration test folder (and drop `ArchUnit` from their names), or the third file back to `Architecture`? | Move the two; confirm the rename. |
| Q5 | Remove the `PercentileCalculator` edge now (a Flow metrics contract member, one more slice), or leave it for Epic #6455 slice 10? | Leave it; record it re-keyed. |
| Q6 | The Flow metrics inbound lists name `WorkItemService` once each; I did not read them past the entry. Confirm they re-key to `DefaultFeatureSize`. | Read at slice 1's DISTILL. |
| Q7 | Is there an inline list of production S107 files already (KPI 6 is a grep)? If not, add one in slice 4 (19 → 18). | Add it. |
| Q8 | `Acceptance/WorkItems/RefreshesStayTheSameTest.cs` and the gold test: not read. Do they pin the event order and the saves of both halves? | The acceptance designer reads them first; extend only a proven gap. |
| Q9 | Names: `PortfolioFeatureRefresh` and `TeamWorkItemRefresh` use today's words; DD4 asks new code to use new words once a level word exists. Keep the old words until the level vocabulary lands (DD21)? | Keep; a rename is cheap before the first commit. |

## Risks

| # | Risk | Mitigation |
|---|---|---|
| R1 | A2 changes a port the successors call (`IUnitReader`, `IUnitStore`, `GetPortfolioIdsForTeam`) | The A2-sensitive calls are in `PortfoliosFedByTeam`, `DefaultFeatureSize` and the two entry classes only. |
| R2 | Mutation lines move; Stryker staleness | Run mutation last on frozen code; bar "no survivor or no-coverage mutant added in the moved code". |
| R3 | A2 adds a dependency to a 6-parameter class | Extract a small class first; never suppress. |
| R4 | A test builder (`WorkItemServiceTestBuilder`) builds 7 fixtures | The builder gains one build method per entry; the fixtures change only their construction line. |
| R5 | A `Mock<IWorkItemService>` in `PortfolioUpdaterTest` and `RefreshLogKeepsTheSyncModeTest` | Re-point to the new ports in slice 4. |

## Hold

DESIGN ends here. The maintainer reviews the slices (Hold 1) before DEVOPS is closed, DISTILL's oracles and DELIVER; the rigor profile is agreed at DELIVER start. Nothing was committed, pushed or moved in ADO.

## Wave: DESIGN / [REF] Maintainer decision (2026-12-12)

The maintainer accepted the slices and every recommendation of Q1 to Q9: the Story runs after A2 and before A3 (DELIVER waits for A2); 17 classes and no suppression; `IWorkItemService` is deleted; the two capability oracles move to the tracker integration test folder without "ArchUnit" in their names; the `PercentileCalculator` edge stays, re-keyed; an inline list of the production S107 files is added in slice 4; the Portfolio and Team class names stay until the level words exist. Q6 and Q8 are read at the first slice's oracle.

- 2026-12-12, maintainer: rigor S07a-2 and S07a-3 thorough (opus crafts, sonnet reviews), S07a-1, S07a-4 and S07a-5 standard (sonnet crafts, haiku reviews). Each slice is pushed with its gates green, with no review window and no hold before the push, like the Epic 6455 slices.

## Wave: DELIVER / [REF] A2 re-count (2026-12-12)

Re-checked against `main` at `79aca041d`, after A2 (`2b2eb15ad` one Units table, `f8c1cf1d8` `Unit`, `4778ab4d4` the Portfolios of a Team asked of Work Items). Read with `git grep`, `git diff ab21bad53 HEAD` and the files; text matches, not binding-resolved (code-fact: not used (memory)).

### The old expectation, today and what it changes

| What the A2 section expected | True today | What it changes |
|---|---|---|
| `WorkItemService` 1,572 lines, 20 constructor parameters | **1,573 lines, 21 parameters** (`WorkItemService.cs:23-44`). A2 replaced one and added one. | One more dependency to place, see the next two rows. |
| `portfolioRepository.GetPortfolioIdsForTeam(team.Id)` (`:117`) may change | `IPortfolioRepository` is gone from the class. The call is `featureWork.GetPortfolioIdsForTeam(team.Id)` on `IFeatureWorkReader` (Work Items' own contract, `:118`). | `PortfoliosFedByTeam` takes `IFeatureWorkReader` instead of `IPortfolioRepository`; still 4 parameters. |
| `FetchFingerprint` writes on the unit (`:90-93`, `:129-131`) may move to a per-module record | It did. The fingerprint is a row of its own behind `IUnitFetchStateStore` (`LastFetched(UnitId, ct)`, `Record(UnitId, fingerprint, ct)`), read at `:77`/`:109`, written at `:90`/`:131`. `FetchShape.Of` now takes the last fingerprint as a parameter. | Both entry classes need it. `PortfolioFeatureRefresh` would reach **7**. Resolved by one new small class, `FetchShapeStore` (below), never a suppression. |
| `unitReader.FindPortfolio(id)`, `IUnitStore` may change name or signature | Unchanged: `FindPortfolio(int)`, `AllTeams()`, `SaveChanges()`. `IUnitReader` gained `Exists(UnitId)` and others the refresh does not call. | None. |
| `UnitId` becomes two integers | `UnitId(LevelId Level, int Number)`; `UnitId.ForPortfolio(int)` and `ForTeam(int)` keep their signatures. | None for `DefaultFeatureSize`; `FetchShapeStore` names units with the same two factories. |
| `TeamOnItsConnection`/`PortfolioOnItsConnection` may merge | Both still exist as sealed records over `UnitOnItsConnection`. | The two port signatures stay as designed. |
| `InfersDefaultFeatureSize` may move | Still read from `DefaultSizeGuessValues` (`:775`), loaded by `IDefaultSizeGuessStore.For(UnitId, ct)` (`:760`). | None; the caches stay in `DefaultFeatureSize`. |
| Production files with `disable S107`: 19, so the list goes 19 → 18 | **20** (`RefinementViewQuery.cs` gained one). | The Work Items file leaves the list in slice 3 and **18** production files remain. The earlier count of 20 included a file that disables a different rule (S1075), so "20 to 19" was miscounted; the promise ("one fewer, the Work Items file leaves") holds, and the inline list in the S4 rule pins the 18. |
| `WritesIntoAnotherContextsTable.cs:28-29` lists `WorkItemService -> Portfolio`/`-> Team` | No `WorkItemService` entry is left (the unit rows moved to the Units table in A2). | That row of the seam table drops; nothing to re-key. |
| Tracker integration Domain reached by the class | `TrackerIntegrationModuleBoundariesArchUnitTest.cs:124` lists `WorkItemService` in `OutsideTypesReachingTheDomain` (only `ParentSourceSelector`). | One more re-key, to `ParentPlacementPolicy`, in slice 2. |
| Successor 16 named `ParentPlacement` | `Lighthouse.Backend.Models.ParentPlacement` already exists (a record; `RecordPlacement` holds one). A class of the same name in Work Items Application would shadow it. | Successor 16 is named **`ParentPlacementPolicy`**. |
| `CalendarDayAnchorSeamArchUnitTest` names `WorkItemService.cs` for staleness and the percentile | Only the two percentile cut-offs (`:152`, `:156`). | Both re-key to `DefaultFeatureSize.cs` in slice 1; `WorkItemRefreshEvents.cs` is not listed. |

### Successor table after the re-count (only the changed rows; every other row stands as in "Proposed successors")

| # | Class | Dependencies (count) | Change |
|---|---|---|---|
| 1 | `TeamWorkItemRefresh` | logger, `TeamItemSync`, `PortfoliosFedByTeam`, `unitStore`, `FetchShapeStore` (5) | +1 (fetch shape) |
| 6 | `PortfolioFeatureRefresh` | logger, `FeatureSync`, `ParentFeatureRefresh`, `RemainingWorkRefresh`, `dependencyRefreshReporter`, `FetchShapeStore` (6) | clock leaves for `FetchShapeStore`, fetch shape comes in: stays 6 |
| 15 | `PortfoliosFedByTeam` | `featureWork` (`IFeatureWorkReader`), `unitReader`, `connectionReader`, `RemainingWorkRefresh` (4) | port renamed by A2 |
| 16 | `ParentPlacementPolicy` (was `ParentPlacement`) | logger, `featureRepository` (2) | renamed: name collision |
| 18 | **`FetchShapeStore`** (new, store step) | `unitFetchStates` (`IUnitFetchStateStore`), clock (2) | new: owns `FetchShape`, reads the last fingerprint, and records a completed fetch (for a Portfolio, `RefreshUpdateTime` then the fingerprint, in that order, as today) |

18 classes and 2 ports, largest arity 6 (`TeamItemSync`, `PortfolioFeatureRefresh`, `FeatureSync`). Clock holders become `TeamItemSync`, `WorkItemRefreshEvents`, `DefaultFeatureSize`, `FetchShapeStore`; cancellation holders stay `TeamItemDownload`, `FeatureDownload`, `DefaultFeatureSize`. `FetchShapeStore` is created in slice 2 (Portfolio entry) and reused by `TeamWorkItemRefresh` in slice 3.

### Q6: the Flow metrics inbound list entries

- `FlowMetricsInboundApplicationArchUnitTest.cs:56` (`OtherOutsideTypesReachingTheApplication`): the rule's target pattern is `FlowMetrics.(Application|Contracts)`, so the entry exists because of `IPortfolioMetricsService` (Flow metrics Contracts), used only at `:938`. It re-keys to `DefaultFeatureSize`.
- `FlowMetricsInboundDomainAndAdaptersArchUnitTest.cs:51` (`OutsideTypesReachingTheDomain`): the only Flow metrics Domain type the class names is `PercentileCalculator` (`:947`). It re-keys to `DefaultFeatureSize`.
- Both lists are "only shrinks" and two-way, so the old key leaves in the slice-1 commit that adds the new one. `ContextContractsArchUnitTest.cs:59` re-keys the same way.

### Q8: what the two refresh oracles pin

- `Acceptance/WorkItems/RefreshesStayTheSameTest.cs` (4 tests, in-process `ServicePortHarness`, SQLite, a CSV connection): for a Team's first and next refresh and a Portfolio's first and next refresh, it pins the outcome line (mode, scanned, fetched), the stored Work Items and Features field by field (parent, size), the state moves stored for both, the blocked periods of both, and every published announcement in order (`WorkItemTransitioned`, `WorkItemBlocked`/`Unblocked`, `WorkItemBecameStale`, `FeatureBlocked`/`Unblocked`, `TeamDataRefreshed`, `PortfolioFeaturesRefreshed`). It does **not** pin remaining work, default sizes, the fingerprint row or `RefreshUpdateTime`: those are pinned by `WorkItemServiceTest`, `DefaultFeatureSizing*Test`, `DefaultSizedWorkReadsThePortfolioOnceTest`, `ZeroDefaultFeatureSizeTest`, `WorkItemServiceFetchDecisionTest` and `FasterUpdates/Slice05FetchFingerprintScenarios`. No gap that needs a new row.
- `Services/Implementation/DomainEvents/WorkItemDomainEventsGoldTest.cs` (2 tests, host-backed through `IntegrationTestBase`, Team half only): a synced state change publishes `WorkItemTransitioned` and its handler runs although a sibling handler throws, the item and its `CurrentStateEnteredAt` stay saved, a republish re-drives the reaction; and the transition table holds projection rows only, none for the events. It builds the subject with `WorkItemServiceTestBuilder`, so its `CreateSubject` is a construction site in slices 3 and 4.
- Both register or build the class by hand (`RefreshesStayTheSameTest.cs:545`, and seven more `AddScoped<IWorkItemService, WorkItemService>()` sites in `Acceptance/`). Slice 1 adds one registration owner, `WorkItemsModule.AddWorkItemRefresh()`, called by `AddWorkItems` and by these eight sites, so later slices change the registrations in one place.

Model `models/refresh_caches.qnt` re-run unchanged after A2 (the fingerprint store touches no cache): typecheck exit 0; `quint run` 2000 samples, 12 steps: no violation; `quint verify --max-steps=8`: no violation; the one-entry-per-scope mutant is violated in 13 ms.

## Wave: DELIVER / [REF] Host decisions for S3 (2026-12-12)

The five owner questions S2 left open, decided by the host (engineering choices with a clear option; behaviour-free either way):

| # | Question | Decision | Why |
|---|---|---|---|
| Q1 | Owner of `IdentityScan` and `HasMoved`, which both downloads use | One small internal static class in Work Items Application that both `FeatureDownload` and `TeamItemDownload` call | Same knowledge for both halves; a static class costs no constructor parameter, and neither half then depends on the other |
| Q2 | `Stopping` and the scan try/catch, copied three times | Stay with each download | One line each, and each logs its own message; a shared owner would couple the halves for little gain |
| Q3 | `RefreshFindingsReporter.TheSettingIsRead(Portfolio, …)` onto `Portfolio` | No | `Portfolio` is becoming an empty subclass of `Unit` (Epic #6455 DD24); new behaviour does not go onto it |
| Q4 | Extract the second pass of `FeatureSync.RefreshFeatures` | Not in S3 | S2 code, already reviewed; S3 stays on the Team half. Revisit in the final refactor pass only if cheap |
| Q5 | Owner of `IsTheSameMove` and `MayReplaceTheStoredHistory` | One internal static class of transition rules that both transition writers call | Same rule for Feature and Work Item transitions; neither writer then calls the other |

Also for the crafter: `RefreshWorkItems` calls `stateTransitionRepository.Save()` itself today; after the split that save goes through `WorkItemTransitionWriter`, or the sole-writer rule stays red.

## Resume notes (2026-12-13, AFK hold)

**Where it stands.** All five slices are pushed (last `b3d99ec92`); the whole-candidate review accepted with no
findings (`37457f656`); the full gates are green (18656 passed, build 0 warnings). ADO #6377 is Resolved.

**Blocker: EXAMINE recorded `rejected`** on one expectation, E4. E1–E3 and E5–E8 are met. The examiner counted
production files with `git grep 'disable S107'`, which also matches the one `disable S1075` file
(`Modules/TrackerIntegration/Adapters/OAuth/StubOAuthProvider.cs`), and so got 20 → 19 where E4 says 19 → 18.
Counted on the rule alone (`git grep -lE 'disable S107\b'`): 19 at the base `012dab620`, 18 at HEAD, none under Work
Items. E4 and the product agree; the examiner's count is wrong. The same mix-up is already explained in the
baseline re-count above.

**Next step (the maintainer's choice):**
1. Waive E4 as an examiner miscount (the host records the waiver, as for the preparation feature), or
2. run one more EXAMINE (`nwdes prompt --role nw-user-examiner --task examine`, reviewer model sonnet).

Then: finalize. `evolution-draft.md` in this folder is the record, ready to move to
`docs/evolution/story-6377-s07a-split-workitemservice/evolution.md` with the finalize checklist below it. The
answers: docs prose, screenshots, demo data, website assets, clients, usage data and release notes are N/A because
the Story changes no behaviour; context map and `ARCHITECTURE.md` were updated in S5 (`ccf2f61e1`); mutation is
recorded in `mutation/results.md`. Then move #6377 to Closed (its last code push's CI must be green).

**Not started: #6714 S1.** Its lane `.claude/worktrees/story-6714-openapi` is 124 commits behind `main` and still
holds the pre-rebase copies of the A2 commits. It needs a rebase onto `origin/main` (dropping those copies) before
any work; that rebase was left to the maintainer.
