# Architecture brief: story\-6781\-create\-checks\-settings

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Pattern: one shared check sequence per unit kind, an API-layer static helper in API/Helpers (TeamSettingsChecks, PortfolioSettingsChecks), called by the update action AND the create action (extract method). No interface and no validator service: one implementation, no second caller. The refusal carrier stays what it is today: a nullable ObjectResult (null means no refusal), a BadRequest with a string or a list of strings, or the ProblemDetails of OwnerSettingRefusals. The owning module stays API.Helpers.
```
Governed slices: S1, S2

#### D2

```text
Staleness owner: a new static StalenessThresholdValidator in API/Helpers owns the 0 to 365 range and the two texts (Staleness threshold must be between 0 and 365 days. / Blocked staleness threshold must be between 0 and 365 days.). It replaces the constants, IsStalenessThresholdInRange and ValidateStalenessThresholds in TeamController.cs:56-62 and :293-306 and the inline copy in PortfolioController.cs:123-131. Texts unchanged.
```
Governed slices: S1, S2

#### D3

```text
Order: create runs the update order of today. Team (TeamController.cs:233-291): baseline, state mappings, refinement, throughput history, staleness, owner-setting refusals, forecast filter rule set, blocked rule set, stage rules, cycle time (only when CanUsePremiumFeatures). Portfolio (PortfolioController.cs:102-146): baseline, state mappings, staleness, blocked rule set, owner-setting refusals. Consequence for a create with two defects: Team stage rules now come after the owner-setting refusals (today before, TeamsController.cs:132-145). Update order and text are unchanged.
```
Governed slices: S1, S2

#### D4

```text
Stored versus new: the sequence takes the stored unit or null (null at create: state mappings, refinement, throughput and cycle times are compared with nothing, as today at TeamsController.cs:115-130), the unit the rule sets read (stored on update; the new unit on its connection on create), and the connection handed to OwnerSettingRefusals (stored one on update; the connection found by id, null when unknown, on create). The last must stay the found connection: a stand-in with the id would make OwnerSettingRefusals.NamesAFieldItsConnectionLacks (OwnerSettingRefusals.cs:146-154) refuse where today nothing refuses.
```
Governed slices: S1, S2

#### D5

```text
Unknown connection id: the create actions build the unit on its connection as today (TeamsController.cs:140, PortfoliosController.cs:123): the stored connection, or a stand-in new WorkTrackingSystemConnection with that id. The rule-set checks read that unit, so an unknown id never throws (no NullReference) and reaches today refusal path further on. The Team stage-rule fallback new WorkTrackingSystemConnection() in ValidateStageRulesForNewTeam (TeamsController.cs:187-199) goes: the stand-in unit serves it.
```
Governed slices: S1, S2

#### D6

```text
Constructors: TeamsController gains IBlockedItemService (it already holds IForecastFilterRuleService and ILicenseService); PortfoliosController gains IBlockedItemService. TeamController and PortfolioController already hold every service the sequence needs, so their constructors stay. CreateTeam reads licenseService.CanUsePremiumFeatures() once before the sequence and reuses it for the free-tier CSV check (TeamsController.cs:148). Three test files construct the two create controllers and gain the argument: TeamsControllerTest.cs:773, PortfoliosControllerTest.cs:538, Acceptance/DefaultFeatureSizing/NewPortfolioStartingValueTest.cs:225.
```
Governed slices: S1, S2

#### D7

```text
Cross-layer algebra. Domain: unchanged (no value object, no model change; Story 6782 owns those). Application and ports: unchanged (IUnitLifecycle.CreateTeam / CreatePortfolio are called only after the sequence answers no refusal; a refusal stores nothing). Adapter (API): states accepted or refused; one operation RefusalOf(dto, stored, unit, connection, premium) answering the first refusal; observation is status and body (string, list of strings, or ProblemDetails). Infrastructure: nothing changes; no recovery, no retry, no stored-row read ever validates.
```
Governed slices: S1, S2

#### D8

```text
Formal verification: no model. No model for create-equals-update parity: it names no shared state, multi-step protocol, concurrency, crash window or progress claim; it is a pure function of the request DTO and the stored unit, and holds by construction because both actions call one function. Checker per claim: literal example rows in the oracle (NUnit), including create-equals-update rows and the 0, 365 boundary rows; no generated property, no Quint, TLA+ or Agda. Liveness: not applicable, a synchronous pure check. Type strength: C# compiler with nullable analysis; invalid values stay representable in the DTO (int, string) and are refused at the API boundary; making them unrepresentable is Story 6782.
```
Governed slices: S1, S2

#### D9

```text
Where the server words are lost today. (1) BaseApiService.parseApiErrorPayload (BaseApiService.ts:72-110): a plain string body already becomes the message and a ProblemDetails body uses detail, but a JSON array of strings (state mappings, refinement, cycle times, from BadRequest(list)) is an object without message, errors or detail, so the message becomes the axios text Request failed with status code 400. Fix: an array of strings becomes its entries joined with a new line, the same join the errors member already uses. (2) The callers drop the ApiError: useCreateWizard.handleCreate (useCreateWizard.ts:318-326) has try/finally and no catch, and useModifySettings.dispatchSave rejection handler (useModifySettings.ts:354-363) only sets saveState error.
```
Governed slices: S3

#### D10

```text
Where the text shows, with no new component, for a refused CREATE only. Wizard: handleCreate clears validationError and technical details first, catches an ApiError and sets them from it, so the person stays on Name and Create with name and settings kept; a non-ApiError is rethrown as today. CreateWizardShell.configureError (CreateWizardShell.tsx:168-171) shows the box on STEP_CONFIGURE and STEP_NAME_CREATE. Form: useModifySettings gets an option showsRefusedSave (true when the page creates); only then does the dispatchSave rejection handler set validationError and details from an ApiError other than a concurrency conflict, so the existing Alert in ModifyTeamSettings.tsx:314 and ModifyProjectSettings.tsx:352 shows it. The option comes from where the page already knows it: EditTeam passes isNewTeam and EditPortfolio passes isNewPortfolio (a clone has no id, so it counts as new) through a new isNew prop of ModifyTeamSettings and ModifyProjectSettings. Without the option an edit save behaves exactly as today. The box clears in updateSettings (already) and at the start of the next save, only when it holds a refused save (kept in a ref).
```
Governed slices: S3

#### D11

```text
UI states: no new screen. Loading look unchanged (wizard Create button disabled while saving, form saveState saving). Failure look is the existing error box, severity error, in the server words, with technical details when the server sent any. No sketch beyond reuse of those two boxes: the create wizard WizardStepperFrame error prop and the Alert in the two Modify components.
```
Governed slices: S3

#### D12

```text
Test substrate and EXAMINE probes. Backend oracles build the controller through ActivatorUtilities.CreateInstance over a ServiceCollection of mocks (IBlockedItemService, IForecastFilterRuleService, ILicenseService, IUnitLifecycle, IConnectionReader, OwnerSettingRefusals and the others), so the oracle compiles and fails on its assertion before and after the constructor change; it needs no web host. Frontend oracle: vitest with React Testing Library and a real TeamService over mocked axios, run with pnpm test (a tsx file is invisible to test:fast). EXAMINE probes: S1 and S2 Scripts/examine/bin/backend-tests with fragment TeamCreateChecksSettingsTest and PortfolioCreateChecksSettingsTest (P1, P2, P4), plus architecture-rules (no new law broken); S3 Scripts/examine/bin/frontend-tests with fragment RefusedCreateShowsServerWords (P3). Budgets: default per-test and suite budgets; no derogation requested.
```
Governed slices: S1, S2, S3

### Constraints

#### K1

```text
Bounds: StalenessThresholdDays and BlockedStalenessThresholdDays are ints checked against 0 to 365 inclusive; the DTO bounds neither (SettingsOwnerDtoBase.cs:163,166) and omitted means 0, which passes. Rule set JSON that is null, empty, whitespace or has no conditions passes (RuleSetValidation.cs:56-70). An empty cycle-time list passes. The cycle-time check runs only when CanUsePremiumFeatures. No bound is narrowed or widened: the create gets exactly the update bound.
```

#### K2

```text
Unchanged: every check message and the 400 status, the license and RBAC guards, the validate endpoints, demo data (adds to the store directly with in-range values, DemoDataFactory.cs:36,55), stored rows (reading never validates), schema, routes, DTO shapes, UsageData events. A stored unit that already breaks a rule loads and still refuses its next edit; cloning it is now refused at create (stated consequence).
```

#### K3

```text
Out of scope and kept as is: free-tier create still stores the cycle-time definitions it was sent while free-tier update replaces them; Portfolio update (and so create) runs no refinement, throughput or cycle-time check. No release note. Each rule text is kept byte for byte, so the Lighthouse-Clients create calls forward the same body shapes as update.
```

#### K4

```text
Server 400 bodies reach the screen as: plain string, list of strings (joined with a new line), or ProblemDetails (detail). The person stays on the screen, the input is kept, the box clears on the next try. Messages are the server words, not rewritten.
```
Governed slices: S3

#### K5

```text
Maintainer 2026-12-10: a refusal shows in the error box both the create wizard and the create form already have, in the server's words; while saving, as today; the person stays, the input is kept, the box clears on the next try. Rigor standard. No release note.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producer (API) and consumer (frontend, Lighthouse-Clients forwarding an untyped payload) change in one deployable and one commit; the 400 body shapes are unchanged, so no party changes apart; S3 oracle runs the real TeamService over mocked axios for the list shape.
```

### Boundaries

```text
POST /api/latest/teams (TeamsController.CreateTeam) and POST /api/latest/portfolios (PortfoliosController.CreatePortfolio); screens: CreateWizardShell via useCreateWizard, ModifyTeamSettings and ModifyProjectSettings via useModifySettings
```

#### Driven ports

```text
IUnitLifecycle.CreateTeam / CreatePortfolio (not called on a refusal)
```

```text
IConnectionReader.Find
```

```text
IBlockedItemService.ValidateRuleSet
```

```text
IForecastFilterRuleService.ValidateRuleSet
```

```text
Controllers (driving adapters) depend on API/Helpers static checks; the checks depend on existing validators, Models and the two rule services; nothing in Models or a module depends on API/Helpers. Frontend: screens depend on hooks, hooks on services, services on ApiError.
```

#### Failures

None.

### Observations

```text
Outcome of a create: HTTP status plus body text (string, list of strings or ProblemDetails) and whether the unit store was called
```

ActionResult\<TeamSettingDto\> \/ ActionResult\<PortfolioSettingDto\>

```text
Which check refused when two texts are equal; the order of checks when a request has one defect only
```

```text
Text a person reads in the error box after a refused create, and whether the screen, the input and the saved state are kept
```

DOM text of the Alert \/ WizardStepperFrame error

```text
Whether the text came from a string, a list or a ProblemDetails body
```

### Equality

Outcome of a create

```text
Equal when status and body text equal those of the update of the same unit for the same DTO, and no unit was stored on a refusal
```

### Constructors

RefusalOf

TeamSettingsChecks\.RefusalOf\(ControllerBase\, OwnerSettingRefusals\, rule services\, DateOnly today\, TeamSettingDto\, TeamOnItsConnection\? stored\, TeamOnItsConnection unit\, WorkTrackingSystemConnection\? connection\, bool premium\) \-\> ObjectResult\?\; PortfolioSettingsChecks\.RefusalOf with the Portfolio equivalents

### Laws

None.

### Refuted

None.

### Claims

#### C1

```text
Team create refuses exactly what Team update refuses, with the same status and text
```

```text
A Team stored with a setting an edit would refuse, which then blocks every later save of it
```

TeamSettingsChecks

```text
TeamSettingDto from the POST body
```

TeamSettingsChecks\.RefusalOf

TeamsController\.CreateTeam

```text
POST /api/latest/teams answers 400 with the update text and the lifecycle is not called
```

```text
Demo data adds Teams to the store directly with in-range values; a new create path must call the sequence; raw DTO binding admits any int
```

#### C2

```text
Portfolio create refuses exactly what Portfolio update refuses (staleness, blocked rule set), with the same status and text
```

```text
A Portfolio stored with a setting an edit would refuse
```

PortfolioSettingsChecks

```text
PortfolioSettingDto from the POST body
```

PortfolioSettingsChecks\.RefusalOf

PortfoliosController\.CreatePortfolio

```text
POST /api/latest/portfolios answers 400 with the update text and the lifecycle is not called
```

```text
Demo data direct store writes; a new create path must call the sequence
```

#### C3

```text
A refused create shows the server words in the existing error box and keeps the input
```

```text
A silent failure: an unhandled rejection or the axios text Request failed with status code 400
```

BaseApiService\.parseApiErrorPayload

```text
A 400 body as string, list of strings or ProblemDetails
```

ApiError

useModifySettings\.dispatchSave

```text
Error box text on the create wizard and the create form
```

```text
A non-ApiError failure (network) is rethrown as today and shows no text
```

### States

Admitted

```text
Staleness and blocked staleness each 0 to 365 inclusive; omitted settings; valid rule sets; empty cycle times
```

StalenessThresholdValidator

Excluded

```text
Staleness outside 0 to 365; an invalid forecast filter or blocked rule set or stage rule; an invalid cycle time on a premium license: refused at create exactly as at edit
```

TeamSettingsChecks

Unknown

```text
A connection id that is not stored: the checks do not throw and the create reaches today refusal; whether the free tier keeps its sent cycle times is out of scope
```

TeamsController

### Models

None.

### Closure

```text
Team and Portfolio create parity with update
```

Safety

Pass

DesignedNotBuilt

```text
One function per unit kind is called by update and create, so a refused setting cannot be stored by create; DESIGN-level by construction, observed only when the oracle goes GREEN
```

##### Evidence

None.

```text
Team and Portfolio create parity with update
```

Inhabitation

Pass

DesignedNotBuilt

```text
A DTO that omits the settings or uses staleness 0 or 365, no rule sets and empty cycle times builds a created unit as today (TeamsController.cs:103-186)
```

##### Evidence

None.

```text
Team and Portfolio create parity with update
```

PublicReachability

Pass

DesignedNotBuilt

```text
POST /api/latest/teams -> TeamsController.CreateTeam -> TeamSettingsChecks.RefusalOf -> BadRequest; POST /api/latest/portfolios -> PortfoliosController.CreatePortfolio -> PortfolioSettingsChecks.RefusalOf -> BadRequest
```

##### Evidence

None.

```text
Team and Portfolio create parity with update
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: a synchronous pure check with no eventual-progress claim, no retry and no fairness assumption
```

##### Evidence

None.

```text
Refused create shown on screen
```

Safety

Pass

DesignedNotBuilt

```text
The refusal text is set only from an ApiError and cleared on the next try; input state is never reset on a refusal
```

##### Evidence

None.

```text
Refused create shown on screen
```

Inhabitation

Pass

DesignedNotBuilt

```text
A string, a list and a ProblemDetails body each yield a non-empty message through ApiError
```

##### Evidence

None.

```text
Refused create shown on screen
```

PublicReachability

Pass

DesignedNotBuilt

```text
CreateWizardShell Create button -> useCreateWizard.handleCreate -> TeamService.createTeam -> ApiError -> WizardStepperFrame error; ModifyTeamSettings autosave -> useModifySettings.dispatchSave -> ApiError -> Alert
```

##### Evidence

None.

```text
Refused create shown on screen
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: one request and one answer, no eventual-progress claim
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: the connection id exists
```

```text
An unknown id never throws and reaches the refusal it reaches today
```

```text
Rule-set checks run against a connection with no additional fields
```

```text
NullReferenceException or a 500; a refusal OwnerSettingRefusals does not raise today
```

```text
None beyond the stand-in unit
```

TeamsController

#### Y2

Bypass

```text
Assumption negated: every unit is created through the create actions
```

```text
Created units pass the sequence
```

```text
Demo data and a database restore write in-range or stored rows without checks
```

```text
A new create path that skips the sequence
```

```text
A future create path must call the sequence; the oracle deletes-the-call falsifier catches the two actions only
```

TeamSettingsChecks

#### Y3

SinglePointOfFailure

```text
Assumption negated: the shared sequence is correct
```

```text
Update and create agree
```

```text
A wrong rule is wrong in both, as an edit is today
```

```text
Create and update diverging again
```

```text
Parity loop in the oracle compares both actions on the same DTO
```

TeamSettingsChecks

#### Y4

Stressor

```text
Second stressor set, walked over the finished design, not executed: a stored unit that breaks a rule is cloned; two defects in one request; a 400 list body with one entry; a refused create followed by a corrected one; a network failure
```

```text
Same first defect on create and update; the person stays with the input; a corrected retry succeeds
```

```text
The clone is refused with the rule text; a non-ApiError shows no text
```

```text
A stale box after a corrected retry; the unit stored on a refusal
```

```text
Edit saves now also show the server text (open point); non-ApiError failure stays silent as today
```

useModifySettings

### Architectural tests

#### T1

```text
No new dependency or boundary law is reachable: the helpers stay in API/Helpers, depend on existing validators and services only, and no module reads API/Helpers. The existing ArchUnit rules over API helpers and one-type-per-file stay in the run.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApiReadsUnitsThroughThePortsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.Architecture.ApiReadsUnitsThroughThePorts
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs

