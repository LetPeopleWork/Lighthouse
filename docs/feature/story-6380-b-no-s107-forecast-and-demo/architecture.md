# Architecture brief: story\-6380\-b\-no\-s107\-forecast\-and\-demo

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
The class that keeps today's port or event keeps its name (WriteBackTriggerService, ForecastService, DemoBlockedHistoryBackfillHandler, DemoDataService, RefinementViewQuery). Only code that leaves gets a new name that says its role. This keeps callers and tests that do not touch the moved part unchanged, and keeps the overlap with Story 6963 small.
```

#### D2

```text
Every successor is registered scoped, like the class it comes from. It gets an interface only when a caller of the split class asks for it (IHowManySimulation, ISizingLogQuery). A class that only the remaining class uses is registered as itself.
```

#### D3

```text
The limit is seven constructor parameters. Designed counts: WriteBackTriggerService 7, WriteBackValueCalculator 2; ForecastService 7, HowManySimulation 4, ForecastInputGatherer 5, SimulationRuns 3; DemoBlockedHistoryBackfillHandler 6, DemoBlockedHistory 4; DemoDataService 7, DemoScenarios 0, DemoDataClearance 5, DemoUnits 6, DemoDeliveries 3, DemoVotes 2; RefinementViewQuery 7, SizingLogQuery 5.
```

#### D4

```text
One oracle file serves all five slices: the list FilesSilencingTheParameterCountRule, which is checked both ways. Each slice first takes only its own file off the list, sees the test fail and name it, then splits. Only the acceptance designer edits the list. At the end it holds the eight API files.
```

#### D5

```text
Each later slice changes the bytes of that shared oracle, so the earlier approvals go stale. Before the whole-candidate review the reviewer of each earlier slice renews its approval on the narrow difference: lines removed from the list, nothing else in the file.
```

#### D6

```text
A trap that no fast test proves today gets a test before the split, in a support file of its own. It passes on the unsplit code, a deliberate break makes it fail, and it names no class that goes, appears or loses its name in the split; a class that keeps its name may be named. It is never edited after its approval; later moved rows go to other files. No law is proven by a test file that its own slice renames.
```

#### D7

```text
Commits of a slice, in order: (1) oracle and trap test; (2) pure move of the code into the new classes, with callers, registrations, test wiring and the re-keyed architecture lists, since the build and the architecture tests need them together; (3) edits that are not moves, such as documents; (4) test rows moved to the class they are about, content unchanged; (5) each slow-test move on its own. A pure move and an edit are never in one commit.
```

#### D8

```text
Architecture lists are re-keyed in two ways. A rule that forbids something to a listed type, and every membership and layout list, names each class that takes over code. A list that allows an exception names only the successors that really need it, with the same targets as before.
```

#### D9

```text
The logger category follows the class, so the source name in the log line and in the recent-problems list shows the new class name for a moved line. Texts, levels and order stay the same. Part A did the same.
```

#### D10

```text
No model for the five splits: whole methods move unchanged, and no new shared state, protocol step, lock or crash window appears. The orders that matter (mark before save, spells before the snapshot check, clear before load) are held by executable tests on the real classes. Quint and Java are installed, a tlc command and Agda are not; no checker was run and none is claimed.
```

#### D11

```text
Order: S1 first, then S2 to S5 in this order, each committed on our branch; one push, after S5. The slow rows of S2 move in a test lane beside it, which starts from our own branch once S1 is committed there, and comes back to our branch before the push.
```

#### D12

```text
code-fact: not used, it exhausts the memory of this machine. typesafe: not used, Jev is unauthorized. Callers were found with git grep and by reading.
```

#### D13

```text
Files shared with Story 6963: Modules/FlowMetrics/FlowMetricsModule.cs, Modules/Forecasting/ForecastingModule.cs, FlowMetricsModuleLayoutArchUnitTest.cs, ContextContractsMembership.cs, TestHostUseGuardTest.HostUsersStillToMove.cs, ARCHITECTURE.md and ADR-270. Our other files under Modules/FlowMetrics are DemoBlockedHistoryBackfillHandler.cs and DemoBlockedHistory.cs. Each edit in a shared file is a few lines of its own; a conflict that is not trivial is a stop.
```

### Constraints

#### K1

```text
Unchanged: routes, answers, stored data, log texts and levels, exception types and messages, service lifetimes, and the order of reads, writes and saves.
```

#### K2

```text
Parameters are never bundled into an object to get under the limit; no FromServices; no service provider in place of a constructor parameter.
```

#### K3

```text
All five files lose their suppression. If a split does not work as designed, stop and report it.
```

#### K4

```text
Existing assertions never change. Until the split is green only construction wiring, the mocked interface and the logger type a test names may change.
```

#### K5

```text
New tests start no web host and no container. No live connector test is ever selected: every backend filter ends with the five exclusions.
```

#### K6

```text
No new name after Team or Portfolio, and nothing new that differs per level. Comments are rare and name no internal reference. Files use LF.
```

#### K8

```text
Maintainer 2026-12-28: part B is pushed once, after S5, instead of per slice, and the full gates run once, beside EXAMINE; a slice ends with the build, the fast and architecture tests, its declared commands, the review and mutation testing (D6, replaces D2). After each slice, look whether origin/main changed a file this part splits; it is merged once, before the push, and both stacks are built again; a conflict that is not trivial is a stop (D7, D3). Frontend tests that fail under load: only the failed files run again (D8). Heavy runs of Story 6963 go first and a running one is never stopped (D4). Rigor: S2 thorough, the others standard; mutation testing after each slice (D5).
```

#### K9

```text
Maintainer 2026-12-26: every type is split, no suppression is kept
```

#### K10

```text
Maintainer 2026-12-26: RefinementViewQuery is split here, not in the GraphQL Story of its module
```

#### K11

```text
Maintainer 2026-12-26: the slow tests of SkipUnchangedForecasts move in a test lane beside S2, not inside it
```

#### K12

```text
Maintainer 2026-12-26: rigor thorough for S2, standard for the other slices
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
The ports and events the callers already use: IWriteBackTriggerService, IForecastService, IHowManySimulation, IDemoDataService, IRefinementViewQuery, ISizingLogQuery, and the refresh events. No route changes.
```

#### Driven ports

None.

```text
Adapters call Application, Application calls Domain and its own ports. Every successor stays in the module, layer and folder of the class it comes from, and adds no edge between contexts.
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
No service of this part silences the rule about too many constructor parameters, and no file joins the list.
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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackValueCalculator\.cs

Create

```text
The value of one field for one item.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
Keeps which mappings write; loses the value methods and the suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Registers WriteBackValueCalculator scoped.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Construction only: the subject gets a real WriteBackValueCalculator over the same mocks. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Construction only: the subject gets a real WriteBackValueCalculator over the same mocks. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Extend

```text
Registers WriteBackValueCalculator beside the service it registers by hand.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/InnerCodeTakesTheConnectionAsAParameterArchUnitTest\.cs

Extend

```text
Forbidding list: names WriteBackValueCalculator too.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest\.cs

Extend

```text
Forbidding list: names WriteBackValueCalculator too.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/QuietWriteBackSeamArchUnitTest\.cs

Extend

```text
Forbidding list: names WriteBackValueCalculator too.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Glossary entry of the write-back round names WriteBackValueCalculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/OneRefreshWritesBackOnceTest\.cs

Create

```text
Rows of Slice01WriteBackCollectionTest at the port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/QuietWriteBackAtThePortTest\.cs

Create

```text
The two rows of Slice04QuietWriteBackTest that no unit test proves.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice04QuietWriteBackScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice04QuietWriteBackSpecifications\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses the two moved classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostPerFixtureGuardTest\.cs

Extend

```text
Loses the entry of the removed base class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

