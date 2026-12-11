# Architecture brief: story\-6785\-s08\-f4\-features\-by\-id

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
A Delivery refers to its Portfolio and its Features by id. At the end Delivery { PortfolioId, FeatureIds } holds ids and rules (archived, source-bound, same set); it navigates into no other context and computes no number. The table DeliveryFeature stays as it is.
```
Governed slices: S1, S2, S3, S4, S5

#### D2

```text
Owners. Delivery (Models): which Feature ids it holds, the refusals, the concurrency token. DeliveryMetrics (Promises Domain, pure domain service because the sum spans the Delivery, its Features and their forecasts): the numbers. DeliveryContents (Promises Application): one Delivery with its Features and their forecasts; it sits in Application because the API may not reach Promises Domain. DeliveryContentsReader (Promises Application): asks each port once for all Deliveries of a call. IFeatureWorkReader (Work Items Contracts; adapter in its Adapters/Persistence): the Features with given ids and their work, untracked, ascending id, an unknown id left out. IItemForecastReader: unchanged.
```
Governed slices: S2, S3

#### D3

```text
Features reach the numbers by id, never as the Features of the Portfolio: a Feature that left the Portfolio still counts.
```
Governed slices: S3, S4, S5

#### D4

```text
Mapping: DeliveryFeature { DeliveryId, FeatureId } is a plain mapped entity in Models owned by the Delivery through a private list, with no property pointing at Feature; FeatureId keeps the column FeaturesId. Rejected: owned collection (loads and deletes with the Delivery), private navigation (the ratchet sees it), a column of ids (migration, loses the cascade).
```
Governed slices: S4

#### D5

```text
No model for the id list, the numbers and the reads: each is a pure or stateless function with no protocol, retry or crash window. No model for the archive/refresh race: the protocol is the existing concurrency token, which this Story does not change; the pins and the race tests check it on a real database. No formal result is claimed. A property test of replace/sync/archive sequences is the choice of the S4 oracle author. Liveness: not applicable, nothing here must eventually happen.
```
Governed slices: S1, S2, S3, S4, S5

### Constraints

#### K1

```text
Behaviour-free: every route, status, message, body shape, order of refusals, stored row and column stays. No migration: if NoPendingModelChangesTest reports a difference, stop and tell the host.
```
Governed slices: S1, S2, S3, S4, S5

#### K2

```text
Every ratchet lands in the slice that shrinks its list; a baseline line is deleted by craft, never in the frozen oracle.
```
Governed slices: S1, S2, S4, S5

#### K3

```text
An approved oracle must still compile and mean the same after later slices. So the S3 and S4 oracles use no member a later slice removes or changes: not Delivery.Features, ReplaceFeatures, SyncFromSource or GetFeaturesByIds, and no constructor of DeliveriesController or the snapshot handler. They resolve services from the in-process SQLite harness, arrange links with rows in the table DeliveryFeature, and act through the controller actions, IDeliveryRuleService and the repository reads.
```
Governed slices: S3, S4

#### K4

```text
No bound on the number of Features or Deliveries is given or added; a count-of-statements check is constant in both.
```
Governed slices: S3

#### K5

```text
BlackoutPeriodsFor keeps getting all Deliveries of the round, not only those being published. Reviewer check in S2 and S3.
```
Governed slices: S2, S3

### Reuse

None.

### Impact

None.

### Agreement

None.

### Not applicable

contract_tests

```text
Producers and consumers ship in one deployable and one commit. The stored tables and the wire bodies do not change and are held by NoPendingModelChangesTest, JoinTablesArePinnedTest and the DTO tests.
```

agreement

```text
No shared contract changes: routes, DTOs, tables, columns and events stay; only in-process members change, with every caller in the same slice.
```

### Boundaries

```text
DeliveriesController actions, the snapshot and publishing handlers, and IDeliveryRuleService, all without a web host
```

#### Driven ports

```text
IDeliveryRepository
```

```text
IFeatureWorkReader (Work Items, new)
```

```text
IItemForecastReader (Forecasting, unchanged)
```

```text
API and handlers -> Promises Application -> Promises Domain -> Models; Promises Application -> contracts of Work Items and Forecasting. Models sees no module and no DTO.
```

#### Failures

None.

### Observations

```text
The numbers, Feature ids and refusals a Delivery shows, the rows stored for it, and the SQL statements of a read
```

response DTO\, stored rows\, statement count

```text
In which class a number is computed; that is held by the architecture rules
```

### Equality

Feature set of a Delivery

```text
Two sets are the same when they hold the same ids; order and repeats do not count. Reading gives ascending ids.
```

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

Admitted

```text
A Delivery holding no Feature, or Features no longer in its Portfolio
```

Delivery

Excluded

```text
The same Feature twice in one Delivery, or a link to a Feature that is not stored
```

Table DeliveryFeature \(key and foreign key\)

Unknown

```text
A Feature deleted between reading the ids and reading the Features: it is left out of the numbers, as in the split read today
```

DeliveryContentsReader

### Models

None.

### Closure

```text
Every slice
```

Safety

Pass

DesignedNotBuilt

```text
The key and foreign keys of the stored table, the ratchets, and the pins of each slice; no checker result is claimed
```

##### Evidence

None.

```text
Every slice
```

Inhabitation

Pass

DesignedNotBuilt

```text
Feature ids from a hand edit, a rule or a source -> Delivery -> link rows -> repository reads
```

##### Evidence

None.

```text
Every slice
```

PublicReachability

Pass

DesignedNotBuilt

```text
Deliveries routes, snapshot and publishing handlers -> DeliveryContentsReader -> IFeatureWorkReader and IItemForecastReader -> DeliveryMetrics -> response, snapshot row, published text
```

##### Evidence

None.

```text
Every slice
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: no step must eventually happen; the refresh retry is unchanged
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Second set, walked over the design: no Deliveries at all; a Feature in two Deliveries; a Delivery deleted after a re-match; a restore of an older backup
```

```text
Each reads, deletes and restores as before: ids are asked once each, the link rows go by the database cascade, the tables are the same
```

```text
None
```

```text
One read per Delivery; a delete answered 409; a backup that does not fit
```

```text
Walked through, not executed
```

Oracles of S3 and S4

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
Portfolio property goes, PortfolioId stays
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Same foreign key and cascade, mapped without a navigation
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
Drops the load of the Portfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

```text
Line Delivery.Portfolio is deleted
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Sets PortfolioId instead of Portfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Sets PortfolioId instead of Portfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryKnowsItsPortfolioByIdTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryKnowsItsPortfolioByIdTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~JoinTablesArePinnedTest|FullyQualifiedName~ItemForecastReaderRelationalTest|FullyQualifiedName~ForecastRoundWritesThroughTheStoreRelationalTest"
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the database model EF builds, and on SQLite store two Portfolios with a Delivery each and delete one Portfolio
```

```text
The Delivery has no navigation to Portfolio, its PortfolioId is a required foreign key that cascades, and only the deleted Portfolio's Delivery is gone
```

```text
Today's navigation; a mapping that leaves out the foreign key or restricts the delete
```

##### Promises

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
Pin P4, Portfolio part: deleting a Portfolio deletes its Deliveries (green before and after).
```

