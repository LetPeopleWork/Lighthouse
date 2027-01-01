# Architecture brief: story\-7034\-words\-of\-the\-level

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
No formal checker is needed: the rules are pure functions over a short finite list, with no state, order of events or timing. Unit tests carry each rule: wordsOfLevel.test.ts (fallback, unread higher level, one level, lists, counts), the free-limit rule's test, unitWords.enforcement.test.ts (the check), the task level test of the update controller.
```
Governed slices: S1, S2, S3, S5

#### D2

```text
One entry point for words: pure rules in Lighthouse.Frontend/src/models/Levels/wordsOfLevel.ts and one thin hook useWords() in src/hooks/useWords.ts that hands them the levels read and getTerm. The word rules answer undefined for 'no word', so each text decides what it shows then.
```
Governed slices: S1, S2, S3, S5

#### D3

```text
Unit words of a level are the level's own; levels 1 and 2 fall back to the Terminology; a higher level that is not read has no words. Item words follow the same rule. Words of every level: plural joined with 'and', singular with 'or' or 'and', leaf unit first, none while the levels are not read; one level gives just that level. Counted units read '3 Teams, 2 Portfolios and 1 Strategy', levels with 0 left out. Ids 1 and 2 are places 1 and 2.
```
Governed slices: S1, S2, S3, S5

#### D4

```text
useLevelItemWords stays as a thin adapter over the pure rules for untouched callers, which keep the Feature term while a higher level is not read; a touched caller moves to useWords. useSizeWords and ItemSizeWord stay as part of the entry point; useDeliveryItemWords stays as the Delivery's loading and failure state and asks useWords; useItemWordsOfUnit, levelsSentence and freeLimitSentence stay.
```
Governed slices: S1, S2, S3

### Constraints

#### K1

```text
D3: a text about several levels lists every level in the organisation's own words; with one level it names just that level.
```
Governed slices: S3, S5

#### K2

```text
D4: a backend text a user reads needs no unit word; logs, API documentation and developer errors stay.
```
Governed slices: S4

#### K3

```text
D6: texts about a tracker's own thing ('Linear Team'), API key scope names, demo names and phrases such as 'valuable for your team' stay.
```
Governed slices: S1, S2, S3

#### K4

```text
D7: the agreed texts are built as sketched; wording the code forces to change follows the same style and is listed at the hold.
```
Governed slices: S1, S2, S3, S4, S5

#### K5

```text
D8: while the levels load or cannot be read, texts about the two lowest levels show their words at once, a text about a higher level leaves the unit word out, and a list says 'Update All'. No page waits and no wrong word shows. Only words change, no layout.
```
Governed slices: S1, S2, S3, S5

#### K6

```text
A file that breaks the word check and is not moved by a slice stays on the list; a slice removes the entries of the files it moves and lowers the pinned number.
```
Governed slices: S1, S2, S3, S5

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

None.

### Boundaries

```text
React pages and dialogs through useWords; GET /update/tasks; the GraphQL connections query; validation and refusal answers of the backend
```

#### Driven ports

```text
the levels read and the Terminology read (frontend); IUnitReader (backend)
```

```text
pages and dialogs -> useWords -> pure word rules in models/Levels; controllers and GraphQL adapters -> application services -> Organisation set-up unit reads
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

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.ts

Create

None.

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.test\.ts

Create

None.

Lighthouse\.Frontend\/src\/models\/Levels\/joinedWords\.ts

Create

None.

Lighthouse\.Frontend\/src\/hooks\/useWords\.ts

Create

None.

Lighthouse\.Frontend\/src\/unitWords\.enforcement\.test\.ts

Create

None.

Lighthouse\.Frontend\/src\/unitWords\.offenders\.ts

Create

None.

Lighthouse\.Frontend\/src\/tests\/unitWordsRule\.ts

Create

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryCreateModal\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySelectionContent\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySourceTab\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryModals\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/DeliveryTimelineTab\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/timeline\/deliveryTeamLanes\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/useDeliveryItemWords\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/WorkTracking\/levelReach\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySelectionTabRow\.tsx

Extend

None.

\.claude\/commands\/mutation\-testing\.md

Extend

None.

