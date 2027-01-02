# Feature Delta: story-6966-organisation-set-up-on-graphql

**ADO**: Story #6966 *Organisation setup moves to GraphQL*, under Epic #6959. Planned together with #6967 (Tracker connections,
`docs/feature/story-6967-connections-on-graphql/feature-delta.md`), which is delivered first and brings the right without a unit (its D1).

**Read first**: ADR-301 (rules for every module) and `docs/feature/epic-6959-graphql-foundation-and-reports/feature-delta.md` (G1 to G10).

**Shape**: one Story, four nwdes features. **A** is what is set up once: names, calendar, levels, item types per connection. **B0** moves the logic of a unit save.
**U** makes one page and one form for a unit on any level. **B** moves the units to GraphQL, after B0 and U.

## Wave: DISCUSS / Request (verbatim)

The maintainer's words of 2026-12-30 are in the document of #6967. Story #6966:

> Levels, units and their settings. Also: terminology, blackout periods and their recurring rules, app settings (data freshness, Feature ordering),
> optional features, connection mappings, and the suggestions for item types and states. The module's frontend code lives in its own folder and uses
> the generated types; its hand-written API models and REST service go away. Its queries and mutations, with its own schema types and real enums, live
> in the backend module. Its non-HTTP logic leaves the controllers and DTOs first. Its REST endpoints are marked deprecated.

Decided earlier, in Story #6964 (maintainer, 2026-12-27): the list of fields for the forecast filter (`forecast-filter/schema`) moves here.

## Wave: DISCUSS / What the code shows (2026-12-30)

- **Part A is nearly ready.** Levels, mappings, level defaults, terminology and the calendar have services in the module, most with named outcomes.
- **Part B is not.** What a save of unit settings checks and changes sits in four endpoint classes with 16 or 17 dependencies each, about 1,250 lines of
  helpers that build HTTP answers, and the constructors of the DTOs.
- **Nine operations on a unit exist two or three times**, for a Team, a Portfolio and a unit on a level. The app uses the addresses with a level, except for
  one: the check of a Team before it is created.
- **The settings of a unit are mostly the same on every level.** About 30 fields are common. Seven exist only on the leaf level (throughput window, Feature WIP,
  forecast filter, Refinement), about a dozen only above it (default size, size estimate, owner, dependencies).
- **A CSV unit holds its whole file in its settings.** GraphQL refuses a request above 100 KB today; REST takes far more.
- **Four REST answers are database entities**: terminology, blackout periods, optional features and demo scenarios.
- **Terminology and level names are read by every page.** When they cannot be read, the pages use the built-in words. That is intended.
- **Some screens hide a failure.** The state suggestions in the unit settings only log it. The Team page says "no access" for every error; the page of an upper
  unit tells the two apart. After a refused refresh, the refresh button of a unit can stay busy.
- **No caller in the app:** the suggestions for item types, `appsettings/FeatureOrdering`, and nearly all of `TeamService` and `PortfolioService`.

## Wave: DISCUSS / Decisions

