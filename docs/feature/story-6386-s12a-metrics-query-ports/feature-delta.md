# Feature Delta — story-6386-s12a-metrics-query-ports

ADO source: Story #6386, S12a (Epic #6264 modular monolith; brief `docs/feature/epic-6264-modular-monolith/slices/slice-30-s12a-metrics-controllers-query-ports.md`; DD28 of Epic 6455, maintainer, 2026-12-12). Behaviour-free improvement item (`.claude/commands/continuous-improvement.md`). Mode: the maintainer is away; every choice below takes the recommended option and carries its reason.
Waves complete: DISCUSS (this document, revised after review). Next wave: DESIGN.

Request (verbatim): ADO #6386 S12a: move the non-HTTP logic out of TeamMetricsController and PortfolioMetricsController into read-side query ports per capability, the ports the C1 unit metrics controller will use. Behaviour-free.

---

## Wave: DISCUSS / [REF] Re-count of the brief against today's code

| Brief says | Today (`main`, 2026-12-15) | Note |
|---|---|---|
| `TeamMetricsController` 661 lines | 734 lines | grew since the brief |
| `PortfolioMetricsController` 675 lines | 750 lines | grew |
| Team: 11 dependencies | 15 constructor dependencies | one S107 suppression, still there |
| Portfolio: not counted | 14 constructor dependencies, one S107 suppression | |
| Routes (design section 9: "39 of PortfolioMetricsController") | Team 37, Portfolio 39 | design number holds for Portfolio |
| `Get*ForView` as shared logic | Team only: `GetThroughputForView`, `GetPredictabilityScoreForView`, `GetPbcForView`. Portfolio has none | not shared |
| `GetBlackoutDayIndicesArray`, `AnnotateBlackoutDays` | Identical private copies in both. Call sites: Team 8, Portfolio 10 (9 and 11 if the extension body line is counted) | shared |
| `ReconcileReconstructedCountWithSnapshot` | Identical copy in both (`OwnerType` differs) | shared |
| Existing ports to follow | `IPercentilesOverTimeSeriesQuery`, `IProcessBehaviorSeriesQuery`, `IWithinSleOverTimeSeriesQuery`, `IWithinSleInfoQuery` in `Modules/FlowMetrics/Application`; `IRefinementViewQuery` in Refinement | the brief named three; a within-SLE family exists too |
| Tests | `TeamMetricsControllerTest` 98 and `PortfolioMetricsControllerTests` 90 test cases, already without a host. Test files that call a metrics route on a host: 42 files under `API/Integration` mention a metrics route, 50 test files name a metrics controller or route in all (method: text search of `Lighthouse.Backend.Tests` for the route text and the controller names). My earlier 37 is withdrawn; the reviewer counted 44, so the exact list is DESIGN's to fix | "One host test per endpoint" is reached by moving behaviour cases to the port or unit level and keeping one HTTP test per endpoint |

Found beyond the brief: the over-time endpoints repeat `IsInvertedWindow` and `AsRecordedDay`; four copies assemble a Feature list with its forecast, blackout window, unit names and blocked flag (Portfolio `wip`, `cycleTimeData`, `allFeaturesForSizeChart`; Team `featuresInProgress`).

No claim about CI time: the saving the brief hints at is unmeasured and not a goal of this item.

## Wave: DISCUSS / [REF] Hypothesis check

Hypothesis: "the controller logic is a few capabilities shared by Team and Portfolio. Disproved if most logic is controller-specific."

**Result: held in part.** Shared and moved onto one port per capability: blackout annotation, blocked-count reconciliation, over-time window and kind checks, Feature list assembly. Controller-specific, so a port answers per kind of unit behind one interface and is not forced into one shape: throughput view choice (Team only) and the blocked history reads (work item data for leaf units, Feature data for upper units).

## Wave: DISCUSS / [REF] DD28 supersedes the S107 criterion

DD28 (maintainer, 2026-12-12): "#6386 refactors toward the unit controllers, not the Team and Portfolio ones: logic moves out of the two metrics controllers into the capability ports the unit metrics controller of C1 uses, and nothing is polished in a class that will only forward." So the slice-30 criterion "S107 suppressions removed" is **superseded**, with that reason. The two suppressions stay as they are. The collaborator count may fall as a by-product of the moves; it is recorded as observed (15 and 14 today), not promised. Recommended option taken in the maintainer's absence; the maintainer may overrule.

## Wave: DISCUSS / [REF] Promises and slices

