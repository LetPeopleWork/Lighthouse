# Feature E of Epic 6455: Every tracker and client (DESIGN)

Stories: #6858 (D1, "Each connection offers only the levels it can fill"), #6859 (D2, "A CSV file carries items of any
level"), #6860 (D3, the client check). Lane `lane/epic-6455-e-every-tracker-and-client`, from `origin/main` 81f6e7111.
Docs only; no production code in this wave.

## Binding maintainer decisions (quoted; a departure is a blocker)

From `docs/feature/epic-6455-deeper-hierarchies/feature-delta.md`:

- **D28** (:595): "Linear's mapping is read-only; CSV's is entered by hand."
- **DL28** (:1235): "Linear stays at two levels, ServiceNow at one. D1 is re-scoped as #6858 "Each connection offers
  only the levels it can fill": connectors declare the levels they fill (ServiceNow 1, Linear 2, Jira, ADO and CSV any);
  Connection mapping shows only those; the create form on a level lists only connections that can fill it."
- **DL29** (:1238): "adding a level stays allowed when no connection can fill it; no blocking."
- **DL30** (:1239): "mappings already stored on levels a connection cannot fill are deleted silently."
- **DD27** (:1038): write-back on higher levels moves to Epic #6349; "This Epic keeps write-back for Teams and
  Portfolios (levels 1 and 2) exactly as today".
- **DD29** (:1040): "D3 (#6860) stays minimal: the CLI and MCP server keep working on Teams and Portfolios (levels 1
  and 2) only [...] D3 only makes sure the routes and wire fields the clients use still answer for levels 1 and 2
  after features A to C, and fixes the clients where they do not. Units on level 3 and up are not reachable from the
  clients until #6749. No major version of the clients unless a used route or field had to change."
- **DL13** (:1202): no code, screen or test branches on a level number or id; a rule tied to a place asks through
  `LevelPosition`.
- **DO5 / usage data** (:1245): "a level travels as its plain place number".
- **DL70** (lane C, `epic-6455-c-everything-a-unit-has/.../feature-delta.md:1552`): "The /teams and /portfolios report
  and notes routes stay unchanged and deprecated, so the CLI and MCP keep working; they go in the later contract step
  (DL66)."
- **Epic 6349 M24/M25** (`docs/feature/epic-6349-shared-settings/feature-delta.md:715-716`): the "not set up yet"
  marker for a level that no connection maps is #6750 (6349 S5). **Not built here.**
- Screenshots once at the end of the Epic; E2E stays minimal (:1246-1247).

## 1. Current state (main 81f6e7111)

### How a connection's level mapping is stored and offered

