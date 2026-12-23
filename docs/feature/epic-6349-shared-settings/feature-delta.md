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

---

## Wave: DISCUSS / [REF] Locked decisions

DISCUSS (2026-12-19), async: the maintainer was away and asked for no questions then. Every open point became a
question at the end of this wave; the maintainer answered all of them (M13-M24), then **re-scoped the Epic to move
what exists (M25-M27, end of this file)**. M25-M27 win over every earlier answer; the sections below are rewritten to
match. The decisions below bind every later wave (CLAUDE.md).

| Id | Decision | Source |
|---|---|---|
| M1 | A shared setting on the level is followed live; a unit that differs holds an explicit own value | DISCOVER Q1 |
| M2 | ~~First step: Closed Items Cutoff on the level per connection, plus the six existing connection defaults re-keyed by level~~ **Replaced by M25**: S1 re-keys today's defaults by level; no Closed Items Cutoff (follow-up Epic, M26) | DISCOVER Q2, replaced by M25 |
| M3 | The create-connection wizard with default item types per level (#6750) is a Story of this Epic (now S5, M25) | DISCOVER Q3, order replaced by M25 |
| M4 | ~~Upgrade: the most common value per level and connection becomes the default~~ **Moved to the follow-up Epic (M26)**: it applies to Closed Items Cutoff only. S1 is a plain re-key, nobody switches between follow and own | DISCOVER Q4, replaced by M25 |
| M5 | Defaults are edited on Organization → Connection mapping | DISCOVER Q5 |
| M6 | Go on although the problem gate reads MORE_EVIDENCE (accepted risk) | DISCOVER Q6 |
| M7 | ~~No size estimate and no estimation on level 3+; parent sources on all; general plus per-level additional fields~~ **Amended by M27**: every level gets Parent sources and Estimation Field; level 2 also Dependency, Size Estimate and Feature Owner. Per-level additional fields move to the follow-up Epic | maintainer 2026-12-19, replaced by M27 |
| M8 | No new mechanism: follow/own per setting, as today (`SettingSource`), keyed by level. The "N follow · M own" count on Connection mapping is dropped (M23); who differs shows on each unit's own Settings tab | DIVERGE Q1, amended by M23 |
| M9 | ~~M4 applies to Closed Items Cutoff and to levels 3+~~ **Replaced by M25**: the existing defaults keep their value; the Team default becomes level 1's, the Portfolio default level 2's | DIVERGE Q2, replaced by M25 |
| M10 | ~~Per-level additional fields are a Story right after the first step~~ **Moved to the follow-up Epic (M26)**. This Epic moves additional fields as they are, generic (S2) | DIVERGE Q3, replaced by M25 |
| M11 | The secret is asked again on every save and validate. ~~Accepted cost: editing write-back needs the secret until write-back leaves the connection page~~ That cost falls away: S2 and S3 move additional fields and write-back out before S4 ships the secret rule (M25) | DIVERGE Q4, amended by M25 |
| M12 | #6540 and #6869 run before this Epic as their own improvement items; #6387 and #6380 are decided in DESIGN or DELIVER, only if this Epic changes those classes | DISCUSS, 2026-12-19 |
| M13-M24 | The DISCUSS answers. Replaced or moved by M25: M13 (order), M14 (S1 one Story), M15 and M16 (cutoff upgrade rules, follow-up Epic), M18 (S3 scope). Kept: M17 (wizard list, S5), M19 (OAuth re-sign-in, S4), M20 ("Level default"), M21, M22 (not in this Epic), M23 (no count), M24 ("not set up yet" marker, S5). Full text at the end of this file | DISCUSS questions Q1-Q11 |
| M25 | The Epic moves what exists, in five Stories (S1 shared defaults by level; S2 additional fields as they are; S3 write-back as it is, levels 1-2; S4 secret on every save; S5 wizard types plus "not set up yet" marker) | maintainer 2026-12-19 |
| M26 | A follow-up Epic takes additional fields per level, write-back on every level, and more settings per level (Closed Items Cutoff with its upgrade rules M4, M15, M16) | maintainer 2026-12-19 |
| M27 | Levels 3 and higher carry the same shared settings as level 1 (Parent sources, Estimation Field); only level 2 has more | maintainer 2026-12-19 |

Carried in from earlier Epics, not reopened: parent sources per level (6455 DL18, design §6: kept per connection and
level, today's Team and Portfolio values fill levels 1 and 2, units can still override). Write-back per level (6455
DD27, design §13) is **not** in this Epic any more: it goes to the follow-up Epic (M26).

**Proposal (not decided)**: the level's page (Epic 6455 feature C) is no longer a prerequisite, because M5 puts the
defaults on Connection mapping, which exists (Epic 6474 D).

---

## Wave: DISCUSS / [REF] Inputs and grounding

| Input | Used for |
|---|---|
| This file: DISCOVER inventory (29 rows), DIVERGE catalogue, connection-page end state, M1-M27 | Scope, order, sketches |
| ADO #6349 description and updates (2026-11-06, -11-29, -12-03, -12-11, -12-15), copied to `.ado-6349.txt` | Security ask, parent sources |
| ADO #6750 (`.ado-6750.txt`) | Wizard Story |
| `docs/feature/epic-6455-deeper-hierarchies/design/design.md` §6 (§13 for the follow-up Epic) | Parent sources per level |
| ADR-270 (Organisation set-up, Tracker integration, glossary "Connection mapping", "Parent sources"), ADR-271 Decisions 3 and 4, steps U2 and U3 | Context map and UI surface |
| `docs/product/jobs.yaml` (`job-config-admin-set-a-connection-setting-once`, `job-config-admin-see-which-owners-differ-from-the-connection` (deferred), `job-config-admin-know-which-settings-cost-a-refetch`, `job-config-admin-say-item-types-once`, `job-config-edit-no-silent-lost-update`) | JTBD reuse |
| Code in this lane (2026-12-19): `ConnectionMappingTab.tsx` (spinner via `WidgetBody`, "Could not load the mapping." + Try again), `ConnectionMappingLevels.tsx`, `CopyMappingDialog.tsx`, `ParentSourcesSetting.tsx` (radio "Override" / "Connection default: …"), `ConnectionDefaultsSection.tsx` ("Defaults for {Teams} and {Portfolios}"), `ModifyConnectionSettings.tsx`, `UpdateQuestion.tsx`, `CreateConnectionWizard.tsx` (steps "Choose Type", "Configuration", "Name & Create"), `AdditionalFieldsEditor`, `WriteBackMappingsEditor`, `ConnectionMappingsController.cs` (GET open, writes `RbacGuard SystemAdmin`), `WriteBackMappingDefinition.cs` (`AppliesTo` Team or Portfolio) | Current state, reuse |
| `lighthouse-clients` (checked out at `/storage/repos/lighthouse-clients`, 2026-12-02) | Client impact |

---

## Wave: DISCUSS / [REF] Jobs (JTBD)

| job_id | Persona | Job story | Status |
|---|---|---|---|
| `job-config-admin-set-a-connection-setting-once` | config-admin | When every unit of a level on one connection reads the same value for the same purpose, I want to set it once and have each unit follow it unless I say otherwise, so adding a unit is not a checklist and one forgotten unit does not quietly read the wrong value. | **Reused, revised**: from "per connection, per kind" to "per connection and level". Revision entry proposed for `jobs.yaml`. Closed Items Cutoff is no longer part of it in this Epic (M26) |
| `job-config-admin-see-which-owners-differ-from-the-connection` | config-admin | When a number on one unit looks off, I want to see whether this unit follows the level's value or holds its own, so I find the odd one out. | **Reused, re-activated** (deferred since Epic 6303 slice 07). No count on Connection mapping (M23); served by the follow/own control on each unit's Settings tab |
| `job-config-admin-know-which-settings-cost-a-refetch` | config-admin | (existing) know before saving which edit makes units fetch again | **Reused**: a level default change asks first |
| `job-config-admin-say-item-types-once` | config-admin | (existing) say once which tracker types each level holds | **Reused** by the wizard Story (S5, #6750) |
| `job-config-admin-start-a-connection-with-types-that-exist` | config-admin as System Admin | When I create a connection, I want each level to start with types my tracker really has, and to adjust them before saving, so a new user can create a {Team} from a board at once. | **New**, proposed (#6750). Emotion: not supplied |
| `job-sysadmin-keep-a-stored-secret-on-its-host` | config-admin as System Admin | When I edit a connection, I want the stored secret never to be used for a save or validate unless I enter it again, so a security review passes. | **New**, proposed (#6349 update 2026-12-03, customer review). Emotion: not supplied |

Moved to the follow-up Epic: `job-config-admin-write-back-on-every-level` (new, proposed there; 6455 DD27).
The two new ids are proposals; merging them into `jobs.yaml` is a precondition of the DESIGN handoff.

---

## Wave: DISCUSS / [REF] Scope Assessment

## Scope Assessment: PASS for the Epic as 5 Stories; each Story is its own nwdes feature — estimated 9–13 days

M25 re-scoped the Epic from "add new things" to "move what exists". The cutoff, its upgrade rules, per-level fields and
write-back on every level are in the follow-up Epic (M26).

| Signal | Evidence | Verdict |
|---|---|---|
| >10 stories | 5 Stories | right-sized |
| >3 bounded contexts | Organisation set-up (defaults, mapping), Tracker integration (connection, secret, fields, write-back definitions); Forecasting reads the write-back mapping from a new place but does not change | 2 changed, 1 read: under the limit |
| >5 integration points | connection save and validate, Connection mapping API, unit settings save, refresh trigger (`ConnectionFetchShapeChanged`), EF migrations on 3 providers | 5: at the limit; one Story per nwdes feature |
| >2 weeks | 9–13 days | fine as five features |
| Independent outcomes | five, one per Story | split along them |

Behaviour that changes for users: the shared defaults (Parent sources, Estimation Field; on level 2 also Dependency,
Size Estimate, Feature Owner) leave the connection page for Connection mapping, per level; additional fields and
write-back (levels 1-2) leave it too; the secret is asked again on every connection save and validate; a new
connection proposes real types per level; a level mapped on no connection is marked. The effective value of every unit
stays the same.

**Size per Story** (rough, days of DELIVER): S1 3–4 (one store, re-key, new place for the defaults); S2 1–2; S3 1–2;
S4 2–3 (secret on every save, OAuth rule); S5 2–3 (wizard step plus marker).

---

## Wave: DISCUSS / [REF] Journey — change a shared value once, see who differs

Persona `config-admin` (often System Admin). Emotion: only #6349's complaint is supplied ("he had to open every Team");
no other feeling is recorded.

| Step | Today | After | Emotion |
|---|---|---|---|
| 1 Decide the value changes (e.g. the Estimation Field of the {Team} level) | – | – | not supplied |
| 2 Find where to change it | The connection page, "Defaults for {Teams} and {Portfolios}"; per-level facts are not visible | Organization → Connection mapping → the connection's tab → the {Team} level → Shared settings | Steve: the effort of opening every Team |
| 3 Change it | One value for all {Teams} of the connection | Once per level; "This changes what 10 {Teams} fetch …" asks before the save | not supplied |
| 4 See who did not take it | Open every unit | Not on Connection mapping (M23, no count). Each unit's Settings tab shows "Level default" or "Override" and lets the admin switch it back | not supplied |
| 5 Create a new connection | Wizard proposes "User Story, Bug" for every tracker | The wizard proposes the tracker's real types per level; a level mapped on nothing is marked "not set up yet" | #6750: a new user cannot create a {Team} from a board |
| 6 Edit the connection's URL or token | Stored secret reused silently | Secret entered again on every save and validate; OAuth: new sign-in when the URL changes | not supplied |

---

## Wave: DISCUSS / [REF] UI sketches (DRAFT for the start of DELIVER)

Copy is a draft. `{…}` are configurable terms, shown in seeded words. Every view below that fetches data has its
loading and failure look. Nothing here shows data as a chart or metric, so the `visualization` skill does not apply;
there is no "N follow · M own" count on Connection mapping (M23).

**Re-cut by Story (M25).** The sketches are numbered by Story. Moved to the follow-up Epic and no longer sketched here:
Closed Items Cutoff on the level and on the unit page, the most-common-value upgrade, per-level additional fields,
write-back on every level.

### Sketch U1 (S1): Organization → Connection mapping, one connection's tab, with shared settings by level

Reuses: the existing tab (`ConnectionMappingTab`, sub-tab per connection, `Copy mapping from…`), the level rows of
`ConnectionMappingLevels` (types as chips with "+ Add type"), the default editors that move here from
`ConnectionDefaultsSection` (`ParentSourcesList`, `EstimationDefaultEditor`, `ConnectionDefaultFieldSelect`), and
`UpdateQuestion` for the refetch ask. Settings per level (M25, M27): every level Parent sources and Estimation Field;
level 2 also Dependency, Size Estimate and Feature Owner.

```
Settings › Organization › Connection mapping
[ Jira prod ] [ Jira write-back ]                                   Copy mapping from…

 ▾ {Portfolio} level  (level 2)
   Types            [Epic ×]  + Add type
   Shared settings
     Parent sources       Parent                        [Edit]
     Estimation           Story Points (points)         [Edit]
     Size Estimate        Size                          [Edit]
     Feature Owner        Owner                         [Edit]
     Dependency           Depends on                    [Edit]

 ▾ {Team} level  (level 1)
   Types            [User Story ×] [Bug ×]  + Add type
   Shared settings
     Parent sources       Parent, Epic Link             [Edit]
     Estimation           Story Points (points)         [Edit]

 ▾ {Value stream} level  (level 3)
   Types            [Initiative ×]  + Add type
   Shared settings
     Parent sources       Parent                        [Edit]
     Estimation           Story Points (points)         [Edit]
```

The top level shows no parent sources (nothing above it to read; DIVERGE inference, DESIGN confirms; see open point).

| State | Look |
|---|---|
| Loading | The tab's existing lone spinner (`WidgetBody` status loading) until mapping and defaults are all read. Never a default field that reads empty, which would look like "not set" |
| Failure to load | The existing "Could not load the mapping." with Try again, for the whole tab |
| Saving | The setting's row dims under a small spinner (as `WidgetBody` with content) |
| Save changes what units fetch | `UpdateQuestion`: "You changed Estimation for the {Team} level. 10 {Teams} follow it. What they read changes only once they have been updated." [Update now] [Save only] [Cancel] |
| Save refused as stale (409) | "Someone changed this meanwhile. Reload to see the current value." The input keeps what was typed |
| Save refused as invalid | The field's helper text in error colour, as today |
| Non-System Admin | Organization is hidden (unchanged) |

The unit page keeps its follow/own radio (`ParentSourcesSetting`, ADR-271 Decision 3); the label "Connection default: …"
becomes "Level default: …" (M20), for every setting that has a default. It is the only place that shows whether a unit
follows or owns (M23). Loading: the settings form's existing look, radio not shown until the level default is read.
Level default cannot be read: "Override" stays selectable, "Level default" is disabled with "Could not read the level
default."; never an empty value.

### Sketch U2 (S2): additional fields, moved as they are

Reuses `AdditionalFieldsEditor`; it moves from the connection page to the top of the connection's tab and stays one
list for every level.

```
[ Jira prod ]
 Additional fields (all levels)   Story Points · Team · Caused by             [+ Add field]
 ▾ {Portfolio} level …
```

| State | Look |
|---|---|
| Loading / failure | As U1 (one tab, one spinner, one "Could not load the mapping.") |
| Adding or removing a field changes what units fetch | `UpdateQuestion` "fields" wording, as today on the connection page |
| Removing a field in use (by a default, a unit or write-back) | Refused; names where it is used (as the item-type removal names the units today) |

### Sketch U3 (S3): write-back, moved as it is (levels 1 and 2)

Reuses `WriteBackMappingsEditor`; it moves from the connection page under the {Team} and {Portfolio} levels (`AppliesTo`
is Team or Portfolio today). Levels 3 and higher show no write-back block (follow-up Epic).

```
 ▾ {Portfolio} level  (level 2)
   Write-back (Premium)
     Forecast 85%  →  Target date   (date, yyyy-MM-dd)                    [Edit] [×]
     + Add write-back
```

| State | Look |
|---|---|
| Loading / failure | As U1 |
| No Premium | The block shows read-only with the existing Premium notice, as today on the connection page |
| OAuth without write consent | The existing `WriteConsentAlert`, now under the level |
| While a refresh reads the settings | Not editable, and says so (unchanged behaviour) |

### Sketch U4 (S4): the connection page, secret on every save and validate (M11)

Reuses `ModifyConnectionSettings` and `SecretHandlingNotice`. By S4 the defaults (S1), fields (S2) and write-back (S3)
have left this page.

```
Settings › System › Connections › Jira prod
 Connection Name  [ Jira prod                    ]
 Jira (read only)
 URL              [ https://acme.atlassian.net   ]
 User             [ svc-lighthouse               ]
 API token        [                              ]  Enter the token again to validate or save.
 Secrets you enter here are encrypted before they are saved … How Lighthouse protects your credentials
 Mapping and shared settings: Organization › Connection mapping ›
                                               [Validate] [Save]   (both disabled until the token is entered)
```

| State | Look |
|---|---|
| Validating / saving | The existing busy buttons |
| Validate fails | Today's "Could not validate the connection. Check your settings and try again." (the tracker's own error text stays as today, "not now", M21) |
| Save refused because the secret is missing (API caller, e.g. an old client) | 400 with "Enter the secret again to save this connection." shown in the existing error alert |
| OAuth connection | No secret to type. Changing the URL needs a new sign-in ("Reconnect"); other edits, such as the name, save without one (M19) |

### Sketch U5 (S5): create-connection wizard proposes types per level (#6750), and the "not set up yet" marker (M24)

Reuses the wizard's `Stepper` and the type chips of `ConnectionMappingLevels`. A fourth step before "Name & Create".
The proposed types are a fixed list per tracker (M17); the step makes no call to the tracker.

```
 Choose Type ─ Configuration ─ Item types per level ─ Name & Create

 Item types per level            (proposed for Jira; change them now or later on Connection mapping)
   {Value stream}   [Initiative ×]         + Add type
   {Portfolio}      [Epic ×]               + Add type
   {Team}           [Story ×] [Bug ×]      + Add type
                                                   [Back] [Next]
```

| State | Look |
|---|---|
| Loading the levels | Lone spinner in the step |
| Levels cannot be read | "Could not read the levels. Try again." with Try again; Next disabled |
| Tracker without types (Linear, CSV) | Step skipped, as Connection mapping says "does not use types" today |

A level mapped on no connection has units that find no items. The Levels table marks it and links to Connection
mapping. Reuses the Levels table row; no new control.

```
Settings › Organization › Levels
  Level          Units   Mapped
  {Team}           12    Jira prod
  {Value stream}    0    not set up yet   Set up in Connection mapping ›
```

| State | Look |
|---|---|
| Loading | The Levels table's existing loading look; the "Mapped" cell shows no marker until the mapping is read, so a level never reads "not set up yet" by mistake |
| Failure to read the mapping | The Levels table still shows, the "Mapped" cell reads "Could not read" with Try again; never "not set up yet" |
| Level mapped on a connection | No marker |

### Connection page end state (after S4)

Name, tracker, URL, credentials, the secret notice, health with Validate, one link to Organization › Connection
mapping, Save disabled until the secret is entered. (Additional fields and write-back left in S2 and S3, defaults in S1.)

---

## Wave: DISCUSS / [REF] Navigation and URLs

| Where | URL | Change |
|---|---|---|
| Connection mapping | `/settings/organization/connection-mapping` (one sub-tab per connection) | Gains shared settings by level (S1), additional fields (S2), write-back on levels 1-2 (S3). No new route |
| Connection page | System → Connections → edit | Loses the defaults (S1), fields (S2), write-back (S3); gains one link "Mapping and shared settings: Organization › Connection mapping ›" (opens that connection's sub-tab). Proposal: the link carries the connection, e.g. `?connection=<id>`; DESIGN names it |
| Unit Settings tab | `/levels/{level}/units/{unit}` Settings | Radio label "Level default" (S1) |
| Create-connection wizard | as today | One more step (S5) |
| Levels table | Organization → Levels | "not set up yet" marker (S5) |
| API | `connection-mappings/{connectionId}`, `…/levels/{level}/…` | New sub-resources for shared settings, fields, write-back (DESIGN names them). The connection DTO keeps its default, field and write-back members for one release (expand-only, C12) |

---

## Wave: DISCUSS / [REF] RBAC impact

| Action | RBAC off | System Admin | Scoped {Team}/{Portfolio} admin | Others |
|---|---|---|---|---|
| Read the level defaults (to show "Level default: …" on a unit page) | yes | yes | yes (GET connection mapping is open today) | yes, read only |
| Edit a level default, additional fields, write-back (levels 1-2) on Connection mapping | yes | yes | no (Organization hidden; writes `RbacGuard SystemAdmin`, as the mapping writes today and as the connection page does today for fields and write-back) | no |
| Set a unit to follow or own (on the unit's Settings tab) | yes | yes | yes, on units they administer (unchanged unit-settings guard) | no |
| Save or validate a connection (now with the secret) | yes | yes | no (unchanged) | no |

Re-checked for the smaller scope: moving the editors changes where they are, not who may use them; the defaults, fields
and write-back were System Admin only on the connection page and stay so. No new permission. All gating stays in
`IRbacAdministrationService` and `useRbac()`. Write-back stays Premium.

---

## Wave: DISCUSS / [REF] Story map

Backbone: **Set up a connection → Say which types each level reads → Set a level's shared values → See who differs →
Create a unit that follows → Keep the secret safe**.

| Activity | S1 (walking skeleton) | S2 | S3 | S4 | S5 |
|---|---|---|---|---|---|
| Set up a connection | defaults leave the connection page | additional fields leave it | write-back leaves it | secret on every save and validate | wizard proposes types per level |
| Say which types | (exists) | | | | proposed per tracker |
| Set shared values | Parent sources + Estimation Field on every level; level 2 also Dependency, Size Estimate, Feature Owner | additional fields, generic, at the top of the tab | write-back, levels 1-2, under the level | | |
| See who differs | the unit's Settings tab shows and switches follow/own, "Level default" (no count, M23) | | | | |
| Create a unit | follows its level's defaults | | | | a level mapped on no connection is marked "not set up yet" |

**Walking skeleton**: S1 is the one skeleton of this Epic (the level-keyed default store and its Connection mapping
page). S2 to S5 extend it; none starts a new skeleton.

### Priority rationale

1. S1: the observed pain (Steve) and the store and page every later Story uses.
2. S2: moves additional fields onto the S1 tab; write-back targets an additional field, so it moves first.
3. S3: moves write-back, which depends on the additional-field editor now living on the tab.
4. S4: the customer's security ask. Cheap once S2 and S3 left the connection page, so editing no longer forces the
   secret for unrelated work (M25).
5. S5: #6750 and the marker; independent of S1 to S4 and can run beside any of them if a second lane is wanted.

Each Story ships alone and adds value alone: S1 (defaults per level, one place), S2 (fields in one place with the
mapping), S3 (write-back beside the levels it writes for), S4 (secret never reused), S5 (new connections usable at once).
Dependencies run one way only: S2 on S1, S3 on S2, S4 on S3; S5 on none.

---

## Wave: DISCUSS / [REF] User stories

### System constraints (every Story)

- Code says level and unit, never Team/Portfolio; a rule about the place right above the leaf asks `LevelPosition`,
  never a level number (C6). Which settings apply on which level is one catalogue (DIVERGE; M27).
- Configurable terms in seeded words (Feature Owner, not Epic Owner); "Epic"/"Story" only as a tracker value.
- Expand-only EF migrations through `CreateMigration`; old columns still written for one release.
- Saves are compare-and-set; 409 on a stale write (C11).
- A change to a query input asks first and refreshes only the units it moves (C10, `ConnectionFetchShapeChanged`).
- Every new view has a loading and a failure look (sketches above).
- The upgrade changes no unit's effective value; there is no most-common-value rule here (M25).
- #6540 and #6869 are done before S1 starts (M12).

### S1: Set the shared defaults once per level

- **job_id**: `job-config-admin-set-a-connection-setting-once`, `job-config-admin-see-which-owners-differ-from-the-connection`
- **Elevator pitch** — Before: the defaults are one box on the connection page, "Defaults for {Teams} and
  {Portfolios}", and a {Value stream} on level 3 has no place for them. After: Steve sets Parent sources and Estimation
  Field per level on Connection mapping; on the {Portfolio} level he also sets Dependency, Size Estimate and Feature
  Owner. Units follow their level, each unit's Settings tab says "Level default" or "Override". Decision enabled: he
  changes what every {Team} of a connection reads in one place, per level.
- **EF migration**: yes. A level-keyed default store per (connection, level, setting); DESIGN decides the shape. The
  connection's default columns stay written for one release.
- **Acceptance criteria**
  1. Connection mapping shows, under every level of a connection, Parent sources and Estimation Field; under level 2
     also Dependency, Size Estimate and Feature Owner (M25, M27). Level 3 and higher show no more than level 1.
  2. The defaults are edited there and no longer on the connection page.
  3. Upgrade is a plain re-key: today's {Team} default becomes level 1's, today's {Portfolio} default level 2's.
     Nobody switches between follow and own, and no unit's effective value changes (K3). No most-common-value rule.
  4. A unit's Settings tab shows "Level default: …" or "Override [...]" for each of these settings; switching to
     "Level default" makes that unit take the level value. Connection mapping shows no count and no list of own units (M23).
  5. A changed default that changes what units fetch asks first and refreshes only the units that follow it.
  6. A new unit created on a level follows every default of that level.
  7. A stale save answers "Someone changed this meanwhile …" and loses nothing typed.
- **Not in S1**: Closed Items Cutoff and its upgrade (follow-up Epic, M26); additional fields (S2); write-back (S3);
  the secret (S4).

### S2: Additional fields sit with the connection mapping

- **job_id**: `job-config-admin-set-a-connection-setting-once`
- **Elevator pitch** — Before: additional fields are defined on the connection page, away from the mapping that uses
  them. After: they are edited at the top of the connection's Connection mapping tab, still for every level. Decision
  enabled: Steve sees the fields and the settings that read them on one page. No per-level field yet (follow-up Epic).
- **EF migration**: no (the field definitions stay keyed by connection).
- **Acceptance criteria**
  1. Additional fields are added, edited and removed at the top of the connection's tab and no longer on the connection page.
  2. Every field behaves as before: fetched for every unit on the connection. Nothing a unit reads changes.
  3. A field in use by a default, a unit or a write-back mapping cannot be removed; the refusal names where it is used.
  4. A change that changes what units fetch asks first.

### S3: Write-back sits with the connection mapping (levels 1 and 2)

- **job_id**: `job-config-admin-set-a-connection-setting-once`
- **Elevator pitch** — Before: write-back mappings are on the connection page. After: they sit under the {Team} and
  {Portfolio} levels on Connection mapping, with the same content (Premium). Decision enabled: Steve sets what is written
  back next to the level it is written for. Levels 3 and higher get no write-back here (follow-up Epic).
- **EF migration**: no (`AppliesTo` stays Team or Portfolio).
- **Acceptance criteria**
  1. Write-back mappings are edited under their level (1 or 2) and no longer on the connection page.
  2. What is written back after the move is exactly what is written today.
  3. Premium as today; without Premium the block is read only. OAuth without write consent shows `WriteConsentAlert`.
  4. While a refresh reads the settings, the block is not editable and says so, as today.

### S4: The secret is asked on every connection save and validate

- **job_id**: `job-sysadmin-keep-a-stored-secret-on-its-host`
- **Elevator pitch** — Before: the stored secret is reused silently when a System Admin edits a connection, so an edited
  URL can send it to another host. After: save and validate need the secret entered again. Decision enabled: the
  customer's security review passes.
- **EF migration**: no.
- **Acceptance criteria**
  1. Saving or validating a connection without the secret entered again is refused, for every auth method with a typed
     secret; the stored secret is never filled in (M11).
  2. An OAuth connection needs a new sign-in when its URL changes; other edits, such as the name, save without one (M19).
  3. An API caller without the secret gets 400 "Enter the secret again to save this connection."
  4. Outside this Epic: hiding the tracker's own error text from the browser ("not now", M21) and an operator-set
     allowlist of tracker hosts, HTTPS only (later, M22).

### S5: A new connection starts with its tracker's types on every level (#6750)

- **job_id**: `job-config-admin-start-a-connection-with-types-that-exist`, `job-config-admin-say-item-types-once`
- **Elevator pitch** — Before: a new ServiceNow connection starts with "User Story, Bug", so no {Team} can be created
  from a board until a System Admin maps Incident. After: the wizard proposes Incident on the {Team} level and the admin
  adjusts each level before saving. Decision enabled: the first {Team} is created right after the connection.
- **EF migration**: no (the mapping table exists).
- **Acceptance criteria**
  1. Creating a ServiceNow connection proposes Incident on level 1; Jira proposes Story and Bug on level 1 and Epic on
     level 2; Azure DevOps User Story and Bug on level 1 and Feature on level 2; higher levels start empty. The list is
     fixed per tracker (M17). ServiceNow level 2 is not named in M17: DESIGN proposes it.
  2. Every level the organisation has gets a row, not only {Teams} and {Portfolios}.
  3. Types changed in the wizard are what Connection mapping shows after Save.
  4. Linear and CSV skip the step.
  5. A level that is mapped on no connection is marked "not set up yet" in the Levels table, with a link to its
     Connection mapping tab (M24). While the mapping is loading, or when it cannot be read, the table shows no such
     marker (sketch U5).

---

## Wave: DISCUSS / [REF] Proposed ADO Stories (NOT created; create after the maintainer's yes)

| # | Title (value, configurable terms) | Size | Depends on | EF migration |
|---|---|---|---|---|
| S1 | Set the shared defaults once per level (Parent sources and Estimation Field on every level; Dependency, Size Estimate and Feature Owner on level 2) | M (3–4 d) | #6540, #6869 | yes |
| S2 | Additional fields sit with the connection mapping, moved as they are | S (1–2 d) | S1 | no |
| S3 | Write-back sits with the connection mapping, levels 1 and 2, moved as it is (Premium) | S (1–2 d) | S2 | no |
| S4 | The secret is asked on every connection save and validate; OAuth needs a new sign-in when the URL changes | M (2–3 d) | S3 | no |
| S5 | A new connection starts with its tracker's types on every level, and a level mapped on no connection is marked "not set up yet" (existing Story #6750, re-scoped; marker M24) | M (2–3 d) | none (beside or after any Story) | no |

Each Story is one nwdes feature of at most 5 slices. Total 9–13 days.

---

## Wave: DISCUSS / [REF] Outcome KPIs

| KPI | Who | Does what | Target | Measured by | Baseline |
|---|---|---|---|---|---|
| K1 One place per level | config-admin | changes a shared default for one level of a connection | 1 edit on Connection mapping per level and setting; none on the connection page | maintainer walkthrough at S1 review on demo data | one box on the connection page, no level 3+ |
| K2 Who differs | config-admin | sees whether one unit follows its level or holds its own value | on that unit's Settings tab, as "Level default" or "Override" (no count on Connection mapping, M23) | walkthrough | label said "Connection default" |
| K3 No silent change | everyone | sees the same numbers after the upgrade | 0 units whose effective value changes | upgrade test on a copy of a real database (`Restore-DbBackup.ps1`) | – |
| K4 Secret stays | System Admin | saves or validates a connection | 0 saves or validates that use a stored secret | acceptance test; customer security review | today: stored secret filled in on every save |
| K5 New connection usable | new user | creates a first {Team} from a board right after the connection | without a visit to Connection mapping, on ServiceNow, Jira, ADO | E2E (the ServiceNow test drops its API work-around) | today: fails for ServiceNow (#6750) |
| K6 Use (Proposal) | config-admins | follow level defaults | share of units following, per setting | DEVOPS decides whether a usage-data event counts it | – |

Dropped with the cutoff (follow-up Epic): the "one edit for the cutoff of all units" KPI. Usage-data event: answered at
DEVOPS, not here.

---

## Wave: DISCUSS / [REF] Context map placement (ADR-270, ADR-271)

- **Contexts touched**: Organisation set-up (level defaults, catalogue, follow/own, additional fields and write-back's
  place in the mapping, the wizard's proposed types, the "not set up yet" marker); Tracker integration (the connection,
  its secret, the field definitions it fetches, the write-back definitions). Forecasting reads the write-back mapping
  from a new API place; no change of its behaviour (S3).
- **New terms (proposed for the glossary, Organisation set-up)**:
  - **Level default** — the value a setting has on one level of one connection; units follow it live. Replaces
    "Connection default" (ADR-241) in UI copy and glossary (M20).
  - **Own value** — a unit's value that differs on purpose; today's "Override" / `SettingSource.Own`.
  - **Shared setting** — a setting that has a level default (ADR-270 bucket 2).
  - **Setting catalogue** — which shared settings apply on which level, as a rule on the level's place (M27).
  - Glossary "Connection mapping" drift note: defaults, additional fields and write-back (levels 1-2) move from the
    connection page to the mapping with S1-S3; the "General field / level field" term is not introduced here
    (follow-up Epic).
- **Domain events**: reacts with the existing `ConnectionFetchShapeChanged` (published by Organisation set-up) for a
  level default or field that changes what units fetch. Proposal: no new event. DESIGN confirms.
- **UI surface (ADR-271)**: Organization → Connection mapping (Decision 4, step U3 completed by S1-S3); the unit's
  Settings tab keeps only own values (Decision 2) with the one follow/own control (Decision 3). The connection page in
  System becomes credentials and health (Decision 4). The Levels table (Organization) gains the marker (S5).
- **ADR-270/ARCHITECTURE.md §4 updates**: due in each Story that ships them (glossary rows above; "target only" mark
  on per-level defaults removed by S1).

---

## Wave: DISCUSS / [REF] DISCUSS checklist

### DISCUSS checklist

- **RBAC impact**: no new permission; level-default, field and write-back writes stay System Admin (as on the connection
  page and mapping today), reads stay open so unit pages can show "Level default", follow/own on a unit keeps today's
  unit-admin guard. Re-checked for the smaller scope: nothing moved to a lower role. See the RBAC table.
- **Lighthouse-Clients CLI / MCP**: no client command changes. The clients read only connection name and options
  (`lh worktracking list/get`) and cycle-time definitions from team settings; they do not read the defaults, additional
  fields or write-back. The client library exposes `updateWorkTrackingConnection`/`createWorkTrackingConnection`
  (no CLI or MCP caller): after S4 an update without the secret is refused, so its doc comment says so in a client
  patch at S4 finalize. The connection DTO keeps the default, field and write-back members for one release
  (expand-only), so no earlier client breaks at S1-S3. Re-checked: with the cutoff out, no cutoff field reaches a client.
- **Website marketing surface**: smaller scope, smaller claim. One line at the Epic end is optional: "your tracker
  secret never moves to another host" (S4). "Set a value once per level" is only true for the follow-up Epic's cutoff
  and fields; not claimed now. Assets: Connection mapping and connection-page screenshots under `docs/assets/settings/`
  change; keep file names (the website hot-links them from `@main`). Checked at finalize.
- **Context map**: see the section above (contexts, four proposed terms, `ConnectionFetchShapeChanged`, surfaces
  Organization → Connection mapping, the unit Settings tab and the Levels table; System → Connections shrinks).
- **Docs (at each Story's finalize)**: `docs/settings/connectionmapping.md`, `worktrackingsystems.md`,
  `organization.md`, `docs/teams/edit.md`, `docs/portfolios/edit.md`, `docs/concepts/worktrackingsystems/*.md`,
  `docs/dataprotection.md` (secret on every edit, S4).
- **Expensive tests in the area**: to be listed at DESIGN from the latest CI `test-timings-backend` artifact (connection
  save, unit settings save, mapping controller tests).

---

## Follow-up Epic (proposed)

**Title (proposal)**: *Set more settings once per level: fields, write-back and cutoff*

Per-level control of what this Epic only moves: a field only one level needs, forecasts written back on every level,
and further shared settings such as Closed Items Cutoff. Each unit follows its level's value until it holds its own.
Created after this Epic's DISCUSS is agreed (M26); the maintainer decides its size and order.

Future Stories (one line each, not sized):
- F1: Closed Items Cutoff once per level (cutoff on the unit follows the level; upgrade keeps the most common value as the level default, the oldest unit's value on a tie, 365 days for an empty level: M4, M15, M16).
- F2: Additional fields for one level on top of the general ones.
- F3: Write back forecasts on every level (Premium; `AppliesTo` becomes a level, 6455 design §13).
- F4: Further per-level settings the maintainer names later.

Open at creation: whether F2 comes before F3 (a write-back target is an additional field).

---

## Questions for the maintainer (DISCUSS)

**Answered by M13-M24 (end of this file), 2026-12-19. Kept for the record; the sections above already follow the
answers.**

**Q1. Order of the Stories.**
- **A (recommended): S1 cutoff + six + security, S2 wizard, S3 parent sources on 3+, S4 fields, S5 write-back.** As
  M3/M10; S5 last because its target can be a per-level field.
- B: S2 first (small, fixes a failing first-run on ServiceNow). New users gain sooner; Steve's pain waits.
- C: S5 before S4. Level-3 write-back sooner; level-3 targets can only be general fields at first.

**Q2. S1 is large (est. 5–7 days). Keep it one Story?**
- **A (recommended): one Story, one nwdes feature, up to 5 slices** (store + upgrade; cutoff; six re-keyed; who
  follows; secret). It ships what M2 and M11 put in the first step together.
- B: split into S1a (cutoff + six + upgrade) and S1b (secret on every save and validate), each shippable alone. Two
  smaller reviews; the security ask ships a few days later.

**Q3. Upgrade tie: two values equally common on a level (M4).**
- **A (recommended): the value of the oldest unit wins (lowest number).** Deterministic; nobody's value changes
  either way, only who "owns".
- B: Lighthouse's seeded default (365 days) wins if it is one of the tied values, else the oldest unit's.
- C: no default; every unit owns until a System Admin sets one. Safest; Steve clicks once more.

**Q4. A level with no units yet (or a new level): what is its Closed Items Cutoff default?**
- **A (recommended): 365 days, today's create value.** New units behave as today.
- B: copy the level below. Fits organisations with one policy; surprising for levels with other needs.

**Q5. Default types per tracker in the wizard (#6750): fixed list, or read from the tracker?**
- **A (recommended): fixed list per tracker for level 1 (ServiceNow Incident, Jira Story + Bug, ADO User Story +
  Bug), level 2 (Jira Epic, ADO Feature, ServiceNow per Q), higher levels empty to fill in.** Small, testable offline.
- B: read the tracker's types and propose by hierarchy. Closer to each instance; needs a live call in the wizard and
  a failure look.
- C: A now, B as a later Story.

**Q6. Parent sources on levels 3+: own Story (S3) or inside S1?**
- **A (recommended): own small Story right after the wizard.** Keeps S1 smaller; S1's store already allows it.
- B: inside S1, since re-keying "by level" makes level 3 nearly free. S1 grows by about a day.

**Q7. OAuth connections and "secret on every save and validate" (M11).**
- **A (recommended): an OAuth connection needs a new sign-in ("Reconnect") when its URL changes; other edits (name)
  save without one.** OAuth has no typed secret; forcing a sign-in on every rename is heavy.
- B: every save of an OAuth connection needs a new sign-in. Strictest; matches M11 word for word.

**Q8. Wording: "Connection default" becomes "Level default"?**
- **A (recommended): "Level default: …" on all unit pages and in docs.** Matches where it is edited now (M5).
- B: keep "Connection default". Fewer copy changes; less accurate once values differ per level.

**Q9. Security ask: no remote error text to the browser (decide, from the customer review 2026-12-03).**
- **A (recommended): its own small Story in this Epic, after S1: validate and fetch failures show Lighthouse's own
  sentence; the tracker's text goes to the log only.** Meets the review; loses a hint admins use to fix a token.
- B: keep the tracker's text but strip hosts and ids. Helpful; harder to prove safe.
- C: not now.

**Q10. Security ask: an optional allowlist of tracker hosts, HTTPS only (decide).**
- **A (recommended): not in this Epic; a Story under the security work, configured by the operator (environment), not
  in the UI.** Secret on every edit (M11) already closes the reported path.
- B: in this Epic, as a System setting. Covers a new connection to an unwanted host too; more UI and tests.
- C: HTTPS only, without an allowlist, in S1. Cheap; may break on-premise trackers over HTTP.

**Q11. Is "N follow · M own" data that needs the visualization skill?**
- **A (recommended): no, it is a settings summary, not a metric; no axis or chart.**
- B: yes; DESIGN applies the skill's checklist to it.

## Wave: DISCUSS / [REF] Maintainer answers (2026-12-19, DISCUSS questions)

- M13 (Q1): Story order **S1, S2, S3, S4, S5** as proposed.
- M14 (Q2): **S1 stays one Story** (one nwdes feature, up to 5 slices).
- M15 (Q3): upgrade tie: the **oldest unit's value** (lowest number) becomes the level default.
- M16 (Q4): a level with no units yet gets a Closed Items Cutoff default of **365 days**.
- M17 (Q5): the wizard (#6750) proposes a **fixed list of default types per tracker** (level 1: ServiceNow Incident, Jira Story + Bug, ADO User Story + Bug; level 2: Jira Epic, ADO Feature; higher levels empty).
- M18 (Q6): parent sources on levels 3 and higher are **their own Story (S3)**. S3 covers every follow/own setting the catalogue (M7) allows on levels 3 and higher, which today is parent sources only.
- M19 (Q7): an **OAuth connection needs a new sign-in when its URL changes**; other edits save without one.
- M20 (Q8): unit pages and docs say **"Level default"** instead of "Connection default".
- M21 (Q9): the tracker's own error text in the browser: **not now**.
- M22 (Q10): a tracker host allowlist (HTTPS only): **later**, as a Story under the security work, configured by the operator, not in the UI; not in this Epic.
- M23 (Q11 and follow-up): **no "N follow · M own" count on Connection mapping** ("if needed we add it later, but not planned"). This replaces the count part of M8; who differs shows on each unit's own Settings tab. The visualization question falls away.
- M24 (maintainer 2026-12-19): the "not set up yet" marker for a level mapped on no connection (2026-12-18) is part of S2. A newly added level is mapped on no connection, so its units find no items; the Levels table marks such a level as not set up yet and links to the Connection mapping tab for it.

## Wave: DISCUSS / [REF] Re-scope (maintainer 2026-12-19) — move what we have, smaller Epic

- M25: **This Epic moves what exists; new things go to a follow-up Epic.** Replaces the Story set of M13, M14, M18 and the S1 scope of M2, M9 and M11's "first step":
  - **S1 (M):** the shared defaults box ("Defaults for Teams and Portfolios" on the connection page) moves to Connection mapping, keyed by level. **Every level** gets Parent sources and Estimation Field; **level 2 additionally** gets Dependency, Size Estimate and Feature Owner fields. Units keep follow/own, shown as "Level default" (M20). The upgrade is a plain re-key of today's defaults: nobody switches between follow and own.
  - **S2 (S):** additional fields move to Connection mapping as they are, generic for every level.
  - **S3 (S-M):** write-back moves to Connection mapping as it is, levels 1 and 2 only.
  - **S4 (S):** the tracker secret is asked on every save and validate of a connection; OAuth re-sign-in on URL change (M11, M19). Cheap once S2 and S3 have left the connection page, so M11's accepted cost falls away.
  - **S5 (S):** #6750 wizard default types per tracker (M17) plus the "not set up yet" marker (M24).
- M26: **Follow-up Epic** (to create): additional fields per level, write-back on every level, more settings per level (Closed Items Cutoff, with the upgrade rules M4, M9, M15, M16 kept for it).
- M27: levels 3 and higher carry the same shared settings as level 1 (Parent sources, Estimation Field); only level 2 has more.

## Wave: DISCUSS / [REF] ADO Stories (created 2026-12-19, all New)

| ADO | Story | Title in ADO |
|---|---|---|
| #6923 | S1 | Shared defaults live on Connection mapping, by level |
| #6924 | S2 | Additional fields live on Connection mapping |
| #6925 | S3 | Write-back lives on Connection mapping |
| #6926 | S4 | Enter the tracker secret on every connection save and validate |
| #6750 | S5 | A new connection starts with its tracker's own default types (DISCUSS addendum: fixed types per tracker, "not set up yet" marker) |
| #6927 | Follow-up Epic | Per-level shared settings: additional fields, write-back and more settings by level (Related to 6349, no Stories yet) |

Open for DESIGN: the start values of levels 3+ (nothing changes for their units), whether the top level shows Parent sources, ServiceNow's level-2 default type, the S1-S4 order (proposed S1, S2, S3, S4; S5 independent).

- M28 (maintainer 2026-12-19, replaces "on every save and validate" of M11 for #6926 / S4): **the backend enforces it**: a save or validate that changes the connection's URL is refused unless the tracker secret is sent with it (OAuth: a new sign-in, M19). Edits that do not change the URL, such as an additional field, save without the secret. The UI will separate those edits anyway; the rule lives in the backend, not only in the UI.

---

## Wave: DESIGN / [REF] Design decisions (2026-12-21, AFK propose mode)

Full design: `design/design.md`. Draft ADRs: `design/adr-299-…`, `design/adr-300-…` (numbers 299 and 300 reserved).
Models: `design/models/level_default_rekey.qnt`, `design/models/secret_on_url_change.qnt`. Engineering choices were
taken as recommended (AFK); anything a user sees or that DISCUSS did not settle is a question below (DQ1–DQ5).

| Id | Decision | Follows |
|---|---|---|
| DS1 | The defaults live in a new table `ConnectionLevelDefaults`, one typed row per (connection, level id), carried by the connection as an owned collection; written only by `LevelDefaultsAdministrationService` and the upgrade seeder. Rejected: a key/value row per setting, typed columns on `ConnectionLevelMappings` (ADR-299). | M5, M8, M25 |
| DS2 | Which setting a level offers is one domain rule, `SharedSettingCatalogue`, asked by `LevelPosition`: Parent sources and Estimation on every level; Dependency, Size Estimate and Feature Owner field on the level right above the leaf. Tracker support (`SupportedConnectionDefaults`) stays a separate rule. | M25, M27, C6 |
| DS3 | Upgrade = plain re-key by a start-up seeder before requests: leaf level ← today's Team defaults; every existing upper level ← today's Portfolio Parent sources and Estimation; the level right above the leaf ← also the three field defaults. No unit row is written. A level added after the upgrade starts empty. (Open point "start values of levels 3+" decided: they start with what their units read today.) | M25 ("nobody switches"), M27, K3 |
| DS4 | A following unit reads its level's default; a setting its level does not offer reads as no value; an own value always wins. Consequence (found by the model): a level-3+ unit following the Portfolio Dependency/Size/Owner default reads none after the upgrade. Levels 3+ are unreleased, so no customer is affected → DQ1. | M27, M1 |
| DS5 | The top level shows Parent sources (open point decided). A two-level organisation's top level is level 2, whose Parent sources default exists and is used today; hiding it would remove a working setting. | M25 ("every level", "move what exists") |
| DS6 | New routes: `PUT connection-mappings/{c}/levels/{l}/defaults` (S1), `GET/PUT worktrackingsystemconnections/{id}/additional-fields` (S2), `…/write-back-mappings` (S3), `GET connection-mappings/proposals?tracker=` (S5); additive members on `GET connection-mappings/{c}` (`defaults`), `POST worktrackingsystemconnections` (`levelTypes`), `GET levels` (`mappedOn`). | M5, M25 |
| DS7 | `SettingSource.ConnectionDefault` keeps its name (enums go out as strings); only the UI says "Level default". | M20 |
| DS8 | Expand-only: the kind columns stay and are written for the leaf level and the level right above for one release; the connection DTO keeps `defaults`, `additionalFieldDefinitions`, `writeBackMappingDefinitions` for that release. | C12, project rule |
| DS9 | The level default shown on a unit's Settings tab comes in the unit settings answer, so the unit page has no separate loading or failure state for it (the DISCUSS sketch's "Could not read the level default" state does not exist). Every new block on the Connection mapping tab reuses `WidgetBody` and keyed TanStack queries (design §7). | CLAUDE.md loading/failure rule |
| DS10 | No new domain event. The level-default save and the fields save publish the existing `ConnectionFetchShapeChanged` for exactly the units whose fetch moved. The OAuth grant drop stays inside Tracker integration. | DISCUSS proposal, C10 |
| DS11 | The "default changed → find followers → publish refetch" knowledge is extracted from `ConnectionSaveService` into `FetchShapeWatch` (a `refactor` commit before S1.2), and used by both services. | semantic-duplicate check |
| DS12 | S4 rule: a save or validate of an existing connection whose address (Jira Url, Azure DevOps Url, ServiceNow Instance Url; none for Linear, CSV) differs after normalization is refused with 400 unless every secret option of its method is sent; an OAuth connection loses its grant on such a save; validate never fills a stored secret for a changed address. One pure rule, `CredentialReentry` (ADR-300). | M28, M19, M21 (no tracker text added) |
| DS13 | A reminder Story, one release after S3 ships, drops the kind columns and the three DTO members. | DS8 |
| DS14 | Write-back moves "as it is": the leaf level shows `AppliesTo = Team` mappings, the level right above shows `AppliesTo = Portfolio`; levels 3+ show no block, while their units still write back with the Portfolio mappings (unchanged, for #6927) → DQ4. | M25 S3, M26 |
| DS15 | S5: the fixed proposal list is backend domain (`ProposedItemTypes`, by tracker and level place); the create request carries the chosen types; the Levels table's marker reads `mappedOn` from the levels answer. | M17, M24 |
| DS16 | Order: S1, S2, S3, S4; S5 independent (open point decided as proposed). | M13 order kept by M25 |
| DS17 | Slices: S1 = S1.1 read per level (walking skeleton), S1.2 edit on Connection mapping, S1.3 off the connection page + "Level default"; S2 = S2.1; S3 = S3.1; S4 = S4.1 API rule, S4.2 OAuth, S4.3 connection page; S5 = S5.1 wizard, S5.2 marker. | M25, ≤5 slices per Story |
| DS18 | Improvement items: #6387 unrelated; #6380 unrelated, unless S4.2 must add a collaborator to `OAuthService` or `ConnectionHealthService`, in which case #6380's split for that class runs first. #6540, #6869 before (assumed results in design §1). | M12 |
| DS19 | Expensive tests: 17 host-starting classes listed with CI cost and a move-down plan (design §11); the costliest, `ConnectionFieldChange.Slice01FieldChangeUpdatesItsOwnersTest` (43.9 s), moves down inside S2.1. | CLAUDE.md |

**Patterns weighed**: value object `LevelDefaults` (chosen: one owner of a level's defaults and its validity); domain
catalogue/specification `SharedSettingCatalogue` (chosen: the one place for "where does a setting apply"); keep ADR-241's
explicit follow/own flag (chosen; dropping the flag rejected, against M1); typed table vs key/value vs JSON column (typed
chosen: fixed set, no second serialization); domain event for "defaults changed" (rejected: the existing
`ConnectionFetchShapeChanged` already carries the only fact a reader needs); start-up seeder vs SQL data migration (seeder
chosen: no second owner of the place rule); optimistic concurrency per row (chosen, as the mapping); compatibility shim
for one release (chosen, expand-only); strategy per tracker for the address (rejected: a lookup of the option name is
enough).

## Questions for the maintainer (DESIGN)

**DQ1. Units on level 3 and higher, and the three fields that exist only on level 2.**
- **Context**: Today every unit above the {Teams} reads the {Portfolio} defaults, also on level 3, for Dependency, Size
  Estimate and {Feature} Owner. After S1, only level 2 has these three (M27). A level-3 unit that follows them reads
  nothing. Levels 3+ are not released yet, so only demo and test data change.
- **Recommendation**: A — accept it.
- **Options**:
  - **A (recommended)**: a level-3+ unit reads no Dependency, Size Estimate or {Feature} Owner field unless it owns one.
    Consequence: matches M27 and DL33 (not shown on level 3+); the demo data's level-3 units may read fewer dependencies.
  - B: level 3+ keeps reading level 2's value for these three, hidden. Consequence: nothing changes now; a hidden link
    between two levels that nobody can see or edit.
  - C: give level 3+ these three settings too. Consequence: against M27; more to show and test.
- **Question**: Do you accept that level-3+ units stop reading the three level-2 fields?

**DQ2. ServiceNow on level 2 in the wizard.**
- **Context**: M17 names no ServiceNow type for level 2. ServiceNow has no stock type that Lighthouse reads as the parent
  of an Incident.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: level 2 starts empty for ServiceNow. Consequence: the admin adds a type on Connection mapping when
    they need {Portfolios}; nothing wrong is proposed.
  - B: propose "Problem". Consequence: a common ServiceNow record, but not a parent of Incident in Lighthouse.
  - C: propose "Epic" (Agile Development). Consequence: fits shops that use that plugin; wrong for incident-only shops.
- **Question**: Which type, if any, does the wizard propose on level 2 for ServiceNow?

**DQ3. What the connection page says when the secret is needed (S4).**
- **Context**: M28 replaces "the secret on every save and validate": the secret is needed only when the address changes.
  The DISCUSS sketch U4 still shows the old rule.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: the token field stays empty and optional. When the address is changed, Save and Validate are
    disabled until the token is typed, with "The address changed. Enter the token again." For OAuth, changing the address
    shows "Saving signs this connection out. Sign in again after saving." Consequence: no retyping for a rename.
  - B: always ask for the token on the connection page (UI stricter than the backend). Consequence: more typing; the
    backend rule is the same.
- **Question**: Is copy A what an admin sees?

**DQ4. Write-back under the level-2 block (S3).**
- **Context**: Units on level 3 and higher still write back with the level-2 mappings today (6455 DD27). S3 moves the
  editor "as it is" and shows it only under levels 1 and 2.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: one line under the level-2 block: "Also used by the levels above until per-level write-back
    comes." Consequence: true and visible; removed by #6927.
  - B: no line. Consequence: simpler; an admin may not know level-3 units write back too.
- **Question**: Do we show that line?

**DQ5. A new level's shared settings.**
- **Context**: S1 copies today's values to the levels that exist at the upgrade. A level added later has no units yet.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: a new level starts with no shared settings (the tracker's own parent, no estimation field).
    Consequence: matches "not set up yet" (M24); the admin sets them on Connection mapping.
  - B: a new level copies the level below. Consequence: fewer clicks; may copy a value that does not fit the new level.
- **Question**: Does a new level start empty?

## Wave: DESIGN / [REF] Maintainer answers (2026-12-21, DESIGN questions)

- M29 (DQ1): **accepted**: a unit on level 3 or higher reads no Dependency, Size Estimate or Feature Owner field unless it owns one (follows M27).
- M30 (DQ2): the wizard proposes **no type** on level 2 for ServiceNow.
- M31 (DQ3): connection page copy as proposed: the token field stays empty and optional; after an address change Save and Validate stay disabled until the token is typed, with "The address changed. Enter the token again."; OAuth: "Saving signs this connection out. Sign in again after saving."
- M32 (DQ4): **no line** under the level-2 write-back block about the levels above (DS14 otherwise unchanged).
- M33 (DQ5, not asked, taken as recommended in AFK mode): a level added later starts with no shared settings.
- M34 (maintainer 2026-12-21, replaces DS14's "units on levels 3+ still write back with the level-2 mappings"): **units on level 3 and higher write nothing back**, until the follow-up Epic #6927 brings write-back per level. Condition checked in the code: all write-back of upper units goes through one private method, `WriteBackTriggerService.ResolvePortfolioWriteBack` (both callers, `UpperUnitUpdater` and `ForecastUpdater`, end there), and the existing check `IsRightAboveTheLeaf` of the organization structure (already used by `UpperItemOutlooks`, `RemainingWorkRefresh`, `DefaultSizeGuessStore`) says whether a unit's level is the one right above the Teams. The guard is that one check in that one method. Delivered as its own slice S3.2 in Story S3 (#6925). Levels 3+ are not released, so no customer loses write-back.
## Wave: DEVOPS / [REF] Upgrade and usage data (2026-12-21)

Only S1 changes how Lighthouse is run: it adds the table `ConnectionLevelDefaults` and a start-up seeder (DS1, DS3).
S2 to S5 add no table, no service, no environment and no set-up step. No chart or workflow change is needed for this
Epic. Facts below were read in the code; nothing was run. AFK propose mode: the decisions are proposals until the
maintainer agrees; DVQ1 and DVQ2 are the open questions.

### The upgrade (S1)

| # | Found | Decided |
|---|---|---|
| DV1 | Lighthouse has **two** database providers, SQLite and PostgreSQL (`Data/DatabaseConfigurator.cs:27-29, 47-74`); there is no third. The Helm chart is PostgreSQL only (`chart/templates/configmap.yaml:10`). SQLite runs in Docker, a plain install and the Standalone desktop app, always as one process. `Create-Migration.ps1` builds the migration for both (`:70-94`). CI starts the app on each provider (`ci_verifysqlite.yml`, `ci_verifypostgres.yml`). | One expand-only migration per provider that only creates the table (DS8). Nothing is dropped or renamed. No CI change. |
| DV2 | The migration and every seeder run before the web server starts (`Program.cs:116`, `Program.cs:1476-1489`), so no health check answers meanwhile. Kubernetes allows 30 minutes to start since 6455 DO1 (`chart/templates/deployment-api.yaml:96-101`: 360 tries, 5 seconds apart). This Epic creates one empty table and writes one row per connection and level: tens of rows. | No material risk. No chart change. |
| DV3 | **The seeder runs on every start, not once.** `SeedDatabase` runs at each start (`Program.cs:1488`) and again after every restore or clear of the database (`Platform/DatabaseManagement/DatabaseManagementService.cs:135, 215, 244-256`). Design §2.5 says the seeder "inserts only missing rows". A level added after the upgrade has no row, so the next restart fills it with today's Portfolio values. That breaks M33 and DS3 ("a level added later starts empty"). It also contradicts design §14 ("the seeder runs at the upgrade only"). | **Design finding for the solution architect, to fix in S1.1:** the seeder fills a connection only when that connection has no level row yet. It then writes a row for **every** level that exists, also when all its values are empty. The row itself then shows that the connection was filled. A connection made after the upgrade has empty old default columns, so filling it later writes empty rows, which changes nothing. The seeder is registered after `OrganisationStructureMigrator` (`Modules/OrganisationSetup/OrganisationSetupModule.cs:63-64`), because it needs the levels. |
| DV4 | **Two replicas.** The chart allows `replicaCount > 1` when Redis is set (`chart/templates/_helpers.tpl:235-238`). With `Recreate` (`deployment-api.yaml:17-18`) all new pods start together. Only the migration runs under the PostgreSQL advisory lock (`DatabaseConfigurator.cs:103-106, 112-140`). The seeders run outside it (`:150-161`). Two pods can insert the same row (primary key `ConnectionId, LevelKey`). One insert fails, that pod's start fails, Kubernetes starts it again, and the second start finds the rows and writes nothing. The data stays correct. The seeders that exist today have the same race. | Accept: it heals itself with one restart. No code. See DVQ1 for the alternative. |
| DV5 | **Going back one release.** This Epic ships in the same release as Epic 6455 (joint finalize). The previous release, v26.11.28.7, is older than 6455. Going back to it needs the backup restored anyway (6455 DO3). DS8 (the old default columns are still written for the leaf level and the level right above) therefore protects only builds of `main` between slices: the `dev-latest` image (`.github/workflows/ci_docker.yml:67`) and the demo environment. An edit made on the older build is not carried into the new table (design §2.5 point 5, accepted). Restoring an older backup into the new release works: the restore migrates and runs the seeders again (`DatabaseManagementService.cs:244-256`), and DV3's rule still fills a connection that has no rows. | Documentation only, at the joint finalize: the 6455 text "go back, then restore the backup at once" also covers this Epic. The reminder Story (DS13) that drops the old columns says the same in its release note, because going back past it needs a restore. |
| DV6 | K3 ("no unit's value changes") has the in-process SQLite test of design §2.5 point 6 and a manual check. | S1.1 runs the manual check like 6455 DL1: the curated dev backup (`Restore-DbBackup.ps1`), copied out of the checkout, migrated on SQLite and on the shared PostgreSQL, timed, and each unit's fetch compared before and after. How to tell it worked after an upgrade: `/health/ready` answers, and Connection mapping shows each level with the values the connection page showed before. Lighthouse has no central monitoring of installations. |
| DV7 | S4 changes an API answer: a save or validate that changes the address without the secret gets 400 (DS12). The `lh` client passes the payload through (`lighthouse-clients/packages/client/src/index.ts:2370-2382`), so the 400 reaches its user as it is. | No platform change. The doc-comment patch of design §8 covers the client. S2, S3 and S5 bring no platform change. |

### Usage data

| # | Story | Decided |
|---|---|---|
| DV8 | S1 | **New event `LevelDefaultsSaved` = 37, name-only, sent in S1.2.** The browser sends it after the server accepted a save of a level's shared settings on Connection mapping (204). Not sent on a 400 or a 409, and not for the old connection `PUT` with `defaults` during the release that still accepts it. It carries nothing: not which connection, not which level, not which setting, not the value. It shows that admins set the shared defaults in their new place (K1). 37 is the next free number (`Models/UsageData/UsageDataEventName.cs`: `LevelAdded = 36` is the last); checked on `main` and every live worktree on 2026-12-21. S1.2 adds the row to `docs/settings/usagedata.md` and updates the "other thirty-six events" counts in the field table (7 places). |
| DV9 | S1 | **The existing `ParentSourcesSavedWithSeveralEntries` (25) moves with the box.** Today the connection page sends it when a connection default gets several parent sources (`Lighthouse.Frontend/src/pages/Connections/Edit/EditConnection.tsx:147-156`). S1.2 sends it from the level-defaults save on the same terms. S1.3 removes the call from the connection page together with the box. The docs row ("a Team, a Portfolio or a connection default", `usagedata.md:70`) says "a level default" from S1.3. Otherwise the count drops without anyone noticing. |
| DV10 | S1 | K6 ("share of units following, per setting") is **N/A as usage data**: a share is a count of units, and usage data never carries counts or ids. A unit's Settings tab shows who differs (K2). |
| DV11 | S2 | **No new event; `WorkTrackingSystemFieldsChanged` (19) moves with the fields.** S2.1 sends it from the new additional-fields save after the question about updates was answered, with `Now` or `Later` as today. The call in `EditConnection.tsx:138-145` goes when the fields leave the connection page. The docs row (`usagedata.md:65`) names the new place. |
| DV12 | S3 | N/A, because write-back moves as it is and no event counts write-back today. Counting an existing Premium feature is a new question, not part of this Epic. |
| DV13 | S4 | N/A, because the refusal is a safeguard, not a use. A refused save is never reported. K4 is measured by acceptance tests and the security review. |
| DV14 | S5 | N/A, because `WorkTrackingSystemConnected` (7, with the tracker kind) is already sent when a connection is set up (`EditConnection.tsx:118-126`), and `TeamCreated` (2) counts the first Team. A property "proposed types kept or changed" was rejected: K5 is measured by the E2E test. The "not set up yet" marker is a hint, not a use. |

## Questions for the maintainer (DEVOPS)

**DVQ1. Two pods fill the new table at the same time.**
- **Context**: With two or more replicas, all pods start together after an upgrade. The migration waits for a database
  lock, but the seeders do not. Two pods can write the same row; one start then fails, and Kubernetes starts it again.
  The data stays correct. The seeders we have today have the same race. Only installations with Redis and more than one
  replica can see it.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: accept. Consequence: no code; one pod may restart once after this upgrade, with an error in its log.
  - B: run all seeders under the same PostgreSQL lock as the migration. Consequence: about five lines in
    `DatabaseConfigurator`, outside this Epic's scope; it also removes the race for the seeders we have today.
- **Question**: Do we accept the one restart?

**DVQ2. Count the new place of the shared settings.**
- **Context**: Today no event counts a save of the connection defaults, only a parent-source list with several entries.
  After S1 the defaults are set per level on Connection mapping.
- **Recommendation**: A.
- **Options**:
  - **A (recommended)**: new name-only event `LevelDefaultsSaved` = 37, sent in S1.2 (DV8). Consequence: we see whether
    admins use the new place; one more row in the usage-data page.
  - B: like A, plus the level's place as a plain number (as `LevelAdded`). Consequence: we see whether levels 3 and up
    get their own defaults; a second exception to "closed list, never a count".
  - C: no new event. Consequence: only event 25 (moved, DV9) tells us anything about the new place.
- **Question**: Which one?

**Host ruling on DV3 (2026-12-21), amends DS3; the S1 design step confirms it before S1.1:** the seeder fills a connection only when that connection has **no** level-defaults row yet, and then writes a row for **every** existing level, an empty one included. A level added later therefore never gets Portfolio values on a restart (M33 holds). A connection created after the upgrade gets its rows when it is saved. The seeder is registered after `OrganisationStructureMigrator`, because it needs the levels.

**Maintainer answers (2026-12-21, DEVOPS questions):**
- M35 (DVQ1): **accept** the one-time pod restart when several replicas start together; no code.
- M36 (DVQ2): **no new event** for a level-defaults save; DV8 falls away (`LevelDefaultsSaved` = 37 is not added). The moved events stay: 25 `ParentSourcesSavedWithSeveralEntries` moves to the level-defaults save in S1.2 (DV9), 19 `WorkTrackingSystemFieldsChanged` moves to the additional-fields save in S2.1 (DV11).

## Wave: DELIVER / [REF] Maintainer answers (2026-12-22)

- M48 (#6924): each add, edit and delete of an additional field on Connection mapping **saves at once**; there is no block Save button. A change that moves what units fetch still asks first, and a field in use is still refused. Deleting an unused field is one click with no undo (accepted).
- M49 (#6924, #6925, #6926): the EXAMINE observations that only a rendered browser can show (the blocks themselves, the update question, the loading and failure looks) are **waived**; component tests cover them. Everything a public command can show is still examined.

- M50 (#6925, amends sketch U3 and S3 acceptance criterion 4): **no lock** on the write-back block while a background refresh runs. No such lock exists on today's connection page. A save during a refresh applies from the next write-back; the block is disabled only while it reloads its own data.
- M51 (#6925, narrows M34): "writes nothing back" on level 3 and higher means the write-back mappings. **Publishing a Delivery's forecast to its release is unchanged**; it is switched on per Delivery.

- M52 (rights on level 3 and higher, before the release): an item's children the reader may not open are **left out of the list and counted** ("3 more items you can't open"); progress still counts all children. Also fixed before the release: names of Teams the reader may not read in the answer to a settings save, names of other units in metrics and Delivery previews, and names of Teams in the "Cannot forecast" reasons. **Left as they are:** connection names in the levels overview, and refresh status and Delivery existence by number.

- M53 (rights fix of M52): the CLI and MCP clients are **not** a constraint; they will be removed or reworked soon.

- Reading of DS12 for #6926 (host, follows M28 and sketch U4, not a new maintainer decision): on an OAuth connection an address change needs a new sign-in and **no typed secret**. The OAuth client secret goes only to the identity provider, never to the tracker address, so "every secret of its sign-in method" means every secret sent to the tracker.

- M54 (#6950): a forecast reason of which the reader may read only some Teams says how many more there are: **"No throughput history for Atlas and 2 more Teams."**
- M55 (#6950): the **Team work items** in the children dialog stay as released: not filtered by readable Team. Filtering would leave the dialog empty for most people whose role is on the Portfolio only.
- M56 (#6950, 2026-12-22): the Team's metrics "Features Worked On" and "Feature Size" leave out the Features the reader may not open and count them. The Team's totals stay as they are.
- M57 (2026-12-22): a limited API key of an emergency System Admin has full rights today; that is Bug #6951, for the release after this one.
- M58 (#6950, 2026-12-22): sketches approved. "Features Worked On" keeps its total and its View data list ends with "2 more Features you can't open". The Feature Size chart draws no dot for a hidden Feature, keeps its percentile lines over all of them, and shows the same line below the chart and at the end of its View data list. The word follows the terminology; with nothing hidden everything looks as before.
- M59 (#6950, 2026-12-22): the item picker of the Team's Forecasts tab leaves out Features the reader may not open, without a count line.
- M60 (#6950, 2026-12-22): the status colour of the Feature Size chart judges only the Features the reader may open.
- M61 (2026-12-22): "Features Worked On" showing 0 when its data could not be loaded stays as it is; no Bug.
- M62 (#6924, 2026-12-22, after trying the level defaults): on the Connection mapping tab each level sits in its own outlined box and the level's name is its only heading. "Level defaults" becomes a small grey section label that says **"Defaults"**. Later sections of a level (write-back in #6925, additional fields per level after this Epic) use the same label style in the same box.
- M63 (2026-12-22): "Copy mapping from…" keeps copying the types only, and its dialog stays as it is, without a line about it. Copying defaults, write-back and fields per level is noted on the follow-up Epic #6927.
- M64 (#6925, 2026-12-22): without Premium, write-back mappings left over from a Premium time can be deleted, but not added or changed.
- M65 (#6926, 2026-12-22): restoring a backup whose connection address was edited by hand is accepted and not part of this Story; a later Story adds an integrity check for backups that rules it out.
- M66 (#6926, 2026-12-22): an OAuth sign-in that was started before an address change and completes after it counts as the new sign-in. Accepted.
- M67 (#6925, 2026-12-22): the wording of the block matches its button: the dialog is titled "Add write-back" / "Edit write-back", the empty text reads "No write-back configured.", and the hint, the tooltip and the save error say "write-back" too. The written docs drop "Data Sync Mappings" at the finalize.
- M68 (#6926, 2026-12-22): the rule covers every secret typed into a connection, whatever the tracker calls it. The text after an address change names the field as the page shows it, for example "The address changed. Enter the Password again." for ServiceNow and "The address changed. Enter the API Token again." for Jira, on the page and in the answer to a check. This replaces "Enter the token again." in M31 and M41.
- M69 (#6926 S3, 2026-12-22): on the connection page the link "Mapping and level defaults: Organization › Connection
  mapping ›" stands below all the options, as the last thing before the buttons, no longer between Authentication and Options.
- M70 (finalize, 2026-12-22): the question before an update of the followers stays as built: no number of units, buttons
  "Cancel / Save only / Save and update", and none for Estimation. Replaces that part of sketch U1 (M37).

## Wave: DELIVER / [REF] Sketch walk-through with the maintainer (2026-12-21)

- M37 (U1): sketch U1 approved as shown (levels top-down, Parent sources on the top level too, DS5). The block under each level is headed **"Level defaults"**, not "Shared settings", matching "Level default: …" on unit pages.
- M38: improvement Story **#6869 removed** (set to Removed in ADO): its checks already live in the shared helpers `TeamSettingsChecks`, `PortfolioSettingsChecks`, `RuleSetValidation` and `ThroughputHistoryValidator` (`API/Helpers/`), which all four save routes call; a further move would add a service and remove no code. It is no longer a prerequisite of S1 (amends M12). ADR-291 rows 8 and 10 get the current place and this reason.
- M39 (U2): sketch U2 approved as shown: the additional fields block sits **on top** of the connection's tab, above the levels (the maintainer first said below, then went back to on top).
- M40 (U3): sketch U3 approved as shown: write-back as today under the Team and Portfolio levels, after their Level defaults; no block on level 3 and higher (M34).
- M41 (U4): sketch U4 approved as shown: the token is asked only after an address change, Save and Validate stay disabled until it is typed (M31 copy); OAuth shows the sign-out note; the page links "Mapping and level defaults: Organization › Connection mapping ›"; a caller that skips the UI gets 400 "Enter the secret again to save this connection."
- M42 (U5): sketch U5 approved as shown: the wizard step "Item types per level" with the fixed proposals (levels 3 and higher start empty), and the "not set up yet · Set up in Connection mapping ›" marker in a "Mapped" column of the Levels table.
- M43: rigor per Story: S1 and S4 **thorough** (opus for crafter, acceptance designer and architect; sonnet for reviewers and the examiner); S2, S3 and S5 **standard** (sonnet; haiku).
- M44 (maintainer 2026-12-21): the DS13 reminder (drop the old default columns and the three old connection DTO members one release after S3) is **merged into Story #6937** (the 6455 clean-up), not a Story of its own. Both Epics ship in one release (DV5), so the timing matches.
- M45 (maintainer 2026-12-21, S5 #6750): for ServiceNow the wizard step shows **only the Team (leaf) row**, not a row per level: ServiceNow can hold types only on the leaf level. Departure from sketch U5 confirmed.
- M46 (maintainer 2026-12-21, S5 #6750): the EXAMINE observation gaps (wizard rows, Linear and CSV skip, loading and failure looks, the Levels marker, the starting-types write probe) are **waived**; the Vitest and backend oracles cover them.
- M47 (maintainer 2026-12-21): **focus** — S1 (#6923) paused after S1.1 so S5 (#6750) finishes and merges first; S1 then resumes in its lane; S2–S4 run one after the other on main.

## Test move-down (story-6923)

Host-starting classes of design section 11 whose subject this Story changed. One cheap move was made: the
field-in-use rows went to the port as `Acceptance.LevelDefaults.AFieldInUseCannotBeRemovedTest` (5 rows on
`IConnectionSaveService` over the SQLite harness: a Team's own list and the Teams' default, each with the field
first and second, and a Team that starts using the field after the save was opened). No class left
`HostUsersStillToMove`: every class keeps rows that need the host, listed below. Time saved on CI: not measured.

| Class (under `API.Integration.`) | Outcome | Reason |
|---|---|---|
| `ConnectionFieldChange.Slice01FieldChangeUpdatesItsOwnersTest` | stays | Its rows read the Task Manager, the order Teams before Portfolios and the re-download after a failed update; no port harness runs a unit refresh, and the fetch-shape rule itself is pinned at the port by `LevelDefaultsEditTest`. |
| `ConnectionFieldChange.Slice01SavesThatStartNothingTest` | stays | Its refusals (licence, write-back mapping, stale copy) are decided in the controller, the lookup row is a GET, and the "next scheduled update downloads everything" row needs the refresh; moving only the no-update rows would not take the line off. |
| `OrderedParentSources.ConnectionParentSourcesScenarios` | partly moved, stays | The field-in-use row (4 placements) moved to the port and was deleted here; the other 6 rows pin the old connection members an older client still sends (absent against null, old number is the first field) and what the stand-in tracker is asked to read after a refresh. |
| `OrderedParentSources.ParentSourcesRefreshScenarios` | stays | It is about how a refresh places Work Items by the list and reports entries that match nothing; that needs the refresh over the stand-in tracker, and this Story only changed where the list comes from. |
| `ConfigureOncePerConnection.Slice01/02/03/04` (named dependency links) | stays | Their subject is the refresh reading a named Jira link or Azure DevOps relation; this Story only changed where the dependency field default is read, and no port harness runs a refresh. |
| `ConfigureOncePerConnection.Slice05aTeamsParentOverrideDefaultScenarios` | stays | Wire rows (403 without connection rights, the Team admin's view, 400 code for an unsupported default, 409 for a stale copy) plus one save-then-update flow. |
| `ConfigureOncePerConnection.Slice05bReferencedFieldsAndOlderPayloadsScenarios` | partly moved, stays | The row "a Team that starts using the field while the removal is being saved" moved to the port (its gap decorator in the base class was removed); the approved 409 message and code, the stale-copy ordering in the controller and the Team-settings refusal stay on the host. |
| `ConfigureOncePerConnection.Slice06DefaultChangeUpdatesTheFollowersScenarios` | stays | Save and update through the old connection members kept for one release: followers in the Task Manager, full download, approved log entry. The port counterpart for the new route is `LevelDefaultsEditTest`; these go when the old members are removed. |
| `ConfigureOncePerConnection.Slice08PortfoliosParentOverrideDefaultScenarios` | stays | Same as Slice06, for the Portfolios: needs the refresh and the log entry of the old save path. |
| `ConfigureOncePerConnection.Slice10PortfoliosSizeEstimateFieldDefaultScenarios` | stays | A Feature's size after a refresh that reads the default field; needs the refresh pipeline, which has no port harness. |
| `ConfigureOncePerConnection.Slice11PortfoliosFeatureOwnerFieldDefaultScenarios` | stays | A Feature's owning Team after a refresh that reads the default field, CSV included; same reason as Slice10. |
| `ConfigureOncePerConnection.Slice12EstimationDefaultScenarios` | stays | Both rows are wire rows: a Team admin without connection rights reads the default, and an unknown source number is refused with a 400 code. |
| `Dependencies.Slice04DependencySettingsTest` | stays | Its subject is a Portfolio setting its dependencies aside and the verdicts that follow, which this Story did not change; its one named-field row rides the refresh. |
