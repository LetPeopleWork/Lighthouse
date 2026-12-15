# Product brief: story\-6386\-s12a\-metrics\-query\-ports

## Request

```text
ADO #6386 S12a: move the non-HTTP logic out of TeamMetricsController and PortfolioMetricsController into read-side query ports per capability, the ports the C1 unit metrics controller will use. Behaviour-free.
```

## Work

L

```text
Metrics controllers hold only HTTP concerns; logic is unit-testable without a host and shared by every level
```

### Rework

None.

## Promises

### P1

Outcome

```text
A maintainer reads TeamMetricsController and PortfolioMetricsController and finds only HTTP concerns (routing, guard, parameter checks, response mapping); blackout-day annotation, reconciliation of the blocked count, the blocked and in-progress history reads, the over-time series reads and the feature list assembly live in read-side query ports per capability that the unit metrics controller of C1 can call.
```

#### Amendment

None.

### P2

Scenario

```text
Blackout days are marked the same on every chart
```

```text
A blackout period covers 2026-12-24 to 2026-12-26 (Proposal value) and a unit has finished items in the range 2026-12-01 to 2026-12-31
```

```text
A reader opens the throughput run chart and the throughput process behaviour chart of a leaf unit and of an upper unit for that range
```

```text
Both charts mark day indices 23, 24 and 25 as blackout days, exactly as before this change; a range with no blackout period marks none
```

#### Amendment

```text
DD28 (maintainer, 2026-12-12) via DISCUSS review rejection of this feature
```

```text
Then clause restated in the reader's words; port and host-free statements moved to P7
```

### P3

Scenario

```text
Filtered and unfiltered throughput views answer as before
```

```text
A leaf unit has a throughput filter rule and a range of 2026-12-01 to 2026-12-14 (Proposal value)
```

```text
A reader asks the throughput chart, its process behaviour chart and the forecast predictability score with view=filtered, with view=Filtered, and with no view
```

```text
view=filtered in any letter case shows the filtered throughput, any other or missing view shows the unfiltered one, and the predictability score still skips the filter when no view is given
```

#### Amendment

```text
DD28 (maintainer, 2026-12-12) via DISCUSS review rejection of this feature
```

```text
Then clause restated in the reader's words; port statement moved to P7
```

### P4

Scenario

```text
Over-time history refuses bad windows the same way
```

```text
Recorded snapshots exist for a leaf unit and an upper unit
```

```text
A reader asks percentiles, process behaviour and within-SLE over time with an inverted window (end before start), an unsupported process behaviour type, or a horizon other than 30, 60 or 90
```

```text
Each request is answered with the same 400 message as before, a lone start or end bound stays a legal open window, and a valid window returns the same recorded days
```

#### Amendment

```text
DD28 (maintainer, 2026-12-12) via DISCUSS review rejection of this feature
```

```text
Then clause restated in the reader's words; shared-check statement moved to P7
```

### P5

Scenario

```text
Blocked history reads give the same answers
```

```text
A unit has blocked item spells recorded, a captured blocked count of 3 for 2026-12-10 and 2 blocked items rebuilt from the spells (Proposal values)
```

```text
A reader asks which items were blocked on 2026-12-10, today or later, the in-progress list as of a past day, and the daily blocked count history
```

```text
The same items, blocked flags and blocked-since dates come back as before for leaf and upper units, and the rebuilt list for 2026-12-10 is still served
```

#### Amendment

```text
Orchestrator under propose mode, 2026-12-15, maintainer to confirm; DD28 (maintainer, 2026-12-12)
```

```text
Operator log line is a maintainer-side check, moved to P7
```

### P6

Scenario

```text
Feature lists carry their forecast and blackout days as before
```

```text
An upper unit has three Features in progress with forecasts and a blackout period inside the forecast window (Proposal values)
```

```text
A reader opens the in-progress, cycle time data and size chart Feature lists of an upper unit, and the Features in progress of a leaf unit
```

```text
Each Feature row shows the same forecast dates, blocked flag, blocked-since, estimate and unit names as before
```

#### Amendment

```text
DD28 (maintainer, 2026-12-12) via DISCUSS review rejection of this feature
```