| Fact | Where |
|---|---|
| One row per (connection, level id) in `ConnectionLevelMappings`: `ConnectionId`, `LevelKey` (level id), `ItemTypes`, `Origin`, `ConcurrencyToken` | `Modules/OrganisationSetup/Adapters/Persistence/ConnectionLevelMappingRecord.cs:3-17`; table `Data/LighthouseAppContext.cs:126`, `:815-817` |
| Domain: `ConnectionMapping` holds types and origin per `LevelId` | `Modules/OrganisationSetup/Domain/Mapping/ConnectionMapping.cs:10-25` |
| Create defaults fill **levels 1 and 2 for every tracker**, ServiceNow included (Linear with empty lists) | `ConnectionMapping.cs:31-45` |
| The only per-tracker rule today: Linear "uses no item types" | `ConnectionMapping.cs:59`; `NeedsItemTypes` `:63-64` |
| Read answers **every level the structure holds**, per level the unit count and types | `Application/Mapping/ConnectionMappingAdministrationService.cs:24-37`, `MappedLevelsOf` `:303-309`, `LevelsHeldBy` `:300-301` |
| Writes (add, remove, copy) are refused on a Linear connection (`ConnectorUsesNoItemTypes`) and on a level the structure does not hold (`LevelNotFound`) | `ConnectionMappingAdministrationService.cs:280-294`; wire refusals `API/ConnectionMappingsController.cs:100-115` |
| Wire: `GET api/v1/connection-mappings/{connectionId}` answers `{connectionId, usesItemTypes, version, levels[]}` | `API/ConnectionMappingsController.cs:21-32`, `API/DTO/ConnectionMappingDto.cs:5-8` |
| Frontend: Organization → Connection mapping, a sub-tab per connection, a chip row per level, loading `LoneSpinner`, failure `CouldNotLoad` with Try again; Linear shows a read-only note (`!read.usesItemTypes`) | `Lighthouse.Frontend/src/pages/Settings/Organization/ConnectionMappingTab.tsx:26-44`, `:66-72`, `:165-221`; `ConnectionMappingLevels.tsx:44-111` |
| Create form: `useCreateWizard` loads **every configured connection** and offers all of them on any level | `hooks/useCreateWizard.ts:151-164`; `CreateWizardShell.tsx:214`; `pages/Portfolios/Edit/EditUpperUnit.tsx:107-109`, `:155-161` |
| The precedent for a per-tracker capability table: `SupportedConnectionDefaults.For(tracker)`, sent as `supportedDefaults` on the connection DTO | `Models/SupportedConnectionDefaults.cs:16-38`; `API/DTO/WorkTrackingSystemConnectionDto.cs:67`, `:106`; `WorkTrackingSystemConnectionSummaryDto.cs:22` |
| ServiceNow refuses an upper unit at validation time ("Portfolios are not supported for ServiceNow") | `Modules/TrackerIntegration/Adapters/Connectors/ServiceNow/ServiceNowWorkTrackingConnector.cs:923-935`; schema `API/DTO/DataRetrievalSchemaDto.cs:135-142` |
| Places: `LevelPosition` (`IsLeaf`, `IsRightAboveTheLeaf`, comparisons) is the only way to ask about a place | `Modules/OrganisationSetup/Contracts/LevelPosition.cs:8-60`; `Level.Ordinal` `Domain/Structure/Level.cs:19-20` |

### Linear per level

- Level 1: issues; the issue's project, or walking up sub-issues to one that has a project
  (`LinearWorkTrackingConnector.cs:389-421`, epic feature-delta :124).
- Level 2: Linear Projects (`DataRetrievalSchemaDto.cs:118-125`, `InputKind = "none"`).
- Initiatives: read only as the project's display parent (`LinearWorkTrackingConnector.cs:423-438`, `:164-200`); they
  are **not** a level. DL28 keeps it so: Linear fills places 1 and 2.
- Gap today: nothing stops a Linear unit being created on place 3; it would read projects as its items.

### CSV per level

- One file per unit, uploaded on its create or edit form (`DataRetrievalSchemaDto.cs:126-133`, `file-upload`).
- Each row: type from the Type column, parent from the Parent Reference Id column
  (`Csv/CsvWorkTrackingConnector.cs:193-194`, `:221-225`); a row whose type the unit does not read is skipped
  (`:208`). An upper unit on **any** level reads through `GetFeaturesForPortfolio` (`:56-91`), which also reads Owning
  Team and Estimated Size.
- Items of the level below attach to an upper item by `ParentReferenceId == ReferenceId`
  (`Modules/WorkItems/Adapters/Persistence/FeatureWorkReader.cs:54-61`); nothing in that join is CSV- or place-specific.
- **Design finding**: after features A and B, a level-3 CSV unit should already read its rows and roll up its children.
  Nothing tests it, and `docs/concepts/worktrackingsystems/csv.md:84-90` still speaks of "Portfolios" and "Features"
  only. The upload of a file per unit stays: one file may carry every level, each unit keeps the rows of its level's
  types.
- Connection defaults on CSV: only estimation and Feature owner (`SupportedConnectionDefaults.cs:20-27`); unchanged here
  (Epic 6349 moves them by level).

## 2. Design per Story

Paradigm: **object_oriented** (CLAUDE.md, settled). No EF migration in any slice.

### D1 (#6858): the levels a connector can fill

**Where it is declared.** A new value object `LevelReach` and a per-tracker table `FillableLevels.For(tracker)` in
`Modules/TrackerIntegration/Contracts/` (the connector module declares what its trackers fill, DL28), built like
`SupportedConnectionDefaults.For` (`Models/SupportedConnectionDefaults.cs:31-36`):