Create

```text
The Team check sequence in the update order, called by update and create
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs

Create

```text
Owns the 0 to 365 range and the two staleness texts
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
RefusalOf, ValidateStalenessThresholds, ValidateTeamRuleSets and the range constants move out; UpdateTeam calls TeamSettingsChecks
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
CreateTeam calls TeamSettingsChecks; gains IBlockedItemService; ValidateStageRulesForNewTeam goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
Reads the staleness range from StalenessThresholdValidator instead of TeamController, so removing the constants compiles; its own sequence moves in S2
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
CreateSubject (line 773) passes the new IBlockedItemService argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamCreateChecksSettingsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~TeamCreateChecksSettingsTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.API.TeamsControllerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.API.TeamControllerTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
POST create of a Team (TeamsController.CreateTeam, mocked ports, no host) with otherwise valid settings and ONE spoiled setting: staleness 400, blocked staleness -1, a forecast filter rule set the rule service refuses, a blocked rule set the blocked service refuses, a cycle time ending before it starts with premium on; and the same DTO through TeamController.UpdateTeam
```

```text
Create answers 400 with the exact text the update answers for the same DTO (Staleness threshold must be between 0 and 365 days. / Blocked staleness threshold must be between 0 and 365 days. / Forecast filter rule set is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum. / Blocked rule set is invalid: ... / End state must come after the start state in the workflow) and IUnitLifecycle.CreateTeam is never called; a DTO with staleness 0 or 365, no rule sets, empty cycle times, or cycle times on a free license, is created as today
```

```text
Delete the sequence call from CreateTeam: every spoiled row answers Ok and calls the lifecycle (RED today for the same reason). A check that refuses too much fails the accepted rows; an unconditional cycle-time check fails the free-license row; a copied message that drifts fails the create-equals-update loop; an unknown connection id that throws fails the stand-in row
```

##### Promises

P1

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

TeamSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

CreateNew

```text
The sequence exists only as the private TeamController.RefusalOf plus a partial copy in TeamsController.CreateTeam; no candidate is callable from both controllers, and copying the missing checks would be a third copy
```

StalenessThresholdValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs\:1

CreateNew

```text
The range and texts live in TeamController (56-62, 293-306) and as an inline copy in PortfolioController (123-131); one owner replaces both
```

RefusalOf

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:233

Replace

```text
The private TeamController.RefusalOf moves into TeamSettingsChecks unchanged in order and text; UpdateTeam calls it. ValidateStalenessThresholds and ValidateTeamRuleSets go with it
```

CreateTeam

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:104

Replace

```text
The create action drops its second rule-set check for new Teams and calls the shared sequence
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:34