##### Constraints

None.

##### Reuse

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Extend

```text
Same column, key and cascade as today, in the form other entities use
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
Portfolio property goes, PortfolioId stays
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:8

Extend

```text
Drops the load of the Portfolio
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:8

Extend

```text
Line Delivery.Portfolio is deleted
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:25

Extend

```text
Sets PortfolioId instead of Portfolio
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:55

Extend

```text
Sets PortfolioId instead of Portfolio
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Changed

```text
Portfolio property goes, PortfolioId stays
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Changed

```text
Same foreign key and cascade, mapped without a navigation
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Changed

```text
Drops the load of the Portfolio
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Changed

```text
Line Delivery.Portfolio is deleted
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Migrated

```text
Sets PortfolioId instead of Portfolio
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Migrated

```text
Sets PortfolioId instead of Portfolio
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No preserving move is needed before the change, and splitting a touched file only for its layout is out of scope here. Each changed production file holds one type; touched rule and test files keep their shape.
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

###### T1

```text
No entity of Promises navigates into Portfolio; the list of cross-context navigations loses Delivery.Portfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Create

```text
The numbers, bodies moved unchanged from Delivery
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Create

```text
One Delivery with its Features and forecasts; here still filled from Delivery.Features
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryCompletionForecast\.cs

Create

```text
Moved from Models/Forecast, unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryForecastRow\.cs

Create

```text
Moved from Models/Forecast, unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs

Extend

```text
Moves away
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs

Extend

```text
Moves away
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
CalculateMetrics, LeafUnitsWithoutForecast and their helpers go
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Takes DeliveryContents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

```text
Takes DeliveryContents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Extend

```text
Takes the numbers from DeliveryContents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Extend