```text
DD28 supersedes the slice-30 S107 criterion: suppression removal and the seven-collaborator target are dropped; port statement moved to P7
```

### P7

Outcome

```text
Definition of done for every slice: routes, DTO shapes, serialized responses and RbacGuards are unchanged; the moved logic sits in a read-side query port per capability and its behaviour cases run without a host, at the port or at unit level; each endpoint keeps one HTTP test (routing, authorisation, response shape); the Team and Portfolio copies of the moved logic are deleted so there is one read layer, described in ARCHITECTURE.md section 6; a reconstruction that disagrees with the captured blocked count still logs the one warning (maintainer-side check); The two deprecated controller class names TeamMetricsController and PortfolioMetricsController are NOT renamed: an explicit exception, dated 2026-12-15, to DL14's rename-when-touched rule, because DD28 forbids polishing a class that will only forward and both leave with #6749. Everything else touched or moved (methods, parameters, locals, new types, moved tests) is renamed to leaf unit or upper unit in the slice's own refactor commit, with the DL14 two-level check. Architecture rules are tightened or left, never loosened; mutation score of the touched code stays at 80 percent or more.
```

#### Amendment

```text
Orchestrator under propose mode, 2026-12-15, maintainer to confirm; DD28 (maintainer, 2026-12-12)
```

```text
Adds the log-warning check and the dated class-name exception to DL14
```

## Scope

```text
Move blackout annotation, throughput view choice, over-time series window checks, blocked history reads with reconciliation, and Feature list assembly out of TeamMetricsController and PortfolioMetricsController into read-side query ports per capability; delete the duplicated private copies; describe the query port versus I*MetricsService convention in ARCHITECTURE.md section 6, amending its read-path and two-ports bullets; move per-behaviour assertions to host-free tests.
```

```text
Every Team or Portfolio name in code a slice moves or touches (methods, parameters, locals, new types, moved tests) is renamed to leaf unit, upper unit or unit, in the slice's own refactor commit with a two-level check (DL7, DL14); the two deprecated controller class names are the one exception (see scope-out).
```

```text
Other controllers (S12b) and DTO derivation (S12c). New routes, new unit metrics controller (C1), deprecation of the Team and Portfolio routes (DD28 wrap-up), and any change to a route, DTO shape, serialized response, RbacGuard or screen: this item is behaviour-free.
```

```text
Polishing the two metrics controllers beyond what the moves do: removing their S107 suppressions or reaching a target collaborator count (DD28, 2026-12-12: nothing is polished in a class that will only forward). The two deprecated controller class names TeamMetricsController and PortfolioMetricsController are NOT renamed: an explicit exception, dated 2026-12-15, to DL14's rename-when-touched rule, because DD28 forbids polishing a class that will only forward and both leave with #6749. Everything else touched or moved (methods, parameters, locals, new types, moved tests) is renamed to leaf unit or upper unit in the slice's own refactor commit, with the DL14 two-level check.
```

## Decisions

```text
The item is behaviour-free: routes, DTO shapes, serialized responses, RbacGuards and screens are unchanged (maintainer's request; DD28, 2026-12-12).
```

#### Status

Confirmed


```text
Re-count against today's code, old to new: TeamMetricsController 661 to 734 lines and 11 to 15 constructor dependencies, 37 routes; PortfolioMetricsController 675 to 750 lines, 14 dependencies, 39 routes; one S107 suppression in each (unchanged). The two controller test classes (98 Team, 90 Portfolio test cases) already run without a host. Test files calling a metrics route on a host: 42 files under API/Integration mention a metrics route and 50 test files in all name a metrics controller or route (method: ripgrep over Lighthouse.Backend.Tests for the route text or the controller names; the reviewer counted 44, my earlier 37 is withdrawn); the exact list is DESIGN's to fix. The brief's Get*ForView is Team only (3 methods).
```

#### Status

Proposed


```text
Hypothesis result: held in part. Shared by Team and Portfolio and moved onto one port: blackout annotation (9 call sites in Team, 11 in Portfolio, 2 identical private copies), blocked-count reconciliation (identical copy), over-time window and kind checks (identical copies), Feature list assembly (3 Portfolio copies plus 1 Team). Controller-specific, so the port gives one answer per kind of unit behind one interface and is not forced shared: view selection (Team only) and the blocked history reads (work item keyspace for leaf units, Feature keyspace for upper units). Disproved for those two only; the Story records that rather than forcing a common shape.
```