Extend

```text
Stops reading the staleness range from TeamController and uses StalenessThresholdValidator, so the constants can leave TeamController
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:773

Extend

```text
The only test construction of TeamsController; gains the IBlockedItemService argument
```

RuleSetValidation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs\:20

Reuse

```text
Forecast filter, blocked and stage rule checks, texts unchanged
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:22

Reuse

```text
Already shared by update and create; its RefusalOf is called inside the sequence at the update position
```

StateMappingValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StateMappingValidator\.cs\:12

Reuse

```text
Same call as today, stored owner null at create
```

RefinementSettingsValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RefinementSettingsValidator\.cs\:15

Reuse

```text
Same call as today, stored settings null at create
```

ThroughputHistoryValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/ThroughputHistoryValidator\.cs\:10

Reuse

```text
Both IsValid overloads kept: with the stored value on update, without at create
```

CycleTimeDefinitionValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/CycleTimeDefinitionValidator\.cs\:10

Reuse

```text
Called when premium, with null stored definitions at create
```

TeamOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:4

Reuse

```text
The unit on its connection that the rule-set checks read; create builds it as TeamsController.cs:140 does today
```

##### Impact

api\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:103

Changed

```text
CreateTeam runs the shared sequence and answers 400 for staleness, rule sets and cycle times
```