```text
Passes DeliveryContents on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Passes DeliveryContents on
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryCompletionForecastTest\.cs

Create

```text
Test of the moved type, beside it
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/BlackoutForecastShiftSeamArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryNamesNoForecastArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PromisesMembershipArchUnitTest|FullyQualifiedName~PromisesLayoutArchUnitTest|FullyQualifiedName~PromisesModuleBoundariesArchUnitTest|FullyQualifiedName~KernelCatalogueArchUnitTest|FullyQualifiedName~ForecastLogicLivesInForecastingArchUnitTest|FullyQualifiedName~DeliveryGrainSeamArchUnitTest|FullyQualifiedName~BlackoutForecastShiftSeamArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryJointForecastTest|FullyQualifiedName~DeliveryFeatureSizeTest|FullyQualifiedName~FeatureMissingForecastRowTest|FullyQualifiedName~FeatureUnknownForecastTest|FullyQualifiedName~InstanceDayAnchorEntityTest|FullyQualifiedName~DeliveryCompletionForecastTest|FullyQualifiedName~Tests.API.DTO.|FullyQualifiedName~DeliveryMetricValuesProjectorTest|FullyQualifiedName~DeliveryForecastPublishingServiceTest|FullyQualifiedName~DeliveryMetricSnapshotRecordingHandlerTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled backend and collect the forecast types that Delivery names; run the same rule on a made-up offender
```

```text
Delivery names none and the made-up offender is named; the existing tests of the numbers pass with every asserted value unchanged
```

```text
Today's CalculateMetrics and LeafUnitsWithoutForecast are named
```

##### Promises

P1

#### Prefactoring

None.

#### Records

##### Decisions

```text
Commits: the edit, then the two-file move right after it; the membership rule is red between the two. DeliveryMetricsProjection, DeliveryFeatureMetric and DeliveryWhenPercentile stay in Models, but are no longer reached by Delivery, so their rows in the membership rule and the catalogue change too.
```

##### Constraints

None.

##### Reuse

DeliveryCompletionForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs\:6

Reuse

```text
Moved unchanged; the only place that combines the Teams' forecasts
```

DeliveryMetricsProjection

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryMetricsProjection\.cs\:6

Reuse

```text
Already the carrier of the numbers; stays in Models because the API reads it
```

DeliveryMetrics

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

CreateNew

```text
No Promises type computes today, and Delivery must stop computing
```

DeliveryContents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

CreateNew

```text
No existing type owns this. One Delivery with its Features and forecasts; here still filled from Delivery.Features
```

DeliveryCompletionForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryCompletionForecast\.cs

CreateNew

```text
No existing type owns this. Moved from Models/Forecast, unchanged
```

DeliveryForecastRow

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryForecastRow\.cs

CreateNew

```text
No existing type owns this. Moved from Models/Forecast, unchanged
```

DeliveryForecastRow

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs\:5

Extend

```text
Moves away
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
CalculateMetrics, LeafUnitsWithoutForecast and their helpers go
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:9

Extend

```text
Takes DeliveryContents
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:13

Extend

```text
Takes DeliveryContents
```

DeliveryForecastPublishingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:12

Extend

```text
Takes the numbers from DeliveryContents
```

DeliveryMetricSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:12

Extend

```text
Passes DeliveryContents on
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:27

Extend

```text
Passes DeliveryContents on
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:14

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:29

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:10

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:9

Extend

```text
Moves to the changed members; no asserted value changes
```

MultiTeamJointForecastDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:13

Extend

```text
Moves to the changed members; no asserted value changes
```

BlackoutForecastShiftDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:10

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:17

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:10

Extend

```text
Moves to the changed members; no asserted value changes
```

InstanceDayAnchorEntityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:17

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:20

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:32

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:31

Extend

```text
Moves to the changed members; no asserted value changes
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Moves to the changed members; no asserted value changes
```

ForecastLikelihoodCapDtoStabilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs\:5

Extend

```text
Moves to the changed members; no asserted value changes
```

FeatureMissingForecastRowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:22

Extend

```text
Moves to the changed members; no asserted value changes
```

FeatureUnknownForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:11

Extend

```text
Moves to the changed members; no asserted value changes
```

AggregatedBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs\:23

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryCompletionForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:17

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryCompletionForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryCompletionForecastTest\.cs

CreateNew

```text
No existing type owns this. Test of the moved type, beside it
```

PromisesMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs\:9

Extend

```text
Rule list follows the change
```

PromisesLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:18

Extend

```text
Rule list follows the change
```

PromisesModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Rule list follows the change
```

PromisesMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs\:18

Extend

```text
Rule list follows the change
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:70

Extend

```text
Rule list follows the change
```

ForecastLogicLivesInForecastingArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs\:16

Extend

```text
Rule list follows the change
```

DeliveryGrainSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs\:12

Extend

```text
Rule list follows the change
```

BlackoutForecastShiftSeamArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/BlackoutForecastShiftSeamArchUnitTest\.cs\:8

Extend

```text
Rule list follows the change
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryMetrics\.cs

Changed

```text
The numbers, bodies moved unchanged from Delivery
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Changed

```text
One Delivery with its Features and forecasts; here still filled from Delivery.Features
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryCompletionForecast\.cs

Changed

```text
Moved from Models/Forecast, unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Domain\/DeliveryForecastRow\.cs

Changed

```text
Moved from Models/Forecast, unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs

Changed

```text
Moves away
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs

Changed

```text
Moves away
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Changed

```text
CalculateMetrics, LeafUnitsWithoutForecast and their helpers go
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Changed

```text
Takes DeliveryContents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Changed

```text
Takes DeliveryContents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Changed

```text
Takes the numbers from DeliveryContents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Changed

```text
Passes DeliveryContents on
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Changed

```text
Passes DeliveryContents on
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Domain\/DeliveryCompletionForecastTest\.cs

Migrated

```text
Test of the moved type, beside it
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryGrainSeamArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/BlackoutForecastShiftSeamArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No preserving move is needed before the change, and splitting a touched file only for its layout is out of scope here. Each changed production file holds one type; touched rule and test files keep their shape.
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
The numbers depend only on the Feature set, its work, the forecasts, the day and the non-working days.
```

Algebraic

Domain

DeliveryMetrics

###### Treatment

Finite

###### Cases

```text
the existing joint-forecast, size and DTO tests keep every asserted number
```

```text
A finite rule: a few boundary rows fix it, a generated test adds nothing.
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

###### T2

```text
Delivery names no forecast type; DeliveryMetrics, like Delivery before it, combines forecasts only through DeliveryCompletionForecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoForecastArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryNamesNoForecastArchUnitTest|FullyQualifiedName~DeliveryGrainSeamArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

Create

```text
The port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs

Create

```text
Its adapter: Features and their work, two statements
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContentsReader\.cs

Create

```text
One call to each port for all Deliveries
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Extend

```text
Registers the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/PromisesModule\.cs

Extend

```text
Registers the reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
FeatureIds, ascending
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
FeatureIds is not mapped
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
Deliveries read brings no work
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
DeliveryContentsReader in, IItemForecastReader out; archived Deliveries read no contents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Features from the contents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Extend

```text
Filled by the reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

```text
Features from the contents
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Extend

```text
Asks the reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Extend

```text
Asks the reader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Moves to the changed members; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveriesReadTheirFeaturesByIdTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveriesReadTheirFeaturesByIdTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PromisesM|FullyQualifiedName~PromisesLayoutArchUnitTest|FullyQualifiedName~WorkItemsM|FullyQualifiedName~WorkItemsPublishesItsContractsArchUnitTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest|FullyQualifiedName~NoPendingModelChangesTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~API.Integration.FastWithManyFeatures"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On the SQLite harness, services from its container: read the Deliveries of a Portfolio through IDeliveryRepository; call DeliveriesController.GetByPortfolio and the snapshot recording for 1 Delivery with 2 Features and for 5 with 30
```

```text
The Deliveries read hands back no Feature work; the number of SQL statements is the same for both sizes; Feature ids come back ascending in the response and the stored breakdown; a Feature that left the Portfolio still counts; yesterday's snapshot row is unchanged
```

```text
Today's read of the work with the Deliveries; a read per Delivery; an order by rank; numbers taken from the Portfolio's Features
```

##### Promises

P1

P3

P5

#### Prefactoring

None.

#### Records

##### Decisions

```text
Pins, green before the change: P1 (Feature order: ids opposite to rank; response, snapshot and closure record), P5 (yesterday's snapshot unchanged, column for column), P6 (a Feature that left the Portfolio still counts), P7 (statement count the same for 1 Delivery with 2 Features and 5 with 30). If P1 shows another order than ascending id, tell the host. The run of the FastWithManyFeatures classes is recorded. That no reader outside Delivery, its mapping and its repository uses Delivery.Features is a reviewer check, not a test: the member goes in S4 and the compiler holds it from there.
```

