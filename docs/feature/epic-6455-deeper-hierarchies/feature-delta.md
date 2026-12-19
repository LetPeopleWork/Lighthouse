<!-- markdownlint-disable MD024 -->
# Feature Delta — epic-6455-deeper-hierarchies

**Epic**: ADO #6455 "Deeper hierarchies: portfolio items that are not direct parents of the team's items".
Supersedes #5806 and #6119 (both set to Removed on 2026-10-30).
**Waves present**: DISCOVER (2026-10-30), DIVERGE (2026-10-30; `recommendation.md`, `diverge/`), DISCUSS (started 2026-11-02, scope and split only so far).
**Density**: lean (Tier-1 [REF] sections only). Decisions in `discover/wave-decisions.md`.
**Anonymisation**: customers are "Customer A" and "Customer B". No company, person or host names appear in
this workspace. Tracker type names (Story, Epic, Change, Project, Program, Feature, Business Epic) are the
customers' literal Jira issue types and are written as such; Lighthouse concepts use the default terms
(Feature, Work Item, Team, Portfolio, Delivery).

---

## Wave: DISCOVER / [REF] Evidence

| # | Source | Date | Kind | What happened (past behaviour) |
|---|---|---|---|---|
| E1 | Customer A, call with the maintainer, summarised in ADO #6455 | 2026-10-30 | Observed attempt (second-hand, maintainer's summary) | Jira Cloud. Hierarchy bottom-up: Story ← Epic ← Change ← Project ← (optional) Program. They configured Change as the Portfolio's Feature type and skipped Epics. Stories link to Epics, not Changes, so no Change has child Work Items. The forecasts were not usable, and they stopped. No workaround in use: blocked. |
| E2 | Customer A, maintainer follow-up answers | 2026-10-30 | Stated need (multi-select) | Wants answered at Change/Project level: when a Change will land; Change-level flow metrics (cycle time, throughput, WIP); a Project/Program roll-up. Did not select "an Epic-level view too". |
| E3 | Customer B, Slack message to the maintainer with a screenshot | 2026-10-23 | Observed warning in a real instance (screenshot; "struggling" is the maintainer's word) | Jira. Hierarchy top-down: Business Epic → Feature (SAFe) → Epic → Story. A Business Epic, configured as a Lighthouse Feature, shows the warning "No child Work Items were found for this Feature" (`Lighthouse.Frontend/src/utils/features/featureWarningSentences.ts:36`). Struggling with it; no workaround reported. |
| E4 | Maintainer, from other customers | 2026-10-30 | Maintainer-reported, unnamed | "Seen it before": more cases of shape (a) below. Count and names unknown. |
| E5 | Maintainer, from other customers | 2026-10-30 | Maintainer-reported, unnamed | Shape (b): Epics map cleanly onto Lighthouse Features (value streams as Portfolios), but the level above (Flight Level III: initiatives, strategy) is missing. Count and names unknown. |
| E6 | Code (this wave's inventory, below) | 2026-10-30 | Structural certainty | The failure in E1 and E3 is deterministic: a Feature only receives Work Items whose own parent reference equals the Feature's id (`WorkItemService.cs:703`). Any hierarchy where the forecast level is two or more steps above the Team's items produces it. |

Grading: E1 and E3 are past behaviour (a real configuration, a real result, a real stop). E2 is stated
preference from a customer who has already acted, so moderately strong. E4 and E5 are hearsay until named.
E6 converts "does this failure exist?" from a question into a fact; what remains uncertain is **how many**
customers have the shape and **what they need instead**.

---

## Wave: DISCOVER / [REF] Persona IDs

SSOT ids in `docs/product/personas/`. No new persona.

| Persona | Role here |
|---|---|
| `config-admin` | **Primary for shape (a).** Sets up the Portfolio, picks the Feature type and the Parent Override Field, and is the one who "skips a level without noticing". Customer A's contact acted in this role. |
| `delivery-forecaster` | **Primary consumer for shape (a).** Wants "when will this Change / Business Epic land" and flow metrics at that level. |
| `delivery-lead-rte` | **Primary for shape (b)**, carried from Epic 5806: needs the strategic level above correctly mapped Features. Also the likely reader of a Project/Program roll-up (E2). |
| `forecasting-prospect` | Customer A is a prospect: the failure happens during onboarding, so the cost of the problem is a lost evaluation. |

---

## Wave: DISCOVER / [REF] Opportunity statement

Two related but distinct problem shapes. They are kept apart on purpose: one solution may serve both, but
that is a DIVERGE question, not an assumption.

**Shape (a): the forecast level is two or more steps above the Team's Work Items.**
> When the level my organisation plans and promises at (a Change, a Business Epic) sits two or more steps
> above the items my Teams work on, Lighthouse finds no Work Items under it and forecasts it from a default
> size, so I cannot tell when it will land and I stop using Lighthouse.

In the customers' words: "Lighthouse finds no team items under the Changes, and none of the forecasts are
usable" (E1); "No child Work Items were found for this Feature" on their top-level item (E3).

**Shape (b): the level above a correctly mapped Feature is missing.**
> When my Features and Portfolios map cleanly (Epics as Features, value streams as Portfolios), I still have
> no view of the strategic level above them, so I answer "when does this initiative land" by hand.

This is the Epic 5806 problem, now maintainer-reported from customers (E5), not only the maintainer's own idea.

**The frame around both (maintainer, 2026-10-30).** The aim is flexibility in modelling, not a fix for one
customer's hierarchy. The underlying opportunity is:
> When my organisation's structure does not match Lighthouse's fixed Work Item → Feature shape, I want to
> describe my own levels on Lighthouse's concepts (what a level is, what it rolls up, what it can answer), so
> forecasts, flow metrics and roll-ups appear at the levels we actually plan and promise at.

Customer A, Customer B, SAFe, OKR-style setups and today's two-level setup are the test cases (see
"Structures that must be expressible"). Only Customers A and B are customer evidence; SAFe and OKR are
framework knowledge and the maintainer's direction.

### Provisional Opportunity Solution Tree (scores are low-confidence: 2 customers plus maintainer reports)

Score = Importance + max(0, Importance − Satisfaction), each 1-10.

```
Desired outcome: a Portfolio configured at the level an organisation promises at gives usable forecasts
  |
  +-- (a) O1 Know when a top-level item (Change, Business Epic) lands, from Work Items 2+ steps below  [I9 S1 = 17]
  +-- (a) O2 Notice during setup that a level is being skipped, before forecasts go wrong             [I8 S2 = 14]
  +-- (a) O3 Roll up one level further (Project, Program)                                             [I6 S1 = 11]
  +-- (a) O4 Team Feature WIP that counts the level the Portfolio forecasts                           [I6 S2 = 10]
  +-- (a) O5 Flow metrics (cycle time, throughput) at the top-level item                              [I6 S6 =  6]
  +-- (a) O6 Still see the intermediate level (Epics) as its own row                                  [I3 S3 =  3]
  |
  +-- (b) O7 See the strategic level (initiatives) above correctly mapped Features, with when it lands [I7 S2 = 12]
```

Notes on the scores:
- O1 satisfaction 1: today's answer is a default-size guess (`WorkItemService.cs:742-754`), shown with a warning.
- O2 satisfaction 2: the warning exists per Feature (E3), but nothing at setup time says why, and Customer A stopped.
- O5 satisfaction 6: Portfolio cycle time and throughput are computed from the Features' **own** tracker
  states (`PortfolioMetricsService.cs:276`), so they already work at Change level once Change is the Feature
  type. Depth does not break them. Not verified with Customer A, who stopped before looking.
- O6 importance 3: Customer A did not ask for it (E2). Weak signal, one customer.
- O3 and O7 overlap: a Project/Program roll-up (shape a) and an initiative view (shape b) are both "a level
  above the forecast level". DIVERGE must decide whether they are one opportunity.

---

## Wave: DISCOVER / [REF] Current-State Hierarchy Inventory

Read from the worktree on 2026-10-30 (HEAD `f9521a42f`).

### How a Feature gets its Work Items (all connectors)

| # | Finding | Citation |
|---|---|---|
| H1 | Every Work Item and Feature carries exactly **one** `ParentReferenceId` string. No ancestor chain is stored. | `Lighthouse.Backend/Lighthouse.Backend/Models/WorkItemBase.cs:24` |
| H2 | The roll-up is an **exact match on the direct parent**, not a query: for each Portfolio Feature, Lighthouse takes every stored Work Item whose `ParentReferenceId == feature.ReferenceId`, groups by Team, and counts remaining and total. It is not scoped by connection or Team. | `Services/Implementation/WorkItems/WorkItemService.cs:696-724` (match at `:703`) |
| H3 | A Feature with no matched Work Items that is not Done is **extrapolated** with the Portfolio's default size (fixed or percentile) and assigned to the owning Team, Feature-owner Teams, or all involved Teams, and flagged `IsUsingDefaultFeatureSize`. So forecasts are not empty: they are guesses. The UI says "No child Work Items were found for this Feature…". | `Models/Portfolio.cs:190-193`, `WorkItemService.cs:726-755`, `:819-830`; `Lighthouse.Frontend/src/utils/features/featureWarningSentences.ts:36` |
| H4 | Team Work Items and Portfolio Features are fetched **independently** (Team query, Portfolio query). Nothing fetches the level in between. The only other level fetched is the Feature's own parent, stored as a Feature row flagged `IsParentFeature` (one level above the Feature, display only). | `WorkItemService.cs:1302-1329` |
| H5 | The parent source rule is one pure selector shared by connectors: either the tracker's own parent, or whatever the Team's/Portfolio's **Parent Override Field** names (a field, or on Jira a link type). It replaces the parent; it never walks further. | `Services/Implementation/Parents/ParentSourceSelector.cs:33-83`; `ARCHITECTURE.md:63` |

### Per connector

| Connector | Team Work Item → Feature | Feature → its parent | Can it reach two levels up today? |
|---|---|---|---|
| **Jira** (Cloud and DC) | `issue.ParentKey` (`JiraWorkTrackingConnector.cs:1783`), replaced by the Parent Override Field when set: a field value, or the key at the other end of a named issue-link type (`:1811-1840`). DC may read a named parent field (`:1868-1897`). | Same mechanism on the Portfolio. | **No.** Only if the tracker itself carries the grandparent key in a field on each Story (e.g. kept by a Jira automation) and the Team's Parent Override Field names it. That is tracker-side work, undocumented as a pattern. |
| **Azure DevOps** | The Parent Override Field's value when non-empty, else the native Hierarchy-Reverse parent link read from relations (`AzureDevOpsWorkTrackingConnector.cs:136-153`, `:1384-1418`, `:1516-1527`). | Same (`:672-694`). | **No.** Same tracker-side field workaround only. A relation type named as Parent Override reads nothing (`docs/concepts/worktrackingsystems/azuredevops.md:222`). |
| **Linear** | The issue's project. If the issue has no project, Lighthouse **walks up the sub-issue chain** until an ancestor issue has one (`LinearWorkTrackingConnector.cs:389-421`, used at `:342-367`). | The project's first initiative (`:423-438`); initiatives fetched as parent rows (`:164-200`). Parent Override is not read. | **Partly, and only below the Feature.** The sub-issue walk is the one place in Lighthouse that already "looks through" intermediate items. The Feature level is fixed to Linear Projects, so an initiative cannot be the forecast level. Documented in `docs/concepts/worktrackingsystems/linear.md:34-43`. |
| **CSV** | The "Parent Reference Id Column" per row (`CsvWorkTrackingConnector.cs:208`, `:239`). | Same column; `GetParentFeaturesDetails` returns nothing (Epic 5806 S7). | **No.** Rows whose type is not a Portfolio Feature type are skipped (Epic 5806 S8), so an intermediate row cannot even be stored. |
| **ServiceNow** | Team level only. | Portfolios cannot use ServiceNow: "ITSM tables carry no parent record Lighthouse could roll a portfolio up over" (`ServiceNowWorkTrackingConnector.cs:30-33`, `:972`). | **N/A** today. Any concept must leave room for it but cannot be tested on it. |

### What users are told

- `docs/teams/edit.md:371-395` and `docs/portfolios/edit.md:260-285`: Parent Override Field "overrides" the
  native parent, with a per-tracker table. Nothing says the Team's items must be **direct** children of the
  Portfolio's Features, nor what happens if they are not. This is the setup gap Customer A fell into (O2).
- `docs/concepts/worktrackingsystems/csv.md:83`: "the child items must be linked to these Features" — the
  only place the direct-child requirement is stated, and only for CSV.

### What depends on the direct link (for "what would a relayed level mean")

| Capability | What it reads | Effect of shape (a) today | Question a relayed or third level must answer |
|---|---|---|---|
| Feature forecast | Remaining Work Items per Team under the Feature (H2), else default size (H3); Monte Carlo per Team throughput | Default-size guess for every top-level item | Which Work Items count: all under every intermediate item? How is an intermediate item with no Work Items sized: default per intermediate item, or per top-level item? |
| Team Feature WIP | Count of distinct **direct** parents of the Team's in-progress items when auto-adjust is on (`TeamMetricsService.cs:899-908`, `InProgressFeatureResolution.cs:17-18`); drives how many Features a Team works at once in the simulation (`Forecast/SimulatedRun.cs:110-115`) | Counts Epics, not Changes. The Team page lists each Epic as "(Item not tracked by Lighthouse)" (`InProgressFeatureResolution.cs:48-62`). Simulation parallelism is set from a level the Portfolio does not forecast. | Does Feature WIP count the forecast level (Changes) or the intermediate level (Epics)? They can differ by a large factor. |
| Portfolio cycle time, throughput, WIP | The Features' own states and dates (`PortfolioMetricsService.cs:21-31`, `:269-276`) | **Not broken** by depth: works at Change level already | None for the metric itself; only for whether the Features list is the right one. |
| Feature size charts, progress bars, Delivery burn-up | `FeatureWork` totals (child counts) | All default-size | Same as forecast. |
| Parent column, parent rows | One `ParentReferenceId` on the Feature (H4) | Shows Project for a Change; Program never | Is the level above the forecast level (Project, Program, initiative) the same thing as shape (b)? |

### How Deliveries relate

A Delivery is a hand-picked or rule-selected set of a Portfolio's Features with one joint forecast
(`Models/Delivery.cs:61`, `:129-145`, `:556-575`). Rule-based Deliveries (Premium) can match on
`feature.parentreferenceid` (`Services/Implementation/WorkItemRules/FeatureFieldProvider.cs:23`, `:60`).
So today a **partial workaround** exists for Customer A: set the Portfolio's Feature type to Epic (the direct
parent), then create one rule-based Delivery per Change ("parent reference = CHG-1"). That yields "when will
this Change land" with real Work Item counts, but not Change flow metrics, one Delivery per Change by hand,
Premium only, and no Project/Program roll-up. Customer A was using no workaround (E1); whether they knew of
this one is not known. Whether to lean on
it is a DIVERGE question (old D8, now open).

### How far today's concepts go towards configurable structure, and where they are fixed at two levels

| Concept | Already flexible | Fixed at two levels |
|---|---|---|
| Team / Work Item | Any tracker type can be a Team's Work Item; the Team's query decides which | A Work Item has exactly one parent, and only its **direct** parent counts (H1, H2) |
| Portfolio / Feature | Any tracker type can be the Feature type, so the forecast level can already be "Change" or "Business Epic"; a Feature can be in several Portfolios; Portfolio flow metrics read the Feature's own states, so they work at any level (`PortfolioMetricsService.cs:276`) | A Feature's size and forecast come only from Work Items one step below (H2, H3). Nothing between Feature and Work Item exists as a concept |
| Parent of a Feature | Shown in the Parent column, fetched as an `IsParentFeature` row; any type | Display only, one level, no roll-up, no forecast (H4; old 5806 S2) |
| Parent Override Field | Per Team and per Portfolio, a field or (Jira) a link type; so "parent" need not mean the tracker's own parent link (H5) | Still yields exactly one key; never walks (H5) |
| Delivery | A cut across a Portfolio's Features, by hand, by rule (including on parent reference) or by Jira Release; one joint forecast | A set of Features in one Portfolio, not a level; nothing groups Deliveries |
| Terminology | Users rename team(s), work item(s), feature(s), portfolio(s), delivery/deliveries and more (`Services/Implementation/Seeding/TerminologySeeder.cs:29-161`) | One term pair per **fixed** concept; there is no key for a level that does not exist, and no notion of "level N" |
| Linear | Walks up sub-issues to find the project (`LinearWorkTrackingConnector.cs:389-421`) | Feature level fixed to Linear Projects; Initiative display-only |

In short: Lighthouse is already flexible about **which tracker type plays which role**, and about **naming**.
It is fixed in **how many roles exist** (Work Item, Feature, a display-only parent) and in **how roles connect**
(one direct parent).

---

## Wave: DISCOVER / [REF] Validated assumptions with confidence

| # | Assumption | Evidence | Confidence |
|---|---|---|---|
| VA1 | Shape (a) makes Lighthouse's forecasts unusable for the affected Portfolio | E6 (code, deterministic), E1, E3 | **High** |
| VA2 | Shape (a) occurs at real customers, on Jira, with different tracker vocabularies (Change; Business Epic) | E1, E3 (two independent instances, same shape) | **Medium** (2 named-anonymised cases; more maintainer-reported, E4) |
| VA3 | Shape (a) is an onboarding failure: the person setting up does not understand why the Feature is empty | E1 (stopped), E3 (struggling); no setup copy explains it (inventory "What users are told") | **Medium** |
| VA4 | No Lighthouse setting reaches two levels up on Jira, Azure DevOps or CSV | Inventory H2, H5, per-connector table | **High** |
| VA5 | The customers' trackers do hold the full chain (each Story names its Epic, each Epic its Change) | E1 explicit; E3 implied by a Jira issue hierarchy | **Medium** (not seen in data) |
| VA6 | Shape (b) exists at customers, not only in the maintainer's view (reverses part of 5806 G1) | E5 | **Low-Medium** (maintainer-reported, unnamed) |

## Wave: DISCOVER / [REF] Invalidated assumptions with evidence

