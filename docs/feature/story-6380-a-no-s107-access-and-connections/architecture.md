# Architecture brief: story\-6380\-a\-no\-s107\-access\-and\-connections

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Every successor is registered scoped, like the class it comes from, behind its own narrow interface. A class only one successor uses may be registered as itself.
```

#### D2

```text
The limit is seven constructor parameters. The designed counts are: ApiKeyManagement 7, ApiKeyCheck 5, ConnectionHealthQuery 3, ConnectionHealthCheck 6, StaleConnectionHealthPass 5, OAuthSignIn 7, OAuthCallbackAddress 2, StoredOAuthGrant 3, FreshOAuthToken 7, WorkTrackingAuthStrategyFactory 6 (as today), ForecastRunPlan 4.
```

#### D3

```text
One oracle file serves all four slices: the list of files that silence the rule, which is checked both ways. Each slice first takes only its own files off the list, sees the test fail and name them, then splits. The list is edited only by the acceptance designer.
```

#### D4

```text
Each later slice changes the bytes of that shared oracle, so the earlier approvals go stale. Before the whole-candidate review the reviewer of each earlier slice renews its approval on the narrow difference (lines removed from the list, nothing else in the file). Taking all files off at the first slice was rejected: main would be red between the pushes.
```

#### D5

```text
A test that proves a trap and does not exist today is written before the split, against types the split does not rename, in a support file of its own. It must pass on the unsplit code, and a deliberate break must make it fail. It is not edited after its approval; later moved rows go to other files.
```

#### D6

```text
Commits of a slice, in order: (1) oracle and trap tests; (2) pure move of the code into the new classes, with callers, registrations and the re-keyed architecture lists, since the build and the architecture tests need them together; (3) edits that are not moves, such as comments and documents; (4) test files split and renamed to follow their class, content unchanged; (5) each slow-test move on its own. A pure move and an edit are never in one commit.
```

#### D7

```text
Architecture lists are re-keyed in two ways. A rule that forbids something to a listed type, and every membership and layout list, names each class that takes over code, also one that does not touch the subject today; so no moved line leaves a rule that covers it now. A list that allows an exception names only the successors that really need it, with the same targets as before.
```

#### D8

```text
The source name in the log line and in the recent-problems list is the last part of the logger category, so it shows the new class name. Texts, levels and order stay the same. Earlier splits did the same.
```

#### D9

```text
No formal model: the lock, the claim and the transaction move unchanged as whole methods, so there is no new protocol to check. The concurrency rules are held by executable tests on the real classes. Quint and Java are installed, Agda is not; none was run.
```

#### D10

```text
No contract test for the splits: all callers are in the same deployable and change in the same commit. The one HTTP contract test in S4 replaces host tests that exist today.
```

#### D11

```text
code-fact: not used, it exhausts the memory of this machine. typesafe: not used, Jev is unauthorized. Callers were found with git grep and by reading.
```

### Constraints

#### K1

```text
Unchanged: routes, answers, stored data, log texts and levels, exception types and messages, service lifetimes, and the order of reads, writes and outside calls.
```

#### K2

```text
Parameters are never bundled into an object to get under the limit; no FromServices; no service provider in place of a constructor parameter. StaleConnectionHealthPass keeps the scope factory it has today because every connection needs its own scope.
```

#### K3

```text
Every type of the slice is split or repaired; no suppression is kept. If a split does not work as designed, stop and report it.
```

#### K4

```text
Existing assertions never change. Until the split is green only construction wiring and the name of the type a test calls may change.
```

#### K5

```text
New tests start no web host and no container. No live connector test is ever selected: every backend filter ends with the five exclusions.
```

#### K6

```text
No new name after Team or Portfolio. Comments are rare and name no internal reference. Files use LF.
```

#### K7

```text
Maintainer 2026-12-26: every type is split, no suppression is kept
```

#### K8

```text
Maintainer 2026-12-26: ConnectionHealthService is split here, not in the GraphQL Story of its module
```

#### K9

```text
Maintainer 2026-12-26: rigor standard for S1 and S3, thorough for S2 and S4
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
Producers and consumers of the split classes ship together and change in one commit.
```

agreement

```text
No schema, wire format or stored shape changes.
```

### Boundaries

```text
The application-service ports the callers already use: the controllers, the sign-in handler for API keys, the background prober and the refresh. No route changes.
```

#### Driven ports

None.

```text
Adapters call Application, Application calls Domain and its own ports. Every successor stays in the layer and folder of the class it comes from.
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

#### T1

```text
No production type of this part silences the rule about too many constructor parameters, and no file joins the list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Auth\/WorkTrackingAuthStrategyFactory\.cs

Extend

```text
Loses the needless suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastRunPlan\.cs

