# S08 #6381 Aggregates and invariants: design-level Event Storming seed

Status: **seed for the session, not decisions.** Every root, boundary and home below is a CANDIDATE. The session with
the maintainer decides. Built on the S01 Big Picture board
(`docs/feature/story-6357-s01-bounded-contexts-context-map/event-storming/board.md`) and ADR-270's eleven contexts.

Read from today's code on 2026-12-05. Line numbers are from that read. Items marked **unverified** were not re-read
today and must be checked before anyone relies on them.

Paradigm: object-oriented (project instructions). Jev was not used (refused in this installation).

---

## 1. Baseline re-count (old → new)

| Claim in the brief or the Epic | Old | Today | Where |
|---|---|---|---|
| `DbSet`s in `LighthouseAppContext` | 33 (S10 brief) | **45** | `Data/LighthouseAppContext.cs:38-126` |
| Concurrency-tokened entities | 7 "config roots" (ARCHITECTURE.md §7) | **11**: Team, Portfolio (both through `WorkTrackingSystemOptionsOwner.cs:9`), WorkTrackingSystemConnection, Delivery, UserProfile, RbacGroupMapping, EveryoneSignedInSetting, ApiKey, OrganisationStructureRecord, ConnectionLevelMappingRecord, Report | `LighthouseAppContext.cs:355-385, 753, 790, 915` |
| Domain event types | 15 in `Models/Events/*` | **20**, all in the publishers' `Modules/<Context>/Contracts`. `Models/Events` holds only `IDomainEvent` | see §2 |
| Team | tokened root | exists, `Models/Team.cs`; still holds Feature WIP and throughput columns as a copy; the forecasting inputs now live in `LeafCapacity` (Forecasting) | `Models/Team.cs`, `Modules/Forecasting/Domain/LeafCapacity.cs` |
| Portfolio | tokened root | exists, `Models/Portfolio.cs` (236 lines); holds `Features` and `OwningTeam` navigations | `Portfolio.cs:13, 27` |
| WorkTrackingSystemConnection | tokened root | exists, `Models/WorkTrackingSystemConnection.cs`; children Options, AdditionalFieldDefinitions, WriteBackMappingDefinitions | `WorkTrackingSystemConnection.cs:19-23`; cascades `LighthouseAppContext.cs:525-540` |
| Delivery | tokened root | exists, **rich**: refusals for archived and source-bound, token moved by the aggregate itself (`MarkAsChanged`) | `Models/Delivery.cs` (682 lines) |
| UserProfile / RbacGroupMapping / ApiKey | tokened roots | exist (`Models/Auth`, `Models/Authorization`), all anemic (17-27 lines). Their rules sit in `RbacAdministrationService` (1,568 lines), which writes `LighthouseAppContext` directly | `Modules/Access/Application/RbacAdministrationService.cs` |
| Feature | "rich exception" | exists, `Models/Feature.cs` (352 lines). Still navigates to `Forecasts`, `StartForecasts`, `FeatureWork→Team`, `Portfolios`; still carries forecast logic (`GetLikelhoodForDate`, `AggregatedWhenForecast`) | `Models/Feature.cs` |
| WorkItem | anemic | exists, 29 lines, `Team` navigation, no rules | `Models/WorkItem.cs` |
| Report | "not tokened" (implied) | exists and **is tokened**; `Report.For` builds exactly one owner (plus a DB check constraint) | `Models/Reports/Report.cs`, `LighthouseAppContext.cs:891-915` |
| Not in the brief | | **`OrganisationStructure`** and **`ConnectionMapping`** (Epic 6474) are already rich aggregates with outcome types and compare-and-set tokens | `Modules/OrganisationSetup/Domain/Structure/OrganisationStructure.cs`, `Domain/Mapping/ConnectionMapping.cs` |
| Not in the brief | | **`LeafCapacity`** (one per Team) and **`ForecastFingerprint`** (one per Portfolio), Forecasting extension tables keyed by unit id | `LighthouseAppContext.cs:339-353` |
| FeatureRepository include shape | `FeatureRepository.cs:59-66` | **unverified** today (ADR-290 changed the repositories) | |

---

## 2. Design-level seed per context

