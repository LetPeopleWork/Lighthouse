# S08 design-level Event Storming — maintainer decisions

Session with the maintainer, run in short rounds from 2026-12-05. Seed: `es-seed.md`. One block per decision.

## Round 1 — Promises (2026-12-05)

**Q7 Delivery's Features — decided (a).** A Delivery holds Feature ids only. A Promises domain service computes its
metrics through the forecast read port that S13 builds, so this follow-up runs after S13. The three Delivery rules
that only the controllers check today (a source-bound Delivery names its source, rule selection needs a condition, a
note needs text) move onto the Delivery, the rule set and the note as their own behaviour-free follow-up.

**Guardrail (maintainer): snapshots stay values, never pointers.** Every metric that shows past days keeps its own
copy of the numbers as they were on that day. Checked in the code on 2026-12-05: `DeliveryMetricSnapshot` already
stores values (`TotalWork`, `DoneWork`, `RemainingWork`, `LikelihoodPercentage`, `WhenDistributionJson`,
`FeatureBreakdownJson`, `TargetDateAtSnapshot`), keyed by `DeliveryId` and day; the Flow metrics snapshots
(`BlockedCountSnapshot`, `PercentilesOverTimeSnapshot`, `ProcessBehaviorSnapshot`, `WithinSleSnapshot`) are value rows
too. Rule for S08, S13 and S10: switching a live reference to an id changes how *today's* value is computed, never what a
snapshot holds. A snapshot row never gains a reference that is read back to rebuild a past value. S13 and S10 DESIGN
carry this as an explicit guardrail, and their oracles pin that past snapshot values read back unchanged.

## Round 2 — Work Items and Forecasting (2026-12-05)

**Q6 Forecast aggregate — decided (a), keyed level-neutral.** One Forecast aggregate per forecast item (the
when-forecast, the start-forecast and their results), referring to the item by its id. Today that item is always a
Feature, so the id is `FeatureId`; the aggregate and its read port are named for "the forecast of an item", not "the
forecast of a Feature". The forecast round stays a process that ends with `ForecastRoundFinished`.

**Lens for the whole of S08 (maintainer, on Epic 6455):** Epic 6455 will remove Team and Portfolio as concepts, and
may turn every item into "a work item on a level"; level 1 (the leaf, which generates throughput) stays different from
level 2 and above, details open. ADR-270 already points there: one item model with a level, units on levels, Forecasting
forecasts the items directly above the leaf from the leaf unit's throughput and composes upwards (target only). So:
- Do not invest in what 6455 deletes: no new invariants or aggregate split built on the Team vs Portfolio difference.
- Put rules where they survive the merge: value objects for unit settings and item rules, keyed by unit id or item id,
  which a later "unit on a level" or "item on a level" can hold unchanged.
- Name boundaries by role (leaf unit, unit, item, forecast of an item), not by today's entity names, wherever the
  catalogue records them.
- Leaf vs non-leaf stays a real distinction (capacity and Feature WIP already live in `LeafCapacity`, keyed by unit id).

**Q5 Feature boundary — decided (a).** `FeatureWork` (an item's remaining work per leaf unit) stays inside the item's
aggregate, written with it by the roll-up, and holds the leaf unit's id only; the `FeatureWork.Team` navigation goes.
Readers that need the unit's name look it up through `IUnitReader`. In level terms: an item above the leaf holds its
remaining work per leaf unit.

**Q4 Transitions and blocked spells — decided (a).** They stay separate append-only records keyed by item id (any
level), written once by the capture handlers and never changed. The catalogue names this; no code moves. They are past
data carried as values, so the snapshot guardrail above covers them.

## Round 3 — Organisation set-up (2026-12-05)

**Timing (maintainer):** Epic 6455 is the next, or the one after next, Epic after 6511. So S08's follow-ups are ordered
to make 6455 easier, and nothing is polished that only Team vs Portfolio needs.

**Q1 Unit roots — decided by the lens.** Team and Portfolio stay two roots for now; one unit root on a level is 6455's work.

**Q2 Unit settings rules — decided (a).** Each unit setting becomes its own value object that refuses an invalid value
when built and that the unit holds: staleness threshold, state mappings, cycle-time definitions, refinement settings,
rule set, throughput window, baseline window (seed rows 8-14). The controller and `API/Helpers` checks go, and the shared
Team-controller constants with them. They carry no Team or Portfolio shape, so a unit on a level holds them unchanged.
Follow-ups: small, one or a few value objects each; each DESIGN checks the mapping needs no schema change.

**Q3 Create checks fewer rules than update — decided (a).** A separate User Story under Epic 6511: #6781 "Creating a
Team or Portfolio checks the same settings rules as editing it" (created 2026-12-05). It is a behaviour change (API,
CLI and MCP callers can store settings a later edit refuses; the UI shares the edit forms). It runs when it is needed:
before the first S08 follow-up that turns unit settings into value objects, so those stay behaviour-free.

