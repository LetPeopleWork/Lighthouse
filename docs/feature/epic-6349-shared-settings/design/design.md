# Epic 6349 — DESIGN: set shared settings once on the connection, per level

- **Wave**: DESIGN, 2026-12-21, AFK, propose mode. Architect: nw-solution-architect.
- **Binding input**: `../feature-delta.md`, maintainer decisions M1–M28. **M25–M28 win over every earlier answer.**
- **Paradigm**: `object_oriented` (CLAUDE.md, ADR-241 "the owner answers with the effective value"), ports and adapters,
  `Modules/` layout per ADR-270 Decision 6. Frontend: React function components with keyed TanStack queries.
- **Decisions**: `DS1`… in `../feature-delta.md` § "Wave: DESIGN / [REF] Design decisions". Questions: `DQ1`… there.
- **Draft ADRs**: `adr-299-a-shared-setting-default-is-held-per-connection-and-level.md`,
  `adr-300-a-stored-tracker-secret-is-used-only-for-the-address-it-was-entered-with.md` (numbers reserved: 299, 300;
  the highest found on `origin/main`, the local tree, the lane worktrees and git history was 298).
- **Models**: `models/level_default_rekey.qnt`, `models/secret_on_url_change.qnt` (§9).

## 0. What the Epic is, in one picture

The Epic moves what exists (M25). Nothing new is invented except the key: today's defaults are keyed by kind (Teams,
Portfolios); after S1 they are keyed by (connection, level). Additional fields and write-back move on screen and get
their own small API (S2, S3). S4 adds one backend rule. S5 adds one wizard step and one marker.

```
 DRIVING ADAPTERS                          APPLICATION (ports)                    DOMAIN                         DRIVEN ADAPTERS
 Organization > Connection mapping tab
  (ConnectionMappingTab, MODIFIED)
   GET  connection-mappings/{c}  (+defaults) IConnectionMappingAdministration     ConnectionMapping              ConnectionMappingStore
   PUT  .../levels/{l}/defaults   NEW  ───►  ILevelDefaultsAdministration NEW ──►  LevelDefaults NEW         ──►  EF table ConnectionLevelDefaults NEW
   PUT  connections/{c}/additional-fields NEW IConnectionSaveService MODIFIED      SharedSettingCatalogue NEW     ConnectionStore (EF, existing)
   PUT  connections/{c}/write-back-mappings NEW   FetchShapeWatch (extracted)      WriteBackMappings (exists)
 System > Connections page (MODIFIED)
   PUT/validate connections (S4) ────────►  controllers call CredentialReentry ──►  CredentialReentry NEW   ──►  OAuthCredentialStore (drop grant)
 Unit Settings tab ("Level default")  ───►  unit settings routes (unchanged)       UnitOnItsConnection MODIFIED   Connectors (unchanged)
 Create-connection wizard (S5) ─────────►  POST connections (+levelTypes)          ProposedItemTypes NEW
 Organization > Levels marker (S5) ─────►  GET levels (+mappedOn)                 OrganisationStructureQuery MOD.
        all writes that move a unit's fetch ──► publish ConnectionFetchShapeChanged (existing) ──► Work Items refreshes those units
```

## 1. Common decisions (every Story)

| Fact | Decision | Why |
|---|---|---|
| Key | (connection id, level id). The level id is the fixed internal id (6455 DD14), never the position. | M5, M8; ADR-274 keys the mapping the same way |
| Which setting on which level | One domain catalogue, `SharedSettingCatalogue`, asked with `LevelPosition` (C6, DL13): Parent sources and Estimation on **every** level, the top included; Dependency, Size Estimate and Feature Owner field on **the level right above the leaf** only (M25, M27). Never a level number. | M25, M27 replace M7 |
| Tracker support | Kept, orthogonal: `SupportedConnectionDefaults` (CSV: only Estimation and Feature Owner; Linear and ServiceNow: none). Offered = catalogue AND tracker. | Existing rule, reused |
| Follow/own | Unchanged: `SettingSource` per setting on the unit (ADR-241). `SettingSource.ConnectionDefault` keeps its **name** (enums go out as strings; renaming it breaks the frontend and older clients). Only the UI copy says "Level default" (M20). | M8, M20 |
| Concurrency | Every write is compare-and-set: the defaults row's `ConcurrencyToken` (S1), the connection's token (S2–S4). Stale → 409 "Someone changed this meanwhile." | C11 |
| Refetch | A save that moves what units fetch publishes the existing `ConnectionFetchShapeChanged` with exactly the units whose `FetchFingerprint` moved. The UI asks first with the existing `UpdateQuestion` ("Update now" / "Save only"). No new event. | C10, ADR-242 |
| Migrations | Through `Create-Migration.ps1` on every provider; expand-only (§2.5). | CLAUDE.md |
| RBAC | Writes `RbacGuard SystemAdmin` (as the mapping and the connection page today). Reads: GET connection mapping stays `SignedInOnly`. Follow/own on a unit: the unchanged unit-settings guard. No new permission. | DISCUSS RBAC table |
| Comments | Plain-language why, no feature ids (CLAUDE.md). | |
| Prerequisites (M12) | **#6540** lands first. Assumed result: `GET worktrackingsystemconnections/{id}` no longer writes; predefined additional fields are registered by a non-GET writer (create, connector sync). S2's field list reads them as stored. **#6869** was removed (M38): its checks already live in shared API helpers that all four unit save routes call. S1 touches only where a unit reads its default (`UnitOnItsConnection`), not that save path. If #6540 lands differently, the first slice of S1/S2 re-reads the touched files before its RED. | M12 |

## 2. S1 (#6923) — the shared defaults move to Connection mapping, keyed by level

### 2.1 Driving adapters

