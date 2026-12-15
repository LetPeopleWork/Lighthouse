# Architecture brief: epic\-6455\-r\-review\-fixes

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, preserved. Frontend: a unit page owns its level (UpperUnitLevel from the address) and hands it to each form component as a prop named level; isForTeam and settingsContext are removed in favor of it. Level 1 is the leaf unit and any other level is an upper unit (no branch on 2, 3 or 99); the one allowed number is the level right above the Teams, kept to the few places tied to it.
```

#### D2

```text
Formal claims map to checker: levels only change at the top (add and remove touch the top place, ids never repeat, the leaf stays first) is a pure transition law, checked by Quint (docs/feature/epic-6455-r-review-fixes/models/levels_on_top.qnt: quint run, quint verify, one mutant). No model for the form-level and heading claims: they name no shared state, protocol, concurrency or crash window; example and property tests on the pure carriers cover them. TLA+ and Agda are not needed: no liveness and no proof over types. Liveness: not applicable, every operation is one synchronous call that ends in a result or a refusal.
```

#### D3

```text
Backend R2: the API also adds only on top, as Remove removes only the top. ILevelAdministration.AddLevelAbove(LevelId below, LevelNames) is replaced by AddLevelOnTop(LevelNames). OrganisationStructure.AddLevelOnTop appends the level with the highest id plus one on the next place, so the insert and MoveUpEveryLevelAbove go. POST api/latest/levels with a body adds on top and ignores a below field, so a client that still sends it adds on top; without a body it stays today's add-back. LevelIntroduced and its handlers stay as they are.
```

#### D4

```text
Carriers: decisions on a level are owned by OrganisationStructure (domain, OrganisationSetup); refusals are LevelWriteOutcome and LevelAddOutcome; per-process frontend state is the levels list read by useLevels. The Levels table orders levels by ordinal descending (top first, Teams last) in a pure ordering inside LevelsBox; one Add button above the table replaces the per-row plus and AddLevelAboveButton.
```

### Constraints

#### K1

```text
No test or code branches on a level number or id except through LevelPosition (backend) or the one place tied to the level above the Teams (frontend). New tests start no web host and no container. Literal tracker values and the legacy /portfolios and /teams routes keep their names. American spelling; configurable terms, never one tracker's words. Input bounds: level numbers are integers of 1 or more with no upper bound; level names are trimmed non-empty words.
```

#### K2

```text
Premium rule unchanged: a third level needs a Premium license, and the Add button is disabled with the Premium tooltip when two or more levels exist without Premium. Remove stays top-only and empty-only. Tests stay within the default time budgets.
```

### Reuse

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:10

Extend

```text
Owns the level count, ids and places; the insert overload becomes an add on top beside RemoveLevelAbove. No other owner decides where a level goes.
```

useLevels

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:225

Reuse

```text
Existing read of the levels with ordinal and words; the Levels table and every form read levels from it.
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:41

Extend

```text
Owner of the box heading; no second box exists.
```

compareWithAllowList

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts\:140

Reuse

```text
Pattern for a listed-places structural rule over the frontend sources; the level-number rule follows it as its own check.
```

### Impact

None.

### Agreement