##### Constraints

None.

##### Reuse

IItemForecastReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IItemForecastReader\.cs\:6

Reuse

```text
Already reads forecasts by Feature id, once for all
```

FeaturesWithIds

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:42

Reuse

```text
Not for the numbers: it sorts by rank and loads Portfolios and dependencies; S5 uses it for the hand edit
```

IFeatureWorkReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

CreateNew

```text
No contract of Work Items hands out Features with their work by id in id order
```

FeatureWorkReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs

CreateNew

```text
No existing type owns this. Its adapter: Features and their work, two statements
```

DeliveryContentsReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContentsReader\.cs

CreateNew

```text
No existing type owns this. One call to each port for all Deliveries
```

WorkItemsModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs\:15

Extend

```text
Registers the port
```

PromisesModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/PromisesModule\.cs\:5

Extend

```text
Registers the reader
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
FeatureIds, ascending
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Extend

```text
FeatureIds is not mapped
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:8

Extend

```text
Deliveries read brings no work
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:27

Extend

```text
DeliveryContentsReader in, IItemForecastReader out; archived Deliveries read no contents
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:9

Extend

```text
Features from the contents
```

DeliveryContents

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

CreateNew

```text
Filled by the reader
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:13

Extend

```text
Features from the contents
```

DeliveryMetricSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:12

Extend

```text
Asks the reader
```

DeliveryForecastPublishingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:12

Extend

```text
Asks the reader
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:14

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:29

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:10

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:9

Extend

```text
Moves to the changed members; no asserted value changes
```

MultiTeamJointForecastDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:13

Extend

```text
Moves to the changed members; no asserted value changes
```

BlackoutForecastShiftDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:10

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:20

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:32

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:31

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:8

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryReadTracksNoForecastRowsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:16

Extend

```text
Moves to the changed members; no asserted value changes
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Moves to the changed members; no asserted value changes
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:23

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliveryRuleSetRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs\:32

Extend

```text
Moves to the changed members; no asserted value changes
```

DeliverySourceRefusalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs\:31

Extend

```text
Moves to the changed members; no asserted value changes
```

ForecastLikelihoodCapDtoStabilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs\:5

Extend

```text
Moves to the changed members; no asserted value changes
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:25

Extend

```text
Moves to the changed members; no asserted value changes
```

PromisesMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs\:9

Extend

```text
Rule list follows the change
```

PromisesLayoutArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs\:18

Extend

```text
Rule list follows the change
```

PromisesModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:36

Extend

```text
Rule list follows the change
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:21

Extend

```text
Rule list follows the change
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:16

Extend

```text
Rule list follows the change
```

WorkItemsPublishesItsContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs\:14

Extend

```text
Rule list follows the change
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

Changed

```text
The port
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs

Changed

```text
Its adapter: Features and their work, two statements
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContentsReader\.cs

Changed

```text
One call to each port for all Deliveries
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/WorkItemsModule\.cs

Changed

```text
Registers the port
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/PromisesModule\.cs

Changed

```text
Registers the reader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Changed

```text
FeatureIds, ascending
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Changed

```text
FeatureIds is not mapped
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Changed

```text
Deliveries read brings no work
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Changed

```text
DeliveryContentsReader in, IItemForecastReader out; archived Deliveries read no contents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Changed

```text
Features from the contents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryContents\.cs

Changed

```text
Filled by the reader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Changed

```text
Features from the contents
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Changed

```text
Asks the reader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Changed

```text
Asks the reader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRuleSetRefusalTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourceRefusalTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/ForecastLikelihoodCapDtoStabilityTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Migrated

```text
Moves to the changed members; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembership\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesLayoutArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsPublishesItsContractsArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No preserving move is needed before the change, and splitting a touched file only for its layout is out of scope here. Each changed production file holds one type; touched rule and test files keep their shape.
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
Nothing recorded on an earlier day changes.
```

Invariant

Application

DeliveryMetricSnapshotRecordingHandler

###### Treatment

Finite

###### Cases

```text
yesterday's snapshot row equals itself column for column after today's run
```

```text
A finite rule: a few boundary rows fix it, a generated test adds nothing.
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

###### Y2

Stressor

```text
Assumed: the database returns Features by id. Negated: it does not, or a reused read sorts by rank
```

```text
Features appear in ascending id
```

```text
None
```

```text
A reordered response or stored breakdown
```