| # | Assumption (was) | Evidence against |
|---|---|---|
| IA1 | "Forecasts are empty" (wording in ADO #6455) | They are filled with a default-size extrapolation and flagged (H3). The failure is worse than empty: a plausible-looking date built on a guess. The warning is the only signal. |
| IA2 | Epic 5806 D14 "one level up only" is enough | For shape (a) the whole problem is the step beyond one level. |
| IA3 | Epic 5806 framing: "the problem is a page for the level above Feature" | Customer evidence shows the first problem is configuration and forecasting at a deep level (a); a page is at most part of (b). |
| IA4 | Change-level flow metrics are blocked by the depth | Portfolio cycle time and throughput read the Features' own states (`PortfolioMetricsService.cs:276`). Only Team Feature WIP is affected (it counts direct parents). |

---

## Wave: DISCOVER / [REF] Open assumptions, risk-scored

Risk = Impact×3 + Uncertainty×2 + Ease×1 (each 1-3; Ease 3 = months). >12 test first.

| # | Assumption | Cat. | I | U | E | Risk | Cheapest test |
|---|---|---|---|---|---|---|---|
| OA1 | Every team item reaches the forecast level through the **same** number of steps (no Story links straight to a Change, no mixed depths) | Feasibility | 3 | 3 | 1 | **16** | Ask Customers A and B for a JQL count: Stories whose parent is a Change; Epics with no Change |
| OA2 | Forecasting a Change from all Stories under all its Epics is meaningful, including Epics not yet broken down | Value/Feasibility | 3 | 2 | 2 | **15** | Desk spike on demo data plus a walk-through with Customer A |
| OA3 | Shape (a) recurs beyond two customers | Value | 3 | 2 | 1 | **14** | Maintainer names the "seen it before" cases; count Portfolios with a high share of default-sized Features on reachable instances |
| OA4 | One concept serves every connector (Jira, Azure DevOps, Linear, CSV; ServiceNow later) | Feasibility | 3 | 2 | 1 | **14** | Desk check per connector of how an intermediate level would be fetched |
| OA5 | A level above the forecast level (Project/Program for a; initiatives for b) is one opportunity | Value | 2 | 3 | 2 | **14** | Ask Customer A what a Project roll-up is used for, and one shape-(b) customer what an initiative view is used for |
| OA6 | The intermediate level only needs to be looked through, not shown | Value | 2 | 3 | 1 | **13** | Ask Customer B (not yet asked); Customer A said so weakly |
| OA7 | Fetching an intermediate level is affordable per refresh | Feasibility | 2 | 2 | 1 | **9** | Count extra requests on the largest Jira demo |

---

## Wave: DISCOVER / [REF] Dropped options

| Option | Why dropped |
|---|---|
| A tracker-specific fix (e.g. Jira-only "use the Jira hierarchy level" setting) | Maintainer: the solution must be a Lighthouse concept, not tracker-specific. |
| Telling customers to add a grandparent field via tracker automation | Shifts the problem to the customer's admin, is unknown to most, and fails for CSV and Linear. Can be documented as an interim note, not as the answer. |
| Building the 5806 Initiatives page as specified (D1-D27) | Its problem framing is superseded (IA3). Its decisions are reused selectively (see reuse section). |
| Choosing between relay, third level, or both now | DIVERGE's job. Framed below as candidate directions only. |

### Candidate directions for DIVERGE (not a recommendation)

The maintainer's aim (2026-10-30) is **flexibility in modelling**, not a fix for one customer's hierarchy:
Lighthouse defines its own concepts clearly (what a level is, what it rolls up, what each level can answer:
forecast, flow metrics, roll-up), and organisations model their structure on those concepts (C8). Every
direction is judged against the setups in "Structures that must be expressible" below.

- **Relay level**: an intermediate level the Portfolio looks through. Must answer: where is it configured
  (Portfolio, connection, Team)? How is it fetched per connector? Does Team Feature WIP count it or the
  forecast level? How is an un-broken-down intermediate item sized? Is it visible anywhere? Does it stretch
  to two relayed levels (SAFe with Capability) or does it stop at one?
- **Extra levels (a fixed third, maybe fourth)**: Team → intermediate → Portfolio as a first-class
  hierarchy. Must answer: what is a Feature then? Which level gets forecasts, WIP and flow metrics? Does it
  also deliver Project/Program and shape (b)? What happens to an org that needs one more level than built?
- **Configurable N levels**: the org declares its levels and, per level, what it answers (forecast, flow
  metrics, roll-up, looked through). Must answer: how much setup does a two-level user see (ideally none)?
  How are levels named (Terminology per level)? Where does Team Feature WIP and the simulation's "Features
  at once" attach? How is it explained so nobody skips a level unnoticed?
- Combinations, and a **query-defined scope** (forecast any set of Work Items chosen by query, as some
  competitors do; Epic 5806 competitive research: Nave, Broken Build) as a structurally different
  alternative to hierarchy, especially for levels that are links or goals rather than parents (OKRs).
- In every direction: setup must make a skipped level visible (O2), and the two-level setup keeps working
  unchanged (C5).

### Structures that must be expressible (maintainer, 2026-10-30)

Written bottom-up. Lighthouse's own default terms (Work Item, Feature) are not the same as SAFe's words of
the same spelling: SAFe's "Feature" is roughly where a Lighthouse Feature sits only in a two-level setup,
and SAFe's "Epic" sits two or three levels above the Team's items.

| Setup | Levels (bottom-up) | Depth from Team item to top | Structural traits |
|---|---|---|---|
| Today's simple setup | Work Item ← Feature (← optional parent shown in the Parent column) | 1 (2 with display parent) | Strict parent links; must keep working unchanged |
| Customer A | Story ← Epic ← Change ← Project ← (optional) Program | 4 (3 without Program) | Strict parent links in Jira; optional top level; forecast wanted at Change, roll-up at Project/Program |
| Customer B | Story ← Epic ← Feature ← Business Epic | 3 | Strict Jira issue hierarchy; forecast level is the top |
| SAFe (Essential to Full) | Story ← Feature ← (optional, Large Solution) Capability ← Epic (Portfolio Epic) ← Strategic Theme | 2-3 to Epic; Theme above | **Optional middle level**, so depth differs between ARTs in one org; Strategic Themes are usually not parents of Epics but a tag or alignment link, and one Epic can serve several Themes |
| OKR-style | Work Items ← Initiatives / Key Results ← Objectives | 2 | Upper levels are often **goals or links, not work items**; contribution is often **many-to-many** (one Initiative moves several Key Results); Key Results carry a measure, not a done state |

### Questions DIVERGE must answer about structure

1. **Depth.** Is depth fixed per Portfolio, or can it vary per item (SAFe with and without Capability in
   one Portfolio; OA1)?
2. **Optional levels.** When a level is optional, does an item that skips it still roll up correctly, and
   is the skip shown?
3. **Non-parent links.** Can a level be reached through a link type or a field rather than a parent (OKR
   contribution, SAFe Themes, Jira "caused by" links already used as parents per `ARCHITECTURE.md:63`)?
4. **Many-to-many.** If one item rolls up into several above it, does its work count once in each? How do
   forecasts and flow metrics avoid double counting? Today a Work Item has exactly one parent (H1).
5. **What each level answers.** Which levels get a forecast, which get flow metrics from their own states,
   which only roll up, which are looked through? Can a level that is a goal (no done state) answer "when"?
6. **Naming.** One configurable term per level, or a fixed set of term keys?
7. **Where WIP lives.** Which level is a Team's Feature WIP (and the simulation's parallelism) counted at?
8. **Deliveries.** Is a Delivery a level, a cut across levels, or neither?

---

## Wave: DISCOVER / [REF] Decision gate G1-G4

| Gate | Criterion | Status | Detail |
|---|---|---|---|
| G1 Problem | 5+ interviews, >60% confirm, customer words, 3+ examples | **Partial. Count not met (2 of 5).** | Met: past-behaviour evidence from 2 real instances, 2 of 2 confirm, customer words recorded, existence proven in code (E6). Not met: 5 cases, 3+ named examples. Shape (b): maintainer-reported only. |
| G2 Opportunity | OST, top 2-3 >8, team aligned | **Provisional.** | OST drafted; for shape (a) O1 (17), O2 (14), O3 (11) score >8, and for shape (b) O7 (12), but on 2 customers' signal, not 5+ scored interviews. Maintainer alignment not yet confirmed. |
| G3 Solution | >80% task completion, 5+ users | **Not reached** (by design: no solution chosen; DIVERGE next). | |
| G4 Viability | 4 risks addressed, go/no-go | **Not reached.** | Early read: Value medium-high (onboarding loss of a prospect); Feasibility open (OA1, OA4); Usability open (O2); Viability: Premium boundary undecided. |

**Go / no-go: conditional GO to DIVERGE for shape (a).** The usual rule is not to act on 1-2 data points.
It is relaxed here, and only this far, because the failure is a structural certainty in the code, not an
inferred preference: what is uncertain is prevalence and the right fix, and DIVERGE commits nothing to
build. Conditions before DISCUSS: OA1 and OA3 answered (names or counts), and Customer B asked what they
need at the Business Epic level. Shape (b) is recorded as its own opportunity (O7); whether it rides along
is a DIVERGE output, not an input.

Peer review by `nw-product-discoverer-reviewer` (2026-10-30): APPROVED, conditional GO to DIVERGE stands. Its findings were applied: A5 now names the Delivery workaround, G2 lists O7, and the Evidence table marks E1 and E3 as second-hand. The OST's importance and satisfaction scores are the discoverer's judgement, not customer ratings.

---

## Wave: DISCOVER / [REF] Constraints established

| # | Constraint | Source |
|---|---|---|
| C1 | A Lighthouse concept, valid for Jira, Azure DevOps, Linear and CSV; must not preclude ServiceNow | Maintainer, 2026-10-30 |
| C2 | Nothing goes silently missing: a skipped or mis-set level must be visible at setup and on the Feature | Epic 5806 D13 (holds); E1, E3; the "unmapped states" lesson |
| C3 | Parent resolution stays the Team's/Portfolio's to say, decided in one pure selector; connectors only read | `ARCHITECTURE.md:63`; `ParentSourceSelector.cs` |
| C4 | Any new level carries a configurable term; never "Epic", "Change", "Initiative" hardcoded | Epic 5806 D9; CLAUDE.md terminology rule |
| C5 | Existing one-level Portfolios must behave exactly as today | Implied by C1 and the installed base |
| C6 | Migrations are expand-only | Project rule |
| C7 | No customer names, people or hosts in committed files | Coordinator, 2026-10-30 |
| C8 | Tracker-agnostic Lighthouse concept; org structure is configured, not hard-coded. Customer A, Customer B, SAFe (with optional Capability), OKR-style and today's two-level setup must all be expressible | Maintainer, 2026-10-30 |

## Wave: DISCOVER / [REF] Pre-requisites

1. Maintainer names (or counts) the "seen it before" cases for shape (a) and the shape (b) customers (OA3, VA6).
2. Customer A or B answers OA1 (uniform depth) with one JQL count.
3. Customer B is asked what they need at Business Epic level (forecast, flow metrics, a roll-up, the
   intermediate level shown or not).
4. Optional, cheap: count Portfolios where most open Features are default-sized, on instances we can see.
   It is a direct prevalence signal for shape (a).

---

## Wave: DISCOVER / [REF] Reuse from Epic 5806/6119

Workspace: `docs/feature/epic-5806-initiatives/`. Its DISCOVER ended NO-GO because the problem was "the
maintainer's words, not yet a customer's".

**What changed.** Shape (a) is new customer evidence and a different problem: not a missing page but a
configuration that forecasts nothing real. Shape (b) is the old 5806 problem, now maintainer-reported from
customers (E5): this **partly reverses the 5806 NO-GO**. It moves (b) from "unproven idea" to "reported,
unnamed demand". It does not yet meet G1, and the 5806 validation sprint (data count, Mom Test calls) still
applies to (b).

### Assumptions (5806 `discover/assumptions.md`)

| 5806 | Status now | Why |
|---|---|---|
| A3 customers' data has a populated level above Feature | **Validated for shape (a)** (E1, E3: their data has 3-5 levels); open for (b) | |
| A5 existing tools are not enough | **Validated for (a)**: nothing reaches two levels natively (VA4); a partial workaround exists, one rule-based Delivery per top-level item, Premium only, set up by hand and without top-level metrics (see How Deliveries relate) | |
| A7 one consistent parent type | **Still invalid** (maintainer, 2026-09-29) and reinforced: Change, Business Epic | |
| A6 Initiatives span Portfolios | Open; not raised by either customer | |
| A1 drives Premium, A2 executives open it, A4 forecast vs status | Open; parked with (b) | |
| A8 a roll-up forecast is meaningful | **Holds** as a candidate for Project/Program and for (b) | |

### DISCUSS decisions (5806 `feature-delta.md`)

| Decision | Status now | Why |
|---|---|---|
| D4 an Initiative is whatever a Feature names as its parent | **Holds for (b); open for (a)** | In (a) the forecast level is the Feature itself; the issue is the level **below** it. |
| D14 one level up only | **Invalidated for (a)** (IA2); open for (b) (Program roll-up) | |
| D5 dates from the existing all-Features-done composition | **Holds** for any roll-up above the forecast level; not needed for (a) itself, where the top-level item is a Feature with its own forecast once Work Items reach it | |
| D8 Deliveries stay separate | **Open** | Rule-based Deliveries on parent reference are today's only partial workaround for (a). |
| D9 configurable term | **Holds** (C4) | |
| D12 one unforecastable Feature makes the row "cannot forecast"; D13 nothing silently missing | **Hold, strengthened** (C2) | Shape (a) is a silent-ish failure. |
| D17 done when every Feature under it is done | **Holds** for (b) and roll-ups | |
| D1-D3, D6-D7, D10-D11, D15-D16, D18-D27 (page, RBAC scope, status bands, demo, Premium split) | **Parked with (b)** | Not evidence-backed by the new cases; revisit only if DIVERGE folds (b) in. |

### Current-state inventory (5806 S1-S18)

S1, S2, S4, S7, S8, S18 still hold and are cited above. S16 (stale docs) was resolved then.

### Competitive findings (5806 `diverge/competitive-research.md`)

Still hold: nobody rolls per-Team Monte Carlo into a strategic-level likelihood; the strategy layer is
usually a paid tier. New relevance for (a): tools that forecast **any query scope** (Nave, Broken Build) are
immune to hierarchy depth, which makes a query-defined scope a real alternative to model in DIVERGE.

## Wave: DISCOVER / [REF] Maintainer answers (2026-10-30, after review)

| Open question | Answer | Effect |
|---|---|---|
| Who are the other cases (OA3)? | Four customers in total have shown it, some with shape (a), some with shape (b). In the shape (a) cases they jump over the intermediate level because they do not care about those items. Customers are not named here. | VA2 and E4/E5 strengthen: 4 customers, maintainer-reported. G1 is still below 5 cases but closer; OA3 drops to a lower risk. Shapes (a) and (b) both stay real. |
| Uniform depth at Customer A (OA1)? | Yes. No Story links straight to a Change; it always goes through an Epic. | OA1 is validated for Customer A: the depth is uniform there. It is still open for other customers. |
| What does Customer B need at the top level? | Unknown until a session with them on 2026-11-02. | Still a condition before DISCUSS. Not needed to start DIVERGE. |

**The maintainer's direction for DIVERGE (a preference, not evidence or a decision).** If Lighthouse could
model each org's own hierarchy as named levels (for example Team → Agile Release Train → Program), every
level could be required to be visible, and no level would need to be jumped over. That would make "jump over
a level" a symptom to remove rather than a feature to build. DIVERGE should weigh "model every level, all
visible" against "relay level" and "query scope" on its merits, including whether a customer who does not
care about the intermediate items accepts seeing them as a level.

**Maintainer decisions (2026-10-30, second round).** These close the DISCOVER conditions so DIVERGE can start:

- **Prevalence is treated as common.** The maintainer judges deeper hierarchies to be a common use case that Lighthouse must account for. G1's case count is accepted on that judgement plus the four reported customers (OA3 closed by decision).
- **Jumping over a level is not Lighthouse's problem.** Items that skip a level can already be handled with the Parent Override Field. The new concept may require every item to go through all configured levels, and another option can be worked out later from feedback. O2/O6 shrink accordingly; the relay level is no longer required.
- **Customer B is assumed to have the same problem as Customer A** until the 2026-11-02 session says otherwise.

## Input for DISCUSS: UI surfaces and onboarding (maintainer, 2026-11-01)

After the event storming (ADR-270), the maintainer accepted
[ADR-271](../../product/architecture/adr-271-ui-surfaces-follow-units-and-levels-and-settings-split-by-audience.md)
as the direction for the UI. This Epic is where most of it lands, so DISCUSS answers explicitly:

- **One unit page, per-level navigation (ADR-271 U4).** Do Teams and Portfolios become units on levels with one page
  whose tabs depend on leaf versus non-leaf? How does the Overview list units by level?
- **Landing on your level.** Which level a person sees first is navigation, not Access. Does this Epic set it, and
  how?
- **Levels and their names live in Organisation.** Where are levels configured, and how do they relate to
  Terminology, which today has one key pair per concept and no notion of a level?
- **Org default, local override (U2).** If the Epic adds per-level settings, they use the one shared control.
- **Onboarding (ADR-271 Decision 7, U5).** The maintainer's idea: once Organisation exists, first-run set-up asks
  how the organisation works (tracker, levels and their names, what rolls up into what, which states mean started
  and done) and fills the defaults from the answers. DISCUSS decides whether this Epic delivers a first slice of it
  or only leaves room for it. Each Epic must ship on its own, so onboarding is its own Epic unless it is small.
- **Splitting System Settings (ADR-271 U1) belongs to this Epic** (maintainer, 2026-11-01). No ADO Story yet: DISCUSS
  scopes it (its own slice or folded into the levels work) and only then is it mirrored to the board.

---

## Wave: DISCUSS / [REF] Locked decisions

Only what the maintainer has already decided. Everything else in this wave is a proposal until the walk-through.

