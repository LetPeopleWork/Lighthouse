# Architecture brief: story\-6966\-a\-set\-up\-once\-on\-graphql

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
GraphQL adapters live in Modules/OrganisationSetup/Adapters/GraphQl on the one schema; schema types are their own types; REST keeps its guards and answers and is only marked deprecated.
```
Governed slices: S1, S2, S3, S4, S5

#### D2

```text
src/modules/organisation is used only through its index.ts; ApiServiceContext alone names its API port by file.
```
Governed slices: S1, S2, S3, S4, S5

#### D3

```text
The frontend module holds the API port, operations and mapping; shared hooks stay in src/hooks and use the port through ApiServiceContext; view types stay in src/models; components and hooks import no module.
```
Governed slices: S1, S2, S3, S4, S5

#### D4

```text
A right is asked with [NeedsRight] before anything is looked up; Premium is a refusal reason in the payload, decided in Application through Licensing's Contracts (ILicenseService); the unit-limit port IUnitAllowance is not part of this feature.
```
Governed slices: S1, S2, S3, S4, S5

#### D5

```text
Rules that REST controllers or their filters hold today move into OrganisationSetup Application with a named outcome before the GraphQL field uses them.
```
Governed slices: S1, S2, S3, S4, S5

#### D6

```text
Keys of terminology and optional features are strings; levels are numbers; closed sets are enums; an expected refusal is a payload with an enum reason and the sentence of today.
```
Governed slices: S1, S2, S3, S4, S5

#### D7

```text
The query keys of words, levels and unit lists and how long they are kept do not change.
```
Governed slices: S1, S3

#### D8

```text
Suggestions for item types and appsettings/FeatureOrdering get no GraphQL field; FeatureOrdering is only marked deprecated and feature ordering is reached as an optional feature.
```
Governed slices: S1

#### D9

```text
Screens follow usesItemTypes from the server, never the name of a tracker.
```
Governed slices: S4, S5

#### D10

```text
New names say leaf unit and non-leaf unit; nothing new is named after Team or Portfolio; no mass rename; no service or type for a single level.
```
Governed slices: S1, S2, S3, S4, S5

#### D11

```text
The schema names ...ForUpperUnits of the connection types are renamed to ...ForNonLeafUnits.
```
Governed slices: S4

#### D12

```text
Each slice marks the REST addresses it replaces deprecated and deletes a hand-written service once no caller of it is left.
```
Governed slices: S1, S2, S3, S4, S5

#### D13

```text
When the units that read an item type cannot be loaded, the remove dialog says "The <units> that read it couldn't be loaded." in the level's own word with Retry, and Remove stays disabled; a failed removal keeps "Could not save. Try again."
```
Governed slices: S4

#### D14

```text
No formal model for the calendar, words, switches, freshness, level and mapping changes: this feature adds no state, protocol, concurrency or crash window; the existing version checks and their services are reused unchanged and are covered by examples at the service boundary.
```
Governed slices: S1, S2, S3, S4, S5

#### D15

```text
Carriers: decisions and refusals are the outcome records of the OrganisationSetup Application services; effects stay in their stores and domain events; errors that are not expected go to the GraphQL errors list; no new per-process state.
```
Governed slices: S1, S2, S3, S4, S5

### Constraints

#### K1

```text
Who may ask: terminology, optionalFeatures, levels, blackoutPeriods, recurringBlackoutRules, itemTypeProposals and connectionMapping are for any signed-in user; dataFreshness, upgradeNotes, mappingReaders, mappingCopyPreview and every change need System Admin.
```
Governed slices: S1, S2, S3, S4, S5

#### K2

```text
Saving terminology, changing the calendar, renaming a level and refreshing every unit also need Premium; optional features, adding a level and mapping changes need Premium only where their service says so today.
```
Governed slices: S1, S2, S3, S4, S5

#### K3

```text
A freshness value is a whole number of at least 1 minute with no upper bound; a level name needs all four words non-blank with no length bound established; terminology values, item types and blackout descriptions have no bound established here and GraphQL adds none.
```
Governed slices: S1, S2, S3, S4, S5

#### K4

```text
Every refusal sentence of today is kept word for word; a refused change stores nothing.
```
Governed slices: S1, S2, S3, S4, S5

#### K5

```text
Every test must be able to fail for a real defect; new tests start no web host and no container; no test starts a tracker call.
```
Governed slices: S1, S2, S3, S4, S5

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
POST /api/graphql, and the screens that call it through the organisation module
```

#### Driven ports

```text
OrganisationSetup stores
```

```text
Licensing Contracts ILicenseService
```

```text
GraphQl adapter -> OrganisationSetup Application -> Domain and Contracts; module operations -> askGraphQl; screens and hooks -> ApiServiceContext port -> module
```

#### Failures

##### B1

```text
A caller lacks the right
```

Refusal

```text
GraphQL error not allowed, before anything is looked up
```

##### B2

```text
Premium is missing for a change that needs it
```

Refusal

```text
Payload refusal with reason NOT_PREMIUM and nothing stored
```

##### B3

```text
Someone else changed a mapping or the levels in between
```

Refusal

```text
Payload refusal with the changed-meanwhile reason and sentence
```

##### B4

```text
A read cannot be answered
```

Retry

```text
The screen's could-not-load look with Retry, or built-in words
```

### Observations

```text
The payload of a GraphQL query or mutation: values, or a refusal with reason and sentence
```

GraphQLAnswer

```text
Which store method ran, and the order of writes
```

```text
What a screen shows after reading or changing through the module
```

RenderedScreen

```text
How long the answer was cached beyond the existing query keys
```

```text
The committed OpenAPI document and REST answers
```

RestAnswer

```text
Which class inside the module produced the answer
```

### Equality

GraphQLAnswer

```text
A GraphQL read equals the REST answer for the same data and caller in every field the app shows; a change equals the REST change in what is stored afterwards and in the refusal sentence.
```

### Constructors

DataFreshness\.Create

Create\(int maxAgeMinutes\) \-\> FreshnessCreation \(Created \| refused below one minute\)

SetUpRefusal