```text
Forbidding pattern: StrayLooseImplementation names WriteBackValueCalculator too.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackMembership\.cs

Extend

```text
The exact list of what lives in the WriteBack namespace: gains WriteBackValueCalculator.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackRoundLivesInForecastingArchUnitTest\.cs

Extend

```text
Its self-check counts the names on the list: one more; the word eight changes with it.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackRoundBoundariesArchUnitTest\.cs

Extend

```text
Its summary counts the classes of the round: six instead of five.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WriteBackRulesNameOnlyForecastingArchUnitTest\.cs

Extend

```text
Its message counts the types of the round: nine instead of eight.
```

ARCHITECTURE\.md

Extend

```text
The entry of Forecasting names WriteBackValueCalculator in the write-back round.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/RefreshesThatWriteBack\.cs

Create

```text
Shared set-up of the two port test classes, without a web host.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitThatWritesBack\.cs

Create

```text
The ids of an upper unit in the shared set-up; one type per file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/LeafUnitThatWritesBack\.cs

Create

```text
The ids of a leaf unit in the shared set-up; one type per file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/WorkItemBaseTest\.cs

Extend

```text
One row: a sync overwrites a stored field value with what the tracker reports.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackCollectorTest\.cs

Extend

```text
A comment that named a removed test is corrected.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~WriteBackTriggerServiceTest|FullyQualifiedName~BlackoutForecastShiftWriteBackTest|FullyQualifiedName~UpperUnitsWriteNothingTest|FullyQualifiedName~RecurringBlackoutRulesWriteBackIntegrationTest|FullyQualifiedName~OneRefreshWritesBackOnceTest|FullyQualifiedName~QuietWriteBackAtThePortTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~InnerCodeTakesTheConnectionAsAParameterArchUnitTest|FullyQualifiedName~ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest|FullyQualifiedName~QuietWriteBackSeamArchUnitTest|FullyQualifiedName~WriteBackMembershipArchUnitTest|FullyQualifiedName~LicensingModuleBoundariesArchUnitTest|FullyQualifiedName~ForecastingApplicationLayoutArchUnitTest|FullyQualifiedName~TestHostUseGuardTest|FullyQualifiedName~TestHostPerFixtureGuardTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~RecurringBlackoutEventsSeamArchUnitTest|FullyQualifiedName~WriteBackRoundLivesInForecastingArchUnitTest|FullyQualifiedName~WriteBackRulesNameOnlyForecastingArchUnitTest|FullyQualifiedName~WriteBackRoundBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

None.

None.

#### Public oracle

```text
WriteBackTriggerService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, the forecast write-back of an upper unit is resolved with three mappings, one of which holds a date format that cannot be used.
```

```text
Before: the list test fails and names WriteBackTriggerService.cs. After: it passes, and the two good mappings still give the same updates while the bad one is logged and skipped.
```

```text
The catch block moves with the value into WriteBackValueCalculator and is rethrown, or goes: the bad mapping stops the others and ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers fails.
```

##### Promises

P1

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
WriteBackTriggerService : IWriteBackTriggerService (same file, scoped) keeps the three Resolve methods of the port, ResolvePortfolioWriteBack, WritesBack, RiskByReferenceIdFor, ResolveTeamUpdates, ResolvePortfolioUpdates, TheUpdatesFor, LogUnresolvedMapping, ForecastSources and both catch blocks. Its file loses the pragma pair.
```

```text
WriteBackValueCalculator (same folder, scoped, no interface, because only WriteBackTriggerService asks it) takes ResolveWorkItemValue, RiskValueFor, ResolveFeatureValue, ResolveForecastValue, ResolveStartValue, ProjectFromToday, Format and GetPercentileFromSource. ResolveWorkItemValue and ResolveFeatureValue are its public methods; it has no logger and catches nothing.
```

```text
Callers stay as they are: ForecastUpdater, TeamUpdater and UpperUnitUpdater take IWriteBackTriggerService. Registration: ForecastingModule.AddForecasting adds AddScoped<WriteBackValueCalculator>() beside the service.
```

```text
Slow tests, Slice04QuietWriteBackTest. Deleted, because WriteBackSuppressionWarningTest proves them: warns once (SomeWritesCouldNotBeSilenced_WarnsOnce), refused outright does not blame permissions (TheWritesFailedOutright_DoesNotWarnAboutNotifications), silenced says nothing (EveryWriteWasSilenced_DoesNotWarn). To QuietWriteBackAtThePortTest: the values are still written, and an Azure DevOps refresh never warns. A row is deleted only after a deliberate break shows that the named test fails.
```

```text
Trap, one bad mapping: the catch around each mapping stays in WriteBackTriggerService, which holds the trap. WriteBackTriggerServiceTest.StartDates.cs, ResolveForecastWriteBackForPortfolio_OneMappingCannotBeResolved_StillWritesTheOthers, drives a real bad date format and proves that the mapping after it is still written. ResolveForecastWriteBack_BrokenMappingBetweenTwoGoodOnes_WritesBothAndLogsTheSkippedOne, added to the same file with the oracle, puts the bad mapping between two good ones and proves that both are written and that the skipped one is logged once as an error that names it. The file is a support of the oracle; the crafter does not edit it.
```

```text
Lists. Four rules forbid something to WriteBackTriggerService and name WriteBackValueCalculator as well: InnerCodeTakesTheConnectionAsAParameterArchUnitTest, ReadersAndControllersAskTheirRepositoriesByNameArchUnitTest, QuietWriteBackSeamArchUnitTest and the pattern StrayLooseImplementation in WorkItemsModuleBoundariesArchUnitTest, which keeps Work Items away from the round; RecurringBlackoutEventsSeamArchUnitTest reuses that pattern and follows by itself. QuietWriteBackSeamArchUnitTest names both classes with typeof(...).FullName, because WriteBackRulesNameOnlyForecastingArchUnitTest forbids a rule file to keep its own list of round types as text; its test is renamed TheClassesThatResolveAWriteBack_DoNotDependOnTheWriteBackService. The exception for ILicenseService in LicensingModuleBoundariesArchUnitTest stays with WriteBackTriggerService alone. WriteBackMembership gains WriteBackValueCalculator, listed like the other four classes of the round, although it never stood in the old namespace: WriteBackRoundLivesInForecastingArchUnitTest refuses every type in the WriteBack namespace that is not on that list, and with the entry it also demands the class in the pattern of Work Items. The self-check in that test counts one name more (nine new names, ten findings), and the word eight in its names and texts changes with it; the summary of WriteBackRoundBoundariesArchUnitTest counts six classes instead of five, and the message of WriteBackRulesNameOnlyForecastingArchUnitTest nine types instead of eight. This adds a member to a complete list and loosens nothing. Rejected: the class outside the WriteBack folder, because the rules of the round would no longer see it. The role check still holds, by reading: WriteBackPatternRoles is keyed by the name of the pattern, StrayLooseImplementation stays a list of exact full names, and the namespace patterns already take in the new class, so WriteBackPatternRoles, ModuleRules and WriteBackStringsTheMoveRenames need no entry.
```

```text
Slow tests, Slice01WriteBackCollectionTest. To OneRefreshWritesBackOnceTest, on ServicePortHarness with AddForecasting, the real collector and WriteBackService and a faked connector: reaches the tracker once; not written again by the next execution; Azure DevOps through the same seam; a refused write never updates the local copy; a flush that throws leaves the round finished; a refresh of a leaf unit takes part; a moved forecast is still written. Deleted: nothing changed never reaches the tracker (WriteBackServiceTest, NothingChanged_NeverReachesTheConnector). The row about the refused write is kept at the port, because storing by item instead of by item and field failed only this row. The next inbound sync overrides is not moved, because its assertion read what the test itself had written; its two real halves are proven by WorkItemBaseTest.Update_OverwritesAStoredAdditionalFieldValueWithWhatTheTrackerReports (new) and WriteBackServiceTest.WriteFieldsToWorkItems_TheTrackerAcceptedTheWrite_StoresTheWrittenValueLocally. Both port classes share their set-up in RefreshesThatWriteBack, without a web host.
```

```text
Unit tests. WriteBackTriggerServiceTest gains ResolveForecastWriteBack_PercentileSource_WritesTheDayOfThatPercentile with four rows, one for each percentile source that had no test: the 70 and 95 percent dates of the end and of the start.
```

##### Constraints

None.

##### Reuse

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:17

Extend

```text
Keeps the port and the choice of mappings; only the value leaves.
```

WriteBackValueCalculator

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

CreateNew

```text
No class owns the value of a mapped field; the domain forecast types know neither blackout periods nor the date format of a mapping.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
WriteBackTriggerService.cs holds one type; the split itself is the preserving move and nothing else is in its way. WriteBackValueCalculator.cs is new.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