**D1. The event storming supersedes the DIVERGE recommendation on four points** (maintainer, 2026-11-01 and
2026-11-02).

1. Levels are defined **once per installation**, not per Portfolio. An organisation that says "Initiative" says it
   everywhere, and one structure per installation is fair to support.
2. Each level **pairs an owning unit** (a group of people or a board) **with its unit of work** (the items on that
   level). The recommendation stacked levels of work only and kept Teams flat.
3. **Deliveries hang off a non-leaf level and hold that level's items** (the target; see D2 for now).
4. What is special is **leaf versus non-leaf**, not Team versus Portfolio. The leaf unit is the one that generates
   throughput; everything above it is a unit on a level.

What DIVERGE got right and stays: forecasts composed upward with the joint "all children done" maths; flow
metrics per level from the items' own states; one parent per item per level, read by the existing parent-source
rule (native parent, a field, or a Jira link type); Feature WIP and the simulation unchanged at the leaf's direct
parent; setup counts ("N {features} have no {level}"); the connector approach; and the Premium boundary as an open
question. The DISCOVER decision that every item passes through every configured level, with a skipped level being
the Parent Override Field's business, also stands.

Sources: `../story-6357-s01-bounded-contexts-context-map/event-storming/board.md` (sections A, D, F, G, H, Hold 1);
`../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md` (Decision 4, Consequences);
maintainer, 2026-11-02.

