# Feature Delta — epic-6349-shared-settings

**ADO**: Epic #6349 *Set shared settings once on the connection*. Related: Story #6750 (default item types per
tracker, create-connection wizard; its Stories are cut at this Epic's DISCUSS), Story #6627 (one data freshness per
level, Epic 6474 slice 16), Epic #6455 (moved write-back on higher levels, DD27, and the per-level parent-source
default, DL18, into this Epic), Epic #6473 (settings split), Epic #6474 (one structure; feature D maps item types
onto the levels per connection).

**Waves**: DISCOVER (2026-12-19), run asynchronously while the maintainer is away. Docs only. No customer interview
ran in this wave. Evidence: the Epic description and its four updates, Story #6750, the decision records of Epics
6455, 6473, 6474 and 6474-d, and the current code (brownfield inventory below).

**One line**: a setting that should be the same for most units of a level is set once, on the level, per connection;
each unit follows it live, and overrides it only where it really differs.

**Density**: `lean`. `evidence_standard: past_behavior`. Each claim is graded **observation** (what a source
records), **inference** (what follows from observations), or **hypothesis** (untested, to be tested). Sources are
cited as `file:line` or ADO id.

---

## Wave: DISCOVER / [REF] Persona IDs

| Persona | Role here |
|---|---|
| `config-admin` | **Primary.** Changes a shared setting and expects it to apply to every unit it concerns. Existing persona (`docs/product/personas/config-admin.yaml:2`; aliases team-admin, portfolio-admin, connector-admin). The informant (Steve Pereira, #6349) acted as this persona. |
| `config-admin` as System Admin | **Primary for the connection page.** Sets up a connection and its mapping (#6750), and is the reader of the security ask (re-enter the secret on edit, #6349 update 2026-12-03). |
| `flow-coach`, `delivery-lead-rte` | **Secondary.** Read the numbers the shared settings shape (Closed Items Cutoff limits which closed items count). Often the same human as `config-admin` (`config-admin.yaml:17-19`). |
| *(candidate)* "unit creator" | **Not created.** The person who creates a Team from a board and needs sensible values without knowing the settings. D31 asks that "creating a Team ... must be as easy as possible". Kept inside `config-admin` unless DISCUSS finds needs that differ. |

---

## Wave: DISCOVER / [REF] Opportunity statement

The outcome: a change that concerns many units is made once and applies to all of them, a unit that differs says so
visibly, and a new unit starts with the right values without anyone copying them.

| # | Opportunity (customer-outcome form) | Source | Grade |
|---|---|---|---|
| O1 | Minimise the number of places a config-admin edits to change one value that holds for every unit of a level | #6349 ("he had to open every Team to change Closed Items Cutoff") | observation, second-hand, one customer |
| O2 | Minimise the likelihood that a unit silently keeps an old value after a shared change | #6349 ("a change applies everywhere at once"; "Steve's pain needs the latter", i.e. live inheritance) | inference from O1 |
| O3 | Minimise the uncertainty about which units a default affects and which differ | #6349 update 2026-11-06 ("the default shows who is affected") | stated intent (maintainer) |
| O4 | Minimise the time from creating a connection or a unit to correct data, without fixing types or settings afterwards | #6750 (ServiceNow/Jira boards cannot be used until a System Admin maps types; found 2026-12-02 by a failing E2E) | observation (test failure) plus stated intent |
| O5 | Minimise what a unit on level 3 or higher lacks compared with levels 1 and 2 (write-back, parent sources) | #6455 DD27 (`docs/feature/epic-6455-deeper-hierarchies/feature-delta.md:1243-1245`), DL18 (`:1207`) | observation (gap left by design) |
| O6 | Minimise the likelihood that a stored tracker secret is sent to another host | #6349 update 2026-12-03 (customer security review) | observation (customer ask) |

The opportunity algorithm cannot be applied: there are no importance or satisfaction ratings (see G2).

---

## Wave: DISCOVER / [REF] Current-state inventory

Observation from the code in this lane (2026-12-19). "Unit page" means the unit's Settings tab (`ModifyTeamSettings.tsx`,
`ModifyUpperUnitSettings.tsx`). "Follows" means the value already has a connection default that a unit follows live
or overrides (`SettingSource` = `ConnectionDefault` | `Own`, `Models/SettingSource.cs:8-12`).

| # | Setting | Where it lives now | Where it is edited | Level/connection default? | Why |
|---|---|---|---|---|---|
| 1 | **Closed Items Cutoff** (days, default 365) | Per unit: `Team.cs:28`, `Portfolio.cs:85` (`Unit.cs:93`); part of the query owner (`IWorkItemQueryOwner.cs:23`) | Unit page, "Advanced Configuration" (`AdvancedInputs.tsx:45,60`); create wizards fix 365 (`CreateLeafUnitWizard.tsx:58`, `CreateUpperUnitWizard.tsx:64`) | **Yes, first** | The observed pain (#6349). Inference: it is a query input, so a change also changes what is fetched (refetch). |
| 2 | Parent sources (ordered list) | Connection default per kind: `ParentSourcesForTeams/ForPortfolios` (`WorkTrackingSystemConnection.cs:52-55`); unit own list (`Unit.cs:199`); **follows** | Connection page (`ConnectionDefaultsSection.tsx`); unit page (`ParentSourcesSetting.tsx:87-93`) | **Yes, re-key** | Already default + override; keyed by Team/Portfolio, not level. D25, DL18: key by connection and level; levels 3+ have no default today. |
| 3 | Estimation bundle (field, unit, non-numeric, categories) | Connection default per kind (`WorkTrackingSystemConnection.cs:83-99`); unit own (`Unit.cs:132-141`); **follows** | Connection page; unit page "Estimation" (`EstimationFieldComponent.tsx:147`) | **Yes, re-key** | Same pattern as 2. |
| 4 | Size Estimate field | Connection default for Portfolios (`WorkTrackingSystemConnection.cs:77`); Portfolio own (`Portfolio.cs:55`); **follows** | Connection page; unit page (`FeatureSizeComponent.tsx:219-225`) | **Yes, re-key** | #6349 update 2026-11-29 names it. DL33: level 2 only for now (`epic-6455 feature-delta.md:1285-1286`). |
| 5 | Feature Owner field | Connection default for Portfolios (`:80`); Portfolio own (`Portfolio.cs:44`); **follows** | Connection page; unit page "Ownership Settings" (`OwnershipComponent.tsx:37`) | **Yes, re-key** | As 4. |
| 6 | Dependency field | Connection default for Portfolios (`:74`); Portfolio own (`Portfolio.cs:67`); **follows** | Connection page; unit page "Dependency Settings" (`DependenciesComponent.tsx:35`) | **Yes, re-key** | As 4. |
| 7 | Write-back mappings | Connection (`WorkTrackingSystemConnection.cs:23`), `AppliesTo` Team or Portfolio | Connection page | **Yes, per level** | DD27: level 3+ units write back with the Portfolio mappings today; #6349 update 2026-12-11 makes "which fields on which level" this Epic's. Premium. |
| 8 | Item types per level | `ConnectionLevelMappings` per connection and level (`ConnectionLevelMappingRecord.cs:5-11`); unit narrows (`Unit.cs:28-37`) | Organisation → Connection mapping; unit page | **Exists**; #6750 adds tracker defaults and the wizard | Already keyed by connection and level (Epic 6474 D). New connections start with "User Story, Bug" (`Team.cs:12`, #6750). |
| 9 | To Do / Doing / Done states | Per unit (`Unit.cs:64-68`) | Unit page "States" (`StatesList.tsx:196`) | **Yes, later step** | D30, VR13 (`epic-6474-one-structure feature-delta.md:1859-1861`), #6349 update 2026-11-06 "as a later step". |
| 10 | State mappings | Per unit (`Unit.cs:89`) | Unit page "State Mappings" (`StateMappingsEditor.tsx:105`) | Maybe, with 9 | They group the states of 9; likely move together (inference). |
| 11 | Wait states | Per unit (`Unit.cs:85`) | Unit page "Wait States" (`WaitStatesEditor.tsx:49`) | Maybe | A how-we-work rule; depends on the states (9). |
| 12 | Cycle time definitions | Per unit (`Unit.cs:91`) | Unit page "Cycle Times" (`CycleTimesEditor.tsx:124`) | Maybe | Defined from states (9); an org-wide definition is plausible (hypothesis). |
| 13 | Blocked rule set | Per unit (`Unit.cs:87`) | Unit page "Flow Metrics Configuration" (`FlowMetricsConfigurationComponent.tsx:96,301,391`) | Maybe | How-we-work rule; often the same tag/field across units (hypothesis). |
| 14 | Staleness threshold (days) | Per unit (`Unit.cs:95`) | Flow Metrics Configuration (`:328-336,555`) | Maybe | Same kind of value as 1 (a days threshold set by policy). |
| 15 | Blocked staleness threshold (days) | Per unit (`Unit.cs:97`) | Unit page (control not located in this wave) | Maybe | As 14. |
| 16 | Service Level Expectation (probability, range) | Per unit (`Unit.cs:77-79`) | Flow Metrics Configuration (`:228-263`) | Maybe | Often per Team; an org standard SLE is plausible (hypothesis). |
| 17 | System WIP limit | Per unit (`Unit.cs:81`) | Flow Metrics Configuration (`:197-206,411`) | No | Depends on the unit's size and capacity. |
| 18 | Process Behaviour Chart baseline dates | Per unit (`Unit.cs:126-128`) | Flow Metrics Configuration (`:368-387`) | No | A period in one unit's own history. |
| 19 | Throughput history (days or fixed dates) | Team (`Team.cs:18-24`) | Team page | Maybe | Forecast tuning; a common window across Teams is plausible (hypothesis). |
| 20 | Feature WIP | Team (`Team.cs:14`) | Flow Metrics Configuration (`:213,432`) | No | Per Team capacity. |
| 21 | Forecast filter rule set | Team (`Team.cs:26`) | Team page | Maybe | Rule shape like 13. |
| 22 | Refinement states | Team (`TeamSettingDto.cs:30,62-63`) | Team page | Maybe | Depends on the states (9). |
| 23 | Default Feature size (percentile toggle, percentile, history days, fixed amount, inferred size, override child-count states) | Portfolio (`Portfolio.cs:27-29,79-87`) | Unit page (`FeatureSizeComponent.tsx`) | Maybe | DL33: level 2 only for now; forecast policy, plausibly shared (hypothesis). |
| 24 | Ignore dependencies | Portfolio (`Portfolio.cs:77`) | Dependency Settings | Maybe | Goes with 6. |
| 25 | Owning Team | Portfolio (`Portfolio.cs:39-41`) | Unit page | No | Identity of one unit. |
| 26 | Data retrieval value (query, board, filter) | Per unit (`Unit.cs:24`) | Unit page | No | What makes the unit itself. |
| 27 | Data freshness (max age, minutes) | Per level, instance-wide (`AppSettingsController.cs:29-41`, `AppSettingStore.cs:10`) | System → Refresh and ordering | **Precedent** | Story #6627: one value per level, no connection key, a seam "which freshness applies to this unit" for a later override (#6349 update 2026-11-29). |
| 28 | Additional field definitions | Connection (`WorkTrackingSystemConnection.cs:21`) | Connection page | No (stays) | About the tracker, not about how units work. |
| 29 | URL, credentials, options | Connection (`WorkTrackingSystemConnection.cs:19`) | Connection page | No (stays) | The connection itself; the security ask (O6) applies here. |

**Size**: 29 rows. **Yes**: 7 (1, 2, 3, 4, 5, 6, 7) plus 9 as a later step; **exists/precedent**: 2 (8, 27);
**maybe**: 13 (10–16, 19, 21–24); **no**: 7 (17, 18, 20, 25, 26, 28, 29).

**Key observation**: live inheritance with an explicit override is already built for six settings (rows 2–6, the
parent list and the five fields): `SettingSource.ConnectionDefault | Own`, with the default stored on the connection
per kind (Teams, Portfolios). What is missing is (a) the level key instead of the kind, (b) Closed Items Cutoff and
the other per-unit values, and (c) one place, on the level, that shows the default and who follows it.

---

## Wave: DISCOVER / [REF] Validated assumptions

| # | Assumption | Evidence | Confidence |
|---|---|---|---|
| V1 | Changing a shared value on many units one by one costs real effort. | #6349: Steve Pereira opened every Team to change Closed Items Cutoff (past behaviour, relayed by the maintainer). | **Low**. One customer, second-hand; number of Teams and frequency unknown. |
| V2 | Default with live follow and explicit override is buildable in this codebase and understood by users. | Built and shipped for six settings (inventory rows 2–6, `SettingSource.cs`, `ParentSourcesSetting.tsx:87-93`). | **High** for feasibility; **none measured** for use (no data on how many units override). |
| V3 | The level is the right key, per connection. | D25 (`epic-6455 feature-delta.md:584-586`), D31 (`:603-605`), #6349 update 2026-11-29, `ConnectionLevelMappings` keyed by connection and level (Epic 6474 D). | **Medium**. Maintainer decisions, not user evidence; consistent across four Epics. |
| V4 | A new connection starts with types that do not fit its tracker. | #6750: ServiceNow E2E failed 2026-12-02 with "Incident is not mapped on this connection"; `Team.cs:12` defaults "User Story, Bug". | **High** (observed defect). |
| V5 | Most installations have one connection. | Maintainer 2026-12-02 (`epic-6474-d-connection-mapping feature-delta.md:111`). | **Medium** (maintainer's knowledge, no count). |

---

## Wave: DISCOVER / [REF] Invalidated assumptions

| # | Assumption | Evidence against |
|---|---|---|
| X1 | "Shared settings are a new mechanism to invent." | Inventory rows 2–6: the mechanism exists. Challenged to "generalise and re-key the existing one". |
| X2 | "A default copied into new units solves Steve's pain." | #6349: "Steve's pain needs the latter" (live inheritance). A copy does not change existing Teams. **Challenged**, not disproven: a copy still helps new units (O4). |
| X3 | "Settings belong on the connection page." | Superseded by the 2026-11-29 update: settings live on the level's page; the connection page keeps URL, credentials and health and links to the levels. The original Epic title still says "on the connection". |
| X4 | "An organisation-wide default is needed." | D31: only if someone asks. No ask recorded. |

---

## Wave: DISCOVER / [REF] Dropped options

| Option | Why dropped |
|---|---|
| Bulk-edit many units at once (multi-select, apply) | Inference: it fixes the effort of one change but not O2/O3: a later unit or a later change still drifts, and nothing shows who differs. Not a maintainer decision; DIVERGE may bring it back as a fallback for "maybe" rows. |
| Organisation-wide defaults above the level | D31: only on demand. |
| Default per kind of tracker (all Jira connections) | D23: the mapping is per connection, not per kind of tracker (`epic-6455 feature-delta.md:575-577`). |
| Defaults on the connection page | 2026-11-29 update: the level's page shows them (X3). |

---

## Wave: DISCOVER / [REF] Decision gate

| Gate | Status | Why |
|---|---|---|
| G1 Problem | **FAIL on threshold** | One customer signal (Steve Pereira, #6349), relayed by the maintainer. Threshold: 5+ interviews, 5+ confirming, >60%. No willingness-to-pay evidence; it is a usability fix inside the product, not a paid capability. |
| G2 Opportunity | **FAIL** | Six opportunities (O1–O6), no importance or satisfaction ratings, so no score > 8 can be shown. |
| G3 Solution | **FAIL** | Nothing tested with users. V2 shows feasibility of the pattern, not its value. |
| G4 Viability | **NOT EVALUATED** | No Lean Canvas. Notes: no licence change expected except write-back (Premium as today); cost lowered by the existing pattern (V2). |

**Decision: MORE_EVIDENCE by the thresholds; recommend proceeding to DIVERGE as a maintainer-accepted risk**, as with
Epics 5878 and 6298. Reason: the direction is already fixed by maintainer decisions D25, D30, D31, DD27 and DL18, and
two pieces of work were moved into this Epic (write-back on levels 3+, parent sources per level), so the Epic must
run whatever its problem evidence. The maintainer confirms or changes this in the questions below.

Cheapest evidence alongside DIVERGE (no build needed):
1. Count, on instances the maintainer can see (demo, own, a willing customer's export), how many units per level hold
   the same Closed Items Cutoff, staleness threshold and SLE. Many equal values support live inheritance for that row.
2. Ask 3–5 config-admins: "The last time you changed a setting on more than one Team, which setting, and how many
   Teams?" Count the settings named; they rank the "maybe" rows.

---

## Wave: DISCOVER / [REF] Constraints established

| # | Constraint | Evidence source |
|---|---|---|
| C1 | Shipping only Closed Items Cutoff on the new pattern must already be useful alone. | #6349 description |
| C2 | Settings live on the level, per connection, with explicit unit overrides; they move into this pattern one by one. | #6349 update 2026-11-29; D25, D31 |
| C3 | With one connection the values show inline with no extra step; with several, one row per connection. | #6349 update 2026-11-29 |
| C4 | The default shows who is affected (which units follow, which override). | #6349 update 2026-11-06 |
| C5 | The connection page keeps only URL, credentials, health and links to the levels; then every save and validate asks for the secret again. Minimum if late: ask again when URL or host changes. | #6349 update 2026-12-03 |
| C6 | Code says level and unit, never Team/Portfolio, and branches on no level number; a rule tied to the place above the Teams is asked through `LevelPosition`. | DL13, DL14 (`epic-6455 feature-delta.md:1202-1203`) |
| C7 | Level 2-only settings (default size, Ownership, estimation field, dependencies) stay level 2 for now. | DL33 (`:1285-1286`) |
| C8 | A unit's To Do, Doing and Done states stay its own until the later step. | D30, VR13 |
| C9 | Write-back stays Premium; levels 1 and 2 write back exactly as today until this Epic changes it. | #6349 update 2026-12-11 |
| C10 | Changing a query input (Closed Items Cutoff, item types) triggers a refetch for every following unit; the cost must be known before saving. | Inference from `IWorkItemQueryOwner.cs:23`; existing job `job-config-admin-know-which-settings-cost-a-refetch` (`config-admin.yaml:34`) |
| C11 | Saves are concurrency-safe (no silent lost update), also when a default and a unit override are edited at once. | `job-config-edit-no-silent-lost-update` (`config-admin.yaml:24`); `ConcurrencyToken` on connection and units |
| C12 | Expand-only migrations; existing per-unit values must survive the upgrade (a unit that differs from the new default becomes an override). | Project rule (expand-only migrations); inference |
| C13 | Docs and UI use configurable terms (Team, Portfolio, Feature, Work Item), not tracker words. | Project rule; `TerminologySeeder.cs` |

---

## Wave: DISCOVER / [REF] Key decisions

- [D1] One workspace, `epic-6349-shared-settings`, in its own lane beside Epic 6455 F1 (maintainer, 2026-12-19).
- [D2] Light DISCOVER from records; no interview ran. G1–G3 recorded as failing, G4 not evaluated (Decision gate).
- [D3] The existing `SettingSource` follow/own pattern is the baseline to generalise, not a new mechanism (V2, X1).
  Graded inference; DIVERGE may still propose another shape.
- [D4] Scope carried in by earlier maintainer decisions, not re-opened here: write-back per level (DD27, #6349
  2026-12-11), parent sources per level (DL18, #6349 2026-12-15), the security ask (#6349 2026-12-03), a not-set-up
  marker for a new level (`epic-6455 feature-delta.md:1347-1349`), a read-only per-level summary and "Copy mapping
  from…" copying the moved settings (`epic-6474-d-connection-mapping feature-delta.md:114-116`).
- [D5] No product authority changed in this wave. The persona exists (`config-admin`). A new job ("change a shared
  value once and see who differs") is proposed for DISCUSS to add to `docs/product/jobs.yaml`; that file
  (9347 lines) could not be searched for a duplicate with the tools of this wave.

---

## Wave: DISCOVER / [REF] Pre-requisites

- Epic 6474 feature D (connection mapping per level, `ConnectionLevelMappings`) — done; the place to key settings.
- Epic 6455 feature C (the level's page under Organisation), where the defaults show (#6349 update 2026-11-29).
  Whether it is shipped when this Epic's DELIVER starts is to be checked at DISCUSS.
- Story #6627's freshness seam, as the precedent for "which value applies to this unit".

---

## Wave: DISCOVER / [REF] Open questions for DIVERGE

1. **Inheritance shape**: per-setting follow/own (today's `SettingSource`), per-group follow/own (for example all
   flow-metric thresholds together), or a whole "settings profile" a unit follows. Which is clearest at 2 and at 20
   settings?
2. **Where the default is edited**: on the level's page (2026-11-29 update), in a new Organisation tab (Epic 6473's
   boundary note, `epic-6473 feature-delta.md:537`), or both, with one place owning it.
3. **Showing who is affected** (C4): a count with a list, a column in the units table, or a mark on each unit page.
4. **Upgrade**: how existing per-unit values map. Options: the most common value becomes the default and the others
   overrides; or every unit starts as an override and the admin picks "follow".
5. **Refetch cost** (C10): warn before saving a default that refetches N units, or just refresh.
6. **Write-back per level**: which fields per level, and "additional fields defined once, then overridden or added
   per level" (#6349 2026-12-11).
7. **Create-connection wizard** (#6750): tracker defaults per level proposed at creation; read types from the
   tracker or fixed lists per tracker.
8. **Security**: secret on every save versus only on URL/host change; optional host allowlist; no remote error text
   to the browser (#6349 2026-12-03).
9. **Several connections on one level** (C3): one row per connection; what a unit follows when it changes connection
   (D29).

---

## Questions for the maintainer

**Q1. Default copied, or followed live?**
- **A (recommended): followed live, with an explicit override per unit.** A change on the level reaches every unit
  that follows it at once; a unit that differs shows "own value". Matches Steve's pain and the six settings that
  already work this way. Changes: upgrade must decide which units start as overrides.
- B: copied into new units only. Cheaper; existing Teams are not touched, so Steve's case is not solved.
- C: both: followed live, plus "apply to all now" that resets overrides. More UI; useful if overrides pile up.

**Q2. What is in the first shippable step?**
- **A (recommended): Closed Items Cutoff on the level, per connection, followed live, shown on the level's page with
  who follows it.** Small, useful alone (C1), and it builds the place the other settings move into.
- B: A plus re-keying the six existing defaults (parent sources, estimation, size, owner, dependency) by level.
  Gives levels 3+ parent sources at once (DL18); larger first step, touches the connection page and a migration.
- C: A plus the flow thresholds (staleness, blocked staleness, SLE). More value if admins change these often; no
  evidence yet that they do.

**Q3. Is the create-connection wizard with default types per level (#6750) in the first step?**
- **A (recommended): No, a separate early Story of this Epic, right after the first step.** It fixes a different
  pain (new connections), does not depend on the cutoff, and can ship alone.
- B: Yes, in the first step. Ships both fixes together; the first step gets larger and slower.
- C: Outside this Epic. Keeps this Epic smaller; the wizard waits for its own Epic.

**Q4. How do existing values move on upgrade?**
- **A (recommended): the most common value per level and connection becomes the default; units with another value
  become overrides.** Nothing changes for any unit; most units follow at once.
- B: every unit starts as an override; nothing follows until an admin chooses it. Safest, but Steve still clicks
  every Team once.
- C: all units follow the default 365. Simplest; silently changes units that differ.

**Q5. Where is the default edited?**
- **A (recommended): on the level's page (Organisation), inline with one connection, one row per connection with
  several.** As the 2026-11-29 update says; the connection page keeps URL, credentials, health.
- B: in a new Organisation tab "Defaults", one section per level. One place for all defaults; further from the units.

**Q6. Do we proceed to DIVERGE although the problem has one customer signal?**
- **A (recommended): Yes, as a maintainer-accepted risk, and gather the two cheap checks in the gate section beside
  DIVERGE.** The scope is already fixed by D25, D30, D31, DD27 and DL18.
- B: First gather the checks (value counts, 3–5 admins), then DIVERGE. Better ranking of the "maybe" settings; delays
  the Epic.

## Wave: DISCOVER / [REF] Maintainer answers (2026-12-19)

- M1 (Q1): a shared setting on the level is **followed live** by every unit; a unit that differs holds an explicit override ("own value").
- M2 (Q2): the first shippable step is **Closed Items Cutoff on the level, per connection, plus re-keying the six existing connection defaults by level** (inventory rows 2-6: parent sources and the five fields of the estimation bundle, Size Estimate, Feature Owner and Dependency), with the migration that needs. Write-back (row 7) is not in the first step.
- M3 (Q3): the create-connection wizard with default work item types per level (#6750) is a **separate early Story of this Epic**, right after the first step.
- M4 (Q4): on upgrade, the **most common value per level and connection becomes the default**; units with another value become overrides. No unit's value changes.
- M5 (Q5): the default is edited **where "Connection Mapping" is today** ("it's where it belongs in my view").
- M6 (Q6): go on to **DIVERGE** although the gate reads MORE_EVIDENCE (one customer signal), as a maintainer-accepted risk; the two cheap checks (value counts per level and connection, 3-5 admins asked) run beside DIVERGE.