Extend

```text
The constructor computes what it keeps; the suppression goes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ForecastRunPlanTest|FullyQualifiedName~ForecastRunThatCannotEndTest|FullyQualifiedName~SimulatedRunIsolationArchUnitTest|FullyQualifiedName~NumbersStayTheSameTest|FullyQualifiedName~WorkTrackingAuthStrategyTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
WorkTrackingAuthStrategyFactory.cs and ForecastRunPlan.cs are taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files.
```

```text
Before: the test fails and names exactly the two files. After: it passes, and the forecast and sign-in tests pass unmodified.
```

```text
A suppression that stays, or one that moves to another file. For the forecast: any date or probability in NumbersStayTheSameTest that differs.
```

##### Promises

P4

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
WorkTrackingAuthStrategyFactory: delete both pragma lines and the comment that explains them. It has six parameters; nothing else changes.
```

```text
ForecastRunPlan: the private constructor takes the four inputs of For (allRows, sampleByTeam, featureWipByTeam, waits) and does the work For does today, in the same order; For returns a new plan. The ten array parameters go away. NobodyWaitsForAnything becomes get-only and is set in the constructor.
```

```text
The read of the Feature WIP stays the last step that can throw, so a missing Feature WIP gives the same exception at the same point. ForecastRunPlanTest proves it; NumbersStayTheSameTest proves equal answers; SimulatedRunIsolationArchUnitTest proves the plan stays read-only. No test is missing.
```

```text
No slow test belongs to this slice.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
Both files hold one type each and the change is itself the refactoring; nothing is to be moved first.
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

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyManagement\.cs

Create

```text
Create, list, delete.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyManagement\.cs

Create

```text
Port for the controller.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyCheck\.cs

Create

```text
Checks a key that was sent.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyCheck\.cs

Create

```text
Port for the sign-in handler.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Domain\/ApiKeyOwner\.cs

Create

```text
Pure owner rule.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/ApiKeyService\.cs

Extend

```text
Removed: became ApiKeyManagement and ApiKeyCheck.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/IApiKeyService\.cs

Extend

```text
Removed with it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceTest\.cs

Extend

```text
Removed: split into the two files below, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyManagementTest\.cs

Create

```text
Rows of create, list and delete.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyCheckTest\.cs

Create

```text
Rows of the check.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyServiceCreatesAllOrNothingTest\.cs

Extend

```text
Renamed to follow the class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyManagementCreatesAllOrNothingTest\.cs

Create

```text
The renamed file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Domain\/ApiKeyOwnerTest\.cs

Create

```text
Only branches no other test proves.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AccessTableStoresParityOnBothProvidersTests\.cs

Extend

```text
Successor named; rows equal on both databases go.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Names the successor classes.
```

docs\/product\/architecture\/brief\.md

Extend

```text
Names the successor classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ApiKeyControllerTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/SizingVotesAcceptanceTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/DeleteUnitRightsTests\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/PermissionRowsHaveOneHomeTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RoleInScopeHasOneHomeTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AccessRules\/RolesAndReportsOnAnyLevelTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/ApiKeysAtThePortTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/EmergencyAdminKeyLimitsTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/GroupSnapshotInheritanceAtThePortTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysAreFoundByTheirIdTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/LimitedKeyHandlesKeysTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/OldKeyScenario\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/SlowKeyCheckScenario\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitKeyedRows\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/AdminOnAllAtThePortTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SystemWideAccess\/SystemWideAccessScenario\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingMembership\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessAndLicensingUnitTestPlacementTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/AccessModuleBoundariesArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ProgramNamesModulesOnlyArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Authorization\/ApiKeySignInWireContractTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Reports\/GraphQlAddressWireContractTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandlerTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyAlreadySwitchedIsFoundFirstTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/ApiKeyOfAPersonWithoutAProfileTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/AskedKeyEntry\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ApiKeyController\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/AccessModule\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Http\/ApiKeyAuthenticationHandler\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Tests.Modules.Access.|FullyQualifiedName~Tests.Acceptance.ApiKeys|FullyQualifiedName~ApiKeyControllerTest|FullyQualifiedName~ApiKeyAuthenticationHandlerTest|FullyQualifiedName~ApiKeySignInWireContractTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AccessModuleBoundariesArchUnitTest|FullyQualifiedName~AccessAndLicensing|FullyQualifiedName~ProgramNamesModulesOnlyArchUnitTest|FullyQualifiedName~PermissionRowsHaveOneHomeTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ApiKeys\/KeysFindTheirOwnerByProfileTest\.cs