\.claude\/scripts\/check\-stryker\-frontend\-config\.py

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryCreateModal\.neverAGuess\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryCreateModal\.sourceValidation\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryDialogTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySourceTabFixture\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySourceTab\.preview\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/useDeliveryItemWords\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/unitWordsRuleForms\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/Components/DeliveryGrid/DeliveryWordsOfTheLevel.test.tsx src/tests/unitWordsRule.test.ts
pnpm --dir Lighthouse.Frontend test src/unitWords.enforcement.test.ts src/models/Levels/wordsOfLevel.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/tests\/unitWordsRule\.test\.ts

None.

None.

#### Public oracle

```text
Levels Team, Portfolio and Strategy, items of a Strategy called Goals. Open the Delivery dialog of a Strategy while its Goals cannot be loaded; open the Release tab with a Release whose Goals the Strategy does not track; open the Delivery timeline with a Team the Strategy does not list. Repeat the dialog with the Strategy level not read.
```

```text
"Couldn't load this Strategy's Goals."; "Work is tagged against this Release, but none of those Goals are tracked by this Strategy. Widen what the Strategy covers to bring them in."; "A Team from outside this Strategy"; with the level not read: "Couldn't load the items."
```

```text
Any of these says Portfolio or Feature on a Strategy, or shows an empty unit word.
```

##### Promises

P4

P1

P3

#### Prefactoring

```text
Move joinedWithAnd (LevelsBox.tsx) and joinedWithOr (levelReach.ts) into one pure list helper, models/Levels/joinedWords.ts, which both call; it makes the word rules able to list every level.
```

```text
The frozen-levels notice and the trackers-to-add sentence read as before.
```

Lighthouse\.Frontend\/src\/models\/WorkTracking\/levelReach\.test\.ts

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/models/WorkTracking/levelReach.test.ts src/pages/Settings/Organization/LevelsBox.frozenNotice.test.tsx src/pages/Settings/Organization/LevelsBox.test.tsx
```

#### Records

##### Decisions

```text
The dialog gets no level today: UpperUnitDeliveryView hands it to DeliveryModals and on to DeliveryCreateModal, which takes unit and item words from useWords (the Team word of the timeline is the unit word of level 1). No TerminologyOverride wraps the Delivery view. With a higher level not read the dialog says "Couldn't load the items.".
```

```text
The check is a Vitest test, src/unitWords.enforcement.test.ts, with the list in src/unitWords.offenders.ts. It parses each production file with parseSync from vite, so comments and identifiers are never seen. Biome GritQL (cannot report a stale entry) and a text search (cannot tell a comment or query key from a text) are rejected.
```

##### Constraints

```text
Agreed texts: dialog "Couldn't load this Strategy's Goals."; Release tab "Work is tagged against this Release, but none of those Goals are tracked by this Strategy. Widen what the Strategy covers to bring them in."; timeline "A Team from outside this Strategy".
```

```text
Check, reads: TERMINOLOGY_KEYS TEAM(S), PORTFOLIO(S), WORK_ITEM(S), FEATURE(S), also by index; getTerm("team") and its kind. Typed words: team(s) or portfolio(s), any case, in a string, template part or JSX text that holds a space; a single word only where a user reads it (JSX text, label, title, aria-label, placeholder, headerName, description, premiumExtraInfo, defaultTooltip).
```

```text
Check, not looked at: import paths, arguments of console.* and new Error(...), test files, kits, fixtures, src/tests, src/generated. Exempt entry files: models/Levels/wordsOfLevel.ts, hooks/useWords.ts, hooks/ItemSizeWord.ts, models/TerminologyKeys.ts, services/TerminologyContext.tsx, modules/flow-metrics/dashboard/WordsOfUnit.tsx.
```

```text
Check, D6 map in the test: file, exact string and reason ("Select Linear Team", "Linear Team", "Team Admin", "Portfolio Admin", the splash news line, "valuable for your team" phrases); a stale line fails. A listed file that no longer breaks a rule fails as stale; the test pins the exact number of entries; entries are files, not counts of hits; the list starts with every file that breaks a rule that day. Planted-source cases prove each rule fails and each exemption passes.
```

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
A unit or item word of level 3 or higher that is not read is absent; levels 1 and 2 always have a word.
```

Invariant

Domain

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.ts

###### Treatment

Finite

###### Cases

```text
levels unread, levels 1, 2, 3
```

```text
levels read, level renamed
```

```text
one level only
```