\(SetUpRefusalReason reason\, string sentence\) \-\> SetUpRefusal\; a payload holds a value or a refusal\, never both

### Laws

None.

### Refuted

```text
The services of this part hold every rule, so GraphQL needs only adapters
```

```text
Premium, level selection and missing-connection judgements sit in REST controllers and filter attributes, which do not run for GraphQL
```

```text
POST optionalfeatures/{key} of a premium switch without Premium is refused in OptionalFeaturesController, not in any service; DELETE levels/{n} of a level below the top is refused in LevelsController
```

### Claims

#### C1

```text
No change over GraphQL happens without the right and, where required, Premium
```

```text
An unlicensed or unauthorised caller changes organisation set-up
```

OrganisationSetup GraphQl adapter and Application

```text
A GraphQL mutation by a signed-in caller
```

NeedsRight plus the Application outcome

Mutation fields

```text
Access error or refusal payload and unchanged read
```

```text
REST keeps its own attribute guards; a caller of a service outside the two adapters is not guarded
```

### States

Admitted

```text
A signed-in user reads words, switches, calendar, levels and a connection's mapping
```

None.

Admitted

```text
A System Admin with Premium changes words, calendar and level names
```

None.

Excluded

```text
A payload with both a value and a refusal
```

SetUpRefusal and the payload types

Excluded

```text
A stored change after a refusal
```

OrganisationSetup Application services

Unknown

```text
A field an open browser tab asks for after an update renamed it; the tab shows its failure look until reloaded
```

ADR\-301

### Models

None.

### Closure

```text
part A over GraphQL
```

Safety

Pass

DesignedNotBuilt

```text
Rights are asked by the schema's access check and refusals are decided before any store write in the reused services
```

##### Evidence

None.

```text
part A over GraphQL
```

Inhabitation

Pass

DesignedNotBuilt

```text
Each value is built by the existing services from stored data
```

##### Evidence

None.

```text
part A over GraphQL
```

PublicReachability

Pass

DesignedNotBuilt

```text
Each slice names its field on /api/graphql and the screen that calls it
```

##### Evidence

None.

```text
part A over GraphQL
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: each request is one bounded synchronous call; refresh of every unit keeps the existing queue
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
The license lapses between reading a page and saving
```

```text
Stored data
```

```text
A NOT_PREMIUM refusal
```

```text
A silent success
```

```text
The page shows the sentence
```

OrganisationSetup Application

#### Y2

Stressor

```text
A read fails or is slow (negates: the server answers)
```

```text
Built-in words and the existing loading looks
```

```text
A could-not-load message with Retry
```

```text
An empty area or a stale value shown as current; Remove enabled without the readers
```

```text
The user retries
```

organisation module and screens

#### Y3

Bypass

```text
A direct REST call or script (negates: only the app changes set-up)
```

```text
Today's REST guards and answers
```

```text
Deprecated addresses still answer
```

```text
A REST rule weakened by the move
```

```text
REST goes with #7007
```

API controllers

#### Y4

SinglePointOfFailure

```text
The one GraphQL endpoint (negates: each area fails alone)
```

```text
Built-in words on every page
```

```text
Every moved screen shows its failure look together
```

```text
A blank application
```

```text
Reload; the previous release is the rollback
```

Lighthouse\.Backend

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/TerminologyFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/OptionalFeatureFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/DataFreshnessFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/RefreshEveryUnitField\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/OptionalFeatureSwitching\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/FreshnessSaveOutcome\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/words\/terminologyOperations\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/switches\/optionalFeatureOperations\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/freshness\/dataFreshnessOperations\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/refresh\/refreshEveryUnitOperation\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyUpdateOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/ILevelFreshnessSettings\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/TerminologyService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.reportsNav\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.moveGate\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.ownersStatus\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.loading\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportsPrintPage\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.involvedTeams\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.behaviourSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/UsageDataTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/FieldTipsTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TerminologyControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OptionalFeaturesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnSpecifications\.cs

Extend

None.

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/WordsSwitchesAndFreshnessOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WordsSwitchesAndFreshnessOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/organisation/wordsSwitchesAndFreshness.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/organisation\/wordsSwitchesAndFreshness\.test\.ts

None.

None.

#### Public oracle

```text
Query terminology, optionalFeatures, dataFreshness and send saveTerminology, setOptionalFeature, setDataFreshness, refreshEveryUnit on /api/graphql as a viewer, a System Admin with and without Premium; open the pages that show or set these
```

```text
Reads equal what REST answers; a System Admin's change is stored and visible; saveTerminology and refreshEveryUnit without Premium answer NOT_PREMIUM and change nothing; a premium switch without Premium is refused; a freshness below 1 or for a missing level is refused with the sentence of today; pages show built-in words when the read fails; the replaced REST addresses are deprecated and answer as before
```

```text
A viewer changes something, a change without Premium is stored, a word or switch differs from REST, a page shows a key or blank instead of the built-in word, or a replaced address is not marked deprecated
```

##### Promises

P1

P2

P4

P9

#### Prefactoring

```text
Move the premium-and-apply decision of an optional feature out of OptionalFeaturesController into OptionalFeatureSwitching, and give the freshness save a named outcome; follow-up: the GraphQL fields call the same code
```

