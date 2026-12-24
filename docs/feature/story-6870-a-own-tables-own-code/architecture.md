# Architecture brief: story\-6870\-a\-own\-tables\-own\-code

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/Adapters\/Persistence\/ReportRepository\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/Adapters\/Persistence\/SizingLogRepository\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/OrphanedFeatureCleanupService\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/UsageDataConsentRepository\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/UsageData\/IUsageDataConsentRepository\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/OrphanedFeatureCleanupService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/ReportRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/SizingLogRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/UsageDataConsentRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IUsageDataConsentRepository\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Reports\/ReportsModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Refinement\/RefinementModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementMembershipArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementLivesInItsModuleArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RefinementModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsMembershipArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsLivesInItsModuleArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReportsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsModuleBoundariesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the write rule over the compiled backend with the six lines of ReportRepository, SizingLogRepository, UsageDataConsentRepository and OrphanedFeatureCleanupService deleted from the list
```

```text
The rule passes: no writer outside a module writes a report, a report note, a sizing log entry or a usage data consent, or deletes orphaned Features and their work
```

```text
The rule names one of the four classes, or another list of the rule grows
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/AppSettingSeeder\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/OptionalFeatureSeeder\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/TerminologySeeder\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/CategoryListNormalisationSeeder\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/AppSettingSeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/OptionalFeatureSeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/TerminologySeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Seeding\/CategoryListNormalisationSeeder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Program\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/OrganisationSetupModule\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformDatabaseAndSeedingLayoutArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneUnitTestPlacementTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupMembership\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupModuleBoundariesArchUnitTest\.cs

Extend

None.

ARCHITECTURE\.md

Extend

None.

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearWhileTheDatabaseIsOpenTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreStopsWhenNoStoredCredentialCanBeReadTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreWithoutUnreadableCredentialsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FieldsOnMapping\/AdditionalFieldsEditTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/AFieldInUseCannotBeRemovedTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/LevelDefaultsEditTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/LevelDefaults\/PreviousShapeConnection\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingEditTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionMappingFirstWriteRaceTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CopyMappingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsMappedOnTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LevelsShownTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneFreshnessValueTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RemoveLevelAboveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/StartingTypesAtTheServicePortTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/TwoLevelsFromTerminologyTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitServicesAsTheProductBuildsThem\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsTakeOnlyConnectionsThatFillTheirLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeKeepsPortfolioTypesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeNotesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpperItemsReadTheirUnitsBelowTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/NamesTheReaderMayReadTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/AddLevelAnywhereTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByRuleAndSourceOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/FreeTierByPositionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ItemsWithoutParentTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitCountsPerLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitOnALevelAboveTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UnitSizeOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperUnitMetricsOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/UpperUnitsWriteNothingTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WriteBackOnMapping\/WriteBackMappingsEditTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/CategoryListOwnershipGuardTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OverTimeReconstructionSeamArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersNoLimitsWireContractTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederIsolationTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/CategoryListNormalisationSeederOnBothProvidersTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/UsageData\/TeamSizingUsageEventsTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/LevelDefaults\/LevelDefaultsSaveMovesTheConnectionVersionTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingTheThreeLevelDemoTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Seeding\/AppSettingSeederTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Seeding\/CategoryListNormalisationSeederTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Seeding\/OptionalFeatureSeederTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Seeding\/TerminologySeederTests\.cs

Extend

None.

Scripts\/test\-timings\/tests\/test\_check\_budget\_time\_budgets\.py

Extend

None.

Scripts\/test\-timings\/test\-time\-budget\.json

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/AppSettingSeederTests\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/OptionalFeatureSeederTests\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/TerminologySeederTests\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Startup\/CategoryListNormalisationSeederTests\.cs

Create

None.

\.claude\/commands\/update\-docs\.md

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ForecastsAskedFor\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitKeyedRows\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsDeletedTogetherTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsOnLevelsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastInputsForgottenAtStartSeederTests\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/StartUpSeederOrderPinTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~StartUpSeederOrderPinTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs

None.

None.

#### Public oracle

```text
Read the start-up registrations in order, and run the write rule with the four seeder lines deleted from the list
```

```text
The start-up steps run in the same order as before, and the write rule passes without the four lines
```

```text
A start-up step runs earlier or later than before, or the rule names one of the four seeders
```

##### Promises

P3

P2

#### Prefactoring

None.

#### Records

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/UpperUnitEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/LeafUnitEndpoints\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/NewAdditionalFieldTargets\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/InProgressFeatureResolution\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValues\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/WriteBackMappingDefinitionDto\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the write rule with the five lines of the two unit endpoints, the new-field targets, the not-tracked Feature and the closure record deleted from the list
```

```text
The rule passes without the five lines, and saving a unit, saving a new field with its write-back, listing Features in progress and archiving a Delivery answer and store the same as before
```

```text
The rule names one of the five writers, or one of these actions stores or answers something else
```

##### Promises

P4

P2

#### Prefactoring

None.

#### Records

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/WritesIntoAnotherContextsTable\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OwnerOnlyWriteFixtures\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Startup\/CategoryListNormalisationSeeder\.cs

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

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/AnAggregateInModelsCountsAsItsContextArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~AnAggregateInModelsCountsAsItsContextArchUnitTest
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~OnlyTheOwnerWritesItsTablesArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the write rule over made-up aggregates in Models, one that writes its own context's table and one that writes another context's, and over the compiled backend
```

```text
The first aggregate is allowed, the second is named as writing across contexts, and a Models type without an owner stays on the list of writers outside a module
```

```text
The rule stays silent about an aggregate that writes another context's table
```

##### Promises

P5

P2

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