api\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:120

Changed

```text
UpdateTeam calls the shared sequence instead of its private one; same order and text
```

api\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:123

Changed

```text
Reads the range from StalenessThresholdValidator; same text
```

test\-construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:773

Changed

```text
Constructor gains IBlockedItemService
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:994

UnchangedCompatible

```text
Update table keeps asserting the same status and text; no reference to the removed TeamController constants (searched all backend sources)
```

architecture\-catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs\:157

UnchangedCompatible

```text
The Staying list names two API helpers and not RuleSetValidation or StateMappingValidator, so new helpers need no row; not measured, the architecture-rules probe confirms
```

api\-helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamSettingsChecks\.cs\:1

Changed

```text
New static helper holding the Team sequence
```

api\-helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StalenessThresholdValidator\.cs\:1

Changed

```text
New static helper owning the staleness range and texts
```

##### Agreement

Team create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:103

Producer

Migrated

```text
Create now also emits the staleness, rule set and cycle-time refusals, same shapes as update
```

Team create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:120

Producer

UnchangedCompatible

```text
Update emits the same bodies from the shared sequence
```

Team create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/services\/Api\/TeamService\.ts\:87

Consumer

Migrated

```text
createTeam forwards the axios error; its message is made by BaseApiService (S3)
```

##### Not applicable

prefactoring

```text
One decision per touched file: TeamController.cs holds one type (TeamController), TeamsController.cs one (TeamsController), PortfolioController.cs one (PortfolioController), TeamsControllerTest.cs one test class; none holds several types, so nothing is split. TeamSettingsChecks.cs and StalenessThresholdValidator.cs are new files with one type each. Behaviour-preserving extraction of the update sequence is part of the slice, guarded by the existing update table TeamControllerTest.cs:994-1040.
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