None.

None.

#### Public oracle

```text
ApiKeyService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files.
```

```text
Before: the test fails and names ApiKeyService.cs. After: it passes, and the tests of creating, listing, deleting and using keys pass with unchanged assertions.
```

```text
A key limited to some units that is stored although its permission rows were not: ApiKeyServiceCreatesAllOrNothingTest fails.
```

##### Promises

P1

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
ApiKeyManagement : IApiKeyManagement (Modules/Access/Application, scoped) holds ReadAskedEntryAsync, both CreateApiKeyAsync, GetApiKeysByOwnerSubject and DeleteApiKey, with UpperUnitNumbered, StoreKeyWithItsPermissionsAsync, ForgetWhatTheFailedCreateAdded and BuildScopeIndex. ApiKeyController takes it.
```

```text
ApiKeyCheck : IApiKeyCheck (same folder, scoped) holds ValidateApiKeyWithOwnerAsync, FindOpenedKeyAsync, FindByPublicIdAsync and FindWithoutPublicIdAsync. ApiKeyAuthenticationHandler takes only this one. The name follows the existing ConnectionCheck.
```

```text
ApiKeyOwner (static, Modules/Access/Domain) holds the pure owner rule both classes need: TryResolveOwnerSubject, TryResolveOwnerProfile and ResolveOwnerProfileBySubject, moved as they are.
```

```text
Trap, a limited key without its permission rows: the transaction and the forgetting of a failed create move as one piece into ApiKeyManagement. Proven today by both rows of ApiKeyServiceCreatesAllOrNothingTest without a container, and on Postgres by AccessTableStoresParityOnBothProvidersTests. No test is missing. Shown on 2026-12-27 by two breaks: the key saved outside the transaction, and a failed create not forgotten.
```

```text
Trap, the limit for slow key checks: SlowKeyCheckLimit stays a singleton and is taken only by ApiKeyCheck. Proven by the SlowKeyCheckScenario tests.
```

```text
Registration in AccessModule: AddScoped<IApiKeyManagement, ApiKeyManagement> and AddScoped<IApiKeyCheck, ApiKeyCheck> replace the one line. ApiKeyService and IApiKeyService are removed.
```

```text
Architecture lists: AccessDomain gains ApiKeyOwner; AccessApplication names the four successors; the ten edges of ApiKeyService in AccessModuleBoundariesArchUnitTest move to ApiKeyManagement, and ApiKeyCheck gets a row for IApiKeyRepository, a target already allowed. AccessAndLicensingUnitTestPlacementTest uses ApiKeyService as its sample subject and moves to ApiKeyManagement; ProgramNamesModulesOnlyArchUnitTest and PermissionRowsHaveOneHomeTest name the successor.
```

```text
Tests after the split is green: ApiKeyServiceTest becomes ApiKeyManagementTest and ApiKeyCheckTest, ApiKeyServiceCreatesAllOrNothingTest becomes ApiKeyManagementCreatesAllOrNothingTest. ApiKeyOwnerTest covers only branches of the owner rule that neither KeysFindTheirOwnerByProfileTest nor another test catches when a break is tried on them; without such a branch it is not written.
```

```text
Slow tests, client votes and client need with an API key (Slice17, Slice09): stay. Their subject is Refinement; this slice changes only the type name in their base class.
```

```text
Slow tests, AccessTableStoresParityOnBothProvidersTests: the rows for a key stored with its permissions, a refused save, and the next create after a failed one stay, since transactions and the Postgres retry differ between databases. The rows that only read profiles, read permission rows, or add one and read it back are deleted once an in-process SQLite row proves each of them.
```

```text
Trap, a key without an owner subject: the owner is then found by the profile id, and losing that fallback in TryResolveOwnerSubject takes the key out of its owner's list and makes it impossible to delete, while it still signs in. No test notices today. KeysFindTheirOwnerByProfileTest is written before the split: a key stored with a profile id, no owner subject and no creator name is listed for its owner and can be deleted by them. It stores the key through the database context of ServicePortHarness with AddAccess, and asks ApiKeyController, built with ActivatorUtilities.CreateInstance from the scope as LimitedKeyHandlesKeysTest does. It names neither IApiKeyService nor a successor and does not use the shared key scenarios, so it is never edited after approval. The deliberate break is a fallback that returns no owner.
```

##### Constraints

None.

##### Reuse

ApiKeyOwnerReconciliationSeeder\.TryMatchProfile

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Adapters\/Startup\/ApiKeyOwnerReconciliationSeeder\.cs

CreateNew

```text
Similar rule, different answer: it ignores case in the display name. Merging it with ApiKeyOwner would change behaviour, so both stay.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
ApiKeyService.cs holds one type, and the pure move is the slice itself, in its own commit.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