P1 (Outcome): a maintainer finds the logic in read-side query ports per capability that C1's unit metrics controller can call. P2 to P6 (Scenarios, values marked Proposal): reader-facing examples, one per capability, in the reader's words. P7 (Outcome): the definition of done for every slice: routes, DTOs, responses and RbacGuards unchanged; behaviour cases without a host; one HTTP test per endpoint; copies of moved logic deleted; convention in ARCHITECTURE.md section 6; Team and Portfolio names in moved code renamed (except the two deprecated controller class names, a dated exception to DL14); a reconstruction that disagrees with the captured blocked count still logs the one warning (maintainer-side check, not a reader promise); architecture rules tightened or left, never loosened; mutation score of touched code at 80 percent or more.

| Slice | Reader-visible observation | Size | Depends on |
|---|---|---|---|
| S6 (walking skeleton; first slice, `nwdes` ids run S6 to S10) | Same blackout days on run charts and process behaviour charts (also writes the convention). Earlier text calling these S1 to S5 means S6 to S10 | M | none |
| S7 | Team throughput views (filtered, other case, none) answer as before. Team only, no Portfolio step | S | S6 |
| S8 | Over-time percentiles, process behaviour and within-SLE answer as before, same 400 messages | S | S6 |
| S9 | Blocked items at a date, past in-progress list and blocked count history answer as before | M | S6 |
| S10 | Feature lists carry the same rows as before; no controller polish (DD28), so S10 is S, not M | S | S6, S9 |

Commits follow move first, then edit; Team first, then Portfolio; further splitting is left to DESIGN. 5 slices, no split into several features.

Dependencies: S02 is the Metrics pilot, Story 6358, delivered (ADR-270). S07b is #6378 (`BaseMetricsService` inheritance to composition); design section 8b keeps it its own item and I did not find it delivered, so I treat it as not done. Both are soft in the brief, so neither blocks: the ports take the metrics services as they are.

## Wave: DISCUSS / [REF] Decisions