#### Status

Proposed


```text
Ports are per capability, not per controller, and take a unit (its id and kind), never a Team or Portfolio, so the C1 unit metrics controller calls the same ports (DD28, DL13, DL14). Reason: C1 must answer on every level through one controller.
```

#### Status

Proposed


```text
Query port versus I*MetricsService: a read-side query port composes computed metrics, snapshot series and history reads into the answer a route serves; I*MetricsService keeps computing and caching metrics. Written in S1 as an amendment to the two existing ARCHITECTURE.md section 6 bullets (the read-path bullet and the two-ports bullet), not as a third parallel bullet; DESIGN decides whether it also needs an ADR. Reason: never two read layers.
```

#### Status

Proposed


```text
Which of the forecast-related Team routes (throughput view, multiitemforecastpredictabilityscore, forecastInputCandidates) belong to a Forecasting controller under DD28 is decided route by route at DESIGN. This item moves the logic into a port without deciding the route's final controller.
```

#### Status

Open

Design

```text
Module of each port. DD25 says moved code goes to the module it belongs to, while DD28 says logic goes into capability ports the unit metrics controller uses; the two can place a port in different modules (Flow metrics for blocked history and series, Forecasting for forecast-bound parts, Organisation set-up for blackout days). DESIGN decides per port, plus the architecture rules that keep edges legal.
```

#### Status

Open

Design

```text
Context map (ADR-270): touches Flow metrics (home of the ports), Organisation set-up (IUnitReader, IBlackoutPeriodService), Work Items (blocked item service, blocked transitions, items), Forecasting (IItemForecastReader, throughput filter port). New concepts: none in the glossary; no new context and no new edge expected (DESIGN confirms). Domain events: none published or reacted to. UI surface: N/A, because no user-visible screen changes. ADR-270 and ARCHITECTURE.md section 4: no change expected; section 6 gets the convention.
```

#### Status

Proposed


```text
DISCUSS checklist. RBAC impact: none, same RbacGuard TeamRead and PortfolioRead on the same routes. Lighthouse-Clients CLI and MCP: N/A, because no route or DTO changes. Website marketing surface: N/A, because a behaviour-free refactor shows no capability and changes no hot-linked asset. Usage-data event: N/A, because no user-visible capability is added, so nothing a user does is to be counted (DEVOPS confirms). Sketch and loading or failure looks: N/A, because no user-visible change.
```

#### Status

Proposed


```text
Outcome KPIs, observed not promised unless stated: private copies of blackout annotation, reconciliation and window checks 2 each to 0 (promised); host-based tests per endpoint exactly one, reached by moving behaviour cases to the port or unit level and keeping one HTTP test per endpoint (promised); behaviour cases needing a host 0 (promised); response snapshots and E2E unchanged (promised); mutation score of touched code at 80 percent or more (promised); constructor dependencies 15 and 14 today, may fall as a by-product, recorded as observed. No claim about CI time: the saving is unmeasured and not a goal.
```

#### Status

Proposed


```text
Risks: (1) the 188 mock-built controller tests construct today's constructors, so each slice rewrites them toward the ports, each rewritten test needing a deliberate break to show it can fail; (2) Team and Portfolio code only looks alike, so a forced shared shape may change behaviour, guarded by unchanged HTTP tests and response snapshots; (3) architecture rules naming the two controllers (ApiReadsUnitsThroughThePortsArchUnitTest, RepositoryLeakRatchetArchUnitTest, ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest, WorkItemRefreshShapeArchUnitTest, RecurringBlackoutEventsSeamArchUnitTest) are tightened or left as they are, never loosened, in the slice that changes the edge; (4) Program.cs is not expected to change, so the full integration suite is not forced.
```

#### Status

Proposed


```text
Slice count 5 is within the limit; no split into several features is proposed. Each slice is one capability with the same reader-visible answers.
```

#### Status

Proposed