```text
The input is a short finite list of levels: unread or read, two lowest or higher, one or several.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

None.

##### Architectural tests

###### T1

```text
No production file reads the unit or item terms or types a unit word outside the entry point, except the files on the list, which only shrinks.
```

Lighthouse\.Frontend\/src\/unitWords\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/unitWords.enforcement.test.ts
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Frontend\/src\/models\/Levels\/freeUpdateLimit\.ts

Create

None.

Lighthouse\.Frontend\/src\/models\/Levels\/freeUpdateLimit\.test\.ts

Create

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useItemWarningTerms\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkResult\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/NoPdfDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/OwnerStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/ReportWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/reportRefusalCopy\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitOnItsLevel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ActivitySection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/UpdateSubscriptionService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/LeafUnitDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitUnavailable\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureMoveMenu\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpdateController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UpdateQueue\/IUpdateTaskNaming\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UpdateQueue\/UpdateTaskNaming\.cs

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.offenders\.ts

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/ConnectionChoiceStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLicenseRestrictions\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/refreshHistoryUnits\.ts

Extend

None.

Lighthouse\.Frontend\/src\/utils\/capitalised\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/UpdateTaskNamingTest\.cs

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/features\/FeaturesPage\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ActivitySection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.cancelAll\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/FeatureListDataGrid\/FeatureMoveMenu\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkResult\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/NoPdfDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportList\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.anyLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Portfolios/Detail/UpperUnitWordsOfTheLevel.test.tsx src/unitWords.enforcement.test.ts
dotnet test Lighthouse.Backend/Lighthouse.sln --filter "(FullyQualifiedName~UpdateTaskLevelTest|FullyQualifiedName~UpdateControllerTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateTaskLevelTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateControllerTest\.cs

None.

None.

#### Public oracle

```text
With levels Team, Portfolio and Strategy: look at the activity list with a task of a Strategy, let loading its members fail, open it as a free user, open an address of a Strategy that is not available, open the move menu of a Goal the reader cannot move, and read GET /update/tasks for a queued Strategy task.
```

```text
Activity row kind "Strategy"; "Failed to load strategy members."; "Free users cannot update strategies" with Refresh off; "This Strategy is unavailable or you no longer have access. Contact a System Admin if you need access restored."; the move refusal names the Strategy; the task answers level 3.
```

```text
A Strategy is called Portfolio, Refresh is on for a free user on level 3, or the task carries no level.
```

##### Promises

P1

P3

#### Prefactoring

```text
useLevelWords becomes useWords().unit and every caller handles no word; it makes each text about one unit able to leave the word out.
```

```text
With the levels read, every touched text reads as before.
```

Lighthouse\.Frontend\/src\/hooks\/useLevelWords\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Units/Detail/UpperUnitFeatureList.test.tsx src/modules/reports/all/BulkReportWizard.upperUnits.test.tsx
```

#### Records

##### Decisions

```text
useLevelWords is removed: useWords().unit(level) may answer no word and each of its caller files says what it shows then. This is the preparing commit, reviewed first if one review is too much.
```

```text
UpdateTaskResponse gets an additive int? Level, filled by the same unit lookup in UpdateTaskNaming (IUpdateTaskNaming). A queued or running removal still has its unit. Once the unit is gone Level is null: a Team task is level 1 by its type, any other shows no unit word.
```

```text
Moving an item: the word is that of the item's level; an item no unit holds is treated as level 2. The moved item of the upgrade keeps the word of level 2, read through the entry point. UpgradeNotesBox 'Teams and Portfolios read it as before' is about the two mapped levels and keeps the words of levels 1 and 2.
```

##### Constraints

```text
Agreed texts: activity list "Strategy"; "Failed to load strategy members."; "This Strategy is unavailable or you no longer have access. Contact a System Admin if you need access restored."; "Goal X belongs to no Strategy, so nobody can decide where it sits."
```

```text
Free limit counts per level: level 1 "Free users can only update up to 3 teams"; level 2 "Free users can only update up to 1 portfolio"; level 3 and up "Free users cannot update strategies" with the page's Refresh button off, as a pure rule on the level (DefaultFreeTierLimit.Allows: 3, 1, none). The agreed "up to 1 strategy" is not true. The same gate on create and settings save is out of scope.
```

##### Reuse

None.

##### Impact

None.

##### Agreement

GET \/update\/tasks