Notation: CMD command, EVT domain event type in code, POL policy/handler, ENT entities touched, AGG? candidate root.

### Organisation set-up
- CMD: create/delete unit (`UnitLifecycleService`), change unit settings (`UnitSettingsService`, Team/Portfolio controllers), rename/remove/add level (`LevelAdministrationService`), change connection mapping (`ConnectionMappingAdministrationService`), save connection (`Application/Connections/ConnectionSaveService.cs`), blackout periods and recurring rules, Feature ordering and Feature rank, level freshness.
- EVT (all in `Modules/OrganisationSetup/Contracts/`): `UnitCreated`, `UnitDeleted`, `UnitRefreshRequested`, `LevelRenamed`, `LevelRemoved`, `LevelFreshnessChanged`, `BlackoutConfigurationChanged`, `FeatureOrderingPolicyChanged`, `FeatureRankChanged`, `ConnectionFetchShapeChanged` (published from `ConnectionSaveService.cs:277` and `ConnectionMappingAdministrationService.cs:196`).
- POL in other contexts react (see the context sections). `UnitCreated`, `LevelRenamed`, `LevelRemoved`: no handler found.
- ENT: Team, Portfolio, OrganisationStructureRecord/LevelRecord, ConnectionMappingRecord/ConnectionLevelMappingRecord, BlackoutPeriod, RecurringBlackoutRule, TerminologyEntry, AppSetting, OptionalFeature, UnitTypeLossNotice, UpgradeNoteDismissal.
- AGG? **Team** — boundary: its own settings (states, state mappings, cycle-time definitions, staleness, refinement settings, parent sources, estimation). Reason: two admins editing the same Team already 409 on its token; all its validators read only the Team plus its connection.
- AGG? **Portfolio** — same shape as Team. Reason: same token, same validators. Open: `Portfolio.Features` belongs to Work Items, not here.
- AGG? **OrganisationStructure** (already one) — levels and their names; rename/remove/add return outcomes.
- AGG? **ConnectionMapping** (already one) — item types per level of one connection; add/remove/copy return outcomes.
- AGG? BlackoutPeriod, RecurringBlackoutRule — one root each, root only. Reason: their rules (`start ≤ end`, at least one weekday) concern one row.
- Hot spot: Team/Portfolio share the base class `WorkTrackingSystemOptionsOwner` (320 lines). S07c weighs a value object instead.

### Tracker integration
- CMD: create/change/delete connection, validate connection (remote call), OAuth connect/refresh, record connection health.
- EVT: **none**. `ConnectionFetchShapeChanged` is published by Organisation set-up.
- ENT: WorkTrackingSystemConnection (+ Options, AdditionalFieldDefinition, WriteBackMappingDefinition), OAuthCredential, ConnectionHealthVerdict.
- AGG? **WorkTrackingSystemConnection** with its three child lists. Reason: write-back mappings must point at an additional field of the same connection (`WriteBackMappingValidator.cs:23`), and the cascades already delete them together.
- AGG? **OAuthCredential**, **ConnectionHealthVerdict** — separate roots referencing `ConnectionId` (already mapped with no navigation, `LighthouseAppContext.cs:543-560`). Reason: written by different processes (OAuth refresh, health probe) at other times than an admin edit.