ApiKeyManagement

\(IApiKeyRepository\, IUserProfileReader\, IApiKeyPermissionStore\, LighthouseAppContext\, IUnitReader\, ILogger\<ApiKeyManagement\>\, TimeProvider\)

ApiKeyCheck

\(IApiKeyRepository\, IUserProfileReader\, ILogger\<ApiKeyCheck\>\, TimeProvider\, SlowKeyCheckLimit\)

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

###### Y1

Stressor

```text
The split separates the key insert from its permission rows.
```

```text
All or nothing for a limited key.
```

```text
The create is refused with the same error as today.
```

```text
A key without permission rows, which would count as unlimited.
```

```text
None beyond today; the whole method moves.
```

ApiKeyManagement

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthQuery\.cs

Create

```text
Shows health.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/IConnectionHealthQuery\.cs

Create

```text
Port for showing health.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthCheck\.cs

Create

```text
Checks one connection and records the verdict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/IConnectionHealthCheck\.cs

Create

```text
Port for the check on request, the refresh and the pass.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/StaleConnectionHealthPass\.cs

Create

```text
Keeps connections fresh.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/IStaleConnectionHealthPass\.cs

Create

```text
Port for the prober.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthService\.cs

Extend

```text
Removed: became the three classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/IConnectionHealthService\.cs

Extend

```text
Removed with it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Three scoped registrations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthServiceTest\.cs

Extend

```text
Removed: split by class, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthQueryTest\.cs

Create

```text
Rows of showing health.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthCheckTest\.cs

Create

```text
Rows of checking and recording.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/StaleConnectionHealthPassTest\.cs

Create

```text
Rows of the pass.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/ConnectionHealthAtThePortTest\.cs

Create

```text
Takes the host rows that move.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice08HealthThatChecksItselfScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice08HealthThatChecksItselfSpecifications\.cs

Extend

```text
Removed with it; until then wraps the successor.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses the line of Slice08.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

```text
Successor named; one new row: health that cannot be recorded does not fail the refresh.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Names the successor classes.
```

docs\/product\/architecture\/brief\.md

Extend

```text
Names the successor classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/LeafUnitMetricsFollowTheRefreshTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionHealthSingleWriterArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembershipArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationOAuthAndHealthLayoutArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/UpperUnitUpdaterTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ConnectionHealthController\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Background\/ConnectionHealthProber\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/UpdateServiceBase\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/ConnectionHealth\/ConnectionHealthScenario\.cs

Create

```text
Shared set-up of the three test classes split from ConnectionHealthServiceTest.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Tests.Acceptance.ConnectionHealth|FullyQualifiedName~TrackerIntegration.Application.ConnectionHealth|FullyQualifiedName~TeamUpdaterTest|FullyQualifiedName~UpperUnitUpdaterTest|FullyQualifiedName~ChangedAddressSignsOutTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ConnectionHealthSingleWriterArchUnitTest|FullyQualifiedName~Architecture.TrackerIntegration|FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest|FullyQualifiedName~DependencySingleDecisionArchUnitTest|FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

None.

None.

#### Public oracle

```text
ConnectionHealthService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, ConnectionHealthProber runs one pass over two connections of which the first fails: in its connector, in its claim, or in the save of its verdict.
```

```text
Before: the list test fails and names ConnectionHealthService.cs, and the pass tests succeed. After: both pass; the second connection reads Healthy.
```

```text
A claim taken outside the guard: the row where the claim throws fails, the second connection stays Unknown. One database context shared by the pass: the row where the verdict cannot be saved fails the same way.
```

##### Promises