WriteBackTriggerService

WriteBackTriggerService\(ILicenseService\, IWorkItemRepository\, ISleRisk\, IItemForecastReader\, ILogger\<WriteBackTriggerService\>\, WriteBackValueCalculator\, IOrganisationStructureQuery\? \= null\)

WriteBackValueCalculator

WriteBackValueCalculator\(IBlackoutPeriodService\, ILighthouseClock\)

##### Laws

###### L1

```text
A mapping whose value cannot be worked out is logged and skipped, and every other mapping still gives its update.
```

Invariant

Application

WriteBackTriggerService

###### Treatment

Finite

###### Cases

```text
One mapping with an unusable date format between two good ones.
```

```text
One provoked failure shows where the catch sits; the kinds of failure do not differ for it.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/HowManySimulation\.cs

Create

```text
How many items by a date, and the prediction of new items.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IHowManySimulation\.cs

Create

```text
Port for the controller, the reality check, the refinement need and the answer to Flow metrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastInputGatherer\.cs

Create

```text
Collects the inputs of a round and their fingerprint.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/GatheredForecastInputs\.cs

Create

```text
What the gatherer hands back; the private record of today in a file of its own.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/SimulationRuns\.cs

Create

```text
Starts the runs and turns their results into forecasts.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
Keeps the forecast of a unit; loses the rest and the suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IForecastService\.cs

Extend

```text
Loses HowMany and PredictWorkItemCreation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Gains AddForecastService(), which AddForecasting calls.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs

Extend

```text
Takes IHowManySimulation for the methods that moved. Behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastRealityCheckService\.cs

Extend

```text
Takes IHowManySimulation for the methods that moved. Behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastingAnswersToFlowMetrics\.cs

Extend

```text
Takes IHowManySimulation for the methods that moved. Behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementNeedCalculator\.cs

Extend

```text
Takes IHowManySimulation for the methods that moved. Behaviour unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ForecastServiceParts\.cs

Create

```text
Builds the four classes from the arguments the tests pass today, so each test changes one line.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/DrawStreamFactoryTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Construction only, through ForecastServiceParts; a logged error is read from the logger of the class that writes it now. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckForecastScript\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckPortAnswerTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckQueryCountTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Registers the forecast classes through AddForecastService(), or its double takes the interface of the method it answers. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ForecastControllerCalendarDayAnchorTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftTestBase\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftItemPredictionIntegrationTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterBacktestIntegrationTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastFilterTeamForecastIntegrationTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesTestBase\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesByDateForecastIntegrationTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRealityCheckServiceTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastingAnswersToFlowMetricsTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementNeedCalculatorTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Reports\/ReportsAtThePortTest\.cs

Extend

```text
Mocks IHowManySimulation for the methods that moved. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingApplicationLayoutArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FastWithManyFeaturesArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ThroughputIsAValueOfItsOwnArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencyAwareForecastSeamArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OnlyItemOutlookDecidesAnItemsDateArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingRulesSeeTheModuleArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsApplicationOutboundArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsRulesSeeTheModuleArchUnitTest\.cs

Extend

```text
Names each class that takes over code. The rule stays as strict.
```

ARCHITECTURE\.md

Extend

```text
Names the class that reduces the inputs, and the new port.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Names the class that reduces the inputs, and the new port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/PortFixtures\/PortFixtureLifetimes\.cs

Extend

```text
Its list of ports names IHowManySimulation in place of IForecastService.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/HowManySimulationTest\.cs

Create

```text
The eleven how-many cases, moved out of ForecastServiceTest to the class they now test.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ComonotonicCompletionDistribution\.cs

Extend

```text
Comment only: names SimulationRuns, which now groups the trials.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Extend

```text
Comment only: names SimulationRuns, which now writes the marker.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ForecastRoundStaysOnTheForecastThreadsTest|FullyQualifiedName~ForecastServiceTest|FullyQualifiedName~ForecastServiceSchedulerTest|FullyQualifiedName~ForecastServiceDependencyTest|FullyQualifiedName~ForecastServiceCrossTeamDependencyTest|FullyQualifiedName~ForecastServiceStartDayTest|FullyQualifiedName~ForecastRoundWritesThroughTheStoreRelationalTest|FullyQualifiedName~ForecastRoundReadsTheTeamsOnceTest|FullyQualifiedName~ForecastDrawCoordinatesTest|FullyQualifiedName~DrawStreamFactoryTest|FullyQualifiedName~MultiTeamJointForecastTest|FullyQualifiedName~ForecastRunThatCannotEndTest|FullyQualifiedName~SeededForecastsStayTheSameTest|FullyQualifiedName~NumbersStayTheSameTest|FullyQualifiedName~ForecastRealityCheckServiceTest|FullyQualifiedName~ForecastingAnswersToFlowMetricsTest|FullyQualifiedName~RefinementNeedCalculatorTest|FullyQualifiedName~RefinementViewQueryTest|FullyQualifiedName~ForecastControllerTest|FullyQualifiedName~DefaultFeatureSizingTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~ForecastingApplicationLayoutArchUnitTest|FullyQualifiedName~FastWithManyFeaturesArchUnitTest|FullyQualifiedName~DependencySingleDecisionArchUnitTest|FullyQualifiedName~ThroughputIsAValueOfItsOwnArchUnitTest|FullyQualifiedName~ContextContracts|FullyQualifiedName~FlowMetricsAndForecastingPublishTheirContractsArchUnitTest|FullyQualifiedName~DependencyAwareForecastSeamArchUnitTest|FullyQualifiedName~OnlyItemOutlookDecidesAnItemsDateArchUnitTest|FullyQualifiedName~ForecastingRulesSeeTheModuleArchUnitTest|FullyQualifiedName~FlowMetricsApplicationOutboundArchUnitTest|FullyQualifiedName~WorkItemsRulesSeeTheModuleArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundStaysOnTheForecastThreadsTest\.cs

None.

None.

#### Public oracle

```text
ForecastService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, a round over IForecastService.UpdateForecastsForPortfolio with several leaf units is started on a ForecastLane, on an in-process SQLite database with the classes registered as the module registers them.
```

```text
Before: the list test fails and names ForecastService.cs, and the thread test passes. After: both pass, every draw of the round ran on a thread of the lane, and the recorded forecast numbers are the same.
```

```text
SimulationRuns starts its work with Task.Run, or a ConfigureAwait(false) before it loses the scheduler: draws run on threads of the shared pool and the thread test fails.
```

##### Promises