### Work Items
- CMD: refresh a Team, refresh a Portfolio (sync), place an item under a parent, capture blocked/unblocked, reconcile dependencies.
- EVT (`Modules/WorkItems/Contracts/`): `TeamDataRefreshed` (`TeamDataService.cs:20`), `PortfolioFeaturesRefreshed` (`Services/Implementation/BackgroundServices/Update/PortfolioUpdater.cs:119`), `WorkItemTransitioned`, `WorkItemBlocked`, `WorkItemUnblocked`, `WorkItemBecameStale`, `FeatureBlocked`, `FeatureUnblocked` (all collected in `WorkItemService.cs`, e.g. 463-571, 1266-1308).
- POL: `WorkItemBlockedTransitionCapture/CloseHandler`, `FeatureBlockedTransitionCapture/CloseHandler`, `ConnectionFetchShapeChangedUpdateTriggerHandler`, `LevelFreshnessChangedWakeUpHandler`, `PortfolioDeletedOrphanedFeatureCleanupHandler`, `TeamDeletedRefreshLogCleanupHandler`, `ForecastRoundFinishedRefreshLogHandler`. `WorkItemTransitioned`, `WorkItemBecameStale`: no handler found.
- ENT: WorkItem, Feature, FeatureWork, FeatureDependencyReference, Work Item/Feature state and blocked transitions, RefreshLog.
- AGG? **Feature** with FeatureWork and DependsOnReferences. Reason: `Size`, `IsOpenWithoutChildWorkItems` and `AddOrUpdateWorkForTeam` (one FeatureWork per Team, duplicates removed) read and change these together; `DependsOnReferences` is already read-only and rewritten only by the reconciler.
- AGG? **WorkItem**, root only. Reason: no rule spans two Work Items.
- AGG? Transitions and blocked spells: separate append-only records keyed by item id (already FK-only, `LighthouseAppContext.cs:436-510`), or children of the item? Question 4.
- Not touched by the aggregate: the sync is never tokened on purpose (ARCHITECTURE.md §7).

### Flow metrics
- CMD: none from users; recordings on events.
- EVT: none published.
- POL: snapshot recorders and cache invalidation on `TeamDataRefreshed` / `PortfolioFeaturesRefreshed` / `BlackoutConfigurationChanged` / `UnitDeleted` (`Modules/FlowMetrics/Application/Policies/*`, `ReconstructionMemo.cs`).
- ENT: four snapshot tables.
- AGG? Each snapshot row is a read model, not an aggregate. Recommendation: list as "no aggregate, read models only".
- Rule: `BaselineValidationService` (`Modules/FlowMetrics/Domain/BaselineValidationService.cs:26-84`) validates a unit setting but lives here.

### Forecasting
- CMD: run a forecast round (`Adapters/Background/ForecastUpdater.cs`), manual forecast, change leaf capacity, write-back of forecasts.
- EVT (`Modules/Forecasting/Contracts/`): `PortfolioForecastsUpdated` (`ForecastUpdater.cs:295`), `ForecastRoundFinished` (`ForecastUpdater.cs:259`).
- POL: forecast triggers on `TeamDataRefreshed`, `FeatureOrderingPolicyChanged`, `FeatureRankChanged`, `UnitDeleted`; input invalidation on `UnitRefreshRequested` (`Application/Policies/*`).
- ENT: WhenForecast, StartForecast (both `ForecastBase`), IndividualSimulationResult, LeafCapacity, ForecastFingerprint.
- AGG? **Forecast of one Feature** (its WhenForecasts + StartForecasts + results), referencing `FeatureId`. Reason: `Feature.SetFeatureForecasts` and `SetStartForecasts` say both sets are cleared and rewritten together in one pass. This is the S13 pilot.
- AGG? **LeafCapacity** (per Team), root only; `FeatureWip` is already a value object refusing values below 1 (`Domain/FeatureWip.cs:15-18`).
- AGG? **ForecastFingerprint** (per Portfolio), root only.

### Promises
- CMD: create/rename/reschedule/archive/unarchive Delivery, select Features by hand or by rule, bind to/unbind from a source (Jira Release), sync from source, set forecast publishing, add/edit note.
- EVT: **none** (promise lifecycle events are target only).
- POL: `DeliveryForecastPublishingHandler`, `DeliveryMetricSnapshotRecordingHandler` on `PortfolioForecastsUpdated`.
- ENT: Delivery, DeliveryClosureRecord, DeliveryMetricSnapshot, DeliveryNote.
- AGG? **Delivery** (already rich). Boundary today includes Feature objects (question 7).
- AGG? DeliveryNote, DeliveryClosureRecord, DeliveryMetricSnapshot — separate records by `DeliveryId` (already FK-only, `LighthouseAppContext.cs:612-655`).

### Signals
- Target only. Nothing to seed.

### Refinement
- CMD: save refinement settings (through the Team settings), record a sizing vote/log entry.
- EVT: none.
- ENT: `RefinementSettings` (on Team), SizingLogEntry.
- AGG? RefinementSettings as a value object of the Team; SizingLogEntry as an append-only record by `TeamId`. Reason: its rules (`RefinementSettingsValidator.cs:41-137`) read only the settings and the Team's states.