P2

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
ConnectionHealthQuery : IConnectionHealthQuery (folder of today, scoped) holds GetHealthAsync, HealthOf(connection), LacksAWorkingSignIn and Describe. It only reads.
```

```text
ConnectionHealthCheck : IConnectionHealthCheck (scoped) holds TestConnectionAsync, RecordRefreshSucceededAsync, RecordRefreshFailedAsync, ClaimAndCheckAsync (today the private ClaimAndAsk), ClassifyAsync, RecordAsync and StateFor. It is the only class that writes a verdict.
```

```text
ConnectionHealthCheck has six parameters, two more than the plan listed: IConnectionReader, because the connection is read only after the claim is won and for a test on request, and IConnectionHealthQuery, because a test on request answers with the health as shown. Still three classes and under the limit. A controller that calls check and then query was rejected: the coming GraphQL field would have to repeat it.
```

```text
StaleConnectionHealthPass : IStaleConnectionHealthPass (scoped) holds RefreshStaleVerdictsAsync and AskHowItIs: one new scope per connection, IConnectionHealthCheck taken from it, claim and check inside the guard, nothing logged when the pass is cancelled.
```

```text
Callers: ConnectionHealthController takes IConnectionHealthQuery and IConnectionHealthCheck, UpdateServiceBase asks for IConnectionHealthCheck, ConnectionHealthProber for IStaleConnectionHealthPass. The double registration of the class and its interface becomes three plain scoped ones.
```

```text
Trap, one failed check must not end the pass: held by StaleConnectionHealthPass. Today only host tests prove it. OneConnectionThatFailsDoesNotStopTheOthersTest adds four rows without a host, driven through ConnectionHealthProber, whose name survives the split: a connector that throws; a claim that throws; a verdict that cannot be saved (needs its own context); a pass that starts while the host stops. In the first three the first connection fails and the second reads Healthy. For the claim, a command interceptor on the harness database makes the first claiming update fail with an exception that is not a DbUpdateException, since the claim itself treats that one as a lost race.
```

```text
ConnectionHealthSingleWriterArchUnitTest today lets ConnectionHealthService depend on the verdict. Check and query both need that, so the exemption names both, and a new row in the same class proves from the compiled code that the query calls no verdict constructor or setter and no writing or claiming method of the repository. The rule gets no looser.
```

```text
Other lists. Membership and layout name the three classes and their interfaces. The rule that connections are not read through a repository, and the rule that repositories are asked by name, get one case for each of the three classes. Lists of exceptions name only what needs them: the four boundary edges become six rows with the same targets (check: ConnectionSecrets, ICryptoService, the verdict repository and its base; query: the verdict repository and its base), and the list of services that keep their own records in TrackerIntegrationModuleBoundariesArchUnitTest names check and query. The exemption in DependencySingleDecisionArchUnitTest is about stored Features and generic repositories, which no successor uses: ConnectionHealthService leaves it and nothing takes its place. The two edges in TrackerIntegrationMembershipArchUnitTest name the check.
```

```text
Tests after the split is green: ConnectionHealthServiceTest is split by class into ConnectionHealthQueryTest, ConnectionHealthCheckTest and StaleConnectionHealthPassTest, a file only for a class that has rows. The helper that builds ConnectionHealthCheck gives it a real ConnectionHealthQuery over the same doubles, so no assertion changes.
```

```text
Slow tests, Slice08HealthThatChecksItself, refresh rows. After a check, on a connection nobody checked, after a failure, same stored row, and broken sign-in: move to ConnectionHealthAtThePortTest. Stopped refresh: deleted, TeamUpdaterTest.TriggerUpdate_Cancelled_TellsConnectionHealthNothing proves it. Health that cannot be recorded: one new row in TeamUpdaterTest, none exists there.
```

```text
Slow tests, Slice08, pass rows: the rows for a connector that throws, a verdict that cannot be written and a stopping host are deleted, the new support file proves them. The other eleven move to ConnectionHealthAtThePortTest through ConnectionHealthProber, on in-process SQLite. The row for two replicas keeps two scopes and the real claim.
```

```text
Slow tests, Slice08, the two Azure DevOps rows: both go to the port with the real connector. Without an address it needs no network. The other one calls dev.azure.com today; it uses a closed port on this machine instead, so no test leaves it. If the connector does not accept such an address, stop and report rather than keep the outside call.
```

```text
When its last row has left, Slice08 is deleted and its line leaves HostUsersStillToMove. The route itself stays covered by Slice05AnyBrokenCredential.
```

##### Constraints

None.

##### Reuse

ConnectionCheck

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/ConnectionCheck\.cs

CreateNew

```text
Validates a proposed connection before it is saved; it keeps no verdict. The names stay apart as ConnectionCheck and ConnectionHealthCheck.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
The file holds one type, and the pure move is the slice itself, in its own commit.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

ConnectionHealthQuery

\(IConnectionReader\, ConnectionHealthVerdictRepository\, IOAuthCredentialReader\)

ConnectionHealthCheck

\(IConnectionReader\, ConnectionHealthVerdictRepository\, IWorkTrackingConnectorFactory\, ICryptoService\, ILighthouseClock\, IConnectionHealthQuery\)

StaleConnectionHealthPass

\(IConnectionReader\, ConnectionHealthCadence\, ILighthouseClock\, IServiceScopeFactory\, ILogger\<StaleConnectionHealthPass\>\)

##### Laws

###### L2

```text
Within one pass, a connection that fails changes nothing for the connections after it.
```