| Adapter | Change | Mark |
|---|---|---|
| `GET /api/{v1,latest}/connection-mappings/{connectionId}` (`ConnectionMappingsController.GetMapping`) | `ConnectionMappingDto.levels[]` gains `defaults` (`parentSources`, `estimation`, `dependencyField`, `sizeEstimateField`, `featureOwnerField`; each **absent** when the level does not offer it, `null` when offered and not set) and `defaultsVersion` (opaque). Additive. | MODIFIED |
| `PUT /api/{v1,latest}/connection-mappings/{connectionId}/levels/{level}/defaults` body `{ parentSources?, estimation?, dependencyField?, sizeEstimateField?, featureOwnerField?, version, startUpdates }` | Sets the level's defaults. 204 / 400 / 404 / 409 (§2.6). | NEW, same controller (the mapping API stays in one place) |
| `PUT /api/{v1,latest}/worktrackingsystemconnections/{id}` with legacy `defaults` | **Kept one release** (expand-only, C12): `*ForTeams` write the leaf level's row, `*ForPortfolios` the row of the level right above the leaf, through the same `ILevelDefaultsAdministration`. GET connection keeps answering `defaults` from those two rows. | MODIFIED (compatibility shim, removed one release later, DS13) |
| Frontend `ConnectionMappingLevels.tsx` | Under each level a "Shared settings" block, `LevelSharedSettings` (new component, one per level), reusing the editors that leave `ConnectionDefaultsSection`: `ParentSourcesList`, `EstimationDefaultEditor`, `ConnectionDefaultFieldSelect`. Which rows show comes from `defaults` (absent = not offered), never from a level number. | MODIFIED / NEW component |
| Frontend `ModifyConnectionSettings.tsx` | `ConnectionDefaultsSection` removed; one link "Mapping and shared settings: Organization › Connection mapping ›" to `/settings/organization/connection-mapping?connection=<id>` (the tab selects that connection's sub-tab from the query parameter). | MODIFIED; `ConnectionDefaultsSection.tsx` deleted when no caller is left |
| Unit Settings tab (`ParentSourcesSetting.tsx`, `ConnectionDefaultFieldSelect.tsx`, `EstimationFieldComponent.tsx`, `OwnershipComponent`, `DependenciesComponent`, `FeatureSizeComponent`) | Radio label "Connection default: …" → "Level default: …" (M20). The value already comes in the unit settings DTO (`*DefaultName`), now read from the level. | MODIFIED (copy) |

### 2.2 Application services and ports

| Piece | Decision | Reuse |
|---|---|---|
| `ILevelDefaultsAdministration` / `LevelDefaultsAdministrationService` in `Modules/OrganisationSetup/Application/LevelDefaults/` | `Read(connectionId)`; `Set(connectionId, LevelId, LevelDefaultsEdit, version, startUpdates)` → `LevelDefaultsWriteOutcome` (closed union: `Done`, `ConnectionNotFound`, `LevelNotFound`, `NotOfferedOnLevel(settings)`, `NotSupportedByTracker(settings)`, `NamesNoFieldOfConnection(settings)`, `ParentSourcesCannotBeKept(violations)`, `ChangedMeanwhile`). Collects every independent refusal in one pass (`gate:reject-all-at-once`). | **CREATE_NEW**: nothing owns "a level's defaults". Semantic-duplicate check: `ConnectionSaveService` today decides "a connection default changed → log it, find followers, publish refetch". That knowledge is **extracted, not copied** (§2.7) into `FetchShapeWatch` and used by both. |
| `FetchShapeWatch` (`Application/Connections`) | Snapshot each unit's `FetchFingerprint` on the connection before the edit; after the commit, diff with `OwnersWhoseFetchMoved.Between` and build `ConnectionFetchShapeChanged`. The event is built in a synchronous method (the architecture test note at `ConnectionSaveService.cs:272`). | **EXTRACT** from `ConnectionSaveService`; REUSE `FetchFingerprint`, `OwnersWhoseFetchMoved` |
| `ConnectionSaveService` | Loses the default bookkeeping (`DefaultsBeforeSave`, `PointTheDefaultsAtTheFieldsAddedInThisSave`, the per-default log; the log line moves to the level-defaults service, naming the level). Keeps fields-in-use and the refetch through `FetchShapeWatch`. `FieldsStillInUseAmong` reads **every level's** defaults; the refusal names "the {level plural} level's Estimation", so a field a level-3 default uses cannot be removed. | MODIFIED |
| `IWorkTrackingSystemConnectionUsage` | "Who follows" counts become per level (used by the connection list's "used by"). | MODIFIED |
| Start-up `LevelDefaultsSeeder` (`Adapters/Startup/`) | The data half of the upgrade (§2.5). | NEW, follows `LevelFreshnessSeeder` |

### 2.3 Domain

| Piece | Decision | Mark |
|---|---|---|
| `SharedSetting` (enum: `ParentSources`, `Estimation`, `DependencyField`, `SizeEstimateField`, `FeatureOwnerField`) | Replaces the kind-carrying `ConnectionDefaultSetting` (`ParentOverrideForTeams`…). `ConnectionDefaultSetting` stays only inside the legacy DTO shim and goes with it. | REPLACE (the kind leaves the identity) |
| `SharedSettingCatalogue` | `OfferedOn(LevelPosition, WorkTrackingSystems) → IReadOnlySet<SharedSetting>`: the one place that says where a setting applies. | NEW (OrganisationSetup Domain) |
| `LevelDefaults` (value object) | One level's defaults: `ParentSources?`, `EstimationBundle`, three `int?` field ids. Its smart constructor refuses a setting the level does not offer; `Default(SharedSetting)`; `With(edit)`. Value equality. | NEW |
| `WorkTrackingSystemConnection` | Gains `LevelDefaults` (an owned collection loaded with the connection, as today's columns are) and `DefaultsFor(LevelId) → LevelDefaults` (empty when no row). The kind columns stay and are **written** in step for the leaf level and the level right above (expand-only); nothing new reads them. | MODIFIED |
| `UnitOnItsConnection` | The three abstract `*ConnectionDefault` members move into the base and read `Connection.DefaultsFor(Unit.LevelId)`; `TeamOnItsConnection` / `PortfolioOnItsConnection` lose their kind-keyed overrides. A setting **not offered** on the unit's level resolves to "no value" for a following unit (DS4, DQ1). An own value still wins. | MODIFIED |
| `Unit`, `Portfolio`, `StoredSetting`, `IncomingSetting`, `EffectiveSetting` | Unchanged. | REUSE |

**Why this carrier (ADR-299 draft)**: one typed row per (connection, level). Rejected: a key/value row per (connection,
level, setting) (DIVERGE direction 1). After M25 the set is fixed at five settings, and the follow-up Epic's Closed Items
Cutoff costs one more column and one migration; a key/value store would need its own serialization and validation for an
Estimation bundle and an ordered parent list, a second representation of types that exist. Rejected: typed columns on
`ConnectionLevelMappings`: that row exists only once types are stored (`MappingVersion "none"`), Linear and CSV levels may
never have one, and its token guards the type list, so a default edit would 409 a type edit on the same level for no reason.

### 2.4 Driven adapters

| Adapter | Change |
|---|---|
| EF `LighthouseAppContext` | New owned table `ConnectionLevelDefaults` (PK `ConnectionId, LevelKey`; columns `ParentSources` (text, today's converter), `EstimationFieldId`, `EstimationUnit`, `UseNonNumericEstimation`, `EstimationCategoryValues`, `DependencyFieldId`, `SizeEstimateFieldId`, `FeatureOwnerFieldId`, `ConcurrencyToken`). FK to the connection, cascade delete. Owner: Organisation set-up (ADR-292); the connection entity only carries it, as it carries the default columns today. |
| Connectors | Unchanged: they read `UnitOnItsConnection`, which now answers from the level. |

### 2.5 Upgrade (re-key) — K3, M25 "nobody switches"

1. **Schema** (EF migration through `Create-Migration.ps1`, every provider): create `ConnectionLevelDefaults`.
   Expand-only: nothing dropped or renamed; the kind columns stay and are written for one release.
2. **Data** (`LevelDefaultsSeeder`, at start-up before the host serves requests, idempotent: inserts only missing rows).
   For each connection and each **level that exists at the upgrade**:
   - the leaf level ← today's `*ForTeams` values (Parent sources, Estimation);
   - every upper level ← today's `*ForPortfolios` Parent sources and Estimation (M27: levels 3+ carry what level 1 carries);
   - the level right above the leaf ← also today's Dependency, Size Estimate and Feature Owner `*ForPortfolios` fields.
   No unit row is written: every `SettingSource` and own value stays as it is.
   - Why C# and not SQL: the position rule and the parent-list text format are domain code (`LevelPosition`,
     `ParentSources.ToStoredText`); SQL would be a second owner of both. ADR-293 rejected a start-up step for the units
     because code read before it ran; this seeder runs in the start-up sequence before requests are served.
3. **A level added after the upgrade** starts with no defaults (tracker's own parent, no estimation field). It has no
   units yet, so no unit changes (open point "start values of levels 3+", DS3).
4. **Why every existing unit keeps its values**: a following leaf unit read `*ForTeams`, now the leaf row with the same
   values; a following upper unit on any level read `*ForPortfolios` (it is a `Portfolio` instance today,
   `PortfolioOnItsConnection.cs:32-42`), now its level's row with the same values. **Exception, found by the model
   (§9)**: a level-3+ unit that **follows** today's Portfolio Dependency, Size Estimate or Feature Owner default reads
   "no value" afterwards, because M27 offers those only on the level right above the leaf. Levels 3+ were never released
   (last release v26.11.28.7; levels 3+ came with Epic 6455, which ships together with this Epic), so no customer unit is
   affected; dev and demo data are. → **DQ1**.
5. **Downgrade**: the previous build reads the kind columns, which S1 keeps writing for the leaf level and the level right
   above, so it keeps working. An edit made by the old build after a downgrade is not carried into the new table on the
   next upgrade (the seeder skips existing rows). Accepted under 6455 DD8 (no safeguards for reconfiguration).
6. **Check (K3)**: an in-process SQLite test with a database in the previous schema, comparing each unit's
   `FetchFingerprint` before and after the upgrade (the oracle of S1.1); plus the manual check on a copy of a real
   database (`Restore-DbBackup.ps1`) at S1 review.

### 2.6 Failure algebra (S1)

| Outcome | HTTP | Code / message |
|---|---|---|
| Connection missing | 404 | existing `this.ConnectionNotFound` |
| Level missing | 404 | existing `this.LevelNotFound` |
| A setting sent that the level does not offer | 400 | `level-default-not-offered`: "The {level} level has no {setting}. Nothing was saved." (lists all) |
| A setting the tracker does not support | 400 | existing `connection-default-not-supported` wording |
| Names a field the connection does not have | 400 | existing `connection-default-field-unknown` |
| Parent list cannot be kept | 400 | existing `connection-parent-sources-refused` texts, naming the level instead of Teams/Portfolios |
| Stale version | 409 | existing mapping look: "Someone changed this meanwhile. Reload to see the current value." |
| Saved, refetch could not be published | 204 | logged as today (the `CA1031` reason in `ConnectionSaveService`); units update on schedule |

Every refusal is decided on the pure `LevelDefaults` edit before any write.

### 2.7 Prefactoring (separate `refactor` commits before the behaviour change)

| File the slice touches | Types it holds | Decision |
|---|---|---|
| `Modules/OrganisationSetup/Application/Connections/ChangedConnectionDefault.cs` | `OwnerWords`, `PendingDefault`, `UpdatesQueued`, `ParentSourcesMoved`, `OwnersMoved`, `ChangedConnectionDefault` | **split-now** in S1.2: each record to its own file in `Application/Connections/` (`owner_words`-style names per C#: `OwnerWords.cs`, …) before the change deletes `PendingDefault` and `ChangedConnectionDefault` |
| `Modules/OrganisationSetup/Domain/ConnectionFieldDefaults.cs` | `DefaultHeldFor`, `ConnectionFieldDefault`, `ConnectionFieldDefaults` | **split-now** in S1.2: `DefaultHeldFor.cs`, `ConnectionFieldDefault.cs`; all three are then replaced by `SharedSetting`/`SharedSettingCatalogue` |
| `Modules/OrganisationSetup/Application/Connections/IConnectionSaveService.cs` | interface, `ConnectionSaveHandle`, `NamedField`, `ConnectionSaveOutcome` | **split-now** in S1.2 |
| `Models/SupportedConnectionDefaults.cs` | enum `ConnectionDefaultSetting`, static class | **split-now** in S1.2 (the enum then lives only for the DTO shim) |
| `Modules/OrganisationSetup/Application/Connections/ConnectionSaveService.cs` | one type | **extract `FetchShapeWatch`** (L3, preserving), in S1.2. GREEN oracle before and after, unchanged: `ConnectionFieldChange.Slice01SavesThatStartNothingTest` and `ConfigureOncePerConnection.Slice06DefaultChangeUpdatesTheFollowersScenarios` |
| `Models/UnitOnItsConnection.cs`, `TeamOnItsConnection.cs`, `PortfolioOnItsConnection.cs`, `WorkTrackingSystemConnection.cs` | one type each | not-applicable: one type per file. DL14: S1 removes members only, so the Team/Portfolio rename stays out (DD21) |
| `Models/IncomingSetting.cs` (`StoredSetting`, `IncomingSetting`) | two types | not touched by S1 → no move |
| S2/S3: `API/WorkTrackingSystemConnectionController.cs` | one type | not-applicable; the two merge methods move out to the connection (S2, S3) |
| S4: `API/WorkTrackingSystemConnectionsController.cs` | one type | not-applicable |

### 2.8 Slices (one nwdes feature, `story-6923-level-defaults`)

| Slice | Delivers (user observation through the public port) | Size |
|---|---|---|
| **S1.1** Walking skeleton: the defaults are read per level | After the upgrade, `GET connection-mappings/{c}` shows each level's Parent sources and Estimation, and on the level right above the leaf also Dependency, Size Estimate and Feature Owner, equal to today's values; every unit's fetch is unchanged. Table, seeder, `LevelDefaults`, catalogue, `UnitOnItsConnection` reading the level, the legacy DTO answering from the rows; the tab shows them read-only. | 1 d |
| **S1.2** Edit a level's defaults on Connection mapping | PUT defaults with every refusal; `UpdateQuestion` and `ConnectionFetchShapeChanged` for the followers on that level only; fields-in-use counts every level's defaults; the editors on the tab. Prefactoring moves first. | 1 d |
| **S1.3** The defaults leave the connection page; unit pages say "Level default" | `ConnectionDefaultsSection` removed, the link added, the copy changed on every unit page. | 0.5 d |

First usable: **S1.2**. S1.1 alone is visible but read only.

## 3. S2 (#6924) — additional fields move to the top of the connection's tab, generic

| Layer | Piece | Mark / reuse |
|---|---|---|
| Driving | `GET/PUT /api/{v1,latest}/worktrackingsystemconnections/{id}/additional-fields`, body `{ fields[], concurrencyToken, startUpdates }`, in a new `ConnectionAdditionalFieldsController` (Tracker integration's resource, System Admin). Answers the fields with their ids. | NEW route. **REUSE** the merge: `UpdateAdditionalFieldDefinitions` moves out of `WorkTrackingSystemConnectionController` onto the connection, so both routes call one owner |
| Driving | `AdditionalFieldsEditor` moves to the top of the connection's sub-tab ("Additional fields (all levels)"); removed from `ModifyConnectionSettings`. | MODIFIED |
| Application | `IConnectionSaveService.Open/Commit`: fields-in-use refusal (409 `additional-field-in-use`), refetch through `FetchShapeWatch`. | REUSE |
| Domain | Licence check `SupportsAdditionalFields` → 403, as today. | REUSE |
| Expand | PUT connection keeps accepting `additionalFieldDefinitions` for one release. | MODIFIED shim |
| Failure | 404 connection; 403 licence; 409 stale token; 409 `additional-field-in-use` naming every user (level default, unit, write-back mapping). | |
| EF | none (M25). | |

**Slice S2.1** (feature `story-6924-fields-on-mapping`): fields are added, edited and removed on Connection mapping and
no longer on the connection page; a field in use is refused, naming where it is used. 1 d. First usable: S2.1.

## 4. S3 (#6925) — write-back moves under the leaf level and the level right above it

| Layer | Piece | Mark / reuse |
|---|---|---|
| Driving | `GET/PUT /api/{v1,latest}/worktrackingsystemconnections/{id}/write-back-mappings`, body `{ mappings[], concurrencyToken }`, `ConnectionWriteBackMappingsController`, System Admin, licence-checked (403 without Premium). | NEW route; **REUSE** `UpdateWriteBackMappingDefinitions` (moved onto the connection) and `WriteBackMappings.Refusals()` → 400 list |
| Driving | `WriteBackMappingsEditor` under the leaf level (`AppliesTo = Team`) and the level right above it (`AppliesTo = Portfolio`), filtered by `AppliesTo`. Read only with the Premium notice without Premium; `WriteConsentAlert` under the level for OAuth without write consent; not editable while a refresh reads the settings (as today). Levels 3+ show no block. | MODIFIED |
| Domain | `WriteBackMappingDefinition.AppliesTo` unchanged (Team / Portfolio = leaf / right above). | REUSE |
| Known, unchanged | Units on levels 3+ still write back with the Portfolio mappings (6455 DD27 note: `PortfolioUpdater.cs:146-151`, `ForecastUpdater.cs:335-346`, `WriteBackTriggerService.cs:81-125`). S3 moves "as it is"; follow-up Epic #6927 decides. → **DQ4** (copy under the level-2 block). | |
| Expand | PUT connection keeps accepting `writeBackMappingDefinitions` for one release. | |

**Slice S3.1** (feature `story-6925-write-back-on-mapping`): write-back is edited under its level; what is written back
is unchanged. 1 d. First usable: S3.1.

## 5. S4 (#6926) — the backend refuses a changed address without the secret (M28, M19)

### 5.1 Rule (ADR-300 draft)

A save or validate of an **existing** connection whose **address** differs from the stored one is accepted only when
**every secret option** of its authentication method is sent again. An OAuth connection's stored grant is dropped by
such a save, and a new sign-in is needed before anything is fetched. Any other edit saves with the stored secret.

- **Address** = the connector's address option: Jira `"Jira Url"`, Azure DevOps `"Azure DevOps Url"`, ServiceNow
  `"Instance Url"`. Linear (fixed `api.linear.app`) and CSV have none, so they never count as changed. One owner:
  `ConnectionAddress.Of(connection)` in Tracker integration's Domain, keyed by the option-name constants.
- **Changed** = the normalized stored value differs from the normalized incoming value, with the normalization
  `MergeOptions` already applies (`JiraSiteAddress.ForOption`). Any other difference counts as a change (conservative:
  a false "changed" costs one retype; a false "unchanged" sends the secret elsewhere).
- **Validate**: `PatchWorkTrackingSystemConnectionSecretsIfNeeded` (which fills stored secrets into the DTO) is today's
  leak. It fills them **only** when the address is unchanged. A new connection (id 0) has no stored secret.
- A stale client that sends the **old** address after someone changed it is a change too → refused unless it sends the
  secret (the model's two-admin trace).

### 5.2 Pieces

| Layer | Piece | Mark |
|---|---|---|
| Domain | `CredentialReentry.Judge(stored, incoming) → Allowed | SecretRequired(fieldNames) | SignInRequired` (pure, in `Modules/TrackerIntegration/Domain/`) | NEW |
| Driving | `WorkTrackingSystemConnectionController.Update…` and `WorkTrackingSystemConnectionsController.ValidateConnection` ask it first, before any other check. | MODIFIED |
| Driven | `IOAuthCredentialStore` removes the connection's grant in the same unit of work as the save when the address changed (OAuth). `ConnectionHealthService` already reports a connection without a grant as needing sign-in. | MODIFIED (one store call); REUSE |
| Frontend | `ModifyConnectionSettings`: the secret field is required (Save disabled until typed; there is no separate Validate button, Save checks first) **only while the address differs from the loaded one**, with a hint that names the field as the page shows it, for example "The address changed. Enter the API Token again." (M68). OAuth: changing the address shows "Saving signs this connection out. Sign in again after saving." → **DQ3**. | MODIFIED |
| Clients | `lighthouse-clients` `updateWorkTrackingConnection` doc comment: an address change needs the secret (client patch at finalize; no CLI/MCP caller). | MODIFIED (doc) |

### 5.3 Failure algebra

| Outcome | HTTP | Body |
|---|---|---|
| Save: address changed, a secret missing | 400 | `secret-required-for-address-change`: title "The address of this connection changed.", detail "Enter the secret again to save this connection." Nothing saved. |
| Validate: address changed, secret missing | 400 | `ConnectionValidationResult.Failure("secret_required", "The address changed. Enter the {field as the page shows it} again.", fieldName)`. No call leaves the machine. |
| OAuth save with a changed address | 200 | saved; grant dropped; health says sign-in needed |
| OAuth validate with a changed address and no new grant | 400 | `sign_in_required`: "The address changed. Sign in again." |
| Stale token | 409 | as today |

### 5.4 Slices (feature `story-6926-secret-on-address-change`)

| Slice | Delivers | Size |
|---|---|---|
| **S4.1** | API: a save or validate that changes the address without the secret is refused (400), with it accepted; other edits save without it. Typed-secret methods. | 1 d |
| **S4.2** | OAuth: an address change signs the connection out; validate asks for a new sign-in. | 0.5 d |
| **S4.3** | The connection page asks for the secret only while the address differs, and says why. | 0.5 d |

First usable: **S4.1** (the security review's ask is met at the API, M28).

## 6. S5 (#6750) — the wizard proposes types per level; the "not set up yet" marker

| Layer | Piece | Mark / reuse |
|---|---|---|
| Domain | `ProposedItemTypes.For(WorkTrackingSystems, LevelPosition)`: leaf: ServiceNow `Incident`, Jira `Story`, `Bug`, Azure DevOps `User Story`, `Bug`; right above the leaf: Jira `Epic`, Azure DevOps `Feature`, ServiceNow **none** (DQ2, recommended); higher: none. Linear and CSV: none (the step is skipped, as the mapping says "does not use types"). `OrganisationSetup/Domain/Mapping`. | NEW (fixed list, M17) |
| Driving | `GET /api/{v1,latest}/connection-mappings/proposals?tracker=X` (signed in) → `[{ level, types }]` for every level the organisation has. | NEW route |
| Driving | `POST worktrackingsystemconnections` gains optional `levelTypes: [{ level, types }]`; when sent, the mapping is written with origin `Wizard` in the same request after the connection is stored (`ConnectionMappingAdministration`). Absent → today's behaviour (old clients). | MODIFIED, additive |
| Driving | `CreateConnectionWizard`: a step "Item types per level" before "Name & Create", reusing the type chips of `ConnectionMappingLevels`. | MODIFIED |
| Read side | `GET levels` (`OrganisationStructureQuery`, `LevelView`) gains `mappedOn: string[]`: the names of the connections whose mapping holds at least one type for the level, or whose connector uses no item types. One server-side query (ADR-298). | MODIFIED |
| Frontend | Levels table: "not set up yet · Set up in Connection mapping ›" when `mappedOn` is empty. | MODIFIED |
| EF | none. | |

**Slices** (feature `story-6750-wizard-types`): **S5.1** the wizard proposes and saves types per level, and the ServiceNow
E2E drops its API work-around (1 d); **S5.2** the Levels table marks a level that no connection maps (0.5 d). First
usable: S5.1. Independent of S1–S4.

## 7. Loading and failure looks (every new or changed view)

| View | Loading | Failure | Reuses |
|---|---|---|---|
| Connection mapping tab, "Shared settings" per level (S1) | The tab's lone spinner (`WidgetBody` status loading) until the mapping **with its defaults** is read. The defaults travel in the same `connection-mappings/{c}` answer, so no block ever shows an empty default. | "Could not load the mapping." + Try again, for the whole tab (existing). | `ConnectionMappingTab`, keyed TanStack query per connection |
| A save on the tab | The edited block dims under a small spinner (`WidgetBody` with content). | 409: "Someone changed this meanwhile. Reload to see the current value." (the input is kept); 400: the field's helper text in error colour, as today. | existing editors |
| Additional fields (S2) and write-back (S3) blocks | Each has its own keyed query per connection; its block shows the lone spinner until read. | "Could not load the additional fields." / "Could not load the write-back mappings." with Try again, in the block only. | `WidgetBody` |
| Unit Settings "Level default: …" | The settings form's existing loading look (the default comes in the unit settings answer). | The settings form's existing failure look. The DISCUSS sketch's separate "Could not read the level default" state does not exist: there is no separate read (DS9). | unchanged |
| Connection page (S4) | The existing busy buttons. | The 400 text in the existing error alert. | `ModifyConnectionSettings` |
| Wizard step (S5) | Lone spinner in the step while the levels and the proposals load (keyed by tracker). | "Could not read the levels. Try again." with Try again; Next disabled. | `Stepper`, type chips |
| Levels table marker (S5) | The table's existing loading look; `mappedOn` arrives with the levels, so no marker can show before the data. | The table's existing failure look; no marker. | Levels box |

## 8. Impact closure (every consumer of a changed contract)

| Locator | Kind | Decision | Reason |
|---|---|---|---|
| `connection-mappings/{c}` GET DTO | wire | CHANGED, additive | `defaults`, `defaultsVersion` |
| `connection-mappings/{c}/levels/{l}/defaults` PUT | wire | CHANGED (new) | S1 |
| `worktrackingsystemconnections/{id}` GET/PUT `defaults` | wire | UNCHANGED_COMPATIBLE for one release | shim over the leaf and right-above rows |
| `worktrackingsystemconnections/{id}` PUT and `/validate` with a changed address | wire | CHANGED (S4 refusal) | M28; an old client that changes the address without the secret gets 400 |
| `…/additional-fields`, `…/write-back-mappings` | wire | CHANGED (new) | S2, S3 |
| `POST worktrackingsystemconnections` `levelTypes`; `GET connection-mappings/proposals` | wire | CHANGED, additive / new | S5 |
| `GET levels` `mappedOn` | wire | CHANGED, additive | S5 |
| Committed OpenAPI document (ADR-297 gate) | contract | MIGRATED per slice | regenerated with every wire change; the frontend client is generated from it (ADR-288) |
| Frontend services for connection mapping, connections, levels | consumer | MIGRATED | per slice |
| `lighthouse-clients` | consumer | UNCHANGED_COMPATIBLE | reads only connection name/options and team cycle-time settings (DISCUSS checklist); S4 doc-comment patch |
| `SettingSource` wire strings | wire | UNCHANGED | name kept (DS7) |
| `ConnectionFetchShapeChanged` | event | UNCHANGED | same payload |
| `IUnitReader.TeamOwnershipOnConnection` / `PortfolioOwnershipOnConnection` | port | UNCHANGED | fields-in-use still reads own values |
| Demo data (connection defaults) | consumer | MIGRATED in S1.1 | demo connections get level rows from the seeder too |
| E2E `servicenow.spec.ts` | consumer | MIGRATED in S5.1 | K5 drops the API work-around |
| Docs (`connectionmapping.md`, `worktrackingsystems.md`, `organization.md`, `teams/edit.md`, `portfolios/edit.md`, `dataprotection.md`) | prose | at the joint 6455+6349 finalize | maintainer decision of 2026-12-20 |

Code facts here come from `grep`/`ctx_search` (lexical, **noisy**: may miss reflection or string-built references and may
conflate same-named symbols). `code-fact` was not used (it froze the machine twice). The crafter confirms consumers with
the compiler when the old types go.

## 9. Formal verification

| Claim | Model? | Checker | Result |
|---|---|---|---|
| C1 Re-key: nobody switches follow/own (`NoSourceFlip`) | yes: one step changes state for all units at once | Quint simulator + Apalache | PASS (bounded: 4 units, 3 levels, 5 settings, 3 values) |
| C2 Re-key: every held setting the level offers keeps its effective value (`EffectivePreserved`) | yes | Quint simulator + Apalache | PASS (same bounds) |
| C2' The same over settings the level does **not** offer (`EffectivePreservedEverywhere`) | yes | Quint simulator + Apalache | **REFUTED**, as expected: a level-3 follower of a Portfolio Dependency/Size/Owner default → DQ1 |
| C3 A stored secret or OAuth grant is sent only to the address it was entered for (`SecretStaysOnItsHost`), with two admins, stale versions, old clients, validate and OAuth | yes: a multi-step protocol with several actors | Quint simulator + Apalache, 6 steps | PASS |
| A new unit follows every default of its level | No model for it: one constructor default (`SettingSource.ConnectionDefault`), no shared state or protocol; covered by an example test |
| Which setting on which level | No model for it: a finite table over (position, setting); an exhaustive example table on `SharedSettingCatalogue` covers it |
| Liveness | no liveness claim: the refetch after a save is the existing `ConnectionFetchShapeChanged` → Work Items handler, unchanged by this Epic |

**Runs** (copies in the session scratchpad, so no `_apalache-out` in the repository; Quint 0.33.1, Apalache through
`--server-endpoint 127.0.0.1:8822`; budget 180 s and two repair attempts declared per claim; no repair was needed):

| argv | exit | output |
|---|---|---|
| `quint typecheck level_default_rekey.qnt` | 0 | — |
| `quint typecheck secret_on_url_change.qnt` | 0 (after one parse fix: a parameterised action needs `: bool`) | — |
| `quint run level_default_rekey.qnt --invariant="NoSourceFlip and EffectivePreserved" --max-samples=3000 --max-steps=2` | 0 | `[ok] No violation found (103ms …)` |
| `quint run level_default_rekey.qnt --invariant=EffectivePreservedEverywhere --max-samples=3000 --max-steps=2` | 1 | `[violation] Found an issue`, seed `0x33a783ac5b0b1798` |
| `quint verify level_default_rekey.qnt --invariant=EffectivePreserved --max-steps=1 --server-endpoint 127.0.0.1:8822` | 0 | `[ok] No violation found (5260ms)` |
| `quint verify level_default_rekey.qnt --invariant=NoSourceFlip --max-steps=1 --server-endpoint 127.0.0.1:8822` | 0 | `[ok] No violation found (4115ms)` |
| `quint verify level_default_rekey.qnt --invariant=EffectivePreservedEverywhere --max-steps=1 --server-endpoint 127.0.0.1:8822` | 1 | `[violation] Found an issue (4486ms)` |
| `quint run secret_on_url_change.qnt --invariant=SecretStaysOnItsHost --max-samples=5000 --max-steps=8` | 0 | `[ok] No violation found (37ms …)` |
| `quint verify secret_on_url_change.qnt --invariant=SecretStaysOnItsHost --max-steps=6 --server-endpoint 127.0.0.1:8822` | 0 | `[ok] No violation found (3698ms)` |

**Mutants (one per invariant; deleted after the run)**:

| Mutant | Invariant | Result |
|---|---|---|
| a save accepts a changed address without the secret | `SecretStaysOnItsHost` | killed: `quint run` exit 1 (seed `0xc0f3f693ceb0a3cc`), `quint verify` exit 1 |
| validate fills the stored secret for a changed address | `SecretStaysOnItsHost` | killed: run exit 1, verify exit 1 |
| an OAuth save keeps the grant on an address change | `SecretStaysOnItsHost` | killed: run exit 1, verify exit 1 |
| the migration leaves levels 3+ without values | `EffectivePreserved` | `quint run` (20 000 samples) **did not** kill it: a probe invariant showed the simulator's sampling of nested `setOfMaps` never drew a level-3 follower with a non-zero default. `quint verify` **killed** it (exit 1). The simulator result is recorded as a sampling limit, not as evidence. |
| the migration makes every unit follow | `NoSourceFlip` | killed: run exit 1, verify exit 1 |

**Atom → symbol**: `kindDefault` → `WorkTrackingSystemConnection.*ForTeams/*ForPortfolios`; `levelDefault` →
`ConnectionLevelDefaults` rows / `LevelDefaults`; `follows`/`own` → `Unit`/`Portfolio` `SettingSource` and `Own*` columns;
`applies` → `SharedSettingCatalogue`; `holds` → `Team.FollowsConnectionDefault` / `Portfolio.FollowsConnectionDefault`;
`migrate` → `LevelDefaultsSeeder`; `storedUrl` → the address option; `secretFor` → **model-only** (the address a stored
secret was entered for is not stored; the rule keeps it equal to the stored address by construction); `grantFor` →
`OAuthCredential`; `version` → `ConcurrencyToken`; `save` → PUT connection; `validate` → POST validate;
`refresh`/`refreshOAuth` → any connector call with stored credentials; `signIn` → the OAuth callback.

**Not covered**: real EF/SQL behaviour of the seeder, Postgres versus SQLite, a level inserted between existing ones (only
through `LevelPosition` in the catalogue), timing, address normalization edge cases (IDN hosts, paths: the conservative
rule treats them as changes).

**Default-suite projections** (the acceptance designer writes them): an exhaustive example table for the catalogue; a
property over generated units and kind defaults asserting C1 and C2 across the seeder's pure core; a property over
(stored address, incoming address, secrets sent, auth kind) for `CredentialReentry` with the sad paths (stale client with
the old address, validate with a new address, OAuth).

## 10. Test substrate and budget

- Backend acceptance scenarios drive the application-service ports (`ILevelDefaultsAdministration`,
  `IConnectionSaveService`, the S4 rule through the save and validate services) on the in-process SQLite harness; no web
  host except a named wire contract (`Contracts.ConnectionMappingWireContractTest` is extended for the new DTO members).
  NUnit 4.6; `Lighthouse.Backend/Test-Fast.ps1` in the loop; the filtered `dotnet test` at the end of a slice.
- The seeder: an in-process SQLite test over a database in the previous schema (K3).
- Frontend: Vitest + React Testing Library per component; no new E2E beyond K5 (S5.1).
- Budgets: the test-writing skill's numbers win over nWave's nine-run timing (CLAUDE.md). No derogation requested: no
  critical infrastructure path needs a fault-injection suite.

## 11. Expensive tests in the area

Source: CI artifact `test-timings-backend` of run 50634952435 (2026-12-20), fetched with
`gh run download 50634952435 -R LetPeopleWork/Lighthouse -n test-timings-backend`. Host-starting classes on
`HostUsersStillToMove` whose subject this Epic changes:

| Class (under `API.Integration.`) | Tests | CI time | Subject change | Plan |
|---|---|---|---|---|
| `ConnectionFieldChange.Slice01FieldChangeUpdatesItsOwnersTest` | 13 | 43.9 s | S2 (fields route), S1 (extract) | down to `IConnectionSaveService` on SQLite **inside S2.1** |
| `OrderedParentSources.ConnectionParentSourcesScenarios` | 7 | 15.8 s | S1 | inside S1.2, to `ILevelDefaultsAdministration` |
| `OrderedParentSources.ParentSourcesRefreshScenarios` | 13 | 12.9 s | S1 (refetch after a default change) | test lane beside S1.3 (one class, own worktree) |
| `ConnectionFieldChange.Slice01SavesThatStartNothingTest` | 15 | 11.5 s | S2 | inside S2.1 |
| `ConfigureOncePerConnection.Slice11PortfoliosFeatureOwnerFieldDefaultScenarios` | 3 | 11.5 s | S1 | inside S1.2 |
| `QuietWriteBack.Slice01WriteBackCollectionTest` | 10 | 9.5 s | S3 | inside S3.1 |
| `ConfigureOncePerConnection.Slice06DefaultChangeUpdatesTheFollowersScenarios` | 2 | 7.2 s | S1 | inside S1.2 (after its use as the prefactoring oracle) |
| `ConfigureOncePerConnection.Slice10PortfoliosSizeEstimateFieldDefaultScenarios` | 2 | 7.1 s | S1 | inside S1.2 |
| `Dependencies.Slice04DependencySettingsTest` | 10 | 5.9 s | S1 (dependency default) | test lane beside S1.3 |
| `QuietWriteBack.Slice04QuietWriteBackTest` | 5 | 5.1 s | only if S3 edits it (writing is unchanged) | stays unless touched |
| `ConfigureOncePerConnection.Slice01/02/03/04/05a/05b/08/12*` | 1–5 each | 0.5–4.0 s | S1 | inside S1.2 (the kind-keyed rows become level rows on the port) |
| `ConnectionSecretStatePayloadTests` | 12 | 3.2 s | S4 | inside S4.1 |
| `ConnectionValidationUnreadableSecretTests` | 4 | 1.2 s | S4 (validate path) | inside S4.1 |
| `OAuthControllerIntegrationTest` | 12 | 0.9 s | S4.2 only if the callback changes | stays (cheap) unless touched |
| `WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest` | 2 | 0.4 s | S2/S3 (new routes carry the token) | inside S2.1 |
| `WriteBackMappingForNewAdditionalFieldIntegrationTest` | 3 | 0.5 s | S3 | inside S3.1 |
| `ServiceNowConnectionAcceptanceTest` | 6 | 0.6 s | S5 | stays (named acceptance, cheap) |

`Acceptance.OneStructure.ConnectionMappingEditTest` (20 tests, 6.0 s) starts no host; it is extended, not moved.

## 12. Improvement items (M12)

| Item | Decision | Why |
|---|---|---|
| #6387 S12b split wide controllers (`DeliveriesController`, `FeaturesController`, `PortfolioController`, `PortfoliosController`) | **Unrelated** | No slice changes those controllers; the unit settings save runs through `UnitController` and the unit endpoints. |
| #6380 S07d S107 on `ConnectionHealthService`, `OAuthService` | **Unrelated, conditional During for S4.2** | S4.2 drops the grant through `IOAuthCredentialStore` and needs no new collaborator in either class. If the crafter finds it must add one, it runs #6380's split for that class first, as its own improvement item. |
| #6540 | **Before** (M12) | Assumed result in §1. #6869 removed (M38). |

## 13. Context map, glossary, events, UI surface

- **Contexts**: Organisation set-up (level defaults, catalogue, the follow/own resolution input, proposed types, marker,
  the mapping tab). Tracker integration (address and secret rule, OAuth grant, field and write-back definitions and their
  routes). Work Items reacts unchanged. Forecasting and Promises read write-back unchanged.
- **Events**: no new event (DS10). The level-default save and the fields save publish the existing
  `ConnectionFetchShapeChanged`. The OAuth grant drop happens inside Tracker integration in the same unit of work, so no
  event is needed.
- **UI surface (ADR-271)**: Organization → Connection mapping (Decision 4; step U3 completed by S1–S3); the unit's Settings
  tab keeps the one follow/own control (Decision 3); System → Connections becomes name, tracker, address, credentials and
  health (Decision 4); Organization → Levels gains the marker (S5).

**PROPOSED edit to ADR-270, glossary of Organisation set-up** (apply at S1's finalize; not applied now):

> - **Level default** — the value a shared setting has on one level of one connection; the level's units follow it live
>   unless they own a value. Replaces "Connection default" in the UI (the stored source keeps its old name).
> - **Own value** — a unit's value that differs on purpose (`SettingSource.Own`).
> - **Shared setting** — a setting with a level default: Parent sources and Estimation on every level; Dependency, Size
>   Estimate and Feature Owner field on the level right above the Teams.
> - **Setting catalogue** — the rule, by the level's place, of which shared settings a level offers.
> - Bucket "Connection default, local override": "keyed by connection and level" stops being *target only* for these five
>   settings (S1); Closed Items Cutoff and the others stay target only (follow-up Epic #6927).
> - "Connection mapping" also holds the level defaults (S1), the additional fields (S2) and write-back for the Teams level
>   and the level above it (S3).

**PROPOSED edit to ARCHITECTURE.md §4, row 4 (Organisation set-up)** (apply at S1's finalize):

> Since Epic 6349 S1 the connection defaults are held per connection and level (`ConnectionLevelDefaults`, value object
> `LevelDefaults`, `SharedSettingCatalogue` asked by `LevelPosition`), edited on Organization, Connection mapping through
> `ILevelDefaultsAdministration` (`PUT connection-mappings/{c}/levels/{l}/defaults`); a unit on its connection reads its
> level's default while it follows. A save that moves what units fetch publishes `ConnectionFetchShapeChanged`.

**PROPOSED edit to ARCHITECTURE.md §4 row 1 (Tracker integration) and §9** (apply at S4's finalize):

> A save or validate that changes a connection's address is refused unless every secret of its authentication method is
> sent again; an OAuth connection is signed out by such a save (`CredentialReentry`, ADR-300).

**PROPOSED edit to `docs/product/architecture/brief.md`** (S3's finalize): "Defaults, additional fields and write-back are
edited on Connection mapping; the connection page holds the connection itself."

## 14. Self-falsification

| Attack | Counterexample tried | Outcome |
|---|---|---|
| The re-key keeps every value | A level-3 unit following the Portfolio **Dependency** default (it is a `Portfolio` today, so it reads `*ForPortfolios`) | **Breaks** for the three level-2-only settings → model C2', DQ1. Holds for Parent sources and Estimation, because levels 3+ copy the Portfolio values. |
| The re-key keeps every value | A level-3 unit following the Portfolio **Parent sources**, while 6455 DL18 says "levels 3 and up use the tracker's own parent" | The code reads `ParentSourcesForPortfolios` for every `Portfolio` (`PortfolioOnItsConnection.cs:36`), so copying keeps what runs; DL18's sentence described the intent, not the code. Recorded. |
| The top level shows no Parent sources (DIVERGE inference) | A two-level organisation: level 2 **is** the top, and its Portfolio parent default exists and is in use | Hiding it would remove a working setting, against M25 ("move what exists"; "every level"). **The top level shows Parent sources** (DS5). |
| A level inserted right above the leaf later | It would offer the level-2-only settings by position | Correct by the catalogue (position, not id); the seeder runs at the upgrade only; a later level starts empty (DS3). |
| Follow/own semantics | A unit owning a value equal to the new default | Stays an owner (M1 explicit override; `StoredSetting` unchanged). |
| Follow/own semantics | An old client saves a unit with no source and the effective value | `IncomingSetting.SourceChosen` reads it as an echo; unchanged. |
| Secret rule | Admin A changes the address with the secret; admin B, stale, saves only the name | B's body carries the old address → a change → 400 unless the secret is sent; with a token, 409 first. Model trace. |
| Secret rule | Validate a copy with a new address and no token | Today the stored token is filled in → leak. The rule refuses before any call; the mutant is killed. |
| Secret rule | The address differs only by a trailing slash or case | Normalized by the existing `JiraSiteAddress` rule where it applies; otherwise counted as a change (the safe direction). |
| Secret rule | Linear: API key, fixed host | No address option → never asks (M28 asks only on an address change). |
| Secret rule | An OAuth app's own client secret option | It is a secret option of the method → sent again on an address change too. |
| M11 against M28 | S4's DISCUSS AC "every save and validate" and sketch U4 | M28 replaces them; S4 follows M28. The copy goes to DQ3. |
| M23 | Any count on Connection mapping | None designed. |
| M26 | Closed Items Cutoff anywhere | None; the table gets its column in #6927. |
| M20 | Renaming `SettingSource.ConnectionDefault` | Not renamed: the wire string would change. UI copy only. |
| ADR-292 | The connection entity carries a table Organisation set-up owns | As today's columns; written only by `LevelDefaultsAdministrationService` and the seeder. Recorded in ADR-299. |
| Expand-only | Any drop or rename | None in S1–S5. The kind columns stay written for one release; a reminder Story drops them and the DTO shim (DS13). |