### Reports
- CMD: create report (single and bulk), rename, delete, add note.
- EVT: none ("Report created" is target).
- ENT: Report, ReportNote.
- AGG? **Report**, root only (tokened). ReportNote separate by `ReportId`.

### Access
- CMD: bootstrap first System Admin, grant/revoke System Admin, delete user, set Team/Portfolio member role, remove assignments of a unit, group mappings, everyone-signed-in setting, API keys, embed sessions.
- EVT: none. POL: `UnitDeletedMembershipCleanupHandler`.
- ENT: UserProfile, UserPermission, RbacGroupMapping, EveryoneSignedInSetting, ApiKey, ApiKeyPermission, EmbedSessionToken.
- AGG? **UserProfile with its UserPermissions**. Reason: role-valid-for-scope checks touch one user's permissions.
- AGG? **ApiKey with its ApiKeyPermissions** (cascade already, `LighthouseAppContext.cs:189-193`).
- AGG? **RbacGroupMapping**, **EveryoneSignedInSetting**, root only.
- "Last System Admin" spans all users: a policy, not one aggregate (question 10).

### Licensing
- CMD: import licence. EVT: none (three licence events are target). ENT: LicenseInformation.
- AGG? LicenseInformation, root only. Free-tier limits are a policy (`Modules/Licensing/Contracts/DefaultFreeTierLimit.cs`).

---

## 3. Invariant inventory

Most rules sit in **controller helpers under `API/Helpers`**, not in services. Homes are candidates.

### 3a. Enforced outside the entity today

