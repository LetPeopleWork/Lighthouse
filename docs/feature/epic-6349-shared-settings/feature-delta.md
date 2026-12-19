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
| 28 | Additional field definitions | Connection (`WorkTrackingSystemConnection.cs:21`) | Connection page | **Yes: general (all levels) plus per level on top** | Changed after M7 (2026-12-19), matching the #6349 update 2026-12-11 ("Additional fields per level: probably defined globally once, and then overridden or added per level"). Was "No (stays)" in the first DISCOVER pass. |
| 29 | URL, credentials, options | Connection (`WorkTrackingSystemConnection.cs:19`) | Connection page | No (stays) | The connection itself; the security ask (O6) applies here. |

**Size**: 29 rows. **Yes**: 8 (1, 2, 3, 4, 5, 6, 7, 28) plus 9 as a later step; **exists/precedent**: 2 (8, 27);
**maybe**: 13 (10–16, 19, 21–24); **no**: 6 (17, 18, 20, 25, 26, 29). Row 28 moved from "no" to "yes" after M7.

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
- M7 (maintainer 2026-12-19): not every setting applies on every level. Some are not needed on level 3 and higher (yet): no default Size Estimate and no estimation there. Others apply on all levels (parent sources etc.). The additional fields may be handled there too: 'per level' additional fields on top of the 'general' additional fields.

---

## Wave: DIVERGE / [REF] Scope and bounds

