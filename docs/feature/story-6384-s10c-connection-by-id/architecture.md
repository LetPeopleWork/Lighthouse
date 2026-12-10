# Architecture brief: story\-6384\-s10c\-connection\-by\-id

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The value. Two sealed records, TeamOnItsConnection and PortfolioOnItsConnection, share an abstract record base UnitOnItsConnection; one type per file in Lighthouse.Backend/Models, beside the units and the connection they hold. The shared kernel is the one place that Tracker integration (adapters included), Work Items, Flow metrics, Organisation set-up and the API may all see, and ADR-241 keeps the one resolver of an inherited setting there. Members: Connection; Unit (the base) and Team or Portfolio (the subtype); and the inherited-setting answers under the names the unit has today, so a reader changes its receiver only. All properties are get-only, never init, so a with-expression cannot pair a unit with another connection. The records compare by the references they hold, so a Moq argument built twice from the same pair matches. No interface, no factory, no container registration: callers use the constructor.
```

#### D2

```text
The value refuses a pair that does not belong together: its constructor throws ArgumentException when unit.WorkTrackingSystemConnectionId differs from connection.Id, or when either is null. The message names the unit, its stored connection id and the id it was given, says that settings would be read from another tracker, and says to read the connection by the unit's id. Two unsaved objects (both ids 0) belong together. Every place that builds a new unit for a route (create and validate of a Team or Portfolio) sets WorkTrackingSystemConnectionId before it builds the value. The check is at construction only: a settings save takes the sent settings against the old connection first and moves the unit's id last, so the value must not be used after that move.
```

#### D3

```text
Two types with a base, not one generic and not two unrelated types. A Team and a Portfolio read different defaults of the connection and a Portfolio has three settings more; connectors share inner methods across both. Epic 6455 removes both concepts: the two subtypes fold into the base and no reader changes shape. Epic 6349 layers the settings: only the base's protected connection defaults change. Nothing else is prepared for either Epic.
```

#### D4

```text
The by-id read sits where the unit is loaded from its id: the Team, Portfolio and forecast updaters, the controllers, the publishing policy, and the loop over a Team's Portfolios in WorkItemService, which loads those Portfolios itself. The nine inner services of InnerCodeTakesTheConnectionAsAParameterArchUnitTest still never ask IConnectionReader. No by-id read stands inside a per-row or per-item expression.
```

#### D5

```text
Checker per claim. No formal model: the claims are static dependencies (compiler, IL rules, EF model) and one pure rule, own value else the connection's default, over a closed set of settings; there is no shared mutable protocol, concurrency or crash window that this feature adds. Safety of the pairing: the constructor and its unit tests. Nobody reads an inherited answer from the unit: the compiler, plus one IL rule for the unit's own-value members. Read counts: statement-counting tests on relational SQLite. Schema: NoPendingModelChangesTest on both providers. code-fact is forbidden on this machine; callers were found by text search, and the compiler confirms them when a member goes.
```

#### D6

```text
The mappers that read only states and lists keep taking the unit as IWorkItemQueryOwner (WorkItemStateTransitionMapper, the two ServiceNow mappers, the Jira IssueFactory); callers pass value.Unit. Only code that reads the connection or an inherited setting takes the value. This keeps the type swap to what needs it.
```

### Constraints

#### K1

```text
Behaviour-free: no API route, DTO shape, response, event, snapshot value, E2E, foreign key, cascade or schema changes. NoPendingModelChangesTest is green and unmodified on SQLite and PostgreSQL after every mapping edit. No rule or list is loosened.
```

#### K2

```text
The connection handed to a refresh is the tracked one, from the scope whose save ends that refresh. The Jira refresh adds missing predefined fields to it and relies on that save.
```

#### K3

```text
Each slice's oracle file is frozen once approved, so it names members that a later slice removes or re-signs as text (reflection, IL), and takes services and controllers from the harness container (ActivatorUtilities) rather than calling a constructor a later slice widens.
```

#### K4

```text
The EF InMemory provider cascades tracked rows only; every row about the database cascade, foreign keys or read counts runs on relational SQLite in ServicePortHarness. No test of this feature starts a host or a container.
```

#### K5

```text
Reads, unit and connection statements per round: Team refresh 36+4N before, at most 13+N after, plus 4 per further connection whose Portfolio needs a Feature default size; Portfolio refresh 36 to at most 13; forecast round 7 to at most 5; metrics page with estimates 4 to 5; saving settings on the same connection at most 12. IConnectionReader.Find costs 4 statements each time it is asked, also for a connection already tracked, so it is asked once per round and handed on. A save that moves the unit to another connection may ask once more (4 statements): it answers from two connections.
```

#### K6

```text
Maintainer 2026-12-10, M1 option a: a unit together with its connection answers inherited settings (new small value, Team on its connection and Portfolio on its connection); ADR-241 rule 4 is amended in C2. Source: design/feature-b-recut.md and the maintainer decisions in feature-delta.md.
```

#### K7

```text
Design (closed, re-cut 2026-12-10): a connector gets the connection as one value, the unit on its connection, not by looking it up itself and not as a second parameter everywhere; the by-id read sits at the entry points only, never in the inner services.
```

#### K8

```text
Order: C1 before C2 (in C1 the new value passes a settings question to the unit, so there is one computation, then C2 moves it); C3 after C2, so no reader left on the unit would answer no setting unseen. Feature B is delivered, including the M2 fix of child-item estimates.
```

#### K9

```text
Rigor thorough for all three slices (maintainer 2026-12-05). No schema change: the mapping states one connection, many units, no navigation, foreign key WorkTrackingSystemConnectionId, cascade delete, as today by convention.
```

#### K10

```text
Lens of Epic 6455 and Epic 6349: the new value is what Epic 6349 will change instead of 97 readers; nothing is invested in what Epic 6455 deletes.
```

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

agreement

```text
No wire, stored or cross-deployable contract changes: the tracker ports and their five adapters ship in one assembly and change in the same commit, and no DTO or column changes.
```

contract_tests

```text
Every producer and consumer of the changed ports is in one deployable and changes in the same commit; routes and DTOs are unchanged and their wire contract tests stay.
```

### Boundaries

```text
The Team, Portfolio and forecast refresh entries (TeamUpdater, PortfolioUpdater, ForecastUpdater) and the settings, metrics, child-items and connection-save routes
```

#### Driven ports

```text
IWorkTrackingConnector, IFeatureSource and IIncrementalSource: fetch for a unit on its connection
```

```text
IConnectionReader: a connection by id, tracked; and as stored, untracked
```

```text
IUnitReader: a unit by id, without its connection
```

```text
Entry points depend on IUnitReader and IConnectionReader; inner services and connectors depend only on the value in Models; Models depends on neither port
```

#### Failures

##### B1

```text
A value is built from a unit and a connection whose ids differ
```

Refusal

```text
ArgumentException naming the unit, the connection id it stores and the one it was given
```

### Observations

```text
What each tracker fetch, refresh, settings answer, metric row and connection save gives its caller
```

NUnit outcome of the behaviour tests

```text
Where the connection was read from; that is seen by the IL rules, the EF model and the read counts
```

```text
Which compiled types read the connection or an own value from a Team or Portfolio, and which navigations the EF model holds
```

Offenders named by type\, or none

```text
A read through reflection, a cast to dynamic, or outside the production assembly
```

```text
How many statements one round sends that read Teams, Portfolios, or a connection with its options, fields and mappings
```

Integer per round

```text
Which caller sent the statement
```

### Equality

behaviour

```text
Two builds are equal when every refresh, settings answer, metric, child item and connection save gives the same observable result for the same stored rows and tracker payload
```

### Constructors

TeamOnItsConnection

TeamOnItsConnection\(Team team\, WorkTrackingSystemConnection connection\)

PortfolioOnItsConnection

PortfolioOnItsConnection\(Portfolio portfolio\, WorkTrackingSystemConnection connection\)

### Laws

#### L1

```text
A unit on its connection answers each inherited setting with the own value while the unit owns it, else with the default its connection holds for that level, else with none.
```

Invariant

Domain

UnitOnItsConnection

##### Treatment

Finite

###### Cases

```text
Estimation, Parent sources, Dependency Field, Size Estimate Field and Feature Owner Field, each own and each following
```

```text
Own with no value stays none although the connection has a default
```

```text
A Team never reads the Portfolios default, and a Portfolio never the Teams default
```

```text
A closed set of five settings and two sources; the existing settings tests list every member.
```

##### Evidence

None.

#### L2

```text
A value exists only for a unit and the connection whose id the unit stores.
```

Invariant

Domain

UnitOnItsConnection

##### Treatment

Finite

###### Cases

```text
Same id: built
```

```text
Other id: refused, naming both ids
```

```text
Both unsaved: built
```

```text
Three cases cover the one comparison.
```

##### Evidence

None.

#### L3

```text
The number of statements that read units and connections in a round does not depend on how many rows, items or Features the round handles.
```

Invariant

Application

TeamUpdater\, WorkItemService and the metrics and child\-items routes

##### Treatment

Finite

###### Cases

```text
One Feature that needs a default size against six
```

```text
One row against six
```

```text
Portfolios on one connection against two connections
```

```text
Growth shows between one and many; a broad generator would only repeat the same loop.
```

##### Evidence

None.

#### L4

```text
Saving a connection refreshes exactly the units whose fetch fingerprint differs between the connection as stored before and as stored after.
```

Invariant

Application

ConnectionSaveService

##### Treatment

Finite

###### Cases

```text
A changed field definition: its units refresh
```

```text
A changed name only: none
```

```text
Units of another connection: none
```

```text
The trap is one tracked read; one changed and one unchanged save show it.
```

##### Evidence

None.

### Refuted

```text
Reading the connection with IConnectionReader.Find before and after the save gives the fetch comparison what it needs
```

```text
Find is tracked: both reads hand back the same edited instance
```

```text
Rename a field reference on a connection: before equals after, so no unit is refreshed
```

```text
Every type that reads the connection of a unit today can read it by id itself
```

```text
Refinement's Application may reach no Tracker integration type (RefinementModuleBoundariesArchUnitTest), and that list only shrinks
```

```text
RefinementViewQuery taking IConnectionReader is named by that rule; its two controllers read the connection instead
```

### Claims

#### C1

```text
No reader can get an inherited answer from a unit alone
```

```text
A setting silently reads as not set: no estimates, wrong parents, no owner
```

UnitOnItsConnection

```text
A stored unit and the connection with the id it stores
```

TeamOnItsConnection and PortfolioOnItsConnection

Connectors\, fetch fingerprint\, settings DTOs and refusals\, estimates\, flow metrics

```text
Settings, metric and fetch answers, and a compile error for a reader without a connection
```

```text
Reflection, or passing a made-up default to the unit member that takes one; the IL rule names every caller of those members outside the value
```

### States

Admitted

```text
A unit paired with the connection whose id it stores
```

None.

Excluded

```text
A unit paired with another connection
```

UnitOnItsConnection

Excluded

```text
A unit that holds its connection as an object
```

LighthouseAppContext

Admitted

```text
A create or save request that names a connection that is not stored: answered as today, with no connection handed to the refusals
```

OwnerSettingRefusals

### Models

None.

### Closure

```text
unit on its connection
```

Safety

Pass

DesignedNotBuilt

```text
Constructor check, compile errors for removed members, IL rules
```

##### Evidence

None.

```text
unit on its connection
```

Inhabitation

Pass

DesignedNotBuilt

```text
Every entry point loads a unit by id and its connection by the id the unit stores; the foreign key is required, so the connection exists
```

##### Evidence

None.

```text
unit on its connection
```

PublicReachability

Pass

DesignedNotBuilt

```text
Refresh entry -> value -> connector port; route -> value -> DTO, metric or refusal; connection save -> stored read -> fingerprint
```

##### Evidence

None.

```text
unit on its connection
```

Liveness

Pass

DesignedNotBuilt

```text
Not claimed: no waiting, retry or progress condition is added
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Data that came with a loaded unit is now asked for inside a loop
```

```text
Reads per round do not grow with rows
```

```text
One read per distinct connection
```

```text
A read per row, item or Feature
```

```text
The counting rows of S3
```

reviewer S3

#### Y2

Stressor

```text
The connection of a refresh is read in another scope or untracked
```

```text
The predefined fields a Jira refresh adds are saved
```

```text
none
```

```text
The added fields are lost without an error
```

```text
The tracked-connection row of S3
```

crafter S3

#### Y3

Stressor

```text
A connection is deleted while one of its units is being read
```

```text
Deleting a used connection is refused; a cascade removes the unit too
```

```text
A null read by id ends the round like a unit that is gone
```

```text
A null reference error, or a refresh without a connection
```

```text
Handled at each entry point next to the check for a missing unit
```

crafter S3

#### Y4

Bypass

```text
A test sets the connection id but not the connection, or the other way round
```

```text
The helper StoredOn sets both
```

```text
none
```

```text
A test that passes over a pair the product refuses
```

```text
UnitOnAConnection sets the id from S1 on; the constructor refuses the rest
```

crafter S1

#### Y5

SinglePointOfFailure

```text
UnitOnItsConnection holds every inherited answer
```

```text
One rule, pinned setting by setting
```

```text
none
```

```text
Two places that answer
```

```text
The IL rule of S2
```

crafter S2

### Architectural tests

#### T1

```text
No navigation from Team or Portfolio to their connection, and the list of navigations into another context loses exactly those two lines
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest
```

#### T2

```text
The kernel catalogue lists the three new Models types, owned by Organisation set-up and held back only by measured blockers
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogueArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~KernelCatalogueArchUnitTest
```

#### T3

```text
Inner services never ask the connection reader, and only listed inner types read the connection of a unit until none does
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~InnerCodeTakesTheConnectionAsAParameterArchUnitTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IFeatureSource\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IIncrementalSource\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/DependencySourceSelector\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ITeamDataService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamDataService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourceRefreshAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice02JiraCloudTeamDeltaSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice03AmbiguityRefusalSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice02SeeWhatIsRunningSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice03HowLongHasItBeenGoingSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04CancellationReachProbe\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice07TheQueueReadsLikeAQueueSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice08HealthThatChecksItselfSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsCancellationGranularityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsFetchRefusalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsHistoryReadTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsIncrementalSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsRawListsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardOriginalNamesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraCancellationGranularityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyLinkTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraFieldLookupTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIssuesPerRequestTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraNamedDependencyLinkTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesRefusedListTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentReadingsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraPartialHistoryDatingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshOriginalNamesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshRefusalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ConnectorsAreHandedAUnitOnItsConnectionTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Scan the compiled production code, and refresh a Team through TeamUpdater over a relational SQLite database, once with one Feature that needs a default size and once with six
```

```text
No member of the tracker ports, IWorkItemService or ITeamDataService takes a bare Team or Portfolio; no type of Tracker integration and not FetchFingerprint reads the connection from a unit; both refreshes send the same number of unit and connection reads. Today the first two checks fail and name the port members and the five connectors
```

```text
Leave one port member on Portfolio, let one connector read the connection from the unit again, or read the connection per Feature: each turns a row red with its name
```

##### Promises

P2

P3

P5

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
Signatures that change. Team to TeamOnItsConnection: IWorkTrackingConnector.GetWorkItemsForTeam and ValidateTeamSettings; IIncrementalSource.SweepWorkItemsForTeam and GetWorkItemsForTeam; ITeamDataService.UpdateTeamData; IWorkItemService.UpdateWorkItemsForTeam. Portfolio to PortfolioOnItsConnection: IWorkTrackingConnector.ValidatePortfolioSettings; IFeatureSource.GetFeaturesForPortfolio and GetParentFeaturesDetails; IIncrementalSource.SweepFeaturesForPortfolio, GetFeaturesForPortfolio and SweepParentFeatures; DependencySourceSelector.ReadsTheTrackersOwnLink and TheDependenciesOf; IWorkItemService.UpdateFeaturesForPortfolio. IWorkItemQueryOwner or Portfolio to UnitOnItsConnection: FetchFingerprint.For, and the private connector and WorkItemService methods that read the connection or an inherited setting (Azure DevOps sweep, revisions, fields and parent readings; Jira issue query, additional fields, parent positions; CSV row, transition and reader methods). FetchFingerprint matches PortfolioOnItsConnection where it matches Portfolio today.
```