```text
REST statuses, bodies, sentences and the applier each switch runs
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesScenarios\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~Slice02OneListOfSwitches&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TerminologyFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/TerminologyFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

OptionalFeatureFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/OptionalFeatureFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

DataFreshnessFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/DataFreshnessFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

RefreshEveryUnitField

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/RefreshEveryUnitField\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

SetUpRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

SetUpRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

OptionalFeatureSwitching

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/OptionalFeatureSwitching\.cs\:1

CreateNew

```text
Names what only a controller or filter decides today
```

FreshnessSaveOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/FreshnessSaveOutcome\.cs\:1

CreateNew

```text
Names what only a controller or filter decides today
```

index

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationApi

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

terminologyOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/words\/terminologyOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

optionalFeatureOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/switches\/optionalFeatureOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

dataFreshnessOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/freshness\/dataFreshnessOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

refreshEveryUnitOperation

Lighthouse\.Frontend\/src\/modules\/organisation\/refresh\/refreshEveryUnitOperation\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

ITerminologyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

TerminologyService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

TerminologyUpdateOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyUpdateOutcome\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

ILevelFreshnessSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/ILevelFreshnessSettings\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

LevelFreshnessService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

IUnitSettings

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

UnitSettingsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

TerminologyController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

OptionalFeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

AppSettingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

TerminologyContext

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

TerminologyConfiguration

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useBehaviourSettings

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useFeatureOrdering

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useUpdateAll

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

RefreshSettingUpdater

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

TerminologyService

Lighthouse\.Frontend\/src\/services\/Api\/TerminologyService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

OptionalFeatureService

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

SettingsService

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.reportsNav\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

GeneralSettingsComponent

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ModifyConnectionSettings

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateLeafUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateUpperUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:206

Extend

```text
Existing test or test support that follows the changed seam
```

UnitSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UnitSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

WorkItemTypesComponent

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TerminologyConfiguration

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TheLists

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx\:115

Extend

```text
Existing test or test support that follows the changed seam
```

useBehaviourSettings

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useFeatureOrdering

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.moveGate\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useFeatureOrdering

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useLevelItemWords

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useScopedAccess

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useUpdateAll

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BulkReportWizard

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.ownersStatus\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

When

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx\:113

Extend

```text
Existing test or test support that follows the changed seam
```

What

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.loading\.test\.tsx\:31

Extend

```text
Existing test or test support that follows the changed seam
```

The

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx\:84

Extend

```text
Existing test or test support that follows the changed seam
```

the

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportsPrintPage\.test\.tsx\:100

Extend

```text
Existing test or test support that follows the changed seam
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PbcOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PercentilesOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

WithinSleOverTimeWidget

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

the

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx\:315

Extend

```text
Existing test or test support that follows the changed seam
```

team

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx\:66

Extend

```text
Existing test or test support that follows the changed seam
```

the

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx\:163

Extend

```text
Existing test or test support that follows the changed seam
```

EditConnection

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Instance

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:187

Extend

```text
Existing test or test support that follows the changed seam
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Update

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx\:150

Extend

```text
Existing test or test support that follows the changed seam
```

Visit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx\:119

Extend

```text
Existing test or test support that follows the changed seam
```

PortfolioDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.involvedTeams\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PortfolioDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpperUnitDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpperUnitDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PageVisit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx\:147

Extend

```text
Existing test or test support that follows the changed seam
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Access

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx\:72

Extend

```text
Existing test or test support that follows the changed seam
```

Organization

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:223

Extend

```text
Existing test or test support that follows the changed seam
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Structure

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:139

Extend

```text
Existing test or test support that follows the changed seam
```

RefreshAndOrderingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.behaviourSettings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshAndOrderingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshAndOrderingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Renaming

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:240

Extend

```text
Existing test or test support that follows the changed seam
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Structure

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:279

Extend

```text
Existing test or test support that follows the changed seam
```

Instance

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:62

Extend

```text
Existing test or test support that follows the changed seam
```

useTopLevelChanges

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshSettingUpdater

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshSettingUpdater

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BlackoutSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Access

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx\:59

Extend

```text
Existing test or test support that follows the changed seam
```

UsageDataTab

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/UsageDataTab\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TeamMetricsView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

EditTeam

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpperUnitFeatureList

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

where

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx\:119

Extend

```text
Existing test or test support that follows the changed seam
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OptionalFeatureService

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

SettingsService

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Level

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:110

Extend

```text
Existing test or test support that follows the changed seam
```

TerminologyContext

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Owner

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:64

Extend

```text
Existing test or test support that follows the changed seam
```

RenderedFeatureList

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx\:199

Extend

```text
Existing test or test support that follows the changed seam
```

DEPENDENCY\_FIELD\_DOCS

Lighthouse\.Frontend\/src\/tests\/FieldTipsTestKit\.tsx\:21

Extend

```text
Existing test or test support that follows the changed seam
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:83

Extend

```text
Existing test or test support that follows the changed seam
```

ExportScene

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:261

Extend

```text
Existing test or test support that follows the changed seam
```

TerminologyControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TerminologyControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OptionalFeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OptionalFeaturesControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

AppSettingsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

AppSettingsControllerDataFreshnessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TerminologyServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelFreshnessServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessServiceTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UnitSettingsServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsServiceTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OneFreshnessValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice02OneListOfSwitchesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesScenarios\.cs\:13

Extend

```text
Existing owner that follows the change
```

Slice02OneListOfSwitchesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesSpecifications\.cs\:17

Extend

```text
Existing owner that follows the change
```

the

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnScenarios\.cs\:9

Extend

```text
Existing owner that follows the change
```

Story6084HistoryFillAlwaysOnTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnSpecifications\.cs\:19

Extend

```text
Existing owner that follows the change
```

RefreshAndOrderingPage

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts\:1

Extend

```text
Waits for the GraphQL call instead of the REST address
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Written from the code with the new fields
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/TerminologyFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/OptionalFeatureFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/DataFreshnessFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/RefreshEveryUnitField\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/OptionalFeatures\/OptionalFeatureSwitching\.cs\:1

Changed

```text
Names what only a controller or filter decides today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/FreshnessSaveOutcome\.cs\:1

Changed