**D2. Deliveries stay as they are, locked to the second level, for now** (maintainer, 2026-11-02). The level above
the leaf (today's Portfolio level, items named Feature) keeps today's Deliveries unchanged. Upper levels get no
Deliveries in this Epic family's first deliveries. Deliveries on any non-leaf level, with generic units and levels
underneath, may come through the behaviour-free refactoring in Epic 6264; switching them on for an upper level is
a later step.

**D3. Migration of existing installs: direction** (maintainer, 2026-11-02). Today's structure becomes the leaf
level (Team, Work Item) plus one level above it (today's Portfolio), whose item is named "Feature" and whose item
types are extracted from all existing Portfolios' Feature types. Users can then add more levels. Details
(per-Portfolio lists, two trackers, shape (a) installs) are open; see the questions below.

**D4. Splitting System Settings into Organisation, Access and System belongs to this Epic family** (maintainer,
2026-11-01, "Input for DISCUSS" above). It is **its own small Epic, delivered first** (maintainer, 2026-11-02): it
has value without levels and gives levels their home in Organisation.

**D5. Units all the way up** (maintainer, 2026-11-02). A level above the second has its own units (for example a
programme board), each with its own query and page, reusing what a Portfolio has today; their items' children are
the second level's items. Upper levels are not shown as a stack inside each Portfolio.

**D6. Level names live on the levels, next to the rest of the terminology** (maintainer, 2026-11-02). Team, Work
Item, Portfolio and Feature move out of Terminology onto the two seeded levels: each level names its unit and its
item. Organisation gets one place to manage the levels, and the remaining terms (cycle time, throughput, WIP,
blocked, …) sit close to it, in the same tab, so naming is not split over two screens.

**D7. Structure first, and deep: one Unit type before any level is added** (maintainer, 2026-11-02). Today's
Teams and Portfolios move onto an installation-wide level structure as one generic unit type on a level, without
users noticing, and only then are levels added above. Building new levels beside a Team and a Portfolio that stay
special concepts would leave two ways of saying "a level". Chosen over a thin step (levels plus Team and Portfolio
kept as separate classes). Consequences to carry into the story map and DESIGN: the work is several slices, not
one; it overlaps Epic 6264's packaging Stories for Portfolio/Delivery and Organisation set-up and its aggregates
Story, whose scope must be re-cut; expand-only migrations mean the unit structure is added beside today's tables;
the `/teams` and `/portfolios` routes stay for the CLI and MCP clients.

**D8. The structure is its own Epic in this family, before the levels above** (maintainer, 2026-11-02), not an
Epic 6264 Story. The maintainer deliberately accepts an Epic whose value is mostly preparation ("they can live with
1–2 weeks more of waiting"), as an exception to "each Epic adds visible value"; it is also not invisible:
- the number of levels is part of set-up and Organisation settings, **fixed at two for now**;
- **item types come from the structure**: each level lists the tracker types of its items, and a unit no longer
  overrides them. A unit narrows what it reads with its filters. The maintainer sees this as an improvement.
Order: the structure Epic first, then the levels above, in that order.

**D9. Public API: today's routes stay** (maintainer, 2026-11-02). `/teams` and `/portfolios` remain for the CLI and
MCP clients; if their shape has to change they are deprecated, not removed. How the API looks in a units-on-levels
world is an open question for DESIGN.

**D10. The migration carries today's set-ups over as they are** (maintainer, 2026-11-02). An install that
configured Change as the Portfolio's Feature type keeps Change on the second level; fixing that waits for the
levels above. No automatic restructuring on upgrade.

**D11. Two Epics in order: "One structure", then "Levels above"; Deliveries everywhere comes later still**
(maintainer, 2026-11-02). "One structure" ships first (one Unit type on two fixed levels, levels in set-up and
Organisation, names on the levels, item types owned by the level, migration as is). "Levels above" starts once it
has shipped (third and further levels, their units, dates built up from the level below, flow metrics per level,
set-up counts, connectors). Deliveries on any upper level is a later Epic: Deliveries stay on the second level
until the Promises context is ready in code.

**D12. A unit narrows its level's item types to a subset** (maintainer, 2026-11-02). It may untick types from its
level's list, never add one. The migration ticks exactly what each Team and Portfolio reads today, so nobody's
throughput or forecasts change on upgrade.

**D13. State mapping belongs to the unit entirely** (maintainer, 2026-11-02). Across one organisation the same
state may mean "to do" for one Team and "doing" for another, so there is no organisation default to inherit from.

**D14. The guided set-up covers structure only** (maintainer, 2026-11-02): levels, their names and item types,
from a template such as today's two levels, SAFe or Flight Levels, editable during set-up and later. States and
blocked rules stay out.

**D15. Every level above the second is Premium** (maintainer, 2026-11-02). The free tier stays at three units on
the leaf level and one unit on the second level, and has no further levels.

**D16. The leaf level keeps "Team" and "Work Item" as its seeded names** (maintainer, 2026-11-02); users rename
them on the level. How the leaf's item is named inside the code is a separate code-naming question.

**D17. The guided set-up with templates ships after "Levels above"** (maintainer, 2026-11-02), once, with every
template including those with three or more levels.

**D18. One parent per item per level; several parents are not planned** (maintainer, 2026-11-02: "several parents
are never needed"). Revisit only once several levels are in use.

**D19. A missing parent is fine, as today** (maintainer, 2026-11-02). A Work Item without a Feature simply does not
count towards any Portfolio; the same holds on every level. How items without a parent are shown on an upper
level is left to the "Levels above" DISCUSS.

**D20. A context that a feature Epic changes heavily is refactored inside that Epic** (maintainer, 2026-11-02). If
Deliveries on every level needs Deliveries to become the Promises module (module boundary, domain events), that
refactoring moves out of Epic 6264 into "Deliveries on every level". The same applies to the others where they
touch a context hard; Forecasting may matter for building dates up from the level below in "Levels above". Epic
6264's catalogue is re-cut accordingly through its own plan.

**D21. ADO tracking** (maintainer, 2026-11-02):

| Epic | ADO | Board column |
|---|---|---|
| Settings split by who decides: Organisation, Access and System | #6473 | Planned |
| One structure: Teams and Portfolios as units on levels | #6474 | Planned |
| Levels above the Feature: dates and flow at every level of the hierarchy | #6455 (retitled) | Options |
| Guided set-up with structure templates | #6475 | Options |
| One page per unit, open on your level | #6476 | Options |
| Deliveries on every level | #6477 | Options |
| Organisation defaults with a local override | #6349 (re-scoped by a discussion note, title unchanged) | Options |

Links: all Related to #6455; #6474 precedes #6455, #6476 and #6477; #6455 precedes #6475; #6473 precedes #6349.

**Input for the guided set-up (#6475), maintainer, 2026-11-02.** Set-up connects to the tracker first, then
proposes the levels and their item types from what the tracker already knows: Jira's issue type hierarchy levels,
Azure DevOps' backlog levels and work item types, Linear's issues, projects and initiatives (Lighthouse reads two
of those levels today; initiatives would be the next). A CSV file carries no hierarchy, so its levels are entered
by hand. Whether each connector can deliver this, and how, is that Epic's DISCUSS. "Teams only" (one level) is
one of the set-up's choices (#6474 M13).

**Customer B session (2026-11-02), maintainer's notes.** Customer B's tracker is linked in many directions with no
clear hierarchy; neither the maintainer nor the coach in the session could work out how it is meant to fit
together. Their main problem is a lack of structure, not the missing levels; the maintainer still expects the
multi-level model to help them, because it asks an organisation to state its structure. The session did **not**
answer the three questions that waited on it (which level a person lands on, Epics as the items on level 2,
whether the SAFe Feature level is shown); they stay open for "Levels above" (#6455) and "One page per unit"
(#6476), to be decided from other evidence or by the maintainer. Two consequences: the DIVERGE assumption about
Customer B is neither confirmed nor refuted, and the set-up counts ("N items have no {level}") and the guided
set-up (#6475) matter more than assumed, since they are what shows a messy structure for what it is.

**Superseded by D22–D25 below.** **Future direction: connection-level mapping moves to the level** (maintainer,
2026-11-02, not scheduled). The
settings that sit on the connection today and describe how the hierarchy is wired (Parent Override Field,
dependency fields and similar) belong with the level's configuration, next to its item types. Open: installs with
two connections, where a level would need one value per tracker or a per-connection override on the level (the
same question as ADR-270's "organisation default or per-tracker default"). To be placed when a level Epic or #6349
next touches these settings.

### The vision (maintainer, 2026-11-06)

Shared across #6473, #6474, #6455, #6475 and #6349 and walked through in a session. It is the direction, not what ships
first. Sketches: https://claude.ai/artifact/L4BsQRqLCJVee6UY1pnyja

**D22. Three layers** (2026-11-06). The **structure** is set up once per instance, knows no tracker and can exist before
any connection: levels, their names, and which one is where the work is done. A **connection** maps its types onto the
levels. A **unit** is an instance of a level: it picks a connection (picked for you when there is only one) and narrows.
Replaces D8's "item types come from the structure". ADR-274 is revised accordingly.

**D23. The mapping is per connection, not per kind of tracker.** Shown under Organization, one tab per connection, named
after the connection (`letpeoplework.atlassian.net`), so two Jira connections are two tabs. Each kind of tracker brings
its own panel, which only loads if such a connection exists. Credentials and health stay in System.

**D24. A type sits on one level per connection.** Jira's Epic and Azure DevOps' Epic may sit on different levels. A type
on no level is ignored. Narrows MD6 of #6474. **Superseded 2026-11-27** (#6474 delta, "a type may sit on several levels
of one connection, with a warning"): within one connection a type may sit on several levels; the unit's query tells
the items apart, and an item's level comes from the unit that read it.

**D25. Parent sources, dependencies and shared defaults are keyed by connection and level.** Adding a level adds a row per
connection, with its own parent setting. Replaces the 2026-11-02 "future direction" note above and answers ADR-270's
"org default or per-tracker default". The ordered parent source list from Story #6501 is the value; it needs that key.

**D26. A chain may cross connections.** A Team on one connection may point at a Portfolio on another through a custom
field. This was the original use case (two Azure DevOps instances after a merger). It keeps working for forecasting and
is not validated. Known risk, not new: the roll-up matches on the key alone (H2), so equal keys on two instances collide.

**D27. One type with two meanings inside one connection** is not supported. Later, only on demand. A second connection
to the same tracker covers it.

**D28. Linear's mapping is read-only; CSV's is entered by hand.**

**D29. A unit may change its connection.** Keep what the new connection maps to that level, name what is dropped, and
require a pick if nothing is left. "Copy mapping from…" makes a swap to a write-back connection lose nothing.

**D30. A unit's To Do, Doing and Done states stay its own for now; a default per connection and level comes later.** This
softens D13 without contradicting its reason, since a unit can still differ.

**D31. #6349 returns to its original idea: set shared settings once on the connection,** keyed by connection and level,
including Closed Items Cutoff. Organization-wide defaults only if someone asks. When it comes, think holistically:
creating a Team and changing a default must be as easy as possible. Work before it keeps that in mind.

**D32. Chain check (Epic #6560, Options).** On a connection, give a key such as `PROJ-1337` and see the full chain up, or the
children down, with the settings on screen, during set-up and after. It uses the same parent logic as the refresh. It
reports no parent, a parent whose type is not mapped, a skipped level, and a parent on another connection (not
followed). Useful with today's two levels, so it does not wait for #6455.

**D33. Words.** Users see "Where the work is done" and "Groups the level below". Docs say **work level** and **levels
above**. "Leaf" stays a code word.

**D34. Set-up has two ways in, one screen.** Structure first, then mapping; or connect first, and the tracker's hierarchy
proposes levels and a mapping. Templates (Teams only, today's two levels, SAFe, Flight Levels) prefill the structure.
Refines D14 and the #6475 input above: set-up's types come from the mapping step.

### Proposed, not locked

- Guided first-run set-up that picks an initial structure, changeable later (maintainer idea, 2026-11-02).
- Templates (for example SAFe) prefilling levels, names and item types, editable during the guided set-up
  (maintainer idea, 2026-11-02).
- **Open, waiting for the Customer B session (2026-11-02, later today)**: the level a person lands on; whether
  Customer B accepts Epics as the items directly above the leaf; whether the SAFe Feature level is shown.
- **Open, no session needed**: the leaf item's name and the leaf unit's name (ADR-270 "Left open"); sequencing
  against Epic 6264's "Package Organisation set-up" (#6468), which waits for the Metrics pilot and the
  test-infrastructure track.

---

## Wave: DISCUSS / [REF] Changed Assumptions

DISCOVER and DIVERGE files are not edited; the changes are recorded here.

| Original (verbatim) | Source | New assumption | Why |
|---|---|---|---|
| "**Proceed with Option 1, a level stack above the Feature, on the Portfolio.** The Feature stays the Teams' direct parent. A Portfolio may declare an ordered list of named levels above it (for Customer A: Change, Project, Program)." | `recommendation.md`, Decision for DISCUSS | Levels are declared once per installation, in Organisation. Each level has an owning unit and an item. | D1. The storming placed levels with Terminology as "how the organisation is set up", one per installation. |
| "\| What a level is \| A named, ordered entry on the Portfolio above its Feature level: tracker types plus an attach field \|" | `recommendation.md`, What DISCUSS inherits | A level is an installation-wide tier pairing an owning unit with its item; tracker types and the attach rule stay per level. | D1 points 1 and 2. |
| "\| Deliveries \| Unchanged: a cut across the Feature level. A Delivery rule may match an upper-level item, replacing today's "one rule per Change" workaround \|" | `recommendation.md` | Target: a Delivery holds items of the level it hangs off. For now: unchanged and locked to the second level. Whether a Delivery rule may match an upper-level item is open. | D1 point 3, D2. |
| "\| Terminology \| One name pair per declared level, set where the level is declared. The Feature level keeps the instance-wide Feature term. [...] \|" | `recommendation.md` | Proposed: every level, including the leaf and the second level, carries its unit name and item name; today's Team, Work Item, Portfolio and Feature terms become the names of the two seeded levels. | Maintainer idea B3; Terminology has one key pair per fixed concept and no notion of a level (ADR-270 glossary). |
| "\| Migration \| None for two-level instances (no levels declared = today). [...] \|" | `recommendation.md` | Every install is migrated to two seeded levels (D3), with the second level's item types taken from all Portfolios' Feature types. | D3. |
| "\| Setup \| Portfolio settings: "Levels above {feature}" → add a level, pick types, name it. [...] \|" | `recommendation.md` | Levels are set up in Organisation (ADR-271 Decision 2); first run may be a guided set-up with templates (proposed). The per-level counts stay. | D1 point 1; ADR-271; maintainer ideas B1, B2. |
| "A two-level user sees nothing new. One action, "Add a level above {feature}", reveals the rest; a level page appears only once a level exists" | `diverge/taste-evaluation.md`, T3 | A two-level user's forecasts, metrics and Deliveries behave as today, but they will see their two levels in Organisation and, if B3 is taken, find the Team and Portfolio names there instead of under Terminology. | Behaviour stays (DISCOVER constraint C5); the surface changes. |
| "The answer is not to build Option 3 now (2.85, highest cost) but to let Option 1 grow into it." | `recommendation.md`, Dissenting case | The installation-wide model is chosen now. Its cost is managed by splitting: behaviour-free generalisation in Epic 6264, behaviour in this Epic family. | D1; maintainer input on scope (2026-11-02). |
| "If Customer B says the same on Monday, the recommendation should become **Option 1 plus a per-Portfolio "home level"**." | `recommendation.md`, Dissenting case | Which level someone sees first is navigation per person, not a setting of a Portfolio (ADR-271 Decision 5). Still open until the Customer B session. | ADR-270 Decision 4: hiding what someone may not see is Access, choosing what they see first is navigation. |
| "**Key assumption**: an organisation has one shared structure across its Teams and Portfolios (per connection)." | `diverge/options-raw.md`, Option 3 | One structure per installation, not per connection. Whether type and state defaults need a per-tracker layer stays open (ADR-270 "Left open"). | Board, interlude: "Usually there is one tracker". |
| "**2. Org default, local override** \| Work Item types · Feature types · state mapping · [...]" | `../story-6357-s01-bounded-contexts-context-map/event-storming/board.md`, interlude; ADR-270 settings buckets | Item types are owned by the level, and a unit only narrows them to a subset. State mapping is local to the unit, with no organisation default. | D12, D13. ADR-270's bucket table and ARCHITECTURE.md §4 must be updated in the same feature. |
| "Premium boundary \| Candidate: the Feature level and today's Parent column stay free; declared levels above are Premium [...] Open question below for prospects" | `recommendation.md` | Every level above the second is Premium; the free tier has no upper levels. | D15. |
| "Conditions before DISCUSS: OA1 and OA3 answered (names or counts), and Customer B asked what they need at the Business Epic level." | this file, DISCOVER decision gate | DISCUSS starts before the Customer B session, for scope and split only. Nothing that depends on Customer B is locked. | Maintainer, 2026-11-02. |

---

## Wave: DISCUSS / [REF] Scope Assessment

### Oversize heuristics

| Signal | Evidence | Verdict |
|---|---|---|
| More than 10 user stories | Settings split (2–3), levels with naming and migration (3–4), upper-level forecasts and flow (3–4), per-connector fetch (Jira, Azure DevOps, Linear, CSV: 4), guided set-up and templates (3–4), unit page and landing level (3+) | **Oversized**: about 20–25 |
| More than 3 bounded contexts | Organisation set-up, Tracker integration, Work Items, Forecasting, Flow metrics, Promises, Access, Licensing (ADR-270) | **Oversized**: 8 |
| Walking skeleton needs more than 5 integration points | Level set-up → connector fetch per level → parent attach per level → composed forecast → upper-level flow metrics → a page to read it on | **Oversized**: 6 |
| Effort over 2 weeks | Upper levels alone touch fetch, storage, forecasting and UI across four connectors | **Oversized** |
| Independent outcomes that could ship apart | Settings split; levels above the Feature; guided set-up; one unit page with a landing level; Deliveries on upper levels | **Oversized**: 5 |

**Verdict: oversized on all five signals.** The DIVERGE scope (levels on one Portfolio) was already large; the
event storming widened it to the organisation's whole structure. Split before journeys or stories are written.

### Where behaviour-free ends and behaviour begins

The test: does a user, an API client (the CLI or MCP server) or an existing test see any difference?

- **Behaviour-free, so Epic 6264 can do it.** Re-shaping storage and code so today's Team and Portfolio are units
  on two levels. A Delivery pointing at "a unit on a non-leaf level" while only one such level exists. Item rows
  carrying a level number instead of the flag that marks a Feature's parent row. The data step of the migration
  (D3): the second level's item types become an organisation default equal to the union of the Portfolios'
  Feature types, while each Portfolio keeps its own list as its override. That is the existing
  "follows the default or set here" pattern, so no Portfolio changes what it fetches. Routes, payloads and pixels
  stay the same.
- **Behaviour, so this Epic family does it.** Anything a person can see or do: a levels list in Organisation, even
  with only the two seeded levels; names moving from Terminology to the levels; a third level, its items, its
  composed dates and flow metrics; templates and the guided set-up; Deliveries on a third level; a new unit page.
  A level exposed on the public API is behaviour too, because the Lighthouse clients read it.
- **The grey zone is the migration.** Its data step is behaviour-free; showing the result is not. So the migration
  lands with whichever piece of work first builds the level, and the other side builds on it.

### Proposed Epic split (DRAFT — for maintainer walk-through)

Summary, in the proposed order:

| # | Candidate | Value alone, for whom | Contexts touched | ADR-271 step | Depends on (earlier only) | Home |
|---|---|---|---|---|---|---|
| A | Organisation, Access and System settings | config-admin finds "how we work" apart from running the instance; whoever administers the server stops wading through Terminology | none in the domain; UI surfaces of Organisation set-up, Access, Tracker integration (connections), Licensing, platform lane | U1 | nothing | 6455 family (Epic or first Story, Q3) |
| B | Levels above the Feature | Customers A and B (and SAFe and Flight Levels setups) get a real "likely by" date and flow metrics at Change or Business Epic level | Organisation set-up, Tracker integration, Work Items, Forecasting, Flow metrics, Access, Licensing | towards U4 (keeps Team and Portfolio pages parallel); levels live in Organisation | A soft (gives levels their home) | 6455 feature work, the core |
| C | Guided set-up with structure templates | forecasting-prospect and config-admin get the structure right on the first run, the failure Customer A hit in evaluation | Organisation set-up (UI only) | U5, structure part | B | 6455 family, its own Epic |
| D | One page per unit, landing on your level | everyone reads any level the same way; leaders open on their level | Organisation set-up, Access (kept apart from landing) | U4, Decision 5 | B; the Customer B session | 6455 family, its own Epic, later |
| E | Deliveries on any level above the Team | a programme board promises a set of Changes the way Deliveries promise Features today | Promises, Forecasting | Decision 1 (Deliveries tab where Deliveries hang off) | B; Epic 6264 "units on levels" | 6455 family, small, after 6264 |
| F | Organisation defaults with a local override (state mapping, SLE, staleness …) | config-admin sets "how we work" once instead of per Team | Organisation set-up, Tracker integration | U2, U3 | A | needs its own Epic, outside 6455 |
| R1 | Package Organisation set-up (exists, #6468) | developers | Organisation set-up | none | Metrics pilot (S02) | Epic 6264 |
| R2 | Units on levels, two levels only (proposed new Story) | developers; makes D and E small | Organisation set-up, Promises | none | R1, Package Promises (S03d); B if B builds the level first | Epic 6264 |
| R3 | One item model with a level (proposed new Story) | developers; ADR-270's "one item model" | Work Items | none | Package Work Items (S03b), forecasts off the Feature (S13) | Epic 6264 |

**A. Organisation, Access and System settings.**
IN: split today's System Settings tabs by who decides (ADR-271 Decision 2), moving each existing setting
unchanged, with the sketch and the maintainer's yes before building. OUT: any new setting, levels, the shared
default-or-override control, mapping. Size: 1–2 Stories, a few days. Can start now; nothing in it depends on
Customer B.

**B. Levels above the Feature.**
IN: levels defined once in Organisation, each with an owning-unit name, an item name, its tracker types and how
its items attach; the migration to two seeded levels (D3, the data step if Epic 6264 has not done it); adding a
third and further level; units on those levels and their items fetched per connector (Jira and Azure DevOps first,
Linear and CSV as later slices); composed "likely by" dates, with a visible count of default-sized parts; flow
metrics per level; the per-level setup counts. Context map: Organisation set-up publishes "level introduced"; the
level's items reach Work Items through the existing mapping path; Forecasting composes upward after its forecast
round. ADR-270's "levels above the Feature" stop being target-only, so the map and glossary are updated in the same
Epic. OUT: Deliveries on upper levels (D2), the unit page and landing level, templates, onboarding, many-to-many
and link-typed goal levels (OKR, SAFe Themes), reworking Feature WIP. Walking skeleton: a Customer-A-shaped Jira
structure (Story, Epic, Change) where one added level shows a Change with a composed date. That skeleton does not
depend on Customer B. If B's story map exceeds about ten Stories, Linear and CSV split out as their own Epic.

**C. Guided set-up with structure templates.**
IN: a first-run step that picks an initial structure (levels, names, item types) from a template such as today's
two levels, SAFe or Flight Levels, editable during the set-up and later in Organisation; it reuses the existing
onboarding stepper and wizard shell. OUT: state mapping and blocked rules in the interview (they wait for F), OKR
templates. Releasable once B has shipped.

**D. One page per unit, landing on your level.**
IN: Team and Portfolio pages become one unit page whose tabs depend on leaf or non-leaf; the Overview lists units
by level and opens on the person's level. OUT: anything Access-related beyond what exists. Its main question waits
for Customer B, so it is not scoped further now.

**E. Deliveries on any level above the Team.**
IN: a Delivery on a third or higher level, holding that level's items. OUT: the promise lifecycle (kept, missed,
renegotiated). Small once Epic 6264 has made a Delivery point at a unit on a non-leaf level.

**F. Organisation defaults with a local override.**
Listed because C's full interview and ADR-271's onboarding need it, but it is its own Epic: it changes how every
Team's settings behave and has value without levels.

**Ordering.** A, then B, then C. D after B and once Customer B's answers are in. E after B and Epic 6264's R2.
F whenever it is wanted, before C grows an interview about states. Every dependency points from a later candidate
to an earlier, finished one; none waits on a slice of a sibling.

**Recommended first Epic: A (settings split) to deliver, with B's DISCUSS continuing straight after the Customer
B session.** A is small, unblocked today, and gives levels their home, so B does not put them into System
Settings only to move them again. B is the Epic with the customer value and should follow without a gap.

### Questions for the maintainer

1. **Order against Epic 6264.** (a) Epic 6264 first: R1 and R2 make Team and Portfolio units on levels, then B
   builds on them; clean, but behind the test-infrastructure track and the Metrics pilot, so weeks before any
   customer value. (b) B first: B builds the level and the migration, keeping Team and Portfolio as they are and
   placing new code in the target layout; R1 and R2 later fold Team and Portfolio into units. (c) Pull R2 ahead of
   the Metrics pilot. **Recommendation: (b).** Customer value does not wait, and D2 already accepts Deliveries
   locked to the second level.
2. **Where do upper-level items live?** (a) Units all the way up: a unit on level 3 (for example a programme board)
   has its own query and page, reusing the Portfolio machinery, and its items' children are the second level's
   Features. (b) No unit above level 2 yet: upper levels are shown on each Portfolio. **Recommendation: (a)**,
   because pairing is decided (D1); (b) would rebuild the per-Portfolio stack the storming rejected. DESIGN must
   answer how a level-3 date stays as fresh as the level-2 dates it is built from.
3. **How is the settings split tracked?** (a) Its own small Epic, delivered first. (b) The first Story of B.
   (c) Folded into B's levels Story. **Recommendation: (a)**, because it has value without levels.
4. **Shape (a) installs in the migration.** Customer A configured Change as the Portfolio's Feature type, so D3
   would carry Change into the second level, where nothing has children. (a) Migrate as is; the setup counts show
   it and Organisation offers "move Change one level up". (b) Detect and move automatically. (c) Document only.
   **Recommendation: (a)**: no install changes behaviour without consent.
5. **Names per level (idea B3).** (a) In B, Team, Work Item, Portfolio and Feature move from Terminology into the
   two seeded levels, and new levels carry their own names. (b) Terminology keeps those four; only new levels get
   names on the level. **Recommendation: (a)**: one place per level name, and "Portfolio" stops being a standalone
   word.
6. **Leaf names.** (a) Keep "Team" and "Work Item" as the seeded user-facing names of the leaf level; renaming
   the leaf's item in code is Epic 6264's concern. (b) Pick new names now. **Recommendation: (a)**: it does not
   block B, and the user already renames both.
7. **Guided set-up scope.** (a) C covers structure only (levels, names, types, templates). (b) C also asks about
   states and blocked rules, which needs F first. **Recommendation: (a).**
8. **Premium line.** (a) All levels above the second are Premium. (b) The first level above the second is free,
   more are Premium. (c) All levels free; upper-level units count against the free tier's unit limit.
   **Recommendation: (b)**: an evaluating prospect like Customer A sees a Change date without a licence.
9. **After the Customer B session** (not to be answered now): the level a person lands on; Epics as the items
   directly above the leaf; whether the SAFe Feature level is shown. These decide D and part of B's UI, not B's
   walking skeleton.

Nothing is mirrored to the ADO board until the maintainer has walked through each candidate.

## Input for #6476 "One page per unit": the top bar (maintainer, 2026-11-14)

At the end of Epic 6473 the maintainer said the top bar (Overview, Features, Reports, Settings, and the icon row on
the right) is "not specifically well done" and should be looked at too, not only what sits under the Overview.
ADR-271 so far only plans the unit pages, the per-level Overview and a possible Deliveries entry (Decision 6); it says
nothing about the top bar as a whole. When #6476 reaches DISCUSS, take the top bar into its scope or split it into its
own item, and ask the maintainer what in it does not work for them.

## Maintainer decision, 2026-11-24: an item belongs to exactly one unit of the level above

Today a Feature can be in several Portfolios (many-to-many; `LighthouseAppContext.cs`, `Feature.Portfolios`). Going
forward, with levels, an item is mapped to **exactly one** owning unit of its level (one Portfolio, or whatever the
level above is called): appearing in several does not make sense. Not changed now; the levels work (#6474 /
#6455) designs it, including what happens when two units' queries return the same item and how today's
installations with shared Features are migrated.

Found while fixing Bug #6665 (former parent Features left on Team pages). That fix keeps today's many-to-many and
acts when a Feature leaves its **last** Portfolio; with one unit per item that rule becomes "leaves its unit".

## Input for #6455 DESIGN: the unit API once there is a third level (maintainer, 2026-11-29)

D9 left "how the API looks in a units-on-levels world" open. #6474 keeps `/teams` and `/portfolios` with their routes,
ids and payloads (its A-D8: a `/units` API now would move clients and UI for no user gain). That only works while there
are two levels: they are named views of the leaf level and the level above. A third level has no route of its own, and
one more controller pair per level does not scale, so **#6455 DESIGN decides the target unit API**, together with the
one-table question ADR-275 leaves open (one `Units` table with a (level, number) key) and the one-unit-per-item rule
above.

Direction the maintainer expects: unit routes keyed by level (for example `/levels/{levelId}/units/{unitId}` or
`/units?level=…`), next to the `/levels/{levelId}/…` resource #6474 already adds. Points to carry in:
- **Levels have stable ids, not ordinals, in the URL** (ADR-270 Decision 4: never "level 2" in code); the ordinal is a
  field, so URLs stay valid if a level is added below or between.
- **`/teams` and `/portfolios` are deprecated, not removed** (D9): they stay as aliases of the leaf level and the level
  above, removed on a schedule the maintainer sets.
- **The contract is the OpenAPI document** (ADR-288): CI's oasdiff refuses an unintended break, so the new routes and
  the deprecations land as a deliberate contract change, with a Lighthouse-Clients major version (as #6474 slice 14
  does for its 400).

## Input for #6455 DESIGN: Work Items state on the unit row (maintainer, 2026-12-05)

From Epic 6511 (S10 #6384, data ownership). `Teams.FetchFingerprint` is Work Items' state, but it sits on the Team row
that Organisation set-up owns, and Work Items writes it (`WorkItemService.cs:120`, through `IUnitStore`). The target is
a Work Items extension table keyed by unit id, like Forecasting's `LeafCapacity`. That is a schema change, so S10 leaves
it on its owner-only-writes exception list. The maintainer chose to resolve it here, because #6455 reshapes the unit
tables anyway: when Team and Portfolio become units on levels, place Work Items' per-unit refresh state in its own
table keyed by unit id, and remove the S10 exception list entry in the same change. (`Portfolios.ForecastInputFingerprint`
already goes with the contract step of #6474.)

## Input for #6455 DESIGN: references to Team and Portfolio left for this Epic (maintainer, 2026-12-10)

From Epic 6511 (S10 #6384). Removing these now would be done twice, because this Epic replaces Team and Portfolio. They
stay on S10's list of navigations into another context (`NavigationsIntoAnotherContext.cs`), which lets no new one in:
`WorkItem.Team`, `Feature.Portfolios`, `LeafCapacity.Team` and `DefaultSizeGuess.Portfolio`. `Portfolio.OwningTeam`
stays inside one context, so it is not on that list, and waits as well.

Also fix here: a Portfolio refresh reads that Portfolio's Features about five times, a constant number (S13 #6395).
General unit handling is the natural place to read them once.

## Wave: DISCUSS / [REF] Levels, as many as needed (2026-12-11)

This section completes the DISCUSS for #6455 and wins over anything above it that says otherwise. Waves run up to
DEVOPS; DELIVER is not started.

**The request, unchanged** (maintainer, 2026-12-11):

> epic 6455. Docs only: stop before DELIVER. Epic 6511 is being delivered in the main checkout, so leave its files
> alone. when we create stories, put them in state Next pls

**Job** (unchanged, `diverge/job-analysis.md`): when my organization promises at levels above the items my Teams work
on, I want each level to show when its items are likely to land and how that level flows, so I can answer at the level
the question is asked.

### Decisions (maintainer, 2026-12-11)

| # | Decision | Status |
|---|---|---|
| D35 | **One leaf level (required) and 0..n levels above it.** Every level above the leaf works the same and has the same configuration. The number is not capped; "as dynamic as needed". | Confirmed |
| D36 | **No "Portfolio" in code after this Epic.** It is the seeded name of the first level above the leaf, nothing more. | Confirmed |
| D37 | **One item, one unit, on every level**, including today's Portfolios. Two units that read the same item: the first keeps it. On upgrade that is the lowest id; later it is the unit that holds it, for as long as its query returns it. The other unit says so. | Confirmed |
| D38 | **The default size counts items of the level below**, and each unit sets it as a Portfolio does today: a fixed number, a percentile of its history, or the estimate field. | Confirmed |
| D39 | **Deliveries on every level above the leaf.** This Epic absorbs #6477. | Confirmed |
| D40 | **No help for restructuring.** Moving a type to another level is done by hand: no guided move, no docs page for it. | Confirmed |
| D41 | **One Epic, several nwdes features.** The maintainer chose three. D35 to D39 grew the scope to four. Stories for A and B are created now; C and D follow after DESIGN. | Confirmed for A and B; C and D **Proposed** |
| D42 | **A level can be added anywhere above the Teams**, on top or between two levels. Units above an inserted level keep their settings and history. | Confirmed |
| D43 | **Dates are blended level by level.** A level 3 item (a Change) blends the forecasts of its level 2 items (its Epics), which come from the Teams' real throughput. A Delivery on level 3 holds and blends Changes. | Confirmed |

**Superseded.** D2 and D11's "Deliveries stay on the second level" (by D39). ADR-275's two unit tables stay true until
DESIGN replaces them (D36). The 2026-11-24 note "not changed now" (by D37). #6477's separate delivery (by D39); its
board state is the maintainer's.

**Still binding.** D9 (today's public routes are deprecated, not removed), D15 (every level above the second is
Premium), D18 (one parent per item), D19 (a missing parent is fine), D22, D23, D25, D26, D28, D33. Migrations are
expand-only.

### Where a level's position still matters

D35 makes levels above the leaf equal in configuration. Four things still depend on position, and DESIGN must not hide
them:

| What | Why | Rule |
|---|---|---|
| Feature WIP and the simulation's "Features at once" | Teams work on their direct parent items | Stays at the level right above the leaf (D1) |
| The free tier | D15 | One unit on the first level above the leaf; none higher |
| Which tracker can fill a level | ServiceNow has no Portfolio; Linear has a fixed hierarchy | Per connection, shown on Connection mapping |
| The date's source | Throughput exists only at the leaf | Every upper date comes from the Teams' work beneath it |

**Date rule for DESIGN (D43; maintainer, 2026-12-11: one general way that bubbles up).** One calculation serves every
level and every Delivery:

1. **Every item's forecast is kept per Team**, as a Feature's is today (`ItemForecast`).
2. **Blending items takes, per Team, the latest of that Team's forecasts.** The result is again one forecast per
   Team, so the level above can blend it the same way, for any number of levels. `DeliveryCompletionForecast` does
   this step today; it becomes the shared one.
3. **The Teams are combined into one date only for display**, never before passing it up. Combining earlier loses
   which Team is behind a number, counts one Team as several independent ones, and makes the date too late.

Blending level by level therefore gives the same date as blending all Features beneath directly, which is a property
the tests can check.

**One place in code (maintainer, 2026-12-11; input for DESIGN).** The date rule lives in one immutable value object in
Forecasting, not in Deliveries or in a level. It holds one forecast per Team, or "cannot be forecast", and does two
things: blend several into one of the same kind, and combine the Teams into the date shown. No Story builds it yet
(S08-F3 #6784 does not). Today the rule is spread over `ItemForecast` (per Team), `DeliveryCompletionForecast` (blend),
`AggregatedWhenForecast` (combine), and a "cannot be forecast" check made in both `Delivery` and
`DeliveryCompletionForecast`. Proposed: build it first in B2 (#6842) as behavior-free prefactoring, with Deliveries as
its first user, so their unchanged dates prove it before a level uses it. Open for DESIGN: its name, and whether
forecast start dates blend through it too.

### Journey (to be)

1. A System Admin opens Organization → Structure & terms and adds a level, on top or between two levels, naming its unit and item.
   *Without Premium: refused, naming Premium → the structure stays as it was.*
2. They tick the level's types per connection on Connection mapping. *Type on two levels: today's warning.*
3. They create a unit on the new level. *No type ticked: today's save blocker → back to step 2.*
4. The unit refreshes and lists its items with dates. *Item already in another unit: the page names that unit → narrow
   one of the two queries. Children missing: counts in step 5.*
5. They see how many items do not reach the next level → fix the parent source or the tracker → step 4.
6. A forecaster reads dates, metrics and Deliveries at the level the question was asked.

Emotion: Customer A's "I cannot show these to anyone" is the only supplied account; otherwise not supplied.

### Features and slices (Proposed)

Maintainer, 2026-12-11: goal of the Epic checked and confirmed. 16 slices. nwdes takes five per feature, hence four features, each complete before the next starts.

| Slice | What someone observes | Needs | Size |
|---|---|---|---|
| **A. One kind of unit above the Teams** (still two levels) | | | |
| A1 | A Feature that two Portfolios read belongs to one; the other names the owner. After the upgrade, System Admins see which Features moved | #6785 (S08-F4) | M |
| A2 | An API client reads and changes any unit through one set of routes; `/teams` and `/portfolios` still answer, marked deprecated | A1, #6714 | L |
| A3 | A unit above the Teams opens at one kind of address; old links and bookmarks redirect. "Portfolio" is gone from the code | A2 | L |
| **B. As many levels as needed** (Jira, Azure DevOps) | | | |
| B1 | **Walking skeleton.** A Premium System Admin adds a level anywhere above the Teams, creates a unit on it, and its page lists its items from the tracker. A further level works the same way | A3 | L |
| B2 | Those items show a "likely by" date blended from the level below (D43) | B1 | M |
| B3 | An item with nothing beneath it takes its unit's default size, in items of the level below, and is marked as a guess | B2 | M |
| B4 | Each connection sets how items find their parent, per level | B1 | M |
| B5 | Each unit shows how many items have no parent on the next level | B1 | S |
| **C. Everything a unit has, on every level** | | | |
| C1 | Flow metrics and their history on an upper unit | B1 | M |
| C2 | Roles and Reports on an upper unit | B1 | M |
| C3 | Deliveries on an upper unit, holding that level's items (absorbs #6477) | B2 | L |
| C4 | The top level can be removed while empty; a lapsed licence keeps upper levels readable or not (Open, Q2) | B1 | M |
| C5 | The Overview lists units by level; the set-up sentence names all levels | B1 | S |
| **D. Every tracker and client** | | | |
| D1 | Linear initiatives fill the first level above Projects | B2 | M |
| D2 | A CSV file carries items of any level | B2 | M |
| D3 | CLI and MCP read and change units on any level (major version) | A2, B1 | M |

A1 is not a walking skeleton; B1 is the Epic's. A goes first because D36 asks for one kind of unit, and building B
beside today's Portfolio would build it twice. DESIGN decides the prefactoring inside A2, A3 and B1, and may propose
smaller cuts: L means more than a day.

### Sad paths

Promises (the request or a decision states them):

| Slice | Sad path | Outcome |
|---|---|---|
| A1 | Two units read the same item | The holder keeps it; the other names the owner |
| A1 | A Delivery in the losing Portfolio holds a moved Feature | It leaves that Delivery; the upgrade note names the Delivery |
| A2, A3 | Old route or bookmark | Still works (D9) |
| B1 | Adding a level above the second without Premium | Refused, naming Premium (D15) |
| B2 | A Team beneath an item cannot be forecast | No date, as on a Delivery today |
| B3 | No children | Default size, marked as a guess (D38) |
| B5 | No parent | Counted, never hidden (D19) |
| C4 | Removing a level that holds units | Refused, as today |

Exploration was not run for any value. A1 is the only one with a race (two refreshes claiming one item); DESIGN models
it. The rest reuse behaviour that exists and is tested at two levels.

### Open questions (owner: maintainer)

| # | Question | Recommendation |
|---|---|---|
| Q2 | Premium lapses while upper levels exist: what happens to them? | Decide at C4's sketch; check what extra Portfolios do today |
| Q3 | The holder's query stops returning a shared item: does the other unit get it at once, or at its next refresh? | Next refresh |

Suggestions, not in scope: the guided set-up (#6475), one page for Teams and upper units (#6476), the chain check
(#6560), landing on your own level.

### Improvement items (backlog check, 2026-12-11)

| Item | When | Why | State |
|---|---|---|---|
| #6785 S08-F4 A Delivery refers to its Features by id | Before A1 | A1 moves Features between units and Deliveries | Next (Epic 6511) |
| #6714 OpenAPI document checked in CI | Before A2 | A2 changes the public contract on purpose | New |
| #6378 S07b, #6386 S12a metrics | Before C1 | C1 would extend the Team/Portfolio split they remove | New |
| #6377 S07a split `WorkItemService` (1,570 lines) | During A3 or B1 | The refresh of every level goes through it | New |

Based on the briefs of S07a, S07b and S12a and on #6714's description; the other open items were judged by title only.
The maintainer has not picked any yet.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | Yes. Adding a level: System Admin (as today). Unit roles must cover any level, not only Team and Portfolio (C2). All through `IRbacAdministrationService` and `useRbac()`. |
| Lighthouse-Clients CLI / MCP | Yes: D3, major version. A2 keeps the old routes answering until then. |
| Website marketing surface | Yes: 6474 deferred "n-level hierarchies" to this Epic. Page and asset are decided at finalize. |
| Context map | Organisation set-up (levels, units: heavy), Work Items (ownership, refresh, default size), Forecasting (dates upward), Promises (Deliveries per level), Flow metrics, Access, Licensing, Reports, Tracker integration. New event: `LevelIntroduced`, reserved in ADR-270; DESIGN decides whether an item changing unit is one too. New terms: none; "Portfolio" stops being a concept. UI surface: Organization (levels), the unit's page (everything else), Overview (C5). ADR-270 and `ARCHITECTURE.md` §4 change with the slices. |

## Wave: DESIGN / [REF] Maintainer decisions (2026-12-11)

These win over the drafts in `design/`, which the architect revises once the A and B questions are answered.

| # | Decision |
|---|---|
| DD1 | **One `Units` table for every unit, keyed by (level id, unit id).** Team 3 becomes (1, 3) and Portfolio 3 becomes (2, 3) (level ids: DD14), so no unit id, link, role, report or history entry changes. The level part is a fixed internal id, so inserting a level changes no keys. Replaces draft ADR-293's "keep the Portfolios table". It is the first step of feature A, with no visible change, once Epic 6511 is done with the same code. |
| DD2 | **The old `Teams` and `Portfolios` tables stay as a snapshot that nothing reads or writes.** Going back a release means restoring the backup taken before the upgrade. Re-pointing the foreign keys is a deliberate exception to "migrations are expand-only"; the release notes must say to back up first. |
| DD3 | **At the Epic's wrap-up, create a reminder Story** to drop the two old tables a few weeks later. |
| DD4 | **"Portfolio" leaves the code gradually, as files are touched.** New code uses the new words; no big rename and no automated check on the word (a list of about 300 files edited in nearly every commit costs more than it gives). See DD21. |
| DD5 | **Features with the same key on two connections stay one Feature**, as today (D26). With one unit per item, one of the two units then loses it; accepted. The draft's slice A1 falls away. |
| DD6 | **Only the next level counts.** An item's children are the items of the level directly below that name it as parent. Inserting an empty level therefore takes the dates and Delivery forecasts from the units above it until the new level is filled. Replaces the draft's "children by link". |
| DD8 | **No safeguards for reconfiguration in progress.** Showing wrong numbers for a short time while people reconfigure is acceptable; no effort goes into that case. |
| DD9 | **No default size above level 2** (the level right above the Teams). An item on level 3 or higher with no children gets no forecast, and the default-size settings do not appear there. Replaces D38, slice B3 and the former DD7 (which kept the number after an insert). |
| DD10 | **The order the Teams work in is always decided by level 2.** Higher levels do not change it. |
| DD11 | **One part without a forecast means no date, and the gap is named.** "No forecast: 1 Change has no Epics." The same rule as Deliveries today, on every level and for every Delivery. The shared value object holds either a forecast or the list of reasons there is none; blending collects the reasons. This replaces the check made twice today. |
| DD12 | **A Work Item that two Teams read counts for both, as today, with a warning in the log.** "One item, one unit" (D37) covers the levels above the Teams. The warning shows up under Recent problems in the Task Manager by itself; proposed: one per Team refresh with a count, because that list keeps 200 entries. |
| DD13 | **Archived Deliveries keep every Feature they had**, also one that now belongs to another unit. A Feature that moves leaves only the active Deliveries of the unit that lost it. |
| DD14 | **A unit's address is `/levels/{level id}/units/{unit id}`, both numbers.** Not `/levels/Team`, because Team is a term people rename. The level id is given once and never changes: Teams 1, today's Portfolios 2, each new level the next number. It is not the position, which changes when a level is inserted. `/teams` and `/portfolios` keep answering, deprecated. |
| DD15 | **Slice A1 (numeric level addresses) is delivered before the next release**, which waits for it. The text addresses of #6474 (`/levels/Team/...`) have not shipped (last release v26.11.28.7, 2026-11-28; the routes came on 2026-12-01), so they change without staying supported. |
| DD16 | **DD11 also holds on level 2.** A Feature with no Work Items and no default size means no date for a Delivery that holds it, with the reason named. Today such a Feature is ignored, so some existing Deliveries lose their date at the upgrade; the release notes say so. A finished item without children counts as done. |
| DD17 | **The `Units` upgrade has a short outage, once.** The old version is stopped before the new one starts: the Helm chart does it, and the release notes tell people with their own Kubernetes set-up to do the same. A one-time exception to the zero-downtime promise in the docs. |
| DD18 | **Progress and Delivery burndowns count the items of the level directly below.** A Change with 4 Epics, 2 of them done, is at 2 of 4, however many Work Items are beneath. Level 2 keeps counting Work Items, as today. Dates are still built from the Work Items. |
| DD19 | **Without Premium, the free upper unit is the one on the level right above the Teams**, whatever that level is. Units on higher levels stay readable but do not refresh. |
| DD20 | **Two Linear Portfolios on one connection: the first keeps all projects, the second becomes empty.** Linear has no query to narrow. Accepted; no filter is added. |
| DD21 | **"Portfolio" does not have to be gone when this Epic ends.** It leaves the code as files are touched, also in the weeks after. The wrap-up notes what is left; there is no clean-up slice (the design's D5 falls away). Softens D36 and DD4: what must hold at the end is that new levels do not depend on the word. |
| DD22 | **One new, empty item removing the date of a Delivery that holds it is accepted**, also in Deliveries filled by a rule (follows from DD9 and DD11). |
| DD23 | **Epic #6477 is removed** (maintainer, 2026-12-11). This Epic's slices C3 and C4 cover Deliveries on every level. |
| DD24 | **One `Unit` class, no separate state for Teams and Portfolios.** `Team` and `Portfolio` stay as empty subclasses until the files naming them are touched. Each module keeps its own settings for a unit under the key (level id, unit id); there is no settings table or module of its own. |
| DD25 | **`Throughput` becomes a value object in this Epic** (slice P1): Flow metrics owns the history, Forecasting the window and filter. More generally, code that a slice already changes moves to the module it belongs to, as separate behavior-free commits, and nothing beyond that. |
| DD26 | **The count of items without a parent (B5) stays minimal**: one number per unit. Epic #6560 "Chain check" extends it. |
| DD27 | **Write-back on higher levels moves to Epic #6349** (2026-12-11). Which fields are written on which level, and additional fields defined once and then per level, change with that Epic's settings model. This Epic keeps write-back for Teams and Portfolios (levels 1 and 2) exactly as today; a unit on a higher level gets forecasts but writes nothing back. Slice D4 and Story #6861 are removed; the scope and the old D4 design are in Epic #6349's description. The docs of feature D say that write-back covers Teams and Portfolios. |
| DD28 | **Nothing new is specific to Teams or Portfolios at the API** (maintainer, 2026-12-12). Each area (the unit, metrics, members, reports, Deliveries) gets one controller that takes a unit at `/levels/{level id}/units/{unit id}/...`, on ports per capability. A metric that only exists on the Teams level answers for level 1 and refuses the others. Each route sits with the module that owns its answer: the forecast throughput (window, rules, status, which P1 moved to Forecasting) likely belongs to a Forecasting controller, not the metrics one; #6386's DESIGN decides route by route. `TeamController`, `PortfolioController`, `TeamMetricsController`, `PortfolioMetricsController` and the other Team and Portfolio classes only forward to the unit controllers, deprecated, until a later major version removes them. **#6386 refactors toward the unit controllers, not the Team and Portfolio ones**: logic moves out of the two metrics controllers into the capability ports the unit metrics controller of C1 uses, and nothing is polished in a class that will only forward. At the Epic's wrap-up, a reminder Story to remove the deprecated routes (with DD3). |
| DD29 | **D3 (#6860) stays minimal: the CLI and MCP server keep working on Teams and Portfolios (levels 1 and 2) only** (maintainer, 2026-12-19). The clients are revamped in Epic #6749, so adapting them to every level now would be lost effort. D3 only makes sure the routes and wire fields the clients use still answer for levels 1 and 2 after features A to C, and fixes the clients where they do not. Units on level 3 and up are not reachable from the clients until #6749. No major version of the clients unless a used route or field had to change. |

**Stories (2026-12-11), all in Next:** P: A1 #6846, P1 #6847, P2 #6848, P3 #6849. A: A2 #6850, A3 #6838, A4 #6839, A5 #6840. B: B1 #6851,
B2 #6841, B3 #6852, B4 #6842, B5 #6844. C: C1 to C5 #6853 to #6857. D: D1 to D3 #6858 to #6860. Removed: #6843, #6845, #6861 (D4, moved to Epic #6349, DD27). The slice letters
in "Levels, as many as needed" are the earlier ones; `design/design.md` has the current list.

**At the wrap-up:** the reminder Story for the old tables (DD3), the removal of the deprecated Team and Portfolio routes (DD28), which goes into Epic #6749 "Connect your LLM to Lighthouse in one minute": that Epic changes the MCP server and may retire the CLI, the two clients of those routes, so the routes go with them (maintainer, 2026-12-13); a Story under #6749, not a reminder Story here, and a note on where "Portfolio" is still in the code (DD21), and a standing reminder in `CLAUDE.md`: a change that touches a Team or Portfolio name in code renames it to leaf unit / upper unit, for as long as those words remain spread over the codebase (maintainer, 2026-12-13).

## Wave: DEVOPS / [REF] Upgrade and usage data (2026-12-11)

Only A2 changes how Lighthouse is run: its migration moves Teams and Portfolios into one table. The other slices add no service,
no environment and no set-up step. Facts below were read in the code; nothing was run. The maintainer agreed to DO1 to DO5 on 2026-12-11.

### The upgrade (slice A2)

| # | Found | Decided |
|---|---|---|
| DO1 | Kubernetes stops a start that takes over 150 seconds (`deployment-api.yaml`: 30 tries, 5 seconds apart). The migration runs before the web server starts (`Program.cs:116-131`), so no health check answers meanwhile. On Postgres a stopped migration is undone and starts over, so a slow one **never finishes**. | The chart allows 30 minutes to start (`failureThreshold: 360`). A normal start is not slower. Goes in the same chart version as A2. |
| DO2 | DD17 sets `Recreate` for one chart version. Somebody who skips that version gets the rolling update, with the old copy running beside the migration. | Keep `Recreate` until the reminder Story (DD3), so until then every chart upgrade has a short outage. The docs tell anyone jumping past it to scale to zero first. |
| DO3 | `helm rollback` without restoring the backup **looks fine and is wrong**: the old release finds its old tables, shows Teams and Portfolios as they were at the upgrade, and saves into tables the new release never reads. | Documentation and release notes: go back, then restore the backup at once. No code. |
| DO4 | The Database page only works in a running Lighthouse. If a SQLite upgrade breaks off half-way, it may not start. | Documentation: install the previous release, move the database file away but **keep the key folder**, start, restore. A backup does not hold the key. |

Restoring an old backup into the new release works: the restore replaces the whole database and then migrates it.

**To check in A2, not checked yet:** switching a running Deployment to `Recreate`. Kubernetes refuses `Recreate` while the
rolling-update settings it filled in itself are still there, and whether Helm and Argo CD remove them has to be seen on a cluster.

| Check | How |
|---|---|
| Chart | `helm unittest -f 'tests/unit/*.yaml' ./chart`, with a test for the strategy and the start limit |
| Switch to `Recreate` | a new scenario in `chart/tests/upgrade-path/run.sh`. Its scenarios run the **old** app on both charts, so they say nothing about the migration |
| Migration | the tests in `design/design.md` (seeded SQLite file, shared Postgres), and once by hand on a copy of a real database, timed |

How to tell it worked: `/health/ready` answers, and the Overview shows as many Teams and Portfolios as before. The person upgrading
watches this; Lighthouse has no central monitoring of installations.

### Usage data

| # | Decided |
|---|---|
| DO5 | **Levels being added and removed are counted, both in slice B1.** New event `LevelAdded` = 36; the existing `LevelRemoved` = 35, which carries nothing today, gains the same property: **the level's place as a plain number**, counted from the Teams (Teams are 1, so it is 2 or more). Sent when a System Admin did it and the server accepted it. Never the level's name or id. |

- The place, not the id: ids are given in the order levels are added, so they do not say where a level is. Teams are always first and cannot be added.
- A level inserted between two others reports the place it lands on: one put between Teams and Portfolios is 2.
- A removed level reports the place it had. Until C5 only level 2 can be removed, so until then that is always 2.
- **A plain number is the maintainer's exception** to "a property is a closed list, never a count". The server accepts only a whole number
  from 2 up, and B1 has to teach the event shapes, which know only fixed words, to allow it.
- It also counts adding the second level back, which `docs/settings/usagedata.md` says today is never reported. B1 lists the event there,
  corrects the `LevelRemoved` row and the counts.
- **What it cannot tell:** whether anyone creates units on the level, or comes back to them.
- **The addresses sent stay** `/teams/:id/...` and `/portfolios/:id/...`, also after A5 changes the app's own addresses, so counts stay
  comparable. `PortfolioCreated` and the other Portfolio events then mean any unit above the Teams; A5 and B2 correct their wording in the docs.
- **All other slices: N/A.** P, A and B3 bring no new action; B2, B4 and B5 use the levels B1 counts; C and D extend things already counted.

## Wave: DELIVER / [REF] Maintainer decisions before feature A (2026-12-12)

| # | Decision |
|---|---|
| DL1 | **The timed run on a real database uses the curated dev backup** (`Restore-DbBackup.ps1`, months of recorded history). A2 copies it out of the checkout, runs the migration on it on SQLite and on the shared Postgres, times both, and compares the number of Teams and Portfolios before and after. This settles DEVOPS' "once by hand on a copy of a real database". |
| DL2 | **The switch to `Recreate` is checked on a local `kind` cluster with Helm during A2**: an upgrade from the current chart to A2's chart on a running Deployment. Argo CD stays unchecked; A2's docs say so. |
| DL3 | **Rigor of feature A**: A2 and A3 thorough (opus crafts, sonnet reviews), A4 and A5 standard (sonnet crafts, haiku reviews). |
| DL4 | **Sketches approved** (design.md, section 14): A5 (every unit page at `/levels/{level}/units/{unit}/...`, Teams too; `/teams/7/...` and `/portfolios/7/...` redirect), B1 (today's `LevelsBox`: "+" adds a level above its row; Remove only on an empty top level), B2 Overview (one table per level, highest first, each with its own Add), and the unit page of B2, B4 and B5 (Progress counts the items one level below; no date names its reason; the tabs of C come with their slices). The A3 note was approved on 2026-12-11. Still to sketch: C and D. |
| DL5 | **A unit page looks the same on every level above the Teams** once this Epic is done: a level-2 page (Portfolio) and a level-3 page (Change) differ only where the design says so, no default-size settings above level 2 (DD9) and write-back only on levels 1 and 2 until Epic #6349 (DD27). Progress follows one rule everywhere: the items of the level directly below, which on level 2 are the Work Items. |
| DL6 | **Delivery stays serial**: one slice at a time. Only the preparation of the improvement Stories runs beside it, in its own worktree: #6377 from 2026-12-12 (beside feature P's close and A2), #6714 beside A3, #6386 beside B5. |
| DL7 | **Every file a slice creates or touches uses the level words** (maintainer, 2026-12-13): *leaf unit* (`Leaf…`) for the Teams level, *upper unit* (`Upper…`) for any unit above it; "unit" alone means a unit on any level, Teams included. No new name contains Team or Portfolio, and a Team or Portfolio name the slice touches is renamed. Exceptions: user-visible copy (the configurable terms), log text tests assert by fragment, deprecated routes, wire fields and stored names. A rename that spreads far beyond the slice goes on the wrap-up list. |

## Wave: DELIVER / [REF] Slice A2: findings and host decisions (2026-12-12)

**DL1, the timed upgrade on real data.** The build of A2's code started once against a copy of each database and was
stopped as soon as `/health/ready` answered. Nothing ran against the originals.

| Database | Units before | Units after | Migration | Ready after start |
|---|---|---|---|---|
| SQLite: the curated dev backup (`DB_Backup`, months of recorded history) | 3 Teams, 3 Portfolios | 3 Teams, 3 Portfolios in `Units` | about 2 s | about 4 s |
| Postgres: a copy of the shared container's `lighthouse` database (20 MB) | 4 Teams, 3 Portfolios | 4 Teams, 3 Portfolios in `Units` | about 1 s | about 3 s |

Far below the 5-minute line that would have stopped the slice, and below the chart's old 150-second start limit, which the
chart raises anyway (DO1). The backup's stored credentials could not be read with the local dev key ring, so the SQLite copy
was started with `Encryption__StartEvenIfNothingStoredCanBeRead=true`; that changes nothing the migration does.

On SQLite, EF prints one warning per hand-written statement that runs while a table rebuild is pending (39 of them) and one
that an operation of `MoveUnitsIntoOneTable` cannot run in a transaction. The upgrade oracle checks the result on both
providers, so they are noise, but a person upgrading sees them once in the log. The docs' advice for an upgrade that breaks
off half-way on SQLite (DO4) covers the second.

**Host decisions taken in craft**

| # | Decision |
|---|---|
| DA1 | A level no structure holds is named by its number in a refusal ("There is no level 3"). Since feature P a client names a level by its number, so the refusal echoes what it was given. Three test assertions moved from the old words to the number. |
| DA2 | `LevelId` lives in the Models (shared kernel), beside `UnitId`, not in Organisation set-up's contracts: the Models and three modules' Domains hold it, and the layer rules allow them to reach only the Models. |
| DA3 | The fetch fingerprint does not include a unit's level: it never changes on a refresh, and including it would make every unit fetch again after the upgrade. |
| DA4 | The forecast-input store keeps one insert, which is itself its compare-and-set (`INSERT ... SELECT ... FROM "Units" ... ON CONFLICT DO NOTHING`), instead of losing its raw insert as the design said. An EF add and save would commit a forecast run's unsaved results early, and a first record from nothing must succeed exactly once. Forgetting the inputs first gives every Portfolio a record, so a run that read nothing can never be trusted afterwards. |
| DA5 | Upgrade tests that roll back to an old schema write that schema's rows themselves (`OldSchemaRows`), and `HistoricalSchemaPatch` is gone: such a test describes the schema it migrates from, not today's model. Where a test compares a stored fetch fingerprint across the upgrade, the helper copies today's stored values into the old columns, so the fingerprint stays the same. |
| DA6 | New units in demo and fixture data draw from the one counter, so tests that named a Portfolio by its old number now use the counter's number; every recorded value stays the same. |
| DA7 | **DL2's check on `kind` (Kubernetes 1.34, Helm 4.3.0).** Helm 4 upgrades with server-side apply, and Kubernetes refuses to switch such a running Deployment to `Recreate` (`spec.strategy.rollingUpdate: Forbidden`); `rollingUpdate: null` in the chart does not help. A rolling update with no extra pod and every pod allowed down was tried instead and refuted: the new pod starts while the old one is still stopping, for up to 30 s. **The maintainer chose `Recreate` plus a documented one-time `kubectl patch` of the API Deployment before the first upgrade of an existing install**; later upgrades and new installs need nothing. A `kind` scenario checks that two API pods never exist at once during the upgrade; it is red without the patch and green with it. Argo CD stays unchecked. |

## Wave: DELIVER / [REF] Slice A4: open items for later slices (2026-12-13)

- **Rights on a third level, before C2 (decide at the start of B2).** A4's unit routes check rights through a stopgap in
  `RbacGuardAttribute`: level 1 asks the Team right, level 2 the Portfolio right, and every other level answers not found.
  B2 is the first slice that creates a unit on a third level, and C2 (rules keyed by level and unit) comes after it, so
  without a decision nobody could open a level-3 unit through the new routes. Options: (a) B2 maps every level above 1 to
  the upper-unit rights, which is unambiguous because all units share one number counter since A2, and C2 replaces it;
  (b) move C2's rule-on-one-unit change before B2. Recommendation: (a). Raised by the maintainer, 2026-12-13.
  **Decided (maintainer, 2026-12-13): (a)**: B2 maps every level above 1 to the upper-unit rights; C2 replaces it.
- **Wide unit endpoint classes.** The four endpoint classes the old controllers' bodies moved into keep their wide
  constructors (17, 14, 19 and 15 parameters, under the existing S107 pragmas). Split them along capabilities (settings,
  refresh, delete, validate) when C1 to C3 add the next unit controllers, not in a rename commit.
- **Old actions with no unit route** (`forecast-filter/schema`, `size`, `update-all`, `refresh-all`, `validate`) are not
  marked deprecated; each gets a unit route, or stays, in the slice that owns its area.

## Wave: DELIVER / [REF] Slice A5: host rulings, maintainer decision and wrap-up items (2026-12-13)

**Rulings during the oracle and the craft.**

- **The unit page reads through a new frontend `UnitService`** over `/api/latest/levels/{level}/units/{unit}` (read, settings,
  save, refresh, delete). The deprecated `/teams` and `/portfolios` API routes go with Epic #6749, so the app stops calling them
  for everything A4 serves: the detail pages, the edit pages, the Overview's delete and the settings refreshes. Create, validate,
  metrics, reports, forecasts and Deliveries keep the old services until C1-C3 give them unit routes.
- **Create pages get the level form too**: `/levels/{level}/units/new`; `/teams/new` and `/portfolios/new` redirect there.
- **`UnitDetail` dispatches by level** to the existing leaf and upper pages, each loaded lazily. One page composed from the parts
  of both goes to B2, which builds the unit page for level 3.
- **Error behaviour does not change in a slice that only moves addresses**: the upper unit page's refresh failure propagates
  as before, and the forecast settings' throughput reload logs a failure with the old text. One deliberate exception: a refresh
  failure in a leaf unit's settings form now reaches the form's existing "Reload now" offer, which the old service's swallowing
  made unreachable.

**Maintainer decision (2026-12-13): the existing tests the slice migrated are recorded as supports of S4** (option A). The craft
moved every page address, so 31 existing tests and the mock service provider follow the new addresses; nwdes counted them as
test changes outside the oracle and the slice review rejected twice. Recording them as supports, with an oracle review of the
revision, was chosen over accepting a rejected review. Lesson for later slices: a slice that moves an address or a service
declares the existing tests it will migrate as supports before the craft.

**For the wrap-up (naming rule, existing files the slice touched but did not rename, because `git mv` is blocked for agents and
the rename spreads far):** `TeamDetail.tsx`, `TeamFeatureList.tsx`, `EditTeam.tsx`, `PortfolioDetail.tsx`, `EditPortfolio.tsx`,
`PortfolioFeatureWipQuickSetting.tsx` and their test families; the `api: "teams" | "portfolios"` prop of `DataOverviewTable`
and `RowActionsCell` (becomes a level); the stub name `mockUpdateTeamData` in the `ModifyTeamSettings` tests; the casts in the
test mock `unitServiceOverTheOldOnes`, which goes once the detail-page tests stub the unit service directly. Also left after feature A's candidate review: `getTeams`, `getPortfolios`, `createTeam`, `createPortfolio`, `getTeamSettings` and `getPortfolioSettings` on the old frontend services have no production caller any more, but about 45 test files still stub them through the mock's delegation; they go with the test rewrite, at the latest with Epic #6749.
Also left by the pre-C bugfix's S5 (create wizard words, 2026-12-18), each used far beyond the wizards: the settings
types `ITeamSettings` / `IPortfolioSettings`, the license hook's `canCreateTeam`, `canCreatePortfolio`,
`maxTeamsWithoutPremium` and `maxPortfoliosWithoutPremium`, `getDefaultTeamSchema` / `getDefaultPortfolioSchema`, and
the board-wizard registry's `"team" | "portfolio"` settings context (`applicableSettingsContexts`), and
`portfolioAutoSaveBlockers(.test).ts` (its rename was reverted because the file is an approved S4 support). For C1's
words: `UnitSizeNote` still says "This Portfolio holds N Features" with the level-2 terms on every level.
After the read-scope fix e6585ab11 (2026-12-18): `IUpperItemOutlookReader.LeafUnitsWorkingOn` has no production caller
left, only the approved S3 oracle `UpperItemOutlooksTest`; retire it together with that oracle row. And
`UpperUnitTeamsReadScopeTest` pins 4 Portfolio rows on level 3 where each holder is materialised twice; find out why
(possibly a real double read in `FeatureWorkReader.ChildrenOf`) and pin the explained number.

## Wave: DELIVER / [REF] Maintainer decisions before feature B (2026-12-13)

Feature B is recorded in nwdes as `epic-6455-b-units-on-any-level`: S1 = B1 #6851, S2 = B2 #6841, S3 = B3 #6852,
S4 = B4 #6842, S5 = B5 #6844.

| # | Decision |
|---|---|
| DL8 | **Rigor of feature B**: B1, B2 and B3 thorough (opus crafts, sonnet reviews); B4 and B5 standard (sonnet crafts, haiku reviews). |
| DL9 | **Sketches approved under DL4**: B1 (today's `LevelsBox`, "+" adds a level above its row), B2's Overview (one table per level, highest first, each with its own Add) and the unit page of B2, B4 and B5. The loading and failure looks are those of design.md, section 14. |
| DL10 | **Rights on a third level: option (a).** B2 maps every level above 1 to the upper-unit rights; C2 replaces it with rules keyed by level and unit. |
| DL11 | **Lesson from A5.** A slice that moves an address or a service declares the existing tests it will migrate as supports before the craft, so the slice review does not count them as test changes outside the oracle. A slice that renames an earlier slice's oracle file makes that slice's oracle approval stale, so a rename waits for the wrap-up list or is agreed before the craft. |
| DL12 | **A new level is named while it is added** (maintainer, 2026-12-13): "+" on a row opens today's rename fields (unit and item, singular and plural), empty, and Add saves the level with those words. No placeholder is ever shown; `RenameLevelDialog` is reused. |
| DL13 | **Leaf units and upper units, nothing in between** (maintainer, 2026-12-14): there are only leaf units (the Teams) and upper units (every other level). No code, screen or test branches on a level number or id (2, 3 or 99); a level-2 unit and a level-10 unit look and behave the same. The one exception is a rule the design ties to the place right above the Teams (default size, DD9; write-back, DD27), asked through `LevelPosition`, never a level id, and mostly on settings. How data cascades up and down every level is feature C. |
| DL14 | **Portfolio and Team are old names; code we touch says unit** (maintainer, 2026-12-14, said several times before): in the code, the words for the two kinds of unit are leaf unit (the Teams level) and upper unit (every other level). A type, file, component, prop, hook, route or test named Portfolio or Team is old code, from before units, and is suspect: it probably assumes two levels. Whenever a slice or fix touches one, rename it in the same change, in its own `refactor` commit (for example `EditPortfolio` becomes `EditUpperUnit`, and the `isForTeam` flag becomes the unit's level), and check it for a level-2 or two-level assumption (DL13). The user-facing words stay whatever Terminology says. Literal tracker values (a Jira or ADO type named "Portfolio") and the legacy `/portfolios` and `/teams` routes kept for old links are exempt. |
| DL15 | **R1 heading** (maintainer, 2026-12-15): the "After the upgrade" box in Settings, Structure & terms, is renamed "Configuration issues". |
| DL16 | **R2 Levels table approved** (maintainer, 2026-12-15): top level at the top, Teams level at the bottom; no "+" per row; one button `+ Add a level above <top level's units>`, top right above the table, opens `RenameLevelDialog` empty (DL12); it replaces today's separate "+ Add a level above Teams"; disabled with the Premium tooltip when 2 or more levels exist without Premium (D15); Remove unchanged (top level only, when empty). **The API also adds only on top** (mirror of Remove): B1's "add a level anywhere above the Teams" path goes, and its oracle is revised. |
| DL17 | **B4 reasons: option A** (maintainer, 2026-12-15): a missing date shows today's "Cannot forecast" chip on every level, with every reason in its tooltip, grouped and in the organization's words ("1 Epic has no Work Items. No throughput history for Team Atlas."); Delivery chips the same. This replaces the inline reason text of the DL4 unit-page sketch. `FeatureDto`, `FeatureListRowDto` and `DeliveryWithLikelihoodDto` gain a list of reasons beside `teamsWithoutForecast`, which stays. Progress: today's bar without Team rows, counting the items one level below, "-" when there are none. |
| DL18 | **B5 shrinks** (maintainer, 2026-12-15): Epic #6349 reworks the connection settings right after this Epic, so the per-level parent-source default on the connection moved there (#6349 description updated, #6844 retitled "B5 See which items have no parent"). B5 keeps the count of items without a parent on the unit page. Levels 1 and 2 keep today's connection defaults; levels 3 and up use the tracker's own parent; any unit can set its own parent sources in its settings. |
| DL19 | **Parallel run** (maintainer, 2026-12-15): feature B (S4, then S5) runs in the main checkout; R3, R1 and R2 run one by one in their own lane beside it. Heavy runs (full gates, Stryker, E2E) take turns. The demo-data question waits for the B wrap-up; the C sketches, C rigor, Q2 and #6378 wait for the #6386 review hold. |
| DL20 | **Demo data at the B wrap-up: option A** (maintainer, 2026-12-15): a demo scenario with a third level in the app, and add-only items above the Features (Epic-type, parent-linked) on the shared Jira and ADO demo boards through the generator script; nothing existing is changed or deleted; E2E runs against the boards before the push. |
| DL21 | **#6386 runs AFK** (maintainer, 2026-12-15): DISCUSS, DESIGN and DELIVER without the slice-review hold of 12-12; the slice table is posted in chat. Rigor standard. #6378 S07b stays out of this Epic. R1, R2 and R3 need no ADO items. |
| DL22 | **C1 approved**: an upper unit's Metrics tab is today's Portfolio Metrics tab, same widgets and states; on level 3 and up Size counts the items one level below, titled with that level's word ("Size (Epics)"). |
| DL23 | **C2: option A**: Access and Reports tabs as today on every upper unit; group-rule and API-key pickers list units under their level; a role reaches neither the units below nor above; a page never names a unit the reader cannot open. `AdminTeamIds` and `AdminPortfolioIds` in my-summary are marked deprecated (API description and code) and leave with the deprecated routes. |
| DL24 | **C3: option A**: a Delivery without a date shows the DL17 "Cannot forecast" chip with its reasons in the tooltip, in the Deliveries tab too (replaces the inline line with [Show them] of design.md section 11). **C4**: nothing new to sketch; today's rule and source screens work on any level. |
| DL25 | **C5 removes the top level only**, while empty (design.md section 12's "any empty level" is dropped; mirrors DL16). |
| DL26 | **Q2 answered, freeze**: when Premium lapses, level 2 keeps its one free unit; every unit higher up stays readable and deletable but cannot be changed or refreshed; the level stays, can be removed when empty, and no level can be added. A frozen unit's date may still move as the items below refresh. |
| DL27 | **Rigor of feature C**: C2 and C3 thorough (opus crafts, sonnet reviews); C1, C4 and C5 standard (sonnet, haiku). |

**Wrap-up notes on DL20 and the finalize of feature B (maintainer, 2026-12-15):**

- **DL20 narrowed: the real-tracker demo boards were not changed.** The ADO and Jira demo boards have no item type above
  their Feature level, so the items added above the Features were taken back off the boards (`5125e7903`, reverting
  `9116c0f60`). Only the in-app *Three Levels* scenario shipped (`c912fa777`, id 16, Premium: Programs on a third level
  whose items are Objectives). Third levels on the real trackers wait until the demo boards get a type above Features.
- **Screenshots deferred** to the end of Epic 6455, including `structureandterms.png`.
- **E1 and P1 narrowed by R2**: a level is added only on top, so the "add a level anywhere above the Teams" rows were
  narrowed to add-on-top (`74321c8f3`).

### Resume here (2026-12-15, end of day)

Feature B (S1 to S5, its wrap-up, the review fixes R1 to R3) and Story #6386 (S12a, five metrics query ports) are
on main, CI green, their Stories Closed. Feature C has not started.

**Maintainer decisions of 2026-12-15** (beyond DL20 to DL27 above):

- DL28: Linear stays at two levels, ServiceNow at one. D1 is re-scoped as #6858 "Each connection offers only the
  levels it can fill": connectors declare the levels they fill (ServiceNow 1, Linear 2, Jira, ADO and CSV any);
  Connection mapping shows only those; the create form on a level lists only connections that can fill it.
- DL29: adding a level stays allowed when no connection can fill it; no blocking.
- DL30: mappings already stored on levels a connection cannot fill are deleted silently.
- DL14: the remaining code renames (`Feature.Portfolios`, `FindPortfolio`, `FeaturesOfPortfolio/Team`,
  `GetReadablePortfolioIdsAsync`, the Team/Portfolio frontend components) are deferred; whether they come before
  feature C is decided another day.
- DD27: level 3+ units still write back with the Portfolio mappings (PortfolioUpdater.cs:146-151,
  ForecastUpdater.cs:335-346, WriteBackTriggerService.cs:81-125). Accepted; to be sorted out in Epic #6349 (noted
  there).
- Usage data: a level travels as its plain place number, as DO5 decided.
- Screenshots are regenerated once at the end of the Epic, not per feature.
- E2E stays minimal: no general rule for create and edit paths on new levels.
- DL31 (maintainer, 2026-12-16): `epic-6455-r-review-fixes` (R3, R1, R2) gets no whole-candidate review and no
  EXAMINE. Each slice passed its slice review, and the maintainer's guided walkthrough of feature B tries the fixes
  in the running app, which is what EXAMINE would check. The backend DL14 renames run today as a behaviour-free
  refactor beside the walkthrough; the frontend renames go with the fixes that touch those components.
- DL32 (maintainer, 2026-12-16, reopens the DL20 narrowing): the ADO and Jira demo generator scripts
  (`Scripts/DemoEnv/ADOSystemUpdater.py`, `JiraSystemUpdater.py`) create level-3 items and parent-link the level-2
  items to them, so the real-tracker demo boards carry a third level to test against. If a demo environment lacks a
  type above its level-2 type, it is set up so it has one. Found on 2026-12-16: the ADO project "Lighthouse Demo"
  already has an `Objective` type, but it is on no portfolio backlog (only Epics and Features); level 2 there is
  `Epic`, so the third level is `Objective` above `Epic`, not Epics above Features as in the reverted `9116c0f60`.
- Walkthrough of 2026-12-16 (in progress), first notes: the Overview's count column says the level-2 item word
  ("Epics") on every level's table. Maintainer: ideally one table design for level 1 to n, possibly without the
  overall count; if the count stays, the level-1 and level-2 tables use the level-2 item word and each table above
  uses its own level's item word. The level-3 create wizard still says "Portfolio Name" / "New Portfolio".
- Walkthrough of 2026-12-16, screenshots (level-3 unit "My Initiatives", id 8, ADO type Initiatives, v26.12.16.2).
  All findings of 2026-12-15 above are still there. New or confirmed:
  - W1 Overview and top bar: the top-bar menu says "Epics" (the level-2 item word); with n levels it needs another
    name, maybe after what the page does (manual ordering); maintainer not sure yet. The search box says "Search by
    Portfolio or Team name (Ctrl+F)"; it should just say "Search".
  - W2 Items tab of a level-3 unit: both notes and the list fail to load ("The Epics couldn't be loaded"); probably
    the old frontend route (see the 12-15 finding).
  - W3 The level-3 unit finds no Teams: the top bar says "Epic WIP: 0 Teams" (also the wrong word).
  - W4 The level-3 item "Proper LLM Support" (6887) knows no children: Size 0 in the metrics details, although
    level-2 items name it as their parent (same as the 12-15 finding).
  - W5 Deliveries tab: the Add Delivery form lists the level-3 item (so it is in the system), but Save fails with
    500 on `POST /api/latest/deliveries/portfolio/8`. Maintainer: probably part of feature C (C3).
  - W6 Reports tab: Create Report fails with 500 on `POST /api/latest/portfolios/8/reports`. Maintainer: feature C.
  - W7 Metrics words: "Epics in Progress", "Epics Size Percentiles", "Epics Details", the "Portfolio & Features"
    chip, Epics over time and more. Minor; feature C (C1) fixes them all, thoroughly, across every metric.
  - W8 Settings of a level-3 unit: an info line "Couldn't check this Portfolio's size." with no known source; wrong.
  - W9 Settings of a level-3 unit show "Default Epic Size". Default size is level 2 only (DD9 / DL5): a defect.
  - W10 Maintainer, leaning, not decided: Ownership settings, the estimation field and dependencies are needed only
    on level 2 too (forecast-related; dependencies are modelled on the level for now). Matters for Epic #6349.
  - W11 Access tab of a level-3 unit: roles "Portfolio Admin" and "Viewer"; should be "Admin" and "Viewer".
  - W12 Settings → Access, "Everyone signed in can view all Teams and Portfolios": should say everything, not just
    Teams and Portfolios.
- DL33 (maintainer, 2026-12-16, answers W10): Default size, Ownership settings, the estimation field and dependencies
  are level-2 only for now; units on other upper levels do not show them. May change later.
- DL34 (answers W1): the top-bar page now named after the level-2 items becomes "Ranking", or
  "{level-2 plural} Ranking"; settle the exact words in the C1 sketch.
- DL35: the ADO demo environment is enough for a third level for now; no Jira set-up.
- DL36 (where the findings go): a bugfix feature before C takes W2, W3/W4 (level-3 item without children, 0 Teams),
  W8 and W9 with DL33; the demo-data scripts (DL32) run beside it. Feature C takes W5 (C3), W6, W11, W12 (C2), and W7,
  W1/DL34 and the Overview count column (C1, thorough, every metric and every place that names the level-2 items).
- DL37 (sketch approved, 2026-12-16): the settings page of a unit on level 3 or higher is today's page without the
  sections Default <item> Size, Ownership settings, Estimation field and Dependencies, and without the "Couldn't
  check this Portfolio's size." line. Level 2 unchanged. Stored values are left alone; only the page stops showing them.
- W4 settled (maintainer, 2026-12-16): `/levels/3/units/8/items` gives item 6887 `progressDone` 0 and
  `progressTotal` 1, so the level-2 items carry their level-3 parent and the refresh links them. Only one of the four
  child Epics counts because the other three are in "New", which the level-2 unit does not map (configuration). No
  parent-link slice; the pre-C bugfix runs as `epic-6455-s-level3-page-fixes` with four slices (S1 W2, S2 W8,
  S3 W3+W4, S4 W9+DL33).
- DL38 (rigor of the pre-C bugfix): the W3/W4 slice (level-3 item without children, 0 Teams) is `thorough`
  (opus crafts, sonnet reviews); the W2, W8 and W9 slices are `standard` (sonnet crafts, haiku reviews).
- W13 (maintainer, 2026-12-18, found after S2): Create Strategy (`/levels/3/units/new`) still says "Portfolio Name"
  and "New Portfolio". Noted in the 12-16 walkthrough but DL36 gave it to no feature. Cause: `CreateUpperUnitWizard`
  hard-codes `defaultName: "New Portfolio"`, `nameLabel="Portfolio Name"` and `entityLabel="portfolio"` (the shell's
  "Select the connection to use for this portfolio:" and "load your portfolio data"); `CreateTeamWizard` hard-codes
  "Team Name" / "New Team" the same way, so a renamed Teams level shows the wrong word too.
- DL39 (maintainer, 2026-12-18, sketch approved): W13 becomes slice S5 of `epic-6455-s-level3-page-fixes`, rigor
  `standard`. The create wizard of every level, Teams included, takes its words from the level: name field
  "{Unit} Name", default name "New {Unit}", and "this {unit}" / "your {unit} data" in the shell's sentences. The
  maintainer: these must not be a "Portfolio wizard" and a "Team wizard"; touching them renames them (DL14):
  `CreateTeamWizard` becomes `CreateLeafUnitWizard`, `entityType` / `entityLabel` give way to the level, and the
  Portfolio-named props and settings of the wizards to unit names.
- DL40 (maintainer, 2026-12-18, answers DL34): the top-bar page named after the level-2 items becomes
  "{level-2 plural} Ranking" (e.g. "Epics Ranking"), in the organization's words. The other open C sketches (the
  Overview count column, the C2 access words, C4's Q2) are walked through later with the maintainer.
- DL41 (maintainer, 2026-12-18, C1/C5 sketch): on the Overview each upper level's table counts the items of its own
  level in its own words ("3 Initiatives" on Strategies, "12 Epics" on Epics); the Teams table keeps the level-2 item
  word, because it counts the level-2 items its Teams work on.
- DL42 (maintainer, 2026-12-18, C2, W11): a unit's Access tab offers the roles "Viewer" and "Admin" on every level,
  the Teams level included; no unit word in the role name.
- DL43 (maintainer, 2026-12-18, C2, W12): the Settings → Access switch reads "Everyone signed in can view everything".
- DL44 (maintainer, 2026-12-18, C4): DL26's freeze stands unchanged (readable and deletable, no change, no refresh,
  an empty level removable, level 2 keeps its one free unit, no level added), plus a notice under Settings →
  Structure & terms that says why the units above level 2 are frozen. A first answer given today without DL26 in view
  (read-only, no delete, refresh going on) was withdrawn by the maintainer in favor of DL26.
- DL45 (maintainer, 2026-12-18): C1 is `thorough` (opus crafts, sonnet reviews), as DL36 said; this replaces
  DL27's `standard` for C1. C2 and C3 stay thorough, C4 and C5 standard.
- DL46 (maintainer, 2026-12-18, C1): metrics snapshots that level-3 units recorded before C1 are stored under level 2
  (their level came from the old owner type); they are kept as they are, no repair migration. From C1 on, snapshots
  carry the unit's own level.
- DL47 (maintainer, 2026-12-18, early user feedback: people confuse "Unit" with "Item"): the Levels table in
  Settings → Structure & terms and its add/edit dialog (`RenameLevelDialog`) say "Name" instead of "Unit" and
  "Item name" instead of "Item" (fields: Name singular/plural, Item name singular/plural). Shown words only; code keeps
  unit and item. Not "Item Types", which would read as the tracker's Work Item Types a unit pulls in. Goes into slice
  S5 of feature C, which already touches that box.
- DL48 (maintainer, 2026-12-18, sketch approved, part of DL47 in S5): the Levels box explains the words. The sentence
  above the table becomes "Your organization has three levels: Strategies hold Initiatives, Portfolios hold Epics, and
  Teams hold Work Items." (built from the table's words, follows each rename; replaces "Your organization has three
  levels."). The headers "Name" and "Item name" each get the settings pages' info-icon tooltip:
  Name: "What you call one of these in your organization, for example a Portfolio or a Strategy. Lighthouse shows this
  word on every page of the level."
  Item name (maintainer's wording, 2026-12-18): "What you call the main thing these hold, in your own words. It is only
  a name and may differ from the types in your work tracking system: if you say "Feature" but track it as an Epic,
  enter Feature."
  The add/edit dialog shows the same two texts as helper text under its fields.
- For Epic #6349 (maintainer, 2026-12-18; noted as a comment there): a newly added level is mapped on no connection,
  so its units find no items. The Levels table marks such a level as not set up yet and links to the Connection
  mapping tab for it. Not part of Epic 6455.
- S1 walkthrough (maintainer, 2026-12-18, dev server): sizes count correctly; level-2 metrics unchanged.
- DL49 (maintainer, 2026-12-18, replaces DL22's "Size (Epics)"): every size title on every level names the sized items
  only: "{items} Size" ("Features Size Percentiles" on level 2, "Initiatives Size Percentiles" on level 3, the PBC tab
  "Initiatives Size"); the info text says what the size counts. Same shape on every level (DL13).
- W14 (bug in S1, fixed before its push): empty-state and hint texts of a size metric name the counted items instead
  of the unit's own ("No closed features with a non-zero size were found" on a Strategy, which closes Initiatives).
  Every empty-state and hint text of the Metrics tab names the unit's own items.
- DL50 (maintainer, 2026-12-18, wish, new Story in Epic 6455 after feature C): on level 3 and up an item's Progress
  shows each unit below that holds its children (as level 2 shows each Team), linked to that unit; one holder replaces
  "Overall", several show "Overall" plus one row each; the same on every level. Sketch before building.
  ADO Story #6920. DL51 (maintainer, 2026-12-18): planned right after S1 is pushed; it runs as its own nwdes feature
  in its own lane (`nwdes lane open`) beside feature C, which continues with S2 on main. Heavy runs take turns.
- DL52 (maintainer, 2026-12-18, #6920 sketch approved): the same component on every level, no special case:
  FeatureProgressIndicator renders the holders one level below (Teams on level 2, the units below on level 3 and up),
  each name linking to that unit's page, the details icon opening today's dialog of the item's children in that
  holder; one holder replaces Overall; several show Overall plus one row each. A holder the reader may not open gets no
  row and no name (as level 2 drops unreadable Teams in CreateInvolvedTeamDtos) and its children count in Overall
  only. The separate ItemsBelowProgress branch for upper items goes.
- W15 (maintainer, 2026-12-18, S1 walkthrough): a level-3 unit's items tab still uses the level-2 word: tab "FEATURES",
  "Search Features", column "Feature Name" (should be Initiatives). Fix with the next Story: #6920, which reworks the
  same item list, not in S1.
- Host decision (2026-12-18, S2 prefactoring): `ReportOwnerKind.Portfolio` keeps its name. It is the stored and wire
  value of the owner kind (pinned with its number), so DL14's exemption for stored values covers it; the code-side owner
  is `ReportOwner.UpperUnit`.
- DL54 (maintainer, 2026-12-18, replaces the host decision above): a report's owner is a unit, `UnitId` (level,
  number), not `ReportOwnerKind {Team, Portfolio}`; the enum leaves the domain. Storage expand-only: a level column
  filled from the old kind (Team to the leaf level, Portfolio to level 2), the level-2 check constraint goes, the old kind
  column stays until a later contract step. Wire: the owner gains its level; the old kind field stays, deprecated, so
  the CLI, MCP and older clients keep working. Part of S2.
  Host decision (2026-12-18, from the S2 design review): new code still fills the old owner columns too (TeamId for a
  leaf owner, PortfolioId with its level for an upper owner, no level-number branch), so a rollback to the previous
  release still reads the reports it knows. The exactly-one-owner check stays until the contract step.
- DL55 (maintainer, 2026-12-18, extends DL43): the whole view-everything switch uses the same words, no level names:
  label "Everyone signed in can view everything", "On: everyone signed in can view everything.", dialog "Let everyone
  signed in view everything?".
- DL56 (maintainer, 2026-12-18, part of S2, extends DL54 to roles): a role's and an API key's scope is a unit (level,
  number), not `PermissionScopeType.Team/Portfolio`; a unit admin is `UnitAdmin`, not `TeamAdmin/PortfolioAdmin`. Same
  shape as DL54: expand-only storage (the scope gains its level, filled from the stored kind; old values kept readable
  until a contract step), old wire fields kept deprecated so the CLI, MCP and older clients keep working, no level-number
  branch (DL13). "It is about roles, so it belongs in this Story."
- DL57 (maintainer, 2026-12-18): each slice moves down the host-starting tests whose subject it touches. S2 moves the 15
  `API.Integration.Reports.*` scenario classes and `Slice03FeaturesListReadsScenarios` to the service port, in their own test
  commits. No separate improvement item for the rest: the maintainer drives that; every slice applies it to what it touches.
- DL58 (maintainer, 2026-12-18, trial): from S2's remaining craft on, one crafter dispatch = one step that ends in a
  commit, instead of one dispatch per slice. Logged per dispatch in `docs/feature/epic-6455-c-everything-a-unit-has/dispatch-trial.md`
  (step, turns used, committed or not, resumes needed, wall clock). At the end of feature C the log decides whether this
  becomes the standard in afk.md / CLAUDE.md. Baseline before the trial (S2 so far): 4 crafter dispatches, each with 3-5
  steps, all hit the 40-turn limit, 2 of them before any commit; 1 lost uncommitted edit from two writers in one lane.
- DL61 (maintainer, 2026-12-18, amends DL57): S2 stops moving test classes after Slice06 (5 of the 15 moved:
  Slice01, Slice02, Slice08, CreateForSeveralTeams, Slice06). Once #6854 and #6920 are pushed, two lanes run side by
  side: the feature lane (S3, then S4, S5) and a test lane that moves the rest (Slice04, Slice05, Slice05b, Slice07,
  Slice10, EveryReportInOnePlace, PortfoliosJoinTheSelection, RemoveReportsInBulk, Slice03FeaturesListReads; the
  sign-in-off and roles-not-enforced classes and the timing probe judged one by one), one class per dispatch, pushed
  in batches.
- DL53 (maintainer, 2026-12-18, #6920): the same component, the same behaviour on every level, nothing special for upper levels: the details icon sits only on Overall or on the single holder and lists all of the item's children; holder rows have a name link and no icon. Any per-level difference in FeatureProgressIndicator is a review finding.

**Next session, in this order:**

1. A structured walkthrough of feature B on the maintainer's instance (`guided-review` skill), collecting every
   issue. Start from the findings below.
2. Fix them test-first through the bugfix route; UI wording gets a sketch first.
3. Then feature C. C1 may go first now that #6386 is done (maintainer, 2026-12-15); otherwise C2, C3, C4, C5.

The DL14 renames may run in parallel to the walkthrough and the fixes, as their own refactor item (maintainer,
2026-12-15).

**Findings from the maintainer's first test (version 26.12.15.15):**

- The unit page's items tab fails on level 3+: `FeatureService.getFeatureList`
  (`Lighthouse.Frontend/src/services/Api/FeatureService.ts:69-72`) maps every upper unit to the old
  `/portfolios/{id}/feature-list` route (404 above level 2); `UpperUnitFeatureList.tsx:40` calls it for every upper
  level. `/levels/{level}/units/{id}/items` answers 200. Both notes on the page fail the same way.
- An item on level 3 does not find its children on level 2: `/levels/3/units/8/items` answers
  `hasNoChildWorkItemsYet: true`, `totalWork: {}`, `remainingWork: {}`, `activeWork: []`, although Epics on level 2
  name it as their parent. Its forecast dates come from the team forecast path, which is questionable.
- Words that should be the level's own: the items tab ("Epics", "Hide Completed Epics", "The Epics couldn't be
  loaded"), the overview column ("1 Epic"), and the create wizard's name field ("Portfolio Name", "New Portfolio").
- For C1: the metrics of a level-3 unit load correctly but say "Epics in Progress" and "Epics Size Percentiles";
  check "Total Work Item Age", "Work Item Age Percentiles" and the "Portfolio & Features" tab too.
- Also open: the free-tier unit limit is checked only on levels 1 and 2 (`LicenseGuardAttribute.cs:57-65`);
  `TerminologyWords.HasRowsFor`; the cast at `useMetricsData.ts:530`; a weak removal row in
  `UnitCountsPerLevelTest`; an E2E inventory of the unit, level, Portfolio and Team specs (merge and remove
  proposals as a table for the maintainer, nothing deleted before a yes).

### Resume here (2026-12-14, end of day)

Feature B: S1 (#6851), S2 (#6841) and S3 (#6852) are pushed. S1 and S2 are Closed with CI green; S3 was pushed as
`6bc1094ce..16438b185` (CI run 49335131483 watched at the stop). Tomorrow: S4 (B4 #6842) and S5 (B5 #6844), rigor
standard (DL8: sonnet crafts, haiku reviews), then the feature's final gates and the finalize checklist.

0. **First thing: fix R3** (below), as a bugfix with its own test that fails first, renaming what it touches (DL14). Then R1 and R2, which need a sketch.
1. **Start of S4: sketches with the maintainer first.** S4 shows dates and progress for items above the Teams, so it
   needs the visualization skill and a UI sketch the maintainer approves before the acceptance designer runs. Also
   decide where the new reason "a Feature has no Work Items" shows: today it is exposed only at the Delivery read
   port (`DeliveryContents.ReasonsWithoutForecast`); `DeliveryWithLikelihoodDto` still names Teams only.
2. **S4 design gap to settle before the oracle:** the per-Feature outlook builder lives in
   `Promises.Domain.DeliveryCompletionForecast.OutlookOf` (the shared kernel may not reach Modules), while
   `ItemForecast.LeafUnitsWithoutForecast`/`CanBeForecast` still answer the same question for `FeatureDto`,
   `FeatureListRowDto` and `DeliveryWithLikelihoodDto`. S4 blends upper items inside Forecasting, which may not read
   Promises: one item-level outlook builder, decided by the architect.
3. **Prompts:** root contexts are in `~/.cache/nwdes/6455b/` (`ctx-common.md` carries DL13). Write `ctx-*4.md` from
   the S3 ones; every dispatch passes `model` explicitly.
4. **Wrap-up list for feature B** is in the AFK marker (`wrapup_feature_b`): renames left from S2, the three-level demo
   data and tracker boards (ask before touching them), the E2E lint warnings to compare, and the S2/S3 review advice.

**Maintainer review of S2/S3 (2026-12-14, first look on the dev instance). To do before S4's oracle:**

- **R1 - the "After the upgrade" box** (Settings, Structure & terms). After the upgrade it listed three portfolios (Link
  Demo Portfolio, Lighthouse Epics, Jira Portfolio) as reading no Work Item types, and the maintainer had to tick Epic
  again on each. Nothing had changed on the portfolio level, so the upgrade should have been smooth. Investigate it as
  a probable bug: how did the upgrade leave those types unticked? The box itself behaves well: it disappears once the
  issues are fixed. Rename its heading to something like "Configuration issues"; "After the upgrade" does not say
  what it lists.
- **R2 - the Levels table** (Settings, Structure & terms).
  - Remove the "+" on each row; it was unclear which one to click.
  - Add one "Add level" button that always adds the new level on top, the same way Remove only removes the top level.
  - Do not offer levels in between. To insert a level, add one on top and re-map the types; this is a one-time setup,
    and it keeps the UI simple.
  - Reverse the order: the Teams level (level 1) at the bottom and the top level at the top, like a hierarchy.
  - Needs a sketch the maintainer approves before building.
- **R3 - bug, blocks trying S2: the create form reads the Portfolio level's types on every level.**
  - Steps: map the ADO type "Initiatives" on the Strategy level (level 3) in Connection mapping. Then open Create
    Strategy (`/levels/3/units/new`) and pick the board "Lighthouse - Initiatives".
  - Result: the Work Item Types box says "From the Portfolio level on this connection" and offers only Epic. It shows
    "Pick at least one type" and "Initiatives is not mapped on this connection".
  - Expected: the box offers the Strategy level's types (Initiatives), as on any level above the Teams (DL13).
  - Why the tests missed it: the S2 E2E spec ticked the level-3 type through the API and never used this form on
    level 3.
  - Fix: a test that fills this form in on level 3. Then check every place the create form, the edit form, the board
    wizard and the type validation read a level.
  - **Analysis (2026-12-14).** The backend is fine: S2's API creates a level-3 unit with level-3 types, and the E2E
    spec does that. The fault is in the frontend. The page knows its level: `EditPortfolio.tsx` reads `unitLevel` from
    the address and uses it to save and refresh. But it does not hand the level to the form components, and each of
    them pins level 2:
    - `WorkItemTypesComponent.tsx:196` offers `typesOnLevel(mapping, isForTeam ? TEAM_LEVEL : PORTFOLIO_LEVEL)`, and
      line 167 takes the term from `isForTeam` too ("From the Portfolio level"). The "is a team" flag stands in for a
      level.
    - `CreatePortfolioWizard.tsx:27` uses `useMappedTypesLoader(PORTFOLIO_LEVEL)`, so the board wizard reports
      "Initiatives is not mapped" and unticks it.
    - `ModifyProjectSettings.tsx:100` and `:104`: refresh on save and the mapped-types loader, both at level 2.
    - `GeneralSettingsComponent.tsx:61`: `settingsContext === "portfolio" ? PORTFOLIO_LEVEL : TEAM_LEVEL`.
    - Same pattern, not on the create path, also to check: `PortfolioMetricsView.tsx:22`
      (`getUnitSettings(PORTFOLIO_LEVEL, ...)`), `TeamFeatureList.tsx:89`, `DeliveriesChips.tsx:29` and
      `LevelService.ts:47` (`level ?? PORTFOLIO_LEVEL`).
  - **Names (DL14).** The fix renames what it touches: `EditPortfolio` becomes `EditUpperUnit`, `CreatePortfolioWizard`
    becomes `CreateUpperUnitWizard`, `ModifyProjectSettings` becomes `ModifyUpperUnitSettings`, and `isForTeam` /
    `settingsContext` become the level.
  - **Fix direction.** Pass the unit's level down instead of `isForTeam` / `settingsContext`. Each component then asks
    for its level (`typesOnLevel(mapping, level)`, `useMappedTypesLoader(level)`) and names it with `useLevelWords`. A
    frontend architecture rule should refuse `PORTFOLIO_LEVEL` outside the few places tied to the level right above the
    Teams (DL13), as the backend already does with `LevelPosition`. The oracle fills the create form in on level 3
    with a type mapped only on level 3. A component test is enough for most of it; one E2E step through the form covers
    the wire.

**Frontend modularization notes (for the future Epic):** the unit pages are now `LeafUnitDetail` (leaf units) and
`UpperUnitDetail` (every level above 1), one component per kind of unit, never per level (DL13). The Overview builds
one `UnitsOfLevelTable` per upper level. When the frontend is split into modules, these belong to the module of the
unit kind, not to a Teams or Portfolios module.

### Resume here (2026-12-13, end of day)

Feature A is shipped (CI green, run 49154995255). Feature B is recorded in nwdes; B1 #6851 is Active. Its first
acceptance-designer run refused (the port could not express B1); the architect closed those gaps
(b65d48521) and DL12 settles the new level's words (0d2582c77). Next:

1. `nwdes design close --outcome accepted` is refused with 141 MissingFact: feature B's design was never recorded
   through the nwdes design verbs (reuse and impact per target for all 67 targets, prefactoring for S2 to S5,
   the feature-wide agreement, architectural-test and contract-test records). Dispatch an architect (opus) to record
   that pass from design.md sections 4, 8 and 15, keeping the open draft in
   `docs/feature/epic-6455-b-units-on-any-level/.nwdes-drafts/` (it holds S1's prefactoring and decisions), then close.
2. Rebuild the S1 acceptance-designer prompt with a root context made for feature B (the shared `root.md` still
   describes feature A) and dispatch it (opus). The crafter's first commit is the prefactoring stubs.

- DL59 (maintainer, 2026-12-18, Story 6920 rework after review): the details icon's dialog lists the item's own children,
  on every level, through ONE common read for all units: a level-2 item lists its work items as today, a level-3 item its
  level-2 items, and so on; a per-holder icon lists only the children that holder holds. No upper-item special case.
- DL60 (maintainer, 2026-12-18): the ADO incremental update must re-read an item whose parent link changed even when ADO
  did not bump its changed date (a link added from the parent's side). Fixed now under Story 6920, no separate Bug item.
- W16 (review 2026-12-18): a level-3 item's Progress showed only Overall — the units below were filtered by a readable set
  built from the listed unit alone; the S1 oracle handed that set in by hand, so it never ran the production path.

### Maintainer walkthrough of S2 on a level-3 unit (2026-12-19)

- W17 (maintainer 2026-12-19, S2 bug): a level-3 unit's report opens /levels/2/units/8/reports/14 -> 'This portfolio is unavailable'; frontend builds report paths/API calls from owner kind only (reportOwner.ts, ReportService.ts), ignores ownerLevel.
- W18: a level-3 report is missing from the all-reports page (root cause to reproduce first).
- W19: Create reports step 4 has only Teams/Portfolios groups; level 3 sits under Portfolios (OwnerStep.tsx).
- W20: unit Access notice says 'Also reachable through access to all Teams and Portfolios' (SystemWideRulesNotice.tsx).
- DL62 (maintainer 2026-12-19): owner step = one group per level, top level first, heading = level plural with its own Select all; footer 'Only the units you are Admin of are listed.'; ceiling 'Pick at most 50.'
- DL63 (maintainer 2026-12-19): notice 'Also reachable through access to everything' / 'Checking access to everything...' / 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.'
- DL64 (maintainer 2026-12-19): S3 runs first; the W17-W20 bugfix (own nwdes feature, thorough, slices F1 owner level incl. W18, F2 owner step, F3 notice; sweep of kind-based owner paths first; one level-3 E2E report path) runs after S3 in lane C.
- DL65 (maintainer 2026-12-19): S3 checks Deliveries for the W17-W20 holes: its oracle pins the frontend path on a level-3 unit (save, list, links, cache keys); the crafter sweeps kind-only Delivery paths; rules/sources paths go to S4.
- DL66 (maintainer 2026-12-19): post-release follow-ups are collected and created as ADO items at the Epic 6455 finalize, not before. First entry: the contract step (drop the old Team/Portfolio owner columns of reports, role and API-key scopes and the Delivery's stored PortfolioId naming; remove the deprecated ownerKind/AdminTeamIds/AdminPortfolioIds wire fields with the clients' major version), at least one release after feature C ships. Frontend stops reading ownerKind now (fix F1).
- DL67 (maintainer 2026-12-19, replaces DL64's order): S3 -> S4 -> the W17-W20 reports/roles fix -> S5. S4 follows S3 while the Delivery context is warm and carries the 'Lesson from S2' block (kind-only rules/sources paths, level-2 links). No release from main until the reports/roles fix is in (maintainer's call; noted, not enforced).

### Maintainer check of S3 on a level-3 Delivery (2026-12-19)

- W21: a level-3 Delivery's Work Items grid and header use the level-2 items word ('Epic Name', 'Search Epics', 'Hide Completed Epics', '2 Epics (6 Work Items)', 'All Epics by ...'). They use the level's own items word; the count in brackets counts the items one level below (P3), not Work Items.
- W22: an item above the Teams shows a 100 % chance in the grid while its blended dates run past the Delivery date. The per-item chance is computed from the item's own Work Items (ItemOutlook.LikelihoodOn with feature.FeatureWork), which an item above the Teams does not have. It is blended from the items below, like the dates (L4).
- W23: the grid's Team column reads 'Unassigned' for an item above the Teams.
- DL68 (maintainer 2026-12-19): the Team column is removed from the Delivery Work Items grid on every level, level 2 included; the Progress cell already names the units that hold the children (DL52).
- DL69 (maintainer 2026-12-19): W21, W22 and DL68 are slice F4 of the reports/roles fix feature, after S4: F1 report owner carries its level (W17, W18), F2 bulk owner step per level (DL62), F3 Access notice wording (DL63), F4 the Delivery grid on any level.
- Maintainer check of S4 (2026-12-19): Deliveries by rule and from a tracker Release on a level-3 unit checked by hand; all as expected. The per-item chance on a level-3 Delivery (grid and metrics tab) is fixed in F4.
- DL70 (maintainer 2026-12-19): F1 adds level-aware report routes /levels/{level}/units/{n}/reports and /levels/{level}/units/{n}/reports/{reportId}/notes; the app uses only these. The /teams and /portfolios report and notes routes stay unchanged and deprecated, so the CLI and MCP keep working; they go in the later contract step (DL66).
- Everything else the maintainer checked on the level-3 Delivery was as expected: saving by hand, the Overview Deliveries links, the blended dates, 'Cannot forecast' with its reasons, and the history.
- DL71 (maintainer 2026-12-19): no leaf/upper owner icons in reports: the Reports page list and the bulk result list drop the owner icon (OwnerRoleIcon is deleted); the level word says what the owner is. Part of F2 of the reports/roles fix feature. F2 and F3 are pushed together (one gates and E2E run).
- DL72 (maintainer 2026-12-19, wording corrected the same day): the Delivery's stored per-item list (the daily metric snapshot and the archive record, which feed the chance-over-time history and the archived Delivery's item list) includes every item of the Delivery on any level, level 2 to level x. Each item's chance, size and progress come from its child items on level x-1, generically (the stored list holds no dates; "its dates" in the host's question to the maintainer was a misdescription); Work Items are only the children of a level-2 item, never a special case for the levels above. The chance is the same one the grid shows. Part of F4.
- DL73 (maintainer 2026-12-19, S5 notice copy, the short option): without Premium and with units above level 2, an info alert above the Levels table reads "Without Premium, {levels above level 2} are frozen: you can open and delete them, but they are not refreshed and cannot be changed. Renew Premium to use them again." where {levels above level 2} is the plural Name of each level above the level right above the Teams, top level last and joined with "and" (one level: "Strategies"; two: "Strategies and Visions"). Built from the table's words; no level-number branch.
- DL74 (maintainer 2026-12-19): the level dialog shows the two DL48 explanation texts as helper text under the singular fields only (Name (singular), Item name (singular)); not repeated under the plural fields.