```text
Where the value is built: TeamUpdater and PortfolioUpdater from the unit they load (the connection still comes from the loaded unit, so it is the tracked one of the refresh scope and no read is added); the two validate routes from the connection they already read; ConnectionSaveService from the untracked units; and WorkItemService for each other Portfolio of a Team, as a Lazy value beside the existing Lazy list of Teams, built only when a Feature needs a default size, so S3 can make that one read per connection without touching the loop again.
```

```text
The value's settings members pass the question on to the unit in this slice, so there is one computation. Connectors, FetchFingerprint and WorkItemService ask the value from now on and do not change again in S2.
```

```text
The rule on inner code: FetchFingerprint leaves its list; WorkItemService stays until S3 because it builds the value of the other Portfolios from the loaded unit. Test helper: StoredOn also sets the unit's connection id, or the value would refuse nearly every test's pair, and one new member OnItsConnection on Team and on Portfolio returns the value.
```

```text
Scripting the swap in about 118 test files, in one Python script the crafter keeps in its scratchpad: (1) on lines that call or set up one of the changed members, It.IsAny of Team or Portfolio becomes It.IsAny of the value; (2) a bare unit argument gets .OnItsConnection; (3) an It.Is predicate reads value.Team or value.Portfolio; (4) a fake connector's overrides take the new parameter type. Then build, and fix by hand only what the compiler names. A listed test file that needs no change stays untouched. Live-connector tests are edited too, so they compile, and are not run.
```