| Tracker | `LevelReach` | Reason (one line, for the code) |
|---|---|---|
| ServiceNow | up to place 1 | ITSM tables carry no parent record to roll up over |
| Linear | up to place 2 | issues and projects; initiatives are not a level (DL28) |
| Jira, Azure DevOps, CSV | every place | parent links (or a parent column) reach any depth |

- `LevelReach.Fills(LevelPosition)` is the one question; nobody compares a place number (DL13). `LevelReach` is
  `Every` or `UpTo(LevelPosition)`; no flag, no nullable bound inside the domain.
- Wire: the connection DTOs (`WorkTrackingSystemConnectionDto`, `WorkTrackingSystemConnectionSummaryDto`) gain
  `highestFillablePlace: number | null` (null = every place). A plain place number, as DO5 decided for levels.
  Additive field; old clients ignore it.

**Connection mapping uses it.** `ConnectionMappingAdministrationService`:
- `MappedLevelsOf` (`:303-309`) lists only the held levels the connection's reach fills, so a ServiceNow tab shows
  the Team level only and a Linear tab levels 1 and 2 only.
- `RefusalOf` (`:280-294`) refuses add and remove on a level the reach does not fill with a new outcome
  `MappingWriteOutcome.LevelNotFilledByConnector` (wire code `level-not-filled-by-connector`, WHAT/WHY/HOW naming the
  tracker and the highest level it fills). Order: connection missing, Linear no item types, level not held,
  level not filled.
- `Copy` copies only the levels the target fills (`ConnectionMapping.CopyFrom(source, levels)` already takes the level
  list, `ConnectionMapping.cs:126`).
- `ConnectionMapping.WithCreateDefaults` (`:31-45`) writes the level-2 defaults only where the reach fills place 2,
  so a new ServiceNow connection stores no level-2 row.

**The create form uses it.** `useCreateWizard` (`hooks/useCreateWizard.ts:151-164`) keeps only the connections
whose `highestFillablePlace` is null or at least the level's place (`useLevels` ordinal). Same filter on the
connection picker of a unit's edit form (D29 connection change). Server side, the unit create and the connection
change refuse a connection that cannot fill the unit's level (`UnitSettingsService`, existing refusal surface,
same `LevelReach` owner), so the API cannot bypass the form. ServiceNow's own refusal
(`ServiceNowWorkTrackingConnector.cs:923-935`) stays as the connector's second line.

**DL29.** Adding a level is untouched: `LevelAdministrationService` does not consult `LevelReach`. The empty create
form is the only consequence (sketch K3). The "not set up yet" marker is Epic 6349 #6750 and is not built here.

**DL30, silent delete.** One owner: `ConnectionMappingSweep` (application service in OrganisationSetup) removes every
`ConnectionLevelMappings` row whose level the connection's reach does not fill. It runs:
1. at start-up, as one more idempotent step of `OrganisationStructureMigrator`
   (`Adapters/Startup/OrganisationStructureMigrator.cs:28`). This is the upgrade: today every ServiceNow connection
   holds a level-2 row (create defaults) and a Linear connection may hold rows on place 3 and up;
2. after a level is added or removed, since a level inserted right above the Teams moves places and can push a
   Linear row out of reach (`OrganisationStructure.AddLevelAbove`, `Domain/Structure/OrganisationStructure.cs:100`).
No log line, no upgrade note (DL30 "silently"). Rows are deleted, not hidden; the read filter keeps the screen right
in the moment between a level move and the sweep.

Why no EF migration: the rule needs the tracker kind and the level's place; written once in C# it has one owner,
whereas a SQL migration per provider would restate it three times and still miss the level-move case.

**Units already on an unfillable level** (for example a Linear unit created on place 3 after feature B): not deleted,
not changed; they refresh as today. See Q1.

### D2 (#6859): a CSV file carries items of any level

**Design: no new production behaviour expected; prove it and document it.**
- A row names its level through its **type**: each level's units read the types the connection maps onto that level
  (Connection mapping, entered by hand for CSV, D28), and `CsvWorkTrackingConnector.cs:208` keeps only those rows.
  One file may carry every level; each unit uploads it (or its own cut) and keeps its level's rows.