| # | File:line | Rule in plain words | Candidate home | Why |
|---|---|---|---|---|
| 1 | `API/DeliveriesController.cs:606-608` | A Delivery needs a name | Aggregate (already in the `Delivery` constructor too) | Duplicate of the constructor check |
| 2 | `DeliveriesController.cs:612` | A hand-entered Delivery date is in the future | Stays at the boundary | ADR-169 kept it there on purpose: a source-bound date is not the user's |
| 3 | `DeliveriesController.cs:599-602` | A source-bound Delivery names its source | Aggregate (`BindToSource`) | One Delivery's own fields |
| 4 | `DeliveriesController.cs:475-477, 592` | Follow only a source that resolved and carries a date | Policy | Needs a remote lookup |
| 5 | `DeliveriesController.cs:738-740` | Rule selection needs at least one rule condition | Value object (rule set) | Pure value |
| 6 | `DeliveriesController.cs:281` | Selection mode is a known value | Stays at the boundary | Wire input check |
| 7 | `API/DeliveryNotesController.cs:61, 108` | A note needs text | Value object or note constructor | One value |
| 8 | `API/TeamsController.cs:103-133` (create), `API/TeamController.cs:216-267` (update) | Process-behaviour baseline dates valid; state mappings valid; refinement valid; throughput history ≥ 1 day; stage rules valid | Value objects on the Team (baseline, state mappings, throughput window) | Each reads one Team only |
| 9 | `TeamController.cs:53-58, 274-283`; reused at `API/PortfolioController.cs:118-125` | Staleness and blocked-staleness thresholds between 0 and 365 days | Value object (staleness threshold) | Same knowledge used by two controllers through a Team controller constant |
| 10 | `TeamController.cs:294` (`ValidateTeamRuleSets`), `PortfolioController.cs:130` | Forecast-filter / blocked rule sets are valid JSON with known fields | Value object (rule set) | Pure value plus the unit's fields |
| 11 | `TeamController.cs:264` → `API/Helpers/CycleTimeDefinitionValidator.cs:8, 24` | End state after start state; cycle-time names unique | Value object list on the unit | One unit's settings |
| 12 | `API/Helpers/StateMappingValidator.cs:43-158` | A mapping has a state, unique names, a state in one mapping only, one category per mapping, no clash with state names or wait states | Value object (state mappings) on the unit | One unit's settings |
| 13 | `API/Helpers/RefinementSettingsValidator.cs:41-137` | Refinement days, cadence 1..max weeks, refinement states from To Do/Doing, readiness votes, need band 0-100 low<high | Value object (`RefinementSettings`) | One Team's settings |
| 14 | `Modules/FlowMetrics/Domain/BaselineValidationService.cs:26-84` | Baseline both or neither set, end not future, end after start, minimum length, inside cutoff | Value object (baseline window); needs today's date | Lives in Flow metrics, validates a unit setting |
| 15 | `API/Helpers/OwnerSettingRefusals.cs:22-111` | Parent sources: known source, field exists on the connection, 1..max sources | Already partly in `ParentSources` (throws); rest is a cross-aggregate check (unit + connection) | Reads the connection |
| 16 | `OwnerSettingRefusals.cs:126` + `Modules/Forecasting/Domain/FeatureWip.cs:15-18` | Feature WIP at least 1 | Already a value object | Done |
| 17 | `API/WorkTrackingSystemConnectionsController.cs:104`, `WorkTrackingSystemConnectionController.cs:139` → `API/Helpers/WriteBackMappingValidator.cs:23-54` | Write-back mapping targets a field of this connection; date format required and valid for formatted text; one mapping per field and scope | Aggregate (connection) | Spans the connection's own children |
| 18 | `WorkTrackingSystemConnectionsController.cs:151` | Secrets must be readable before save | Stays a policy | Needs the key ring |
| 19 | `WorkTrackingSystemConnectionsController.cs:160` | Connection works against the tracker | Stays a policy | Remote call |
| 20 | `WorkTrackingSystemConnectionController.cs:168-170` | A connection used by a unit cannot be deleted | Policy (cross-aggregate) | Needs all units |
| 21 | `Modules/OrganisationSetup/Application/BlackoutPeriodService.cs:96` | Start on or before end | Value object (date range) or entity constructor | One row |
| 22 | `Modules/OrganisationSetup/Application/RecurringBlackoutRuleService.cs:73, 78, 83` | At least one weekday; interval ≥ 1 week; end on/after start | Entity / value object (`WeeklyRecurrence` exists) | One row |
| 23 | `Modules/Access/Application/RbacAdministrationService.cs:481` | Bootstrap only while no System Admin exists | Policy | Spans all users |
| 24 | `RbacAdministrationService.cs:557` | Never remove the last System Admin | Policy | Spans all users |
| 25 | `RbacAdministrationService.cs:725-735, 772-781` | Role must be valid for a Team/Portfolio scope | Value object (role-in-scope) or UserProfile aggregate | One permission |
| 26 | `RbacAdministrationService.cs:855` | Removing unit assignments only for a unit scope | Value object (scope) | One value |
| 27 | `RbacAdministrationService.cs:1034-1045` | Only a System Admin changes everyone-signed-in; token required | Authorization + boundary | Not a data invariant |
| 28 | `RbacAdministrationService.cs:1086-1097, 1157-1161, 1402` | Group value required; role valid for scope; no duplicate group/role/scope | Value object + uniqueness policy | Uniqueness spans rows |
| 29 | `API/ApiKeyController.cs:33, 55` | API key needs a name; scope entries valid | ApiKey aggregate / value object | One key |
| 30 | `API/ReportsController.cs:44-72` | Bulk run at most `ReportBulkRun.MostPerRun` | Stays a policy | A request limit |
| 31 | `API/ReportsControllerBase.cs:35` | Edits carry the token | Boundary | Concurrency mechanism |

**Finding to check in the session:** the create paths run fewer checks than the update paths. Team create
(`TeamsController.cs:103-133`) does not run the staleness range, rule-set or cycle-time checks that Team update runs;
Portfolio create (`PortfoliosController.cs:94-107`) does not run the staleness range or blocked rule-set check that
Portfolio update runs. Whether the UI can send such values on create is **unverified**. Moving the rule onto the
aggregate or value object would close the gap, but that is a behaviour change, not a behaviour-free move.

### 3b. Already in entities / value objects

