# Architecture brief: story\-6737\-feature\-wip\-is\-a\-number

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/FeatureWip\.cs

Create

```text
Domain value owning the least Feature WIP
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CapacityStaging\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityValues\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/LeafCapacityFromTheTeam\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/Team\/TeamSettings\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/FeatureWipQuickSetting\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/WipSettingDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/TestDataProvider\.ts

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/teams\/TeamEditPage\.ts

Extend

None.

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teams\.ts

Extend

None.

docs\/teams\/edit\.md

Extend

None.

docs\/portfolios\/detail\.md

Extend

None.

docs\/concepts\/howlighthouseforecasts\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/FeatureWipIsANumberTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~Tests.Acceptance.Forecasting.FeatureWipIsANumberTest|FullyQualifiedName~FeatureWipWireContractTest|FullyQualifiedName~FeatureWipUpgradeMigrationTests --logger trx
pnpm --dir Lighthouse.Frontend exec vitest run src/components/Common/BaseSettings/FlowMetricsConfigurationComponent.test.tsx
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureWipUpgradeMigrationTests\.cs

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.test\.tsx

None.

None.

#### Public oracle

```text
P1: at the capacity port (ServicePortHarness), stage a save of Feature WIP 0 and -1 for a Team holding 2, and a create with 0; wire contract: PUT and POST with featureWIP 0. P2: UpdateTeamMetrics for a Team with flag true, Feature WIP 1 and 3 Features in progress; wire: PUT with automaticallyAdjustFeatureWIP true and with it omitted. P3: run the real upgrade on SQLite and Postgres over Teams holding 0, 1 and an auto-adjusted 4, and LeafCapacities holding the same. P4: render FlowMetricsConfigurationComponent for a Team with featureWIP 2 and custom terms.
```

```text
P1: FeatureWipRefused, the Team and its LeafCapacity still hold 2, no Team created; wire 400 code team-feature-wip-refused ending 'Nothing was saved.'; save of 3 stores 3. P2: Feature WIP stays 1; PUT answers 200 and GET answers automaticallyAdjustFeatureWIP false. P3: raw SQL reads 1, 1, 4 in both tables and the flag false; no column dropped. P4: one number input labelled with the custom Feature and WIP terms, value 2, min 1, and no checkbox whose label names Feature WIP or adjusting.
```

```text
Keeping UpdateFeatureWipForTeam turns P2 red (WIP becomes 3); removing the refusal turns P1 red (0 stored); a migration that updates only Teams turns P3 red (LeafCapacity 0); leaving either checkbox turns P4 red; a JsonRequired flag turns the omitted-field row red.
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
Forecasting's FeatureWip value owns the rule: Feature WIP is a Forecasting input of a leaf unit, so one domain value (Modules/Forecasting/Domain/FeatureWip.cs, Least = 1) decides refusal of a request below 1 (Requested -> Accepted or Refused with reason), the carry-over of a stored value below 1 as 1 (CarriedOverFrom), and the forecast's own read; SimulatedRun.HowManyFeaturesAtOnce stops repeating 'featureWip > 0 ? featureWip : 1' and calls it.
```

```text
The capacity port refuses before any write: ILeafCapacityStore.Stage and StageForNewTeam return a named outcome (Contracts/CapacityStaging: Staged or FeatureWipRefused with reason) decided by FeatureWip; TeamController.UpdateTeam and TeamsController.CreateTeam already stage before the save, so on FeatureWipRefused they answer 400 (RefusedWithCode team-feature-wip-refused, title and detail ending 'Nothing was saved.') and never call SaveTeam or CreateTeam. Rejected: a static validator beside ThroughputHistoryValidator, because it would be a second owner of the least value and a boolean with no witness.
```

```text
Remove the auto-adjust writer: TeamMetricsService.UpdateTeamMetrics no longer calls UpdateFeatureWipForTeam, and the method goes; this also removes the S5 defect where a refresh wrote only Team.FeatureWIP and left LeafCapacity stale. FlowMetrics then never writes a forecasting input.
```

```text
Keep the field on the wire, ignored: TeamSettingDto.AutomaticallyAdjustFeatureWIP stays but loses [JsonRequired], so existing clients (Lighthouse-Clients CLI/MCP) that send it and new ones that omit it both save; SyncTeamWithTeamSettings stops copying it; GET settings always answers false to keep the shape. LeafCapacityValues and LeafCapacityView drop AutomaticallyAdjustFeatureWip, since no reader is left; LeafCapacity keeps its mapped property, always written false.
```

```text
One data migration made with Create-Migration.ps1: expand-only Up() with SQL on both providers sets FeatureWIP to 1 where it is below 1 and AutomaticallyAdjustFeatureWIP to false in Teams, and the same for FeatureWip and AutomaticallyAdjustFeatureWip in LeafCapacities; no column is dropped or altered. A Team that auto-adjusted keeps its last value. Setting the flag false stops a rolled-back previous release from resuming the auto-adjust. Down() is empty: the old values are not recoverable and the previous release reads the new ones correctly.
```

```text
The seeder carries a stored 0 over as 1: LeafCapacity.CopiedFrom and TakeTheColumnsOf take Team.FeatureWIP through FeatureWip.CarriedOverFrom, so a Team column a rolled-back release wrote as 0 still reads 1 after the next start, which is what the forecast already drew from it.
```

```text
Frontend shows one number: FlowMetricsConfigurationComponent drops isFeatureWipEnabled and both checkboxes and keeps one TextField (label '{Feature} {WIP}' from the terminology, type number, min 1, step 1, value settings.featureWIP); ITeamSettings drops automaticallyAdjustFeatureWIP; CreateTeamWizard sends DEFAULT_FEATURE_WIP (1) and no flag; TeamMetricsView shows team.featureWip and no longer fetches the settings to read the flag; the quick settings (FeatureWipQuickSetting, PortfolioFeatureWipQuickSetting, which edits each Team's Feature WIP from the portfolio page) use min 1 and lose the 'Not set' branch. A typed 0 reaches the server and the settings page's existing save error shows the 400.
```

```text
Formal check with Quint, no liveness claim: the four invariants span several writers of one value (save, create, refresh, migration, seeder, a rolled-back release), so a Quint state model checks them (quint run per invariant, quint verify for all, one killed mutant each). No liveness claim: every transition is a synchronous request, refresh or start step; nothing must eventually happen. TLA+ and Agda are not needed: no fairness and no type proof is claimed.
```

```text
Layers: domain FeatureWip states {Accepted n>=1, Refused n<1}; application outcomes Staged or FeatureWipRefused at the capacity port, and UpdateTeamMetrics leaves Feature WIP as stored; adapter: 400 problem details on save/create, GET flag false; infrastructure: the migration maps every stored value v to max(1, v) once, the seeder maps the column the same way at each start.
```

```text
Context map unchanged: contexts Forecasting (owner of Feature WIP) and FlowMetrics (loses the auto-adjust), UI surface Team Settings tab and create wizard; no new term; no domain event published or consumed; ADR-270 and ARCHITECTURE.md change only if they list the auto-adjust, removing that line.
```

```text
No ADR change: the rule extends Forecasting's existing leaf capacity (ADR-270 contexts unchanged) and the migration follows the existing expand-only rule; no shared decision changes.
```

##### Constraints

```text
Feature WIP bound: whole number, least 1, default 1, no upper bound (authority states none; int range is the only ceiling). Applies to save (PUT team settings) and create (POST teams). Deviation: the /teams/validate endpoint is not given the refusal, because no promise names it and create refuses anyway.
```

```text
Expand-only: no FeatureWIP or AutomaticallyAdjustFeatureWIP column of Teams or LeafCapacities is dropped or altered (dropping is out of scope, a later release); ExpandOnlyMigrationGuardTest keeps holding.
```

```text
The migration is generated with Lighthouse.Backend/Create-Migration.ps1 only (both providers), never dotnet ef migrations add.
```

```text
No forecast changes: every Team's effective Feature WIP before and after the upgrade is max(1, stored), which SimulatedRun already used.
```

```text
Prose targets docs/teams/edit.md (remove 'Automatically Adjust Feature WIP' and the Use checkbox wording), docs/portfolios/detail.md line 118 and docs/concepts/howlighthouseforecasts.md line 157 are verified by review and EXAMINE, never by a test pinning their wording.
```

```text
Terms: Feature and WIP render through the terminology service in UI copy; docs use the seeded defaults Feature and WIP.
```

##### Reuse

FeatureWip

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/FeatureWip\.cs\:1

CreateNew

```text
No type owns the least Feature WIP: LeafCapacity holds a raw int and SimulatedRun repeats the 0-as-1 rule inline; a Forecasting domain value gives it one owner.
```

CapacityStaging

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CapacityStaging\.cs\:1

CreateNew

```text
No outcome type expresses a refused staging; the capacity port returned Task only.
```

TakeTheColumnsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:68

Extend

```text
Owner of a Team's capacity; the column copy is the one path a rolled-back 0 re-enters, so it carries over through FeatureWip; Take drops the flag.
```

HowManyFeaturesAtOnce

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:108

Extend

```text
Semantic duplicate of the carry-over rule; calls FeatureWip.CarriedOverFrom.
```

Stage

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:16

Extend

```text
Save and create already stage before writing; a named outcome there refuses before any write without a new port.
```

AutomaticallyAdjustFeatureWip

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityValues\.cs\:9

Extend

```text
Request carrier drops the unread flag.
```

AutomaticallyAdjustFeatureWip

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs\:10

Extend

```text
Read carrier drops the unread flag.
```

Stage

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:37

Extend

```text
Implements the staging outcome through FeatureWip.
```

Stage

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:127

Extend

```text
Maps FeatureWipRefused to the coded 400 before the save.
```

StageForNewTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:168

Extend

```text
Maps FeatureWipRefused to the coded 400 before the create.
```

AutomaticallyAdjustFeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:74

Extend

```text
Stops copying the flag; GET mapping answers false.
```

ThroughputHistoryValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs\:5

Reuse

```text
Consulted sibling refusal pattern, left unchanged; not extended because a boolean API helper would be a second owner of a Forecasting rule.
```

AutomaticallyAdjustFeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:49

Extend

```text
Flag stays accepted, no longer required, answered false.
```

UpdateFeatureWipForTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:869

Replace

```text
Removed with the auto-adjust; nothing replaces it.
```

AutomaticallyAdjustFeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs\:54

Extend

```text
Drops the flag initialiser.
```

FeatureWip

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261129130630\_AddLeafCapacities\.cs\:19

Extend

```text
Previous migration consulted; a new SQLite data migration from Create-Migration.ps1 follows it.
```

AutomaticallyAdjustFeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:902

Extend

```text
Auto-adjust tests removed with the behaviour.
```

LeafCapacityView

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/LeafCapacityFromTheTeam\.cs\:22

Extend

```text
Test double follows the port and view change.
```

AutomaticallyAdjustFeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:291

Extend

```text
Flag round-trip assertion becomes GET-answers-false.
```

handleFeatureWipEnableChange

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.tsx\:116

Extend

```text
Approved sketch: one number field, no checkboxes.
```

automaticallyAdjustFeatureWIP

Lighthouse\.Frontend\/src\/models\/Team\/TeamSettings\.ts\:13

Extend

```text
Model drops the flag.
```

automaticallyAdjustFeatureWIP

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:45

Extend

```text
Sends default 1 and no flag.
```

automaticallyAdjustFeatureWIP

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:84

Extend

```text
Shows team.featureWip without reading the flag.
```

PortfolioFeatureWipQuickSetting

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx\:1

Extend

```text
Edits Teams' Feature WIP from the portfolio page; min 1, no 'Not set'.
```

FeatureWipQuickSetting

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/FeatureWipQuickSetting\.tsx\:1

Extend

```text
Team quick setting: min 1.
```

min

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/WipSettingDialog\.tsx\:106

Extend

```text
Shared dialog takes the min per setting; System WIP limit keeps its own.
```

automaticallyAdjustFeatureWIP

Lighthouse\.Frontend\/src\/tests\/TestDataProvider\.ts\:39

Extend

```text
Fixture drops the flag.
```

automaticallyAdjustFeatureWIPCheckBox

Lighthouse\.EndToEndTests\/tests\/models\/teams\/TeamEditPage\.ts\:52

Extend

```text
Auto-adjust locator and methods removed.
```

automaticallyAdjustFeatureWIP

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teams\.ts\:26

Extend

```text
API helper drops the flag.
```

Automatically Adjust Feature WIP

docs\/teams\/edit\.md\:235

Extend

```text
Prose page that explains Feature WIP; the auto-adjust wording is removed, verified by review and EXAMINE.
```

Automatically Adjust Feature WIP

docs\/portfolios\/detail\.md\:118

Extend

```text
Prose page that explains Feature WIP; the auto-adjust wording is removed, verified by review and EXAMINE.
```

Feature WIP

docs\/concepts\/howlighthouseforecasts\.md\:114

Extend

```text
Prose page that explains Feature WIP; the auto-adjust wording is removed, verified by review and EXAMINE.
```

Migrations

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations

CreateNew

```text
New data migration generated by Create-Migration.ps1; no existing migration carries this data update.
```

Migrations

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations

CreateNew

```text
New data migration generated by Create-Migration.ps1; no existing migration carries this data update.
```

FeatureWip

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\/20261129130640\_AddLeafCapacities\.cs\:19

Extend

```text
Previous Postgres migration consulted; a new data migration from Create-Migration.ps1 follows it.
```

##### Impact

production\-domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:53

Changed

```text
Take drops the automaticallyAdjustFeatureWip parameter (property written false); CopiedFrom and TakeTheColumnsOf carry FeatureWIP over through FeatureWip.
```

production\-domain

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:108

Changed

```text
Reads Feature WIP through FeatureWip.CarriedOverFrom; same numbers.
```

public\-interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:16

Changed

```text
Stage and StageForNewTeam return CapacityStaging.
```

public\-interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityValues\.cs\:9

Changed

```text
Drops AutomaticallyAdjustFeatureWip; also LeafCapacityView.cs:10.
```

production\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:37

Changed

```text
Decides through FeatureWip and stages nothing on refusal.
```

production\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:127

Changed

```text
Maps FeatureWipRefused to the coded 400 before SaveTeam.
```

production\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:168

Changed

```text
Maps FeatureWipRefused to the coded 400 before CreateTeam.
```

production\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:74

Changed

```text
Stops copying AutomaticallyAdjustFeatureWIP; RequestedCapacity and ToTeamSettingDto drop the flag (GET answers false).
```

wire\-dto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:49

Changed

```text
AutomaticallyAdjustFeatureWIP loses JsonRequired, constructor sets false.
```

production\-application

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:864

Changed

```text
UpdateFeatureWipForTeam call and method removed.
```

persistence\-migration

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261129130630\_AddLeafCapacities\.cs\:1

Migrated

```text
A new migration after this one (SQLite and Postgres 20261129130640) carries the data update; snapshots unchanged since no model change.
```

model

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:13

UnchangedCompatible

```text
Column properties stay (expand-only); FeatureWIP default stays 0 in C# because every writer now sets it through a request of at least 1 or the migration; FetchShapingPropertyGuardTest's row for it stays.
```

demo\-data

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs\:54

Changed

```text
Drops the AutomaticallyAdjustFeatureWIP initialiser; demo Teams keep a Feature WIP of at least 1.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:902

Changed

```text
The three auto-adjust tests assert the removed behaviour; they go, and line 183's setup loses the flag.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:388

Changed

```text
S5 oracle constructs LeafCapacityValues with the flag; it follows the dropped field and the CapacityStaging return.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/LeafCapacityFromTheTeam\.cs\:22

Changed

```text
Builds LeafCapacityView without the flag; test double of ILeafCapacityStore returns Staged.
```

tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:291

Changed

```text
Asserts the flag round-trips; now asserts GET answers false. Other host-test DTO initialisers that set the flag stay valid (field accepted).
```

frontend\-component

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.tsx\:116

Changed

```text
Both checkboxes and isFeatureWipEnabled removed; one number field.
```

frontend\-model

Lighthouse\.Frontend\/src\/models\/Team\/TeamSettings\.ts\:13

Changed

```text
automaticallyAdjustFeatureWIP removed; every fixture that sets it (TestDataProvider.ts:39, TeamDetail, EditTeam, TeamMetricsView, PortfolioFeatureWipQuickSetting tests) follows.
```

frontend\-component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:45

Changed

```text
No flag sent; featureWIP default 1.
```

frontend\-component

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:84

Changed

```text
Shows team.featureWip without reading the flag.
```

frontend\-component

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx\:344

Changed

```text
Edits Teams' Feature WIP: min 1, 'Not set' branch removed; FeatureWipQuickSetting.tsx and the min prop of WipSettingDialog.tsx:106 likewise for Feature WIP only (System WIP limit keeps its own min).
```

e2e\-page\-object

Lighthouse\.EndToEndTests\/tests\/models\/teams\/TeamEditPage\.ts\:52

Changed

```text
Auto-adjust locator and methods removed; helpers/api/teams.ts:26 drops the field.
```

docs

docs\/teams\/edit\.md\:235

Changed

```text
Section removed; prose only.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/FeatureWip\.cs\:1

Changed

```text
New Forecasting domain value owning the least Feature WIP; no existing type owns it (see the FeatureWip reuse row).
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/CapacityStaging\.cs\:1

Changed

```text
New named outcome of the capacity port (Staged or FeatureWipRefused); no existing outcome type covers a refused staging.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:1

Changed

```text
Owner of a Team's capacity; Take drops the flag, the column copy carries over through FeatureWip.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:1

Changed

```text
Reads Feature WIP through FeatureWip.CarriedOverFrom instead of its inline rule.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:1

Changed

```text
Existing capacity port gains the staging outcome.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityValues\.cs\:1

Changed

```text
Request carrier drops the unread flag.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/LeafCapacityView\.cs\:1

Changed

```text
Read carrier drops the unread flag.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:1

Changed

```text
Implements the staging outcome through FeatureWip.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Changed

```text
Maps FeatureWipRefused to the coded 400 before the save.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Changed

```text
Maps FeatureWipRefused to the coded 400 before the create.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
Stops copying the flag; GET mapping answers false.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:1

Changed

```text
Flag stays accepted, no longer required, answered false.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:1

Changed

```text
Auto-adjust writer removed.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/DemoDataFactory\.cs\:1

Changed

```text
Drops the flag initialiser.
```

target

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\:1

Changed

```text
New data migration made with Create-Migration.ps1 (SQLite).
```

target

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres\/Migrations\:1

Changed

```text
New data migration made with Create-Migration.ps1 (Postgres).
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:1

Changed

```text
Auto-adjust tests removed with the behaviour.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/LeafCapacityFromTheTeam\.cs\:1

Changed

```text
Test double follows the port and view change.
```

target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Changed

```text
Flag round-trip assertion becomes GET-answers-false.
```

target

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/FlowMetricsConfigurationComponent\.tsx\:1

Changed

```text
Approved sketch: one number field, no checkboxes.
```

target

Lighthouse\.Frontend\/src\/models\/Team\/TeamSettings\.ts\:1

Changed

```text
Model drops the flag.
```

target

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateTeamWizard\.tsx\:1

Changed

```text
Sends default 1 and no flag.
```

target

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.tsx\:1

Changed

```text
Shows team.featureWip without reading the flag.
```

target

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/PortfolioFeatureWipQuickSetting\.tsx\:1

Changed

```text
Edits Teams' Feature WIP from the portfolio page; min 1, no 'Not set'.
```

target

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/FeatureWipQuickSetting\.tsx\:1

Changed

```text
Team quick setting: min 1.
```

target

Lighthouse\.Frontend\/src\/components\/Common\/QuickSettings\/WipSettingDialog\.tsx\:1

Changed

```text
Shared dialog takes the min per setting; System WIP limit keeps its own.
```

target

Lighthouse\.Frontend\/src\/tests\/TestDataProvider\.ts\:1

Changed

```text
Fixture drops the flag.
```

target

Lighthouse\.EndToEndTests\/tests\/models\/teams\/TeamEditPage\.ts\:1

Changed

```text
Auto-adjust locator and methods removed.
```

target

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teams\.ts\:1

Changed

```text
API helper drops the flag.
```

target

docs\/teams\/edit\.md\:1

Changed

```text
Prose: auto-adjust section and Use checkbox wording removed.
```

target

docs\/portfolios\/detail\.md\:1

Changed

```text
Prose: auto-adjust sentence removed.
```

target

docs\/concepts\/howlighthouseforecasts\.md\:1

Changed

```text
Prose: automatic adjustment sentence removed.
```

##### Agreement

Team settings wire shape \(TeamSettingDto\, PUT\/POST\/GET\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:49

Producer

Migrated

```text
Flag optional and ignored on input, false on output; featureWIP below 1 refused.
```

Team settings wire shape \(TeamSettingDto\, PUT\/POST\/GET\)

Lighthouse\.Frontend\/src\/models\/Team\/TeamSettings\.ts\:13

Consumer

Migrated

```text
Same commit drops the field.
```

Team settings wire shape \(TeamSettingDto\, PUT\/POST\/GET\)

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/teams\.ts\:26

Consumer

Migrated

```text
Same commit drops the field.
```

Team settings wire shape \(TeamSettingDto\, PUT\/POST\/GET\)

Lighthouse\-Clients\:automaticallyAdjustFeatureWIP

Consumer

UnchangedCompatible

```text
Separate repository and release; it still sends the flag, which is accepted; a Feature WIP of 0 it might send is refused, checked at finalize per feature-delta.md.
```

ILeafCapacityStore staging outcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:37

Producer

Migrated

```text
Returns CapacityStaging.
```

ILeafCapacityStore staging outcome

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:127

Consumer

Migrated

```text
Branches on FeatureWipRefused.
```

ILeafCapacityStore staging outcome

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:168

Consumer

Migrated

```text
Branches on FeatureWipRefused.
```

Teams and LeafCapacities Feature WIP columns

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations\/20261129130630\_AddLeafCapacities\.cs\:19

Producer

Migrated

```text
New data migration maps values below 1 to 1 and the flag to false.
```

Teams and LeafCapacities Feature WIP columns

previous release \(rollback\)

Consumer

UnchangedCompatible

```text
Columns kept; it reads values of at least 1 and a false flag, so it neither auto-adjusts nor changes forecasts.
```

##### Not applicable

prefactoring

```text
Per touched file: FeatureWip.cs, CapacityStaging.cs new (one type each); LeafCapacity.cs, LeafCapacityValues.cs, LeafCapacityView.cs, ILeafCapacityStore.cs, LeafCapacityStore.cs, LeafCapacitySeeder.cs, SimulatedRun.cs, TeamController.cs, TeamsController.cs, TeamExtensions.cs, TeamSettingDto.cs, Team.cs, DemoDataFactory.cs hold one top-level type each: not-applicable. TeamMetricsService.cs holds TeamMetricsService and its private nested StoredTwiceWarnings, one top-level type: not-applicable. Frontend .tsx/.ts files hold components and hooks, not several types; TeamSettings.ts holds the one ITeamSettings interface: not-applicable. The migration files are produced by the generator Create-Migration.ps1 (dotnet ef): generated.
```

##### Boundaries

```text
ILeafCapacityStore.Stage / StageForNewTeam (Forecasting application port the settings save and create call) and ITeamMetricsService.UpdateTeamMetrics (FlowMetrics refresh); HTTP PUT /api/latest/teams/{id} and POST /api/latest/teams are the wire adapters over them
```

###### Driven ports

```text
LighthouseAppContext (Teams and LeafCapacities tables)
```

```text
API controllers -> Forecasting Contracts (ILeafCapacityStore, CapacityStaging) -> Forecasting adapter LeafCapacityStore -> Forecasting Domain (FeatureWip, LeafCapacity); FlowMetrics does not reach Forecasting
```

###### Failures

####### B1

```text
Save or create requests Feature WIP below 1
```

Refusal

```text
400 team-feature-wip-refused, title names the instance's Feature WIP term, detail 'Feature WIP must be a whole number of at least 1. Nothing was saved.'
```

##### Observations

```text
Feature WIP a Team holds, read through GET team settings and the LeafCapacity record
```

int

```text
whether a 1 was set by a user, the default or the carry-over of 0
```

```text
Save/create answer: 200 with settings, or 400 team-feature-wip-refused with nothing written
```

HTTP status \+ problem code

```text
which other refusal would also have applied after this one
```

##### Equality

Feature WIP observations

```text
Two Teams are equal under this slice when their GET settings featureWIP, their LeafCapacity FeatureWip and their forecast's features-at-once agree; the stored flag is not observed.
```

##### Constructors

FeatureWip\.Requested

int \-\> FeatureWipRequest \(Accepted\(FeatureWip\) \| Refused\(reason\)\)

FeatureWip\.CarriedOverFrom

int stored \-\> FeatureWip \(value max\(1\, stored\)\)

##### Laws

###### L1

```text
A requested Feature WIP is accepted exactly when it is at least 1, and the accepted value is the request
```

Invariant

Domain

FeatureWip

###### Treatment

Finite

###### Cases

```text
-1 refused
```

```text
0 refused
```

```text
1 accepted as 1
```

```text
2 accepted as 2
```

```text
int.MaxValue accepted
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### L2

```text
A stored Feature WIP carries over as max(1, stored)
```

Invariant

Domain

FeatureWip

###### Treatment

Finite

###### Cases

```text
-1 -> 1
```

```text
0 -> 1
```

```text
1 -> 1
```

```text
3 -> 3
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### L3

```text
A save or create with Feature WIP below 1 is refused with 400 and changes neither the Team nor its LeafCapacity
```

Invariant

Application

LeafCapacityStore

###### Treatment

Finite

###### Cases

```text
save 0 on a Team holding 2: refused, still 2 in both
```

```text
save -1: refused
```

```text
create with 0: refused, no Team created
```

```text
save 3: saved, 3 in both
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### L4

```text
A refresh never changes a Team's Feature WIP, whatever its stored flag and its Features in progress
```

Invariant

Application

TeamMetricsService

###### Treatment

Finite

###### Cases

```text
flag true, 3 Features in progress, Feature WIP 1: stays 1
```

```text
flag true, 0 in progress, Feature WIP 2: stays 2
```

```text
flag false: unchanged
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### L5

```text
The upgrade maps every Team's stored Feature WIP v to max(1, v) in Teams and LeafCapacities and sets the flag false, so each Team's forecast input is unchanged
```

Refinement

Infrastructure

FeatureWipIsANumberMigration

###### Treatment

Finite

###### Cases

```text
0 -> 1
```

```text
auto-adjusted 4 -> 4, flag false
```

```text
1 -> 1
```

```text
rolled-back column 0 after upgrade: seeder reads 1
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### L6

```text
GET team settings answers automaticallyAdjustFeatureWIP false; a save sending true or omitting it saves the other values
```

Invariant

Adapter

TeamSettingDto

###### Treatment

Finite

###### Cases

```text
send true -> 200, GET false
```

```text
omit -> 200
```

```text
Closed boundary cases around the least value 1; the test-writing skill prefers examples over generated inputs here
```

###### Evidence

None.

##### Refuted

None.

##### Claims

###### C1

```text
No Team holds a Feature WIP below 1 through a new-release write
```

```text
A Feature WIP of 0 suggests an off mode Lighthouse does not have and shows 0 in settings
```

FeatureWip

```text
int from the settings request or a stored column
```

FeatureWip\.Requested

LeafCapacityStore\.Stage

```text
GET team settings featureWIP >= 1; 400 on a request below 1
```

```text
Team.FeatureWIP stays a public int property mapped by EF (outside writers: a previous release on rollback, raw SQL, DemoDataFactory); the seeder carry-over and the forecast's carry-over keep the read at least 1. C# types do not prove it: construction centralised, checked by tests.
```

##### States

Admitted

```text
Feature WIP n >= 1 in Teams and LeafCapacities, flag false
```

FeatureWip

Excluded

```text
A new-release save or create storing Feature WIP below 1
```

LeafCapacityStore

Excluded

```text
A refresh changing Feature WIP
```

TeamMetricsService

Unknown

```text
Team column 0 written by a rolled-back previous release until the next start's seed; forecast still reads 1
```

LeafCapacitySeeder

##### Models

Quint

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

###### Properties

capacityAtLeastOne

Invariant

```text
After the upgrade the capacity Feature WIP is at least 1
```

LeafCapacity\.FeatureWip

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:16

refreshKeepsWip

Invariant

```text
No refresh changes the Feature WIP
```

TeamMetricsService\.UpdateTeamMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:860

refusalWritesNothing

Invariant

```text
A request below 1 leaves the stored Feature WIP unchanged
```

ILeafCapacityStore\.Stage

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ILeafCapacityStore\.cs\:16

forecastUnchanged

Invariant

```text
Outside a rollback window the capacity equals max(1, Team column), the value the forecast drew
```

SimulatedRun\.HowManyFeaturesAtOnce

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/SimulatedRun\.cs\:108

###### Atoms

State

teamWip

Team\.FeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:11

None.

State

capacityWip

LeafCapacity\.FeatureWip

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/LeafCapacity\.cs\:16

None.

State

migrated

the 6737 data migration \(model\-only flag for its once\-only run\)

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations

None.

State

stale

model\-only\: a rolled\-back release wrote the column after the last seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:22

None.

Action

Save

ILeafCapacityStore\.Stage

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:127

None.

Action

Refresh

TeamMetricsService\.UpdateTeamMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:860

None.

Action

Seed

LeafCapacitySeeder\.Seed

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Startup\/LeafCapacitySeeder\.cs\:22

None.

Action

Migrate

the 6737 data migration Up\(\)

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite\/Migrations

None.

Action

OldReleaseWrites

model\-only\: previous release writing Team\.FeatureWIP

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:11

None.

Constant

Least

FeatureWip\.Least

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/FeatureWip\.cs

None.

###### Assumptions

```text
Values bounded to -1..4 and in-progress counts 0..5; the boundary 0/1 is what the laws turn on
```

```text
The new release serves saves and refreshes only after its start seed, so never inside a rollback window
```

###### Mutants

######## N1

```text
Seeder copies the column raw (no carry-over)
```

###### Kills

capacityAtLeastOne

######## N2

```text
Refresh sets Feature WIP to the Features in progress (auto-adjust kept)
```

###### Kills

refreshKeepsWip

######## N3

```text
Save stores any request (no refusal)
```

###### Kills

refusalWritesNothing

######## N4

```text
Migration updates Teams but not LeafCapacities
```

###### Kills

forecastUnchanged

##### Closure

```text
Feature WIP at least 1 on save and create
```

Safety

Pass

DesignedNotBuilt

```text
Quint invariants capacityAtLeastOne and refusalWritesNothing hold (quint run, quint verify) and each fails on its mutant
```

###### Evidence

docs\/feature\/story\-6737\-feature\-wip\-is\-a\-number\/models\/feature\_wip\.qnt

```text
A Team with Feature WIP 1..n is constructible
```

Inhabitation

Pass

DesignedNotBuilt

```text
FeatureWip.Requested(1) accepts; default 1 from the wizard; migration carries 0 to 1
```

###### Evidence

None.

```text
Settings request -> FeatureWip.Requested -> LeafCapacityStore.Stage -> TeamController/TeamsController -> HTTP 400/200 and GET settings
```

PublicReachability

Pass

DesignedNotBuilt

```text
Every link names an existing symbol or the FeatureWip.cs / CapacityStaging.cs sites; no cycle
```

###### Evidence

None.

```text
Feature WIP refusal and refresh
```

Liveness

Pass

DesignedNotBuilt

```text
No liveness claim: every transition is a synchronous request, refresh or start step and nothing must eventually happen
```

###### Evidence

None.

##### Risks

###### Y1

Stressor

```text
Negates 'only the new release writes the Team column': a rollback writes 0 or an auto-adjusted value
```

```text
Forecast reads max(1, column)
```

```text
Settings show the old release's value until the next start
```

```text
A capacity below 1 after the next start
```

```text
Window between rollback write and next start; owner LeafCapacitySeeder
```

LeafCapacitySeeder

###### Y2

Stressor

```text
Negates 'clients send a valid Feature WIP': Lighthouse-Clients sends 0
```

```text
Nothing saved
```

```text
400 to the client
```

```text
0 stored
```

```text
Client may need a change, checked at finalize
```

TeamController

###### Y3

Stressor

```text
Negates 'the migration runs once on a consistent table': LeafCapacities empty or partial (S5 seeder not yet run)
```

```text
Teams column updated; seeder later carries over
```

```text
LeafCapacities UPDATE touches no rows
```

```text
A capacity below 1 after start
```

```text
None: the seeder runs after migrations at every start
```

LeafCapacitySeeder

###### Y4

Bypass

```text
Raw writers of Team.FeatureWIP (EF property, DemoDataFactory, raw SQL)
```

```text
Forecast and seeder carry over
```

```text
A column value below 1
```

```text
A forecast drawing 0 Features at once
```

```text
C# cannot forbid the setter; FetchShapingPropertyGuardTest and the carry-over keep it harmless
```

FeatureWip

###### Y5

SinglePointOfFailure

```text
Second stressor set (walkthrough, not executed): autosave sends each keystroke, an emptied field sends nothing, a typed 0 gets 400
```

```text
Stored value unchanged
```

```text
The existing save-error look on the settings page
```

```text
A silent 0 saved
```

```text
UX: the user sees could-not-save until a number of at least 1 is typed
```

FlowMetricsConfigurationComponent

##### Architectural tests

###### T1

```text
Migrations stay expand-only: no FeatureWIP or AutomaticallyAdjustFeatureWIP column dropped or altered
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ExpandOnlyMigrationGuardTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ExpandOnlyMigrationGuardTest
```

###### T2

```text
FeatureWip and CapacityStaging stay inside Forecasting's layers: Domain takes no Contracts, API reaches Forecasting only through Contracts, FlowMetrics does not reach Forecasting
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~ForecastingModuleBoundariesArchUnitTest|FullyQualifiedName~ForecastingDomainLayoutArchUnitTest|FullyQualifiedName~FlowMetricsDoesNotReachForecastingArchUnitTest|FullyQualifiedName~ContextContractsArchUnitTest
```

##### Contract tests

###### T3

```text
The Team settings wire shape stays compatible for clients released apart: PUT with automaticallyAdjustFeatureWIP true or omitted saves, GET answers it false, featureWIP 0 answers 400 team-feature-wip-refused
```

Team settings wire shape \(TeamSettingDto\)

TeamController \/ TeamsController

Lighthouse\-Clients CLI and MCP \(separate release\)

```text
status code, problem-details code, JSON property automaticallyAdjustFeatureWIP=false on GET
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~FeatureWipWireContractTest
```

## ADRs

None.