```text
Ascending id is written down in IFeatureWorkReader
```

IFeatureWorkReader\; pin P1

###### Y3

SinglePointOfFailure

```text
IFeatureWorkReader is the only way the numbers get their Features
```

```text
All held Features are found by id
```

```text
A failing read fails the request as a failing Delivery read does today
```

```text
Numbers worked out from an empty answer
```

```text
None beyond today: same database
```

DeliveryContentsReader

##### Architectural tests

###### T3

```text
Promises reads Features through a contract of Work Items; no new edge on the shrinking lists of Promises or Work Items
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~PromisesModuleBoundariesArchUnitTest|FullyQualifiedName~WorkItemsModuleBoundariesArchUnitTest|FullyQualifiedName~ContextContractsMembershipArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryFeature\.cs

Create

```text
The link row
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
Holds links; replaces by difference; Features and the id-0 branch go
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
The mapping, same table
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
Links in both edit reads; let-go detaches the links too
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

```text
Line Delivery.Features is deleted
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Rule list follows the change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

Extend

```text
Finds the table by its table name; the many-to-many check stays for FeaturePortfolio; every schema assertion stays
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Extend

```text
Loses a line when a touched host test moves down
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice01bDeliveryBindingSpecifications\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice03BrokenSourceSpecifications\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/DeliveryStoresTheIdsOfItsFeaturesTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoPendingModelChangesTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryStoresTheIdsOfItsFeaturesTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~EveryTableHasOneOwnerArchUnitTest|FullyQualifiedName~JoinTablesArePinnedTest|FullyQualifiedName~PromisesMembershipArchUnitTest|FullyQualifiedName~KernelCatalogueArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ArchivedDelivery|FullyQualifiedName~DeliveryFeatureSelectionScopeIntegrationTest|FullyQualifiedName~DeliveriesControllerIntegrationTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~API.Integration.FastWithManyFeatures"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the EF model; on SQLite, with links stored as rows, re-match a Delivery by rule so it gains one Feature and loses one, once alone and once while another session archives it; delete a Feature, a Delivery, and a Delivery another session just re-matched
```

```text
The model gives Delivery no navigation into Feature; the stored links are exactly the new set and a repeat writes nothing; the archived Delivery keeps its Features; deletes leave and remove the same rows as today; a new session reads the ids back through GetById and GetByIdForUpdate
```

```text
Today's navigation; clear-and-refill; a let-go that forgets a removed link; a read without the links
```

##### Promises

P2

P3

P4

#### Prefactoring

None.

#### Records

##### Decisions

```text
First step of craft: the mapping, then NoPendingModelChangesTest for both providers; a difference stops the slice. ReplaceFeatures and SyncFromSource still take Features here and keep only their ids. Pins: P2 (a refresh that lost the race writes no added and no removed Feature), P3 (replace stores exactly the new set, a repeat writes nothing), P4 (Feature and Delivery part of the cascades, and a delete after a re-match), P10 (ids read back in a new session by both reads). If P2 is red before the change, it is a defect of today: tell the host.
```

##### Constraints

None.

##### Reuse

DeliveryFeature

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:625

Replace

```text
The many-to-many becomes a mapped link row on the same table, columns, key, index and cascades
```

TrySaveRecomputedDeliveries

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:57

Extend

```text
The one place that lets go of a lost race
```

DeliveryFeature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryFeature\.cs

CreateNew

```text
No existing type owns this. The link row
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
Holds links; replaces by difference; Features and the id-0 branch go
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:8

Extend

```text
Line Delivery.Features is deleted
```

TableOwnership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs\:24

Extend

```text
Rule list follows the change
```

EveryTableHasOneOwnerArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs\:10

Extend

```text
Rule list follows the change
```

PromisesMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs\:18

Extend

```text
Rule list follows the change
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:70

Extend

```text
Rule list follows the change
```

JoinTablesArePinnedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs\:21

Extend

```text
Finds the table by its table name; the many-to-many check stays for FeaturePortfolio; every schema assertion stays
```

HostUsersStillToMove

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs\:10

Extend

