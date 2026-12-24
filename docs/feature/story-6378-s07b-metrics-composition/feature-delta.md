# Feature: story-6378-s07b-metrics-composition

Story #6378 · S07b `BaseMetricsService` inheritance → composition · Epic #6508 (Thin services and controllers) · catalogue Epic #6264

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-22-s07b-metrics-composition.md`](../epic-6264-modular-monolith/slices/slice-22-s07b-metrics-composition.md) (with its update after S03b)
- Decision record: [ADR-302](../../product/architecture/adr-302-flow-metrics-share-named-calculators-not-a-base-class.md) (Proposed)
- What waits for it: Story #6963, Flow metrics move to GraphQL (hard, on the board)

DISCUSS: covered at Epic level (Wave Decisions D-6264-3 and D-6264-4; "How to pick up a Story", step 2); waves start at DESIGN.

DESIGN run 2026-12-24 at `81e783442`, in a worktree, docs only. Every decision is **RECOMMENDED** until the maintainer's DESIGN
hold. No production code was changed. Code facts were read from the files and counted with `git grep`, so they are text matches;
`code-fact` is not used on this machine.

## Wave: DESIGN / [REF] Inherited

Linked, not copied:

- Catalogue: How to pick up a Story, Story S07b, Cross-Cutting Impact Checklist, Outcome KPIs (KPI 6, KPI 12), Wave Decisions,
  Improvement log (S02, S03b, S03c, S05f, S06).
- ADR-270 "Role names instead of `*Service`" and Decision 6 (layout); ADR-268 (lists compared both ways, never loosened);
  ADR-298 (query ports compose, metrics services compute and cache); ADR-292 (only the owner writes).
- ADR-021, ADR-024, ADR-054 and ADR-061: the per-state calculations stay independent and off every interface. ADR-302 keeps
  those rules and replaces only the place they name, "a protected helper on `BaseMetricsService`".

## Wave: DESIGN / [REF] DoR re-run (2026-12-24)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | One abstract class of 1,498 lines holds six unrelated concerns; a change to it changes both metrics services. |
| 2 Persona | PASS | `lighthouse-maintainer` and the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real members and callers below. |
| 4 UAT | PASS (catalogue) | Three CI-observable criteria; the acceptance designer writes the scenarios in DELIVER. |
| 5 AC from UAT | PASS | They map to the Elevator Pitch "After". One is not met as the catalogue words it: see D8. |
| 6 Right-sized | PASS by waiver | The brief says M. Re-measured it is **L**: five slices of at most a day, one nwdes feature. |
| 7 Technical notes, cross-cutting | PASS | Answered below. |
| 8 Dependencies | PASS | Soft S02 #6358 and S05f #6374, both Closed. No hard dependency, no gate. |
| 9 Outcome KPIs | PASS | KPI 6 (S107 suppressions, unchanged) and KPI 12 (mutation). |

## Wave: DESIGN / [REF] Baseline re-count (2026-12-24)

| Measure | Brief / catalogue | Today |
|---|---|---|
| `BaseMetricsService.cs` | no number | **1,498** lines, 55 `protected` members |
| Classes deriving from it | "Team and Portfolio services" | `TeamMetricsService` (853 lines) and `UpperUnitMetricsService` (742 lines, renamed by Epic #6455); two test subclasses |
| Constructor parameters | "S107 suppression" | Team **11**, suppressed; upper unit **8**, *not* suppressed (see the finding below) |
| Files with an S107 suppression (KPI 6) | 17 | **20** on the list in `WorkItemRefreshShapeArchUnitTest` |
| Test files naming the base class | not in the brief | **25**: 21 architecture files, of which 12 use it only to find the assembly or register it, and 4 others |
| Test construction sites of the two services | not in the brief | **17** in 12 files, all handing over a mocked `IServiceProvider` |
| Test wirings that build a metrics service without registering `IHowManyForecaster` | not in the brief | at least **7** (three Cycle Time outlier classes, `FeatureWipIsANumberTest`, `OneHolderPerItemTest`, `RefreshesStayTheSameTest`, `TeamMetricsFollowTheTeamRefreshTest`) |
| Mutation score (S02 baseline, without the host tests) | "held" | base 67.75 %, Team 30.58 %, upper unit 27.60 % |

**Finding: deleting the base class makes S107 fire on `UpperUnitMetricsService`.** The analyzer does not count constructor
parameters that are passed on to a base constructor. Checked on 2026-12-24 with SonarAnalyzer 10.38.0.16364 on a scratch
project: eight parameters of which three go to a base raise nothing, eight on their own raise S107. Without a design answer the
Story would add a suppression instead of removing one. D5 answers it.

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] Behaviour-free: routes, DTO shapes, answers, cache keys, cache lifetimes and domain-event reactions unchanged. Existing
      tests stay green unmodified, apart from construction sites, wirings and tests that move with their code.
- [ ] Ratchet in the same commit range that makes it pass; inline lists, compared both ways, never loosened.
- [ ] Moves separate from edits (`refactor(metrics): move …`, then the edit).
- [x] Every number re-counted before designing.
- [ ] Mutation per slice on frozen code: no survivor or uncovered mutant added in moved code, 80 % or more on new code.
- [ ] `ARCHITECTURE.md` §6 ("`BaseMetricsService` and subclasses"), `brief.md`, `c4-diagrams.md` and ADR-270 updated in the
      same change; ADR-021, 024, 054 and 061 point to ADR-302.
- [ ] One context at a time: only Flow metrics changes.
- [ ] Names follow the glossary; nothing new is named after Team or Portfolio.
- [ ] Cross-cutting answers below re-checked before close-out.
- [ ] No release note. No performance claim, so no before/after timing.

## Wave: DESIGN / What the base class holds today

| Concern | Members | Needs |
|---|---|---|
| Cache | `GetFromCacheIfExists`, `InvalidateMetrics` (70 reads in the two services) | the process-wide cache, a lifetime |
| State history | grouping transitions, the state on a day, age in state, cumulative state time, flow efficiency, named Cycle Time windows | nothing: pure |
| Period comparisons | the eight `Build…InfoDto` builders | nothing: pure |
| Counting per day | throughput, arrivals, WIP and age per day, closed in a range | the instance's calendar |
| Process behaviour charts and Cycle Time samples | baseline, chart builders, outliers, named populations, estimation charts | the instance's calendar, `EstimateNormalizer` |
| Predictability | one method | the How-many forecast |

The brief's hypothesis **holds**: these are cohesive concerns, and both services use nearly all of them in the same way. It
also found copies the base class did not prevent: `IntersectsWindow` and `IsInFlightAtWindowEnd` are identical in both services.

## Wave: DESIGN / [REF] Decisions

| # | Decision | Why |
|---|---|---|
| D1 | **Pure rules go to the module's `Domain` as static calculators**: `StateHistory` (the one walk over the transitions), `AgeInStateCalculator`, `CumulativeStateTimeCalculator` (with the flow-efficiency fold and the two copied window checks), `NamedCycleTimeCalculator`, `PeriodComparison`. | They need no collaborator. `Domain` may reach only the kernel and the module's contracts, and a rule already checks it. |
| D2 | **Rules that need the calendar go to `Application`**: `DailyCounts`, `ProcessBehaviourCharts`, `CycleTimeSamples`, `EstimationCharts`. Each service builds them from its clock; they are not injected and get no interface. | `ILighthouseClock` is not allowed in `Domain`. They are fixed rules with one implementation, so injecting them would only lengthen the constructors. |
| D3 | **`MetricsCache`** (entity, identifier, calculation) replaces the two cache members. `UnitMetricsCaches` is injected and hands one out for leaf units and one for upper units, reading that level's refresh interval at the moment the service is built. | Same keys, same lifetime, and the same single settings read per service as today. It replaces two parameters: the settings service and the service provider. |
| D4 | **`IHowManyForecaster` is injected, the service provider goes.** | The lazy lookup here protects nothing: `ForecastingAnswersToFlowMetrics`, which answers it, is already injected as `ITeamForecastWindow`, and it does its own late lookup of the forecast service. |
| D5 | **`LeafUnitItems` and `UpperUnitItems`** read a unit's items with their state history. Each joins the item repository and its transition repository. | Every history read needs both. It brings the upper-unit service to 7 parameters, so no new suppression. The names follow `LeafUnitBlockedHistory` and `UpperUnitBlockedHistory`. |
| D6 | **The refresh reaction saves, not the metrics service.** `TeamDataRefreshedTeamMetricsUpdateHandler` drops the cached metrics, sets the update time and saves through `IUnitStore.SaveChanges`, in that order. `UpdateTeamMetrics` leaves `ITeamMetricsService`. | The update time belongs to the unit, whose write port is `IUnitStore`; today it is saved through the Work Item repository. The handler is the only production caller, and the metrics contract becomes read and invalidate only. Both paths save the same scope's context. |
| D7 | **The late lookup inside `ForecastingAnswersToFlowMetrics` stays.** | S03c's record says it goes with S07b. It cannot: the forecast service needs the Team metrics, which need the forecaster. Cutting that loop means splitting How-many out of `ForecastService`, which is Forecasting's change and touches 33 test files that name the port. The record is corrected at close-out. |
| D8 | **`TeamMetricsService` keeps its S107 suppression**, 11 → 10 parameters. | Below 7 it needs a split by capability, not more grouping. Story #6963 will cut the reads by chart, and #6380 owns the remaining suppressions. The brief allows this; the catalogue's Elevator Pitch does not, so it is question Q1. |

### Constructors after the Story

- `UpperUnitMetricsService` (7): logger, `UpperUnitItems`, `UnitMetricsCaches`, `IHowManyForecaster`, clock, `ItemSizes`, outlier definition.
- `TeamMetricsService` (10): logger, `LeafUnitItems`, `IFeatureRepository`, `UnitMetricsCaches`, `IHowManyForecaster`,
  `IBlackoutPeriodService`, `IThroughputFilter`, `ITeamForecastWindow`, clock, outlier definition.

### Reuse analysis

| Responsibility | Choice | Reason |
|---|---|---|
| Percentiles, XmR limits, baseline checks, SLE risk | REUSE | `PercentileCalculator`, `XmRCalculator`, `BaselineValidationService`, `SleRiskCalculator` stay as they are |
| Cache key | REUSE | `MetricsCacheKey` |
| Saving a unit | REUSE | `IUnitStore` |
| Calculators and samples of D1 and D2 | CREATE_NEW by moving | The base class is their only home today and is deleted |
| Cache access | CREATE_NEW | `Cache<,>` knows neither owners nor lifetimes per level |
| Items with history | CREATE_NEW | The repositories each hold one half; ADR-270 keeps their named reads |

### Alternatives rejected

- **One injected `MetricsCalculations` facade.** The base class under another name.
- **An interface per calculator.** One implementation each, and ADR-021 and ADR-024 forbid exactly that promotion.
- **One generic metrics service for both levels.** Attractive after Epic #6455, but the two read different items and cache under
  different identifiers. It changes contracts, so it belongs to #6963.
- **Extension methods on the clock.** Hides the calendar the comments insist on naming.

## Wave: DESIGN / [REF] Rules, restated

| Rule today | After |
|---|---|
| Cumulative, flow-efficiency, age-in-state and named helpers are `protected` on `BaseMetricsService` | They are declared on their one `Domain` calculator, on no interface, and only the two metrics services call them |
| Cumulative helpers never call the age-in-state helper | `CumulativeStateTimeCalculator` and `AgeInStateCalculator` do not depend on each other |
| No second transition walk outside `BaseMetricsService` | No second walk outside `StateHistory` |
| Both estimation builders read through `EstimatesOf` | Same rule, on `EstimationCharts` |
| Lists naming the base class or a service (`CategoryListOwnershipGuardTest`, `TimeInStateSeamArchUnitTest`, `WorkItemTransitionSoleWriterArchUnitTest`, `FeatureTransitionSoleWriterArchUnitTest`, `WritesIntoAnotherContextsTable`, module layout, test placement) | Each entry moves to the type that now holds the code; the old key leaves in the same commit; no list grows |
| **New, shrinking from S1** | The members left on `BaseMetricsService`, listed by name; S5 replaces the list with "the type does not exist" |
| **New, S1** | No type in Flow metrics' `Application` takes `IServiceProvider`, except the listed `OverTimeFillTarget` |

## Wave: DESIGN / [REF] Claims and how each is checked

| Claim | Checked by |
|---|---|
| Every Flow metrics answer is identical before and after | `metrics-answers-compare <parent of S1> HEAD` after each slice. It captures every Flow metrics API answer on both revisions; in #6386 it matched on 366 responses. This carries the proof, because the unit tests alone would miss much in the two services. |
| Cache keys and lifetimes are unchanged | `MetricsCacheKeyTest` unmodified; new unit tests on `MetricsCache` for hit, expiry per level and invalidating one owner only |
| Cached metrics are dropped before the save; a failed save leaves the refresh succeeded and the Team due again | Quint model `story-6360-s03b-c-edge-and-rules/models/team_refresh_reactions.qnt`, module `c1`. D6 keeps its order. Re-run 2026-12-24 with `quint run`, seed 7, 5,000 samples, 12 steps: no violation of `MetricsFailureLeavesRefreshOkAndSaveUndone`, `ReadersNeverSeeStaleMetrics`, `SuccessfulSaveIsKept`. Bound to the code by `TeamMetricsFollowTheTeamRefreshTest` and `DomainEventHandlerOrderPinTest`. |
| The container can build both services | The wirings of the port tests and the host start-up tests |
| The calculators keep their laws (percentiles never fall along the workflow; cumulative items add up to their bar) | The existing tests, moved with the code |

No new state or concurrency is introduced, so there is no new model.

## Wave: DESIGN / [REF] Slices

One nwdes feature. Every slice leaves `main` releasable.

| Slice | Delivers | Ratchet |
|---|---|---|
| **S1** Cache and forecaster | `MetricsCache`, `UnitMetricsCaches`, injected `IHowManyForecaster`. First, one test builder for the 17 construction sites, as its own commit, so later slices change one place. | No service provider in `Application`; list of members left on the base class |
| **S2** State history | The four state and named Cycle Time calculators in `Domain`, the copied window checks once, `BaseMetricsServiceTests` and `BaseMetricsServiceNamedCycleTimeTest` moved to them | The four seam rules restated; members list shrinks |
| **S3** Counting and comparing | `DailyCounts`, `PeriodComparison` | Members list shrinks |
| **S4** Charts and Cycle Time samples | `ProcessBehaviourCharts`, `CycleTimeSamples`, `EstimationCharts` | Estimate rule restated; members list is empty |
| **S5** The base class goes | `LeafUnitItems`, `UpperUnitItems`, the save in the reaction, `BaseMetricsService` deleted, documents updated | The type does not exist; sole-writer lists re-keyed; no new S107 suppression |

S1 comes first because it touches every construction site. S2 to S4 could swap. S5 must be last.

**Tests touched on purpose.** S1: construction sites and the wirings that lack the forecaster. S2: the two base-class test
files. S5: the 9 calls of `UpdateTeamMetrics` in 7 test files, which move to the handler or publish the event.

**Expensive tests in the area.** Not planned yet: the host-starting classes on Flow metrics answers are to be listed with their
cost from the latest `test-timings-backend` artifact at the start of DELIVER, as CLAUDE.md allows.

## Wave: DESIGN / [REF] Cross-cutting

| Question | Answer |
|---|---|
| Contexts (ADR-270) | Flow metrics only. No new concept, event or context. One use of an existing edge changes: Flow metrics → Organisation set-up through `IUnitStore`, a published contract. |
| UI surface, sketches, loading and failure looks | N/A, nothing visible changes |
| RBAC | N/A, no route or guard changes |
| Lighthouse-Clients, website | N/A, no API or product change |
| Slow connection | N/A, no new fetch |
| Migrations | None |
| Frontend mirror (FE4) | Not here. FE4 follows the same split: pure calculators, a cache, items per level. |

## Wave: DESIGN / [REF] Risks

1. **A wiring that lacks the forecaster fails when the service is built, not on first use.** S1 fixes the known test wirings; the product registers it in `Program.cs`.
2. **Low mutation scores in the two services** hide a slip in a moved call. The answers comparison after each slice covers it.
3. **Parallel work.** Story #6870, in another worktree, edits `WritesIntoAnotherContextsTable`; S5 re-keys three lines there. Expect a small merge.

## Open questions for the maintainer

- **Q1** `TeamMetricsService` keeps its S107 suppression for #6380 (D8). Recommended: yes.
- **Q2** The save moves into the refresh reaction and `UpdateTeamMetrics` leaves the contract (D6). Recommended: yes.
- **Q3** The late lookup in Forecasting stays and the S03c note is corrected (D7). Recommended: yes.

## Hold

DESIGN ends here. DEVOPS starts after the maintainer has reviewed the slices and answered Q1 to Q3.