###### L1

```text
For every spoiled DTO row of the update table, create answers the same status and body as update and stores no Team
```

Invariant

Adapter

TeamSettingsChecks

###### Treatment

Finite

###### Cases

```text
staleness 400
```

```text
blocked staleness -1
```

```text
forecast filter refused by the rule service
```

```text
blocked rule set refused
```

```text
stage rule refused
```

```text
cycle time end before start, premium on
```

```text
cycle time invalid, free license: accepted
```

```text
baseline, state mapping, refinement rows still refused first, in the update order
```

```text
unknown connection id with a spoiled setting does not throw
```

```text
Finite table of the listed cases; the cases are the whole domain of the law
```

###### Evidence

None.

###### L6

```text
Team create refuses staleness and blocked staleness exactly outside 0 to 365, naming the field that is outside
```

Invariant

Adapter

StalenessThresholdValidator

###### Treatment

Finite

###### Cases

```text
staleness -1, 0, 365, 366 (literal rows)
```

```text
blocked staleness -1, 0, 365, 366 (literal rows)
```

```text
both outside: the staleness text first
```

```text
Literal rows at the boundaries; no generated property, per the test-writing skill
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

None.

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs

Create

```text
The Portfolio check sequence in the update order, called by update and create
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
UpdatePortfolio calls PortfolioSettingsChecks; the inline baseline, staleness and blocked checks go
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
CreatePortfolio calls PortfolioSettingsChecks; gains IBlockedItemService
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