```text
Loses a line when a touched host test moves down
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:14

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:29

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:10

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:9

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

MultiTeamJointForecastDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:13

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

BlackoutForecastShiftDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:10

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:17

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:10

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

InstanceDayAnchorEntityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:17

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:20

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:32

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:31

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs\:7

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryArchivedInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:7

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliverySourceBindingInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:12

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliverySourceSyncInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs\:12

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliverySourceUnavailableInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs\:16

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:8

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryReadTracksNoForecastRowsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:16

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:23

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:11

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliverySourceSyncServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:24

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

Slice01bDeliveryBindingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice01bDeliveryBindingSpecifications\.cs\:17

Extend

```text
Reads FeatureIds; no asserted value changes
```

Slice03BrokenSourceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice03BrokenSourceSpecifications\.cs\:17

Extend

```text
Reads FeatureIds; no asserted value changes
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:30

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

ArchivedDeliveryWriteRefusalIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:32

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveryFeatureSelectionScopeIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:31

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:32

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

DeliveriesControllerIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:14

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:25

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:55

Extend

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/DeliveryFeature\.cs

Changed

```text
The link row
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Changed

```text
Holds links; replaces by difference; Features and the id-0 branch go
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Changed

```text
The mapping, same table
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Changed

```text
Links in both edit reads; let-go detaches the links too
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Changed

```text
Line Delivery.Features is deleted
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/TableOwnership\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/EveryTableHasOneOwnerArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesMembershipArchUnitTest\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Changed

```text
Rule list follows the change
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/JoinTablesArePinnedTest\.cs

Migrated

```text
Finds the table by its table name; the many-to-many check stays for FeaturePortfolio; every schema assertion stays
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/TestHostUseGuardTest\.HostUsersStillToMove\.cs

Changed

```text
Loses a line when a touched host test moves down
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice01bDeliveryBindingSpecifications\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliverySources\/Slice03BrokenSourceSpecifications\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Migrated

```text
Reads FeatureIds; saves Features before the Delivery where it must; no asserted value changes
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No preserving move is needed before the change, and splitting a touched file only for its layout is out of scope here. Each changed production file holds one type; touched rule and test files keep their shape.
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
After a replace, the Delivery holds the given ids, once each, read in ascending order; its version moves only when the set of ids changed.
```

Invariant

Domain

Delivery

###### Treatment

Finite

###### Cases

```text
{A,B} replaced with {A,C}: holds A and C, version moves
```

```text
{A,C} replaced with {C,A}: nothing written, same version
```

```text
A finite rule: a few boundary rows fix it, a generated test adds nothing.
```

###### Evidence

None.

###### L4

```text
An archived Delivery refuses any change of its Features; a source-bound one refuses a replace and takes a sync from its source.
```

Invariant

Domain

Delivery

###### Treatment

Finite

###### Cases

```text
archived: replace and sync refused
```

```text
source-bound: replace refused, sync allowed
```

```text
Already held by DeliveryArchivedInvariantTest and DeliverySourceBindingInvariantTest; they stay green.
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

###### Y4

Stressor

```text
Assumed: a refresh saves before anyone archives the Delivery. Negated: it is archived while the refresh runs
```

```text
The archived Delivery keeps exactly its Features
```

```text
The refresh drops its own change
```

```text
A pending link insert or delete is written by the next save
```

```text
The let-go must detach the links with the Delivery, in TrySaveRecomputedDeliveries only
```

DeliveryRepository\; pin P2

###### Y5

Bypass

```text
A load without the links gives a Delivery with no Features, silently
```

```text
GetById and GetByIdForUpdate both bring the links
```

```text
Delete and scope checks load no link
```

```text
A Delivery read as empty and saved as empty
```

```text
Every new read must include the links
```

DeliveryRepository\; pin P10

##### Architectural tests

###### T5

```text
No entity of Promises navigates into Work Items; the list of cross-context navigations loses Delivery.Features; the table DeliveryFeature keeps its one owner and its schema
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~EveryTableHasOneOwnerArchUnitTest|FullyQualifiedName~JoinTablesArePinnedTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
ReplaceFeatures and SyncFromSource take ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs

Extend

```text
GetFeaturesByIds goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
GetFeaturesByIds goes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Checks the picked ids through IFeatureRepository.FeaturesWithIds, same refusal; passes ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs

Extend

```text
Passes ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs

Extend

```text
Passes ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
Passes ids; no asserted value changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryNamesNoFeatureArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveriesController|FullyQualifiedName~DeliveryRuleServiceTest|FullyQualifiedName~DeliverySourceSyncServiceTest|FullyQualifiedName~DeliveryFeatureSelectionScopeIntegrationTest|FullyQualifiedName~Tests.Models.Delivery"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~API.Integration.FastWithManyFeatures"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Read the compiled backend and collect where Delivery and IDeliveryRepository name Feature; run the same rule on a made-up offender
```