| # | Decision | Status |
|---|---|---|
| O1 | Nothing changes for the user, except O2, O9, O11, O17, O19, O21 to O23, O25 and O26 | Confirmed (G5 of the Epic) |
| O2 | **Screens that move show a could-not-load message with Retry** where they hide a failed load today | Confirmed (maintainer, 2026-12-30) |
| O3 | **One Story, several nwdes features**, A before B, because unit settings read levels and mappings. Two at first, four since 2027-01-01 (B0 and U) | Confirmed (maintainer, 2026-12-30) |
| O4 | #6966 follows the git connector of Epic #6427. A short check of this design against the code comes first | Confirmed (maintainer, 2026-12-30, with the joint plan) |
| O5 | The items and the size of a unit belong to #6962, the demo data to #6988, both out of here | Follows from their Stories |
| O7 | **How a CSV file travels.** Recommended: in the GraphQL request, sent only when it changed (D10). Other way: an upload over plain HTTP, as for licences and backups. GraphQL then keeps its small limit, but a unit is checked and created before it exists, so an uploaded file needs a place to wait, a clean-up and a new plain HTTP address, which ADR-301 rule 2 wants to avoid. The recommended way costs memory instead (risk 2) | Confirmed (maintainer, 2026-12-30), the recommended way |
| O8 | **Moving the logic of a unit save into the module (D6) is the first step of part B**, inside this Story: a behaviour-free step with a review of its own, before B-S1 | Confirmed (maintainer, 2026-12-30): "not a separate story, just do it as part of this work" |
| O9 | **Cycle times follow one rule on every level, fixed as part of this Story**: without Premium a save never changes them, and with Premium what a save sends is checked | Confirmed (maintainer, 2026-12-30: "I'd like that fixed as part of the work") |
| O10 | Without Premium **a new unit starts without cycle times**, also when it is a copy | Confirmed (maintainer, 2026-12-30). Today a new unit without Premium stores whatever is sent, unchecked, on every level; with Premium only the leaf level checks |
| O6 | Addresses without a caller in the app get no GraphQL field: suggestions for item types and `appsettings/FeatureOrdering` | Confirmed (maintainer, 2026-12-30). They stay in REST, marked deprecated, and go with it (#7007). The Story names both. Feature ordering is reached as an optional feature, as the app does today; the item types of a unit come from the mapping |
| O11 | **One page for a unit on any level**, no Team page any more. What only some levels have is a part of that page: Forecasts, Refinement and the throughput setting on leaf units, Deliveries on non-leaf units | Confirmed (maintainer, 2027-01-01) |
| O12 | **One settings form, one create wizard and one edit page for every level, in this Story** and before they move to GraphQL, so each screen is moved once | Confirmed (maintainer, 2027-01-01): "let's do it properly while we touch this" |
| O13 | **One unit service that takes the level, none for a single level.** `TeamService` and `PortfolioService` go | Confirmed (maintainer, 2027-01-01) |
| O14 | **The two kinds are called leaf units and non-leaf units**, in this document, in the schema and in new code | Confirmed (maintainer, 2027-01-01) |
| O15 | When a unit cannot be loaded, its page says so with Retry, the same on every level (sketch A) | Confirmed (maintainer, 2027-01-01) |
| O16 | Kanban as Code has no item types today and may get them later. Screens follow `usesItemTypes` from the server, never the name of a tracker | Maintainer, 2027-01-01 |
| O17 | **The page of a unit works the same on every level in two more places.** The update button says "Update … Data" with the level's own word, "Refresh Features" goes. The Features tab is always open: a leaf unit without Features opens on the empty list, which says "This Team has no Features yet. Add it to a Portfolio to see them here.", and no longer on Forecasts | Confirmed (maintainer, 2027-01-01) |
| O18 | **State suggestions that cannot be loaded give one message above the three lists** (sketch B): "State suggestions couldn't be loaded. You can still type a state." with Retry. It blocks no save and keeps the states already entered; the same on every level | Confirmed (maintainer, 2027-01-01) |
| O19 | **A refused update frees the button and says why** (sketch C), in the existing error message at the top of the page: "The update couldn't be started: <reason>", or "The update couldn't be started. Try again." without a reason. No Retry in it, and the mark for a failed update stays as it was. **After creating a unit, a refused first update still goes on to the new unit's page** and shows the message there, on every level (U-S3); today the create page of a non-leaf unit stays open although the unit exists | Confirmed (maintainer, 2027-01-01) |
| O20 | **Removing an item type whose units cannot be loaded** (sketch D): "The Teams that read it couldn't be loaded." with Retry, in the level's own word. Remove stays greyed out until the list is there. A removal that fails keeps "Could not save. Try again." | Confirmed (maintainer, 2027-01-01) |
| O21 | **After a save in Settings the page of a unit reads the unit again**, on every level. Today only the leaf unit's page does | Confirmed (maintainer, 2027-01-02) |
| O22 | **Creating and editing a unit offer only the connections that fill its level**, with the existing texts when none can, on every level | Confirmed (maintainer, 2027-01-02) |
| O23 | **The create wizard shows the placeholder and the help text of the query on every level** | Confirmed (maintainer, 2027-01-02) |
| O24 | **B0 starts beside part A's EXAMINE**, in a worktree of its own, and U follows B0. The run holds after U; part B waits for the maintainer's word | Maintainer, 2027-01-02 |
| O25 | **The Cycle Time Scatterplot marks the days of recurring rules too**, like the run charts. An older gap. The server works out the days of a range (new field `blackoutDays`), the chart only draws them | Maintainer, 2027-01-02 |
| O26 | **The Cycle Times part of a unit's settings uses the organisation's word for Cycle Time** in its heading, text, buttons and messages, on every level. An older gap. The heading is singular, because the organisation names no plural. The two labels of the staleness threshold of blocked items use the word for Blocked as well: the same gap on the same page | Maintainer, 2027-01-02. The singular heading is the host's choice, to show at the hold |

## Wave: DISCUSS / Promises

**Part A**

| # | Promise |
|---|---|
| A1 | Every page shows the organisation's own words, and the built-in ones when they cannot be read |
| A2 | Changing words, the calendar and level names needs a System Admin and Premium, as today. A refusal says which of the two is missing |
| A3 | Blackout days and recurring rules can be read by everyone signed in, and changed under today's rules. Forecasts and charts react as before |
| A4 | Data freshness is set per level, and switches in Settings keep their Premium rule |
| A5 | A level can be added, renamed and removed under today's rules: only the top one, only when empty, a third one needs Premium |
| A6 | Item types can be added to and removed from a level of a connection. The admin sees who stops reading, and a change by someone else in between is refused. When the units that read a type cannot be loaded, the dialog says so with Retry (O20) |
| A7 | Defaults of a level are saved as a whole or not at all, and every reason against it is named |
| A8 | A mapping can be previewed and copied from another connection of the same kind |

**Part B**

| # | Promise |
|---|---|
| B1 | The lists show the units the reader may read, on every level, with the same facts |
| B2 | Someone who may not read a unit gets "not allowed" whether or not it exists. The page tells "no access" from "could not be loaded", on every level |
| B3 | Settings of a unit show the same values as before, also those that follow a default |
| B4 | A save keeps every check and every sentence of today, and changes nothing when it is refused |
| B4a | **A save never wipes what the reader could not see or change**: an owner they may not read stays; the cycle times stay when Premium is missing, on every level (O9) |
| B4b | A unit names only related units the reader may read, in its summary and in its settings |
| B4c | With Premium, a cycle time without a name, with a repeated name, or with an end before its start is refused on every level, with the sentences a leaf unit gets today (O9). A stored one is judged only on what the save changes in it, except for a repeated name |
| B5 | Two people who edit the same settings: the second save is refused and offers to reload |
| B6 | Autosave behaves as today: one save at a time, the latest one wins, leaving the page still saves |
| B4d | Without Premium a new unit starts without cycle times, also when it is a copy (O10) |
| B7 | A unit can be created and checked before, on every level, within the limits of the free version. A CSV file of the same size as today is accepted |
| B8 | Refreshing and deleting a unit work as before. A refused refresh is shown, and the button is free again |
| B9 | State suggestions come only from units the reader may read. When they cannot be loaded, the field says so and can still be filled by hand |

**Part U**

| # | Promise |
|---|---|
| U1 | A unit has the same page on every level, with the tabs and quick settings its level has. Everything the two pages do today still works, by the list under part U |
| U2 | A page that cannot be loaded says so with Retry and is told apart from "no access"; a refused update frees the button and says why (O19); the update button and the Features tab work the same on every level (O15, O17) |
| U3 | A unit has the same settings form on every level, with the sections its level has; autosave keeps its rules |
| U4 | Creating, copying and editing work the same on every level. A refused first update still leads to the new unit's page and says why (O19) |

**All parts:** the REST addresses answer as before; those with a replacement are marked deprecated.

**Exploration judgment:** skipped for A. For B5 and B6 the races are settled and tested on REST; B2 moves the outbound calls and not the rules, and the existing
autosave tests stay the oracle for them.

## Wave: DISCUSS / Not in this Story

Connections, additional fields, write-back mappings and boards (#6967); items and size of a unit (#6962); Refinement's own screens (#6965); members of a unit
(#6968); demo data (#6988); typed rule sets (see D8); removing REST (#7007).

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | No new permission. System Admin for part A's changes; the read and write guard of the unit for part B; the existing rights to create and delete a unit |
| Lighthouse-Clients CLI / MCP | N/A, because the clients are being retired and the REST addresses they use stay |
| Website marketing surface | N/A, because users see no change worth telling |
| Context map (ADR-270) | Organisation set-up. No new concept, term or event. The settings of a unit hold parts of Forecasting and Refinement (D7) |
| UI surface (ADR-271) | No screen moves to another surface. Part U makes one page for a unit on any level, which is ADR-271's target |
| Improvement backlog | Checked 2026-12-30, from the ADO descriptions. Before: none. #6977 and #6808 are open and unrelated |

## Wave: DESIGN / Decisions (accepted by the maintainer, 2026-12-30)

| # | Decision | Why |
|---|---|---|
| D1 | Rights without a unit use `[NeedsRight]` from #6967, **deleting a unit included**: its right, `CanDeleteUnit`, belongs to no unit and is the same on every level. **Creating asks for the right of the level named**: `[UnitCreate]` takes the level and asks `RightOnLevel` | As the REST guards do. `[UnitWrite]` would let a unit's admin delete it |
| D2 | **Premium and the limits of the free version are reasons in the answer** (`NOT_PREMIUM`, `FREE_LIMIT_REACHED`), checked in `Application`. Licensing offers the rule as a port in its `Contracts`, `IUnitAllowance`: may a unit on this level be changed, may one be added. The REST licence guard asks the same port. Adding counts the new unit in: today's limits of 2 on the leaf level and 0 above it. **The refusal of a second CSV unit without Premium** stays a check of creating a **leaf** unit; the levels above have none | MVC filters do not run for GraphQL. ADR-301 rule 7 |
| D3 | **A unit has one field per question**, each guarded once: `Unit.summary` and `Unit.settings`. `units(level)` answers the summaries of the units the reader may read | A guard on each of ten small fields would ask for the right ten times per unit |
| D4 | **One type for the settings of a unit**: common fields, and two parts, `leafUnit` and `nonLeafUnit`, of which one is null (names after O14) | ADR-301 rule 3: a difference is a field that says so |
| D5 | **A save sends the whole form, with the version required**, as autosave does. The fields that may be left out are listed below; each is an `Optional` input | Same as today. Reports uses `Optional` already |
| D6 | **The checks and changes of a save move into the module first** (O8), behaviour-free, and answer with a named outcome instead of an HTTP answer. One `UnitSettingsChange` per kind of unit; the four copies of the baseline check become one. Where each dependency goes is listed under Boundaries | It is the bulk of part B. REST and GraphQL both use it |
| D7 | Throughput window, Feature WIP and forecast filter stay in the settings of the unit, though Forecasting owns them; the same for Refinement | One form, one save, one version. Splitting the save would change what a refusal keeps |
| D8 | The rule sets (blocked, forecast filter) stay the text they are stored as | Deliveries (#6961) use the same rule sets. Types for them are a decision for all three places |
| D9 | A refusal carries a reason from an enum, and the sentence of today where the server composes it | There are about 30 sentences that name fields, levels and connections |
| D10 | **A GraphQL request may be as large as a REST one (30 MB)**, while its query text stays limited to 100 KB (O7). The limit on the text is new code: today one limit holds for the whole request. **The file is sent only when it changed**, compared with the last save the server **accepted**, so a file in a refused or replaced save is sent again. A save that leaves it out keeps the stored one. A check that leaves it out names the unit whose stored one it means, and then **also needs the write right on that unit**, or it would answer about another unit's file | B7. A CSV file travels in the variables, and today autosave sends it with every edit. The text is what gets parsed as a query, so its limit is the one that protects |
| D10a | Compressed: words, switches, calendar, levels, mapping, `units` and `unit.summary`. **Not compressed: `unit.settings`** and what a change answers | Settings hold text a user typed, a whole file among it, as with a connection's options (#6967 D13) |
| D11 | The keys of terminology and optional features stay text; levels are numbers | Stored values that a later version may extend (ADR-301 rule 8) |
| D12 | The words, the levels and the unit lists keep their query keys and how long they are kept | Every page reads them; a different cache would show as flicker or as an old name |
| D13 | Suggestions for states are one field, `stateSuggestions(level)` | Two REST addresses give the same answer for two levels |
| D14 | The check of a unit (`checkUnit`) is a mutation and is marked `[AsksTheTracker]` (#6967 D10) | It asks the tracker |
| D15 | **`src/modules/organisation` is used only through its `index.ts`, from A-S1 on.** `ApiServiceContext` alone names the module's ports by their files (added 2026-12-31, Story #7036) | ADR-301 rule 10. #7036 comes first and checks it |
| D16 | **The module holds the API port, the operations and their mapping. Shared hooks stay in `src/hooks`** (`useLevels`, `useWords`, `useUnitLists`, `useConnectionMapping`) and use the port through `ApiServiceContext`; view types that components need stay in `src/models` (added 2027-01-01) | The layer check lets neither `components` nor `hooks` import a module, and 8 components and 7 hooks call these services. #6967 does the same |
| D17 | **No mass rename to non-leaf.** New names follow O14, and a file this Story changes moves towards it. The names `…ForUpperUnits` that #6967 gave the schema, the fields of `ConnectionDefaults` and the values of the enum `ConnectionDefault`, are renamed in A-S4 (added 2027-01-01). No release has them yet | Several hundred files say "upper unit" |

### Schema (shape, not every field)

```graphql
type Query {
  terminology: [Term!]!  optionalFeatures: [OptionalFeature!]!  dataFreshness: [LevelFreshness!]!
  blackoutPeriods: [BlackoutPeriod!]!  recurringBlackoutRules: [RecurringBlackoutRule!]!
  levels: [Level!]!  upgradeNotes: UpgradeNotes!
  itemTypeProposals(tracker: Tracker!): [ProposedLevel!]!
  connectionMapping(connectionId: Int!): ConnectionMapping!          # any signed-in user: levels, types, defaults, version
  mappingReaders(connectionId: Int!, level: Int!, type: String!): [UnitReading!]!  # System Admin
  mappingCopyPreview(connectionId: Int!, from: Int!): MappingCopyPreviewPayload!    # System Admin
  units(level: Int!): [UnitSummary!]!  stateSuggestions(level: Int!): StateSuggestions!
}
type Unit { summary: UnitSummary!  settings: UnitSettings!  forecastFilterFields: [RuleField!] }
type UnitSettings {
  version: UUID!  name: String!  itemTypes: [String!]!  # and the other common fields
  leafUnit: LeafUnitSettings  nonLeafUnit: NonLeafUnitSettings
}
type Mutation {
  # A: saveTerminology · setOptionalFeature · setDataFreshness · refreshEveryUnit
  #    create/edit/delete BlackoutPeriod and RecurringBlackoutRule
  #    addLevel · renameLevel · removeLevel · dismissUpgradeNote
  #    setStartingTypes · addItemType · removeItemType · saveLevelDefaults · copyMapping
  # B: checkUnit · createUnit · saveUnitSettings · refreshUnit · deleteUnit
}
```

The mapping is an entry of its own and not a field of `Connection`: everyone signed in may read it, while a `Connection` needs a System Admin (#6967).

### What a save may leave out, and what then stays

| Field | Left out | Sent as null or empty |
|---|---|---|
| The query or file | **New:** the stored one stays (D10). REST always takes what is sent | Stored as empty, as over REST. The check of the unit reports it, not the save |
| Owner of the unit | **New:** the stored owner stays. REST cannot tell left out from empty | Cleared, **except** when the stored owner is a unit the reader may not read: then it stays, as today. The form never has to know that such an owner exists |
| Ignore dependencies; guess the default size | The stored switch stays | Not possible |
| Refinement, and each of its parts | The stored part stays. States that the unit no longer has are dropped, as today | As over REST today |

"New" marks what differs from REST. REST keeps its behaviour, and the app sends the owner always.

Every other field is required, so a client cannot forget it. A setting that can follow a default of the connection is sent as "follow" or as the unit's own value.

**Cycle times (O9, O10).** Without Premium the stored ones stay, whatever is sent. Today that holds only for a leaf unit. What the code shows for a unit above it
(read 2026-12-30, not tried in the app):

- `UpperUnitEndpoints.Save` takes the sent cycle times without asking for Premium.
- `PortfolioSettingsChecks` never checks them, so a repeated name or an end before the start is stored. `TeamSettingsChecks` refuses both.
- `PortfolioExtensions` has its own copy of the code that numbers them, which `Unit.TakeCycleTimes` already holds.

The fix is one rule for every unit: `CycleTimeDefinitions.Taking` and `Unit.TakeCycleTimes` for all levels, and the copy goes. The rule sits in the shared
checks, so it holds for creating a unit too. Without Premium nothing is checked: the editor is hidden then, and a user could not repair what a check refuses. One gap of the
leaf level closes with it: a stored cycle time can be renamed to nothing today, because only a changed start or end counts as a change. So the two
checks part: **the name is judged when the cycle time is new or its name changed, the order when it is new or its start or end changed.** An old one that only breaks the order can
still be renamed. The editor is the same on both screens and
is not changed. It applies to REST and GraphQL, because both use `UnitSettingsChange`.

The list was read from the save of today; the step O8 pins each row with a test **before** anything moves, and
corrects the list if the code says otherwise.

### Who may ask for what

"Any" is any signed-in user. These are today's rights.

| Field | Right |
|---|---|
| `terminology`, `optionalFeatures`, `levels`, `blackoutPeriods`, `recurringBlackoutRules`, `itemTypeProposals`, `connectionMapping` | Any |
| `units`, `stateSuggestions` | Any; `[ChecksAccessItself]`, answers only from units the reader may read |
| `dataFreshness` (reading too), `upgradeNotes`, `mappingReaders`, `mappingCopyPreview` | System Admin |
| `saveTerminology`, the changes to the calendar, `renameLevel`, `refreshEveryUnit` | System Admin, and Premium |
| `setOptionalFeature`, `setDataFreshness`, `addLevel`, `removeLevel`, `dismissUpgradeNote`, the changes to a mapping | System Admin; some values need Premium, decided by the service as today |
| `unit.summary`, `unit.settings`, `unit.forecastFilterFields` | Read right on the unit |
| `saveUnitSettings`, `refreshUnit` | Write right on the unit, and the free version's limit |
| `checkUnit` | Any scoped admin, and the free version's limit. When it names a stored unit, also the write right on it (D10) |
| `createUnit` | The right to create on that level, and the limit for adding |
| `deleteUnit` | `CanDeleteUnit`. No limit |

## Wave: DESIGN / Reuse

| Piece | Choice | Why |
|---|---|---|
| `ILevelAdministration`, `IConnectionMappingAdministration`, `ILevelDefaultsAdministration`, `IUnitLifecycle`, `IUnitSettings`, `ITerminologyService` and their outcomes | REUSE | They hold the rules and name what happened |
| `IBlackoutPeriodService`, `IRecurringBlackoutRuleService`, `ILevelFreshnessSettings` | EXTEND | They refuse with exceptions or a sentence; they get a named outcome |
| `UnitChangeEligibility` and the counting in `LicenseGuardAttribute` | EXTEND (behind `IUnitAllowance`, D2) | One rule for both APIs |
| `RightOnLevel`, `UnitAccessCheck`, `[NeedsRight]`, `[AsksTheTracker]` | EXTEND (D1) | One place decides which right counts on which level |
| The four `*Endpoints` classes, the checks and mapping helpers in `API/Helpers` | EXTEND (move, D6) | Logic in HTTP code |
| `IUnitsOpenToReaderQuery` | REUSE | Which units a reader may see |
| `useModifySettings` (autosave) | REUSE | Its rules do not change; only the calls behind it do |
| `UnitSettingsChange`, `UnitSummaries`, `StateSuggestions`, `IUnitSettingsPart`, `IUnitAllowance`, `[UnitCreate]` | CREATE_NEW | Nothing answers these outside HTTP |
| `UnitService.ts`, `LevelService.ts`, `ConnectionMappingService.ts`, `TerminologyService.ts`, both blackout services, `SettingsService.ts`, `OptionalFeatureService.ts`, `SuggestionService.ts` | REPLACE | By the module's narrow ports and the generated types |
| `PortfolioService.ts` | DELETE in U-S1 | No caller is left (checked 2027-01-01) |
| `TeamService.ts` | DELETE in B-S5 | Two kinds of call are left: checking a Team (B-S3) and the fields of the forecast filter (B-S5) |
| `ConnectionParentSource`, `ConnectionEstimation` (schema types of #6967) | REUSE in A-S4 | The level defaults hold the same values |
| `CouldNotLoad` | REUSE for sketches A, B and D | It offers a button already; new messages say "Retry", as in #6967 |

## Wave: DESIGN / Boundaries

```text
   every page (words, levels) · Settings › Organisation · unit pages · create and edit a unit
                                   │
                  src/modules/organisation (words · calendar · levels · mapping · units)
                                   │  /api/graphql
                 Modules/OrganisationSetup/Adapters/GraphQl
                                   ▼
   Modules/OrganisationSetup/Application
     levels · mapping · level defaults · calendar · words      (exist)
     UnitSummaries · UnitSettingsChange · StateSuggestions     (new; the logic comes from API)
                 │ Contracts only
                 ├─► Licensing            Premium and the limits of the free version
                 └─► Tracker integration  check a query, which levels a tracker fills

   IUnitSettingsPart (port in set-up's Contracts) ◄── implemented by Work Items · Forecasting · Refinement
   Access is asked only by the adapters: guards, units a reader may read, the creator's right
```

- **Contexts:** the logic that moves reaches five other contexts today, from `API`. Set-up's `Application` may not call the contexts that build on it (rule R-OS3 as
  ADR-270 words it; the test checks only the layers below). So a save asks **parts**. A part checks its values, stages them for the same save, and acts after a
  successful save. **The port names each check on its own**, because today the checks of the contexts are interleaved and the first refusal decides the sentence (list below). Today the items of a leaf unit are removed within the save and those of a unit above it after it; both keep their moment. The port and the plain values it carries sit in set-up's `Contracts`. ADR-270 gets the port.
- **Reading** needs no port: Forecasting, Work Items and Refinement add their own fields to `UnitSummary` and `UnitSettings`, as Forecasting does to `FlowItem`.

| What the four endpoint classes use | Where it goes |
|---|---|
| Unit, level, connection, item type and lifecycle services; the clock; the sentences of `OwnerSettingRefusals` | Set-up's `Application`; they belong there |
| `BaselineValidationService` (Flow metrics) | Set-up's `Contracts`: whether a unit's baseline is valid is a rule about its settings. The charts of Flow metrics call it there, in the allowed direction |
| Throughput window, Feature WIP, forecast filter (`ILeafCapacityStore`, `IForecastFilterRuleService`) | Part of Forecasting |
| Blocked rules, default size, removing the items after a changed query, starting over (`IBlockedItemService`, `IDefaultSizeGuessStore`, `IWorkItemRepository`, `IUpperUnitStartsOver`) | Part of Work Items |
| `IPortfolioRepository`, `IFeatureRepository` | Units through set-up's `IUnitReader`; Features through the fields that Work Items adds |
| `IBlackoutPeriodService` | Set-up's `Contracts`, where it is |
| `IRefinementSettingsStore` and the check of its states | Part of Refinement |
| `IUpperItemOutlookReader`, `IFeatureListReader`, capacity and blackout overlap for the lists | Fields that Forecasting and Work Items add to `UnitSummary` |
| `IRbacAdministrationService`: which units a reader may read | The adapter asks and hands in the numbers, for the filter (B4b) and for the kept owner (B4a) |
| `EnsureCreatorTeamAdminAsync` and its twin for upper units | The adapter calls it after a successful create, in REST and in GraphQL: only the adapter knows who the caller is |
| `ILicenseService` and the limits | Licensing's `Contracts` (D2) |

**Order of the checks, as today.** `UnitSettingsChange` holds this list per kind of unit; the step O8 reads it off the code once more and pins it before the move.

| | Leaf unit | Unit above it |
|---|---|---|
| 1 | Baseline (set-up) | Baseline (set-up) |
| 2 | State groups (set-up) and all of Refinement's own settings (Refinement) | State groups, then stale days (set-up) |
| 3 | Throughput window (Forecasting) | Blocked rules (Work Items) |
| 4 | Stale days, then parents and estimates (set-up) | Parents, estimates and the other fields (set-up) |
| 5 | Forecast filter (Forecasting), blocked rules (Work Items), stage rules (Refinement) | |
| 6 | Cycle times (set-up) | Cycle times (set-up), new with O9, last as on the leaf level |
| 7 | Feature WIP, when it is staged (Forecasting) | |

This is the order of a **save**. Creating a leaf unit also refuses a second CSV unit between 6 and 7. **Checking** a unit has a shorter list of its own, as today: Refinement (leaf
unit only), parents and estimates, item types, then the tracker.

- **External calls:** none new.
- **ADR:** ADR-301 gets the rights to create and delete a unit (D1) and the size limit (D10).

## Wave: DESIGN / Looks

| View | Data on its way | Could not be loaded |
|---|---|---|
| Words and level names | Built-in words, as today | Built-in words, as today |
| Settings pages of part A | As today | As today; all have a message |
| Remove an item type | As today | **Changed:** it says "could not save" for a failed read today; it says that the units couldn't be loaded, with Retry |
| **Page of a unit** | As today | **New (O2, O15):** a message with Retry, the same on every level, sketch A |
| **State fields in the unit settings** | As today | **New (O2)**, sketch B |
| **Refresh button of a unit** | Busy, as today | **New:** the button is free again and a message says why, sketch C |
| Unit settings | As today | As today: message and Retry |

```text
 A  Page of a unit
    ⚠ This Team couldn't be loaded.  [ Retry ]

 B  State lists in the settings form and the create wizard: one message above the three lists
    ⚠ State suggestions couldn't be loaded. You can still type a state.  [ Retry ]

 C  Update refused: the existing message at the top of the page; the button is free again
    ⛔ The update couldn't be started: <reason>

 D  Remove an item type: in the dialog, in place of the list; Remove stays greyed out
    ⚠ The Teams that read it couldn't be loaded.  [ Retry ]

 One page for a unit (O11, O17)
    Leaf unit      Features │ Forecasts │ Metrics │ Refinement │ Reports │ Settings │ Access   ⟳ Update Team Data
    Non-leaf unit  Features │ Deliveries │ Metrics │ Reports │ Settings │ Access               ⟳ Update Portfolio Data
```

"Team" stands for the organisation's own word for the level, or "Unit" while the levels cannot be read. **All sketches are accepted** (O15, O17 to O20, 2027-01-01). A, B and D use `CouldNotLoad`: the page of a
non-leaf unit has no Retry today, only "Error loading data. Please try again later.", so there is no look to copy.

## Wave: DESIGN / Slices

Every slice starts with behaviour-free commits that move the logic it needs.

### Part A: `story-6966-a-set-up-once-on-graphql`

| Slice | Delivers | Promises | Rigor (accepted 2026-12-30) |
|---|---|---|---|
| **A-S1** (skeleton) | Words, switches and data freshness. Brings the frontend module and Premium as a reason (D2) | A1, A2, A4 | `standard` |
| **A-S2** | Blackout days and recurring rules | A2, A3 | `standard` |
| **A-S3** | Levels: read, add, rename, remove, and the notes after an upgrade | A2, A5 | `standard` |
| **A-S4** | Item types per level and level defaults, also in the form that creates a connection. Sketch D (O20) | A6, A7 | `thorough` |
| **A-S5** | Copying a mapping. Part A's old services go; REST is marked deprecated | A8 | `standard` |

### Part U: `story-6966-u-one-page-for-a-unit` (added 2027-01-01, O11 and O12)

Frontend only; the REST calls stay as they are. It does not wait for A or B0, and B-S1 waits for it.

| Slice | Delivers | Promises | Sketches and decisions | Rigor (accepted 2027-01-01) |
|---|---|---|---|---|
| **U-S1** | One page for a unit on any level, in place of `LeafUnitDetail` and `UpperUnitOnItsLevel` | U1, U2 | A, O15, O17, O21; C and O19 for the update button | `standard` |
| **U-S2** | One settings form, in place of `ModifyTeamSettings` and `ModifyUpperUnitSettings`. Same sections in the same order; some show only on the levels that have them | U3 | none | `thorough`, because of autosave |
| **U-S3** | One create wizard and one page to create, copy and edit | U4 | C and O19 after creating; O16, O22 and O23 in the wizard | `standard` |

**What differs per level today and stays**, each with a test on the one page or form:

- The tabs and sections. Size, owner and dependencies show only on the level **right above** the leaf units. Estimation shows on leaf units and on the level right above them, not higher.
- The starting values (stale after 5 days on leaf units, 14 above them), the limits of the free version and the usage-data events.
- Which right is asked: the admin right of the unit's level.
- Live updates. The page of a leaf unit follows its own update and the forecasts of the units above it. The page of a non-leaf unit follows its own Features and Forecasts, and only a
  Features update sets or clears the mark for a failed update.
- Quick settings. Throughput and Feature WIP of a leaf unit ask for new forecasts. Feature WIP on a non-leaf unit saves to its leaf units
  and asks for new forecasts of the non-leaf unit.
- What blocks autosave, and the query fields a tracker asks for.

**What differs without a reason and becomes the same** (accepted by the maintainer, 2027-01-02: O21 to O23):

- After a save in Settings the page reads the unit again, on every level. Today only the leaf unit's page does.
- Create and edit offer only the connections that fill the level, with the existing texts when none can. Today the leaf unit's edit page
  offers every connection, and its wizard says nothing when none can.
- The wizard shows the placeholder and the help text of the query on every level. Today only the leaf unit's wizard does.

Decided already (O16): the wizard takes `usesItemTypes` from the connection mapping it already loads, not from a table by tracker name.

U-S2 moves `AdvancedInputs` (with `ParentSourcesSetting`) and `ForecastSettingsComponent` into `components` and takes the three entries of the two forms off the list in `layerBoundaries.enforcement.test.ts`.
O18 (sketch B) is B-S5 and O20 (sketch D) is A-S4. B-S1 and B-S4 keep what U-S1 and U-S3 built for A and C and only change where the data comes from.

### Part B: `story-6966-b-units-on-graphql`

| Slice | Delivers | Promises | Rigor (accepted 2026-12-30) |
|---|---|---|---|
| **B-S1** (skeleton) | The lists of units and the page of a unit, with "no access" and "could not be loaded" apart | B1, B2, B4b | `standard` |
| **B-S2** | Reading and saving the settings of a unit, on every level. D4, D5, D7, D10. Starts with the fix of the cycle times (O9), as a `fix` commit of its own | B3, B4, B4a, B4b, B4c, B5, B6 | `thorough` |
| **B-S3** | Checking, creating and copying a unit | B4d, B7 | `thorough` |
| **B-S4** | Refreshing and deleting a unit | B8 | `standard` |
| **B-S5** | State suggestions and the fields of the forecast filter. The old services go; REST is marked deprecated | B9 | `standard` |

**First step of part B** (O8). It is an nwdes feature of its own under this Story, `story-6966-b0-unit-save-moves`, with one slice, because part B already has five. It moves the checks and changes of a unit save, a create and a check into the module (D6), with REST as the only caller and
no change in behaviour; the cycle times keep their difference there and are fixed in B-S2 (O9). It first pins today's values, sentences, their order, and every row of "What a save may leave out". Rigor: `thorough`. Without it B-S2
would hold the move and the new API in one review, which is too much. Part A does not wait for it.

### Where every REST address goes

`U` is `levels/{l}/units/{u}`. The old addresses for a Team or a Portfolio have the same replacement as the address with a level.

| REST | GraphQL | Slice |
|---|---|---|
| `terminology`, `optionalfeatures`, `appsettings/DataFreshness`, `POST levels/refresh` | `terminology`, `optionalFeatures`, `dataFreshness` and their changes, `refreshEveryUnit` | A-S1 |
| `appsettings/FeatureOrdering` | `optionalFeatures` (O6) | A-S1 |
| `blackout-periods`, `recurring-blackout-rules` | the same names | A-S2 |
| `levels`, `levels/{l}/names`, `levels/upgrade-notes` | `levels`, `upgradeNotes` and their changes | A-S3 |
| `levels/mapped-on` | `levels { mappedOn }` | A-S3 |
| `connection-mappings/…` except copying | `connectionMapping`, `mappingReaders`, `itemTypeProposals` and the four changes | A-S4 |
| `connection-mappings/{c}/copy-preview`, `…/copies` | `mappingCopyPreview`, `copyMapping` | A-S5 |
| `GET levels/{l}/units`, `GET U` | `units`, `unit.summary` | B-S1 |
| `GET U/settings`, `PUT U` | `unit.settings`, `saveUnitSettings` | B-S2 |
| `POST levels/{l}/units`, `…/validate` | `createUnit`, `checkUnit` | B-S3 |
| `POST U/refresh`, `DELETE U` | `refreshUnit`, `deleteUnit` | B-S4 |
| `suggestions/states/…` | `stateSuggestions` | B-S5 |
| `teams/{id}/forecast-filter/schema` | `unit.forecastFilterFields` | B-S5 |
| `suggestions/workitemtypes/…` | none (O6); marked deprecated | B-S5 |
| `GET U/items`, `GET U/size` | #6962 | |
| `demo/…` | #6988 | |

## Wave: DESIGN / Tests

- Oracles drive the schema in process with the real access rules, no web host. One row per promise, on a leaf unit, a unit above it and a unit two levels above.
- **Rights:** one row per change that a unit's admin may save settings but not delete or create; the right is asked before the unit is looked for.
- **Settings (B3, B4):** written-out values taken from REST before the move, for a leaf unit and an upper unit, each with every kind of default followed and
  overridden. One row per sentence of a refusal, and that nothing was stored, the parts of Forecasting and Refinement included.
- **Large file (B7, D10):** a file above 100 KB is saved; a query text above 100 KB is refused; a body above the new limit is refused.
- **Left out is not cleared (D5, B4a):** one row per field of the table above. One row where a reader changes only the name while the owner is hidden from them, and the
  owner is still there.
- **Cycle times (O9, O10):** on a leaf unit, a unit above it and one two levels above: a save without Premium keeps the stored ones; each broken rule is refused with its
  sentence and stores nothing; a stored one that breaks the order and comes back unchanged is accepted; a stored repeated name does not
  stop a save without Premium; renaming a stored one to nothing is refused; renaming one that breaks only the order
  is accepted; a stored blank name that comes back unchanged is accepted. Creating: refused with Premium; without it the new unit has none, a copy included. The first two are red on the upper levels before the fix.
- **File sent only when changed (D10):** a new file in a save that is refused, and one in a save that a newer edit replaces, both arrive with the next save. A scoped
  admin who may not change a unit cannot check with its stored file.
- **Hidden units (B4b):** a reader of one unit sees none of its related units that they may not read, in summary and settings.
- **Creator's right:** a create over GraphQL gives the creator the same right as over REST.
- **Limits of the free version (D2):** changing and adding at the limit, one below and one above, on the leaf level, the level above it and the one above that; a second CSV unit.
- **Autosave (B6):** the existing tests of `useModifySettings` stay as they are and must stay green.
- **No query per row:** the number of database commands is the same for 5 and for 50 units in `units`.
- **Same answers:** a test per read compares GraphQL with REST on the demo data. It goes when REST goes.
- **Formal model:** not used. No new state or concurrency; versions, the queue behind a deletion and autosave stay. The maintainer may ask for one.
- **E2E for part U:** U-S1 renames the update button in `PortfolioDetailPage` and runs `csv.spec.ts`, `DeliverySourcePicker.spec.ts`, `PortfolioDetail.spec.ts` and the screenshot of that page;
  the heading "Refresh Features" in `docs/portfolios/detail.md` changes with it. U-S2 and U-S3 run the specs of the set-up flow.
- **E2E:** `RefreshAndOrderingPage` (A-S1), `MetricsPage` and `UnitOnAnyLevel.spec.ts` (B-S2) wait for REST addresses and must wait for the GraphQL call. A-S4, B-S2 and
  B-S3 run the specs of the set-up flow.

### Slow tests in the area (CI run 52761667074, 2026-12-30)

"Host" means: on the list of tests that still start a web host. Classes with a host that are not listed take under 3 s each; they move with the slice that changes
their subject when that is cheap.

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| A-S1 | `BehaviourSettings.Slice02OneListOfSwitchesTest`, `Story6084HistoryFillAlwaysOnTest` (host) | 24 | 10.5 s | Service port |
| A-S2 | The host classes of `RecurringBlackoutRules` and the authorization of blackout periods | 23 | under 3 s each | Rights are covered by the guard rows: delete those. The rest to the service port |
| A-S3 | `Acceptance.OneStructure.UpgradeNotesTest` | 206 | 34.2 s | No host. Read first: many small rows on a database; the rules to unit level |
| A-S3 | `Acceptance.OneStructure.LevelsShownTest` | 102 | 18.0 s | As above |
| A-S4 | `ConfigureOncePerConnection.Slice11…`, `Slice10…`, `Slice01…`, `Slice05a…`, `Slice08…` (host) | 14 | 27.8 s | Their subject is a unit that follows a default. Service port, on the level defaults |
| A-S4 | `Acceptance.OneStructure.ConnectionMappingEditTest`, `ConnectionsFillOnlyTheirLevelsTest` | 43 | 14.1 s | No host. Drop rows the new oracles repeat |
| A-S5 | `Acceptance.OneStructure.CopyMappingTest` | 218 | 8.6 s | No host and fast per row. Leave, unless a row repeats another |
| B-S2 | `Acceptance.DataOwnership.InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest` | 76 | 11.5 s | No host. Leave; it guards B3 |
| B-S2 | `CategoryListsHoldRawStates`, `ParentSourcesSettingsApi`, `ForecastFilterTeamSettings`, `CycleTimeDefinitionSettings`, staleness and version classes (host) | about 90 | under 3 s each | Service port, on `UnitSettingsChange` |
| B-S4 | `PortfolioDeleteSerialisationTests` (host) | 6 | 4.8 s | Read first; the order of the queue at the service port |
| stay | `TwoLevelsFromTerminologyTest`, `UnitsOnLevelsDeletedTogetherTest` (containers) | 16 | 32.1 s | Their subject is the database |
| stay | The wire contracts of units, levels and mappings | | about 33 s | Contracts of REST; they go with it (#7007) |
| U-S2 | `ModifyTeamSettings.*.test.tsx` (the five slowest files) | 91 | 34.3 s | Rules onto functions; keep a few per form |
| U-S2 | `ModifyUpperUnitSettings.test.tsx` | 35 | 8.9 s | As above |
| B-S1 | `OverviewDashboard.test.tsx` | 46 | 11.0 s | Rules of the lists onto a function |
| A-S4 | `WorkItemTypesComponent.mapping.test.tsx` | 17 | 5.5 s | Onto the mapping functions |
| U-S1 | `TeamDetail*.test.tsx`, `PortfolioDetail*.test.tsx`, `UnitDetail.anyLevel.test.tsx` | not measured | read at the start of U | One set of tests for the one page, run per level where the level decides; rules onto functions |
| U-S3 | The tests of both wizards and both edit pages | not measured | read at the start of U | As above |

## Wave: DESIGN / Risks

1. **B-S2 changes the most important save in the product.** The order of the checks decides which sentence a user sees, and a refused save must leave Forecasting's and
   Refinement's parts untouched. The values and sentences are pinned before anything moves.
2. **A larger request limit** (D10) lets a signed-in caller send 30 MB, as over REST. The body is read only after the sign-in check; B-S2 pins that. Reading a body copies it
   several times today (buffer, parsed document, clone of the variables), so 30 MB can take a multiple of that in memory. B-S2 measures it with a 30 MB file and removes copies if needed.
3. **Every page reads the words and levels.** An error in A-S1 or A-S3 shows everywhere. Both run the full frontend tests and one E2E spec before review.
4. **Upper units may already hold cycle times with a repeated name** (O9), because nothing refused them. With Premium, their next save is refused until one is renamed, as for a
   leaf unit today. B-S2 shows in the app that the settings screen displays that sentence.
5. **This design is older than its delivery.** #6967 and #6980 changed the same screens (O4). Checked on 2027-01-01, see below.
6. **Part U merges screens people use every day.** The tests of both pages and both forms stay until the one page and the one form pass them. U-S1 joins two sets of live updates and rights, U-S2 two forms with autosave.

## Wave: DEVOPS (2026-12-30)

- **Platform risk:** low. Same process, port and database; no migration, no new secret, no new pipeline stage. The one platform change is the request size (D10).
- **Rollback:** the previous release. REST stays, so an old browser tab keeps working during an update.
- **Proxies:** a customer's reverse proxy has its own size limit. It applies to REST today in the same way.
- **What to watch:** size and time of `units` and of `levels` on the demo data before and after, because every page asks for them.
- **OpenAPI contract (ADR-297):** the addresses above become deprecated in `openapi/v1.json`; that is no breaking change.
- **Usage data:** N/A for new events, because users get nothing new to use. The events for created units, triggered refreshes and Refinement set-up come from the
  browser; B-S2 to B-S4 keep them, with a test.

## Wave: DESIGN / Review (2026-12-30)

Independent review by `nw-solution-architect-reviewer` (sonnet), read-only. Round 1: rejected, because the document did not say where the logic of a unit save goes and
did not protect a hidden owner. Round 2: rejected, for the order of the checks and the file that is sent only when it changed. Round 3: **approved**; its three wording
fixes are in. The confirmation of O10 came after it.

## Check against the code (2027-01-01, at `6514827fa`)

- Every service, guard and endpoint class this file names exists, apart from the ones marked CREATE_NEW. The limits and rights it describes are unchanged.
- #7036 is covered by D15, and D16 adds what its layer check means for components and hooks.
- Kanban as Code is a tracker without item types. A-S4 gets a row for it, and B-S3 one for a unit that reads a workflow file.
- #7034 reworded refusals of Refinement. B0 pins the sentences as they are when it starts.
- #7034 has commits that are not pushed yet; they count a connection's units per level and do not touch this design. Look again when it is merged.
- #6980 is not waited for (maintainer, 2027-01-01): its code is on `main` and only its final checks are open.
- O11 to O20, D16, D17 and part U came after the design review of 2026-12-30. The same kind of reviewer checked them on 2027-01-01 and rejected them twice: first for sketches without a
  slice, differences between the levels that were not listed, and part U without promises; then for one wrong line about estimation. It approved them after the fixes.

## Host decisions for part A (AFK, 2027-01-01)

Found by the architect while recording part A. None changes what a user sees.

| # | Point | Decision |
|---|---|---|
| H1 | Switching an optional feature, which level may be removed, and which of two connections is missing when a mapping is copied are decided in controllers | The logic moves into the module first, in A-S1, A-S3 and A-S5; REST and GraphQL both use it |
| H2 | Premium for words, calendar, level names and updating every unit is only a filter on the REST address | The services answer `NOT_PREMIUM` themselves (D2). Part A needs only the licence, `IUnitAllowance` comes with part B |
| H3 | Some refusals name a REST address, such as "Read the levels with GET api/latest/levels" | REST keeps its sentence. GraphQL gives the reason from the enum and the same sentence without the address |
| H4 | REST answers 503 while the levels are not built | GraphQL answers an ordinary error. The pages treat it as today: built-in words |
| H5 | Deprecated marks: all in A-S5, or with each slice | With each slice, as the address table says. A service goes in the slice that removes its last caller |
| H6 | "Compare GraphQL with REST" against "no web host in new tests" | The test calls the controller in process and compares the two answers |
| H7 | The flow-metrics module reads blackout periods too | It imports them from the `index.ts` of the organisation module |
| H8 | The design names no fields and no reasons for S1 | A change answers `refusal { reason message }`, as connections do. The reasons are `NOT_PREMIUM`, `NOT_FOUND` (a switch or a level that does not exist) and `NOT_ACCEPTED` (a value the rules refuse; the message says which). Later slices add a reason only when a page must react to it differently. The field names are the ones in the approved tests |
| H9 | nWave's review rule lets a crafter add no unit test beyond the approved ones, while our test rules want the rules of a deleted host test proven by a cheap one | Our test rules win. A reviewer judges such a test by whether it can fail and repeats nothing. The review of A-S1 stays recorded as rejected on this one point; its other findings are fixed or withdrawn |
| H10 | The design names no arguments for the blackout changes of A-S2 | `createBlackoutPeriod`, `editBlackoutPeriod`, `deleteBlackoutPeriod` and the same three for `RecurringBlackoutRule`, with flat arguments. Dates are `LocalDate`, weekdays an enum. The period dialog keeps its fixed sentence and the rule dialog the server's, as today |
| H11 | The REST refusal without Premium of the six blackout changes is proven today only by host tests that are to go | Before the crafter of A-S2 deletes those host rows, one cheap row per change in `BlackoutPeriodsControllerTest` and `RecurringBlackoutRulesControllerTest` pins both guards on the action (system admin, Premium), the way `LevelsControllerTest` does; the reads stay without the Premium guard, pinned the same way. Every status and sentence of the lifecycle host rows that go is first proven by a controller or service test. The guards' own answer stays proven by `LicenseGuardAttributeTest` and `LicenseGuardAttributeRefusalTest`. The slice review checks this. |
| H12 | The wizard that creates a **connection** decides its item types step from the tracker's name (`hasItemTypesStage`), while O16 wants the server to say it. No answer of the server exists before the connection does, and the server counts CSV among the trackers with item types, so following it would add a step for CSV (against O1) | A-S4 leaves the wizard as it is. **Open for the maintainer**: keep it, or let the server say per tracker whether the step is shown |
| H13 | A Kanban as Code connection refuses an item type with "Linear does not use types; nothing to map." | Kept word for word in A-S4 (O1). **Open for the maintainer**: a sentence that names no tracker |

## Before DELIVER

1. The maintainer accepted the sketches and the rigor of every part (2027-01-01). The rest of the design and its rigor are accepted (2026-12-30).
2. An independent reviewer checks what was added on 2027-01-01. #6967 and #7036 are delivered, and the names are checked against the code.
3. The maintainer started DELIVER with part A, in AFK mode, on 2027-01-01. It holds after part A.