Invariant

Application

StaleConnectionHealthPass

###### Treatment

Finite

###### Cases

```text
The connector throws.
```

```text
The claim throws.
```

```text
The verdict cannot be saved.
```

```text
The host is stopping: nothing is asked and nothing is reported.
```

```text
Four distinct ways a check ends without a verdict.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/ConnectionHealth\/OneConnectionThatFailsDoesNotStopTheOthersTest\.cs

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

###### Y2

Stressor

```text
Several connections are checked in one pass and one save fails.
```

```text
Every other connection gets its verdict.
```

```text
The failed one keeps its old state and one warning names it.
```

```text
A shared context that carries the broken row into the next save.
```

```text
Checks still run one after another, as today.
```

StaleConnectionHealthPass

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthSignIn\.cs

Create

```text
Start and complete a sign-in.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthSignIn\.cs

Create

```text
Port for the controller.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCallbackAddress\.cs

Create

```text
Callback address.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/StoredOAuthGrant\.cs

Create

```text
Save and disconnect.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IStoredOAuthGrant\.cs

Create

```text
Port for the controller and the sign-in.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/FreshOAuthToken\.cs

Create

```text
Renewal and its lock.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IFreshOAuthToken\.cs

Create

```text
Port for the tracker sign-in.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/SignInConnections\.cs

Create

```text
Finds the connection or refuses, for both users.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthService\.cs

Extend

```text
Removed: became the four classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/OAuth\/IOAuthService\.cs

Extend

```text
Removed with it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthServiceTest\.cs

Extend

```text
Removed: split by class, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthSignInTest\.cs

Create

```text
Rows of start and complete.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/StoredOAuthGrantTest\.cs

Create

```text
Rows of disconnect; one credential per connection on in-process SQLite.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/FreshOAuthTokenTest\.cs

Create

```text
Rows of the renewal.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/SigningInAtThePortTest\.cs

Create

```text
A provider added by registration.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Connections\/OAuthWireContractTest\.cs

Create

```text
The HTTP answers of connect, callback and disconnect, with the 400 for a changed state.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/OAuthControllerTest\.cs

Create

```text
Callback with an error or without a code.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OAuthControllerIntegrationTest\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OAuthCallbackCsrfIntegrationTest\.cs

Extend

```text
Removed: OAuthWireContractTest holds its row.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OAuthProviderAbstractionIntegrationTest\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses the lines of the moved classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostPerFixtureGuardTest\.cs

Extend

```text
Loses the moved classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Extend

```text
Rows equal on both databases go.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Names the successor classes.
```

docs\/product\/architecture\/brief\.md

Extend

```text
Names the successor classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/AdoOAuthWriteConsent\/AdoOAuthWriteConsentTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/JiraOAuthWriteConsent\/JiraOAuthWriteConsentTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/SecretOnAddressChange\/ChangedAddressSignsOutTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationMembership\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationModuleBoundariesArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TrackerIntegrationOAuthAndHealthLayoutArchUnitTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Auth\/WorkTrackingAuthStrategyTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/Bug5023JiraRefreshRotationTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthRefreshSingleFlightTest\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestAuthStrategyFactory\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/OAuthController\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Auth\/OAuthBearerAuthStrategy\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/TrackerIntegrationModule\.cs

Extend

```text
Names a type that is split; takes the successor it uses. Assertions unchanged.
```

Scripts\/examine\/address\-change\-show\.cs

Extend

```text
Takes IOAuthSignIn; its output stays the same.
```

Scripts\/test\-selection\/test\-path\-classifier\.sh

Extend

```text
Its sample path follows the renamed file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthScenario\.cs

Create

```text
Shared set-up of OAuthSignInTest, StoredOAuthGrantTest and FreshOAuthTokenTest, only when the three need the same set-up.
```

docs\/product\/architecture\/adr\-010\-oauth\-single\-flight\-refresh\.md

Extend

```text
Names FreshOAuthToken as entry point and owner of the lock.
```

docs\/product\/architecture\/adr\-011\-oauth\-popup\-flow\.md

Extend

```text
Names StoredOAuthGrant as the owner of the update in place.
```

docs\/product\/architecture\/adr\-007\-oauth\-provider\-registry\.md

Extend