DIVERGE (2026-12-19), async, docs only. It compares **how** to build what M1-M7 decided, not **whether**. Bound by
M1 (followed live, explicit override), M2 (first step: Closed Items Cutoff plus re-keying rows 2-6 by level, with
migration), M3 (wizard #6750 is a separate early Story), M4 (most common value becomes the default; no unit's value
changes), M5 (edited where "Connection Mapping" is today: Organization → Connection mapping, one sub-tab per
connection), M7 (each setting applies only on some levels; general plus per-level additional fields), the security
ask (#6349 update 2026-12-03, C5), ADR-271 Decisions 2-4 and steps U2/U3, ADR-270 bucket "Connection default, local
override", C1-C13.

Departures from the nWave default, stated: the host asked for 3-5 directions, so curation keeps **5**, not 6. There
is no separate `diverge/` folder and no `request.md`; this file holds all DIVERGE sections, as the host asked, and the
maintainer's own words are M1-M7 and the #6349 updates quoted above.

---

## Wave: DIVERGE / [REF] Job analysis

**Why chain**

| Level | Statement |
|---|---|
| Tactical | "I open every Team to change Closed Items Cutoff" (#6349, second-hand). |
| Operational | Why open every Team? The value lives on each unit; nothing holds it once for the units that share it. |
| Strategic | Why hold it once? So how the organisation works is decided in one place, every unit follows it, and a unit that differs is a visible, deliberate choice (O1-O3). |
| Physical | One value per (connection, level, setting) → resolved per unit as "default unless the unit owns it" → visible who owns. |

A further "why" gives "trust the numbers", a life goal for this product; stop at strategic.

**Job statements**

- Functional: *When the organisation changes how it works on one level of a connection, I want to change the value
  once and see which units do not take it, so I can trust that every unit's numbers use the rule we agreed.*
- Emotional: only #6349's complaint (the effort of opening every Team); not inferred further.
- Social: none evidenced.
- Second job, same persona as System Admin (O6): *When I edit a connection, I want the stored secret never to be sent
  to a host I did not confirm, so a security review passes.*

**Disruption check**: if the tracker held these rules, Lighthouse could read them and the setting would vanish. No
tracker exposes Closed Items Cutoff or parent sources as data; not open now.

**ODI outcome statements**

| # | Statement | Maps to |
|---|---|---|
| J1 | Minimise the number of places edited to change one shared value on a level of a connection | O1 |
| J2 | Minimise the likelihood that a unit keeps an old value after the level's value changed | O2 |
| J3 | Minimise the time it takes to find which units of a level differ from its default | O3, C4 |
| J4 | Minimise the likelihood that an admin is offered a setting on a level where it does nothing | M7 |
| J5 | Minimise the likelihood that an upgrade changes a unit's value | M4, C12 |
| J6 | Minimise the likelihood that a refetch of many units starts without the admin knowing it | C10 |
| J7 | Minimise the likelihood that a stored secret is sent to a changed URL or host without the secret being entered again | O6, C5 |

**Under-served (inference, no ratings)**: J1 and J3 (nothing today shows who differs), J4 (today estimation and Size
Estimate are offered by kind, not by level), J7 (no check today).

---

## Wave: DIVERGE / [REF] Competitive research

Done by the diverger with web search (no separate researcher dispatch; the scope was three behaviours).

| Product | How it serves "change once, see who differs" | Where it fails the job | Assumption it makes |
|---|---|---|---|
| **Google Workspace Admin console**, organizational units (non-obvious: IT administration, same job) | A child unit inherits each setting from its parent; per setting it shows **Inherited** or **Overridden**, with **Override** and **Inherit**; for some custom settings Inherit is disabled when the value equals the parent's ([support.google.com/a/answer/4352075](https://support.google.com/a/answer/4352075), [change service settings](https://knowledge.workspace.google.com/admin/users/advanced/change-service-settings-for-different-users)) | The state shows per unit, on the unit; no view of "which units override this setting" in the sources read | The admin works one unit at a time and reads the label |
| **Azure DevOps inherited process** | One process is shared by many projects; an edit goes into effect immediately on all of them; Microsoft advises copying the process to stage changes ([inheritance process model](https://learn.microsoft.com/en-us/azure/devops/organizations/settings/work/inheritance-process-model), [manage process](https://learn.microsoft.com/en-us/vsts/work/customize/process/manage-process)) | No per-project override of one value: to differ, a project needs its own process | Projects share everything or nothing |
| **Jira company-managed shared configuration** | Schemes are shared; a change to a scheme affects every project using it ([manage shared schemes](https://community.atlassian.com/t5/Jira-articles/How-to-manage-and-edit-shared-Jira-scheme-settings/ba-p/1514919)) | Community answers report no single view of which project uses which shared configuration ([view shared configurations](https://community.atlassian.com/forums/Jira-questions/How-do-I-view-shared-configurations-in-jira/qaa-p/727272)); team-managed projects cannot share | Sharing is per scheme (a group), set at project creation |
| **Lighthouse today** (rows 2-6) | `SettingSource` per setting on the unit: follows the connection default or owns its value | Keyed by kind, not level; no view of who follows; default edited on the connection page | One default per kind is enough |

**Take-aways**: per-setting Inherit/Override (Google, Lighthouse) is the common shape; whole-profile sharing (Azure
DevOps, Jira) is simpler but loses the per-unit override M1 asks for; no product in the sample shows "who differs"
across units well, which is J3's gap.

---

## Wave: DIVERGE / [REF] Setting catalogue (M7, shared by every direction)

Each setting declares **where it applies** as a rule on the level's place, never a level number (C6). The default
store and Connection mapping offer a setting only on the levels where it applies; a unit page shows only the settings
that apply to its level. Widening a setting later (estimation on level 3) changes its rule, not the store.

| Setting | Applies on | Today | Note |
|---|---|---|---|
| Closed Items Cutoff | every level | per unit | New in step 1 |
| Parent sources | every level that has a level above it | default per kind | Gives levels 3+ a default (DL18). Inference: the top level has nothing above to read; DESIGN confirms |
| Estimation (field, unit, non-numeric, categories) | the leaf and the level right above it | default per kind | M7: not on level 3+ (yet) |
| Size Estimate field | the level right above the leaf | Portfolio default | M7, DL33 |
| Feature Owner field | the level right above the leaf | Portfolio default | DL33 |
| Dependency field | the level right above the leaf | Portfolio default | DL33 |
| Additional fields, general | every level | per connection (connection page) | Row 28; M7 |
| Additional fields, per level | the one level they are added on | new | M7: on top of the general ones; a field picker on a level offers general plus that level's |

---

## Wave: DIVERGE / [REF] Connection page end state and the security step (every direction)

Every direction moves the same things off **System → Connections** and so ends with the same connection page. The
directions differ only in what Organization → Connection mapping looks like.

| Leaves the connection page | When |
|---|---|
| The six connection defaults (rows 2-6) | First step (M2) |
| General additional fields (row 28) | With the per-level additional fields Story (Q4) |
| Write-back mappings (row 7) | With write-back per level (later step of this Epic) |

```
System › Connections › Jira prod                                   (end state)
 Name       [ Jira prod              ]
 Tracker    Jira (read only)
 URL        [ https://acme.atlassian.net ]
 User       [ svc-lighthouse ]
 API token  [ •••••••• ]  Enter the token again to save or validate.
 Health     ● Connected, last check 10:42                [Validate]
 Mapping, shared settings and fields: Organization › Connection mapping ›
                                                    [Save] (disabled until the token is entered)
 Failure:   "Could not validate. Check URL and token." (no remote error text, #6349 2026-12-03)
```

**Security step, two sizes** (C5):
- *Minimum*: the stored secret is used only while URL and host are unchanged; changing either asks for the secret
  again. Does not depend on anything moving off the page.
- *Full*: every save and every validate asks for the secret. Low friction only once the page holds nothing but URL,
  credentials and health, i.e. after write-back and additional fields have moved too; before that, an admin editing a
  write-back mapping would retype the token each time.

---

## Wave: DIVERGE / [REF] Options (raw, no evaluation)

**HMW**: How might we let a config-admin decide a value once for a level of a connection, and see at a glance which
units of that level hold their own?

Stated probabilities are the diverger's estimates, not measurements.

| # | Lens | Candidate | p (within lens) | Kept |
|---|---|---|---|---|
| 1 | S Substitute | Replace the kind-keyed connection columns with one row per (connection, level, setting), driven by the catalogue | 0.55 | yes |
| 2 | S | Same, as one JSON document per (connection, level) on `ConnectionLevelMappings` | 0.45 | merged into 5 (its store) |
| 3 | C Combine | Combine defaults with the type mapping: typed columns on `ConnectionLevelMappings`, a settings × levels table | 0.7 | yes |
| 4 | C | Combine with the wizard (#6750) | 0.3 | dropped (M3) |
| 5 | A Adapt | Adapt shared schemes: settings in groups; a unit follows or owns a whole group; JSON per (connection, level) | 0.15 | yes (tail) |
| 6 | A | Google OU labels on the unit only, no cross-unit view | 0.85 | merged into 1 |
| 7 | M Magnify | Magnify "who differs": per level a units × settings grid, the level default as the top row | 0.12 | yes (tail) |
| 8 | P Put to other use | The same grid shows local-only settings read-only (ADR-271 D3) | 0.88 | merged into 7 |
| 9 | E Eliminate | Eliminate the per-unit follow flag: a unit stores only a differing value; empty means follows | 0.2 | yes (tail) |
| 10 | E | Eliminate the connection page edit form: connection becomes create-and-replace only | 0.8 | merged into the shared security step |
| 11 | R Reverse | The unit pushes "make my value the level default" | 0.6 | dropped: same store as 1, a later affordance |
| 12 | R | The level asks each unit on save whether to take the value | 0.4 | dropped: a copy, not live (M1) |
| C8-a | Crazy 8s | Named profiles per connection; a unit picks a profile | 0.5 | dropped: no per-unit override (M1) |
| C8-b | Crazy 8s | Bulk-apply to selected units | 0.3 | dropped: copy, not live (M1) |
| C8-c | Crazy 8s | Rule-based defaults ("units whose board matches X") | 0.2 | dropped: new concept, no evidence |

### Option 1: per-setting-rows-in-a-defaults-table

**Core idea**: under each level on Connection mapping, its shared settings, one row each with the value and "10 follow · 2 own ›"; a unit page shows "Follows the level (365)" or "Own value".
**Key mechanism**: a new table, one row per (connection, level, setting key) holding the value; the catalogue decides which keys a level may hold; the unit keeps today's `SettingSource` per setting.
**Key assumption**: settings move in one by one, so one row per setting saves a schema migration per new setting.
**Connection page**: end state above; the six defaults leave in the first step.
**SCAMPER origin**: S. **Closest competitor**: Google Admin console. **name_origin**: coined. **stated_probability**: 0.35

### Option 2: typed-columns-on-the-level-mapping, matrix

**Core idea**: one table on the connection's sub-tab: settings as rows, levels as columns; "—" where a setting does not apply; a count of owners per cell.
**Key mechanism**: one typed nullable column per setting on `ConnectionLevelMappings` (already keyed by connection and level, with a concurrency token).
**Key assumption**: few settings and few levels, so a matrix stays readable; a migration per new setting is acceptable.
**Connection page**: end state above.
**SCAMPER origin**: C. **Closest competitor**: none direct. **name_origin**: coined. **stated_probability**: 0.25

### Option 3: per-group-follow, JSON per level

**Core idea**: settings come in groups ("What is fetched": cutoff, parent sources; "Estimation and size": estimation, Size Estimate, Feature Owner, Dependency); a unit follows a whole group or owns it.
**Key mechanism**: one JSON document of group defaults per (connection, level); one `SettingSource` per group on the unit.
**Key assumption**: units differ by whole groups, rarely by one value.
**Connection page**: end state above.
**SCAMPER origin**: A. **Closest competitor**: Jira shared schemes, Azure DevOps inherited process. **name_origin**: coined. **stated_probability**: 0.15

### Option 4: units-by-settings-grid

**Core idea**: per level a grid: one row per unit, one column per applicable setting; the top row is the level default (editable); a cell in grey follows, in bold owns, "Follow" on hover.
**Key mechanism**: the surface reads every unit's resolved value on the level; store as Option 1.
**Key assumption**: the admin's question is "who differs", and a level has tens of units, not thousands.
**Connection page**: end state above.
**SCAMPER origin**: M. **Closest competitor**: none in the sample (J3's gap). **name_origin**: coined. **stated_probability**: 0.15

### Option 5: sparse-override-without-flag

**Core idea**: a unit holds a value only when it differs; clearing it, or saving the default's value, makes it follow.
**Key mechanism**: nullable unit columns are the whole state; the `SettingSource` flag goes; the defaults are one JSON document per (connection, level).
**Key assumption**: "same value as the default" and "follows the default" mean the same thing to admins.
**Connection page**: end state above.
**SCAMPER origin**: E. **Closest competitor**: Google Admin custom settings (Inherit disabled when equal). **name_origin**: coined. **stated_probability**: 0.10

**Curated distribution** (restated over the five, sums to 1): 1: 0.35, 2: 0.25, 3: 0.15, 4: 0.15, 5: 0.10.
**Head-clustering read**: 1 and 2 (0.60) share the per-setting follow/own mechanism and differ in store and surface;
3, 4 and 5 are tail candidates whose mechanisms no head candidate uses (group grain, unit-first surface, no flag).
The set is not one cluster.

**Diversity test**

| Pair | Mechanism | Assumption | Cost |
|---|---|---|---|
| 1 vs 2 | rows per key vs typed columns; list vs matrix | settings grow vs stay few | low per new setting vs migration per setting |
| 1 vs 3 | per setting vs per group | units differ by value vs by group | similar store, coarser control |
| 1 vs 4 | setting-first vs unit-first surface | "what is the value" vs "who differs" | 4 reads every unit's values |
| 1 vs 5 | explicit flag vs implicit empty | follow is a choice vs follow is equality | 5 drops a column and rewrites rows 2-6 |

---

## Wave: DIVERGE / [REF] Sketches

All on **Organization → Connection mapping**, one sub-tab per connection (today's tab, M5). With one connection the
sub-tab bar has one tab (C3 as today). General additional fields show at the top of the sub-tab; per-level ones under
their level. Words in `{}` are the configured terms. Copy is a draft for DISCUSS.

**Loading and failure (every direction)**: the tab's existing looks. A lone spinner while the mapping and defaults
load; "Could not load the mapping." with Try again, never an empty default that would read as "not set". The "who
follows" counts load with the defaults. While a save is on its way the block dims under a small spinner. A save
refused as stale (C11) reads "Someone changed this meanwhile. Reload to see the current value." and keeps the input.
A save that changes a query input (C10) asks first: "This changes what 10 {Teams} fetch; they refresh now.
[Change] [Cancel]".

**Option 1**

```
Organization › Connection mapping
[ Jira prod ] [ Jira write-back ]
 Copy mapping from…
 Additional fields (all levels)   Story Points · Team · Caused by        [+ Add field]

 ▾ {Team} level
   Types      [User Story ×] [Bug ×]  + Add type
   Fields on this level only   Sprint goal                              [+ Add field]
   Shared settings
     Closed Items Cutoff   [ 365 ] days                 10 follow · 2 own ›
     Parent sources        Parent, Epic Link   [Edit]   12 follow · 0 own ›
     Estimation            Story Points (pts)  [Edit]    9 follow · 3 own ›
 ▾ {Portfolio} level
   Types      [Epic ×]  + Add type
   Shared settings
     Closed Items Cutoff   [ 180 ] days                  4 follow · 0 own ›
     Parent sources        Parent              [Edit]    4 follow · 0 own ›
     Estimation … · Size Estimate … · Feature Owner … · Dependency …
 ▾ {Value stream} level                       (top level: only what applies)
   Types      [Initiative ×]  + Add type
   Shared settings
     Closed Items Cutoff   [ 365 ] days                  2 follow · 0 own ›

 "2 own ›" opens:  Own value:  Team Alpha  180 days [Follow]
                               Team Beta    90 days [Follow]

Unit page › Settings:
 Closed Items Cutoff  (•) Follows the {Team} level: 365 days   ( ) Own value [    ]
```

**Option 2**

```
 Additional fields (all levels) … [+ Add field]
 Shared settings          {Team}         {Portfolio}    {Value stream}
 Fields on this level     Sprint goal    —              —
 Closed Items Cutoff      365 (2 own)    180            365
 Parent sources           Parent, …      Parent         —
 Estimation               Story Pts (3)  Story Points   —
 Size Estimate            —              Size           —
 Feature Owner            —              Owner          —
 Dependency               —              Depends on     —
 (click a cell to edit; "—": does not apply on this level)
```

**Option 3**

```
 ▾ {Team} level
   What is fetched       Cutoff 365 d · Parent, Epic Link   [Edit]   10 follow · 2 own ›
   Estimation and size   Story Points (pts)                  [Edit]    9 follow · 3 own ›
 Unit page: What is fetched  (•) Follows the level  ( ) Own values for the whole group
```

**Option 4**

```
 ▾ {Team} level           Closed Items Cutoff   Parent sources      Estimation
   Level default  ✎       365                   Parent, Epic Link   Story Points
   Team Alpha             180 ● own [Follow]    · follows           · follows
   Team Beta               90 ● own [Follow]    · follows           Hours ● own
   Team Gamma             · follows             · follows           · follows
   (DataGridBase; sort "own first")
```

**Option 5**

```
 Connection mapping as Option 1.
 Unit page › Settings:
   Closed Items Cutoff  [ 365 ]  (level: 365)   Clearing it, or typing 365, follows the level.
```

**Migration (M4), the same for 1-4; Option 5 rewrites it**: per (connection, level, setting that applies there) the
most common unit value becomes the default; units holding it follow; the others own. Rows 2-6 on levels 1 and 2
already have a default per kind (Q3). Ties need a rule in DESIGN (inference: prefer today's kind default, else the
value of the oldest unit). Expand-only: the kind columns stay written for one release (C12).

---

## Wave: DIVERGE / [REF] Taste evaluation

**DVF filter** (1-5 each; eliminate below 6):

| Option | D | F | V | Total | Note |
|---|---|---|---|---|---|
| 1 | 5 | 4 | 4 | 13 | per-setting live follow (M1); catalogue fits M7 |
| 2 | 4 | 3 | 4 | 11 | each new setting is a migration on three providers |
| 3 | 3 | 4 | 3 | 10 | Steve's case (one value differs) forces owning the whole group |
| 4 | 5 | 3 | 4 | 12 | best for J3; reads all units' values; wide at scale |
| 5 | 3 | 4 | 3 | 10 | owning a value equal to the default silently becomes following; against M1's explicit override |

None eliminated.

**Weights** (locked before scoring): default profile: DVF 30%, T1 Subtraction 20%, T2 Concept count 20%, T3
Progressive disclosure 15%, T4 Speed-as-trust 15%. Default, not developer-tool: the reader is a config-admin on a
settings screen.

| Option | name_origin | DVF avg | T1 | T2 | T3 | T4 | Weighted |
|---|---|---|---|---|---|---|---|
| 1 per-setting-rows-in-a-defaults-table | coined | 4.33 | 4 | 5 | 4 | 4 | **4.30** |
| 5 sparse-override-without-flag | coined | 3.33 | 5 | 4 | 4 | 4 | 4.00 |
| 2 typed-columns-on-the-level-mapping, matrix | coined | 3.67 | 4 | 4 | 3 | 4 | 3.75 |
| 3 per-group-follow, JSON per level | coined | 3.33 | 3 | 3 | 4 | 4 | 3.40 |
| 4 units-by-settings-grid | coined | 4.00 | 3 | 4 | 2 | 3 | 3.35 |

**Why these scores**: T2 = 5 for 1 because "follows / own value" exists today (no new concept); 3 adds "group"; 5
hides a rule. T3 = 2 for 4: the whole grid shows at once. T4 = 3 for 4: it loads every unit's values first. T1 = 5
for 5 (no flag); 3 for 3 and 4 (extra grouping, extra grid).

---

## Wave: DIVERGE / [REF] Recommendation

**Top 3**

1. **One row per shared setting under each level of Connection mapping, followed live or owned per setting by each
   unit, stored as one row per connection, level and setting [new]** — 4.30. Why: no new concept (today's follows /
   own value), only what applies on a level shows (M7), a setting added later is a catalogue entry [new], not a
   migration. Trade-off: a new table beside `ConnectionLevelMappings`; values validated per setting in code. Risk:
   per-setting validation must live in one place. Hire when settings keep moving in one by one (C2).
2. **A unit holds a value only when it differs, with no follow/own choice [new]** — 4.00. Why: smallest model.
   Trade-off: no way to pin a value equal to the default. Risk: against M1 and today's rows 2-6. Hire only if admins
   never pin a value.
3. **Typed columns per setting on the level's mapping, shown as a settings × levels table [new]** — 3.75. Why: all
   levels side by side. Trade-off: a migration on three providers per setting; the table widens with levels. Hire if
   the set of settings stays small.

**Recommended**: direction 1. It leads on DVF and concept count; its "10 follow · 2 own ›" link with the list of
owners answers J3 without the cost of the full grid. The connection page ends as URL, credentials and health in every
direction; the security minimum ships with the first step (Q4).

**Dissenting case**: the scoring came closest to a unit holding a value only when it differs (4.00): it would drop the
flag. It loses on desirability: M1 asks for an explicit override, and today's six settings already store the flag;
dropping it rewrites rows 2-6 for no user gain.

**Decision for DISCUSS**: Proceed with one row per shared setting under each level of Connection mapping, each unit
following it live or holding its own value, stored as one row per connection, level and setting [new] and offered
only on the levels a catalogue [new] says it applies to, with the secret asked again when URL or host changes in the
first step, assuming a key/value store with per-setting validation in code is acceptable to DESIGN.

### For the requester

- Recommended: on Connection mapping, under each level, its shared settings one per row with "10 follow · 2 own";
  each unit follows the level live or keeps its own value, per setting. A level shows only the settings that apply
  there (no estimation or Size Estimate on level 3+). General additional fields at the top, per-level ones under
  their level. Stored as one row per connection, level and setting [new]. The connection page ends as URL,
  credentials and health; the secret is asked again when URL or host changes, from the first step.
- Dissent: a unit keeps a value only when it differs, with no follow/own choice [new]. Simpler, but a value equal to
  the default cannot be pinned, against your M1.

---

## Questions for the maintainer (DIVERGE)

**Q1. How does a unit follow, and how does Connection mapping show who differs?**
- **A (recommended): per setting; each row shows "10 follow · 2 own ›", opening the units with their own value and a
  Follow button.** A Team with its own Closed Items Cutoff still follows the parent sources. Same control as today.
- B: per group ("What is fetched", "Estimation and size"). Fewer switches; a Team that differs in one value owns the
  whole group.
- C: per setting, shown as a grid per level (units × settings, own values in bold). Everything at once; wide and
  slower with many units.

**Q2. On upgrade, the six settings that already have a connection default: keep it or recompute?**
- **A (recommended): today's default becomes the level's default on levels 1 and 2; units keep follow or own as
  now.** Nothing flips. "Most common value" (M4) then applies to Closed Items Cutoff and to levels 3+.
- B: recompute the most common value for these too. M4 word for word; units that follow today's default may become
  owners.

**Q3. Per-level additional fields: in the first step or after?**
- **A (recommended): a Story right after the first step (beside #6750), before write-back per level.** The general
  fields move to Connection mapping in that Story; per-level fields add on top.
- B: in the first step. Parent sources on level 3+ can use a level's own field at once; the first step grows.

**Q4. When does the security step ship?**
- **A (recommended): the minimum with the first step (secret asked again when URL or host changes); "every save and
  validate" once write-back and additional fields have left the connection page.** The customer ask is met early; no
  retyping while the page still holds write-back.
- B: all of it as its own Story right after the first step. The first step stays smaller; the ask waits one Story.
- C: "every save and validate" in the first step. Strongest at once; admins retype the token to edit write-back
  mappings until those move.

## Wave: DIVERGE / [REF] Maintainer answers (2026-12-19)

- M8 (Q1): no new mechanism: a unit follows or owns **per setting, as today** (`SettingSource` follow/own, as on parent sources and the Dependency field), now keyed by level; Connection mapping shows "N follow · M own" per setting. Direction 1 is chosen.
- M9 (Q2): on upgrade, the six settings that already have a connection default **keep today's default** as the level default on levels 1 and 2; units keep follow or own as now. "Most common value" (M4) applies to Closed Items Cutoff and to levels 3 and higher.
- M10 (Q3): per-level additional fields (general plus per level on top) are **a Story right after the first step**, beside #6750, before write-back per level.
- M11 (Q4): the **full security step ships in the first step**: the tracker secret is asked again on every save and validate of a connection. Accepted cost: until write-back leaves the connection page, editing a write-back mapping needs the secret again. Write-back per level and the additional fields are both part of this Epic.

## Wave: DISCUSS / [REF] Improvement items before this Epic (maintainer 2026-12-19)

- M12: `/continuous-improvement before 6349` ran. **#6540** (reading one connection no longer writes) and **#6869** (move the throughput window and rule set checks out of the Team and Portfolio controllers) run **before** this Epic, each as its own improvement item. **#6387** (S12b, split the wide controllers) and **#6380** (S07d, the S107 suppressions on the connection health and auth services) are decided in DESIGN or DELIVER, only if this Epic changes those classes. 12 other open improvement items are unrelated.