```text
Names what only a controller or filter decides today
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/words\/terminologyOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/switches\/optionalFeatureOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/freshness\/dataFreshnessOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/refresh\/refreshEveryUnitOperation\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/ITerminologyService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/TerminologyUpdateOutcome\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/ILevelFreshnessSettings\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/IUnitSettings\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TerminologyController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OptionalFeaturesController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/AppSettingsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/TerminologyService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.reportsNav\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/BaseSettings\/GeneralSettingsComponent\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ModifyConnectionSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/TerminologyConfiguration\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/unitListsOwnChanges\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useBehaviourSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.moveGate\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useFeatureOrdering\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/BulkReportWizard\.ownersStatus\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportView\.exportPdf\.failures\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.loading\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportPrintPage\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/ReportsPrintPage\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PbcOverTimeWidget\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/PercentilesOverTimeWidget\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.filledIn\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/EditConnection\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.involvedTeams\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.settingsTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.deleteFailure\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.behaviourSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.values\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/LicenseTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/UsageDataTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Detail\/UpperUnitFeatureList\.datesAndProgress\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitSaveAddresses\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/OptionalFeatureService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/SettingsService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/TerminologyContext\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/FieldTipsTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TerminologyControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OptionalFeaturesControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/AppSettingsControllerDataFreshnessTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/TerminologyServiceTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Structure\/LevelFreshnessServiceTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Units\/UnitSettingsServiceTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Slice02OneListOfSwitchesSpecifications\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnSpecifications\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

e2e\-page\-object

Lighthouse\.EndToEndTests\/tests\/models\/settings\/Organization\/RefreshAndOrderingPage\.ts\:1

Migrated

```text
Waits for the GraphQL call instead of the REST address
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
Written from the code with the new fields
```

api\-document

Lighthouse\.Backend\/openapi\/v1\.json\:1

UnchangedCompatible

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
The schema gains this slice's fields
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Consumer

Migrated

```text
The app reads the fields through the module's port
```

REST of this slice

Lighthouse\.Backend\/openapi\/v1\.json

Producer

UnchangedCompatible

```text
Same answers, marked deprecated
```

REST of this slice

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/levels\.ts

Consumer

UnchangedCompatible

```text
E2E set-up, scripts and the clients keep calling REST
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

###### T13

```text
Existing law: code outside a frontend module imports only its index.ts, and components and hooks import no module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts
```

###### T14

```text
Existing law: OrganisationSetup keeps its module boundaries
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T15

```text
The committed schema is the one the code builds, says how every field checks access and names no Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The committed file equals the built schema byte for byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/BlackoutCalendarFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/CalendarWriteOutcome\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/calendar\/blackoutCalendarOperations\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IBlackoutPeriodService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RecurringBlackoutRulesController\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/chartWidgets\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/RecurringBlackoutRuleService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RecurringBlackoutRulesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutPeriodsControllerAuthorizationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesAuthorizationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/BlackoutCalendarOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~BlackoutCalendarOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/organisation/blackoutCalendar.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/organisation\/blackoutCalendar\.test\.ts

None.

None.

#### Public oracle

```text
Query blackoutPeriods and recurringBlackoutRules and send their create, edit and delete mutations on /api/graphql as a viewer and as a System Admin with and without Premium; change them in Settings and look at a chart that shows blackout days
```

```text
Every signed-in user reads both; a change with right and Premium is stored, raises the same reaction as over REST and shows on the chart; a refusal names the missing right or Premium or today's sentence for an invalid range or recurrence and stores nothing; the replaced REST addresses are deprecated
```

```text
A change without right or Premium is stored, an invalid range is accepted or refused with other words, a chart keeps the old days, or a REST address answers differently
```

##### Promises

P2

P3

P9

#### Prefactoring

```text
Give the calendar services a named outcome in place of exceptions; follow-up: the GraphQL mutations answer refusals from it
```

```text
REST statuses, bodies, sentences and the raised blackout events
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~RecurringBlackoutRulesLifecycleIntegrationTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

BlackoutCalendarFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/BlackoutCalendarFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

CalendarWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/CalendarWriteOutcome\.cs\:1

CreateNew

```text
Names what only a controller or filter decides today
```

blackoutCalendarOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/calendar\/blackoutCalendarOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

SetUpRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

SetUpRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

IBlackoutPeriodService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IBlackoutPeriodService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

BlackoutPeriodService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

IRecurringBlackoutRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

RecurringBlackoutRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

BlackoutPeriodsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

RecurringBlackoutRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RecurringBlackoutRulesController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

index

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

OrganisationApi

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

BlackoutSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useCycleTimeScatterplot

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

chartWidgets

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/chartWidgets\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

KeptReads

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

blackoutPeriodsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

BlackoutPeriodService

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

RecurringBlackoutRuleService

Lighthouse\.Frontend\/src\/services\/Api\/RecurringBlackoutRuleService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

The

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts\:144

Extend

```text
Existing test or test support that follows the changed seam
```

blackoutPeriodsRead

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BaseMetricsView

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Cycle

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx\:453

Extend

```text
Existing test or test support that follows the changed seam
```

Process

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx\:566

Extend

```text
Existing test or test support that follows the changed seam
```

Throughput

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx\:252

Extend

```text
Existing test or test support that follows the changed seam
```

Work

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx\:233

Extend

```text
Existing test or test support that follows the changed seam
```

the

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx\:315

Extend

```text
Existing test or test support that follows the changed seam
```

team

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx\:66

Extend

```text
Existing test or test support that follows the changed seam
```

the

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx\:163

Extend

```text
Existing test or test support that follows the changed seam
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Organization

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:223

Extend

```text
Existing test or test support that follows the changed seam
```

RefreshAndOrderingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshAndOrderingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Instance

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:62

Extend

```text
Existing test or test support that follows the changed seam
```

BlackoutSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TeamMetricsView

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BlackoutPeriodService

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:83

Extend

```text
Existing test or test support that follows the changed seam
```

BlackoutPeriodsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RecurringBlackoutRulesControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BlackoutPeriodServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BlackoutPeriodsControllerAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutPeriodsControllerAuthorizationTests\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesAuthorizationTests\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesLifecycleIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RecurringBlackoutRulesTestBase

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Written from the code with the new fields
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/BlackoutCalendarFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/CalendarWriteOutcome\.cs\:1

Changed

