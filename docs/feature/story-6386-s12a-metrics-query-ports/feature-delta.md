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
| `GetBlackoutDayIndicesArray`, `AnnotateBlackoutDays` | Identical private copies in both. Call sites: Team 9, Portfolio 11 | shared |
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