```text
The rule for a third provider names the successor classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Tests.Acceptance.OAuthTokens|FullyQualifiedName~TrackerIntegration.Application.OAuth|FullyQualifiedName~WorkTrackingAuthStrategyTest|FullyQualifiedName~JiraOAuthWriteConsentTest|FullyQualifiedName~AdoOAuthWriteConsentTest|FullyQualifiedName~ChangedAddressSignsOutTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~OAuthWireContractTest|FullyQualifiedName~Architecture.TrackerIntegration|FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest|FullyQualifiedName~DependencySingleDecisionArchUnitTest|FullyQualifiedName~TestHostUseGuardTest|FullyQualifiedName~TestHostPerFixtureGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
Scripts/examine/examine-feature address-change-show
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/OneRenewalForCallersAtTheSameTimeTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/RenewingAndEndingASignInTest\.cs

None.

None.

#### Public oracle

```text
OAuthService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, two callers in one scope, each with a sign-in strategy of its own, ask for a token that has expired, with the classes registered as the module registers them.
```

```text
Before: the list test fails and names OAuthService.cs, and the renewal tests succeed. After: both pass; the provider is asked for a new token once and both callers get it.
```

```text
FreshOAuthToken registered as transient: each strategy gets its own instance with its own lock, the provider is asked twice and the renewal test fails.
```

##### Promises

P3

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
OAuthSignIn : IOAuthSignIn (folder of today, scoped) holds InitiateAsync, CompleteAsync and BuildFlowContext, which decrypts before it works out the callback address, as today.
```

```text
OAuthCallbackAddress (same folder, scoped, no interface) holds the base address rule and the callback path. Only OAuthSignIn uses it.
```

```text
StoredOAuthGrant : IStoredOAuthGrant (same folder, scoped) holds saving a completed sign-in and DisconnectAsync. OAuthController calls disconnect on it directly, so OAuthSignIn needs no method that only passes on.
```

```text
FreshOAuthToken : IFreshOAuthToken (same folder, scoped) holds the lock per connection, RefreshWindow, EnsureFreshTokenAsync, LoadValidCredentialOrThrow, IsTokenFresh, PerformRefreshAsync and MarkRefreshFailedAndThrowAsync. OAuthBearerAuthStrategy takes only this one.
```

```text
The refusal for an unknown connection is needed by OAuthSignIn and FreshOAuthToken. It moves once, as an internal static extension of IConnectionReader in SignInConnections.cs of the same folder, with the same exception type, text and parameter name.
```

```text
Trap, one renewal: FreshOAuthToken is scoped like OAuthService. One instance is proven by OAuthRefreshSingleFlightTest, OAuthCredentialConcurrentLoadTest and OAuthServiceTest. Nothing proves the lifetime. New row in OneRenewalForCallersAtTheSameTimeTest, with the module's own registrations: one scope, and two OAuthBearerAuthStrategy objects, each built with ActivatorUtilities.CreateInstance from that scope, so each resolves its token service for itself. Both ask while the provider holds the first renewal open; the provider is then released and was asked once, and both requests carry the same token.
```

```text
That row needs no new type name: the strategy takes IOAuthService today and IFreshOAuthToken after the split, and the test names neither. So it is written and approved before the split and never edited. Resolving the strategy from the scope, or through the factory for tracker sign-in, is wrong here: both hand out one scoped strategy with one token service, and a transient registration would go unnoticed. The deliberate break is a transient registration, of IOAuthService before the split and of IFreshOAuthToken after it. The lock covers one scope, today and after; callers in two scopes can each renew, and this Story does not change that.
```

```text
Trap, default options: no OAuthRefreshOptions is registered, so the container takes the constructor without them. New row in the same file: with nothing registered, a second caller waits for a running renewal, which the test releases, and gets the token instead of a refusal.
```

```text
Trap, tokens reach the store in plain text and are protected there once: StoredOAuthGrant and FreshOAuthToken hand plain text to IOAuthCredentialStore. Proven by Bug5023JiraRefreshRotationTest and two container rows. No test is missing.
```

```text
Lists. Membership and layout name every successor and interface, and SignInConnections. The rule that connections are not read through a repository gets one case each for OAuthSignIn, OAuthCallbackAddress, StoredOAuthGrant, FreshOAuthToken and SignInConnections. Lists of exceptions name only what needs them: the ICryptoService edge names OAuthSignIn and FreshOAuthToken, and the UnreadableSecretException edge names FreshOAuthToken. OAuthService leaves the exemption in DependencySingleDecisionArchUnitTest and nothing takes its place, since no successor uses stored Features or a generic repository.
```

```text
Tests after the split is green: OAuthServiceTest is split by class into OAuthSignInTest, StoredOAuthGrantTest and FreshOAuthTokenTest. The helper that builds OAuthSignIn gives it a real StoredOAuthGrant and a real OAuthCallbackAddress over the same mocks of the store, the configuration and the request, so the CompleteAsync rows still check the stored credential and no assertion changes. The crafter makes OAuthScenario, one shared set-up for the three classes, only when they need the same set-up.
```