```text
Names what only a controller or filter decides today
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/calendar\/blackoutCalendarOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IBlackoutPeriodService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/IRecurringBlackoutRuleService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/BlackoutPeriodsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RecurringBlackoutRulesController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeScatterplot\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/chartWidgets\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/dashboard\/KeptReads\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/RecurringBlackoutRuleService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/charts\/cycleTimes\/useCycleTimeCharts\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/flow\-metrics\/reads\/blackoutPeriodsRead\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.loading\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/BaseMetricsView\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabCycleTimes\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabProcessBehaviour\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabThroughput\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/MetricsTabWorkInProgress\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleOverTimeWidget\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.loading\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Common\/MetricsView\/WithinSleWidget\.verdicts\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageData\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RefreshAndOrderingTab\.usageDataHandIn\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/organizationTabs\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/System\/BlackoutSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamMetricsView\.hiddenFeatures\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/BlackoutPeriodService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlackoutPeriodsControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RecurringBlackoutRulesControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/BlackoutPeriodServiceTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/RecurringBlackoutRuleServiceTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutPeriodsControllerAuthorizationTests\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesAuthorizationTests\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesLifecycleIntegrationTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
Written from the code with the new fields
```

api\-document

Lighthouse\.Backend\/openapi\/v1\.json\:1

UnchangedCompatible

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
The schema gains this slice's fields
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Consumer

Migrated

```text
The app reads the fields through the module's port
```

REST of this slice

Lighthouse\.Backend\/openapi\/v1\.json

Producer

UnchangedCompatible

```text
Same answers, marked deprecated
```

REST of this slice

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/levels\.ts

Consumer

UnchangedCompatible

```text
E2E set-up, scripts and the clients keep calling REST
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

###### T1

```text
Existing law: code outside a frontend module imports only its index.ts, and components and hooks import no module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts
```

###### T2

```text
Existing law: OrganisationSetup keeps its module boundaries
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T3

```text
The committed schema is the one the code builds, says how every field checks access and names no Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The committed file equals the built schema byte for byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/LevelFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UpgradeNoteFields\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/levelOperations\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/upgradeNoteOperations\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelsMappedOn\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx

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

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.connectionsByPlace\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/CannotForecastTooltip\.levels\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/all\/NoPdfDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Features\/FeaturesView\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.beyondTheHorizon\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.likelihoodCopy\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.metrics\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.overdue\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.publishRefused\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.sourceUnavailable\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/CreateApiKeyDialogScopeOptions\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx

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

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.findings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/LevelsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~LevelsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/organisation/levelsAndUpgradeNotes.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/organisation\/levelsAndUpgradeNotes\.test\.ts

None.

None.

#### Public oracle

```text
Query levels and upgradeNotes and send addLevel, renameLevel, removeLevel, dismissUpgradeNote on /api/graphql for an organisation with two and with three levels, with and without Premium; open pages that name levels
```

```text
Only the top level is removed and only when empty, the leaf level never; a third level needs Premium; a rename needs Premium and all four words; a change made meanwhile is refused; every refusal has today's sentence and stores nothing; pages name levels from the GraphQL read under the same query key; the replaced REST addresses are deprecated
```

```text
A level below the top or with units is removed, a third level appears without Premium, a page names a level differently than REST, or notes reappear after dismissal
```

##### Promises

P2

P5

P9

#### Prefactoring

```text
Move the judgement which level may be removed or added out of LevelsController into LevelAdministrationService; follow-up: removeLevel names a level over GraphQL and gets the same refusals
```

```text
REST statuses, codes and sentences of adding and removing a level
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~RemoveLevelAboveTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

LevelFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/LevelFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

UpgradeNoteFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UpgradeNoteFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

levelOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/levelOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

upgradeNoteOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/upgradeNoteOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

SetUpRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

SetUpRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ILevelAdministration

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

LevelAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

LevelWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

LevelsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

index

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

OrganisationApi

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useLevels

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useLevelsMappedOn

Lighthouse\.Frontend\/src\/hooks\/useLevelsMappedOn\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useTopLevelChanges

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Header

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ActivitySection

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ActivitySection\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TaskManagerIcon

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.cancelAll\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TaskManagerIcon

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateUpperUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.connectionsByPlace\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx\:226

Extend

```text
Existing test or test support that follows the changed seam
```

CannotForecastTooltip

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/CannotForecastTooltip\.levels\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:206

Extend

```text
Existing test or test support that follows the changed seam
```

ModifyUpperUnitSettings

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UnitSizeNote

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

WorkItemTypesComponent

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useLevelItemWords

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useScopedAccess

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useUpdateAll

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

where

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts\:67

Extend

```text
Existing test or test support that follows the changed seam
```

NoPdfDialog

Lighthouse\.Frontend\/src\/modules\/reports\/all\/NoPdfDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ReportsTab

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

reportPrintRoutes

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx\:145

Extend

```text
Existing test or test support that follows the changed seam
```

the

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx\:218

Extend

```text
Existing test or test support that follows the changed seam
```

Instance

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:187

Extend

```text
Existing test or test support that follows the changed seam
```

FeaturesView

Lighthouse\.Frontend\/src\/pages\/Features\/FeaturesView\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

OverviewDashboard

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Update

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx\:150

Extend

```text
Existing test or test support that follows the changed seam
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.beyondTheHorizon\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.likelihoodCopy\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.metrics\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.overdue\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.publishRefused\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.sourceUnavailable\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

DeliverySection

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Visit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx\:119

Extend

```text
Existing test or test support that follows the changed seam
```

PortfolioDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx\:144

Extend

```text
Existing test or test support that follows the changed seam
```

PortfolioMetricsView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpperUnitDeliveryView

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpperUnitDetail

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

PageVisit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx\:147

Extend

```text
Existing test or test support that follows the changed seam
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

EditUpperUnit

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

SetUp

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx\:34

Extend

```text
Existing test or test support that follows the changed seam
```

ScopeOptionsSetUp

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/CreateApiKeyDialogScopeOptions\.test\.tsx\:30

Extend

```text
Existing test or test support that follows the changed seam
```

ROADMAP\_PORTFOLIO\_ID

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx\:14

Extend

```text
Existing test or test support that follows the changed seam
```

Additional

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx\:207

Extend

```text
Existing test or test support that follows the changed seam
```

ConnectionMappingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Organization

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:223

Extend

```text
Existing test or test support that follows the changed seam
```

Write

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx\:373

Extend