- `Delivery`: refuses writes when archived (`Delivery.cs:522-528`, ADR-164) and when source-bound (`535-541`, ADR-169); `Archive` refuses twice (`454-470`); `ReplaceFeatures` keeps the token when nothing changed (`483-520`); name required in the constructor.
- `Feature`: one FeatureWork per Team, duplicates removed (`AddOrUpdateWorkForTeam`); dependency references read-only, rewritten only by the reconciler; forecast and start forecast sets replaced together.
- `OrganisationStructure` (rename/remove/add level return outcomes; constructor refuses invalid levels, line 21) and `ConnectionMapping` (add/remove/copy outcomes).
- `FeatureWip`, `ParentSources` (maximum), `StalenessPolicy`, `WeeklyRecurrence`, `Report.For` (exactly one owner).
- `Portfolio.ForecastInputFingerprint` is never written back by a normal save (`LighthouseAppContext.cs:398-402`).

---

## 4. Cross-aggregate object references

| Entity.property → target | Where | Crosses context? |
|---|---|---|
| `Feature.Forecasts` → WhenForecast (→ SimulationResults) | `Models/Feature.cs`; cascade `LighthouseAppContext.cs:270-274, 306-310` | Work Items → Forecasting |
| `Feature.StartForecasts` → StartForecast | `Models/Feature.cs`; `LighthouseAppContext.cs:280-284` | Work Items → Forecasting |
| `Feature.Forecast` (computed `AggregatedWhenForecast`), `GetLikelhoodForDate`, `TeamsWithoutForecast`, `WhenWorkBegins` | `Models/Feature.cs` | forecast logic on a Work Items entity |
| `FeatureWork.Team` → Team | `Models/FeatureWork.cs`; `LighthouseAppContext.cs:254-258` | Work Items → Organisation set-up |
| `Feature.Teams` (via FeatureWork) | `Models/Feature.cs` | Work Items → Organisation set-up |
| `Feature.Portfolios` ↔ `Portfolio.Features` (many-to-many) | `Portfolio.cs:13`; `LighthouseAppContext.cs:312-314` | Organisation set-up ↔ Work Items |
| `Portfolio.OwningTeam` → Team | `Portfolio.cs:27`; `LighthouseAppContext.cs:513-517` | inside Organisation set-up, two roots |
| `Team.WorkItems` ↔ `WorkItem.Team` | `Models/Team.cs`, `Models/WorkItem.cs`; `LighthouseAppContext.cs:432-434` | Organisation set-up ↔ Work Items |
| `WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnection` (Team, Portfolio) | `WorkTrackingSystemOptionsOwner.cs:99` | Organisation set-up → Tracker integration; used for connection defaults (`Team.cs` `ParentOverrideConnectionDefault` etc.) |
| `WhenForecast.Feature`, `WhenForecast.Team` | `Models/Forecast/WhenForecast.cs:27, 31`; `LighthouseAppContext.cs:519-523` | Forecasting → Work Items, Organisation set-up |
| `StartForecast.Feature`, `StartForecast.Team` | `Models/Forecast/StartForecast.cs:53, 57`; `LighthouseAppContext.cs:300-304` | same |
| `LeafCapacity.Team` | `Modules/Forecasting/Domain/LeafCapacity.cs:14`; `LighthouseAppContext.cs:343` | Forecasting → Organisation set-up |
| `ForecastFingerprint.Portfolio` | `LighthouseAppContext.cs:352` | Forecasting → Organisation set-up |
| `Delivery.Portfolio` | `Delivery.cs:56`; `LighthouseAppContext.cs:597-601` | Promises → Organisation set-up |
| `Delivery.Features` (`IReadOnlyList<Feature>`) and `Delivery.TeamsWithoutForecast`, `CalculateMetrics` reading Feature forecasts | `Delivery.cs` (features field, 556-681); `LighthouseAppContext.cs:603-610` | Promises → Work Items → Forecasting |
| `WriteBackMappingDefinition.AdditionalFieldDefinition` | `LighthouseAppContext.cs:565-570` | inside the connection |
| Repository includes (Feature: Portfolios, FeatureWork→Team, Forecasts→SimulationResults, StartForecasts→SimulationResults, DependsOnReferences; Portfolio and Delivery include Forecasts) | `FeatureRepository.cs:59-66` per the S13 brief; Portfolio/Delivery repositories | **unverified** today |