POST api\/latest\/levels body \(add a level\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:117

Producer

Migrated

```text
Adds on top and ignores a below field; a body without below, or none, behaves as before.
```

POST api\/latest\/levels body \(add a level\)

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:51

Consumer

Migrated

```text
addLevelAbove(below, names) becomes addLevelOnTop(names) and sends no below.
```

POST api\/latest\/levels body \(add a level\)

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts\:13

Consumer

UnchangedCompatible

```text
Sends below 2 while only two levels exist, so the level lands on top either way.
```

POST api\/latest\/levels without a body \(add back\)

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/LevelRemovedWireContractTest\.cs\:1

Consumer

UnchangedCompatible

```text
The separately released client's add-back is untouched.
```

UpgradeNotes wire shape

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/UpgradeNotesDto\.cs\:1

Producer

UnchangedCompatible

```text
Only the box heading text changes; no field of the wire shape changes.
```

UpgradeNotes wire shape

Lighthouse\.Frontend\/src\/models\/Levels\/UpgradeNotes\.ts\:1

Consumer

UnchangedCompatible

```text
Schema unchanged.
```

### Not applicable

contract_tests

```text
Producer and consumer of the changed contracts ship in one deployable and change in the same commit, so the primary oracles cover them; the add-back contract the separately released client uses is unchanged and keeps its existing LevelRemovedWireContractTest.
```

### Boundaries

```text
Frontend unit pages (create, edit, settings) and the Levels table; backend ILevelAdministration and POST/DELETE api/latest/levels
```

#### Driven ports

```text
ILevelStructureStore
```

```text
IUpgradeNoteSources
```

```text
IConnectionMappingStore
```

```text
Pages and components depend on models and services; controllers on application services; application on domain; domain on nothing
```

#### Failures

None.

### Observations

None.

### Equality

None.

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

Excluded

```text
A level inserted below the top, or a form that reads a level other than its unit's
```

OrganisationStructure

Unknown

```text
Why the upgrade left three portfolios with no types; found by the troubleshooter in S2
```

S2

### Models

Quint

docs\/feature\/epic\-6455\-r\-review\-fixes\/models\/levels\_on\_top\.qnt

##### Properties

leafFirstIdsUnique

Invariant

```text
After any add on top or remove of the top, the leaf is first and every id is held once
```

OrganisationStructure

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:10

##### Atoms

Action

addOnTop

OrganisationStructure\.AddLevelOnTop

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:116

None.

Action

removeTop

OrganisationStructure\.RemoveLevelAbove

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:82

None.

State

levels

OrganisationStructure\.Levels

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:29

None.

##### Assumptions

```text
Ids are integers; at most five levels are explored; the model has no names, licence or save race
```

##### Mutants

###### N1

```text
addOnTop does not advance nextId, so an id is given twice
```

###### Kills

None.

### Closure

```text
Levels change only at the top
```

Safety

Pass

DesignedNotBuilt

```text
Quint run and verify found no violation of leafFirst and idsUnique; the mutant that reuses an id violates idsUnique
```

##### Evidence

None.

```text
A new level can be added on top from the Levels table
```

PublicReachability

Pass

DesignedNotBuilt

```text
Add button in LevelsBox, to LevelService.addLevelOnTop, POST api/latest/levels, LevelsController, ILevelAdministration.AddLevelOnTop, OrganisationStructure.AddLevelOnTop, then the levels read again
```

##### Evidence

None.

```text
A unit form on any upper level offers that level's types
```

Inhabitation

Pass

DesignedNotBuilt

```text
Level 3 unit with a type mapped only on level 3 is built from the create form through UnitCreate, EditUpperUnit and WorkItemTypesComponent(level)
```

##### Evidence

None.

```text
Liveness of add, remove and form reads
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: each operation is one synchronous call ending in a result or a refusal, with no progress under fairness to claim
```

##### Evidence

None.

### Risks

#### Y1

Bypass

```text
A client that still sends below in the body of POST api/latest/levels
```

```text
The new level lands on top
```

```text
The below field is ignored
```

```text
A level inserted in between
```

```text
A caller expecting an insert is not told
```

LevelsController

#### Y2

Stressor

```text
Assumption: a unit page is only ever opened on level 2 is negated: open create on level 3
```

```text
The form lists the unit's own level types and words
```

```text
A mapped-types read that is slow shows the loading look
```

```text
Types of the level above the Teams offered on level 3
```

```text
Places left that still pin the level above the Teams (metrics view, team feature list, deliveries chips, LevelService delete default)
```

S1

#### Y3

SinglePointOfFailure

```text
Second stressor set: two System Admins add a level at once
```

```text
One level is added per save
```

```text
The second save is refused
```

```text
Two levels with one id
```

```text
Version check on the structure save, unchanged
```

OrganisationStructureStore

### Architectural tests

#### T1

```text
No frontend source names the level right above the Teams (PORTFOLIO_LEVEL) outside the listed places tied to it, and a listed place that no longer uses it is refused as stale
```

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/levelNumberPlaces.enforcement.test.ts
```

#### T2

```text
Only OrganisationStructure decides where a level is placed: no application or API type builds a Level or orders levels itself
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~OrganisationSetupPublishesItsContractsArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx

Extend

```text
level prop replaces isForTeam
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

```text
level prop replaces isForTeam
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx

Extend

```text
passes the leaf level
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.tsx

Create

```text
renamed from CreatePortfolioWizard.tsx, which is removed; reads the unit's level
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx

Create

```text
renamed from ModifyProjectSettings.tsx, which is removed; reads the unit's level
```

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx

Extend

```text
passes the leaf level
```

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx

Extend

```text
level replaces settingsContext
```

Lighthouse\.Frontend\/src\/components\/Common\/StatesList\/StatesList\.tsx

Extend

```text
level replaces isForTeam
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx

Create

```text
renamed from EditPortfolio.tsx, which is removed; hands its level down
```

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx

Extend

```text
imports EditUpperUnit
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx

Extend

```text
renders the renamed settings and metrics with the unit's level
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx

Extend

```text
reads settings of the unit's level
```

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx

Extend

```text
removes a two-level assumption
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx

Extend

```text
removes a two-level assumption
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

```text
removes a two-level assumption
```

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run --reporter=json src/pages/Units/Edit/UnitCreate.upperLevel.test.tsx
pnpm --dir Lighthouse.Frontend exec vitest run src/levelNumberPlaces.enforcement.test.ts
pnpm --dir Lighthouse.Frontend exec vitest run src/components src/pages/Portfolios src/pages/Units
```

#### Supports

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

None.

None.

#### Public oracle

```text
Render UnitCreate at /levels/3/units/new, EditUpperUnit at /levels/3/units/:id/edit, and the unit settings of a level 3 unit, through the frontend's API provider seam with a connection that maps Initiatives only on level 3 and Epic on level 2; on create pick the board that holds Initiatives
```

```text
In all three the Work Item Types box offers Initiatives and says the types come from the level 3 unit term, with no 'Pick at least one type' and no 'Initiatives is not mapped'; Save on create makes the unit with Initiatives on level 3
```

```text
A form pinned to the level above the Teams offers only Epic or reports Initiatives unmapped, on any of the three
```

##### Promises

P1

#### Prefactoring

```text
Rename in their own refactor commit, behavior unchanged, before the level change: EditPortfolio to EditUpperUnit, CreatePortfolioWizard to CreateUpperUnitWizard, ModifyProjectSettings to ModifyUpperUnitSettings, with their tests. Per file, one decision each: EditPortfolio.tsx, CreatePortfolioWizard.tsx and ModifyProjectSettings.tsx hold one component each, so no split (not-applicable: nothing to split); WorkItemTypesComponent.tsx, CreateWizardShell.tsx, GeneralSettingsComponent.tsx, StatesList.tsx, ModifyTeamSettings.tsx, CreateTeamWizard.tsx, PortfolioMetricsView.tsx, UnitCreate.tsx and UpperUnitDetail.tsx each hold one component and are not moved. Follow-up change: the level prop replaces isForTeam and settingsContext.
```

```text
Every existing test of the three renamed components passes unchanged apart from the import path and component name
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Portfolios src/components/Common/ProjectSettings src/components/Common/CreateWizards
```

#### Records

##### Decisions

```text
The create, edit and settings pages for an upper unit pass their UpperUnitLevel down as level; WorkItemTypesComponent offers typesOnLevel(mapping, level) and names the level's words with useLevelWords; the board wizard and settings page call useMappedTypesLoader(level) and refreshUnit(level, id); GeneralSettingsComponent and StatesList derive leaf versus upper from the level. Owner of the level is the page (EditUpperUnit); components hold no level of their own.
```

```text
Observation of the form: the Work Item Types box on /levels/3/units/new lists the types mapped on level 3 and says 'From the <level 3 unit term> level on this connection'; it never lists the types of the level above the Teams, and a type mapped only on level 3 is not reported as unmapped by the board wizard.
```

```text
Law (Finite, example per level): for a connection mapping with distinct types on level 1, 2 and 3, a form on level L offers exactly the types of level L, for L in 1, 2, 3. A broad property is not warranted: level is a small closed domain and a table of three levels with disjoint types falsifies a pinned level.
```

```text
Allowlist of PORTFOLIO_LEVEL places tied to the level right above the Teams or to legacy routes and usage-data keys (the enforcement test lists exactly these, each with its reason): src/App.tsx (legacy /portfolios route); src/models/Units/unitAddress.ts (levelOfCollection for the legacy portfolios collection); src/hooks/useUnitLists.ts (usePortfoliosQuery: the level whose items hold each Team's work, read by license counts and API-key scopes); src/components/Common/OnboardingStepper/OnboardingStepper.tsx (the first onboarding step that adds the level above the Teams); src/pages/Overview/OverviewDashboard.tsx (the fallback used only while the levels are not read yet); src/services/UsageData/usageDataFeaturesHeld.ts and src/services/UsageData/usageDataRouteKeys.ts (usage-data keys named Portfolio for the level 2 route and the legacy route). Excluded and fixed in S1 instead: reportPrintRoutes.tsx, RefreshSettingUpdater.tsx, UpgradeNotesBox.tsx, plus the files the slice already targets.
```

```text
Two-level assumptions found by reading the other uses: reportPrintRoutes.tsx sends every level but 2 to the home page, so its print route takes any upper level (isUpperLevel) and keeps kind portfolio; RefreshSettingUpdater.tsx names a level's term from a two-entry table, so it reads the level's own words (useLevelWords); UpgradeNotesBox.tsx builds the settings path from a two-entry table, so a unit on level 3 got /undefined/..., and it builds it with unitAddress(level, id, 'settings') instead. S2 later changes only that file's heading.
```

```text
Edit form and settings (all one law): the oracle file also observes the EDIT page (EditUpperUnit at /levels/3/units/:id/edit) and the unit settings (ModifyUpperUnitSettings on level 3) offering level 3's types, one row each beside the create row.
```

##### Constraints

None.

##### Reuse

WorkItemTypesComponent

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:157

Extend

```text
Sole owner of the type picker; isForTeam is replaced by level.
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:192

Extend

```text
Already holds the page's UpperUnitLevel; renamed from EditPortfolio and hands the level down.
```

useMappedTypesLoader

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts\:35

Reuse

```text
Existing loader already takes a level; callers pass the unit's level.
```

useLevelWords

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.ts\:8

Reuse

```text
Existing words per level.
```

CreateWizardShell

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:114

Extend

```text
Sole wizard shell; isForTeam becomes level.
```

CreateTeamWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:81

Extend

```text
Passes the leaf level.
```

CreateUpperUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.tsx\:1

CreateNew

```text
Renamed from CreatePortfolioWizard; no other owner of the upper board wizard.
```

CreateUpperUnitWizardProps

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.tsx\:14

Replace

```text
Renamed from CreatePortfolioWizard, which the rename removed.
```

ModifyUpperUnitSettings

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:1

CreateNew

```text
Renamed from ModifyProjectSettings; no other owner of the upper settings form.
```

ModifyUpperUnitSettingsProps

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:49

Replace

```text
Renamed from ModifyProjectSettings, which the rename removed.
```

ModifyTeamSettings

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:168

Extend

```text
Passes the leaf level.
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:61

Extend

```text
Takes level instead of settingsContext.
```

StatesList

Lighthouse\.Frontend\/src\/components\/Common\/StatesList\/StatesList\.tsx\:90

Extend

```text
Takes level instead of isForTeam.
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:1

CreateNew

```text
Renamed from EditPortfolio; the page that owns the upper unit's level.
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx\:12

Extend

```text
Imports EditUpperUnit.
```

UpperUnitDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:501

Extend

```text
Hands the unit's level to settings and metrics.
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:22

Extend

```text
Reads the unit's level settings.
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx\:107

Extend

```text
Sole owner of the print route by level.
```

RefreshSettingUpdater

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:18

Extend

```text
Sole owner of the per-level freshness rows; reuses useLevelWords.
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:39

Extend

```text
Owns the settings path of a note; reuses unitAddress.
```

##### Impact

component

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:157

Changed

```text
isForTeam prop replaced by level.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreatePortfolioWizard\.tsx\:27

Changed

```text
Renamed CreateUpperUnitWizard, takes the level.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:51

Changed

```text
isForTeam replaced by level; CreateTeamWizard passes the leaf level.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:81

Changed

```text
Passes the leaf level instead of isForTeam true.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:100

Changed

```text
Renamed ModifyUpperUnitSettings; refresh and mapped-types loader use the unit's level.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:168

Changed

```text
Passes the leaf level instead of settingsContext team and isForTeam true.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.tsx\:61

Changed

```text
settingsContext replaced by level; the settings kind for the data-retrieval wizard is derived once from it.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/StatesList\/StatesList\.tsx\:90

Changed

```text
isForTeam replaced by level; leaf versus upper is asked of the level.
```

page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:29

Changed

```text
Renamed EditUpperUnit and imported by UnitCreate.
```

page

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.tsx\:9

Changed

```text
Imports EditUpperUnit.
```

page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx\:501

Changed

```text
Renders ModifyUpperUnitSettings and PortfolioMetricsView with the unit's level.
```

component

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.tsx\:22

Changed

```text
getUnitSettings reads the unit's level, not the level above the Teams.
```

consumer

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamFeatureList\.tsx\:89

UnchangedCompatible

```text
A Team's work is held by items of the level right above the Teams, a rule the design ties to that place, so the link to that level stays.
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/DataOverviewTable\/DeliveriesChips\.tsx\:29

UnchangedCompatible

```text
Deliveries chips link units of the level right above the Teams; the crafter re-reads its callers and raises to the architect if one passes another level.
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:47

UnchangedCompatible

```text
The default only applies when a caller omits the level; no R3 caller omits it. Left to the wrap-up list.
```

test

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Migrated

```text
Passes level instead of isForTeam; renamed tests of the renamed components move with them.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.tsx\:1

Changed

```text
Created by the rename of CreatePortfolioWizard; reads the unit's level
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.tsx\:1

Changed

```text
Created by the rename of ModifyProjectSettings.
```

page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx\:1

Changed

```text
Created by the rename of EditPortfolio.
```

page

Lighthouse\.Frontend\/src\/pages\/Common\/Reports\/print\/reportPrintRoutes\.tsx\:107

Changed

```text
Any upper level opens its print route.
```

page

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:13

Changed

```text
Term of every level from its words.
```

component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:34

Changed

```text
Settings path of a unit on any level.
```

##### Agreement

Form level prop \(WorkItemTypesComponent\, CreateWizardShell\, StatesList\, GeneralSettingsComponent\)

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:29

Producer

Migrated

```text
Hands the unit's level down.
```

Form level prop \(WorkItemTypesComponent\, CreateWizardShell\, StatesList\, GeneralSettingsComponent\)

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:168

Producer

Migrated

```text
Hands the leaf level down.
```

Form level prop \(WorkItemTypesComponent\, CreateWizardShell\, StatesList\, GeneralSettingsComponent\)

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx\:157

Consumer

Migrated

```text
Requires level.
```

##### Not applicable

None.

##### Boundaries

```text
UnitCreate route /levels/:level/units/new and the unit settings page
```

###### Driven ports

```text
IUnitService and ConnectionMappingService read through the ApiServiceContext
```

```text
Pages hand the level to components; components read models and services; nothing reads a level on its own
```

###### Failures

####### B1

```text
The mapped types of the level cannot be read
```

Indeterminate

```text
The box shows its could-not-load look, never the previous level's types or an empty list
```

##### Observations

```text
Types listed in the Work Item Types box, its source sentence and the wizard's unmapped message on a level
```

list of type names plus text

```text
The order of types inside the box and the styling
```

##### Equality

form offer on level L

```text
Two offers are equal when they list the same types of the same level, in the connection mapping's spelling.
```

##### Constructors

None.

##### Laws

###### L1

```text
A unit form on level L offers exactly the types the connection maps on level L
```

Invariant

Application

WorkItemTypesComponent

###### Treatment

Finite

###### Cases

```text
level 1 with types A
```

```text
level 2 with types B
```

```text
level 3 with types C only
```

```text
Closed domain of three disjoint cases; each falsifies a form pinned to another level.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
No form on an upper level reads another level's types
```

```text
A level 3 unit cannot be created: types shown are the level above the Teams and the mapped type is reported unmapped
```

EditUpperUnit

```text
Level from the address, integer 2 or more
```

UnitCreate

WorkItemTypesComponent

```text
Create form on /levels/3/units/new
```

```text
Components still defaulting level when it is omitted; the level prop is required and the architectural check refuses a pinned level number
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

```text
NarrowingsOn narrows units of the edited level only
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

```text
heading renamed Configuration issues
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~UpgradeKeepsPortfolioTypesTest
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/UpgradeNotesBox.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

None.

None.

#### Public oracle

```text
On ServicePortHarness over the upgrade fixture (a Jira connection, a Team reading Story, a Portfolio reading Epic), add a level above (Strategy, level 3), then add, remove and copy Initiatives on level 3 through IConnectionMappingAdministration; read the Portfolio, UpgradeNotes and ReadersOf for level 3
```

```text
The Portfolio still reads Epic and needs no types, UpgradeNotes lists no unit needing types, ReadersOf(level 3) lists no level 2 portfolio; the Structure and terms box heading is Configuration issues
```

```text
A level 2 portfolio reads no types after the level 3 edit, appears in UpgradeNotes or in ReadersOf(level 3), or the heading still says After the upgrade
```

##### Promises

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
Root cause (probable, found by the troubleshooter): ConnectionMappingAdministrationService.NarrowingsOn(changed, level) narrows every Portfolio stored on the connection against the edited level's list whenever the level is not the Teams level. Removing or copying a type on level 3 therefore empties level 2 portfolios, which then read no types and appear in the box; the confirmation list (AreTheUnitsConfirmed), ReadersOf and CopyPreview use the same wrong list, and level 3 and higher units are never narrowed against their own level. Fix: NarrowingsOn takes the units whose own level equals the edited level, for every upper level, through the unit reader port; ReadersOf, CopyPreview and the confirmation read that one list. The upgrade migrator and PlannedSubset are not the cause and stay unchanged.
```

```text
Heading: the box is titled Configuration issues (AFTER_THE_UPGRADE constant in UpgradeNotesBox renamed to say what it lists). The existing UpgradeNotesBox tests migrate to the new heading; no wording test is added.
```

##### Constraints

None.

##### Reuse

NarrowingsOn

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:271

Extend

```text
Sole owner of which units a mapping edit narrows; ReadersOf, CopyPreview and the confirmation share it.
```

PortfoliosStoredOnConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:22

Reuse

```text
Existing port; NarrowingsOn filters its result by the unit's own level, or the port gains a level argument if the service cannot.
```

##### Impact

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:271

Changed

```text
Narrows only units on the edited level; ReadersOf, CopyPreview and AreTheUnitsConfirmed follow.
```

component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:27

Changed

```text
Heading text and its constant
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:279

Migrated

```text
Asserts the new heading
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:63

UnchangedCompatible

```text
ReadersOf and CopyPreview callers keep their contract; the list they read gets shorter.
```

##### Agreement

None.

##### Not applicable

agreement

```text
No shared contract changes: the UpgradeNotes wire shape is untouched, only the heading text in the screen changes.
```

prefactoring

```text
No move is needed before the fix: PlannedSubset.cs, OrganisationStructureMigrator.cs and UpgradeNotesBox.tsx each hold one type and need no preserving move.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L2

```text
Editing the types of a connection on level L changes what only the units of level L read: a unit on another level keeps its types and is never listed as reading none, and ReadersOf(L, type) names only units of level L
```

Invariant

Application

ConnectionMappingAdministrationService

###### Treatment

Finite

###### Cases

```text
Remove Initiatives on level 3 while a level 2 portfolio reads Epic
```

```text
Copy a mapping onto a connection holding level 2 and level 3 units
```

```text
Remove a type on level 3 that a level 3 unit reads: that unit alone is narrowed
```

```text
Closed set of fixtures on the upgrade harness; each falsifies a list built from every portfolio.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C2

```text
A mapping edit on one level never narrows units of another level
```

```text
Level 2 portfolios lose their types and are not refreshed until an admin ticks them again
```

ConnectionMappingAdministrationService

```text
Add, remove or copy of a type on a level of a connection
```

ConnectionMappingAdministrationService\.NarrowingsOn

IConnectionMappingAdministration

```text
Unit reads its types, NeedsItemTypes false, UpgradeNotes empty, ReadersOf of level 3 lists no level 2 portfolio
```

```text
Another reader of the unit store that filters by connection only; none found besides the three methods named
```

##### States

Unknown

```text
The stored shape of the three portfolios before the upgrade
```

S2\-troubleshooter

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs

Extend

```text
add on top replaces the insert
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

```text
AddLevelOnTop
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

```text
AddLevelOnTop
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

```text
adds on top, ignores below
```

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

```text
addLevelOnTop(names)
```

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

```text
follows addLevelOnTop
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

```text
top-first order, one button, no per-row plus
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx

Extend

```text
the one Add button with the Premium tooltip
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts

Extend

```text
adds on top
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelAddRequest\.cs

Extend

```text
Below becomes optional and ignored
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run --reporter=json src/pages/Settings/Organization/LevelsBox.addOnTop.test.tsx
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~AddLevel
```

#### Supports

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.test\.tsx

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureAddAnywhereTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddAnywhereServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

None.

None.

#### Public oracle

```text
Render the Levels table with three levels (Teams, Portfolios, Programs), read its rows and buttons, press Add a level above Programs, fill the names and press Add
```

```text
Rows read Programs, Portfolios, Teams top to bottom; there is no per-row plus and exactly one Add button above the table; Add calls addLevelOnTop with the names and the table reads the levels again
```

```text
Rows still bottom-first, a per-row plus exists, or the add sends a below level
```

##### Promises

P3

#### Prefactoring

```text
None needed before the change except one: LevelsBox.tsx holds the table, row, edit and box components; the per-row AddLevelAboveRow is deleted in the change itself, no move. Per file: LevelsBox.tsx not-applicable (several small components of one box, deleting one is the change); AddLevelAboveButton.tsx, OrganisationStructure.cs, LevelAdministrationService.cs hold one type each and stay. Follow-up change: add on top.
```

```text
LevelsBox rename, remove and ready tests pass unchanged
```

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend exec vitest run src/pages/Settings/Organization/LevelsBox.test.tsx src/pages/Settings/Organization/LevelsBox.removeLevel.test.tsx
```

#### Records

##### Decisions

```text
The Levels table lists levels by ordinal descending (top first, Teams last) with one button above it, + Add a level above <top level's units>, which opens the existing level-names dialog empty and saves through LevelService.addLevelOnTop(names). Per-row plus, AddLevelAboveRow and the old separate add-back button are removed; Edit and Remove stay. The button is disabled with the Premium tooltip when two or more levels exist without Premium; the add-back with no body stays in the API for the separately released client.
```

```text
Supports and their edits, owned by the acceptance designer. Revised to add on top: OrganisationStructureAddAnywhereTest and LevelAddAnywhereServiceTest carry the add-on-top property (held ids and places stay over 1 to 8 levels with id gaps) and drop the below-level and NotFound rows. Migrated, call shape only (AddLevelAbove(below, names) becomes AddLevelOnTop(names), addLevelAbove becomes addLevelOnTop): UpgradeKeepsPortfolioTypesTest (S2's oracle, a mechanical edit), RemoveLevelAboveTest, UnitOnALevelAboveTest, LevelService.test.ts, OnboardingStepper.levels.test.tsx. LevelsBox.removeLevel.test.tsx: the old direct add-back button tests are rewritten for the new button that opens the dialog.
```

```text
Hook shape: useLevelAboveChanges(isSystemAdmin, askAgain) keeps its signature. startAddingAbove(topLevel) stores the top level the Add button passes; addANamedLevel(names) takes names only and reports the usage place as the stored top level's ordinal plus one. LevelsBox passes the top level (highest ordinal) to startAddingAbove.
```

```text
Wire: LevelAddRequest drops [JsonRequired] on Below and keeps it as an optional field the controller ignores, so a client that still sends it is not refused and one that omits it is accepted.
```

##### Constraints

None.

##### Reuse

LevelNamesDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelNamesDialog\.tsx\:1

Reuse

```text
Existing empty-names dialog from the per-row plus.
```

AddLevelAboveButton

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx\:1

Extend

```text
Becomes the one Add button for any level count and carries the Premium tooltip.
```

useLevelAboveChanges

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts\:83

Extend

```text
Owns the add and remove state; the below argument goes.
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:81

Extend

```text
Owns the save of the add; overload becomes AddLevelOnTop.
```

ILevelAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Extend

```text
Overload replaced by AddLevelOnTop.
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:117

Extend

```text
Sole owner of the levels endpoint.
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:51

Extend

```text
Sole owner of the levels client.
```

addLevelAbove

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:278

Extend

```text
Mock follows the renamed method.
```

LevelAddRequest

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelAddRequest\.cs\:12

Extend

```text
Sole owner of the add body; the field stays tolerated.
```

##### Impact

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Changed

```text
AddLevelAbove(below, names) replaced by AddLevelOnTop(names); the parameterless add-back stays.
```

domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructure\.cs\:116

Changed

```text
Insert overload becomes add on top; MoveUpEveryLevelAbove removed.
```

controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:117

Changed

```text
Calls AddLevelOnTop; 404 level-not-found for an unknown below goes.
```

service

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:51

Changed

```text
addLevelAbove(below, names) becomes addLevelOnTop(names).
```

service

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Changed

```text
Mock follows the renamed method.
```

component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:268

Changed

```text
Order, one button, no per-row plus.
```

hook

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useLevelAboveChanges\.ts\:97

Changed

```text
No below level; adds on top.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OrganisationStructureMigrator\.cs\:112

UnchangedCompatible

```text
Uses the parameterless add-back only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs\:1

Migrated

```text
Anywhere-oracle revised to add on top; owned by the acceptance designer.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs\:1

Migrated

```text
Revised to add on top.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAddAnywhereServiceTest\.cs\:1

Migrated

```text
Revised to add on top.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/Structure\/OrganisationStructureAddAnywhereTest\.cs\:1

Migrated

```text
Revised to add on top.
```

spec

Lighthouse\.EndToEndTests\/tests\/specs\/units\/UnitOnAnyLevel\.spec\.ts\:13

UnchangedCompatible

```text
Sends below 2 while two levels exist, which ends on top.
```

service

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:81

Changed

```text
AddLevelAbove(below, names) becomes AddLevelOnTop(names).
```

component

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/AddLevelAboveButton\.tsx\:1

Changed

```text
Becomes the one Add button for any level count.
```

dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/LevelAddRequest\.cs\:12

Changed

```text
Below no longer required.
```

component

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx\:138

UnchangedCompatible

```text
The stepper adds no level itself; it links to the Levels settings, so only its test's mock name changes.
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
LevelsBox Add button, POST api/latest/levels
```

###### Driven ports

```text
ILevelStructureStore
```

```text
LevelsBox to LevelService to LevelsController to ILevelAdministration to OrganisationStructure
```

###### Failures

####### B2

```text
A third level without Premium
```

Refusal

```text
403 level-needs-premium, button disabled with the Premium tooltip, nothing saved
```

####### B3

```text
Another admin changed the levels meanwhile
```

Retry

```text
409 level-changed-meanwhile and the levels read again
```

##### Observations

```text
Rows of the Levels table, buttons above and on rows
```

ordered rows plus buttons

```text
Styling and column widths
```

##### Equality

None.

##### Constructors

None.

##### Laws

###### L3

```text
An add on top gives the new level the highest id plus one on the next place and leaves every held level's id and place unchanged
```

Algebraic

Domain

OrganisationStructure

###### Treatment

Broad

###### Generator

```text
Structures of 1 to 8 levels with ids that may have gaps from removed levels, names non-empty
```

levels 1 to 8\, id values 1 to 50

Fixed seed per run printed on failure

###### Must include

```text
a gap in ids
```

```text
a structure of the leaf alone
```

one add per case

```text
Library shrinking to the fewest levels
```

```text
The held levels read before and after, compared by id and ordinal against a plain list append
```

```text
An insert below the top, or a reused id, fails it
```

###### Evidence

docs\/feature\/epic\-6455\-r\-review\-fixes\/models\/levels\_on\_top\.qnt

###### L4

```text
The Levels table rows are ordered by ordinal descending
```

Invariant

Application

LevelsBox

###### Treatment

Finite

###### Cases

```text
two levels
```

```text
three levels
```

```text
Closed small domain; both orders differ on three rows.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C3

```text
A level is added only on top, by the API and by the screen
```

```text
An insert in between renumbers items and units under levels people already use
```

OrganisationStructure

```text
LevelNames with non-empty words
```

LevelAdministrationService\.AddLevelOnTop

LevelsBox

```text
Levels table after the add
```

```text
A client sending below is ignored, not refused
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