- A row names its parent through the **Parent Reference Id Column** (`:194`), on every level; the roll-up joins on
  `ParentReferenceId == ReferenceId` (`FeatureWorkReader.cs:54-61`).
- Owning Team and Estimated Size columns are read on every upper level but matter only right above the Teams
  (default size, DD9); the docs say so.
- If the oracle shows a gap (a level-3 CSV unit not receiving its children), the fix is in the slice and keeps the
  rules above. No level column: the type already says the level; a second column would be a second owner of one fact.
- Docs: `docs/concepts/worktrackingsystems/csv.md:73-90` rewritten for levels: the leaf level, then every level above,
  one example file with three levels in the seeded terms (Work Item, Feature, and a third level's item word), the
  parent column linking each row to the level above. No "Epic" (CLAUDE.md terminology rule).

### D3 (#6860): the client check (DD29)

Clients repo: `/storage/repos/lighthouse-clients` at 5e9ee93 (read only). Routes it calls (all under `/api/v1`),
taken from `packages/*/src` (non-test):

| Route family | Answers after A-C and F1? | Note |
|---|---|---|
| `/teams`, `/teams/{id}`, `/teams/{id}/settings`, `/teams/{id}/metrics/*` (17 incl. `sleRisk`) | Yes | `TeamController`, `TeamMetricsController`, `TeamFeatureSizeMetricsController` stay as forwarding routes (DD28) |
| `/teams/{id}/refinement`, `/teams/{id}/refinement/work-items/{item}` (+ `/votes`) | Yes | `RefinementController.cs:12`, `RefinementVotesController.cs:21` |
| `/portfolios`, `/portfolios/{id}`, `/portfolios/{id}/refresh`, `/portfolios/{id}/metrics/*` (15) | Yes | `GET /portfolios` lists level 2 only (`API/UpperUnitCollectionEndpoints.cs:45`) |
| `/teams/{id}/reports[/{rid}]`, `/portfolios/{id}/reports[/{rid}]`, `/reports` | Yes | kept and deprecated (DL70); F1 adds level routes beside them |
| `/deliveries/{id}`, `/deliveries/{id}/metrics-history`, `/deliveries/portfolio/{id}` | Yes on main (`DeliveriesController.cs:45-50`) | lane C S3/S4 must keep `/deliveries/portfolio/{id}` and the Delivery's portfolio id field (DL66 keeps them to the contract step) |
| `/features?...`, `/features/references?...`, `/features/{id}/workitems` | Yes | `FeaturesController` |
| `/forecast/manual/{teamId}`, `/forecast/backtest/{teamId}` | Yes | `ForecastController` |
| `/worktrackingsystemconnections[/{id}]`, `/terminology/all`, `/version/current`, `/auth/mode`, `/usagedata/*`, `/recurring-blackout-rules[/{id}]` | Yes | unchanged; `highestFillablePlace` is additive |

Findings:
1. **Nothing the clients use is removed.** No major version is needed (DD29).
2. **Level-3 reports show in `/reports`** with `ownerKind: "portfolio"` (lane C `Models/Reports/ReportReadModels.cs:50`
   keeps the deprecated field, `OwnerLevel` beside it). The client labels them "Portfolio <name>"
   (`packages/client/src/reportWording.ts:236-271`) and, asked to open one, calls `/portfolios/{n}/reports/{rid}`,
   which resolves the upper unit by number on any level (`Modules/Reports/Application/ReportOwnerLookup.cs:16-17`,
   `UnitReader.cs:27`). It works, under the wrong word. Q2.
3. **`/portfolios/{id}` answers a level-3 unit given its number** (same lookup). The list never offers it, so DD29's
   "not reachable" holds for a client that starts from the list.
4. Not verified in DESIGN: every **wire field** the clients' parsers read. E4 verifies it by running the clients'
   CLI and MCP against a local instance with three levels and the clients' own test suite.

## 3. Slices (nwdes feature `epic-6455-e-every-tracker-and-client`, at most 5)

| Slice | ADO | Delivers | EF migration | Size |
|---|---|---|---|---|
| E1 | #6858 | Connection mapping shows only the levels a connection can fill; add, remove and copy on another level are refused with a clear reason; a new connection stores defaults only on levels it fills; stored rows on unfillable levels are deleted at start-up and after a level move | No | 1 day |
| E2 | #6858 | The create form and a unit's connection picker list only connections that can fill its level; the server refuses the rest; an empty list says why | No | < 1 day |
| E3 | #6859 | A CSV file carries items of any level: a level-3 CSV unit reads its rows and its children roll up (oracle on the port); fix only if red for a real gap; csv.md rewritten for levels | No | < 1 day |
| E4 | #6860 | The clients still answer on levels 1 and 2: every route and field they use, checked against a three-level instance; fixes only where broken (Q2 decides the report label) | No | < 1 day |

Order: E1, then E2 (it reads `highestFillablePlace` from E1), then E3 (independent, may run beside E2), then E4 last,
after lane C's S3, S4 and F1-F4 are on main, since it checks what they changed. Each slice ships alone. No new
walking skeleton; the Epic's B1 skeleton stands.

## 4. UI sketches (to walk through with the maintainer at the start of DELIVER)

Usage-data event: left to DEVOPS.

**K1. Connection mapping, a ServiceNow connection (E1).** Reuses `ConnectionMappingTab` and `ConnectionMappingLevels`
(chip rows, `+ Add type`). Only the Team level row; no hint about the missing levels (DL30 "silently").

```
Organization > Connection mapping
 [ Jira Cloud ] [ ADO main ] [ ServiceNow ITSM ] [ Linear ]
 ----------------------------------------------------------
 Team level
  (Incident x) (Request x)   + Add type
```

ADO (fills every level) shows all held levels, unchanged:

```
 Team level      (User Story x) (Bug x)  + Add type
 Portfolio level (Feature x)             + Add type
 Program level   (Epic x)                + Add type
```

Linear: the existing read-only note, now with levels 1 and 2 only.
- Loading: the existing `LoneSpinner` inside the section (`ConnectionMappingTab.tsx:38-44`).
- Failure: the existing `CouldNotLoad` with "Try again" (`:26-36`).
- A refused add (another session, API): the existing refusal snackbar shows the server words, for example
  "ServiceNow fills only the Team level, so Program level cannot list item types. Map the types on a connection
  that can fill Program level."

**K2. Create form on a level, connection step (E2).** Reuses `CreateWizardShell`'s connection list (`:214`).

```
New Program                                  (level 3)
 Connection
  ( ) Jira Cloud
  ( ) ADO main
  ( ) CSV upload
                       (ServiceNow ITSM and Linear are not listed)
```

- Loading: the wizard's existing loading state while `getConnections` answers (`useCreateWizard.ts:151-164`).
- Failure: today the error is only logged (`:161-163`) and the list stays empty. Proposed: the existing wizard
  error alert "Could not load the connections. Reload the page to try again." so an empty list never reads as
  "none can fill this level". Q3.

**K3. Create form when no connection can fill the level (E2, DL29).**

```
New Program                                  (level 3)
 Connection
  No connection can fill the Program level. ServiceNow fills only the Team level
  and Linear up to the Portfolio level. Add a Jira, Azure DevOps or CSV
  connection under Settings > Connections.
                                                       [ Cancel ]
```

Words use the instance's level terms; the tracker list is built from `highestFillablePlace`, not hard-coded.

**K4. A unit's edit form, connection picker (E2).** Same filter as K2; the unit's current connection stays listed
even when it no longer fills the level (Q1), marked "(cannot fill this level)". Loading and failure as K2.

E3 and E4 change no screen (docs only for E3).

## 5. Host-starting test classes whose subject this feature changes

Cost: not found. The last 8 green runs on main (`gh run list --branch main --status success -L 8`) are docs, Tauri
feed, ServiceNow PDI and demo workflows; none carries a `test-timings-backend` artifact. **Open point**: take the cost
from the next green backend CI run at the start of DELIVER.

| Class | Why it starts a host | Subject changed by | Plan |
|---|---|---|---|
| `Contracts/ConnectionMappingWireContractTest` | wire contract (allowed) | E1 (levels listed, new refusal code) | Stays a wire contract; one row for the new refusal code. Level-filtering rows go to the service port. |
| `Contracts/ConnectionMappingCopyWireContractTest` | wire contract (allowed) | E1 (copy limited to fillable levels) | Stays; no new host row, copy rule pinned at the port. |
| `Modules/TrackerIntegration/Adapters/Connectors/Csv/CsvWorkTrackingConnectorTest` | on `HostUsersStillToMove` (`TestHostUseGuardTest.HostUsersStillToMove.cs:286`) | E3 | Move down in E3: the connector reads a string, no host needed; the rows it touches go to unit level. |
| `Csv/CsvDemoJourneyWithStateMappingTest` | listed (`:285`) | E3 (only if CSV code changes) | Move in E3 if touched, else a test lane beside E4. |
| `Connectors/ConnectorsWithoutDependenciesTest` | listed (`:284`) | E1 (ServiceNow and Linear capabilities) | Not edited by E1; test lane beside E2, one class, own worktree. |
| `API/Security/S16_ValidateEndpointAccessTests` | listed (`:217`) | E2 only if the validate route refuses an unfillable level | Reason to stay unless E2 touches it. |

## 6. Rigor profile (proposal)

| Slice | Profile | Why |
|---|---|---|
| E1 | thorough (opus / sonnet) | deletes stored data at start-up and after a level move; one owner for the rule across domain, service, sweep and wire |
| E2 | standard (sonnet / haiku) | a filter in the form plus one server refusal over E1's rule |
| E3 | standard (sonnet / haiku) | an oracle and docs; code only if the oracle finds a gap |
| E4 | standard (sonnet / haiku) | a check across two repos; fixes expected to be small or none |

## 7. Context map (ADR-270) and UI surface (ADR-271)

- Contexts: **Tracker integration** (owns `LevelReach` / `FillableLevels`, what a tracker can fill) and
  **Organisation set-up** (Connection mapping, unit create, the sweep). Edge: Organisation set-up reads Tracker
  integration's published capability (conformist, through its Contracts namespace), the same direction as
  `SupportedConnectionDefaults` today.
- New term for the Tracker integration glossary: **level reach** = the levels a connection's tracker can fill.
- Domain events: none published. The sweep reacts to a level being added or removed; if ADR-270's reserved
  `LevelIntroduced` is built by then, the sweep subscribes to it; otherwise it is called by the level service.
- UI surface: **Organization** (Connection mapping) and the unit create/edit form, both where they already live. No move.
- ADR-270 and `ARCHITECTURE.md` §4 get the glossary line and the edge in E1.

## 8. Architecture summary for the maintainer

```
 Driving                      Application                     Domain / Contracts            Driven
 ------------------------     ---------------------------     -------------------------     -------------------
 ConnectionMappingsCtrl (M) -> ConnectionMappingAdmin (M) ---> ConnectionMapping (M)          ConnectionMappingStore (=)
 Connections DTOs (M:+field)  ConnectionMappingSweep (N) ----> LevelReach (N)  <-- FillableLevels (N, TrackerIntegration)
 Unit create/edit ctrl (=)  -> UnitSettingsService (M)  ----> LevelPosition (=)
 OrganisationStructureMigrator (M: +sweep step)               CsvWorkTrackingConnector (= unless E3 finds a gap)
 Frontend: useCreateWizard (M), ConnectionMappingTab (=, data narrower), csv.md (M)
 N = new, M = modified, = = unchanged.  No new external call.  No EF migration.
```

Unchanged: the connectors' fetches, write-back (levels 1-2, DD27), the report and team/portfolio routes, the clients
(unless E4 finds a break).

Patterns weighed:

| Pattern | Decision | Why |
|---|---|---|
| Value object `LevelReach` (`Every` / `UpTo(LevelPosition)`) | Chosen | one question `Fills(position)`; no place-number compare (DL13); no nullable bound in the domain |
| Static per-tracker table (like `SupportedConnectionDefaults`) | Chosen | pure, no connector instance needed by Organisation set-up; follows the existing precedent |
| A method on `IWorkTrackingConnector` (strategy per connector) | Rejected | Organisation set-up would need the connector factory for a constant; more wiring, same answer |
| EF migration for the silent delete | Rejected | rule restated per provider in SQL and blind to later level moves |
| Startup step plus level-change call (one sweep) | Chosen | one owner of the delete, idempotent, covers upgrade and later moves |
| Hide on read only, never delete | Rejected | DL30 says delete; hidden rows would come back after a level move |
| Domain event `LevelIntroduced` for the sweep | Chosen if built by then, else a direct call | events are the default between contexts; not worth building the event for this alone |
| A level column in CSV | Rejected | the type already names the level; two owners of one fact |
| Optimistic concurrency on mapping rows | Kept as is | the sweep deletes rows; a concurrent admin write on a row the sweep removes fails with the existing "changed meanwhile" |

## 9. Questions for the maintainer (DESIGN)

**Q1. A unit already on a level its connection cannot fill** (for example a Linear unit created on level 3 after
feature B). Recommendation first.
- (a, recommended) Leave it as it is: it keeps refreshing; its edit form keeps its connection listed and marked
  "(cannot fill this level)"; a new pick must be a connection that can fill it. Nothing is lost.
- (b) Refuse its next refresh with a reason. Clear, but turns a working unit red without the user changing anything.
- (c) Count them in the upgrade and say so. Contradicts "silently" in spirit; more work.

**Q2. Level-3 reports in the clients' report list** (`/reports` carries them as `ownerKind: "portfolio"`).
- (a, recommended) Leave it until #6749: they open correctly, only the word says "Portfolio". DD29 accepts that
  level 3+ is not a client concern; no client change, no backend change.
- (b) The client skips reports whose `ownerLevel` is above 2. Small client patch release; hides data a user can read.
- (c) The backend leaves level-3+ reports out of the deprecated `ownerKind` answer. Changes a field the client
  reads; risks a major version, which DD29 wants to avoid.

**Q3. The create form when the connection list fails to load** (today an empty list, error only in the console).
- (a, recommended) Show the existing wizard error alert "Could not load the connections. Reload the page to try
  again." inside E2, because E2 adds the "no connection can fill this level" message and the two must not look alike.
- (b) Leave it; a separate bug item.

## Maintainer decisions (DESIGN review, 2026-12-19)

- DE1: sketches K1-K3 accepted as sketched (Connection mapping shows only fillable levels, no hint; create form lists only connections that can fill the level; K3 empty-list text). K4 drops its "(cannot fill this level)" marker, see DE2.
- DE2 (Q1): **not a use case**: levels above 2 are not released yet, so no unit can sit on a level its connection cannot fill. No handling, no marker, no test for it.
- DE3 (Q2): level-3 reports labelled "Portfolio" in the clients' report list stay as they are until Epic #6749. No client or backend change.
- DE4 (Q3): E2 shows the existing wizard error alert "Could not load the connections. Reload the page to try again." when the connection list fails to load.
- DE5 (rigor): E1 thorough (opus crafts, sonnet reviews); E2, E3 and E4 standard (sonnet crafts, haiku reviews).
- Still to do before DELIVER: DEVOPS (usage-data question), the CI test-timings cost of the section 5 classes, and E4's wire-field check. DELIVER starts after feature C's close-out.

## Wave: DEVOPS (2026-12-19)

- Platform risk: none. No new external call, no EF migration, no new configuration; the sweep is a start-up step of the existing migrator and is idempotent.
- Usage-data event: **N/A**, because the feature narrows choices a user already has (which levels and connections are offered) and adds no new action; a count of "connection offered on a level" would measure the rule, not use. CSV on any level is used through the existing connection and refresh events.

- DE6 (maintainer 2026-12-19): no CI test-timings costs for the section 5 classes; skip that step.

## E4 (#6860) result, 2026-12-19: the clients still answer on levels 1 and 2

Checked read-only against origin/main 79f03df0d (features A-C S1-S4 and fixes F1-F4), on a throwaway instance with three
levels (demo Teams and one Portfolio, plus a level-3 unit with its own report), with lighthouse-clients at 5e9ee93:

- CLI (`lh`): every route family in the D3 table answered with exit 0 and the expected facts: Teams (incl. all 13 metrics
  and sleRisk), refinement, Portfolios (list shows level 2 only) and their metrics, reports (team, portfolio, `/reports`,
  incl. the level-3 report), Deliveries (+ metrics), features (+ references, work items), forecast manual and backtest,
  connections, blackout rules (create, list, delete), usage data, version and auth mode.
- MCP stdio: 51 `tools/call` runs over every tool family, none with `isError`.
- New wire fields (`ownerLevel`, `unitsBelow`) are additive and ignored by the parsers. Nothing the clients read was
  removed or renamed: no client change, no major version (DD29 holds).
- As decided (Q2, until #6749): a level-3 report shows under the "Portfolio" word, and `/portfolios/{n}` answers a
  level-3 unit by its number while the list never offers it.
- Not covered: the clients' Docker smoke script (needs an image), refinement votes and comments (no refinement states in
  the demo Team), a Feature with a level-3 parent.
- Outcome: E4 needs no code. Story #6860 is closed with this note.
- DE7 (maintainer 2026-12-19): E3 (#6859) waits for tomorrow and most likely runs in parallel with E1/E2 (its own small lane or beside them): expected to be a port test of a three-level CSV unit plus the csv.md rewrite and the CsvWorkTrackingConnectorTest move-down, code only if the test finds a gap.

## Wave: DELIVER / Host rulings on the S1 oracle (2026-12-20)

The S1 acceptance designer raised four design points; none changes what a user sees, so the host rules:

- H1: a write on a Linear connection keeps answering `connector-uses-no-item-types` first, on every level (D28: Linear's
  mapping is read-only). The "level not filled" words are reached through ServiceNow; that is enough.
- H2: a held level never changes place today: "add above the Teams" is refused while a level above exists, and add or
  remove only change the top level. The sweep still runs after every level add and remove (it is cheap and keeps the
  rule true if insertion is allowed later); the oracle pins it with a removed level that comes back.
- H3: `level-not-filled-by-connector` answers **409 Conflict**, like the other refusals of a write the current state
  forbids. The wire row may pin 409.
- H4: the oracle matches the new outcome by its declared name, so the RED is semantic.

### Host rulings during the S2 slice review (2026-12-20)
- H5: when the supported-tracker list cannot be loaded, the empty-list sentence names no tracker ("Add a connection under Settings > Connections.") rather than the DE4 load-failure look; DE4 stays the look for a failed load of the configured connections. No guessed list is ever shown.
- H6: `useCreateWizard` keeps `place` defaulting to `level` only for the approved hook oracle, which passes `level` as the place; every production caller passes the level's place (or null while it loads, which offers nothing and shows no empty text). Removing the default would mean editing an approved oracle for no behaviour a user can see.
- H7: tests the crafter writes outside the oracle (unit and component tests that failed first, e.g. CreateUpperUnitWizard.connectionsByPlace.test.tsx) are part of the slice and stay: the oracle is the public acceptance, not the list of every test a slice may hold (the test-writing skill asks for these tests).
- H8: the create wizard's failed connection load is pinned by the oracle row at EditUpperUnit.test.tsx ("says the connections could not be loaded instead of showing an empty list"). The one uncovered path, a failed read of the levels showing the could-not-load look, gets a crafter test that fails first; no oracle change.

### Maintainer decision (2026-12-20): joint finalize with Epic 6349
Docs prose and screenshots of Epics 6455 and 6349 are finalized once, together, when 6349 is done; they ship in one release. Feature E's finalize answers those two items "deferred to the joint 6455+6349 finalize" and runs every other item as usual.
- H9: claims in csv.md (prose, verified by review) are checked by reading the connector and unit-refresh code, not by tests (nwdes: never pin prose in a test). The S3 review's F3 therefore means: verify each named claim against the code and fix or remove any that the code does not do; no test is added for prose.