Already by id only (no navigation): transitions and blocked spells, snapshots, DeliveryNote/ClosureRecord/MetricSnapshot,
ReportNote, Report owner, SizingLogEntry, OAuthCredential, ConnectionHealthVerdict, ApiKey/UserPermission → UserProfile.

---

## 5. Open questions for the maintainer (one decision each)

1. **Unit roots.** (a) Team and Portfolio stay two roots; (b) one Unit root with a level now. *Recommendation: (a); one Unit is Epic 6455's work.*
2. **Unit settings rules.** (a) value objects held by Team/Portfolio (state mappings, cycle-time definitions, staleness threshold, baseline window, throughput window, rule sets); (b) methods on the aggregate; (c) leave in `API/Helpers`. *Recommendation: (a), which also takes the Team controller constants out of the Portfolio controller.*
3. **Create vs update gap** (§3a finding). (a) a separate bug Story first; (b) fix inside the value-object follow-up; (c) intended, leave it. *Recommendation: (a) after checking the UI; S08 follow-ups stay behaviour-free.*
4. **Transitions and blocked spells.** (a) separate append-only records by item id; (b) children of WorkItem/Feature. *Recommendation: (a); they are already FK-only and written by handlers.*
5. **Feature boundary.** Is FeatureWork inside the Feature aggregate, holding `TeamId` only (no `Team` navigation)? (a) yes; (b) FeatureWork is its own record. *Recommendation: (a).*
6. **Forecast aggregate.** (a) one Forecast per Feature (when + start + results); (b) one forecast round per Portfolio. *Recommendation: (a), matching S13's pilot; the round stays a process with `ForecastRoundFinished`.*
7. **Delivery's Features.** (a) Delivery holds Feature ids and a Promises domain service computes metrics from a forecast read port; (b) keep Feature objects. *Recommendation: (a), after S13.*
8. **Connection aggregate.** (a) connection + options + additional fields + write-back mappings; OAuthCredential and health separate; (b) include OAuthCredential. *Recommendation: (a).*
9. **Cross-aggregate refusals** ("connection in use cannot be deleted", "last System Admin", duplicate group mapping). (a) named domain policies in their context; (b) model a collection aggregate (e.g. "System Administrators"). *Recommendation: (a).*
10. **Access aggregates.** (a) UserProfile+UserPermissions and ApiKey+ApiKeyPermissions; (b) permissions as their own root. *Recommendation: (a).*
11. **`Team.WorkItems` / `Portfolio.Features` navigations.** (a) remove from the model in S13/S10 (reads go through Work Items' ports); (b) keep as read-only. *Recommendation: (a), recorded for S10.*
12. **Follow-up granularity.** (a) one follow-up Story per aggregate; (b) one per context. *Recommendation: (a), so each is small and releasable alone.*

---

## 6. Proposed session agenda and slicing

**Order of contexts to walk:**
1. **Promises** (warm-up): Delivery is already the model aggregate (ADR-164/169); it shows the target shape quickly. Q7.
2. **Work Items + Forecasting** together: the Feature/Forecast boundary is the hard input for S13. Q4, Q5, Q6, Q11.
3. **Organisation set-up**: most invariants (§3a rows 8-16, 21-22). Q1, Q2, Q3.
4. **Tracker integration**: Q8, part of Q9.
5. **Access + Licensing**: Q9, Q10.
6. **Reports, Refinement, Flow metrics**: short; mostly "root only" or "read models only". Q12 closes.

**Carpaccio of S08** (one context's catalogue per slice). The catalogue is a document, so it may run as working
directly; if it runs through nwdes, at most 5 slices per feature:

- nwdes feature 1 (catalogue, 5 slices): C1 Promises · C2 Work Items + Forecasting · C3 Organisation set-up · C4 Tracker integration · C5 Access, Licensing, Reports, Refinement, Flow metrics.
- Follow-up features (behaviour-free, entity unit tests, mutation held), each its own nwdes feature of ≤ 5 slices, candidates only: unit settings value objects (Q2); Delivery references Features by id (Q7, after S13); connection write-back mapping rule onto the connection (row 17); blackout rules into their entities (rows 21-22); Access role-in-scope value object (rows 25-26, 28-29).