P2

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
ForecastService : IForecastService (same file, scoped) keeps UpdateForecastsForPortfolio, When, IsUnchangedSinceRecorded, TheFeaturesWorkedOnBy and MillisecondsSince. IForecastService keeps UpdateForecastsForPortfolio and When.
```

```text
HowManySimulation : IHowManySimulation (Application, scoped; interface in Contracts) takes both HowMany methods, PredictWorkItemCreation, NoTeam and TheOnlyDrawOfTheDay. The interface has HowMany(Throughput, int) and PredictWorkItemCreation(Team, string[], DateTime, DateTime, int), signatures as today.
```

```text
ForecastInputGatherer (Application, scoped, no interface) takes Gather, InitializeThroughputPerTeam, FingerprintOf and TeamsOfTheUnits. It hands back GatheredForecastInputs, the private record of today, now a type of its own. That is a method result, not a bundle of constructor parameters.
```

```text
SimulationRuns (Application, scoped, no interface) takes Simulate, RunMonteCarloSimulation, TheDaysWorkBeganOn, TheStartForecastsOf, InDayOrder, RecordTheDaysEachRowFinishedOn, both ReportTheRuns methods, UpdateFeatureForecasts, CreateWhenForecastForSimulationResult, InitializeSimulationResults and CreationInstant.
```

```text
Callers. ForecastController takes IForecastService for When and IHowManySimulation for the rest. ForecastRealityCheckService and RefinementNeedCalculator take IHowManySimulation in place of IForecastService, so their counts stay. ForecastingAnswersToFlowMetrics looks up IHowManySimulation on first use, as it does today with the old port, because the constructor would close a circle. ForecastUpdater is unchanged.
```

```text
ForecastController goes from 9 to 10 constructor parameters. It has 9 today without a suppression and without a finding, so the rule does not report it. The build after the change must show that this is still so. If the rule reports it, stop and report: no suppression is added and the file does not join the list. A pass-through on IForecastService was rejected, because it would keep the class at the limit for the wrong reason.
```

```text
Registration: a new extension AddForecastService() in ForecastingModule registers IForecastService, IHowManySimulation, ForecastInputGatherer and SimulationRuns, all scoped, and AddForecasting calls it. The tests that register the forecast service by hand call it too, so the wiring of the four classes exists once.
```

```text
Trap, mark the run before the forecasts are saved: held by ForecastService.UpdateForecastsForPortfolio, whose body keeps its order. Proven by A_computed_round_writes_the_forecasts_through_the_forecast_store_in_one_save_announced_after_it_commits in ForecastRoundWritesThroughTheStoreRelationalTest and by the order rows of ForecastServiceTest. No test is missing.
```

```text
Trap, the scheduler: held by SimulationRuns.Simulate, which starts its work on TaskScheduler.Current, and by every await before it in ForecastService. ForecastServiceSchedulerTest proves it for When only; the round is proven today only by a host test, a container test and source-text rules. New support test ForecastRoundStaysOnTheForecastThreadsTest: UpdateForecastsForPortfolio runs on a real ForecastLane over SQLite with AddForecasting(), CountedDrawStream and ThreadsAForecastRoundRanOn, and every draw is on a lane thread. It names no class of the split. Deliberate breaks: Task.Run in the start of the runs; ConfigureAwait(false) before them.
```

```text
Trap, the same draws: held by SimulationRuns for a round and by HowManySimulation for how many (NoTeam and TheOnlyDrawOfTheDay are the coordinates of its stream). Proven by ForecastDrawCoordinatesTest, DrawStreamFactoryTest, SeededForecastsStayTheSameTest and NumbersStayTheSameTest. Their recorded numbers stay untouched. No test is missing.
```

```text
Lists, continued. DependencySingleDecisionArchUnitTest: the forbidding rule names every successor, and the rule that the forecast must ask for the waits names ForecastInputGatherer. ThroughputIsAValueOfItsOwnArchUnitTest: the how-many rules point to HowManySimulation and IHowManySimulation. The rules that forbid IForecastService (dependency seam, item outlook, Forecasting and Flow metrics outbound) forbid IHowManySimulation as well. Searched and not needed: ContextContractsStringsTheMoveRenames is a list of old and new names of an earlier move; the made-up types in the Tracker integration, Refinement and Forecasting rules only prove a rule about a namespace; the read-only rule of the forecast simulation reads the whole Forecasting namespace, so it covers the new classes.
```

```text
Lists. ForecastingApplicationLayoutArchUnitTest gains the classes, their files and the published interface. ContextContractsMembership and FlowMetricsAndForecastingPublishTheirContractsArchUnitTest gain IHowManySimulation and lose IForecastService and ForecastRunOutcome, because the published set must equal what other contexts reach: Refinement was the last to reach IForecastService and now takes IHowManySimulation, and ForecastRunOutcome was listed only through its signature. Forecasting publishes four types there, and the message of the second counts four instead of five. Both types stay where they are, in Forecasting's Contracts. FastWithManyFeaturesArchUnitTest keeps its constant for ForecastService.cs, which another test finds by reflection, and both text rules also read ForecastInputGatherer.cs, SimulationRuns.cs and HowManySimulation.cs; otherwise they would read a file without the code they guard.
```

```text
Unit tests. The eleven how-many cases of ForecastServiceTest move to HowManySimulationTest after the split is green, in a commit of their own, with their assertions unchanged. The second declared command was fixed before that class existed and does not name it; Test-Fast runs it.
```

```text
Lane, Slice00OneForecastPerBatchScenarios, as built. Seven rows on a web host become five at the port. OneForecastPerRoundTest has three: one forecast for an upper unit and not one per leaf unit; a new delivery date announced once; the overlap that settles on one delivery date. OneRefreshWritesBackOnceTest of S1 gains two: two refreshes in a row write once each, and a write that did not arrive changes no stored value. The other two were proven by faster tests, one of them made stricter. The lane removes the entries of the moved classes from HostUsersStillToMove, names the skeleton among the allowed ones in TestHostUseGuardTest, and removes the entry in TestHostPerFixtureGuardTest. A row is deleted only after a deliberate break shows that the named test fails.
```

```text
Lane, SkipUnchangedForecasts, as built. Slice01QuietRoundsSkipScenarios stays as the named skeleton with one row, A_background_round_that_changed_nothing_skips_the_forecast_and_says_so. It carries its own set-up, because the base class SkipUnchangedForecastsAcceptanceTest served only this row any more and is deleted; its check that the dates stay the same reads real forecasts now, where it compared two empty lists. Acceptance/Forecasting/UnchangedRoundsSkipAtThePortTest has fifteen rows. Nothing confirmed yet: one. Restart: one. Input changes: seven, because for five of the thirteen cases no faster test turned red when the behaviour was broken (an item joined, two items swapped their order, an item waits for another, a leaf unit works on more items at once, a leaf unit's throughput changed); the other two are the item that left the query and the item of another upper unit. A person asks for a forecast: two, though nothing changed and while another runs. What a reader is shown after a round: four, a skipped forecast that also confirms an item of another upper unit, a computed, a failed and a stopped one. Deleted, each shown by a break to be proven by a faster test: the other eight input cases, the announced skip and the first round of a day (the whole class Slice01AnnouncedAndDailyScenarios), that the round after a failed or a stopped forecast computes in full, the other cases of a press, and the skipped forecast that reads as confirmed at its round (ForecastUpdaterTest, ForecastConfirmationRepositoryRelationalTest, and UpdateForecastsForPortfolio_ReadsOnlyTheFeaturesOfThePortfoliosTeams in ForecastServiceTest). The stopped row at the port does not go through the update queue; that a stop in the queue reaches running work is proven by CancelAllWhileWorkIsAdmittedTest and UpdateQueueServiceTests. The row on IDrawStreamFactory in docs/architecture/atdd-infrastructure-policy.md names the classes that use the counted stream now.
```

```text
Test lane beside S2 (M4), started from our own branch once S1 is committed there, not from main; one class per dispatch, its own worktree and commits. Its files are not targets of S2. If the port test needs a shared set-up, it goes in a file of its own beside the port test, one type per file and without a web host; that file is part of the lane (RoundsThatMaySkipTheForecast, ForecastOfARound and ForecastAsShown in Acceptance/Forecasting; OneForecastPerRoundTest uses RefreshesThatWriteBack of S1). S2 edits SkipUnchangedForecastsAcceptanceTest.cs and the lane deletes it, so that file goes last, after the lane is merged into our branch.
```

##### Constraints

None.

##### Reuse

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:17

Extend

```text
About 85 test files and ForecastUpdater name the port; the class that keeps the round keeps the name.
```

IHowManySimulation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Contracts\/IHowManyForecaster\.cs

CreateNew

```text
IHowManyForecaster is the port Flow metrics asks and Forecasting answers. Its caller side sits in another context and it has no prediction of new items, so it cannot serve the callers inside Forecasting, the API and Refinement.
```

ForecastSimulation

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastSimulation\.cs\:9

Reuse

```text
The one owner of the draws, a singleton; three classes take the same instance.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
ForecastService.cs: its private record moves out as part of the split itself, so no earlier move is needed. The other touched production files hold one type each or only change a parameter.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

ForecastService

ForecastService\(IFeatureRepository\, IItemForecastStore\, IForecastInputFingerprintStore\, IUnitReader\, ForecastInputGatherer\, SimulationRuns\, ILogger\<ForecastService\>\)

HowManySimulation

HowManySimulation\(ILeafUnitCreatedItems\, ForecastSimulation\, TimeProvider\, ILogger\<HowManySimulation\>\)

ForecastInputGatherer

ForecastInputGatherer\(ILeafCapacityStore\, IForecastThroughput\, IWhatTheForecastWaitsFor\, ForecastSimulation\, ILogger\<ForecastInputGatherer\>\)

SimulationRuns

SimulationRuns\(ForecastSimulation\, TimeProvider\, ILogger\<SimulationRuns\>\)

##### Laws

###### L5

```text
A round marks its run before it saves the forecasts, and saves them in one save that is announced after it commits.
```

Invariant

Application

ForecastService

###### Treatment

Finite

###### Cases

```text
One computed round over the relational store, read as a timeline.
```

```text
The order has two steps and one path.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

###### L6

```text
Every draw of a round that starts on the forecast lane runs on a thread of the lane.
```

Invariant

Application

SimulationRuns

###### Treatment

Finite

###### Cases

```text
A round with several leaf units on a lane.
```

```text
The scheduler is chosen in one place; more shapes of data do not change it.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundStaysOnTheForecastThreadsTest\.cs

###### L7

```text
The same data, day and draws give the same numbers.
```

Refinement

Application

SimulationRuns and HowManySimulation

###### Treatment

Finite

###### Cases

```text
The recorded numbers of the seeded instance.
```

```text
The stream coordinates of each draw.
```

```text
The numbers were recorded before the split; no code that makes them is edited.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/NumbersStayTheSameTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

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
A text rule reads ForecastService.cs only, while the code it guards has moved.
```

```text
The rules about Task.Run and Parallel.For read every file that starts or runs the simulation.
```

```text
None.
```

```text
A green rule that reads no guarded line.
```

```text
The rules see source text, not behaviour; the thread test covers that.
```

ForecastService split

##### Architectural tests

None.

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/DemoBlockedHistory\.cs

Create

```text
Spreads the days and writes spells and snapshots once.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs

Extend

```text
Keeps which unit is a demo unit and which items are blocked; loses the rest and the suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/FlowMetricsModule\.cs

Extend

```text
Registers DemoBlockedHistory scoped in AddFlowMetrics.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandlerTests\.cs

Extend

```text
Construction only: the subject gets a real DemoBlockedHistory over the same mocks. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsModuleLayoutArchUnitTest\.cs

Extend

```text
Layout list: names DemoBlockedHistory.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditions\/DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest\.cs

Extend

```text
Forbidding list: names DemoBlockedHistory too.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/BlockedItems\/DemoBlockedHistoryAtThePortTest\.cs

Create

```text
Rows of the two host classes at the port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05DemoPortfolioBlockedHistoryScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice05DemoPortfolioBlockedHistorySpecifications\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice01DemoBackfillTeamHistoryScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/Slice01DemoBackfillTeamHistorySpecifications\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses the two moved classes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

Extend

```text
Forbidding rule: a case for DemoBlockedHistory, and the pattern takes in its namespace.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlockedItems\/PortfolioBlockedHistoryAcceptanceTest\.cs

Extend

```text
The shared base class loses six helpers that only the moved rows called.
```

docs\/product\/architecture\/brief\.md

Extend

```text
The sentence on the demo data names DemoBlockedHistory beside its handler.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/ReactionsFollowTheLevelOfTheirUnitTest\.cs

Extend

```text
Wires the handlers itself, so it registers DemoBlockedHistory, which the handler now takes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsPatternRoles\.cs

Extend

```text
Declares the role of the pattern in ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest, which now covers FlowMetrics.Application.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~DemoHistoryOverOldSnapshotsTest|FullyQualifiedName~DemoBlockedHistoryBackfillHandlerTests|FullyQualifiedName~DemoBlockedHistoryAtThePortTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~FlowMetricsModuleLayoutArchUnitTest|FullyQualifiedName~DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest|FullyQualifiedName~FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest|FullyQualifiedName~DomainEventHandlerOrderPinTest|FullyQualifiedName~TrackerIntegrationMembershipArchUnitTest|FullyQualifiedName~TestHostUseGuardTest|FullyQualifiedName~ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoHistoryOverOldSnapshotsTest\.cs

None.

None.

#### Public oracle

```text
DemoBlockedHistoryBackfillHandler.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, a demo upper unit that already has blocked-count snapshots from before, but no blocked spells, is refreshed on an in-process SQLite database.
```

```text
Before: the list test fails and names DemoBlockedHistoryBackfillHandler.cs, and the test over old snapshots passes. After: both pass, and the unit has its made-up blocked spells.
```

```text
The check for snapshots from before moves above the writing of the spells: the unit with old snapshots gets no spells and the support test fails.
```

##### Promises

P3

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
DemoBlockedHistoryBackfillHandler (same file, registered in Program.cs as today) keeps both HandleAsync methods and IsDemoOwner. The option text it compares stays there, because TrackerIntegrationMembershipArchUnitTest names this class for it.
```

```text
DemoBlockedHistory (Modules/FlowMetrics/Application, scoped, no interface) takes BackfillAsync, SpreadEnteredDates, UpsertSnapshot and HistoryWindowDays. It is not in Policies, because it handles no event.
```

```text
Registration: FlowMetricsModule.AddFlowMetrics adds AddScoped<DemoBlockedHistory>(). Program.cs is not touched by this slice, so the handlers keep their order and DomainEventHandlerOrderPinTest stays as it is.
```

```text
Files in Modules/FlowMetrics, which Story 6963 is changing: DemoBlockedHistoryBackfillHandler.cs, DemoBlockedHistory.cs (new) and FlowMetricsModule.cs. Its design leaves the demo backfill alone; FlowMetricsModule.cs and FlowMetricsModuleLayoutArchUnitTest.cs are edited by both, one line here.
```

```text
Lists. FlowMetricsModuleLayoutArchUnitTest and DemoBackfillHandlersAskTheirRepositoriesByNameArchUnitTest gain DemoBlockedHistory. ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest gains a case for DemoBlockedHistory, and its pattern takes in FlowMetrics.Application as well as its Policies folder; without that the moved code could reach connections through a repository and no test would turn red. FlowMetricsApplicationAsksItsRepositoriesByNameArchUnitTest does not change and is no target: its rule takes in DemoBlockedHistory by its namespace, and its only list is the set of types the rule leaves out, on which the class must not be. TrackerIntegrationMembershipArchUnitTest stays with the handler, because it asserts that the handler carries the name of the CSV option as text, and only the handler does. The names in CompositionRootNamesModulesOnlyThroughTheirModuleArchUnitTest, ProgramNamesModulesOnlyArchUnitTest, DomainEventHandlerOrderPinTest and the unit-test placement stay, because the handler keeps its name, place and registration. No list of exceptions changes.
```

```text
Trap, spells before the check for old snapshots: held by DemoBlockedHistory.BackfillAsync, which moves whole. Before this slice only the host row A_demo_portfolio_backfilled_before_the_feature_keyspace_existed_still_gains_feature_spells proved it. New support test DemoHistoryOverOldSnapshotsTest on ServicePortHarness with AddFlowMetrics(), AddOrganisationSetup() and AddWorkItems(), the six repositories the demo history reads and writes through, the cache, and a double for the refresh settings. It builds DemoBlockedHistoryBackfillHandler, which keeps its name, with ActivatorUtilities.CreateInstance and hands it the refresh event of an upper unit, so the container finds the parameters before and after the split and the file is never edited. Deliberate break: move the snapshot check above the spells.
```

```text
Slow tests, Slice05DemoPortfolioBlockedHistoryTest. To DemoBlockedHistoryAtThePortTest: backdated spells for an upper unit; backfilling twice changes nothing; no spell before the item's start; a bar drills into real items, asked through the blocked-history query; a unit that is not demo gains nothing. Deleted: nothing in the leaf keyspace (DemoBlockedHistoryBackfillHandlerTests checks the leaf store stays empty for an upper unit) and the row over old snapshots, which the support test DemoHistoryOverOldSnapshotsTest proves. Together with Slice01DemoBackfillTeamHistoryTest twelve rows on a web host become nine at the port, and three are deleted; the four files of the two classes are gone. The port test holds its own set-up; no shared file was needed.
```

```text
Slow tests, Slice01DemoBackfillTeamHistoryTest. To the same port class: a leaf item with the id of a blocked demo item reads not blocked; the drill-through of a past day leaves that id out; snapshots land when the id matches no leaf item (SQLite checks the foreign key); the trend still shows its history. Deleted: the refresh writes no spells into the leaf keyspace, same proof as above. The shared base class PortfolioBlockedHistoryAcceptanceTest stays, because other classes use it; it loses six helpers nobody calls any more.
```

##### Constraints

None.

##### Reuse

DemoBlockedHistoryBackfillHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/Policies\/DemoBlockedHistoryBackfillHandler\.cs\:25

Extend

```text
Stays the policy for both refresh events; its name is pinned by the handler order.
```

DemoBlockedHistory

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/LeafUnitBlockedHistory\.cs

CreateNew

```text
The existing blocked-history classes read recorded history; none makes up history for a demo unit.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
DemoBlockedHistoryBackfillHandler.cs holds one type and the split is the preserving move. DemoBlockedHistory.cs is new.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

DemoBlockedHistoryBackfillHandler

DemoBlockedHistoryBackfillHandler\(ILeafUnitItems\, IUpperUnitItems\, IUnitReader\, IConnectionReader\, IBlockedItemService\, DemoBlockedHistory\)

DemoBlockedHistory

DemoBlockedHistory\(IBackdatedBlockedSpells\, IBlockedCountSnapshotRepository\, ILighthouseClock\, ILogger\<DemoBlockedHistory\>\)

##### Laws

###### L4

```text
A demo upper unit that has old snapshots but no spells still gains its spells.
```

Invariant

Application

DemoBlockedHistory

###### Treatment

Finite

###### Cases

```text
Snapshots from before exist, spells do not.
```

```text
One order of two steps; one state shows it.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/Policies\/DemoHistoryOverOldSnapshotsTest\.cs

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs

Extend

```text
Keeps the port and the order of loading; loses the rest and the suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoScenarios\.cs

Create

```text
The list of scenarios.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataClearance\.cs

Create

```text
Removes what an earlier load left.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoUnits\.cs

Create

```text
Loads the units of every level.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDeliveries\.cs

Create

```text
Loads the deliveries with their history.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoVotes\.cs

Create

```text
Loads the sizing votes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataRegistration\.cs

Create

```text
AddDemoData(), used by Program.cs and by the tests that register by hand.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

```text
Calls AddDemoData() in place of the registration of the service and its parts.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataServiceTest\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingDemoDataReplacesTheStoredConnectionsTest\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingTheThreeLevelDemoTest\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Construction or registration only. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleArchUnitTest\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

Extend

```text
The entries of the service move to the classes that need them; membership lists name every new class.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DemoDataStateEnteredSeamIntegrationTest\.cs

Extend

```text
Runs on ServicePortHarness instead of a host; rows and assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses DemoDataStateEnteredSeamIntegrationTest.
```

ARCHITECTURE\.md

Extend

```text
The edges of the demo data name the classes that hold them.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
The edges of the demo data name the classes that hold them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDeliveriesTest\.cs

Create

```text
The made-up history of the demo delivery, day by day; a gap the mutation run found.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoScenariosTest\.cs

Create

```text
The units each scenario brings; a gap the mutation run found.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoUnitsTest\.cs

Create

```text
What is staged when a new unit is saved; a gap the mutation run found.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
One test on a fixed dataset uses pinned draws; found by the fast tests of this slice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/HowManySimulationTest\.cs

Extend

```text
Two tests on a fixed dataset use pinned draws; found by the fast tests of this slice.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~DemoDataLoadsInItsOrderTest|FullyQualifiedName~DemoDataServiceTest|FullyQualifiedName~LoadingDemoDataReplacesTheStoredConnectionsTest|FullyQualifiedName~LoadingTheThreeLevelDemoTest|FullyQualifiedName~DemoDataStateEnteredSeamIntegrationTest|FullyQualifiedName~DemoControllerTest|FullyQualifiedName~LeafCapacityInForecastingTest|FullyQualifiedName~UnitReadsItsSubsetTest|FullyQualifiedName~NumbersStayTheSameTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~Architecture.DataOwnership|FullyQualifiedName~PlatformLane|FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest|FullyQualifiedName~RefinementModuleArchUnitTest|FullyQualifiedName~RefinementModuleBoundariesArchUnitTest|FullyQualifiedName~OtherModulesReadUnitsThroughThePortsArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataLoadsInItsOrderTest\.cs

None.

None.

#### Public oracle

```text
DemoDataService.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, IDemoDataService.LoadScenarios loads a scenario over an instance that already holds demo data, on an in-process SQLite database, while the calls to the stores are written down in order.
```

```text
Before: the list test fails and names DemoDataService.cs, and the order test passes. After: both pass; everything old is removed first, then come the connection, the leaf units, the upper units from the bottom up, the deliveries and the votes.
```

```text
DemoDataService calls DemoDataClearance after DemoUnits, or DemoUnits loads the top level before the level below: the recorded order differs and the support test fails.
```

##### Promises

P3

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
DemoDataService : IDemoDataService (same file, scoped) keeps GetAllScenarios, LoadScenarios and AddDemoWorkTrackingSystemConnection, and calls its parts in the order of today: clear, connection, leaf units, the units right above, the top level, the burnup delivery, the delivery over several leaf units, the votes. DemoController is unchanged.
```

```text
DemoScenarios (scoped, no parameters) takes GetFreeScenarios, GetPremiumScenarios and CreatesScenario. It is scoped and not a singleton, because the scenario objects can be changed.
```

```text
DemoDataClearance takes the removal of units, levels and connections, order as today. DemoUnits takes the loading of the units of every level with TopLevelWords. DemoDeliveries takes both deliveries with all burnup constants and the JSON options. DemoVotes takes the votes with DemoVoter and DemoSizingVote. All are scoped, without interface, in Platform/DemoData, because only DemoDataService asks them.
```

```text
New support test DemoDataLoadsInItsOrderTest: loads twice at the port on SQLite, writes down the calls to IUnitStore, IDemoLevels, IConnectionStore, IDeliveryRepository and ISizingLogRepository through recording wrappers, and compares with the order: the upper units go, then the leaf units, then IDemoLevels.KeepOnlyTheTeamsAndTheLevelRightAboveThem, then the connections, and only then is anything added. It registers every class of the namespace Platform.DemoData found by reflection, so it names no class of the split and stays valid after it. Deliberate breaks, each makes it fail: clear after the units; keep the levels before the units are removed.
```

```text
Trap, clear before load: held by DemoDataService.LoadScenarios; the order inside the clearing is held by DemoDataClearance and the order of the levels by DemoUnits and its caller. LoadingDemoDataReplacesTheStoredConnectionsTest proves it for connections and LoadingTheThreeLevelDemoTest for the levels. Nothing today pins the whole order with leaf units, the clearing of the levels, deliveries and votes; DemoDataLoadsInItsOrderTest does.
```

```text
Registration: DemoDataRegistration.AddDemoData() in Platform/DemoData registers IDemoDataService and its five parts, like the publishing of usage data registers itself. Program.cs calls it, and so do the tests that register the service by hand. This changes Program.cs, so the full integration suite must run; it does so with the full gates before the one push.
```

```text
Lists. WritesIntoAnotherContextsTable: Delivery and DeliveryMetricSnapshot go to DemoDeliveries; Unit goes to DemoDataClearance and DemoUnits, only where the compiled code writes one. PlatformLaneBoundariesArchUnitTest: the two delivery edges go to DemoDeliveries, the sizing-log edge to DemoVotes. The edge to the refinement settings goes to DemoUnits in both Refinement tests. PlatformLaneMembership must equal the compiled types, so every new class has an entry; DemoData stays one folder, so PlatformDatabaseAndSeedingLayoutArchUnitTest needs no change. The rule about reading units through the ports names every class of the split. A target is never added. Searched and not needed: the rules of Work Items, Refinement, Tracker integration and the blackout events name the namespace Platform.DemoData, so they cover every new class.
```

```text
Slow test, DemoDataStateEnteredSeamIntegrationTest (2 rows). Its subject is the refresh of work items over the demo files, not DemoDataService. Both rows stay in their file and move onto ServicePortHarness: the entered state of items in progress, with the blocked and the stale one; and the pace band of the last Doing state against the Cycle Time. File and class keep their name, so WorkItemsUnitTestPlacementTest is unchanged. The test holds its own set-up; no shared file was needed.
```

```text
Unit tests. The mutation run showed three gaps older than the split, closed by three new classes in Platform/DemoData: DemoDeliveriesTest (the stored history of the demo delivery on five of its days), DemoScenariosTest (the units of each scenario on every level, and whether it needs Premium) and DemoUnitsTest (a new unit is saved with its capacity, its refinement settings or its default size guess, and a load without a top-level unit asks for no level). Expected values are plain numbers, not the formula again.
```

```text
Pinned draws. One test in ForecastServiceTest and two in HowManySimulationTest read a forecast of a fixed dataset with fresh random draws, and one missed its range by chance in the fast tests of this slice. They use pinned draws now; ranges and seed stay, and only test code changes. The fast tests are not repeated for this slice (maintainer, 2026-12-28, D11), an exception to D6 for S4 only.
```

##### Constraints

None.

##### Reuse

DemoDataService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DemoData\/DemoDataService\.cs\:17

Extend

```text
Keeps IDemoDataService, its one caller and the order of loading.
```

IDemoDataFactory

Lighthouse\.Backend\/Lighthouse\.Backend\/Factories\/IDemoDataFactory\.cs\:5

Reuse

```text
Still makes the units and connections of a scenario; the parts decide what is stored and when.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
DemoDataService.cs: its private nested records move with their only user as part of the split. The new files hold one class each; the other touched files change a registration or a list.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

DemoDataService

DemoDataService\(IConnectionStore\, IDemoDataFactory\, DemoScenarios\, DemoDataClearance\, DemoUnits\, DemoDeliveries\, DemoVotes\)

DemoScenarios

DemoScenarios\(\)

DemoDataClearance

DemoDataClearance\(IUnitReader\, IUnitStore\, IConnectionReader\, IConnectionStore\, IDemoLevels\)

DemoUnits

DemoUnits\(IUnitStore\, IDemoDataFactory\, ILeafCapacityStore\, IDefaultSizeGuessStore\, IRefinementSettingsStore\, IDemoLevels\)

DemoDeliveries

DemoDeliveries\(IDeliveryRepository\, IDeliveryMetricSnapshotRepository\, ILighthouseClock\)

DemoVotes

DemoVotes\(ISizingLogRepository\, ILighthouseClock\)

##### Laws

###### L2

```text
Loading demo data removes everything old before it adds anything, and adds connection, leaf units, upper units from the bottom up, deliveries and votes in that order.
```

Invariant

Application

DemoDataService

###### Treatment

Finite

###### Cases

```text
A scenario loaded over an instance that holds another one.
```

```text
The order is one fixed sequence.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/DemoDataLoadsInItsOrderTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingDemoDataReplacesTheStoredConnectionsTest\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingTheThreeLevelDemoTest\.cs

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

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SizingLogQuery\.cs

Create

```text
The log of one item.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/ISizingLogQuery\.cs

Create

```text
Port for the controller, with SizingLog and SizingLogLine.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs

Extend

```text
Keeps the view; loses the log and the suppression.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/IRefinementViewQuery\.cs

Extend

```text
Loses LogOf, SizingLog and SizingLogLine; VoterNames stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/RefinementModule\.cs

Extend

```text
Registers ISizingLogQuery scoped.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/RefinementController\.cs

Extend

```text
The log action asks ISizingLogQuery.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/RefinementViewQueryTest\.cs

Extend

```text
Construction only until the split is green; then its log rows move, unchanged, to SizingLogQueryTest.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Refinement\/Application\/SizingLogQueryTest\.cs

Create

```text
The log rows of RefinementViewQueryTest, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Registers ISizingLogQuery and asks it for the log. Assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/RefinementControllerTest\.cs

Create

```text
A unit that does not exist, and the names in a row.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembership\.cs

Extend

```text
Names SizingLogQuery and ISizingLogQuery; the unit-test list becomes fourteen files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs

Extend

```text
Names SizingLogQuery and ISizingLogQuery; the unit-test list becomes fourteen files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

Extend

```text
Names SizingLogQuery and ISizingLogQuery; the unit-test list becomes fourteen files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementUnitTestsBesideTheModuleArchUnitTest\.cs

Extend

```text
Names SizingLogQuery and ISizingLogQuery; the unit-test list becomes fourteen files.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementListAtThePortTest\.cs

Create

```text
Rows of Slice02RefinementListTest at the port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/Slice02RefinementListScenarios\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/Slice02RefinementListSpecifications\.cs

Extend

```text
Removed when its rows have moved.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses Slice02RefinementListTest.
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Names the query for the log beside the one for the view.
```

ARCHITECTURE\.md

Extend

```text
The entry of Refinement names the query for the log and counts four ports instead of three.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAcceptanceTest\.cs

Extend

```text
The shared base class loses two helpers that only the moved rows called.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementPortGivens\.cs

Extend

```text
The set-up steps of the moved refinement list rows; the guard over the port tests lets no port class set up a unit itself.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemRefreshShapeArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "FullyQualifiedName~WorkItemRefreshShapeArchUnitTest&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~RefinementViewQueryTest|FullyQualifiedName~SizingLogQueryTest|FullyQualifiedName~RefinementListAtThePortTest|FullyQualifiedName~RefinementControllerTest|FullyQualifiedName~Slice12CommentsTest|FullyQualifiedName~RefinementWithoutSignInWireContractTest|FullyQualifiedName~RefinementVotesControllerTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~RefinementMembershipArchUnitTest|FullyQualifiedName~RefinementModuleBoundariesArchUnitTest|FullyQualifiedName~RefinementModuleArchUnitTest|FullyQualifiedName~RefinementUnitTestsBesideTheModuleArchUnitTest|FullyQualifiedName~OtherModulesReadUnitsThroughThePortsArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
RefinementViewQuery.cs is taken off the list, then TheFilesSilencingTheParameterCountRule_AreTheListedOnesAndNoWorkItemsFile reads the production files. Beside it, the log of an item that is not on the unit's refinement list is asked for.
```

```text
Before: the list test fails and names RefinementViewQuery.cs. After: it passes, and the log of that item is still not found.
```

```text
IsListed stays behind in RefinementViewQuery and SizingLogQuery answers from the sizing log alone: the item outside the list gets a log, and The_log_of_a_Work_Item_that_is_not_in_refinement_is_not_found fails.
```

##### Promises

P4

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
RefinementViewQuery : IRefinementViewQuery (same file, scoped) keeps ForTeam, Refines, RowFor and LogsOn.
```

```text
SizingLogQuery : ISizingLogQuery (same folder, scoped) takes LogOf, IsListed and LineFor. The interface has LogOf with the signature of today; the records SizingLog and SizingLogLine move with it into ISizingLogQuery.cs, namespace unchanged. VoterNames stays with the view, which uses it too.
```

```text
Callers. RefinementController takes both ports, 4 parameters: the view for the tab, ISizingLogQuery for the log action. It gets a narrow suppression of S6960, which reads the two ports as two jobs: the view and the log of one item are one resource under one route and one permission, and the GraphQL rework changes the controllers anyway (maintainer, 2026-12-28, D10, for the reason of M5). It does not touch S107. RefinementVotesController and APIHelpers ask for the view only and stay as they are. Registration: RefinementModule adds AddScoped<ISizingLogQuery, SizingLogQuery>().
```

```text
Lists. RefinementMembership must equal the code: a file entry for SizingLogQuery.cs, a port file ISizingLogQuery.cs with its three types, which leave the entry of the old port file. RefinementModuleBoundariesArchUnitTest: both types in the layer map, and the edge to ISizingLogRepository also for SizingLogQuery, same target as today, so the listed edges go from six to seven, because both classes read the sizing log. ADR-270 gives the numbers: seven edges, and 43 types in Application (it said 40, and it was 41 before the split). The rule about reading units through the ports names SizingLogQuery and keeps RefinementViewQuery: the view reads no units through the port any more, and the rule still forbids it to read them through a repository. RefinementUnitTestsBesideTheModuleArchUnitTest lists SizingLogQueryTest; its number and the word in its name and texts change from thirteen to fourteen with the commit that moves the tests, not with the split, which adds a file to a complete list and loosens nothing. RefinementModuleArchUnitTest finds the read path by its namespace, without the commands, so its two rules against writing on a read cover SizingLogQuery without a change. The made-up names in RefinementMembershipArchUnitTest and in the Tracker integration rules stay.
```

```text
Trap, an item that is not on the unit's list: held by SizingLogQuery, whose LogOf asks IsListed before it reads the log. Proven by AWorkItemOutsideTheTeamsRefinementHasNoLog and AnUnknownTeamOrOneThatDoesNotRefineHasNoLog in SizingLogQueryTest, where they moved from RefinementViewQueryTest, and by the wire contract row The_log_of_a_Work_Item_that_is_not_in_refinement_is_not_found, a file this slice does not touch. No test is missing.
```

```text
Slow tests, the rest of that class. To a new unit test RefinementControllerTest: a unit that does not exist is not found; no row carries an age or a category, read from the serialized RefinementViewDto. Deleted: a caller without a role, because Somebody_without_a_role_on_the_Team_can_neither_open_the_tab_nor_vote in Slice15VotesWithAnAccountTest asks for the same tab. The limit of two seconds on three hundred items is not copied, because Three_hundred_Work_Items_in_refinement_still_answer_with_a_verdict_within_two_seconds in Slice05NeedAndVerdictTest already proves it at the port, without a host, for a warm read of three hundred items (Slice05NeedAndVerdictSpecifications.cs, line 129); that test stays as it is, so nothing is lost. The log rows of Slice12CommentsTest already run at the port. A row is deleted only after a deliberate break shows that the named test fails.
```

```text
Unit tests. RefinementViewQueryTest keeps its name. Its log rows move after the split is green, in a commit of their own, to SizingLogQueryTest. One stays: TheLogNamesWhoCurrentlyVotesEachAnswerAndAgreesWithTheRowsSplit (three cases) compares the voters in the log with the split of the row, so it needs both classes. One row is new there: AUnitThatRefinesAndIsHandedNoConnectionHasNoView. The law rests on the wire contract file, so it is not proven only by a file the slice changes.
```

```text
Slow tests, Slice02RefinementListTest. Of its fifteen rows on a web host ten are read at the port, two ask the controller directly and three are deleted; its two files are gone. To RefinementListAtThePortTest, on the base RefinementAtThePortTest with its set-up RefinementPortGivens, which gains AUnitWithAStateMapping, TheUnitSavesItsRefinementStates and RefinementStatesStoredFor, because PortGivensGuardTest lets a port class set up a unit only through it: backlog order; what each row names; a mapped state name; another case; an empty list; a unit nobody set up; items of another unit; a state taken out of Doing; opening changes nothing; three hundred items in backlog order. Deleted: equal ranks by id and numeric ranks (RefinementListTest).
```

```text
Fast tests. They are not repeated for this slice (maintainer, 2026-12-28, D12), an exception to D6 for S5 only. On 03b90f9b8 18147 of 18148 passed; the one failure was PortGivensGuardTest, because RefinementListAtThePortTest set up its unit itself. The fix changes tests only, the classes concerned run again, and the full dotnet test before the push covers the rest.
```

##### Constraints

None.

##### Reuse

RefinementViewQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/RefinementViewQuery\.cs\:9

Extend

```text
Keeps the view and its port.
```

SizingLogQuery

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Application\/SizingLogCommands\.cs

CreateNew

```text
SizingLogCommands writes the log. A read does not belong in the class that carries out the votes.
```

##### Impact

None.

##### Agreement

None.

##### Not applicable

prefactoring

```text
RefinementViewQuery.cs holds one type. IRefinementViewQuery.cs holds the records of its answer; those of the log leave with their port as part of the split, and the ones of the view stay with the view.
```

##### Boundaries

None.

##### Observations

None.

##### Equality

None.

##### Constructors

RefinementViewQuery

RefinementViewQuery\(RefinementList\, SleYardstickResolver\, ISizingLogRepository\, VoterIdentityResolver\, StageRuleMatcher\, RefinementNeedCalculator\, IRefinementSettingsStore\)

SizingLogQuery

SizingLogQuery\(IUnitReader\, IRefinementSettingsStore\, RefinementList\, ISizingLogRepository\, VoterIdentityResolver\)

##### Laws

###### L3

```text
An item that is not on the unit's refinement list has no log.
```

Invariant

Application

SizingLogQuery

###### Treatment

Finite

###### Cases

```text
An item of the unit in another state.
```

```text
A unit that does not exist or does not refine.
```

```text
The check has one place and a closed set of cases.
```

###### Evidence

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/Refinement\/RefinementWithoutSignInWireContractTest\.Log\.cs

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