##### Constraints

None.

##### Reuse

UnitOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

CreateNew

```text
No existing type pairs a unit with its connection; IWorkItemQueryOwner is the unit itself, and a second connection parameter would touch every inner method and leave settings unanswered.
```

TeamOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

CreateNew

```text
No existing type pairs a unit with its connection; IWorkItemQueryOwner is the unit itself, and a second connection parameter would touch every inner method and leave settings unanswered.
```

PortfolioOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

CreateNew

```text
No existing type pairs a unit with its connection; IWorkItemQueryOwner is the unit itself, and a second connection parameter would touch every inner method and leave settings unanswered.
```

IWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IWorkTrackingConnector\.cs\:11

Extend

```text
Same port or adapter; only the parameter type changes.
```

IFeatureSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IFeatureSource\.cs\:10

Extend

```text
Same port or adapter; only the parameter type changes.
```

IIncrementalSource

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IIncrementalSource\.cs\:10

Extend

```text
Same port or adapter; only the parameter type changes.
```

AzureDevOpsWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnector\.cs\:30

Extend

```text
Same port or adapter; only the parameter type changes.
```

CsvWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnector\.cs\:15

Extend

```text
Same port or adapter; only the parameter type changes.
```

JiraWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:21

Extend

```text
Same port or adapter; only the parameter type changes.
```

LinearWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnector\.cs\:17

Extend

```text
Same port or adapter; only the parameter type changes.
```

ServiceNowWorkTrackingConnector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnector\.cs\:16

Extend

```text
Same port or adapter; only the parameter type changes.
```

UnitOnAConnection

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:11

Extend

```text
The one helper every test goes through since feature B; it gains the id and the value.
```

UnitOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:1

CreateNew

```text
No existing type pairs a unit with its connection.
```

TeamOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

CreateNew

```text
No existing type pairs a unit with its connection.
```

PortfolioOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

CreateNew

```text
No existing type pairs a unit with its connection.
```

UnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs\:1

CreateNew

```text
No test covers the value yet; every row also proves the refusal of a pair that does not belong together.
```

DependencySourceSelector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/DependencySourceSelector\.cs\:24

Extend

```text
Existing owner; only what it takes or asks changes.
```

IWorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs\:5

Extend

```text
Existing owner; only what it takes or asks changes.
```

ITeamDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ITeamDataService\.cs\:5

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamDataService\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Extend

```text
Existing owner; only what it takes or asks changes.
```

FetchFingerprint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:19

Extend

```text
Existing owner; only what it takes or asks changes.
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:20

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:24

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Extend

```text
Existing owner; only what it takes or asks changes.
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

InnerCodeTakesTheConnectionAsAParameterArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs\:19

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:40

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FeatureSourceCapabilityArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:20

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FeatureLevelSettingsInRecordsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:37

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:57

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

RemoveLevelAboveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs\:36

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:49

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:61

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:64

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:57

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:36

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:14

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

BehaviourSettingsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs\:42

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

PortfolioBlockedHistoryAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs\:36

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ConnectionDefaultsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:52

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ConnectionFieldChangeAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs\:44

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DeliverySourceRefreshAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourceRefreshAcceptanceTest\.cs\:17

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DependenciesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs\:34

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice00OneForecastPerBatchScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:50

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FasterUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:56

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FastWithManyFeaturesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:41

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice06SizeWarningInTheLogScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs\:27

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ManualSortingAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:36

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

PortfolioDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:27

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

QuietWriteBackAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:44

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice05CancelAllScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs\:31

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowTeamSyncAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs\:32

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

SkipUnchangedForecastsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:47

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice04CancellationReachProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04CancellationReachProbe\.cs\:38

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TaskManagerHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs\:47

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TeamDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs\:27

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

S16\_ValidateEndpointAccessTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs\:22

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FeatureWipWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

UnmappedItemTypeWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs\:33

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DemoDataFactoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DemoDataReferenceIdUniquenessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ConnectionDefaultsUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ParentSourcesOnTheRecordAndOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

OwnersWhoseFetchMovedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs\:9

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsCancellationGranularityTest\.cs\:21

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsDependencyRelationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs\:27

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsFetchRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsFetchRefusalTest\.cs\:30

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsHistoryReadTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsHistoryReadTest\.cs\:19

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsIncrementalSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsIncrementalSyncTest\.cs\:26

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsNamedRelationEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsRawListsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsRawListsTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

AzureDevOpsWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:18

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ConnectorsWithoutDependenciesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs\:18

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

CsvCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

CsvDemoJourneyWithStateMappingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs\:11

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

CsvWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:14

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraBoardOriginalNamesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardOriginalNamesTest\.cs\:15

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraBoardQueryAssemblyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs\:26

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraCancellationGranularityTest\.cs\:31

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraDependencyDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs\:21

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraDependencyLinkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyLinkTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraFieldLookupTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraFieldLookupTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraIncrementalSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs\:30

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraIssuesPerRequestTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIssuesPerRequestTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraNamedDependencyLinkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraNamedDependencyLinkTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraOriginalNamesLiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs\:19

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraOriginalNamesRefusedListTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesRefusedListTest\.cs\:14

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraParentLinkDirectionDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraParentLinkDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs\:30

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraParentReadingsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentReadingsTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraPartialHistoryDatingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraPartialHistoryDatingTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraRefreshOriginalNamesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshOriginalNamesTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraRefreshRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshRefusalTest\.cs\:18

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraScopedTokenIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:17

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:18

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs\:26

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearDependencyDogfoodTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs\:18

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearDependencyRelationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs\:20

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearFetchRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs\:26

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearWorkTrackingConnectorHistoryParsingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

LinearWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs\:10

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowCancellationGranularityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowRecordClassTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowTeamSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowTransitionHistoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs\:22

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowWorkTrackingConnectorIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ServiceNowWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorTest\.cs\:19

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DependencySourceSelectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

IncrementalSourceCapabilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DefaultSizedWorkReadsThePortfolioOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

DemoDataStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TeamDataServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs\:10

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceCsvStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceFeatureTransitionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceTransitionFallbackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemServiceTransitionSyncIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs\:22

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FetchFingerprintPinnedDigestTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:23

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

JiraReadingVersionFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:22

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:34

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

RefreshLogKeepsTheSyncModeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:31

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice01SkippedEntityLogTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:34

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TeamUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:28

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

WorkItemDomainEventsGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:17

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

TrackerPayloadSources

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs\:25

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice08HealthThatChecksItselfTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice08HealthThatChecksItselfSpecifications\.cs\:63

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice07TheQueueReadsLikeAQueueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice07TheQueueReadsLikeAQueueSpecifications\.cs\:32

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice05AnyBrokenCredentialSaysSoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs\:39

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice04StopARefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs\:37

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice03HowLongHasItBeenGoingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice03HowLongHasItBeenGoingSpecifications\.cs\:35

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice02SeeWhatIsRunningTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice02SeeWhatIsRunningSpecifications\.cs\:30

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice03AmbiguityRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice03AmbiguityRefusalSpecifications\.cs\:42

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice02ParentFromLinkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:32

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice05FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs\:16

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

Slice02JiraCloudTeamDeltaTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice02JiraCloudTeamDeltaSpecifications\.cs\:26

Extend

```text
Existing test or helper: a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

##### Impact

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IWorkTrackingConnector\.cs\:11

Changed

```text
Takes the unit on its connection.
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IFeatureSource\.cs\:10

Changed

```text
Takes the unit on its connection.
```

port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IIncrementalSource\.cs\:10

Changed

```text
Takes the unit on its connection.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnector\.cs\:30

Migrated

```text
Reads the connection and the inherited settings from the value.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnector\.cs\:15

Migrated

```text
Reads the connection and the inherited settings from the value.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnector\.cs\:21

Migrated

```text
Reads the connection and the inherited settings from the value.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnector\.cs\:17

Migrated

```text
Reads the connection and the inherited settings from the value.
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnector\.cs\:16

Migrated

```text
Reads the connection and the inherited settings from the value.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Migrated

```text
Takes or builds the value; same answers.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/TeamDataService\.cs\:7

Migrated

```text
Takes or builds the value; same answers.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:19

Migrated

```text
Takes or builds the value; same answers.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Application\/DependencySourceSelector\.cs\:24

Migrated

```text
Takes or builds the value; same answers.
```

consumer

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Migrated

```text
Takes or builds the value; same answers.
```

entry point

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:20

Migrated

```text
Builds the value and hands it on.
```

entry point

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:24

Migrated

```text
Builds the value and hands it on.
```

entry point

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Migrated

```text
Builds the value and hands it on.
```

entry point

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Migrated

```text
Builds the value and hands it on.
```

mapper

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Domain\/WorkItemStateTransitionMapper\.cs\:5

UnchangedCompatible

```text
Reads states only and keeps taking the unit.
```

test helper

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:11

Changed

```text
Sets the id too and hands out the value.
```

rule list

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:4

Changed

```text
Three rows for the new types; owner Organisation set-up.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs\:1

Migrated

```text
No test covers the value yet; every row also proves the refusal of a pair that does not belong together.
```

production code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/IWorkItemService\.cs\:5

Changed

```text
Takes or builds the unit on its connection.
```

production code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/ITeamDataService\.cs\:5

Changed

```text
Takes or builds the unit on its connection.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs\:19

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:40

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:20

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:37

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:57

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs\:36

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:49

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:61

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:64

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:57

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:36

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:14

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/BehaviourSettingsAcceptanceTest\.cs\:42

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs\:36

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:52

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionFieldChange\/ConnectionFieldChangeAcceptanceTest\.cs\:44

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/DeliverySourceRefreshAcceptanceTest\.cs\:17

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Dependencies\/DependenciesAcceptanceTest\.cs\:34

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:50

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:56

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice02JiraCloudTeamDeltaSpecifications\.cs\:26

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:41

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs\:27

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:36

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:32

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice03AmbiguityRefusalSpecifications\.cs\:42

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:27

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:44

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs\:31

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs\:32

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:47

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice02SeeWhatIsRunningSpecifications\.cs\:30

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice03HowLongHasItBeenGoingSpecifications\.cs\:35

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04CancellationReachProbe\.cs\:38

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs\:37

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice05AnyBrokenCredentialSaysSoSpecifications\.cs\:39

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice07TheQueueReadsLikeAQueueSpecifications\.cs\:32

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice08HealthThatChecksItselfSpecifications\.cs\:63

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/TaskManagerHarness\.cs\:47

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs\:27

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S16\_ValidateEndpointAccessTests\.cs\:22

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Forecasting\/FeatureWipWireContractTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnmappedItemTypeWireContractTest\.cs\:33

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Domain\/OwnersWhoseFetchMovedTest\.cs\:9

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsCancellationGranularityTest\.cs\:21

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsDependencyRelationTest\.cs\:27

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsFetchRefusalTest\.cs\:30

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsHistoryReadTest\.cs\:19

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsIncrementalSyncTest\.cs\:26

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsNamedRelationEndTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsRawListsTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:18

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ConnectorsWithoutDependenciesTest\.cs\:18

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvCancellationGranularityTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvDemoJourneyWithStateMappingTest\.cs\:11

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Csv\/CsvWorkTrackingConnectorTest\.cs\:14

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardOriginalNamesTest\.cs\:15

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraBoardQueryAssemblyTest\.cs\:26

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraCancellationGranularityTest\.cs\:31

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyDogfoodTest\.cs\:21

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraDependencyLinkTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraFieldLookupTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIncrementalSyncTest\.cs\:30

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraIssuesPerRequestTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraNamedDependencyLinkTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesLiveTest\.cs\:19

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraOriginalNamesRefusedListTest\.cs\:14

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDirectionDogfoodTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentLinkDogfoodTest\.cs\:30

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraParentReadingsTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraPartialHistoryDatingTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshOriginalNamesTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraRefreshRefusalTest\.cs\:18

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:17

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:18

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearCancellationGranularityTest\.cs\:26

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyDogfoodTest\.cs\:18

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearDependencyRelationTest\.cs\:20

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearFetchRefusalTest\.cs\:26

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorHistoryParsingTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Linear\/LinearWorkTrackingConnectorTest\.cs\:10

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowCancellationGranularityTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowRecordClassTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTeamSyncTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowTransitionHistoryTest\.cs\:22

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorTest\.cs\:19

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/TeamDataServiceTest\.cs\:10

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:16

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintAcrossTheConnectionDefaultsUpgradeTest\.cs\:22

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:23

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:22

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:34

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:31

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:34

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:28

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:17

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TrackerPayloadSources\.cs\:25

Migrated

```text
Where needed, a call or set-up of a changed member takes the unit on its connection; the asserted behaviour stays.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
New types, one per file, and a parameter type change; no touched file holds types that this change would be easier after splitting (the connectors are one type each with private nested records, and splitting them serves no line of this slice).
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

###### T4