**Q11 `Team.WorkItems` / `Portfolio.Features` navigations — decided (a).** Removed from the model; a unit's items are
read through a Work Items port keyed by unit id (the item points at its unit, never the reverse). Done in S13 where it
touches loading, otherwise in S10 under rule (c). Database FKs and cascades stay: deleting a unit still deletes its items.

**S07c #6379 (`WorkTrackingSystemOptionsOwner` → `WorkTrackingOptions` value object) — decided: not adopted, superseded.**
Reasons:
- Q2 already moves the unit's settings out of the base class into value objects the unit holds.
- Epic 6349 (next or after next) turns settings into three layers: defaults per level and connection, with explicit
  overrides per unit; the connection itself keeps only URL, credentials and health. The Q2 value objects serve both
  the default and the override layer. A `WorkTrackingOptions` value object built today for Team and Portfolio would bake
  in today's two-layer shape and be replaced by 6349.
- Epic 6455 removes Team and Portfolio; with one unit type the inheritance has nothing left to share.
- The base class therefore empties step by step and 6455 deletes what is left. The connection reference by id (not by
  navigation) is kept and goes with Q8.
Story #6379 closes with no code once this record is pushed (the brief allows "No" as a valid outcome).

**Context for Q8 onwards (maintainer, on Epic 6349):** two kinds of tracker settings — "how we connect" (URL, secrets,
health) and "unit-level configuration" (item types, overrides, additional fields, write-back), the latter as defaults per
level and connection with unit overrides.

## Round 4 — Tracker integration (2026-12-05)

**Q8 Connection aggregate — decided (a).** Two target aggregates are recorded; today's shape stays until Epic 6349.
- `Connection` (Tracker integration): how we connect — URL, auth options, credentials. `OAuthCredential` and
  `ConnectionHealthVerdict` stay separate roots keyed by `ConnectionId`.
- Read/write configuration per connection and level (Organisation set-up), joining `ConnectionMapping`: item types per
  level, additional fields, write-back mappings, Closed Items Cutoff and later the default states, with unit overrides.
  The rule "a write-back mapping targets a known field" travels with it.