```text
None is named, the made-up offender is; the existing selection and refusal tests pass unchanged in what they assert
```

```text
ReplaceFeatures, SyncFromSource and GetFeaturesByIds taking or giving Features
```

##### Promises

P2

#### Prefactoring

None.

#### Records

##### Decisions

```text
The link row DeliveryFeature is not a Feature and may be named. At finalize: ADR-291 Promises rows, the ADR-270 glossary row for Delivery and the edge to Work Items, ARCHITECTURE.md.
```

##### Constraints

None.

##### Reuse

FeaturesWithIds

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:42

Reuse

```text
Already reads Features with their Portfolios by id; a second read in the Delivery repository goes
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:2

Extend

```text
ReplaceFeatures and SyncFromSource take ids
```

IDeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:5

Extend

```text
GetFeaturesByIds goes
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:8

Extend

```text
GetFeaturesByIds goes
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:27

Extend

```text
Checks the picked ids through IFeatureRepository.FeaturesWithIds, same refusal; passes ids
```

DeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:10

Extend

```text
Passes ids
```

DeliverySourceSyncService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs\:8

Extend

```text
Passes ids
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:14

Extend

```text
Passes ids; no asserted value changes
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:29

Extend

```text
Passes ids; no asserted value changes
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:10

Extend

```text
Passes ids; no asserted value changes
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:9

Extend

```text
Passes ids; no asserted value changes
```

MultiTeamJointForecastDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:13

Extend

```text
Passes ids; no asserted value changes
```

BlackoutForecastShiftDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:10

Extend

```text
Passes ids; no asserted value changes
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:17

Extend

```text
Passes ids; no asserted value changes
```

DeliveryFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:10

Extend

```text
Passes ids; no asserted value changes
```

InstanceDayAnchorEntityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:17

Extend

```text
Passes ids; no asserted value changes
```

DeliveryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs\:7

Extend

```text
Passes ids; no asserted value changes
```

DeliveryArchivedInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs\:7

Extend

```text
Passes ids; no asserted value changes
```

DeliverySourceBindingInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs\:12

Extend

```text
Passes ids; no asserted value changes
```

DeliverySourceSyncInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs\:12

Extend

```text
Passes ids; no asserted value changes
```

DeliverySourceUnavailableInvariantTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs\:16

Extend

```text
Passes ids; no asserted value changes
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:20

Extend

```text
Passes ids; no asserted value changes
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:32

Extend

```text
Passes ids; no asserted value changes
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:31

Extend

```text
Passes ids; no asserted value changes
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:11

Extend

```text
Passes ids; no asserted value changes
```

DeliverySourceSyncServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs\:24

Extend

```text
Passes ids; no asserted value changes
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Passes ids; no asserted value changes
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:25

Extend

```text
Passes ids; no asserted value changes
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:55

Extend

```text
Passes ids; no asserted value changes
```

DeliveryRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:8

Extend

```text
Passes ids; no asserted value changes
```

DeliveryReadTracksNoForecastRowsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:16

Extend

```text
Passes ids; no asserted value changes
```

SnapshotRecordedDayInstanceZoneTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs\:46

Extend

```text
Passes ids; no asserted value changes
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:23

Extend

```text
Passes ids; no asserted value changes
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Passes ids; no asserted value changes
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Extend

```text
Passes ids; no asserted value changes
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Extend

```text
Passes ids; no asserted value changes
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:32

Extend

```text
Passes ids; no asserted value changes
```

##### Impact

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Changed

```text
ReplaceFeatures and SyncFromSource take ids
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs

Changed

```text
GetFeaturesByIds goes
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Changed

```text
GetFeaturesByIds goes
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Changed

```text
Checks the picked ids through IFeatureRepository.FeaturesWithIds, same refusal; passes ids
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs

Changed

```text
Passes ids
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceSyncService\.cs

Changed

```text
Passes ids
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryArchivedInvariantTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceBindingInvariantTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceSyncInvariantTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliverySourceUnavailableInvariantTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceSyncServiceTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/SnapshotRecordedDayInstanceZoneTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Migrated

```text
Passes ids; no asserted value changes
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
No preserving move is needed before the change, and splitting a touched file only for its layout is out of scope here. Each changed production file holds one type; touched rule and test files keep their shape.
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
Delivery and IDeliveryRepository name no Feature
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DeliveryNamesNoFeatureArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~DeliveryNamesNoFeatureArchUnitTest"
```

##### Contract tests

None.

## ADRs

None.