```text
Constructor site (line 538) passes IBlockedItemService
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

```text
Constructor site (line 225) passes IBlockedItemService
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioCreateChecksSettingsTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~PortfolioCreateChecksSettingsTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.API.PortfoliosControllerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.API.PortfolioControllerTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~Lighthouse.Backend.Tests.Acceptance.DefaultFeatureSizing
```

#### Supports

None.

None.

None.

#### Public oracle

```text
POST create of a Portfolio (PortfoliosController.CreatePortfolio, mocked ports, no host) with otherwise valid settings and ONE spoiled setting: staleness 400, blocked staleness 366, a blocked rule set the blocked service refuses; and the same DTO through PortfolioController.UpdatePortfolio
```

```text
Create answers 400 with the exact text the update answers (Staleness threshold must be between 0 and 365 days. / Blocked staleness threshold must be between 0 and 365 days. / Blocked rule set is invalid: ...) and IUnitLifecycle.CreatePortfolio is never called; staleness 0 or 365, omitted rule set and an unknown connection id keep today behaviour (created, or today refusal, no exception)
```

```text
Delete the sequence call from CreatePortfolio: the rows answer Ok and call the lifecycle (RED today). A range off by one fails the 0, 365, 366 rows; an exception on the unknown connection id fails the stand-in row; a text that drifts from update fails the parity loop
```

##### Promises

P2

P4

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

PortfolioSettingsChecks

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

CreateNew

```text
The sequence is inline in UpdatePortfolio and half-copied in CreatePortfolio; no candidate is callable by both
```

UpdatePortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:102

Replace

```text
Its inline baseline, staleness and blocked checks move into PortfolioSettingsChecks unchanged in order and text
```

CreatePortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:95

Extend

```text
Calls the shared sequence in place of its partial checks; gains IBlockedItemService
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:538

Extend

```text
Construction site gains the IBlockedItemService argument
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:225

Extend

```text
Construction site gains the IBlockedItemService argument
```

RuleSetValidation

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/RuleSetValidation\.cs\:20

Reuse

```text
ValidateBlockedRuleSet, same check as update, unit read from the new Portfolio on its connection
```

PortfolioOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:123

Reuse

```text
Create already builds it, with a stand-in connection when the id is unknown
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:22

Reuse

```text
Called inside the sequence at the update position with the found connection, null when unknown
```

StateMappingValidator

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/StateMappingValidator\.cs\:12

Reuse

```text
Same call as today
```

##### Impact

api\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:95

Changed

```text
CreatePortfolio runs the shared sequence and answers 400 for staleness and blocked rule set
```

api\-controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:102

Changed

```text
UpdatePortfolio calls the shared sequence; same order and text
```

test\-construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:538

Changed

```text
Constructor gains IBlockedItemService
```

test\-construction

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:225

Changed