```text
Existing test or test support that follows the changed seam
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Structure

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:139

Extend

```text
Existing test or test support that follows the changed seam
```

Renaming

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:240

Extend

```text
Existing test or test support that follows the changed seam
```

UpgradeNotesBox

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Structure

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:279

Extend

```text
Existing test or test support that follows the changed seam
```

useTopLevelChanges

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Settings

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsAdminOnAll\.test\.tsx\:139

Extend

```text
Existing test or test support that follows the changed seam
```

Settings

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx\:114

Extend

```text
Existing test or test support that follows the changed seam
```

Settings

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsViewerOnAll\.test\.tsx\:149

Extend

```text
Existing test or test support that follows the changed seam
```

RefreshSettingUpdater

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshHistorySection

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.findings\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshHistorySection

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RefreshHistorySection

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx\:120

Extend

```text
Existing test or test support that follows the changed seam
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelService

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Level

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:110

Extend

```text
Existing test or test support that follows the changed seam
```

Owner

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:64

Extend

```text
Existing test or test support that follows the changed seam
```

RenderedFeatureList

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx\:199

Extend

```text
Existing test or test support that follows the changed seam
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:83

Extend

```text
Existing test or test support that follows the changed seam
```

ExportScene

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:261

Extend

```text
Existing test or test support that follows the changed seam
```

Section

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx\:45

Extend

```text
Existing test or test support that follows the changed seam
```

LIGHTSPEED

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx\:49

Extend

```text
Existing test or test support that follows the changed seam
```

LevelsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsControllerLevelAboveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsControllerAddAnywhereTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UpgradeNotesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelsShownTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Written from the code with the new fields
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/LevelFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/UpgradeNoteFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/levelOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/levels\/upgradeNoteOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/ILevelAdministration\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelAdministrationService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Structure\/LevelWriteOutcome\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LevelsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useLevels\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useLevelsMappedOn\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.featuresNav\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/Header\.teamsOnlyNav\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManager\/ActivitySection\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.cancelAll\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/App\/Header\/TaskManagerIcon\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.connectionsByPlace\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Forecasts\/CannotForecastTooltip\.levels\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/OnboardingStepper\/OnboardingStepper\.levels\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyUpperUnitSettings\.sizeNote\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/UnitSizeNote\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useLevelItemWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useScopedAccess\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useUpdateAll\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/levelNumberPlaces\.enforcement\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/all\/NoPdfDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/ReportsTab\.access\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/print\/reportPrintRoutes\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/reportItemWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/reports\/unit\/wizard\/thenAndNow\/ThenAndNowSectionsWithoutCheckboxes\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Features\/FeaturesView\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.addUnit\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.everyLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/OverviewDashboard\.levels\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Overview\/TextsAboutEveryLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.beyondTheHorizon\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.likelihoodCopy\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.metrics\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.overdue\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.publishRefused\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.sourceUnavailable\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliverySection\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/Components\/DeliveryGrid\/DeliveryWordsOfTheLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetail\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioDetailAccessTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/PortfolioMetricsView\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDeliveryView\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitDetail\.itemsWord\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Detail\/UpperUnitWordsOfTheLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.connectionsByPlace\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/ApiKeyScopeTargets\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/CreateApiKeyDialogScopeOptions\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/ApiKeys\/F\_FE\_1\_CreateApiKeyDialogScope\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.addOnTop\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.frozenNotice\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.mappedOn\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.removeLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelsBox\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RenameLevelDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.dismissal\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/UpgradeNotesBox\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/useTopLevelChanges\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsAdminOnAll\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEveryoneSignedIn\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsViewerOnAll\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Refresh\/RefreshSettingUpdater\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.findings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.levelNames\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/SystemInfo\/RefreshHistorySection\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Teams\/Detail\/TeamDetailAccessTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/LevelService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/BulkReportsTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/FeatureListTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/ReportPrintTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/ReportSectionsTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/ReportsTestKit\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerLevelAboveTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/LevelsControllerAddAnywhereTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
Written from the code with the new fields
```

api\-document

Lighthouse\.Backend\/openapi\/v1\.json\:1

UnchangedCompatible

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
The schema gains this slice's fields
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Consumer

Migrated

```text
The app reads the fields through the module's port
```

REST of this slice

Lighthouse\.Backend\/openapi\/v1\.json

Producer

UnchangedCompatible

```text
Same answers, marked deprecated
```

REST of this slice

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/levels\.ts

Consumer

UnchangedCompatible

```text
E2E set-up, scripts and the clients keep calling REST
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

###### T4

```text
Existing law: code outside a frontend module imports only its index.ts, and components and hooks import no module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts
```

###### T5

```text
Existing law: OrganisationSetup keeps its module boundaries
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T6