Lighthouse\.Frontend\/src\/services\/UpdateSubscriptionService\.ts\:252

Consumer

Migrated

```text
reads the additive level
```

GET \/update\/tasks

Lighthouse\.EndToEndTests\/perf\/helpers\/rounds\.ts\:83

Consumer

UnchangedCompatible

```text
a new field does not affect it
```

##### Not applicable

None.

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

None.

##### Refuted

None.

##### Claims

None.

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

### S3

#### Targets

Lighthouse\.Frontend\/src\/components\/App\/Header\/UpdateAllButton\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/EveryoneSignedInSection\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/OwnerStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/ReportsPage\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.offenders\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useBulkCreation\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useWords\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/useSelectionActions\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/UpdateAllButton\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.licenseCheck\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/OwnerStep\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/pickLimit\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettingsBetweenRestores\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/DemoData\/DemoDataSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsAdminOnAll\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsViewerOnAll\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Overview/TextsAboutEveryLevel.test.tsx src/unitWords.enforcement.test.ts
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Render update all, the overview without access, the access pages, the reports pages, the onboarding steps, delete all data and load demo data, once with levels Team, Portfolio and Strategy and once with the Team level alone.
```

```text
Three levels: every text lists all three in the agreed wording; one level: each names just that level.
```

```text
A text names two of three levels, a typed unit word stays, or a level that does not exist is named.
```

##### Promises

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

```text
Agreed texts: "Update All Teams, Portfolios and Strategies"; "Please obtain a premium license to update all teams, portfolios and strategies."; "You currently do not have access to any teams, portfolios or strategies. Contact a System Admin to request access."; "Everyone who can sign in, now and later, can read every Team, Portfolio and Strategy, and can vote and comment on Refinement."; "You are not Admin of any Team, Portfolio or Strategy."
```

```text
Agreed texts: onboarding step 3 "Group Teams into a Portfolio for metrics and continuous forecasting on that level."; delete all data "This will permanently delete all data including teams, portfolios, strategies, forecasts, and configuration." (rest unchanged); load demo data "Important: Loading demo data will remove all existing teams, portfolios and strategies!". While the levels are not read a list says "Update All".
```

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
The design declares no preparing commit: each file only changes its sentences.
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

None.

##### Refuted

None.

##### Claims

None.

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

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamQueryVerdict\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowBoardVerdict\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionInUsePolicy\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ReportsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RefinementSettingsValidator\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementVotesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitCollectionEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastFilterRuleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraReadException\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Validation\/ConnectionValidationResult\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/SettingsOwnerKind\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/CycleTimeDefinitionsRefusalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamQueryVerdictTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WordsOfTheLevel\/RefusalsNameNoUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.sln --filter "(FullyQualifiedName~RefusalsNameNoUnitTest|FullyQualifiedName~JiraBoardQueryAssemblyTest|FullyQualifiedName~RefinementVotesControllerTest|FullyQualifiedName~BacktestAndRealityCheckOverGraphQlTest|FullyQualifiedName~ManualAndNewItemForecastsOverGraphQlTest|FullyQualifiedName~JiraOriginalNamesRefusedListTest|FullyQualifiedName~BackgroundServices.Update.TeamUpdaterTest|FullyQualifiedName~UpperUnitUpdaterTest|FullyQualifiedName~ConnectionInUseRefusalTest|FullyQualifiedName~TeamsControllerTest|FullyQualifiedName~ReportsControllerTest|FullyQualifiedName~RefinementSettingsValidatorTest|FullyQualifiedName~ForecastFilter|FullyQualifiedName~ConnectionListAndDeletionOverGraphQlTest|FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest|FullyQualifiedName~ServiceNowTeamQueryVerdict|FullyQualifiedName~ServiceNowBoardVerdict)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionInUseRefusalTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ReportsControllerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RefinementSettingsValidatorTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastFilterRuleServiceTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionListAndDeletionOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesRefusedListTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdaterTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementVotesControllerTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/BacktestAndRealityCheckOverGraphQlTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ForecastingOverGraphQl\/ManualAndNewItemForecastsOverGraphQlTest\.cs

None.

None.

#### Public oracle

```text
Cause each refusal or result at its port: a validation that finds nothing or fails unexpectedly, deleting a connection in use, a report run over the limit, a refused refinement state, a second CSV unit without a license, a forecast with the filter, the ServiceNow verdicts.
```

```text
No text names a unit: "No items were found for this configuration.", "Validation failed due to an unexpected error.", "Cannot delete this connection because it is still in use.", "A run is too large: pick at most 50." (number from the code).
```

```text
A text a user reads still says team, portfolio or work item.
```

##### Promises

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
Backend texts get no guard: a backend string cannot be told from a developer error or a log by form; the tests of the refusals pin the wording. Start by searching the connectors and API again for unit words.
```