- Units refer to the connection by id only; the `WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnection`
  navigation goes (with S10's rule (c), or earlier if a follow-up touches it).
- S08 follow-up here: only move the write-back mapping rule (seed row 17) out of the two connection controllers onto
  today's connection, which already holds both lists. Behaviour-free. Epic 6349 moves the lists, rule included.
- S10 records the target owner for the additional-field and write-back tables as Organisation set-up, marked
  "target — moves with 6349".

## Round 5 — Access and Licensing (2026-12-05)

**Q10 Access aggregates — decided (a).** UserProfile with its UserPermissions, and ApiKey with its ApiKeyPermissions.
"Role valid for scope" becomes a `RoleInScope` value object whose scope is organisation-wide or a unit id (level-neutral;
6455 swaps "Team or Portfolio" for "unit on a level" inside it). `RbacGroupMapping` and `EveryoneSignedInSetting` stay
single-row roots. All of it stays behind `IRbacAdministrationService`. The follow-up runs under the `thorough` profile,
with the existing RBAC tests unmodified.

**Q9 Rules that span aggregates — decided (a).** Each becomes a named domain policy in its own context, unit-tested
alone and called by the application service before the write: `LastSystemAdminPolicy` (and the bootstrap rule) in
Access; `ConnectionInUsePolicy` in Tracker integration, reading unit usage through Organisation set-up's port; the
duplicate group-mapping rule in Access. The store keeps the final word on races (unique index, concurrency token). The
follow-up's DESIGN first checks today's guard against two concurrent "remove System Admin" requests and keeps it.

## Round 6 — remaining contexts (2026-12-05)

**Accepted as seeded (maintainer):**
- Flow metrics: no aggregate; the four snapshot tables are append-only read models (snapshot guardrail applies).
  `BaselineValidationService` becomes the `BaselineWindow` value object of Q2.
- Forecasting (rest): `LeafCapacity` single-row root keyed by unit id; `ForecastFingerprint` single-row root keyed by
  unit id (not "Portfolio").
- Refinement: `RefinementSettings` is a Q2 value object held by the leaf unit; `SizingLogEntry` append-only by unit id.
- Reports: `Report` single-row root (tokened); `ReportNote` separate by `ReportId`.
- Licensing: `LicenseInformation` single-row root; free-tier limits stay a policy.
- Signals: target only.

## Round 7 — follow-ups and S08's own delivery (2026-12-05)

**Q12 Follow-up granularity — decided (a).** One Story per aggregate or value-object group, each behaviour-free and
releasable alone, created under Epic 6511 on 2026-12-05 in this order:
- #6781 Creating a Team or Portfolio checks the same settings rules as editing it (behaviour change; before F1)
- #6782 S08-F1 Unit settings become value objects (Q2)
- #6783 S08-F2 Refinement settings and baseline window become value objects (Q2, Round 6; may join F1)
- #6784 S08-F3 Delivery rules move onto the Delivery, its rule set and its note (Q7)
- #6785 S08-F4 A Delivery refers to its Features by id (Q7; after S13)
- #6786 S08-F5 Write-back mapping rule onto the connection; connection-in-use policy (Q8, Q9)
- #6787 S08-F6 Access aggregates, RoleInScope and System Admin policies (Q9, Q10; thorough)
- #6788 S08-F7 Blackout rules move into their entities (seed rows 21-22)
Owned by S13 #6395: Q6 (Forecast aggregate), Q5 (`FeatureWork` holds the unit id), Q11 where it touches loading.
Owned by S10 #6384: Q8 connection by id, Q11 otherwise, the ownership table and rules.

**S08's own delivery — decided.** Documents only, run directly (no nwdes, no code): ADR-291 "Aggregates and invariants
per context" holding the catalogue from these decisions, ARCHITECTURE.md updated, one independent review of the ADR.

## Round 8 — points left open by the ADR draft (2026-12-05)

**Accepted as recommended (maintainer):**
1. S10 #6384 owns every remaining cross-aggregate object reference on its rule-(c) allow-list: `Portfolio.OwningTeam`,
   `Delivery.Portfolio`, `WhenForecast.Team` / `StartForecast.Team`, `LeafCapacity.Team`,
   `ForecastFingerprint.Portfolio`; S13 #6395 takes the forecast and leaf-capacity ones where it already touches that
   code. `WorkItem.Team` becomes an id (the item points at its unit, as in Q11).
2. TerminologyEntry, AppSetting, OptionalFeature, UnitTypeLossNotice, UpgradeNoteDismissal (Organisation set-up) and
   EmbedSessionToken (Access) are single-row roots; RefreshLog (Work Items) is an append-only record. No follow-up.
3. Seed row 15 (parent sources name fields that exist on the connection) is a named policy for now and moves with the
   per-connection-and-level settings of Epic 6349.

## Round 9 — how the follow-ups run (2026-12-10)

Done: #6787 and the whole of #6384. Seven Stories are left. They run in two lanes, one in the main checkout and one in a
worktree, each Story with its own push, and one heavy test run at a time.

| Order | Lane 1 | Lane 2 |
|---|---|---|
| 1 | #6781 (designed, 2 slices) | #6786 (designed, 2 slices) |
| 2 | #6782, then #6783 (both need a short design; after #6781) | #6788 (designed, 3 slices) |
| 3 | #6784 (designed, 3 slices) | takes over what is left |
| 4 | #6785 (needs its design) | |

**#6781 to #6785 come before Epic 6455 starts** (they touch the unit settings and the Delivery that Epic reworks);
#6786 and #6788 may slip past it.

Decided by the maintainer on 2026-12-10:
- Rigor `standard` for #6781, #6782, #6783, #6784 slices 1 and 2, #6786 and #6788; `thorough` for #6784 slice 3 and #6785.
- #6781: a refusal shows in the error box that both the create wizard and the clone form already have, in the server's
  words. While saving, as today. After a refusal the user stays, the input is kept, and the box clears on the next try.
- #6784 adds `InvalidValueException` and its filter, which #6782 and #6783 need too; whichever comes first brings it.
- #6785 also takes `Delivery.Portfolio`. `WorkItem.Team`, `Feature.Portfolios`, `LeafCapacity.Team`,
  `DefaultSizeGuess.Portfolio` and `Portfolio.OwningTeam` wait for Epic 6455.
- #6786 corrects ADR-291's sentence about the race when a connection is deleted; no Bug.

Seen in CI on 2026-12-10, not caused by any of these Stories: when a push makes CI run the live tests of all trackers
(`connector_shared=true`), the backend test step hung in 3 of 6 runs, until GitHub's limit of 6 hours or until
cancelled. A rerun passed. Which test hangs is unknown, because CI prints only skipped and failed tests. Any Story here
that touches shared tracker code can meet it.