```text
Slow tests, OAuthControllerIntegrationTest. One HTTP contract test, OAuthWireContractTest, with one host for the class, takes: connect with 200, 401, 403 without premium and 403 without admin right; the redirect after a completed callback, with its check that the stored credential is valid; the callback with a changed state, which answers 400 with "invalid state" and stores no credential; and disconnect with 204. The rows for an error from the provider and for neither code nor error become unit tests of OAuthController. The callback without a provider in the address is deleted, since the contract row sends exactly that. The unique-index row moves to in-process SQLite. The state after disconnect is deleted, OAuthServiceTest.DisconnectAsync proves it.
```

```text
Slow tests, OAuthCallbackCsrfIntegrationTest: its only row is the same as the changed-state row of OAuthControllerIntegrationTest. The contract row above keeps both, answer and nothing stored, with the real state issuer; the class is deleted. OAuthProviderAbstractionIntegrationTest moves to the port with a stub provider added to the registrations. Their lines leave the host lists.
```

```text
Slow tests, OAuthCredentialReadsParityOnBothProvidersTests: protected once and kept byte for byte stay, they are about the stored column. The rows that only find or list credentials are deleted once an in-process row proves each of them.
```

```text
Callers outside the backend projects: Scripts/examine/address-change-show.cs starts its sign-in on the service and takes IOAuthSignIn instead. Scripts/test-selection/test-path-classifier.sh names the path of OAuthService.cs as a sample of shared code and names OAuthSignIn.cs instead. The whole of Scripts was searched for the five types; nothing else names the three that are removed.
```

```text
Traps no test notices today, found by reading: a disconnect of a connection that has no stored sign-in ends without an error; a renewal that is cancelled leaves the stored sign-in valid, and the next request renews it; a renewal hands the directory (tenant) of the connection to the provider. RenewingAndEndingASignInTest holds one row for each and is written before the split, with the module's own registrations and a stub provider. It disconnects through OAuthController and asks for tokens through OAuthBearerAuthStrategy, both built with ActivatorUtilities.CreateInstance from the scope, so it names neither IOAuthService nor a successor and is never edited after approval. Each row must fail when its branch is taken out: the early return, the exception for cancellation, the tenant in the renewal.
```

```text
ADRs that name OAuthService for a rule in force today are corrected with the split, by class name only; their reasoning stays. ADR-010: FreshOAuthToken, behind IFreshOAuthToken, is the single entry point for a token and owns the lock. ADR-011: StoredOAuthGrant keeps the update in place when someone signs in again. ADR-007: a third provider needs no change in the classes that take over from OAuthService. ADR-270 is already a target. ADR-147 and ADR-151 name OAuthService only to describe the code at the time they were decided, and stay.
```

##### Constraints

None.

##### Reuse

None.

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
The file holds one type, and the pure move is the slice itself, in its own commit.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

OAuthSignIn

\(IOAuthProviderRegistry\, IConnectionReader\, ICryptoService\, IOAuthStateTokenIssuer\, OAuthCallbackAddress\, IStoredOAuthGrant\, ILogger\<OAuthSignIn\>\)

OAuthCallbackAddress

\(IServiceConfig\, IHttpContextAccessor\)

StoredOAuthGrant

\(IOAuthCredentialStore\, TimeProvider\, ILogger\<StoredOAuthGrant\>\)

FreshOAuthToken

\(IOAuthProviderRegistry\, IConnectionReader\, IOAuthCredentialStore\, ICryptoService\, TimeProvider\, ILogger\<FreshOAuthToken\>\, OAuthRefreshOptions\)\; a second one without the options uses OAuthRefreshOptions\.Default

##### Laws

###### L4

```text
Callers in one scope that need a new token for a connection at the same time cause one renewal and all get its token.
```

Invariant

Application

FreshOAuthToken

###### Treatment

Finite

###### Cases

```text
Two callers with the module's registrations.
```

```text
A second caller while the renewal is held open, with no options registered.
```

```text
The lifetime and the default options are the two things the split can lose.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OAuthTokens\/OneRenewalForCallersAtTheSameTimeTest\.cs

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

###### Y3

Stressor

```text
Providers that replace the refresh token at each renewal.
```

```text
One renewal per scope and connection.
```

```text
A caller that waits longer than the timeout is refused, as today.
```

```text
Two renewals in one scope: the second uses a spent token and signs the connection out.
```

```text
Two scopes can still renew at the same time, as today.
```

FreshOAuthToken

##### Architectural tests

None.

##### Contract tests

None.

## ADRs

None.