```text
DD28 (maintainer, 2026-12-12) supersedes the slice-30 criterion Both controllers free of ... S107 suppressions removed. Reason: DD28 says nothing is polished in a class that will only forward, and #6386 refactors toward the unit controllers. The two S107 suppressions stay as they are; the collaborator count may fall as a by-product of the moves and is recorded as observed. Recommended option taken in the maintainer's absence; the maintainer may overrule.
```

#### Status

Proposed


```text
Names. DL7 (2026-12-13): No new name contains Team or Portfolio, and a Team or Portfolio name the slice touches is renamed. Exceptions: user-visible copy, log text tests assert by fragment, deprecated routes, wire fields and stored names. DL14 (2026-12-14): Whenever a slice or fix touches one, rename it in the same change, in its own refactor commit, and check it for a level-2 or two-level assumption. Proposed decision, taken by the orchestrator under propose mode on 2026-12-15, maintainer to confirm: The two deprecated controller class names TeamMetricsController and PortfolioMetricsController are NOT renamed: an explicit exception, dated 2026-12-15, to DL14's rename-when-touched rule, because DD28 forbids polishing a class that will only forward and both leave with #6749. Everything else touched or moved (methods, parameters, locals, new types, moved tests) is renamed to leaf unit or upper unit in the slice's own refactor commit, with the DL14 two-level check.
```

#### Status

Proposed


```text
Dependencies: S02 is the Metrics pilot, Story 6358, delivered (ADR-270 records Flow metrics as packaged by it on 2026-11-09). S07b is #6378 (BaseMetricsService inheritance to composition); design section 8b keeps it its own item and it is not shown as delivered in what I read, so I treat it as not done. Both are soft dependencies in the brief, so neither blocks: the ports take the metrics services as they are today.
```

#### Status

Proposed


```text
Architecture rules: each slice tightens or leaves the rules that name the two controllers, and never loosens them. Whether the query-port convention needs an ADR is decided by DESIGN.
```

#### Status

Proposed


```text
Team first then Portfolio, move first then edit, in separate commits; S2 (view choice) has no Portfolio step; further splitting is left to DESIGN. Reason: a Team-only slice would leave a Portfolio duplicate until a later slice.
```

#### Status

Proposed


## Journey

```text
The maintainer opens the Team metrics controller and the Portfolio metrics controller to add the unit metrics controller of C1
```

```text
not supplied
```

```text
The maintainer finds each capability behind one query port that takes a unit, calls it from the new controller, and reads the HTTP-only controllers as thin
```

```text
not supplied
```

```text
A reader of the product opens any metrics screen and sees the same charts, lists and warnings as before
```

```text
not supplied
```

## Slices

### S6

```text
A reader opens the run charts and process behaviour charts of a leaf unit and an upper unit and sees the same blackout days as before
```

#### Promises

P1

P2

P7

#### Depends on

None.

#### Slice work

M

```text
Blackout annotation moves to one capability port and the query-port convention is written; the walking skeleton every later port follows
```

##### Rework

None.

### S7

```text
A reader asks the Team throughput chart, its process behaviour chart and the predictability score with view=filtered, other letter case and no view, and gets the same data as before
```

#### Promises

P1

P3

P7

#### Depends on

S6

#### Slice work

S

```text
Throughput view choice leaves the Team controller (Team only)
```

##### Rework

None.

### S8

```text
A reader asks percentiles, process behaviour and within-SLE over time for a leaf unit and an upper unit, valid and invalid windows, and gets the same recorded days and the same 400 messages as before
```

#### Promises

P1

P4

P7

#### Depends on

S6

#### Slice work

S

```text
One shared window, horizon and kind check for the three over-time series
```

##### Rework

None.

### S9

```text
A reader opens blocked items at a date, the in-progress list as of a past day and the blocked count history for a leaf unit and an upper unit and gets the same items, flags, dates and warning as before
```

#### Promises

P1

P5

P7

#### Depends on

S6

#### Slice work

M

```text
Blocked history rules sit in one port per kind of unit
```

##### Rework

None.

### S10

```text
A reader opens the in-progress, cycle time data and size chart Feature lists of an upper unit and the Features in progress of a leaf unit and sees the same rows as before
```

#### Promises

P1

P6

P7

#### Depends on

S6

S9

#### Slice work

S

```text
One Feature list capability replaces four copies; no polish of the forwarding controllers (DD28)
```

##### Rework

None.
