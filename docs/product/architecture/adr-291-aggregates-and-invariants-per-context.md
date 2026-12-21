# ADR-291: Aggregates and invariants per context

- **Status**: **Accepted** (maintainer decisions 2026-12-05; text reviewed independently)
- **Date**: 2026-12-05
- **Feature**: story-6381-s08-aggregates-and-invariants (Story S08 "Aggregates and invariants", ADO #6381, Epic #6511)
- **Deciders**: Benjamin Huser-Berta (maintainer)
- **Relates to**: [ADR-270](./adr-270-bounded-contexts-context-map-and-module-layout.md) (the contexts, the context map, the
  glossary and who owns which data), [ADR-290](./adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md)
  (persistence by role), [ADR-164](./adr-164-archived-delivery-write-refusal-in-the-aggregate.md) and
  [ADR-169](./adr-169-remote-owned-fields-refuse-hand-mutation.md) (refusals the Delivery already holds)
- **Session record**: [`design/session-decisions.md`](../../feature/story-6381-s08-aggregates-and-invariants/design/session-decisions.md)
  (the decisions), seeded from [`design/es-seed.md`](../../feature/story-6381-s08-aggregates-and-invariants/design/es-seed.md)
  (today's code, with file and line references read on 2026-12-05)

> **Today and target.** Each row below says what the code does **today** and where it goes (**target**). A target
> is reached one behaviour-free Story at a time (the follow-ups at the end), or by a named Epic. Line numbers are
> from the read on 2026-12-05 and drift as the code changes.

## Context

Most rules about what a valid unit, connection, Delivery or user looks like are not held by those objects. They sit in
controller helpers under `API/Helpers`, in the controllers themselves, and in large application services such as
`RbacAdministrationService` (1,568 lines). So the same rule is checked in more than one place, and a create path can
check fewer rules than the update path of the same object. Only a few objects hold their own rules today: `Delivery`,
`OrganisationStructure`, `ConnectionMapping`, and value objects such as `FeatureWip`, `ParentSources`,
`StalenessPolicy` and `WeeklyRecurrence`.

Objects also refer to other aggregates by object reference across context boundaries (for example
`Feature.Forecasts`, `FeatureWork.Team`, `Delivery.Features`). Those references force loads across contexts and hide
which context owns which write.

Two Epics come next and shape where the boundaries go:

- **Epic 6455 (deeper hierarchies)** removes Team and Portfolio as concepts. Every item may become "a work item on a
  level", and every unit "a unit on a level". The leaf level (the one that produces throughput) stays different from
  the levels above it. Epic 6455 is the next, or the one after next, Epic after Epic 6511.
- **Epic 6349 (settings per connection and level)** splits tracker settings into two kinds: how we connect (URL,
  credentials, health), and how a level is read and written (item types, additional fields, write-back, Closed Items
  Cutoff, default states), as defaults per level and connection with explicit overrides per unit.

So this ADR names boundaries by role and level (leaf unit, unit, item, forecast of an item), not by today's entity
names. It puts no new rule on the difference between Team and Portfolio, because Epic 6455 deletes that difference.

## Decision

### General rules

1. **An aggregate refers to another aggregate by id only.** An object reference across two aggregates goes. Readers
   that need data of the other aggregate (for example a unit's name) read it through the owner's port (for example
   `IUnitReader`).
2. **A rule that spans aggregates is a named domain policy** in the context that owns the decision. It is unit-tested
   alone, and the application service calls it before the write. Where the store has one, a unique index or a
   concurrency token keeps the final word on races; where it has none (row 20), the race stays open.
3. **Each unit setting is its own value object.** It refuses an invalid value when it is built, and the unit holds it.
   The leaf unit's capacity inputs (the throughput window and the forecast-filter rule set) are the exception: as
   ADR-270 decided, Forecasting owns them in `LeafCapacity`, keyed by the unit's id, so `LeafCapacity` holds those two
   value objects. The copy of them on `Team` is the previous-release copy and goes when that copy is dropped.
   The value objects carry no Team or Portfolio shape, so a later "unit on a level" holds them unchanged, and Epic 6349
   uses the same value objects for both the default layer and the override layer.
4. **History is append-only records keyed by id.** State transitions, blocked spells, sizing log entries and
   snapshots are written once and never changed.
5. **Snapshots store values, never references (the maintainer's guardrail).** Every metric that shows past days keeps
   its own copy of the numbers as they were on that day. When a live reference becomes an id, this changes how
   *today's* value is computed, never what a snapshot holds. A snapshot row never gains a reference that is read back
   to rebuild a past value. Today `DeliveryMetricSnapshot` stores values (`TotalWork`, `DoneWork`, `RemainingWork`,
   `LikelihoodPercentage`, `WhenDistributionJson`, `FeatureBreakdownJson`, `TargetDateAtSnapshot`) keyed by
   `DeliveryId` and day, and the four Flow metrics snapshot tables are value rows. Story S13 "Aggregate boundaries in persistence" (ADO #6395) and Story S10 "Data ownership" (ADO #6384) carry this
   guardrail in their DESIGN, and their oracles pin that past snapshot values read back unchanged.
6. **Foreign keys and cascading deletes stay.** Removing a navigation from the model does not remove the database
   relation. Deleting a unit still deletes its items. Data ownership stays logical (ADR-270, one database).
7. **Inputs from the wire stay at the boundary.** A check that is about the request (a known enum value, a request
   limit, a concurrency token) or that needs the outside world (a remote tracker call, the key ring) is not a domain
   invariant. It stays in the controller or becomes a policy.
8. **Every follow-up that moves a rule is behaviour-free.** A move that would change behaviour is its own Story first
   (see #6781).

### Concurrency tokens today

Eleven entities carry a concurrency token today (`LighthouseAppContext.cs:355-385, 753, 790, 915`): Team and Portfolio
(both through `WorkTrackingSystemOptionsOwner.cs:9`), WorkTrackingSystemConnection, Delivery, UserProfile,
RbacGroupMapping, EveryoneSignedInSetting, ApiKey, OrganisationStructureRecord, ConnectionLevelMappingRecord and Report.
The high-churn sync entities (WorkItem, Feature, FeatureWork, state transitions) stay untokened on purpose.

## Catalogue per context

Context names follow ADR-270. "Home" says where each invariant lives in the target: **aggregate**, **value object**
(VO), **policy**, or **boundary** (stays at the edge). "Moved by" names the Story that moves it; "—" means it is
already there.

### Organisation set-up

| Root | Consistency boundary | Today / target |
|---|---|---|
| Team | The leaf unit's own settings | Today a root, tokened. Target: a unit on a level (Epic 6455) |
| Portfolio | A unit above the leaf, its own settings | Today a root, tokened. Target: a unit on a level (Epic 6455) |
| OrganisationStructure | The levels and their names | Today; rename, remove and add return outcomes; constructor refuses invalid levels (`OrganisationStructure.cs:21`) |
| ConnectionMapping | Item types per level of one connection | Today; add, remove and copy return outcomes. Target: becomes the read/write configuration per connection and level (Epic 6349, see Tracker integration) |
| BlackoutPeriod | One row | Today, root only |
| RecurringBlackoutRule | One row | Today, root only |

Team and Portfolio stay two roots until Epic 6455 makes one unit root on a level. Their shared base class
`WorkTrackingSystemOptionsOwner` empties step by step as the settings move into value objects; Epic 6455 deletes what is
left. The other entities of this context (TerminologyEntry, AppSetting, OptionalFeature, UnitTypeLossNotice,
UpgradeNoteDismissal) are single-row roots. No follow-up.

| # | Rule | Today (file:line) | Home | Moved by |
|---|---|---|---|---|
| 8 | Process-behaviour baseline dates valid; state mappings valid; refinement valid; throughput history at least 1 day; stage rules valid | `API/Helpers/TeamSettingsChecks.cs`, `API/Helpers/PortfolioSettingsChecks.cs`, `API/Helpers/ThroughputHistoryValidator.cs`, called by all four unit save routes (`LeafUnitCollectionEndpoints`, `LeafUnitEndpoints`, `UpperUnitCollectionEndpoints`, `UpperUnitEndpoints`) | Stays in the shared API helpers: the throughput window may stay 0 only when the stored value is 0, so it needs the stored settings, and a value object built later would change which refusal comes first | #6782 moved the state mappings (row 12); #6869 removed 2026-12-21: create and edit already share one check, a move would add a service and remove no code |
| 9 | Staleness and blocked-staleness thresholds between 0 and 365 days | `Models/StalenessThresholds.cs`, when a save builds it | VO `StalenessThresholds`. A stored value out of range still loads; the two day columns stay the stored source. `StalenessPolicy` reads the VO | #6782, done |
| 10 | Forecast-filter and blocked rule sets are valid JSON with known fields | `API/Helpers/RuleSetValidation.cs`, called through the same settings checks by all four unit save routes | Stays in the shared API helper: both checks ask whether a field exists on the connection, so they are not a value's own rule | #6869 removed 2026-12-21, same reason as row 8 |
| 11 | Cycle-time end state after start state; names unique | `Models/CycleTimeDefinitions.cs`, when a save builds it | VO `CycleTimeDefinitions`, for a Team with a premium license. Stored definitions that break a rule still load | #6782, done |
| 12 | A state mapping has a state, unique names, a state in one mapping only, one category per mapping, no clash with state names or wait states | `Models/StateMappings.cs`, when a save builds it | VO `StateMappings`. Stored mappings that break a rule still load | #6782, done |
| 13 | Refinement days, cadence, refinement states, readiness votes, need band | `API/Helpers/RefinementSettingsValidator.cs:41-137` | Stays in the API validator, see "Refinement settings and baseline window stay" | — (#6783 removed) |
| 14 | Baseline both or neither set, end not in the future, end after start, minimum length, inside the cutoff | `Modules/FlowMetrics/Domain/BaselineValidationService.cs:26-84` | Stays a Flow metrics check that the controllers call, see "Refinement settings and baseline window stay" | — (#6783 removed) |
| 15 | Parent sources: known source, field exists on the connection, 1 to maximum sources | `API/Helpers/OwnerSettingRefusals.cs:22-111` | Partly in `ParentSources` already; the check against the connection's fields spans two aggregates, so it is a named policy for now. It moves with the per-connection-and-level settings | Epic 6349 |
| 16 | Feature WIP at least 1 | `OwnerSettingRefusals.cs:126`, `Modules/Forecasting/Domain/FeatureWip.cs:15-18` | VO `FeatureWip` | — |
| | Rows 17-20 are under Tracker integration | | | |
| 21 | Blackout period starts on or before its end | `Models/BlackoutPeriod.cs`, when it is built | Entity. A stored row that breaks the rule still loads | #6788, done |
| 22 | Recurring rule: at least one weekday, interval at least 1 week, end on or after start | `Models/RecurringBlackoutRule.cs`, when it is built | Entity. A stored row that breaks the rule still loads | #6788, done |

The controller and `API/Helpers` checks go when their value objects land.

**Create checks what update checks (since #6781).** Creating a Team or Portfolio runs the same checks as editing it, in the
same order and with the same texts (`API/Helpers/TeamSettingsChecks.cs`, `PortfolioSettingsChecks.cs`). Before that, API,
CLI and MCP callers could store settings that a later edit refused. The value-object moves of #6782 build on it.

**Refinement settings and baseline window stay (2026-12-11).** #6783 was to make both value objects. The maintainer
removed it. A save may send only part of the refinement settings, and what is left out keeps what the Team holds. The
sent values are merged over the Team twice: once to check them, and once over the Team being saved, which the save
reloads. Neither merge can go, so a value object would only move the rules, at the cost of about six new types. We look
at this again if something else starts saving these settings, such as units on levels (Epic 6455): one shared check in
`Models` would then pay off.

**Cross-aggregate references, today → target**

| Reference today | Where | Target | Removed by |
|---|---|---|---|
| `Team.WorkItems` ↔ `WorkItem.Team` | `Models/Team.cs`, `Models/WorkItem.cs`; `LighthouseAppContext.cs:432-434` | `Team.WorkItems` goes; a unit's items are read through a Work Items port keyed by unit id. The item points at its unit, never the reverse | S13 #6395 where it touches loading, otherwise S10 #6384. **Done** for `Team.WorkItems` (S10 A). `WorkItem.Team` becomes an id (the item points at its unit) with Epic #6455 (maintainer, 2026-12-10) |
| `Portfolio.Features` ↔ `Feature.Portfolios` | `Portfolio.cs:13`; `LighthouseAppContext.cs:312-314` | **Done** (S13 B, 2026-12-10): `Portfolio.Features` is gone; Work Items' `FeaturesOfPortfolio` answers it, keyed by the unit id. The join table and its column names are unchanged. `Feature.Portfolios` stays, so the many-to-many is still mapped from the Feature side | S13 #6395 where it touches loading, otherwise S10 #6384 |
| `Portfolio.OwningTeam` → Team | `Portfolio.cs:27`; `LighthouseAppContext.cs:513-517` | By id (general rule 1) | Epic #6455, which replaces Team and Portfolio (maintainer, 2026-12-10) |
| `WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnection` (Team, Portfolio) | `WorkTrackingSystemOptionsOwner.cs:99` | **Done** (S10 C, 2026-12-10): the unit holds its connection by id alone, and a unit on its connection (`TeamOnItsConnection`, `PortfolioOnItsConnection`) carries both where both are needed | S10 #6384 |

### Tracker integration

| Root | Consistency boundary | Today / target |
|---|---|---|
| WorkTrackingSystemConnection | The connection with Options, AdditionalFieldDefinitions and WriteBackMappingDefinitions (`WorkTrackingSystemConnection.cs:19-23`; cascades `LighthouseAppContext.cs:525-540`) | **Today.** Stays this shape until Epic 6349 |
| `Connection` | How we connect: URL, auth options, credentials | **Target** (Epic 6349) |
| OAuthCredential | One credential, keyed by `ConnectionId` | Today and target; separate root, written by the OAuth refresh |
| ConnectionHealthVerdict | One verdict, keyed by `ConnectionId` | Today and target; separate root, written by the health probe |

**Target (Epic 6349):** the read/write configuration per connection and level moves to Organisation set-up and joins
`ConnectionMapping`: item types per level, additional fields, write-back mappings, Closed Items Cutoff and later the
default states, with unit overrides. The write-back mapping rule (row 17) travels with it.

| # | Rule | Today (file:line) | Home | Moved by |
|---|---|---|---|---|
| 17 | A write-back mapping targets a field of this connection; date format required and valid for formatted text; one mapping per field and scope | `Models/WriteBack/WriteBackMappings.cs`, asked as `WorkTrackingSystemConnection.WriteBackMappingRefusals()` | Aggregate: today's connection, which holds both lists. Epic 6349 moves the lists, rule included | #6786, done |
| 18 | Secrets must be readable before save | `WorkTrackingSystemConnectionsController.cs:151` | Policy (needs the key ring) | stays |
| 19 | The connection works against the tracker | `WorkTrackingSystemConnectionsController.cs:160` | Policy (remote call) | stays |
| 20 | A connection used by a unit cannot be deleted | `Modules/TrackerIntegration/Application/ConnectionInUsePolicy.cs` | Policy `ConnectionInUsePolicy`, reading unit usage through Organisation set-up's port. The check and the delete are two steps that nothing ties together: by the cascading key, a unit put on the connection in between goes with it (read from the mapping, not measured) | #6786, done |

**Cross-aggregate references:** `WriteBackMappingDefinition.AdditionalFieldDefinition`
(`LighthouseAppContext.cs:565-570`) is inside the connection aggregate and stays. S10 #6384 records the target owner
of the additional-field and write-back tables as Organisation set-up, marked "target — moves with Epic 6349".

### Work Items

| Root | Consistency boundary | Today / target |
|---|---|---|
| Item above the leaf (today `Feature`) | The item, its remaining work per leaf unit (`FeatureWork`) and its dependency references | Since S13 A (2026-12-06) `Feature` no longer holds forecasts or forecast logic. Target: `FeatureWork` stays inside, written with the item by the roll-up, holding the leaf unit's id only |
| Leaf item (today `WorkItem`) | The item only | Root only (seed; no rule spans two items) |
| State transitions, blocked spells | Separate append-only records keyed by item id (any level) | Today and target (already FK-only, `LighthouseAppContext.cs:436-510`); written once by the capture handlers, never changed |

Rules already in the item: one `FeatureWork` per leaf unit, duplicates removed (`AddOrUpdateWorkForTeam`); dependency
references read-only, rewritten only by the reconciler. The sync stays untokened. RefreshLog is an append-only record. No follow-up.

**Cross-aggregate references, today → target**

| Reference today | Where | Target | Removed by |
|---|---|---|---|
| `FeatureWork.Team` → Team, and `Feature.Teams` through it | `Models/FeatureWork.cs`; `LighthouseAppContext.cs:254-258` | **Done** (S13 B, 2026-12-10): `FeatureWork` holds the leaf unit's id (`TeamId`) and `Feature.Teams` is gone; readers get the name through `IUnitReader` | S13 #6395 |
| `Feature.Forecasts`, `Feature.StartForecasts` | `Models/Feature.cs`; `LighthouseAppContext.cs:270-284, 306-310` | **Done for the item side** (S13 A, 2026-12-06): moved to the `ItemForecast` aggregate (Forecasting), by item id; `Feature` holds no forecast navigation | S13 #6395 |
| Forecast logic on `Feature` (`AggregatedWhenForecast`, `GetLikelhoodForDate`, `TeamsWithoutForecast`, `WhenWorkBegins`) | `Models/Feature.cs` | **Done** (S13 A, 2026-12-06): moved to `ItemForecast` in Forecasting | S13 #6395 |
| `Feature.Portfolios` | see Organisation set-up | Stays until units are on levels | Epic #6455 |

### Forecasting

| Root | Consistency boundary | Today / target |
|---|---|---|
| Forecast of an item | The when-forecast, the start-forecast and their results for one item, referring to it by id (today always a Feature, so `FeatureId`) | **Built** by S13 A (2026-12-06) as `ItemForecast`, the first extension table of its kind, read through `IItemForecastReader` and written through `IItemForecastStore`; `Feature` no longer holds it. Named for "the forecast of an item", not "of a Feature" |
| LeafCapacity | Single row, keyed by the leaf unit's id | Today; `FeatureWip` is its VO |
| ForecastFingerprint | Single row, keyed by unit id | Today (keyed by Portfolio id); target names the key as unit id |

The forecast round stays a process that ends with `ForecastRoundFinished`; it is not an aggregate. Rule already held:
the forecast and start-forecast sets are replaced together in one pass.

**Cross-aggregate references, today → target**

| Reference today | Where | Target | Removed by |
|---|---|---|---|
| `WhenForecast.Feature`, `StartForecast.Feature` | `Models/Forecast/WhenForecast.cs:27`, `StartForecast.cs:53` | Item id. **Done** (S13 A, 2026-12-06) | S13 #6395 |
| `WhenForecast.Team`, `StartForecast.Team` | `WhenForecast.cs:31`, `StartForecast.cs:57`; `LighthouseAppContext.cs:300-304, 519-523` | Unit id (general rule 1). **Done** for these two rows by S13 A (2026-12-06): they hold the Team by id only | S10 #6384; S13 #6395 where it already touches that code |
| `LeafCapacity.Team` | `Modules/Forecasting/Domain/LeafCapacity.cs:14`; `LighthouseAppContext.cs:343` | Unit id (general rule 1) | Epic #6455, which replaces Team and Portfolio (maintainer, 2026-12-10) |
| `ForecastFingerprint.Portfolio` | Gone | Unit id (general rule 1). **Done**: it holds `PortfolioId` only | S10 #6384 |

### Flow metrics

No aggregate. The four snapshot tables (`BlockedCountSnapshot`, `PercentilesOverTimeSnapshot`,
`ProcessBehaviorSnapshot`, `WithinSleSnapshot`) are append-only read models; the snapshot guardrail applies.
`BaselineValidationService` validates a unit setting but lives here, and stays here (row 14).

### Promises

| Root | Consistency boundary | Today / target |
|---|---|---|
| Delivery | One Delivery: name, dates, selection (by hand or by rule set), source binding, forecast publishing | Today rich and tokened; holds the ids of its Features and of its Portfolio. Promises works its numbers out outside it (`DeliveryMetrics`), from Features and forecasts it asks Work Items and Forecasting for (#6785) |
| DeliveryNote, DeliveryClosureRecord, DeliveryMetricSnapshot | Separate records keyed by `DeliveryId` | Today (FK-only, `LighthouseAppContext.cs:612-655`); the closure record and metric snapshot are value records under the guardrail |

Rules already in the Delivery: refuses writes when archived and when source-bound; `Archive` refuses twice;
`ReplaceFeatures` keeps the token when nothing changed; name required.

| # | Rule | Today (file:line) | Home | Moved by |
|---|---|---|---|---|
| 1 | A Delivery needs a name | `API/DeliveriesController.cs:606-608` (duplicate) | Aggregate (constructor already) | — |
| 2 | A hand-entered Delivery date is in the future | `DeliveriesController.cs:612` | Boundary (a source-bound date is not the user's) | stays |
| 3 | A source-bound Delivery names its source | `Models/DeliverySource.cs`, when it is built | VO `DeliverySource`, which the Delivery is bound by. A stored row that breaks the rule still loads | #6784, done |
| 4 | Follow only a source that resolved and carries a date | `DeliveriesController.cs:475-477, 592` | Policy (remote lookup) | stays |
| 5 | Rule selection needs at least one condition | `Models/DeliveryRuleSet.cs`, when it is built | VO `DeliveryRuleSet`. A stored row that breaks the rule still loads | #6784, done |
| 6 | Selection mode is a known value | `DeliveriesController.cs:281` | Boundary | stays |
| 7 | A note needs text | `Models/DeliveryNoteText.cs`, when it is built | VO `DeliveryNoteText`, which the note is written and edited with. A stored blank note still loads | #6784, done |

**Cross-aggregate references, today → target**

| Reference today | Where | Target | Removed by |
|---|---|---|---|
| `Delivery.Features`, `TeamsWithoutForecast`, `CalculateMetrics` reading Feature forecasts | Gone. The Delivery holds link rows (`Models/DeliveryFeature.cs`) | Feature ids; metrics from a Promises domain service over the forecast read port | #6785, done |
| `Delivery.Portfolio` | Gone | Unit id (general rule 1) | #6785, done |

### Signals

Target only. No aggregate today.

### Refinement

The refinement settings are held by the leaf unit and checked by the API validator (row 13). `SizingLogEntry` is an append-only record keyed by
unit id. No aggregate root of its own.

### Reports

`Report` is a single-row root, tokened; `Report.For` builds exactly one owner, with a database check constraint.
`ReportNote` is a separate record keyed by `ReportId`.

| # | Rule | Today (file:line) | Home | Moved by |
|---|---|---|---|---|
| 30 | A bulk run creates at most `ReportBulkRun.MostPerRun` reports | `API/ReportsController.cs:44-72` | Policy (a request limit) | stays |
| 31 | Edits carry the token | `API/ReportsControllerBase.cs:35` | Boundary (concurrency mechanism) | stays |

### Access

| Root | Consistency boundary | Today / target |
|---|---|---|
| UserProfile | One user with its UserPermissions | `UserWithPermissions`, built from the rows in `RbacAdministrationService`; the EF rows stay plain |
| ApiKey | One key with its ApiKeyPermissions (cascade `LighthouseAppContext.cs:189-193`) | `ApiKeyWithPermissions`, built from the rows; the EF rows stay plain |
| RbacGroupMapping | Single row | Today and target |
| EveryoneSignedInSetting | Single row | Today and target |

`RoleInScope` (VO): a role and a scope that is organisation-wide, all units or a unit id. It is level-neutral; Epic 6455
replaces "Team or Portfolio" with "unit on a level" inside it. Everything stays behind `IRbacAdministrationService`.
EmbedSessionToken is a single-row root. No follow-up.

| # | Rule | Today (file:line) | Home | Moved by |
|---|---|---|---|---|
| 23 | Bootstrap only while no System Admin exists | `Modules/Access/Domain/BootstrapPolicy.cs` | Policy `BootstrapPolicy` | #6787, done |
| 24 | Never remove the last System Admin | `LastSystemAdminPolicy.cs` | Policy `LastSystemAdminPolicy`, also when removing a user; one request at a time | #6787, done |
| 25 | A role must be valid for its scope | `RoleInScope.cs` | VO `RoleInScope` | #6787, done |
| 26 | Removing unit assignments only for a unit scope | `RoleInScope.cs` | VO (the scope inside `RoleInScope`) | #6787, done |
| 27 | Only a System Admin changes everyone-signed-in; token required | `RbacAdministrationService.cs:1034-1045` | Boundary (authorization, not a data invariant) | stays |
| 28 | Group value required; role valid for scope; no duplicate group, role and scope | `RoleInScope.cs`, `GroupRuleUniquenessPolicy.cs`; the required value in `RbacAdministrationService` | VO, plus policy `GroupRuleUniquenessPolicy` | #6787, done |
| 29 | An API key needs a name; scope entries valid | `ApiKeyWithPermissions.cs`, `RoleInScope.cs` | Aggregate `ApiKeyWithPermissions` / VO | #6787, done |

#6787 runs under the `thorough` profile with the existing RBAC tests unmodified. Its DESIGN found no guard
against two concurrent "remove System Admin" requests; by maintainer decision it adds none.

### Licensing

`LicenseInformation` is a single-row root. The free-tier limits stay a policy
(`Modules/Licensing/Contracts/DefaultFreeTierLimit.cs`).

## S07c #6379 is not adopted (superseded)

Story S07c (ADO #6379) proposed replacing the base class `WorkTrackingSystemOptionsOwner` with a `WorkTrackingOptions` value object.
It is not adopted, for these reasons:

- The unit-settings value objects of this ADR (#6782) already move the settings out of the base class into
  value objects the unit holds.
- Epic 6349 turns settings into defaults per level and connection with explicit overrides per unit; the connection
  keeps only URL, credentials and health. The unit-settings value objects serve both layers. A `WorkTrackingOptions`
  value object built today would bake in today's two-layer shape, and Epic 6349 would replace it.
- Epic 6455 removes Team and Portfolio. With one unit type, the inheritance has nothing left to share.

The base class therefore empties step by step, and Epic 6455 deletes what is left. The reference from a unit to its
connection became an id with S10 #6384. Story #6379 closes with no code.

## Follow-ups

Created under Epic 6511 on 2026-12-05. Each is behaviour-free (except #6781) and releasable alone. Listed in run order.

**State on 2026-12-11:** all delivered, except #6783, which the maintainer removed. Open: rows 8 and 10, which no Story
moves and which wait for the maintainer, and row 15, which waits for Epic 6349.

| Order | Story | What it does | Depends on | Elevator pitch |
|---|---|---|---|---|
| 1 | #6781 | Creating a Team or Portfolio checks the same settings rules as editing it (behaviour change) | — | Before: API, CLI and MCP callers could create a Team or Portfolio with settings a later edit refuses. After: create refuses them too. This is the one user-visible behaviour change. |
| 2 | #6782 S08-F1 | Unit settings become value objects (rows 8-12) | #6781 | Before: each unit setting rule lived in controller helpers and was checked twice. After: each setting checks itself once when built, ready for units on levels. |
| 3 | #6783 S08-F2 | Removed on 2026-12-11, see "Refinement settings and baseline window stay" | — | — |
| 4 | #6784 S08-F3 | Delivery rules move onto the Delivery, its rule set and its note (rows 3, 5, 7) | — | Before: three Delivery rules were checked only by the controllers. After: the Delivery, its rule set and its note refuse invalid values wherever they are built. |
| 5 | #6785 S08-F4 | A Delivery refers to its Features by id | S13 #6395 (the forecast read port) | Before: a Delivery loaded whole Features and their forecasts. After: it holds Feature ids and reads metrics through a port, so Promises no longer loads Work Items. |
| 6 | #6786 S08-F5 | Write-back mapping rule onto the connection; `ConnectionInUsePolicy` (rows 17, 20) | — | Before: the write-back and connection-in-use rules lived in two controllers. After: the connection and a named policy hold them, unit-tested alone. |
| 7 | #6787 S08-F6 | Access aggregates, `RoleInScope` and the System Admin policies (rows 23-26, 28-29); `thorough` profile | — | Before: Access rules lived in one service of over 1,500 lines. After: the user, the API key, `RoleInScope` and two named policies hold them. |
| 8 | #6788 S08-F7 | Blackout rules move into their entities (rows 21-22) | — | Before: blackout rules lived in the application services. After: each blackout entity refuses an invalid date range or recurrence itself. |

Owned elsewhere:

- **S13 #6395** (done): the Forecast aggregate; `FeatureWork` holds the unit id; removing `Team.WorkItems` and
  `Portfolio.Features` where it touches loading.
- **S10 #6384** (done): the unit's connection by id; removing `Team.WorkItems` and `Portfolio.Features` otherwise; the
  data-ownership table and rules.
- **Epic 6349**: the `Connection` aggregate and the per-connection-and-level configuration.
- **Epic 6455**: one unit root and one item model on a level.

Each follow-up's DESIGN checks that its mapping needs no schema change.

## Alternatives considered

- **One unit root with a level now.** Rejected: that is Epic 6455's work; doing it here would build it twice.
- **Unit settings rules as methods on Team and Portfolio, or left in `API/Helpers`.** Rejected: methods bind the rules
  to today's two unit types; helpers keep the duplication and the create/update gap.
- **Transitions and blocked spells as children of the item.** Rejected: they are written by handlers, already FK-only,
  and never change.
- **One forecast aggregate per forecast round.** Rejected: the round is a process; the forecast of one item is
  rewritten as one set.
- **The Delivery keeps Feature objects.** Rejected: it couples Promises to Work Items and Forecasting loads.
- **OAuthCredential inside the connection aggregate.** Rejected: it is written by another process at other times.
- **A collection aggregate (for example "System Administrators") for rules that span rows.** Rejected: a named policy
  plus the store's guard is smaller.
- **Permissions as their own root.** Rejected: "role valid for scope" touches one user's permissions.
- **One follow-up per context.** Rejected: one per aggregate or value-object group keeps each small and releasable.
- **S07c's `WorkTrackingOptions` value object.** Rejected; see above.

## Consequences

- **Positive**: each rule has one named home, so it is checked once and tested alone.
- **Positive**: boundaries named by role and level survive Epic 6455; the settings value objects serve Epic 6349's
  default and override layers.
- **Positive**: the create path and the update path check the same rules after #6781.
- **Positive**: removing object references across aggregates makes loads smaller and owners clear, without changing
  what a past snapshot shows.
- **Negative**: Team and Portfolio stay two roots with a shared base class until Epic 6455.
- **Negative**: the connection keeps both concerns (how we connect, how a level is read and written) until Epic 6349.
- **ARCHITECTURE.md §4**: N/A, no new context or context-map edge.
- **Negative**: the work was spread over eight follow-ups and parts of S13 and S10, all finished by 2026-12-11.
- **Negative**: the parent-sources check against the connection's fields (row 15) stays a policy across two
  aggregates until Epic 6349 moves it with the per-connection-and-level settings.
