# Feature: story-6378-s07b-metrics-composition

Story #6378 · S07b `BaseMetricsService` inheritance → composition · Epic #6508 (Thin services and controllers) · catalogue Epic #6264

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-22-s07b-metrics-composition.md`](../epic-6264-modular-monolith/slices/slice-22-s07b-metrics-composition.md) (with its update after S03b)
- Decision record: [ADR-302](../../product/architecture/adr-302-one-metrics-service-serves-every-unit.md) (Proposed)
- What waits for it: Story #6963, Flow metrics move to GraphQL (hard, on the board)

DISCUSS: covered at Epic level (Wave Decisions D-6264-3 and D-6264-4; "How to pick up a Story", step 2); waves start at DESIGN.

DESIGN run 2026-12-24 at `81e783442`, in a worktree, docs only. Rewritten the same day after the maintainer's review of the first
version, which had kept one metrics service per kind of unit. No production code was changed. Code facts were read from the files and counted with `git grep`, so they are text matches;
`code-fact` is not used on this machine.

## Wave: DESIGN / [REF] Maintainer decisions (2026-12-24)

| # | Decision |
|---|---|
| M1 | There is **no metrics service per kind of unit**. One `IUnitMetrics` serves any unit; `ITeamMetricsService` and `IUpperUnitMetricsService` go. |
| M2 | The Story is delivered in **two parts**, A and B, each releasable on its own. |
| M3 | The save after a refresh moves into the refresh reaction (D6). |
| M4 | The late forecast lookup inside Forecasting stays (D7). |
| M5 | **All levels answer alike. A difference counts as an error until a reason for it is shown.** |
| M6 | The predictability score follows the leaf unit's rule on every level. It changes numbers, so it is a fix of its own, committed **before A1** without an ADO item; the slices stay behaviour-free. |
| M7 | One Story, two nwdes features. The slices of both parts and ADR-302 are accepted. |
| M8 | **Team and Portfolio are not the names any more.** Code and tests a slice touches are renamed to unit, leaf unit, upper unit and level. What the slice does not touch stays. |
| M9 | A cached metric is keyed by **level and id**. |
| M10 | Rigor: A1, A4 and A5 `thorough` (crafter and acceptance designer `opus`, reviewers `sonnet`); A2, A3 and B1 to B4 `standard` (`sonnet`, `haiku`). |
| M11 | DELIVER runs in AFK mode over Parts A and B: mutation testing per slice, each slice pushed once its gates are green, no review windows. This replaces the hold after Part A. |

## Wave: DESIGN / [REF] Inherited

Linked, not copied:

- Catalogue: How to pick up a Story, Story S07b, Cross-Cutting Impact Checklist, Outcome KPIs (KPI 6, KPI 12), Wave Decisions,
  Improvement log (S02, S03b, S03c, S05f, S06).
- ADR-270 "Role names instead of `*Service`" and Decision 6 (layout); ADR-268 (lists compared both ways, never loosened);
  ADR-298 (query ports compose, metrics services compute and cache); ADR-292 (only the owner writes).
- ADR-021, ADR-024, ADR-054 and ADR-061: the per-state calculations stay independent and off every interface. ADR-302 keeps
  those rules and replaces only the place they name, "a protected helper on `BaseMetricsService`".
- ADR-301 rule 3: an operation exists once, for units on every level. M1 brings the backend to that before #6963 adds the schema.

## Wave: DESIGN / [REF] DoR re-run (2026-12-24)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | One abstract class of 1,498 lines holds six unrelated concerns; a change to it changes both metrics services. |
| 2 Persona | PASS | `lighthouse-maintainer` and the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real members and callers below. |
| 4 UAT | PASS (catalogue) | Three CI-observable criteria; the acceptance designer writes the scenarios in DELIVER. |
| 5 AC from UAT | PASS | They map to the Elevator Pitch "After", the S107 suppression included (D8). |
| 6 Right-sized | PASS by waiver | The brief says M. With M1 it is **L**: two nwdes features, five and four slices. |
| 7 Technical notes, cross-cutting | PASS | Answered below. |
| 8 Dependencies | PASS | Soft S02 #6358 and S05f #6374, both Closed. No hard dependency, no gate. |
| 9 Outcome KPIs | PASS | KPI 6 (S107 suppressions, one fewer) and KPI 12 (mutation). |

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
| Files naming one of the two service contracts | not in the brief | 34 in production, the contracts and services included; **120** test files, 48 of them with mocks |
| Mutation score (S02 baseline, without the host tests) | "held" | base 67.75 %, Team 30.58 %, upper unit 27.60 % |

**Finding: deleting the base class makes S107 fire on `UpperUnitMetricsService`.** The analyzer does not count constructor
parameters that are passed on to a base constructor. Checked on 2026-12-24 with SonarAnalyzer 10.38.0.16364 on a scratch
project: eight parameters of which three go to a base raise nothing, eight on their own raise S107. Without a design answer the
Story would add a suppression instead of removing one. D5 answers it.

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [x] Behaviour-free: routes, DTO shapes, answers, cache lifetimes and domain-event reactions unchanged. Cache keys are
      in memory only and may change their spelling, never whose entry is whose. Existing
      tests stay green unmodified, apart from construction sites, wirings and tests that move with their code.
- [x] Ratchet in the same commit range that makes it pass; inline lists, compared both ways, never loosened.
- [x] Moves separate from edits (`refactor(metrics): move …`, then the edit).
- [x] Every number re-counted before designing.
- [x] Mutation per slice on frozen code: no survivor or uncovered mutant added in moved code, 80 % or more on new code.
- [x] `ARCHITECTURE.md` §6 ("`BaseMetricsService` and subclasses"), `brief.md`, `c4-diagrams.md` and ADR-270 updated in the
      same change; ADR-021, 024, 054 and 061 point to ADR-302.
- [x] One context at a time: only Flow metrics changes; other modules only switch the contract they call (B3).
- [x] Names follow the glossary; nothing new is named after Team or Portfolio.
- [x] Cross-cutting answers below re-checked before close-out.
- [x] No release note. No performance claim, so no before/after timing.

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

## Wave: DESIGN / [REF] What really differs between the levels

Read method by method from both services and judged by M5. Everything not listed is the same code twice. A difference found later
is added here and judged the same way, not merged away silently.

| # | Difference today | Verdict | In the unit service |
|---|---|---|---|
| L1 | Leaf units read Work Items and their history; upper units read Features and theirs | Reason: two tables | An item reader per level behind `UnitItems` |
| L2 | The cache lifetime is the refresh interval of the unit's kind | Reason: two settings | `UnitMetricsCaches` picks it by level |
| L3 | A leaf unit's predictability score leaves out blackout days; an upper unit's does not | **Error**, fixed before A1 (M6). `docs/settings/calendar.md` promises that forecasts skip blackout days for every Team and Portfolio | One rule: leave out blackout days, then apply the unit's throughput filter if it has one. Only leaf units have that setting |
| L4 | State on a past day: Work Items are handed out as copies carrying it; for Features it comes as a separate answer | Same result, two techniques | The lists stay typed per level (D5) |
| L5 | A leaf unit counts its own share of a Feature; an upper unit counts the whole item | Reason: a Feature can be shared by several leaf units. Both leave out Features without real work | `UnitSizeMetrics` picks the size reader by level |
| L6 | Not cached: an upper unit's arrivals chart and named Cycle Time list | No reason: the sibling charts are cached | Cached on every level |
| L6b | Not cached: a leaf unit's size percentiles and their comparison | Reason: a refresh of the upper unit changes them and does not clear the leaf unit's cache | Stays uncached for leaf units |
| L7 | Leaf only: throughput filter modes, forecast inputs, created items, Features worked on, Features with open work, SLE risk | Reason for all but SLE risk: they are about generating throughput. SLE risk on upper units is a missing feature, not part of this Story | Classes of their own that take a leaf unit |
| L8 | Upper only: size process behaviour chart, size against estimate | Missing on leaf units, not part of this Story | In `UnitSizeMetrics` |
| L9 | With nothing closed, the Cycle Time percentiles are four zeros on a leaf unit and an empty list on an upper unit | Error (maintainer, 2026-12-24): empty on every level | Fixed on its own on 2026-12-24, after A2, for named Cycle Times as well |
| L10 | An upper unit measured time in state on copies without the creation date | **Error**, fixed before A1. A measure that starts in a To Do state counts from creation | One rule on every level |
| L11 | An upper unit measured named Cycle Times on copies without the current state | **Error**, fixed before A1. An item without a recorded state change is measured from the state it is in | One rule on every level |

L1, L2, L3, L5 and L6b are pinned by a test on both levels before the code is merged.

**Trap: the cache key.** `MetricsCacheKey` names the owner by the *compile-time type* the caller passes. A method that takes a
`Unit` would write `Unit_3_…` for Team 3 and for Portfolio 3, and one would be served the other's numbers. A1 therefore builds the
key from the unit's `UnitId` (level and number) before anything takes a `Unit`. Unit numbers do not make this unnecessary: since
Epic #6455 new units take their number from one counter for all levels, but units that existed before kept theirs (ADR-293), so an
upgraded installation can hold a Team 3 and a Portfolio 3 for good.

## Wave: DESIGN / [REF] Decisions

| # | Decision | Why |
|---|---|---|
| D1 | **Pure rules go to the module's `Domain` as static calculators**: `StateHistory` (the one walk over the transitions), `AgeInStateCalculator`, `CumulativeStateTimeCalculator` (with the flow-efficiency fold and the two copied window checks), `NamedCycleTimeCalculator`, `PeriodComparison`. | They need no collaborator. `Domain` may reach only the kernel and the module's contracts, and a rule already checks it. |
| D2 | **Rules that need the calendar go to `Application`**: `DailyCounts`, `ProcessBehaviourCharts`, `CycleTimeSamples`, `EstimationCharts`. The service that uses them builds them from its clock; they are not injected and get no interface. | `ILighthouseClock` is not allowed in `Domain`. They are fixed rules with one implementation. |
| D3 | **`MetricsCache`** replaces the two cache members, and its key names the unit by level and number. `UnitMetricsCaches` is injected and gives a unit the cache with its level's lifetime. | Closes the trap above. It replaces two parameters: the settings service and the service provider. |
| D4 | **`IHowManyForecaster` is injected, the service provider goes.** | The lazy lookup here protects nothing: `ForecastingAnswersToFlowMetrics`, which answers it, is already injected as `ITeamForecastWindow`, and does its own late lookup. |
| D5 | **`UnitItems`** answers for any unit what the charts need (items done, items in progress or done, all items, each with its history) and picks `LeafUnitItems` or `UpperUnitItems`. Lists of the items themselves (closed, in progress, blocked-eligible, Cycle Time data) stay on those two, typed as Work Item or Feature. | The charts only need what both kinds share. The lists become different rows on the screen; the GraphQL move can unify them with its own types. |
| D6 | **The refresh reaction saves, not the metrics service** (M3). `TeamDataRefreshedTeamMetricsUpdateHandler` drops the cached metrics, sets the update time and saves through `IUnitStore.SaveChanges`, in that order. | The update time belongs to the unit, whose write port is `IUnitStore`. The handler is the only production caller. Both paths save the same scope's context. |
| D7 | **The late lookup inside `ForecastingAnswersToFlowMetrics` stays** (M4); the S03c record that says otherwise is corrected at close-out. | The forecast service needs throughput, which needs the forecaster. Cutting that loop means splitting How-many out of `ForecastService`. |
| D8 | **`IUnitMetrics`** has each metric once, taking a `Unit`: throughput, arrivals, WIP, age, Cycle Time, state time, flow efficiency, predictability, their charts and comparisons, and dropping a unit's cache. **No S107 suppression is left.** | M1. The leaf-only and size parts are classes of their own, so no method refuses a level. |
| D9 | **Expand, then contract.** Part A puts the two old contracts on top of `IUnitMetrics` as thin forwarders; Part B moves the callers and deletes them. | 30 production files and 120 test files use the old contracts. One step would be a change nobody can review. |

### The classes after the Story

| Class | Serves | Constructor |
|---|---|---|
| `UnitMetrics : IUnitMetrics` | any unit | 7: logger, `UnitItems`, `UnitMetricsCaches`, `UnitThroughput`, `IHowManyForecaster`, clock, outlier definition |
| `UnitThroughput : IUnitThroughput` | any unit; filter modes for a leaf unit | 5: `UnitItems`, `UnitMetricsCaches`, `IBlackoutPeriodService`, `IThroughputFilter`, clock |
| `UnitSizeMetrics : IUnitSizeMetrics` | any unit | 5: `UnitItems`, `UnitMetricsCaches`, `ItemSizes`, `IFeatureRepository`, clock |
| `SleRisk`, `WorkOnFeatures` | leaf unit | few each |
| `LeafUnitItems`, `UpperUnitItems` | one level each | item repository and its transition repository, clock |

`PercentileFamilies` and `WithinSleFamilies`, which hold the same list once per kind of unit, become one list each in Part B.
Names of the leaf-only classes may still change in their slice.

### Reuse analysis

| Responsibility | Choice | Reason |
|---|---|---|
| Percentiles, XmR limits, baseline checks, SLE risk | REUSE | `PercentileCalculator`, `XmRCalculator`, `BaselineValidationService`, `SleRiskCalculator` stay as they are |
| Cache key | REUSE | `MetricsCacheKey` |
| Saving a unit | REUSE | `IUnitStore` |
| Calculators and samples of D1 and D2 | CREATE_NEW by moving | The base class is their only home today and is deleted |
| Cache access | CREATE_NEW | `Cache<,>` knows neither owners nor lifetimes per level |
| Items with history | CREATE_NEW | The repositories each hold one half; ADR-270 keeps their named reads |
| Metrics for any unit | REPLACE | One `UnitMetrics` replaces the two services |
| Estimation input | REUSE | `UnitOnItsConnection` is already the common base |

### Alternatives rejected

- **One injected `MetricsCalculations` facade.** The base class under another name.
- **An interface per calculator.** One implementation each, and ADR-021 and ADR-024 forbid exactly that promotion.
- **Keep one service per kind of unit and share only the calculators.** The first version of this design. Rejected by the
  maintainer: the two are the same code twice, and #6963 would have to merge them anyway.
- **One service with every metric, leaf-only ones included.** Methods that throw for some levels, and far more than 7 parameters.
- **A generic `UnitMetrics<TItem>`.** Callers would need to know the item type, which is the level split in another form.
- **Merge the two in one step.** See D9.
- **Extension methods on the clock.** Hides the calendar the comments insist on naming.

## Wave: DESIGN / [REF] Rules, restated

| Rule today | After |
|---|---|
| Cumulative, flow-efficiency, age-in-state and named helpers are `protected` on `BaseMetricsService` | They are declared on their one `Domain` calculator, on no interface, and only `UnitMetrics` calls them (in Part A, until A5, the two services) |
| Cumulative helpers never call the age-in-state helper | `CumulativeStateTimeCalculator` and `AgeInStateCalculator` do not depend on each other |
| No second transition walk outside `BaseMetricsService` | No second walk outside `StateHistory` |
| Both estimation builders read through `EstimatesOf` | Same rule, on `EstimationCharts` |
| Lists naming the base class or a service (`CategoryListOwnershipGuardTest`, `TimeInStateSeamArchUnitTest`, `WorkItemTransitionSoleWriterArchUnitTest`, `FeatureTransitionSoleWriterArchUnitTest`, `WritesIntoAnotherContextsTable`, module layout, test placement) | Each entry moves to the type that now holds the code; the old key leaves in the same commit; no list grows |
| Only `TeamMetricsService` applies the throughput filter (`ForecastFilterSeamArchUnitTest`) | Only `UnitThroughput` does |
| **New, shrinking from A1** | The members left on `BaseMetricsService`, listed by name; A4 replaces the list with "the type does not exist" |
| ~~**New, shrinking from A5**~~ dropped (maintainer, 2026-12-25) | No rule against new uses of `ITeamMetricsService` or `IUpperUnitMetricsService`: B4 deletes both, and then the compiler refuses any use |
| **New, A1** | No type in Flow metrics' `Application` takes `IServiceProvider`, except the listed `OverTimeFillTarget` |

## Wave: DESIGN / [REF] Claims and how each is checked

| Claim | Checked by |
|---|---|
| Every Flow metrics answer is identical before and after | `metrics-answers-compare <parent of A1> HEAD` after each slice. It captures every Flow metrics API answer on both revisions; in #6386 it matched on 366 responses. This carries the proof, because the unit tests alone would miss much in the two services. |
| No unit is served another's numbers, and lifetimes are unchanged | `MetricsCacheKeyTest` restated on `UnitId`, with a Team and a Portfolio of the same number both passed as `Unit`; unit tests on `MetricsCache` for hit, expiry per level and dropping one unit only |
| The levels differ only where the table above gives a reason | One test on both levels per pinned row, written against the old services in A5's first commit and kept green through the merge |
| Cached metrics are dropped before the save; a failed save leaves the refresh succeeded and the Team due again | Quint model `story-6360-s03b-c-edge-and-rules/models/team_refresh_reactions.qnt`, module `c1`. D6 keeps its order. Re-run 2026-12-24 with `quint run`, seed 7, 5,000 samples, 12 steps: no violation of `MetricsFailureLeavesRefreshOkAndSaveUndone`, `ReadersNeverSeeStaleMetrics`, `SuccessfulSaveIsKept`. Bound to the code by `TeamMetricsFollowTheTeamRefreshTest` and `DomainEventHandlerOrderPinTest`. |
| The container can build both services | The wirings of the port tests and the host start-up tests |
| The calculators keep their laws (percentiles never fall along the workflow; cumulative items add up to their bar) | The existing tests, moved with the code |

No new state or concurrency is introduced, so there is no new model.

## Wave: DESIGN / [REF] Slices

The bug fix of M6 goes first, as its own item, so the comparison of answers has one fixed base: the parent of A1.

Two nwdes features. Every slice leaves `main` releasable, and Part A is worth shipping without Part B.

**Part A: one implementation**

| Slice | Delivers | Ratchet |
|---|---|---|
| **A1** Cache and forecaster | `MetricsCache` keyed by level and number, `UnitMetricsCaches`, injected `IHowManyForecaster`. First, one test builder for the 17 construction sites, as its own commit. | No service provider in `Application`; list of members left on the base class |
| **A2** State history | The four state and named Cycle Time calculators in `Domain`, the copied window checks once, the two base-class test files moved to them | The four seam rules restated; members list shrinks |
| **A3** Counts, comparisons, charts | `DailyCounts`, `PeriodComparison`, `ProcessBehaviourCharts`, `CycleTimeSamples`, `EstimationCharts` | Estimate rule restated; members list is empty |
| **A4** Items per level, base class gone | `LeafUnitItems`, `UpperUnitItems`, `UnitItems`, `UnitThroughput`; the save in the reaction; `BaseMetricsService` deleted | The type does not exist; sole-writer lists re-keyed |
| **A5** Metrics for any unit | Tests for the level differences that stay first; then `UnitMetrics`; the two services forward to them | None of its own (the list of files was dropped, maintainer 2026-12-25) |

**Part B: one contract**

| Slice | Delivers | Ratchet |
|---|---|---|
| **B1** Sizes and leaf-only answers | `UnitSizeMetrics`, `SleRisk`, `WorkOnFeatures`; the old services hold no rule of their own any more | S107 list loses `TeamMetricsService` |
| **B2** Flow metrics' own callers | Handlers, snapshot writers, fill-in, blocked history and query ports use the new contracts; the paired per-kind lists become one | Caller list shrinks |
| **B3** Other modules and routes | Forecasting, Refinement, Reports, Work Items, the Feature list and the controllers; routes and answers unchanged | Caller list shrinks |
| **B4** The old contracts go | Both interfaces and forwarders deleted, their tests moved to the new classes, documents updated | Neither type exists |

A1 comes first because it touches every construction site and closes the cache-key trap. If A3 or A5 turns out larger than a day,
it is split and the last slice of the part moves on to the next part.

**Until B1, `UpperUnitMetricsService` must not exceed 7 parameters**, or S107 fires the moment the base class goes in A4. The
score fix of M6 gives it the blackout calendar as one more parameter, so `UnitThroughput`, which takes the calendar over, comes in A4.

**Tests touched on purpose.** A1: construction sites, the cache-key test and the wirings that lack the forecaster. A2: the two
base-class test files. A4: the 9 calls of `UpdateTeamMetrics` in 7 test files. B1 to B4: the 120 test files that name an old
contract, 48 of them through mocks; each moves with its caller.

**Expensive tests in the area.** Not planned yet: the host-starting classes on Flow metrics answers are to be listed with their
cost from the latest `test-timings-backend` artifact at the start of DELIVER, as CLAUDE.md allows.

## Wave: DESIGN / [REF] Cross-cutting

| Question | Answer |
|---|---|
| Contexts (ADR-270) | Flow metrics. In B3 its consumers (Forecasting, Refinement, Reports, Work Items) switch to the new contract and change nothing else. No new concept, event or context. One use of an existing edge changes: Flow metrics → Organisation set-up through `IUnitStore`, a published contract. |
| UI surface, sketches, loading and failure looks | N/A, nothing visible changes |
| GraphQL | #6963 needs one contract that takes a unit; Part B leaves exactly that. Part B is therefore done before #6963. The REST routes stay until #6969, so moving the controllers in B3 is not wasted. |
| RBAC | N/A, no route or guard changes |
| Lighthouse-Clients, website | N/A, no API or product change |
| Slow connection | N/A, no new fetch |
| Migrations | None |
| Frontend mirror (FE4) | Not here. FE4 follows the same split: pure calculators, a cache, items per level. |

## Wave: DESIGN / [REF] Risks

1. **A small difference between the levels is merged away.** The differences that stay are pinned first, and the answers comparison runs after each
   slice. It covers only what the backup database holds, so the tests carry the rare cases.
2. **A wiring that lacks the forecaster fails when the service is built, not on first use.** A1 fixes the known test wirings; the product registers it in `Program.cs`.
3. **Low mutation scores in the two services** hide a slip in a moved call. The answers comparison after each slice covers it.
4. **Forwarders that stay.** If Part B stalls, two layers remain. The caller list keeps them from growing.
5. **Parallel work.** Story #6870, in another worktree, edits `WritesIntoAnotherContextsTable`; A4 re-keys three lines there. Expect a small merge.

## Wave: DEVOPS / [REF] Platform and usage data (2026-12-24)

- **Platform risk:** none. No new service, setting, table, migration, port or external call; deployment and rollback are unchanged.
- **Usage-data event:** N/A, because the Story is behaviour-free; no user can tell it was delivered, so there is no use to count.

## Hold

The rigor profile is agreed (M10). DELIVER starts with the fix of M6, then A1. The fixes of L10 and L11 come before A1 too. The next hold is after the final gates of Part B (M11).

### Corrections from recording Part A (2026-12-24)

Taken by the host in AFK mode; engineering choices, open to revision.

- `UpperUnitItems` also takes `ItemSizes` until B1, because `UpperUnitMetricsService` would otherwise have 8 constructor parameters after A4.
- The list of base-class members is empty after A4, not A3: the caches, the clock and the predictability score stay until the base class goes.
- 20 test files register the services by hand, not 7. A1 gives them one shared wiring helper beside the builder.
- In A5 the old contracts only forward the shared metrics. Sizes and the leaf-only answers follow in B1.
- `IUnitMetrics` and `IUnitThroughput` live in `Application` during Part A; they move to `Contracts` when other modules use them in Part B.

### Host-starting tests in this area and where they move

Cost in seconds from the `test-timings-backend` artifact of CI run 51566802831 (2026-12-24). All are on `HostUsersStillToMove`.
A class moves after the GREEN commit of the slice that changes its subject, as commits of its own: its rules go to the new class or
to the service port, and at most one host test per route stays where the answer's shape is not pinned elsewhere. What cannot move
gets its reason here.

| Slice | Classes (tests, seconds) |
|---|---|
| A2 | `CumulativeStateTimeReadApi` (25, 11.9), `CycleTimeDefinitionOverAMapping` (24, 11.4), `NamedCycleTimeTrendInfoApi` (17, 8.8), `CumulativeStateTimePortfolioReadApi` (15, 8.1), `AgeInStatePercentilesNonLinearFlowReadApi` (13, 7.1), `FlowEfficiencyReadApi` (13, 6.7), `NamedCycleTimeReadApi` (7, 3.6), `NamedCycleTimePortfolio` (6, 3.4), `FlowEfficiencyPortfolioReadApi` (6, 3.4), `AgeInStatePercentilesReadApi` (7, 3.1), `NamedCycleTimeCumulativeScope` (5, 2.6), `AgeInStatePercentilesPortfolioReadApi` (2, 2.6) |
| A3 | `Slice04ProcessBehaviorMetricTypes` (15, 7.2), `Slice03ThroughputProcessBehavior` (12, 5.4) |
| A4 | `ForecastFilterThroughputChart` (12, 6.2) |
| A5 | `WorkItemAgePercentilesReadApi` (10, 4.4), `WorkItemAgePercentilesPortfolioReadApi` (6, 3.3), `Slice02WorkItemAgePercentiles` (5, 2.6), `Slice00OwnerScopedMetrics` (6, 4.7) |
| B1 | `Slice01TeamFeatureSize` (28, 26.8), `Slice01SleRiskRead` (22, 21.3), `Slice02TeamFeatureSizePercentiles` (12, 11.2) |
| B2 | `Slice05ReconstructCycleTimeHistory` (3, 26.4), `Slice07BandPercentiles` (18, 13.6), `Slice06EveryPercentileTabSpansTheSamePeriod` (1, 6.4), `Slice01PercentilesOverTime` (3, 1.7) |
| Not moved here | `MetricsEndpoint` (4, 11.8) checks the operations endpoint, not Flow metrics. `CycleTimeDefinitionValidity`, `CycleTimeDefinitionSettings`, `TeamThroughputHistoryValidation` check settings. `DeliveryMetrics*` and `BlackoutForecastShiftItemPrediction` belong to other modules. Their subjects do not change |

Left for B4: `UnitMetricsCachesTest` finds the cache classes by name, because they did not exist when it was written. It then calls them directly.

### Decisions while building Part A

- **A1, the kernel rule counts owners (host, 2026-12-24, open to revision).** With the cache keyed by `UnitId`, Flow metrics no longer names
  `IEntity`, and `EveryKernelRow_IsUsedByTwoOrMoreContexts` reported it as used by one context. That was a false alarm: the rule looked
  only under `Modules`, while entities of eight contexts still wait in `Models` with their owner named in the catalogue. The rule now
  counts those owners too. The limit stays two, there is no exception list, and made-up cases show it still names a type that one
  context uses, also when only the platform uses it besides.

**The test for A2 goes to craft with its review record on "rejected" (host decision, 2026-12-24).** Round 1 found a real gap, a walk
over the state changes written by hand, and the repaired test names it. Round 2 found no blocker, but two answers about form keep the
record on "rejected", and the two rounds are used up:

- A test title names `StateHistory`. Kept: the test checks which class holds the rule, so the class is its subject.
- No generated property test for "age in state percentiles never fall along the workflow". Not added: `CLAUDE.md` lets the test-writing
  skill win over nWave on property tests, and the examples that move with the calculator cover the rule.

This changes neither what the test checks nor the failures seen before the build (8 of 17 cases). It is not an approval: the slice
review and the whole-candidate review judge the test again.

**`StateHistory.ResolveStateAsOf` gives back the state and the moment it was entered (host decision, 2026-12-24).** `ProjectStateAsOf` and
`GetFeatureStatesAsOf` then no longer read the state change themselves, and the check needs no exception.

**Maintainer decisions, 2026-12-24.** L9: with nothing closed in the dates, the Cycle Time percentiles are empty on every level, so the
leaf unit changes. It is a fix of its own, with its failing test first, after A2 and before A5. The maintainer also agreed to the kernel
rule that counts the owners of `Models` types, and to the A2 test going on although its record says "rejected".

**Review of A2, round 1 (host decision on each blocker, 2026-12-24).**

| Finding | Decision |
|---|---|
| `AgeInStateCalculator` walks the state changes itself, against ADR-302 | Fixed: `StateHistory` answers when an item last left a state |
| Nothing makes the named Cycle Time use the shared walk any more | Fixed: a rule that every calculator reading an item's state changes asks `StateHistory` |
| A second walk over a Feature's own state changes is not seen | Fixed: only the mapping in `UpperUnitMetricsService` may read when a Feature changed state |
| No public "per state aggregation" member on the base class is no longer checked | Already covered, more strictly: the base class may hold only the members on its list, and that list only shrinks |
| The test against spreading the old contracts is missing | It belongs to A5 and is written there; the design record lists it too early |
| The new rules have a file of their own | Kept: the design names this file, and it belongs to the test already agreed |

**Review of A2, round 2 (2026-12-24).** The three fixes are accepted and no wrong behaviour was found. The record stays on "rejected", the
second and last round, for two points outside the code:

- A2's acceptance list asks for the test against spreading the old contracts, which A5 writes. The reviewer is right: the design listed
  it as shared by every slice. Left as it is: nwdes saves a correction only if finished slices drop the test files they changed, which
  would make the record less true. The test exists from A5 on, before the whole-candidate review.
- The new rules stand in a file of their own, and nWave wants every rule to be a row of an existing one. Kept: the design names the file,
  each architecture concern here has its own file, and nothing about what is checked would change.

This is not an approval. The maintainer decided (2026-12-24) that A2 is pushed when its gates are green; the whole-candidate review of
part A judges both points again. For A5: the design still names `CumulativeStateTimeSeamArchUnitTest` as a file to extend. It is gone,
and its checks stand in `StateTimeRulesStandInTheDomainArchUnitTest`, which nobody edits.

**L9 is fixed (2026-12-24).** Every level answers no Cycle Time percentiles when nothing was closed in the dates, for the default and a
named Cycle Time. An independent review found no other reader that needs four values. Left open:

- **Maintainer decision, 2026-12-24: no trend.** With an EMPTY PREVIOUS period and a current one that has items, the Cycle Time
  comparison says "up" today, on every level. It must say "none", for the default and a named Cycle Time. Fixed in `f65224f92`. Counts are not part of it: zero items in the previous period is a real number to compare with.
- For the docs at the end: `docs/metrics/flow-overview.md`, Cycle Time Percentiles, does not say that the widget shows "No data
  available" when nothing was closed.
- For the difference list of the final examination: this answer differs from the state before the Story on purpose.

**Maintainer decision, 2026-12-24: days count in the instance's time zone everywhere.** The default Cycle Time counts its days in the
instance's zone; a named Cycle Time (`NamedCycleTimeCalculator.InclusiveDays`) and the age in state
(`AgeInStateCalculator.CumulativeAgeAtExit`) count them on UTC dates, so an item that changes state around midnight can be one day off.
Both are to be fixed, in a commit of their own, failing test first. Some numbers shift by one day on purpose; the final examination's
difference list names it.

## Resume note of 2026-12-24 (replaced by "Resume here: part B" at the end)

Pushed and green in CI: A1, A2, L9 (`46875a2b0`). Committed locally, not pushed: A3's oracle (`0f7ee0eb0`, red on purpose, so nothing
can be pushed before A3 is built) and the "no trend" fix (`f65224f92`; its E2E check still has to run with A3's gates).

Next, in this order:

1. The time zone fix above (named Cycle Time and age in state), failing test first.
2. Approval of A3's oracle, then craft, review, slow-test moves, mutation, answers comparison, gates, push.
3. A4, A5, the whole-candidate review of part A, the examination; then part B.

**Maintainer decision, 2026-12-25: Work Item Age and Feature Size percentiles show no trend either** when a period has nothing to
compare. They follow the rule of the Cycle Time percentiles: no trend when one of the two periods is empty. Fixed in
`4382f7120`.

**Days in the instance's zone: fixed** for named Cycle Time and age in state. Found on the way, not changed, other places that still
count or place whole days on UTC dates:

- `Lighthouse.Frontend/src/utils/date/age.ts`: the age on a past day in the items dialog; can differ by one from the server's age.
- `Lighthouse.Frontend/src/components/Common/WorkItemsDialog/workItemColumns.tsx` (`utcDayOf`, `underWayOn`): whether an item was
  under way on a day.
- `StateHistory.ResolveStateAsOf`: which state an item had on a day; a change near midnight can fall on the neighbouring day.
- `DemoBlockedHistoryBackfillHandler`: demo data only.

**Maintainer decision, 2026-12-25: fix the first three of these right after A3**, so that all numbers agree: the items dialog (age and
under way on a past day), the state an item had on a past day. The server does not send its time zone to the browser yet, and
`totalAgeOfStartedItems.ts` uses the same age rule. The demo data stays as it is.

Also seen: the Predictability Score scores a period without any throughput as 0 % and compares with it, so it can claim a trend.

### Approval of A3's oracle, round 1 (2026-12-25)

RED seen (17 of 17, each because a class does not exist yet), five expected values recomputed and right. Refused for the record only:

| Finding | Ruling |
|---|---|
| Six test methods have no acceptance row, two rows name the wrong test | Right; the rows are added and corrected in the record. The test does not change. |
| The verification commands name `OldMetricsContractsAreNotSpreadArchUnitTest`, which does not exist, and leave out the module layout rule | The first is written in A5, as decided for A1 and A2. The layout rule runs with the Architecture tests the crafter and the host run for every slice; the command list stays. |
| The obligations are cited (L2/F185, L2/F186) but not listed in the packet | They stand in the design record as the two cases of law L2. No second list. |
| A previous count of 0 gives "up" | Decided: counts keep their zero, it is a real number (maintainer, 2026-12-24). |

### Review of A3 (2026-12-25)

No defect in behaviour: the moved bodies and cache keys are unchanged, no test is lost, and the answers of `a5e4f56d5` and `8b7f244d5` are
identical (366 responses, 3 tables). The record says rejected on three points of form; the host closes them here, without a second round:

| Finding | Ruling |
|---|---|
| A verification command selects no test (`OldMetricsContractsAreNotSpreadArchUnitTest`) | Known; that test is written in A5. |
| `TeamMetricsService` keeps its name although A3 touches it (M8) | It goes away with M1 in part B. Renaming a class that is about to be deleted only adds changes. New code uses unit and level. |
| `InfoMetric` and `InSizeChartWindow` are still on the base class | Both go in A4 with the base class; the window goes to `ItemSizes`. The list in the rule test names them. |
| The craft record does not name the level and reason of each refactoring | The commit messages say what each commit does; the record stays. |

Seen while building: the age per day of the charts gives 1 for an item without a start date, `WorkItemBase.AgeOnDay` gives 0. Not changed.

### Decisions and fixes between A3 and A4 (2026-12-25)

| Decision of the maintainer | Done in |
|---|---|
| State on a past day, item ages and days in a state count in the time zone of the instance. The server sends the three days of an item; the browser counts between days | `354fc0494`, `155251c7c` |
| Run charts name each day on the reader's calendar, also after the clocks go back. A lint rule refuses `setUTCDate` elsewhere | `031d490c6`, `97993acc3` |
| No Predictability Score trend when nothing was closed in one of the two periods. A score of 0 with throughput still counts | `f29fc2770` |

- The answers comparison of A4 needs a base after these commits, because they change answers on purpose.
- `PeriodComparison` keeps the old signature that takes two plain scores only because the approved A3 test calls it. It goes in B4,
  when that test is next opened.
- **B3 and Story #6970:** that Story moves Reports to GraphQL at the same time. B3 takes Reports last, in a commit of its own, after
  a look at what #6970 changed in `LeafUnitReportMetricSeries` and `UpperUnitReportMetricSeries`. While it still works on them,
  Reports stays on the old contracts and B4 waits.

### Decisions during A4 (2026-12-25)

- **No rule against spreading the old contracts.** The maintainer dropped `OldMetricsContractsAreNotSpreadArchUnitTest` from A5: the old
  contracts go in B4 anyway. A caller added until then stops B4 from compiling. **First step of A5:** take the rule (T2, its acceptance
  row and its verification command) out of the nwdes record. If part B is postponed, look at this again.
- Today ends after A4; A5 and part B follow the day after.
- For the maintainer, not part of this Story: when the save after a refresh fails, the unit in memory keeps the new update time, and
  the next reaction that saves in the same scope stores it. The unit then does not look due again. A4 leaves this as it was.

### Review of A4 (2026-12-25)

No defect in behaviour: moved bodies, cache keys, what is cached, the order of the refresh reactions and what they save are unchanged, and the
answers of `9e6339ff2` and `5b81b5390` are identical (366 responses, 3 tables). The record says rejected on four points of form; the host
closes them here, without a second round:

| Finding | Ruling |
|---|---|
| ADR-270 still says the reaction calls `UpdateTeamMetrics` and saves through Work Items' repository | Right; corrected. |
| `ARCHITECTURE.md` says both services take `UnitItems` | Right; corrected. They take the reader of their level until A5. |
| The craft record does not name the level of each refactoring | The commit messages say what each commit does; the record stays. |
| The craft record holds exit codes without output, and is older than `c2127e3f8` | `c2127e3f8` only moves tests; the reviewer and the host ran the tests themselves. |

Two small differences without an effect on any answer: a filtered throughput read from the cache no longer fills the unfiltered entry
as well, and an item without a loaded leaf unit takes the one it was asked for instead of failing.

### Start of A5 (2026-12-26)

A4 and the two fixes were pushed on 2026-12-25 (`cbae6e70b`); CI is green.

**The dropped rule stays in the nwdes record.** Tried on 2026-12-26: nwdes saves a corrected design only if A1 to A4 also lose the files
they changed and later slices deleted, which would make the record false. So the record still names
`OldMetricsContractsAreNotSpreadArchUnitTest` (T2, one row of A2, one command of A5) and `CumulativeStateTimeSeamArchUnitTest`. Neither
exists and neither is to be written; this file decides. Every reviewer of A5 and of the whole candidate is told so.

**Order of A5 (host, engineering choice):** the contract `IUnitMetrics` is declared first, with an empty `UnitMetrics` nobody uses, so the
tests can call it by type and fail on what it answers. Then the tests, then the build.

Traps found by reading both services side by side:

| Trap | What would go wrong |
|---|---|
| The predictability score of a leaf unit follows the unit's throughput filter setting. `IUnitThroughput.WithoutBlackoutDays(Unit, ...)` does not apply it, and a variable of type `Unit` picks that overload silently | The score of every leaf unit with a filter changes |
| The two services and `UnitMetrics` remember in the same cache. `WipSnapshot_<day>` and the Cycle Time lists hold typed lists | The same key with another type is calculated and overwritten on every read |
| `UnitItems.InProgressOrDone` and `Done` also read every state change. Charts of counts and ages read none today | Same numbers, but many more rows read per chart |
| Copies of Features carry no estimate | The estimation chart of an upper unit becomes empty |
| The items in progress on a past day come in their state of that day for a leaf unit only | The lists stay typed per level; `UnitMetrics` only counts and ages them |

**Maintainer decision, 2026-12-26: the old contracts and their forwarders are deleted in this Story, whatever happens to #6970.** If Reports
still works on them when B3 gets there, the Story holds and waits; it is not closed with the forwarders left. This replaces the earlier
notes that Reports may stay on the old contracts and that part B may be postponed.

### Decisions during A5 (2026-12-26)

- The approval of the A5 test was refused once, rightly: no test asked a metric for a second range of dates, so a cache key that forgets
  its dates would have passed. The repaired test asks every metric for a second range; round 2 accepted it.
- `UnitItems.StartedBy(unit, last day)` reads the items of the charts of counts and ages. It leaves out only items that had not started by
  the last day, which no such chart counts, and reads no state changes.
- `UnitMetrics` writes one debug line per metric instead of a text of its own for each.
- For the examination of part A: expectation E1 still asks for four zeros and compares with `ed0d4b561`. Answers changed on purpose since
  (L9, days in the zone of the instance, no trend with an empty period). nwdes lets a fixed expectation leave only after it was judged
  unmet as `expectation_defect`; the examiner is told so.
- The slice review accepted A5 with no finding. Two of its notes to keep: the comparison of the work in progress and the age percentiles no
  longer reuse the remembered list of a day, so opening a dashboard after a refresh may read the items of the last day up to two more times
  (no state changes are read); and the choice of the leaf unit's filter stands in `UnitMetrics` itself until part B.
- For B2: when the last host tests of the percentiles over time move, one wire contract test stays for that route.

## Resume here: part B (written at the hold of part A, 2026-12-26)

This replaces "Resume here (2026-12-24, evening)". Part A is done; part B runs in a new session, in the same worktree
(`smooth-squishing-lemur`), under `/afk` with the options kept in `.nwave/afk.json` (refactor, review and mutation per slice, push per
slice, no review windows). The run holds again after the final gates of part B.

**Where things stand**
- Part A (A1 to A5) is on `main` up to `d5b62805f`, CI green. The commits after it (accepted review, two examinations, the amended promise,
  the chart tests moved to classes of their own, the comparison of predictability scores, ADR notes) are committed and **not pushed**: they go out with the
  first push of B1 (maintainer, 2026-12-26).
- `UnitMetrics` is the only implementation of `IUnitMetrics`. `TeamMetricsService` and `UpperUnitMetricsService` forward to it and keep only
  what B1 takes over: feature sizes, SLE risk and the lists of worked-on Features.

- The second examination accepted part A on `d9a03d2ef`. Compared with the revision before the Story, only the three decided changes show; no
  predictability score changed.

**First steps**
1. Look at #6970 (Reports). It has to be done before B3 reaches Reports; if it is not, hold and wait.
2. Open the nwdes feature `story-6378-b-one-contract` with B1 to B4 (table under "Slices"), its promises, and expectations that do **not** ask for "no
   difference" where the three decided changes of part A show when compared with a revision before them. Compare with `d5b62805f` instead.
3. Post the slice table, then B1: oracle, approval, craft, slice review, move the slow host tests listed for B1, mutation, gates, push.

**Rigor (agreed):** B1 to B4 `standard`: `sonnet` for acceptance designer and crafter, `haiku` for reviewers and the examiner.

**Kept for part B**
- B2 leaves one wire contract test for the route of the percentiles over time.
- B4 also removes the old two-score signature of `PeriodComparison`, makes `UnitMetricsCachesTest` call the cache classes directly, and
  lets the name `TeamMetricsService` disappear. The final refactoring of the whole Story happens after B4.
- Close-out: a note in `docs/metrics/flow-overview.md` that a widget says "No data available" when nothing was closed, and the project's finalize
  checklist.
- Tell the maintainer: after a refresh whose save failed, the update time stays in memory although it was not stored.

**Good to know**
- Name test classes after the class that holds the rule. The first examination of part A could not find two chart rules by name.
- The design part of the record of `story-6378-a-one-implementation` can no longer be closed: older rows name files this Story deleted. So the stored test command
  of its slice S3 names one of three classes. It does no harm.
- The shell guard refuses the comparison commands when they are started directly; the examiner starts them through `nwdes examine probe`.
- Reusable briefs and scripts lie in `.nwave/scratch-6378/a5/` (not in git): the common brief for every agent, the review briefs, the brief for moving
  slow tests, the gate runner, the CI warnings check and the mutation score of changed lines. Paths in them that start with
  `/tmp/claude-1000/s/` belong to the old session and need replacing.

## Part B: start and design (2026-12-26)

The commits of part A's wrap-up were rebased onto `origin/main` without a conflict; both builds are green. The nwdes feature is
`story-6378-b-one-contract`. Its answers are compared with `d5b62805f`.

**Classes the slices add** (constructor parameters in brackets; none needs a suppression)

| Class | What it answers | Interface lives in |
|---|---|---|
| `UnitSizeMetrics` (6) | Item sizes for any unit; the size process behaviour chart and size against estimate take an upper unit | `Application` |
| `SleRisk` (5) | SLE risk of a leaf unit | `Contracts` from B3 |
| `WorkOnFeatures` (5) | Features a leaf unit works on or has left to do, forecast input candidates | `Application` |
| `LeafUnitCreatedItems` (4) | Created items per day | `Contracts` from B3 |
| `LeafUnitThroughputMetrics` (5) | Throughput chart and predictability score with a filter mode | `Application` |
| `LeafUnitItems`, `UpperUnitItems` (5 each) | The lists of the items themselves, the remembered ones included | `Contracts` from B3 |

**Choices the accepted design left open** (engineering, open to revision)

- An interface goes to `Contracts` only when another context asks it, because the rule on published types compares both ways and does not
  count the API. `IUnitMetrics` and `IUnitThroughput` move there in B3 as well.
- B1 already takes the two filter-mode overloads off `ITeamMetricsService`; its only caller, `ThroughputViewQuery`, moves with them.
  Otherwise the forwarder needs 8 constructor parameters.
- `LeafUnitBlockedHistory` and `UpperUnitBlockedHistory` stay apart: they read two stores, and merging them would change answers.

**Trap for B3:** the old `GetBlackoutAwareThroughputForTeam` without a mode respects the unit's filter setting. The new
`IUnitThroughput.WithoutBlackoutDays` without a mode does not filter, and the call compiles. Each such caller passes
`ThroughputFilterMode.RespectTeamSetting`.

**Differences between the levels found now, for the maintainer.** Both are older than this Story, no reason is written down, and part B
does not change them:

| # | Question | Leaf unit | Upper unit |
|---|---|---|---|
| L12 | Which items were blocked on a past day? | Every item that was blocked then, also when it is closed by now | Only Features that are still open today |
| L13 | Since when is a listed item blocked? | Past day: not given. Today: the day it entered its state | Past day: the day it entered its state. In the list of items in progress: the start of its open blocked spell |
| L14 | Are the closed items behind "within SLE" remembered between two questions? | Yes, until the next refresh | No, they are read again each time. The answer is the same as long as nothing is written in between |

**Maintainer decision, 2026-12-26: promise P4 is narrowed.** The host had written that a change of the blackout days also records the history
over time. It only drops the remembered metrics; a refresh records the history. The code stays as it is. nwdes does not let the fixed
expectation E7, which repeats the mistake, change before it was judged, so E8 states it correctly. The examiner is told to class E7 as
`expectation_defect`; it then leaves the set.

## Part B: what was built, and what is open for the maintainer (2026-12-26)

`ITeamMetricsService`, `IUpperUnitMetricsService` and both classes are gone. Callers ask `IUnitMetrics` and `IUnitThroughput` for a unit
of any level, and the small classes beside them for what only one level has.

- The answers of the API before and after are identical (366 responses, 3 snapshot tables), for B3 and for B4.
- 154 test methods of the old services were deleted. A mutation run with and without them (581 mutants) showed one check that was lost, and
  the review one more. Both have a test again.
- The check that forbids the old names goes with the last commit before the push (maintainer, 2026-12-26). It only proved the deletion.
- After the build, some files named in `handoff.json` got a new name: `LeafUnitMetricsFollowTheRefreshTest`, `CountsAndChartsTest`,
  `FlowMetricsWiring`.

**To decide, nothing of it changed by this Story:**

1. L12, L13 and L14 above: three differences between the levels without a written reason.
2. When saving after a refresh fails, the new update time of the unit stays in memory although it was not stored.
3. A percentile takes the item at `floor(n * p / 100) - 1` of the sorted list. The tests pin it as it is.
4. A refresh of a leaf unit does not drop the remembered metrics of the upper units that show its work.
5. The published route for the arrivals of an upper unit answers with its started items.
6. `ForecastingAnswersToFlowMetrics` still looks the forecaster up late (M4). The construction loop that made it necessary seems to be gone
   (read, not proven), so a plain constructor parameter may do.

**Smaller clean-ups left:** `MetricsServiceBuilder` and `AddMetricsServices` in the test helpers keep their names, because approved test files
use them. The two metrics controllers call their locals `team` and `portfolio`, like the routes they serve.