```text
The committed schema is the one the code builds, says how every field checks access and names no Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The committed file equals the built schema byte for byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingFields\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingChangeFields\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/connectionMappingOperations\.ts

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/levelDefaultsOperations\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts

Extend

None.

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.licenseCheck\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.licenseCheck\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx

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

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.levelAddedLater\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.directionTips\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice01JiraDependenciesFromANamedLinkScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice05aTeamsParentOverrideDefaultScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice08PortfoliosParentOverrideDefaultScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice10PortfoliosSizeEstimateFieldDefaultScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice11PortfoliosFeatureOwnerFieldDefaultScenarios\.cs

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/ItemTypesAndLevelDefaultsOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~ItemTypesAndLevelDefaultsOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/organisation/itemTypesAndDefaults.test.ts src/pages/Settings/Organization/RemoveItemTypeDialog.couldNotLoad.test.tsx
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/organisation\/itemTypesAndDefaults\.test\.ts

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.couldNotLoad\.test\.tsx

None.

None.

#### Public oracle

```text
Query connectionMapping, itemTypeProposals, mappingReaders and send setStartingTypes, addItemType, removeItemType, saveLevelDefaults on /api/graphql; use the mapping settings and the create-connection step, once with the readers read failing, and once with a tracker without item types (usesItemTypes false)
```

```text
The mapping reads as over REST for every signed-in user; only a System Admin changes it; a stale version or differing confirmed units is refused; defaults are stored as a whole or not at all with every reason listed; the failed readers read shows "The <units> that read it couldn't be loaded." with Retry and Remove disabled; a failed removal shows "Could not save. Try again."; item type steps follow usesItemTypes; the replaced REST addresses are deprecated
```

```text
A stale change is accepted, part of a refused set of defaults is stored, only the first reason is named, Remove is enabled without the readers, the failed read says could not save, or a screen decides by tracker name
```

##### Promises

P6

P7

P9

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ConnectionMappingFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

ConnectionMappingChangeFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingChangeFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

connectionMappingOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/connectionMappingOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

levelDefaultsOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/levelDefaultsOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

SetUpRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

SetUpRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ConnectionDefault

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

ConnectionDefaultsAnswer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

index

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

OrganisationApi

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

useConnectionMapping

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

ItemTypesPerLevelStep

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

ConnectionMappingPanel

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

RemoveItemTypeDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

connectionChoicesQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

connectionsQuery

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateConnectionWizard

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateLeafUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.licenseCheck\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateLeafUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateUpperUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.licenseCheck\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

CreateUpperUnitWizard

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

The

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx\:226

Extend

```text
Existing test or test support that follows the changed seam
```

when

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx\:461

Extend

```text
Existing test or test support that follows the changed seam
```

WorkItemTypesComponent

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

useConnectionMapping

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

BoardsAndChoicesPort

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts\:37

Extend

```text
Existing test or test support that follows the changed seam
```

The

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts\:85

Extend

```text
Existing test or test support that follows the changed seam
```

FieldsAndMappingsPort

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts\:54

Extend

```text
Existing test or test support that follows the changed seam
```

connectionFromAnswer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Instance

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:187

Extend

```text
Existing test or test support that follows the changed seam
```

server

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx\:15

Extend

```text
Existing test or test support that follows the changed seam
```

ConnectionsSettings

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Access

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx\:72

Extend

```text
Existing test or test support that follows the changed seam
```

Additional

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx\:207

Extend

```text
Existing test or test support that follows the changed seam
```

ConnectionMappingLevels

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.levelAddedLater\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ConnectionMappingTab

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Organization

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:223

Extend

```text
Existing test or test support that follows the changed seam
```

Write

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx\:373

Extend

```text
Existing test or test support that follows the changed seam
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.directionTips\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

LevelDefaultsBlock

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

RemoveItemTypeDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

UnitCreate

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Level

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:110

Extend

```text
Existing test or test support that follows the changed seam
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:83

Extend

```text
Existing test or test support that follows the changed seam
```

BoardsAndConnectionChoicesOverGraphQlTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ConnectionMappingEditTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

ConnectionsFillOnlyTheirLevelsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

TestHostUseGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice01JiraDependenciesFromANamedLinkScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice01JiraDependenciesFromANamedLinkScenarios\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice05aTeamsParentOverrideDefaultScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice05aTeamsParentOverrideDefaultScenarios\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice08PortfoliosParentOverrideDefaultScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice08PortfoliosParentOverrideDefaultScenarios\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice10PortfoliosSizeEstimateFieldDefaultScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice10PortfoliosSizeEstimateFieldDefaultScenarios\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Slice11PortfoliosFeatureOwnerFieldDefaultScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice11PortfoliosFeatureOwnerFieldDefaultScenarios\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Written from the code with the new fields
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionMappingChangeFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/connectionMappingOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/levelDefaultsOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefault\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/ConnectionDefaultsAnswer\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/ItemTypesPerLevelStep\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingPanel\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionChoicesQuery\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.itemTypesStep\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/Connection\/CreateConnectionWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.licenseCheck\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateLeafUnitWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.licenseCheck\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateUpperUnitWizard\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizard\.levelWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/components\/Common\/WorkItemTypes\/WorkItemTypesComponent\.mapping\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/hooks\/useConnectionMapping\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/boardsAndChoices\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/connectionList\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/fieldsAndMappings\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionFromAnswer\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/connectionEntryPoints\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Connections\/Edit\/kanbanAsCodeConnection\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.inUse\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Connections\/ConnectionsSettings\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionAdditionalFields\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingLevels\.levelAddedLater\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.states\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionMappingTab\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/ConnectionWriteBack\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.directionTips\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.editing\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/LevelDefaultsBlock\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/RemoveItemTypeDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Units\/Edit\/UnitCreate\.upperLevel\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionsOverGraphQl\/BoardsAndConnectionChoicesOverGraphQlTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice01JiraDependenciesFromANamedLinkScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice05aTeamsParentOverrideDefaultScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice08PortfoliosParentOverrideDefaultScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice10PortfoliosSizeEstimateFieldDefaultScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice11PortfoliosFeatureOwnerFieldDefaultScenarios\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
Written from the code with the new fields
```

api\-document

Lighthouse\.Backend\/openapi\/v1\.json\:1

UnchangedCompatible

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
The schema gains this slice's fields
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Consumer

Migrated

```text
The app reads the fields through the module's port
```

REST of this slice

Lighthouse\.Backend\/openapi\/v1\.json

Producer

UnchangedCompatible

```text
Same answers, marked deprecated
```

REST of this slice

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/levels\.ts

Consumer

UnchangedCompatible

```text
E2E set-up, scripts and the clients keep calling REST
```

Connection default field names

Lighthouse\.Frontend\/src\/modules\/connections\/reads\/connectionsQuery\.ts

Consumer

Migrated

```text
Renamed to NonLeafUnits in the same change
```

##### Not applicable

prefactoring

```text
The level-defaults and mapping services already name every outcome; each touched file holds one type or is deleted, so nothing moves before the behaviour change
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

###### T7

```text
Existing law: code outside a frontend module imports only its index.ts, and components and hooks import no module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts
```

###### T8

```text
Existing law: OrganisationSetup keeps its module boundaries
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T9