```text
Constructor gains IBlockedItemService (Mock.Of); payload names no blocked rule set
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1069

UnchangedCompatible

```text
PortfolioController constructor unchanged; update refusals unchanged
```

api\-helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioSettingsChecks\.cs\:1

Changed

```text
New static helper holding the Portfolio sequence
```

##### Agreement

Portfolio create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:95

Producer

Migrated

```text
Create now also emits the staleness and blocked rule set refusals, same shapes as update
```

Portfolio create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:102

Producer

UnchangedCompatible

```text
Update emits the same bodies from the shared sequence
```

Portfolio create 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/services\/Api\/PortfolioService\.ts\:111

Consumer

Migrated

```text
createPortfolio forwards the axios error; its message is made by BaseApiService (S3)
```

##### Not applicable

prefactoring

```text
One decision per touched file: PortfolioController.cs, PortfoliosController.cs, PortfoliosControllerTest.cs and NewPortfolioStartingValueTest.cs each hold one type (verified for the two controllers; the two test files hold one test class each), so nothing is split; PortfolioSettingsChecks.cs is new with one type. Extraction of the inline update checks is part of the slice, guarded by PortfolioControllerTest.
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

###### L3

```text
For every spoiled Portfolio DTO row, create answers the same status and body as update and stores no Portfolio; Portfolio create runs no refinement, throughput or cycle-time check, as update does not
```

Invariant

Adapter

PortfolioSettingsChecks

###### Treatment

Finite

###### Cases

```text
staleness 400
```

```text
blocked staleness 366
```

```text
staleness 0 and 365 accepted
```

```text
blocked rule set refused
```

```text
omitted rule set accepted
```

```text
state mapping and baseline refused first, in the update order
```

```text
unknown connection id does not throw and reaches today path
```

```text
Finite table of the listed cases; the cases are the whole domain of the law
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

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts

Extend

```text
parseApiErrorPayload: a body that is an array of strings becomes its entries joined with a new line
```

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts

Extend

```text
handleCreate clears the box, catches an ApiError and sets the validation error and details; a non-ApiError is rethrown
```

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts

Extend

```text
dispatchSave rejection handler sets the validation error and details from an ApiError other than a conflict; cleared on the next save when it holds a refusal
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx

Extend

```text
configureError shows on the Name and Create step too
```

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx

Extend

```text
New isNew prop passed to useModifySettings as showsRefusedSave
```

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx

Extend

```text
New isNew prop passed to useModifySettings as showsRefusedSave
```

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx

Extend

```text
Passes isNew={isNewTeam} (true for a clone too)
```

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx

Extend

```text
Passes isNew={isNewPortfolio} (true for a clone too)
```

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/RefusedCreateShowsServerWords\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend test src/components/Common/CreateWizards/RefusedCreateShowsServerWords.test.tsx
pnpm --dir Lighthouse.Frontend test src/components/Common/CreateWizards src/hooks src/services/Api src/components/Common/Team src/components/Common/ProjectSettings
```

#### Supports

None.

None.

None.

#### Public oracle

```text
In the create wizard (CreateTeamWizard) press Create on Name and Create while teamService.createTeam is refused with a plain string, a list of strings and a ProblemDetails 400; in the create form (new unit and clone) have the autosave of a new unit refused; TeamService.createTeam over mocked axios with a list-of-strings body; then try again; and an EDIT of an existing Team whose update is refused with a 400
```

```text
The existing error box shows the server own words (string; list entries on separate lines; detail), the person stays with name and settings kept, and the box is empty once the next try starts (in the wizard also on Back or Next, in the form also on an input change, as that box already did); the refused edit save shows no new text
```

```text
Today the wizard create is an unhandled rejection with no text, the form shows no text and a list body reads Request failed with status code 400 (RED). A box that is not cleared fails the retry row; reset input fails the kept-input row; a rewritten message fails the exact-text rows; text shown on the refused edit fails the edit row
```

##### Promises

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

BaseApiService\.parseApiErrorPayload

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:72

Extend

```text
The one place that turns a body into the ApiError message; the string, errors and detail cases exist, the array case is missing
```

ApiError

Lighthouse\.Frontend\/src\/services\/Api\/ApiError\.ts\:1

Reuse

```text
Carries message and technicalDetails to the screens; unchanged
```

handleCreate

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:318

Extend

```text
Same ApiError to validationError mapping as runValidation (:239-243); a catch is added
```

dispatchSave

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts\:354

Extend

```text
Same ApiError to validationError mapping as maybeValidateAfterSave (:289-295); the rejection handler gains it
```

configureError

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:168

Extend

```text
The existing box feeds WizardStepperFrame error; widened to the Name and Create step, no new component
```

validationError

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:314

Reuse

```text
The form Alert for validationError, also ModifyProjectSettings.tsx:352; unchanged
```

ModifyTeamSettingsProps

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:44

Extend

```text
Gains the optional isNew prop beside disableSave
```

ModifyProjectSettingsProps

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:50

Extend

```text
Gains the optional isNew prop beside disableSave
```

isNewTeam

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:24

Extend

```text
The page already knows create versus edit; it hands it down
```

isNewPortfolio

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:26

Extend

```text
The page already knows create versus edit; it hands it down
```

##### Impact

api\-client

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:72

Changed

```text
A list body now yields its entries as the message instead of the axios text; every service shares it
```

hook

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:318

Changed

```text
handleCreate catches an ApiError; CreateTeamWizard and CreatePortfolioWizard share it
```

hook

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts\:354

Changed

```text
Rejection handler shows the text; EditTeam and EditPortfolio forms, create and edit, share it
```

component

Lighthouse\.Frontend\/src\/components\/Common\/CreateWizards\/CreateWizardShell\.tsx\:168

Changed

```text
Box also on the Name and Create step
```

component

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:314

UnchangedCompatible

```text
Reads validationError from the hook already
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:352