```text
Tracker integration receives a unit only together with its connection
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/ConnectorsAreHandedAUnitOnItsConnectionTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~ConnectorsAreHandedAUnitOnItsConnectionTest
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkItemQueryOwner\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/EstimateNormalizer\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/SettingsOwnerDtoBase\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensions\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BaselineSettingsSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlockedRuleSetSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkItemEstimateDtoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/EstimationFieldSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RefinementReadinessSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingSyncTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamListSyncRawStatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensionsParentSourcesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/NewPortfolioOnItsConnectionWireContractTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemOptionsOwnerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/EstimateNormalizerEstimateOfTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OwnerSettings\.cs

Extend

None.

docs\/product\/architecture\/adr\-241\-an\-inherited\-setting\-is\-its\-own\-value\-plus\-a\-source\-and\-the\-owner\-answers\-with\-the\-effective\-value\.md

Extend

None.

ARCHITECTURE\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Scan the compiled production code for who answers an inherited setting, and open a Team metrics page through its controller over relational SQLite, with one and with six work items whose Team inherits its estimation
```

```text
Team, Portfolio, their base and IWorkItemQueryOwner have none of the moved members; only the value reads an own value or passes a default; every row shows the connection estimate, and six rows read the Team and the connection as often as one. Today the first check fails and names the members still on the unit
```

```text
Put one answering member back on the unit, read an own value in a connector, DTO or metric, answer a Team with the Portfolios default, or read the connection inside the row expression: a row turns red
```

##### Promises

P3