```text
The committed schema is the one the code builds, says how every field checks access and names no Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The committed file equals the built schema byte for byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/MappingCopyFields\.cs

Create

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/copyMappingOperations\.ts

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/CopyPreviewRead\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs

Extend

None.

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Create

```text
First created by the words and switches slice; this slice adds its own part
```

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs

Extend

None.

Lighthouse\.Frontend\/schema\.graphql

Extend

None.

Lighthouse\.Backend\/openapi\/v1\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OrganisationSetUpOverGraphQl\/MappingCopyOverGraphQlTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~MappingCopyOverGraphQlTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
pnpm --dir Lighthouse.Frontend test src/modules/organisation/mappingCopy.test.ts
```

#### Supports

Lighthouse\.Frontend\/src\/modules\/organisation\/mappingCopy\.test\.ts

None.

None.

#### Public oracle

```text
Query mappingCopyPreview and send copyMapping on /api/graphql for two connections of one tracker kind, of different kinds, the same one, a missing source and a missing target; copy a mapping in Settings
```

```text
The preview names what changes and who stops reading; the copy applies exactly that; a different kind, the same connection, changed versions or differing confirmed units are refused with today's sentences; the refusal names the connection that does not exist; the app calls none of the REST addresses of this part; the replaced addresses are deprecated
```

```text
A copy applies after the mapping moved, the wrong missing connection is named, a REST address of part A is still called by the app, or REST answers differently
```

##### Promises

P8

P9

#### Prefactoring

```text
Let the mapping service say which of the two connections is missing instead of ConnectionMappingsController reading again; follow-up: the GraphQL preview and copy name the same connection
```

```text
REST statuses and sentences of preview and copy
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CopyMappingTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

MappingCopyFields

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/MappingCopyFields\.cs\:1

CreateNew

```text
New GraphQL adapter; no field answers this today
```

copyMappingOperations

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/copyMappingOperations\.ts\:1

CreateNew

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

OrganisationSetupModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

SetUpRefusal

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

SetUpRefusalReason

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ConnectionMappingAdministrationService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

CopyPreviewRead

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/CopyPreviewRead\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

MappingWriteOutcome

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Extend

```text
Existing owner of this rule or registration
```

ConnectionMappingsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Extend

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

index

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

OrganisationApi

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

CreateNew

```text
Created by the words and switches slice; this slice adds its own part
```

ApiServiceContext

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx\:1

Extend

```text
Calls or composes the module's port instead of the REST service
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Replace

```text
Deleted: no caller is left once the module's port answers
```

ConnectionMappingService

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

Level

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:110

Extend

```text
Existing test or test support that follows the changed seam
```

CopyMappingDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

createMockApiServiceContext

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:83

Extend

```text
Existing test or test support that follows the changed seam
```

ConnectionMappingsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs\:1

Extend

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Extend

```text
Written from the code with the new fields
```

v1

Lighthouse\.Backend\/openapi\/v1\.json\:1

Extend

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Impact

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/MappingCopyFields\.cs\:1

Changed

```text
New GraphQL adapter; no field answers this today
```

implementation

Lighthouse\.Frontend\/src\/modules\/organisation\/mappings\/copyMappingOperations\.ts\:1

Changed

```text
Replaces the hand-written REST service with the module's own operations and generated types
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusalReason\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/ConnectionMappingAdministrationService\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/CopyPreviewRead\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

implementation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Mapping\/MappingWriteOutcome\.cs\:1

Changed

```text
Existing owner of this rule or registration
```

rest\-adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionMappingsController\.cs\:1

Changed

```text
Marked replaced by GraphQL and delegates the moved rule; answers unchanged
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/index\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/services\/Api\/ApiServiceContext\.ts\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

consumer

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.tsx\:1

Migrated

```text
Calls or composes the module's port instead of the REST service
```

removal

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.ts\:1

Migrated

```text
Deleted: no caller is left once the module's port answers
```

test

Lighthouse\.Frontend\/src\/services\/Api\/ConnectionMappingService\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/services\/Api\/levelNumbers\.test\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/pages\/Settings\/Organization\/CopyMappingDialog\.test\.tsx\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Frontend\/src\/tests\/MockApiServiceProvider\.ts\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionMappingsControllerTest\.cs\:1

Migrated

```text
Existing test or test support that follows the changed seam; host-starting rows move down to the service port
```

schema

Lighthouse\.Frontend\/schema\.graphql\:1

Changed

```text
Written from the code with the new fields
```

api\-document

Lighthouse\.Backend\/openapi\/v1\.json\:1

UnchangedCompatible

```text
The replaced addresses are marked deprecated; no breaking change
```

##### Agreement

GraphQL schema

Lighthouse\.Frontend\/schema\.graphql

Producer

Migrated

```text
The schema gains this slice's fields
```

GraphQL schema

Lighthouse\.Frontend\/src\/modules\/organisation\/OrganisationApi\.ts

Consumer

Migrated

```text
The app reads the fields through the module's port
```

REST of this slice

Lighthouse\.Backend\/openapi\/v1\.json

Producer

UnchangedCompatible

```text
Same answers, marked deprecated
```

REST of this slice

Lighthouse\.EndToEndTests\/tests\/helpers\/api\/levels\.ts

Consumer

UnchangedCompatible

```text
E2E set-up, scripts and the clients keep calling REST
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

###### T10

```text
Existing law: code outside a frontend module imports only its index.ts, and components and hooks import no module
```

Lighthouse\.Frontend\/src\/layerBoundaries\.enforcement\.test\.ts

```text
pnpm --dir Lighthouse.Frontend test src/layerBoundaries.enforcement.test.ts
```

###### T11

```text
Existing law: OrganisationSetup keeps its module boundaries
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~OrganisationSetupModuleBoundariesArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

##### Contract tests

###### T12

```text
The committed schema is the one the code builds, says how every field checks access and names no Team or Portfolio
```

GraphQL schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/GraphQl\/SetUpRefusal\.cs

Lighthouse\.Frontend\/schema\.graphql

```text
The committed file equals the built schema byte for byte
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CommittedGraphQlSchemaTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~CommittedGraphQlSchemaTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

## ADRs

None.