| Decision | Status |
|---|---|
| Behaviour-free: routes, DTO shapes, serialized responses, RbacGuards, screens unchanged | Confirmed (request; DD28, 2026-12-12) |
| DD28 supersedes "S107 suppressions removed" (above) | Proposed |
| Ports are per capability and take a unit, never a Team or Portfolio (DD28, DL13, DL14) | Proposed |
| Query port versus `I*MetricsService`: a port composes computed metrics, snapshot series and history reads into a route's answer; the service computes and caches. Written in S6 as an **amendment** to the two existing section 6 bullets (the read-path bullet and the two-ports bullet); DESIGN decides whether it needs an ADR | Proposed |
| Names. DL7 (2026-12-13): "No new name contains Team or Portfolio, and a Team or Portfolio name the slice touches is renamed. Exceptions: user-visible copy (the configurable terms), log text tests assert by fragment, deprecated routes, wire fields and stored names." DL14 (2026-12-14): "Whenever a slice or fix touches one, rename it in the same change, in its own `refactor` commit ... and check it for a level-2 or two-level assumption (DL13)." DL7 and DL14 themselves carry no class-name exemption; the one exception is the row below. So every Team or Portfolio name in new or moved code is renamed to leaf unit or upper unit in the slice's own refactor commit, with that check | Proposed |
| Proposed decision, taken by the orchestrator under propose mode on 2026-12-15, maintainer to confirm: the two deprecated controller class names `TeamMetricsController` and `PortfolioMetricsController` are NOT renamed (an explicit, dated exception to DL14's rename-when-touched rule), because DD28 forbids polishing a class that will only forward and both leave with #6749. Everything else touched or moved (methods, parameters, locals, new types, moved tests) is renamed to leaf unit or upper unit in the slice's own refactor commit, with the DL14 two-level check. Routes and wire fields stay (DL7 exceptions) | Proposed |
| Architecture rules that name the two controllers are tightened or left, never loosened | Proposed |
| Forecast-related Team routes (throughput view, `multiitemforecastpredictabilityscore`, `forecastInputCandidates`): which go to a Forecasting controller (DD28) | Open, owner Design |
| Module of each port: DD25 puts moved code in the module it belongs to, DD28 puts logic in ports the unit controller uses; they can disagree (Flow metrics, Forecasting, Organisation set-up). DESIGN decides per port | Open, owner Design |
| No split into several features | Proposed |

## Wave: DISCUSS / [REF] Context map answers (ADR-270, ADR-271)

- **Contexts touched:** Flow metrics (existing `Modules/FlowMetrics/Application`); Organisation set-up (`IUnitReader`, `IBlackoutPeriodService`); Work Items (`IBlockedItemService`, blocked-transition repositories); Forecasting (`IItemForecastReader`, throughput filter port). Module per port is Open, owner Design.
- **New terms:** none; code we touch says leaf unit, upper unit, unit.
- **New concepts, contexts, edges:** none expected; DESIGN confirms. ADR-270 and ARCHITECTURE.md section 4: no change expected. Section 6 is amended (see decisions).
- **Domain events:** none published or reacted to.
- **UI surface (ADR-271):** N/A, because no screen changes.
- **Improvement backlog:** this item is the improvement item DD28 and design section 8b put before C1.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | None. Same `RbacGuard` (TeamRead, PortfolioRead) on the same routes. |
| Lighthouse-Clients CLI / MCP | N/A, because no route or DTO changes. |
| Website marketing surface | N/A, because a behaviour-free refactor shows no capability and changes no hot-linked asset. |
| Context map | Answered above. |
| Usage-data event (DEVOPS) | N/A, because no user-visible capability is added, so nothing a user does is to be counted; DEVOPS confirms. |
| Sketch / loading and failure looks | N/A, because no user-visible change. |

## Wave: DISCUSS / [REF] Outcome KPIs

| KPI | Today | Target |
|---|---|---|
| Private copies of blackout annotation, reconciliation, window checks | 2 each (one per controller) | 0 (promised) |
| Host-based tests per endpoint | one plus whatever the integration files carry | exactly one (promised) |
| Behaviour cases needing a host | some | 0 (promised) |
| Response snapshots, E2E | green | unchanged (promised) |
| Mutation score on touched code | 80 percent per feature | held (promised) |
| Constructor dependencies, Team / Portfolio | 15 / 14 | observed only, may fall as a by-product (not promised, DD28) |

## Wave: DISCUSS / [REF] Risks

1. The 188 mock-built controller tests construct today's constructors, so each slice rewrites them toward the ports; each rewritten test needs a deliberate break showing it can fail.
2. Team and Portfolio code only looks alike; a forced common shape could change behaviour. Guard: unchanged HTTP tests, response snapshots, and the two exceptions in the hypothesis check.
3. Architecture rules name both controllers (`ApiReadsUnitsThroughThePortsArchUnitTest`, `RepositoryLeakRatchetArchUnitTest`, `ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest`, `WorkItemRefreshShapeArchUnitTest`, `RecurringBlackoutEventsSeamArchUnitTest`); tightened or left, never loosened.
4. `Program.cs` is not expected to change, so the full integration suite is not forced.

## Wave: DISCUSS / [REF] Test rules read

Read in full, fresh: `.claude/skills/test-writing/SKILL.md`, last line "End of SKILL.md"; `.claude/skills/test-writing/references/backend.md`, last line "End of backend.md". Carried into DELIVER: new tests start no host or container; every test must be able to fail (deliberate break); new acceptance scenarios drive the application-service port; no nWave scenario tags; each endpoint keeps one HTTP test; touched host rows move down to port or unit level.


---

## Wave: DESIGN / [REF] Verdicts on the DISCUSS decisions (propose mode, maintainer away)

Paradigm: object_oriented (backend, ports and adapters). Test rules read in full, fresh: `.claude/skills/test-writing/SKILL.md` ends "End of SKILL.md"; `references/backend.md` ends "End of backend.md".
Route: host-led nwdes. Size L (unchanged). Not a user-visible change: no sketch, no loading or failure look (N/A, no screen changes).

| Decision | Verdict | Reason |
|---|---|---|
| Behaviour-free (Confirmed) | Kept | Fixed by the owner |
| Hypothesis result (shared vs per-kind) | Confirmed | Shared: blackout annotation, window and kind checks, reconciliation, Feature gathering. Per kind behind one interface: blocked history (work item keyspace vs Feature keyspace) |
| Ports per capability, take a unit | Confirmed, with one rule | Identity-only reads take `UnitId`; reads that depend on the unit's own settings take the loaded `Unit` (abstract kernel type), never `Team` or `Portfolio`. Blackout days are instance-wide, so that port takes no unit. A leaf-only capability (throughput view) takes `Team` (the leaf unit type): an upper unit has no answer, and C1 refuses it before the call (DD28) |
| Query port vs I*MetricsService | Confirmed, plus one ADR | See "Convention". The ADR is needed: the rule binds every later controller (S12b, C1) and is checked by an architecture rule |
| Forecast routes under DD28 | Decided route by route (table below). Pure internal placement, no route change here | |
| Module of each port (DD25 vs DD28) | Per port, table below | Rule: the port lives in the module that owns the answer; the interface is public in that module's Contracts or Application, the unit controller of C1 calls it from `API` (a legal caller) |
| Context map (ADR-270) | No new context, no new edge, no glossary term | Flow metrics reads Organisation set-up and Work Items contracts today; Forecasting already reads `IBlackoutPeriodService` and `IUnitReader`. ADR-270 and ARCHITECTURE.md section 4: no change |
| DD28 supersedes S107 goals | Confirmed | The two S107 suppressions stay; constructor counts are observed, not a target |
| Names (DL7/DL14) | Confirmed | Class names `TeamMetricsController` and `PortfolioMetricsController` stay (dated exception). New types say leaf unit / upper unit / unit. Moved private helpers are deleted, not renamed. Parameters and locals the moves touch become `leafUnit`, `upperUnit`, `unit`. Two-level check: the new ports branch on leaf versus upper only, never on a level number |
| Dependencies S02, S07b | Soft, kept soft | The ports take the metrics services as they are |
| Architecture rules | Tightened or left, listed below | |

## Wave: DESIGN / [REF] Route table (all 37 Team and 39 Portfolio routes)

T = TeamMetricsController, P = PortfolioMetricsController. "Controller under DD28" is where the route sits when C1 and the forecasting controller exist; nothing moves in this Story.
Column "Port in this Story" is the capability port that takes the non-HTTP logic out; "forwards" means the logic is already one call on `I*MetricsService` (HTTP-only: guard, 404, parameter check, mapping), so no port is added (the service is the capability).

| Route | T | P | Port in this Story | Controller under DD28 | Reason |
|---|---|---|---|---|---|
| throughput | x | x | `IChartBlackoutDays` (S6); `IThroughputViewQuery` (S7, T only) | Metrics (unit) | A run chart of finished items; the filter view is a presentation choice on it |
| arrivals, started, wipOverTime | x (started: P only) | x | `IChartBlackoutDays` (S6) | Metrics | Run charts |
| throughput/pbc | x | x | `IChartBlackoutDays` (S6); `IThroughputViewQuery` (S7, T only) | Metrics | PBC of a metric |
| arrivals/pbc, wipOverTime/pbc, totalWorkItemAge/pbc, cycleTime/pbc | x | x | `IChartBlackoutDays` (S6) | Metrics | |
| featureSize/pbc | | x | `IChartBlackoutDays` (S6) | Metrics (upper units; refuses leaf, DD28) | |
| multiitemforecastpredictabilityscore | x | x | `IThroughputViewQuery` (S7, T only); P forwards | Metrics | A score over the unit's own finished items (design section 9 keeps it), not a forecast input |
| forecastInputCandidates | x | | none (forwards to `ITeamMetricsService`) | **Forecasting controller** | Answers what a forecast run would take as input (WIP, backlog, Feature candidates); the forecast dialog is its only reader. Leaf only |
| featuresInProgress | x | | `IBlockedHistoryQuery` is not used (live read); `IFeatureForecastContext` (S10) | Metrics | |
| wip | x | x | `IBlockedHistoryQuery.InProgressAsOf` (S9); P also `IFeatureForecastContext` (S10) | Metrics | |
| cycleTimeData, allFeaturesForSizeChart | T: cycleTimeData; P: both | | T cycleTimeData forwards; P `IFeatureForecastContext` (S10) | Metrics | |
| blockedItemsAtDate | x | x | `IBlockedHistoryQuery.BlockedItemsAt` (S9) | Metrics | |
| blockedCountHistory | x | x | `IBlockedHistoryQuery.CountHistory` (S9) | Metrics | |
| percentiles-over-time, process-behavior-over-time, within-sle-over-time | x | x | `IOverTimeHistory` (S8) | Metrics | |
| cycleTimePercentiles, workItemAgePercentiles, sizePercentiles (P), ageInStatePercentiles, cumulativeStateTime, cumulativeStateTime/items, cumulativeStateTime/candidates, sleRisk (T), cycleTime/outliers, totalWorkItemAge, estimationVsCycleTime, featureSizeEstimation (P) | x | x | none: one call on `I*MetricsService`, which already is the capability | Metrics | HTTP-only already |
| throughputInfo, arrivalsInfo, wipOverviewInfo, flowEfficiencyInfo, featuresWorkedOnInfo (T), featureSizePercentilesInfo (P), totalWorkItemAgeInfo, predictabilityScoreInfo, cycleTimePercentilesInfo, withinSleInfo | x | x | none: `I*MetricsService` / `IWithinSleInfoQuery` call | Metrics | HTTP-only already |

Two routes sit with a Forecasting controller under DD28: `forecastInputCandidates` only. The throughput chart, its PBC and the predictability score stay with metrics: they describe finished items, and the forecast filter is applied by Forecasting through the existing `IThroughputFilter` port. No route, path, DTO or guard changes in this Story.

## Wave: DESIGN / [REF] Port list

All interfaces public, one type per file, in the module that owns the answer. Callers: the two metrics controllers now, the unit metrics controller of C1 later. All return domain or kernel types; DTO mapping stays in the controller (response mapping is an HTTP concern; module Application may not name `API` types).

| Slice | Port (file) | Home | Signature | Follows |
|---|---|---|---|---|
| S6 | `IChartBlackoutDays`, class `ChartBlackoutDays` | `Modules/FlowMetrics/Application` (the charts are Flow metrics'; the calendar fact stays Organisation set-up's `IBlackoutPeriodService`, which the class calls) | `int[] DayIndices(DateTime startDate, DateTime endDate)`; `ProcessBehaviourChart Annotate(ProcessBehaviourChart chart, DateTime startDate, DateTime endDate)` | `IWithinSleInfoQuery`: one small query interface in Application |
| S7 | `IThroughputViewQuery`, class `ThroughputViewQuery`, value `ThroughputView` | `Modules/FlowMetrics/Application`; `ThroughputView` in `Modules/FlowMetrics/Contracts` | `Throughput Throughput(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputView view)`; `ProcessBehaviourChart ProcessBehaviour(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputView view)`; `ForecastPredictabilityScore PredictabilityScore(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputView view)`. `ThroughputView.Named(string? view)`: `filtered` in any letter case is `Filtered`, anything else or none is `Unfiltered` | `IThroughputFilter` (Contracts): the mode stays an input |
| S8 | `IOverTimeHistory`, class `OverTimeHistory`; `OverTimeAnswer<T>` (Refused / NoSuchUnit / Series); `OverTimeRefusal` (WindowIsInverted, HorizonIsNotKept, MetricTypeIsUnsupported) | `Modules/FlowMetrics/Application` | `OverTimeAnswer<IReadOnlyList<PercentilesOverTimeSnapshot>> Percentiles(UnitId unit, MetricType metricType, int? horizon, DateTime? startDate, DateTime? endDate)`; `OverTimeAnswer<IReadOnlyList<ProcessBehaviorSnapshot>> ProcessBehavior(UnitId unit, ProcessBehaviorMetricType metricType, DateTime? startDate, DateTime? endDate)`; `OverTimeAnswer<WithinSleOverTimeDto> WithinSle(UnitId unit, int horizon, DateTime? startDate, DateTime? endDate)` | Composes the three existing series ports (`IPercentilesOverTimeSeriesQuery`, `IProcessBehaviorSeriesQuery`, `IWithinSleOverTimeSeriesQuery`), which stay unchanged |
| S9 | `IBlockedHistoryQuery`, class `BlockedHistoryQuery`, strategies `LeafUnitBlockedHistory` and `UpperUnitBlockedHistory`, records `BlockedItemReading(WorkItemBase Item, bool IsBlocked, DateTime? BlockedSince)`, `BlockedCountPoint(DateOnly Day, int BlockedCount)` | `Modules/FlowMetrics/Application` | `IReadOnlyList<BlockedItemReading> BlockedItemsAt(Unit unit, DateOnly day)`; `IReadOnlyList<BlockedItemReading> InProgressAsOf(Unit unit, DateTime asOfDate)`; `IReadOnlyList<BlockedCountPoint> CountHistory(UnitId unit, DateOnly start, DateOnly end)` | One interface, one strategy per kind (work item keyspace for leaf units, Feature keyspace for upper units); `BlockedCountSeriesBuilder` is reused by `CountHistory` |
| S10 | `IFeatureForecastContext`, class `FeatureForecastContextReader`, record `FeatureForecastContext(IReadOnlyDictionary<int, ItemForecast> Forecasts, IReadOnlyList<BlackoutPeriod> BlackoutPeriods, UnitNames UnitNames)` | Interface in `Modules/Forecasting/Contracts`, class in `Modules/Forecasting/Application` (Flow metrics may not reach Forecasting, rule R5; Forecasting already reads `IBlackoutPeriodService` and `IUnitReader`) | `Task<FeatureForecastContext> OfFeatures(IReadOnlyCollection<Feature> features, ForecastParts parts)` | `IItemForecastReader` (reused inside); `FeatureListRows` does the same gathering for the Feature list route and moves onto this port in S12b |

Why the three behaviours are one port each and not one "metrics read" port: they change for different reasons (calendar, filter view, snapshot windows, blocked history, forecast rows) and sit in different modules.

## Wave: DESIGN / [REF] The convention (ADR and text for ARCHITECTURE.md section 6)

ADR (via nwdes): a read-side query port composes computed metrics, snapshot series, history reads and calendar facts into the answer one route serves; `I*MetricsService` keeps computing and caching metrics. A controller holds HTTP concerns only: routing, guard, parameter binding and parameter checks, 404, response mapping. The same port serves every level; one answer per kind of unit sits behind one interface, never a Team and a Portfolio copy.

Exact amendment for S6 to apply to ARCHITECTURE.md section 6 (no third parallel bullet):

1. Replace the "Read path" bullet with: "**Read path** — metrics services (`BaseMetricsService` and subclasses) compute and serve **cached DTOs**; cache invalidation is a *subscriber* to the relevant refresh event (structurally fixing the historical "scattered remembered invalidation" bug class), not a remembered imperative call. What a route serves is composed by a **read-side query port** per capability (`IChartBlackoutDays`, `IThroughputViewQuery`, `IOverTimeHistory`, `IBlockedHistoryQuery`, `IFeatureForecastContext`), which takes a unit and calls the metrics services, the snapshot series and the history reads. The metrics controllers hold HTTP concerns only (ADR-298)."
2. Append to the "two ports" bullet: "The query ports take a unit (`UnitId` for identity-only reads, the loaded `Unit` when the answer depends on the unit's own settings), so one controller serves every level; the per-kind answer (leaf unit versus upper unit) sits behind the one interface."

## Wave: DESIGN / [REF] Architecture rules (five tests that name the controllers; tighten in the same slice that changes the edge, never loosen)

| Test | Slice | Change |
|---|---|---|
| `RecurringBlackoutEventsSeamArchUnitTest.ForecastAndChartControllers_DependOnTheUnionService` | S6 | Retarget: the controllers must no longer depend on `IBlackoutPeriodService` (only `ChartBlackoutDays` and, from S10, `FeatureForecastContextReader` may); and those two must depend on it. Stronger: no controller resolves blackout days itself |
| `RepositoryLeakRatchetArchUnitTest` | S9 | Delete `TeamMetricsController` and `PortfolioMetricsController` from `ApiTypesThatDependOnARepository` once they stop depending on a repository (list 9 to 7; update the length assertion) |
| `WorkItemRefreshShapeArchUnitTest` | none | S107 pragma files list stays: both pragmas stay (DD28) |
| `ApiReadsUnitsThroughThePortsArchUnitTest`, `ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest` | none | Left as they are; still true and still cover the controllers |
| New rule (S6, grows per slice) | S6 to S10 | `MetricsControllersHoldOnlyHttpConcerns`: neither metrics controller depends on `IBlackoutPeriodService`, `IBlockedCountSnapshotRepository`, `IWorkItemBlockedTransitionRepository`, `IFeatureBlockedTransitionRepository`, `IBlockedItemService`-based assembly types or `IItemForecastReader`; the list of forbidden dependencies gains one entry per slice, compared both ways |
| FlowMetrics R5 (`FlowMetricsApplicationOutboundArchUnitTest`) | S6 to S9 | Unchanged and must stay green: the new Flow metrics ports reach no Forecasting, EF, Data, adapter or API type. This is why S10 lives in Forecasting |
| `DeprecatedUnitControllersOnlyForwardArchUnitTest` | none | Not applicable: it governs `TeamController` and siblings, not the metrics controllers |

## Wave: DESIGN / [REF] Slices (ids as recorded: S6 to S10)

Each slice: Team commit (move), Team commit (edit/delete copy), Portfolio commits likewise; moves separate from edits; the rename of everything touched in its own `refactor` commit with the two-level check; behaviour cases move to the port or unit level, each endpoint keeps one HTTP test; the removed controller test cases move to the port test, each with a deliberate break.

| Slice | Delivers | Oracle (fast lane, host-free) |
|---|---|---|
| S6 | Blackout port, the convention ADR, ARCHITECTURE.md amendment, new arch rule | `Lighthouse.Backend.Tests/Modules/FlowMetrics/Application/ChartBlackoutDaysTest.cs`: 2026-12-24 to 2026-12-26 in range 2026-12-01 to 2026-12-31 gives indices 23, 24, 25 for run charts and the annotated PBC; no period gives none |
| S7 | Throughput view | `.../Application/ThroughputViewQueryTest.cs` (no host; `Moq` of `ITeamMetricsService`; a real `ThroughputView`) |
| S8 | Over-time checks | `.../Application/OverTimeHistoryTest.cs`: refusals, order (refusal before missing unit), lone bound open |
| S9 | Blocked history | `.../Application/BlockedHistoryQueryTest.cs`, in-process SQLite harness for the transition reads; the one warning on disagreement |
| S10 | Feature gathering | `Lighthouse.Backend.Tests/Modules/Forecasting/Application/FeatureForecastContextReaderTest.cs` |

## Wave: DESIGN / [REF] Patterns weighed

| Pattern | Verdict | One line |
|---|---|---|
| Query port per capability (CQRS-lite read side) | Chosen | Same store; one read layer; callable by C1 |
| Strategy per unit kind (S9) | Chosen | Two keyspaces differ; one interface hides it from callers |
| Closed result type `OverTimeAnswer<T>` | Chosen | Refusals are outcomes, not exceptions or nulls; ordering is testable |
| Value object `ThroughputView` | Chosen | Parsing "filtered" lives once and is unit-testable |
| One "UnitMetricsFacade" over all metrics | Rejected | God object; five reasons to change; would hide module boundaries |
| MediatR-style query handlers | Rejected | New framework for no second caller kind |
| Shared base class for Team and Portfolio controllers | Rejected | Look-alike code, different keyspaces; inheritance would force one shape (risk 2) |
| Open/closed registry of kinds by level number | Rejected | DL13: nothing branches on a level number |
| Passing `Team` or `Portfolio` to ports | Rejected | C1 serves every level through one controller (DD28) |
| Domain events | Not applicable | Pure reads |

## Wave: DESIGN / [REF] Hexagonal summary

```
 HTTP (driving)         Application: query ports (new)                 Driven
 TeamMetricsController  --> IChartBlackoutDays ----------------------> IBlackoutPeriodService (OrgSetup)
 PortfolioMetrics-      --> IThroughputViewQuery -------------------> ITeamMetricsService --> IThroughputFilter
   Controller           --> IOverTimeHistory -----------------------> 3 existing series ports, IUnitReader
 (C1 unit controller)   --> IBlockedHistoryQuery --+ leaf / upper --> blocked-transition repos, snapshot repo
                        --> IFeatureForecastContext (Forecasting) --> IItemForecastReader, IBlackoutPeriodService, IUnitReader
 new: the five ports and their classes   modified: the two controllers (shrink)   unchanged: I*MetricsService, routes, DTOs, series ports
```

## Wave: DESIGN / [REF] DEVOPS answers

- Usage-data event: N/A, because no user-visible capability is added; nothing a user does is to be counted.
- Platform risk: none (no deployment, no migration, no config, no `Program.cs` change; if the S6 registrations need `Program.cs`, they go in the module registration classes, `FlowMetricsModule.cs` and `ForecastingModule.cs`, so the full integration suite is not forced).
- Mutation: after the last slice, on frozen code, `/mutation-testing`; touched code at 80 percent or more; the Stryker config names `Tests.Acceptance.<Feature>` if acceptance scenarios are added.
- Time: each new test in the default budget; no derogation requested; no infrastructure suite.

## Wave: DESIGN / [REF] Test substrate (fast lane)

| Slice | Driving port of the oracle | Substrate | Runner argv |
|---|---|---|---|
| S6 | `IChartBlackoutDays` | `new` with a stub `IBlackoutPeriodService` | `dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ChartBlackoutDaysTest"` |
| S7 | `IThroughputViewQuery` | `new`, Moq | same, `~ThroughputViewQueryTest` |
| S8 | `IOverTimeHistory` | `new`, Moq of the series ports and `IUnitReader` | `~OverTimeHistoryTest` |
| S9 | `IBlockedHistoryQuery` | `ServicePortHarness` (in-process SQLite) | `~BlockedHistoryQueryTest` |
| S10 | `IFeatureForecastContext` | `new`, Moq | `~FeatureForecastContextReaderTest` |

Whole-fast-loop: `Lighthouse.Backend/Test-Fast.ps1`. Existing controller tests (`API/TeamMetricsControllerTest.cs`, `API/PortfolioMetricsControllerTests.cs`, 98 and 90 cases) already run without a host; their behaviour cases move to the port tests, one HTTP-shape case per endpoint stays. Host rows that touch these routes (the `API/Integration/BlockedItems` family and the metrics integration tests listed in `HostUsersStillToMove`) move down in S9 where S9 touches them.

## Wave: DESIGN / [REF] Checker decisions, closure and limits

- No model for the blocked-history read, the window checks or the view choice: each is a pure function of its arguments (and, for S9, of a stored read) with no shared state, no multi-step protocol, no concurrency or crash window. Covered by finite examples and by properties (see laws).
- Liveness: no liveness claim, because every port is a synchronous read that returns or throws.
- Agda, Quint, TLA+: not run, no state machine claim. Not a waiver of any claim.
- Type strength: C# nullable annotations and sealed result types; the series answer is a closed sum; a `Team` can still be passed to a port that takes `Unit` (it is a `Unit`); an upper `Unit` passed to a leaf-only port cannot compile (takes `Team`). Bypass: reflection and a hand-built `Unit` subtype (none exists outside `Team` and `Portfolio`).
- Preserved behaviour that looks odd and is kept on purpose: existence of an upper unit is read with `FindPortfolio` (level-blind) exactly as today; C1 may tighten it.
- Follow-up for S12b (not this Story): `FeatureListRows` uses `IFeatureForecastContext`.

## Wave: DESIGN / [REF] Review corrections

- ADR: the convention ADR is ADR-298 (nwdes numbers feature ADRs by prefix and cannot take a number in the lowercase adr-NNN series). It supersedes the first draft ADR-017, whose file ADR-017.md stays as the superseded record and collides by number with adr-017-transition-capture-dispatch.md; the maintainer may rename at merge to adr-298-read-side-query-port.md (series last used 297, 293 to 296 reserved by Epic 6455).
- Call sites of the blackout helpers: Team 8, Portfolio 10 in the controllers (the extension body line adds one each).
- Taking the concrete `Team` in the leaf-only throughput port overrides the DISCUSS wording "never Team or Portfolio". It is a proposal for the maintainer to confirm: an upper unit has no answer to give, and C1 refuses it before the call.
- ADR-059's "Because" text names the controllers; S6 amends it together with the retargeted rule.
- S7 mapping per method (not one filter mode): `Throughput` and `ProcessBehaviour` with `Unfiltered` call the no-mode overloads (team setting); `PredictabilityScore` with `Unfiltered` calls the mode overload with `SkipFilter`; `Filtered` calls the mode overload with `ApplyFilter` for all three. The S7 oracle asserts both unfiltered cases.
- Host test files that call a metrics route. Method: from `Lighthouse.Backend/Lighthouse.Backend.Tests`, `grep -rlE "(teams|portfolios)/[^\"]*/metrics|/metrics/|TeamMetricsController|PortfolioMetricsController" .` (excluding obj and bin): 53 files, 38 under `API/Integration`. The count differs from the 37 and 51 of the review only by the pattern; each slice's acceptance designer re-runs this command at dispatch and keeps the files its slice touches. Assignment by slice (by folder or name): S6 `RunChartPayloadContractIntegrationTest`, `RecurringBlackoutRulesChartOverlayIntegrationTest`, `ForecastFilterThroughputChartIntegrationTest`; S7 `ForecastFilterThroughputChartIntegrationTest`; S8 `PercentilesOverTime/*`; S9 `BlockedItems/*`, `Staleness/StaleWorkItemsAcceptanceTest`; S10 `FastWithManyFeatures/*`, `NamedCycleTimePortfolioIntegrationTest`, `TeamFeatureSize/*`. The rest (age in state, cumulative state, flow efficiency, named cycle time, SLE risk, reports, time in state, usage data, wire contracts, architecture tests) call routes whose logic does not move and stay as they are.

## Wave: DELIVER / [REF] Host decisions (2026-12-15, maintainer away; recommended option taken)

1. The throughput port takes the leaf unit (the leaf-unit abstraction used by `ILeafUnitRefresh` and `LeafUnitRefresh`), not the concrete `Team`. This settles the open proposal in DESIGN and follows DL13 and DL14.
2. `TeamMetricsController` and `PortfolioMetricsController` keep their class names. They only forward, are deprecated, and #6749 removes them.
3. The convention ADR is `docs/product/architecture/adr-298-<slug>.md`, renamed from `adr-298-a-read-side-query-port-composes-the-answer-a-route-serves.md` in S6 (numbers 293 to 296 are reserved for Epic 6455). S6 fixes every reference.
4. S6's acceptance designer first re-measures the stale counts in `architecture.md` (blackout call sites, test files) and diffs Portfolio's blackout and reconciliation copies against Team's. If they are not identical, it records the difference and the slice keeps each behaviour as it is: no behaviour change.
5. Rigor profile: standard. Acceptance designer, crafter and architect run on sonnet; every reviewer and the examiner on haiku.
6. No property-based test package is added. The seeded enumeration of 160 cases in `ChartBlackoutDaysTest` stands as the property observation for the blackout law.

## Wave: DELIVER / [REF] Maintainer decisions check at finalize (2026-12-15)

DL21 and host decisions 1 to 6 were checked against what shipped; no departure. Decision 1: the throughput port takes the
parameter `leafUnit` typed as the concrete `Team`, because the code holds no other leaf-unit type; the host confirmed this
is the intended outcome. Whole-candidate review accepted (three non-blocking findings open with owners); EXAMINE accepted
with every row waived by the host in the maintainer's name, coverage cited; full gates as of S10 (19196 passed), nothing but
records and docs after it.