P5

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
Members that move from the unit to the value, name kept. Base (both levels): EffectiveEstimation, EstimationAdditionalFieldDefinitionId, EstimationUnit, UseNonNumericEstimation, EstimationCategoryValues, EstimationDefaultName, EstimationOwnedOnceTaken, TakeEstimationAsSent, ParentOverrideAdditionalFieldDefinitionId, ParentOverrideDefaultName, TheParentSourcesDefault, TheEffectiveParentSources, ParentOverrideOwnedOnceTaken, TakeParentOverrideAsSent. Portfolio: FeatureOwnerAdditionalFieldDefinitionId, FeatureOwnerFieldDefaultName, FeatureOwnerFieldOwnedOnceTaken, TakeFeatureOwnerFieldAsSent, and the same four for SizeEstimateField and DependencyField. The protected connection defaults (estimation, parent override, parent sources; dependency, size and owner field) become protected members of the value and leave the unit. IWorkItemQueryOwner loses ParentOverrideAdditionalFieldDefinitionId and TheEffectiveParentSources.
```

```text
What stays on the unit, by name: the own values (every name starts with Own, plus ParentSources, this unit's own list), the choice (EstimationSource, ParentOverrideSource, DependencyFieldSource, SizeEstimateFieldSource, FeatureOwnerFieldSource, the Follows... members and FollowsConnectionDefault), the Own... and Follow... mutators, OwnFieldIds, and StartOnConnection. The unit keeps the rule of its own value against a default, but every such member now takes the connection default as a required argument: EstimationWith, ParentOverrideWith, ParentSourcesWith, DependencyFieldWith, SizeEstimateFieldWith, FeatureOwnerFieldWith, and the OwnedOnceTaken and Take...AsSent members with one argument more. Nothing on the unit answers without one, and the private StoredSetting and StoredEstimation stay private.
```

```text
The silent mistake is stopped twice. The compiler: every name a reader uses today is gone from the unit, so a forgotten reader does not build. The IL rule in this slice's oracle: in production, the getters of the own values (the Own... columns and ParentSources) and the members that take a default are called only by the unit types themselves and by UnitOnItsConnection, TeamOnItsConnection and PortfolioOnItsConnection; today no production type outside the units calls such a getter, so the list starts at its end state. EF mapping expressions name a getter without calling it and do not count. The column attributes hold the old column names as text, because the members they took the name from are gone.
```

```text
Every reader, and what it takes now. EstimateNormalizer.EstimateOf and EstimatesOf, WorkItemEstimateDto.For, and BaseMetricsService's two estimation answers: UnitOnItsConnection. ITeamMetricsService.GetEstimationVsCycleTimeData: TeamOnItsConnection; IPortfolioMetricsService.GetEstimationVsCycleTimeData and GetFeatureSizeEstimationData: PortfolioOnItsConnection. SettingsOwnerDtoBase, TeamSettingDto, PortfolioSettingDto and the To...SettingDto, SyncTeamWithTeamSettings, SyncWithPortfolioSettings and TakeFollowableSettingsAsSent helpers: the value as receiver or argument. FetchFingerprint: its three registered names come from PortfolioOnItsConnection. Connectors, DependencySourceSelector and WorkItemService already ask the value since S1. Reports, refinement, forecasts and the list routes ask no inherited setting and stay. A controller builds the value once per request, before the rows.
```

```text
OwnerSettingRefusals.RefusalOf takes the unit on its connection for what the unit would own, and keeps the connection parameter it has for judging fields: a create that names an unknown connection passes no connection, as today, so its answer does not change. That create builds its value on an empty connection carrying the requested id, as the stage-rule check of the same controller does today, which answers none for every default.
```

```text
ADR-241, text to add under Decision rule 4 in this slice: "**Amended 2026-12-10 (Story #6384, maintainer).** The unit alone no longer answers. A unit knows its connection by id only, so the answer comes from the unit together with its connection: `TeamOnItsConnection` and `PortfolioOnItsConnection` (`Models`). The unit keeps its own value and the choice, own or inherited; the pair answers with the effective value, and building a pair from a unit and a connection it is not stored on is refused. The rule `(source, own, default) -> effective` stays one pure function. Connectors still do not know that defaults exist. A reader without the connection does not compile, where before it read "no setting"." In its header, add: "Rule 4 amended 2026-12-10 by Story #6384." ARCHITECTURE.md, section 3, Settings an owner inherits from its connection: replace "asks the owner and gets the effective value" by "asks the owner on its connection (`TeamOnItsConnection`, `PortfolioOnItsConnection`) and gets the effective value; the owner alone cannot answer", and in the ADR table row 241 replace "the owner always answers" by "the owner on its connection always answers".
```

##### Constraints

None.

##### Reuse

EffectiveSetting

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/EffectiveSetting\.cs\:3

Reuse

```text
The one pure rule (source, own, default) stays; only its caller moves.
```

Team

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:5

Extend

```text
Keeps the own value and the choice; loses the answers.
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Extend

```text
Keeps the own value and the choice; loses the answers.
```

WorkTrackingSystemOptionsOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

Extend

```text
Keeps the own value and the choice; loses the answers.
```

IWorkItemQueryOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkItemQueryOwner\.cs\:3

Extend

```text
Existing owner; only what it takes or asks changes.
```

EstimateNormalizer

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/EstimateNormalizer\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

WorkItemEstimateDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

SettingsOwnerDtoBase

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/SettingsOwnerDtoBase\.cs\:6

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:6

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:8

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:9

Extend

```text
Existing owner; only what it takes or asks changes.
```

WorkTrackingSystemOptionsOwnerExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensions\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

OwnerSettingRefusals

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:16

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:36

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:33

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:25

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:25

Extend

```text
Existing owner; only what it takes or asks changes.
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:27

Extend

```text
Existing owner; only what it takes or asks changes.
```

ITeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

IPortfolioMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

BaseMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:16

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:13

Extend

```text
Existing owner; only what it takes or asks changes.
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
Existing owner; only what it takes or asks changes.
```

FetchFingerprint

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:19

Extend

```text
Existing owner; only what it takes or asks changes.
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Extend

```text
Existing owner; only what it takes or asks changes.
```

NewPortfolioStartingValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:41

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

FeatureLevelSettingsInRecordsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:37

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:57

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

FeatureChildItemsShowTheInheritedEstimateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs\:35

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

BaselineSettingsSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BaselineSettingsSyncTest\.cs\:10

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

BlockedRuleSetSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlockedRuleSetSyncTest\.cs\:10

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

BaselineSettingsDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:7

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

DataRetrievalSchemaDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:7

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EstimationFieldDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:8

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfolioSettingDtoCompatibilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:23

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:20

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

StateMappingDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:7

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

WorkItemEstimateDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkItemEstimateDtoTest\.cs\:8

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EstimationFieldSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/EstimationFieldSyncTest\.cs\:11

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

OwnerSettingRefusalsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:18

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:14

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

RefinementReadinessSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RefinementReadinessSyncTest\.cs\:10

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

StateMappingSyncTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingSyncTest\.cs\:10

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:9

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamListSyncRawStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamListSyncRawStatesTest\.cs\:7

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

WorkTrackingSystemOptionsOwnerExtensionsParentSourcesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensionsParentSourcesTest\.cs\:10

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ConnectionDefaultsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:52

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:30

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:22

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:22

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EstimateNormalizationSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs\:15

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

NewPortfolioOnItsConnectionWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/NewPortfolioOnItsConnectionWireContractTest\.cs\:25

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

DemoDataFactoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ConnectionDefaultsUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ParentSourcesUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:26

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EffectiveSettingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs\:7

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EstimationBundleTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:16

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ParentSourcesBridgeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs\:13

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ParentSourcesOnTheRecordAndOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ParentSourcesOwnerWriteThroughTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs\:14

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

WorkTrackingSystemOptionsOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemOptionsOwnerTest\.cs\:5

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

PortfolioMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs\:20

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:19

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

DependencySourceSelectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs\:16

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

EstimateNormalizerEstimateOfTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/EstimateNormalizerEstimateOfTest\.cs\:9

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

OwnerSettings

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OwnerSettings\.cs\:6

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

class

ARCHITECTURE\.md\:1

Extend

```text
The text this slice makes true.
```

Slice05FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs\:25

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

Slice05FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs\:16

Extend

```text
Existing test or helper: it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

ADR\-241

docs\/product\/architecture\/adr\-241\-an\-inherited\-setting\-is\-its\-own\-value\-plus\-a\-source\-and\-the\-owner\-answers\-with\-the\-effective\-value\.md\:1

Extend

```text
The text this slice makes true.
```

UnitOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:1

CreateNew

```text
Created by S1, so it has no line to name yet; this slice extends that one type with the computation it passed on, and creates no other.
```

TeamOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

CreateNew

```text
Created by S1, so it has no line to name yet; this slice extends that one type with the computation it passed on, and creates no other.
```

PortfolioOnItsConnection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

CreateNew

```text
Created by S1, so it has no line to name yet; this slice extends that one type with the computation it passed on, and creates no other.
```

UnitOnItsConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs\:1

CreateNew

```text
Created by S1, so it has no line to name yet; this slice adds the settings rows to it.
```

##### Impact

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Team\.cs\:5

Changed

```text
The answering members leave; own values, choice and columns stay.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Changed

```text
The answering members leave; own values, choice and columns stay.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

Changed

```text
The answering members leave; own values, choice and columns stay.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/EstimateNormalizer\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WorkItemEstimateDto\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/SettingsOwnerDtoBase\.cs\:6

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/TeamSettingDto\.cs\:6

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:8

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:9

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensions\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/OwnerSettingRefusals\.cs\:16

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:36

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:33

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:25

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:25

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:27

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/ITeamMetricsService\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IPortfolioMetricsService\.cs\:7

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/BaseMetricsService\.cs\:13

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:16

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:13

Migrated

```text
Asks the unit on its connection; same answers.
```

reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/FetchFingerprint\.cs\:19

Migrated

```text
The registered names come from the value; the digest of a stored fingerprint does not change.
```

guard

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Changed

```text
Walks the value types too, where the effective settings now are.
```

mapping

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

UnchangedCompatible

```text
The mapped own values and columns keep their names.
```

report

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Application\/TeamReportMetricSeries\.cs\:13

UnchangedCompatible

```text
Asks no estimate.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/UnitOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/TeamOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/PortfolioOnItsConnection\.cs\:1

Changed

```text
The value itself.
```

production code

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkItemQueryOwner\.cs\:3

Changed

```text
Asks the unit on its connection.
```

production code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Changed

```text
Asks the unit on its connection.
```

production code

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Changed

```text
Asks the unit on its connection.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/UnitOnItsConnectionTest\.cs\:1

Migrated

```text
Its settings rows now test the computation.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:41

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:37

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:57

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs\:35

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BaselineSettingsSyncTest\.cs\:10

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/BlockedRuleSetSyncTest\.cs\:10

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:7

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DataRetrievalSchemaDtoTest\.cs\:7

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:8

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:23

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:20

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:7

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/WorkItemEstimateDtoTest\.cs\:8

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/EstimationFieldSyncTest\.cs\:11

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/OwnerSettingRefusalsTest\.cs\:18

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:14

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/RefinementReadinessSyncTest\.cs\:10

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/StateMappingSyncTest\.cs\:10

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamExtensionsTest\.cs\:9

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/TeamListSyncRawStatesTest\.cs\:7

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/WorkTrackingSystemOptionsOwnerExtensionsParentSourcesTest\.cs\:10

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/ConnectionDefaultsAcceptanceTest\.cs\:52

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSeamScenarios\.cs\:16

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/Slice05FetchFingerprintSpecifications\.cs\:25

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:30

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:22

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:22

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/EstimateNormalizationSeamArchUnitTest\.cs\:15

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/NewPortfolioOnItsConnectionWireContractTest\.cs\:25

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:26

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EffectiveSettingTest\.cs\:7

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/EstimationBundleTest\.cs\:16

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesBridgeTest\.cs\:13

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOwnerWriteThroughTest\.cs\:14

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkTrackingSystemOptionsOwnerTest\.cs\:5

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/PortfolioMetricsServiceTests\.cs\:20

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:19

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/DependencySourceSelectorTest\.cs\:16

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/EstimateNormalizerEstimateOfTest\.cs\:9

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OwnerSettings\.cs\:6

Migrated

```text
Where needed, it asks the unit on its connection for an inherited setting, or builds what now takes it; the asserted behaviour stays.
```

document

docs\/product\/architecture\/adr\-241\-an\-inherited\-setting\-is\-its\-own\-value\-plus\-a\-source\-and\-the\-owner\-answers\-with\-the\-effective\-value\.md\:1

Changed

```text
The text this slice makes true.
```

document

ARCHITECTURE\.md\:1

Changed

```text
The text this slice makes true.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
The move of the settings is the slice itself. Team.cs, Portfolio.cs, WorkTrackingSystemOptionsOwner.cs and every touched reader hold one type each; EstimationBundle.cs and IncomingSetting.cs, which hold more, are not touched.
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

###### T5

```text
Only a unit on its connection reads the own value of an inherited setting
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~InheritedSettingsAreAnsweredByAUnitOnItsConnectionTest
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ConnectionsOfUnitsAreStoredFirst\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkTrackingSystemOptionsOwner\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/IRefinementViewQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementVotesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactory\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/UnitReadsByConnectionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementVotesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/Bug5023JiraRefreshRotationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandlerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs

Extend

None.

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md

Extend

None.

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md

Extend

None.

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

None.

ARCHITECTURE\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DataOwnership\/AUnitKnowsItsConnectionByIdTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~AUnitKnowsItsConnectionByIdTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~NoPendingModelChangesTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the EF model of both providers; run a Team refresh, a Portfolio refresh, a forecast round, a settings save, a metrics page and a child-items list over relational SQLite, counting unit and connection statements; and save a connection once with a changed field and once with only a new name
```

```text
Team and Portfolio have no navigation to their connection and the foreign key still cascades; the counts are within 13+N, 13, 5, 12 and 5, and one read per distinct Team and connection; what the refresh adds to the connection is stored; the changed field refreshes exactly its units and the new name none. Today the model check fails naming both navigations, and the refresh and forecast counts fail at their old numbers
```

```text
Keep the navigation, read the connection per row or per Portfolio, hand the refresh an untracked connection, or compare a connection save with the tracked read: each turns its own row red
```

##### Promises

P1

P2

P4

P5

P6

#### Prefactoring

None.

#### Records

##### Decisions

```text
The mapping, in LighthouseAppContext, for Team and for Portfolio alike: Entity.HasOne<WorkTrackingSystemConnection>().WithMany().HasForeignKey(unit => unit.WorkTrackingSystemConnectionId).OnDelete(DeleteBehavior.Cascade). The property leaves WorkTrackingSystemOptionsOwner and IWorkTrackingSystemOptionsOwner, which keep the id. Portfolio.StartOnConnection stores the id and keeps deciding InfersDefaultFeatureSize; a new Team gets the id. TeamRepository loses its three includes; PortfolioRepository its three, the two of the forecast read (which keeps OwningTeam) and one in StoredOnConnection, as TeamRepository does. IUnitReader's comments stop promising the connection.
```

```text
IConnectionReader gains one member, FindAsStored(int connectionId): the connection as the database holds it, untracked, with its additional field definitions, or null. ConnectionSaveService reads it once when it opens the save and once after it has saved, and pairs it with the units it reads untracked; Find would hand back the edited connection both times and no unit would be refreshed. The adapter answers it from the connection table with AsNoTracking.
```

```text
Entry points that read the connection by id, once, next to the unit: TeamUpdater and PortfolioUpdater (Find in the refresh scope, so tracked; null ends the round as a missing unit does); ForecastUpdater (its one Find; with no connection or after a failed resolve it stages nothing, because staging an empty list changes nothing, so it needs no second connection); DeliveryForecastPublishingHandler (Find, after it knows there are Deliveries); TeamController, TeamsController, PortfolioController, PortfoliosController (one Find, used for refusals, rules, the settings taken and the answer; a save that moves the unit asks once more for the answer); DeliveriesController, DeliveryRulesController, DeliverySourcesController; TeamMetricsController and PortfolioMetricsController, only in the actions that show estimates; FeaturesController. DemoDataService sets ids.
```

```text
Refinement may reach no Tracker integration type, so RefinementViewQuery cannot read a connection. Its ForTeam takes the Team and its connection, and RefinementController and RefinementVotesController load both (a missing Team is not found, as now; the connection is read only when the Team has refinement states). LogOf keeps the id.
```

```text
Readers of several units, complete: FeaturesController's child items read each distinct connection of the distinct Teams once, into a dictionary, before the rows. WorkItemService's loop over a Team's Portfolios asks IConnectionReader at most once per connection id and starts from the connection it was handed, and only when a Feature needs a default size. ConnectionSaveService has one connection for all its units. No other list of units asks for a connection: the Team and Portfolio lists, the CSV licence check, the forecast's Teams, the metrics and report readers and set-up use ids or no connection. Find per distinct id is enough; IConnectionReader gets no member for many ids.
```

```text
The rules. InnerCodeTakesTheConnectionAsAParameterArchUnitTest: the list of readers of a unit's connection ends, and with it the scan for that getter and its made-up readers, because the member no longer exists and the compiler says so; the ban on the nine inner services asking IConnectionReader stays with its fixtures. TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest goes as a whole: what it bans can no longer be written. NavigationsIntoAnotherContext loses Portfolio.WorkTrackingSystemConnection and Team.WorkTrackingSystemConnection.
```

```text
Test support. StoredOn remembers the connection for the unit in a ConditionalWeakTable and sets the id; reading StoredOn gives it back. ConnectionsOfUnitsAreStoredFirst is a SaveChangesInterceptor that, before a save, stores the remembered connection of each added unit when it is not stored yet, and sets the unit's id from it. ServicePortHarness, TestWebApplicationFactory and the test files that build their own context register it. A context without it fails with a foreign-key error, so a missed one is loud. FetchShapingPropertyGuardTest drops its row for the property.
```

```text
Documents, in this slice. ADR-291: the row of WorkTrackingSystemOptionsOwner.WorkTrackingSystemConnection becomes Done (S10 C, with the delivery date): the unit holds its connection by id, and a unit on its connection carries both where both are needed; the sentences that still announce it for S10 #6384 say done. ADR-292 rule (c): two offenders fewer, and the reason, if the text names them. ADR-270: the conformist edge Organisation set-up to Tracker integration says the mapping is handed in with the unit on its connection. ARCHITECTURE.md sections 4 and 8 (Tracker integration's row; no entity navigates into another context's entity): what the connector port takes, and Team and Portfolio leave the examples of today's navigations.
```

```text
Oracle rows, and the number each pins: the EF model of both providers (no navigation either side, one connection to many units, required id, cascade); a Team refresh through TeamUpdater with N Portfolios, at most 13+N, one connection read, and one more only for a Portfolio on another connection whose Feature needs a default size; a Portfolio refresh, at most 13; a forecast round, at most 5; saving a Team's settings, at most 12; a metrics page with estimates, 5, the same for one row and six; child items of two Teams on two connections, one unit read per Team and one connection read per connection; a connector that adds an additional field to the connection it was handed, found stored after the refresh; and a connection save that refreshes exactly the units whose fetch changed. A composition that leaves handlers out pins its own lower number; a number is never raised to fit.
```

##### Constraints

None.

##### Reuse

IConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:9

Extend

```text
It owns reading connections; it lacks only the untracked answer.
```

UnitOnAConnection

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:11

Extend

```text
The one helper every test goes through; only its inside changes.
```

ConnectionsOfUnitsAreStoredFirst

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:24

CreateNew

```text
No test helper stores what a unit refers to by id; EF did it through the navigation.
```

ConnectionsOfUnitsAreStoredFirst

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ConnectionsOfUnitsAreStoredFirst\.cs\:1

CreateNew

```text
No test helper stores what a unit refers to by id.
```

IWorkTrackingSystemOptionsOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkTrackingSystemOptionsOwner\.cs\:3

Extend

```text
Existing owner; only what it takes or asks changes.
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Extend

```text
Existing owner; only what it takes or asks changes.
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:8

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:9

Extend

```text
Existing owner; only what it takes or asks changes.
```

ConnectionReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:7

Extend

```text
Existing owner; only what it takes or asks changes.
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:10

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:20

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:24

Extend

```text
Existing owner; only what it takes or asks changes.
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:22

Extend

```text
Existing owner; only what it takes or asks changes.
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Extend

```text
Existing owner; only what it takes or asks changes.
```

ConnectionSaveService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Extend

```text
Existing owner; only what it takes or asks changes.
```

DeliveryForecastPublishingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:22

Extend

```text
Existing owner; only what it takes or asks changes.
```

IRefinementViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/IRefinementViewQuery\.cs\:6

Extend

```text
Existing owner; only what it takes or asks changes.
```

RefinementViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:8

Extend

```text
Existing owner; only what it takes or asks changes.
```

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:14

Extend

```text
Existing owner; only what it takes or asks changes.
```

RefinementController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementController\.cs\:14

Extend

```text
Existing owner; only what it takes or asks changes.
```

RefinementVotesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementVotesController\.cs\:24

Extend

```text
Existing owner; only what it takes or asks changes.
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:26

Extend

```text
Existing owner; only what it takes or asks changes.
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:22

Extend

```text
Existing owner; only what it takes or asks changes.
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:23

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:36

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:33

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Extend

```text
Existing owner; only what it takes or asks changes.
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:25

Extend

```text
Existing owner; only what it takes or asks changes.
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:25

Extend

```text
Existing owner; only what it takes or asks changes.
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:27

Extend

```text
Existing owner; only what it takes or asks changes.
```

TestWebApplicationFactory

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactory\.cs\:32

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:30

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:8

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

InnerCodeTakesTheConnectionAsAParameterArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs\:19

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ConnectionReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs\:15

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

UnitReadsByConnectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/UnitReadsByConnectionTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

UnitReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:25

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ConnectionDefaultsUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:34

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:28

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamUpdaterLogsTheTrackedItemCountTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs\:28

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RefreshLogKeepsTheSyncModeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:31

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

Slice01SkippedEntityLogTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:34

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:32

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DemoDataServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DemoDataFactoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DemoDataReferenceIdUniquenessTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:57

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

NewPortfolioStartingValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:41

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureChildItemsShowTheInheritedEstimateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs\:35

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:18

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:36

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:30

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:22

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RefinementVotesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementVotesControllerTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:22

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkTrackingSystemConnectionControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:27

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkTrackingSystemConnectionControllerWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:21

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

CategoryListNormalisationSeederIsolationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

CategoryListNormalisationSeederOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ConnectionSaveServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:19

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveryForecastPublishingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RefinementViewQueryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

Bug5023JiraRefreshRotationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/Bug5023JiraRefreshRotationTest\.cs\:38

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

OAuthCredentialConcurrentLoadTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs\:29

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DemoDataStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioDeletedOrphanedFeatureCleanupHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandlerTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceCsvStateEnteredSeamIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceFeatureTransitionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceTransitionFallbackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceTransitionSyncIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemDomainEventsGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureBlockedTransitionRepositoryTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs\:9

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ForecastConfirmationRepositoryRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:28

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ForecastGatherReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:19

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:10

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ManualSortingAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:36

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

BlockedDurationMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs\:22

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

BlockedRuleSetMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs\:30

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

BlockedStalenessThresholdMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs\:20

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DeliveryMetricSnapshotDayKeyMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs\:31

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureListParityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ParentSourcesColumnConversionTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ParentSourcesUpgradeMigrationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:26

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PortfolioMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RepositoryConditionLookupOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

TeamMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

BlockedCountSnapshotRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

PercentilesOverTimeRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ProcessBehaviorRecordingHandlerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DependencyVerdictIdentityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:31

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureGraphReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeaturesWithReferenceIdsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:14

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ParentSourcesOnTheRecordAndOwnerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

AzureDevOpsWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

AzureDevOpsWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:18

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

JiraScopedTokenIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:13

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

JiraWorkTrackingConnectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

JiraWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:18

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ServiceNowWorkTrackingConnectorIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:25

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

DefaultSizedWorkReadsThePortfolioOnceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:16

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FetchFingerprintPinnedDigestTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:23

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

FetchFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

JiraReadingVersionFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:22

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

RepositoryBaseTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:9

Extend

```text
Existing test or helper: it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

class

ARCHITECTURE\.md\:1

Extend

```text
The text this slice makes true.
```

class

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
The text this slice makes true.
```

class

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md\:1

Extend

```text
The text this slice makes true.
```

ADR\-292

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md\:1

Extend

```text
The text this slice makes true.
```

WorkTrackingSystemOptionsOwner

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

Extend

```text
Keeps the connection id it has; loses the object.
```

##### Impact

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/WorkTrackingSystemOptionsOwner\.cs\:5

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/IWorkTrackingSystemOptionsOwner\.cs\:3

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:8

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:9

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Contracts\/IConnectionReader\.cs\:9

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReader\.cs\:7

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

mapping and port

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:10

Changed

```text
The navigation and its includes go; the id and the stored read stay or arrive.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdater\.cs\:20

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:24

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:22

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:23

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveService\.cs\:12

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:22

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/IRefinementViewQuery\.cs\:6

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:8

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:14

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementController\.cs\:14

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementVotesController\.cs\:24

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:26

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:22

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:23

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:36

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:27

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:33

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:28

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:25

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:25

Migrated

```text
Reads the connection by id once, or is handed it.
```

entry point or reader

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:27

Migrated

```text
Reads the connection by id once, or is handed it.
```

rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:8

Changed

```text
Shrinks with the code; what it checked is now impossible to write.
```

rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs\:19

Changed

```text
Shrinks with the code; what it checked is now impossible to write.
```

rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestsPutAUnitOnItsConnectionThroughOneHelperArchUnitTest\.cs\:17

Changed

```text
Shrinks with the code; what it checked is now impossible to write.
```

schema guard

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs\:17

UnchangedCompatible

```text
Stays green and unmodified: same foreign key, index and cascade.
```

test helper

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ConnectionsOfUnitsAreStoredFirst\.cs\:1

Migrated

```text
New test support, registered by the harnesses.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/UnitOnAConnection\.cs\:11

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/TestWebApplicationFactory\.cs\:32

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:30

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs\:15

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/UnitReadsByConnectionTest\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:25

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ConnectionDefaultsUpgradeMigrationTests\.cs\:35

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:34

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterTest\.cs\:28

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/TeamUpdaterLogsTheTrackedItemCountTest\.cs\:28

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:31

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/Slice01SkippedEntityLogTest\.cs\:34

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:32

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:30

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:27

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataFactoryTest\.cs\:14

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Factories\/DemoDataReferenceIdUniquenessTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:57

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:41

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/FeatureChildItemsShowTheInheritedEstimateTest\.cs\:35

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:18

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:36

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:51

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:30

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:22

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementVotesControllerTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:32

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:22

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WorkTrackingSystemConnectionControllerTest\.cs\:27

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/WriteBack\/WorkTrackingSystemConnectionControllerWriteBackTest\.cs\:21

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveServiceTest\.cs\:19

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/Bug5023JiraRefreshRotationTest\.cs\:38

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/OAuth\/OAuthCredentialConcurrentLoadTest\.cs\:29

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs\:19

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/Policies\/PortfolioDeletedOrphanedFeatureCleanupHandlerTest\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceCsvStateEnteredSeamIntegrationTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFeatureTransitionIntegrationTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionFallbackIntegrationTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTransitionSyncIntegrationTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/WorkItemDomainEventsGoldTest\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureBlockedTransitionRepositoryTests\.cs\:9

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:28

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:19

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:10

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ManualSorting\/ManualSortingAcceptanceTest\.cs\:36

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedDurationMigrationTests\.cs\:22

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedRuleSetMigrationTests\.cs\:30

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlockedStalenessThresholdMigrationTests\.cs\:20

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/DeliveryMetricSnapshotDayKeyMigrationTests\.cs\:31

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesColumnConversionTests\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ParentSourcesUpgradeMigrationTests\.cs\:26

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/BlockedCountSnapshotRecordingHandlerTests\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/PercentilesOverTimeRecordingHandlerTests\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ProcessBehaviorRecordingHandlerTests\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:31

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:14

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/ParentSourcesOnTheRecordAndOwnerTest\.cs\:15

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWorkTrackingConnectorTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/AzureDevOps\/AzureDevOpsWriteBackTest\.cs\:18

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraScopedTokenIntegrationTest\.cs\:13

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWorkTrackingConnectorTest\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/Jira\/JiraWriteBackTest\.cs\:18

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Connectors\/ServiceNow\/ServiceNowWorkTrackingConnectorIntegrationTest\.cs\:25

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:24

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs\:16

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintPinnedDigestTest\.cs\:23

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/FetchFingerprintTest\.cs\:13

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Domain\/JiraReadingVersionFingerprintTest\.cs\:22

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/RepositoryBaseTest\.cs\:9

Migrated

```text
Where needed, it puts a unit on its connection by id, or builds what now reads the connection by id; the asserted behaviour stays.
```

document

docs\/product\/architecture\/adr\-291\-aggregates\-and\-invariants\-per\-context\.md\:1

Changed

```text
The text this slice makes true.
```

document

docs\/product\/architecture\/adr\-292\-every\-table\-has\-one\-owning\-context\-and\-only\-that\-context\-writes\-or\-navigates\-into\-it\.md\:1

Changed

```text
The text this slice makes true.
```

document

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
The text this slice makes true.
```

document

ARCHITECTURE\.md\:1

Changed

```text
The text this slice makes true.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
The navigation goes and entry points read by id; no touched file holds several types that the removal would be easier after splitting. The larger controllers hold one type each.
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