UnchangedCompatible

```text
Reads validationError from the hook already
```

page

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:53

UnchangedCompatible

```text
saveTeamSettings and wizardSaveTeamSettings let the ApiError propagate; EditPortfolio.tsx:81 the same
```

component

Lighthouse\.Frontend\/src\/components\/Common\/Team\/ModifyTeamSettings\.tsx\:44

Changed

```text
Optional prop; other callers (default settings page) unchanged and compatible
```

component

Lighthouse\.Frontend\/src\/components\/Common\/ProjectSettings\/ModifyProjectSettings\.tsx\:50

Changed

```text
Optional prop; other callers unchanged and compatible
```

page

Lighthouse\.Frontend\/src\/pages\/Teams\/Edit\/EditTeam\.tsx\:146

Changed

```text
Passes isNew
```

page

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditPortfolio\.tsx\:154

Changed

```text
Passes isNew
```

##### Agreement

ApiError message from a 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/services\/Api\/BaseApiService\.ts\:72

Producer

Migrated

```text
Gains the list-of-strings case
```

ApiError message from a 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:318

Consumer

Migrated

```text
Reads message and technicalDetails in a new catch
```

ApiError message from a 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/hooks\/useModifySettings\.ts\:354

Consumer

Migrated

```text
Reads message and technicalDetails in the rejection handler
```

ApiError message from a 400 body\: string\, list of strings or ProblemDetails

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.ts\:239

Consumer

UnchangedCompatible

```text
The validate step already reads the message; a list body is not returned by the validate endpoints
```

##### Not applicable

prefactoring

```text
One decision per touched file: BaseApiService.ts holds one class, so nothing moves. useCreateWizard.ts holds one hook plus its option type and step constants, useModifySettings.ts one hook plus its option, base and save-state types, CreateWizardShell.tsx one component plus its props: each type serves only that hook or component, no split makes the change easier and a split would touch every importer, so no move is planned in this slice (open to the owner: the File layout rule would read these as several types).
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

###### L4

```text
For a 400 body that is a string, a list of strings or a ProblemDetails, the ApiError message is the string, the entries joined with a new line, or the detail
```

RoundTrip

Adapter

BaseApiService\.parseApiErrorPayload

###### Treatment

Finite

###### Cases

```text
string body
```

```text
list of two strings
```

```text
ProblemDetails with detail
```

```text
object with message
```

```text
empty list falls back to the axios text
```

```text
Finite table of the listed cases; the cases are the whole domain of the law
```

###### Evidence

None.

###### L5

```text
A refused create leaves the input and the step unchanged, shows its text, and the text clears on the next try; in the wizard also on Back or Next, in the form also on an input change (that box already did)
```

Invariant

Application

useCreateWizard\.handleCreate

###### Treatment

Finite

###### Cases

```text
wizard: refused, text shown, step Name and Create, name kept
```

```text
wizard: second Create clears the text first
```

```text
form new unit: refused, text shown, fields kept
```

```text
form clone: same
```

```text
non-ApiError is not shown and is rethrown
```

```text
Finite table of the listed cases; the cases are the whole domain of the law
```

###### Evidence

None.

###### L7

```text
A refused edit save shows no new text: without the create option the form box stays as it is today
```

Invariant

Application

useModifySettings

###### Treatment

Finite

###### Cases

```text
edit of an existing Team, update refused with a 400: no error box text
```

```text
One literal row; edit behaviour unchanged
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

None.

##### Contract tests

None.

## ADRs

None.