##### Constraints

```text
Agreed texts: "No items were found for this configuration."; "Validation failed due to an unexpected error."; "Cannot delete this connection because it is still in use."; "A run is too large: pick at most 50." (the number comes from the code).
```

```text
Wording without an agreed sketch: "'X' cannot be a refinement state: only To Do and Doing states can be chosen."; "... send an item to discussion"; "That item is not in refinement."; "Excluded 3 items via the forecast filter"; "Without a license the CSV provider allows only 1. Use the licensed version for more."; ServiceNow: "This team has not said ..." becomes "No work item types are named ..." or "No ServiceNow query is set ..."; "can no longer be turned into a team" becomes "can no longer be used"; "Portfolios are not supported for ServiceNow" becomes "ServiceNow cannot feed this level ...". The oracle fixes the exact sentences; they are listed at the hold.
```

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
The design declares no preparing commit: only strings change.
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

None.

##### Refuted

None.

##### Claims

None.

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

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/ConnectionUnitCount\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/IWorkTrackingSystemConnectionUsage\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsage\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionUsageAnswer\.cs

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/WorkTracking\/WorkTrackingSystemConnection\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/whatASaveAsks\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestion\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/unitWords\.offenders\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkTrackingSystemConnectionDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useWords\.ts

Extend

None.

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.ts

Extend

None.

ARCHITECTURE\.md

Extend

None.

docs\/product\/architecture\/brief\.md

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/auth\/rbac\/RbacSettingsPage\.ts

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/settings\/DatabaseManagement\/DatabaseManagementPage\.ts

Extend

None.

\.nwave\/examine\.json

Extend

None.

Scripts\/examine\/build\-examine\-commands

Extend

None.

Scripts\/examine\/words\-of\-levels\-screen\.mjs

Extend

None.

Scripts\/examine\/words\-of\-levels\-show\.py

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/WorkTrackingSystemConnectionUsageTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/UnitReadsByConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitRepositoryDoubles\.cs

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.draftVersion\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.signInRights\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestion\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/useConnectionSave\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/whatASaveAsks\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connections\/WriteConsentAlert\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/models\/Levels\/wordsOfLevel\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.couldNotLoad\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.list\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/useConnectionDeletion\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.guards\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestionPerLevel\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/Connection/UpdateQuestionPerLevel.test.tsx src/unitWords.enforcement.test.ts
dotnet test Lighthouse.Backend/Lighthouse.sln --filter "(FullyQualifiedName~ConnectionUsagePerLevelOverGraphQlTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/ConnectionUsagePerLevelOverGraphQlTest\.cs

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/UpdateQuestionPerLevel\.test\.tsx

None.

None.

#### Public oracle

```text
On a connection with 3 Teams, 2 Portfolios and 1 Strategy, change an Additional Field and save.
```

```text
The GraphQL connections query answers usedBy.levels with a unit count per level, and the question asks "Update 3 Teams, 2 Portfolios and 1 Strategy?", leaving out levels with 0.
```

```text
The question says 2 Portfolios while one of them is a Strategy, or names a level with 0.
```

##### Promises

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
ConnectionUsage gains levels { level unitCount } next to leafUnits and upperUnits over GraphQL only; the REST ConnectionUsageDto stays, so the CLI and MCP clients are untouched. Extend connectionFromAnswer tests and kits that write usedBy first; regenerate schema.graphql.
```

##### Constraints

```text
Agreed text: "Update 3 Teams, 2 Portfolios and 1 Strategy?" (levels with 0 are left out). While the levels are not read the title is "Update all?".
```

##### Reuse

None.

##### Impact

None.

##### Agreement

GraphQL ConnectionUsage

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts\:41

Consumer

Migrated

```text
asks for the new levels field
```

##### Not applicable

prefactoring

```text
The design declares no preparing commit; the usage answer only gains a field.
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

None.

##### Refuted

None.

##### Claims

None.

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
