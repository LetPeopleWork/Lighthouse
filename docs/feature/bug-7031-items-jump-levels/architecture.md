# Architecture brief: bug\-7031\-items\-jump\-levels

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/BuiltLevels\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/FeaturesHeldInMemory\.cs

Create

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IFeatureWorkReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReader\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/UpperItemOutlooks\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/ItemSizes\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureParentTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Adapters\/Persistence\/FeatureWorkReaderChildrenTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksUnitsBelowTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperItemOutlooksTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/UpperUnitTeamsReadScopeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ItemSizesTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/ProcessBehaviourReaderTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/UnitSizeMetricsTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsUnitsBelowTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ContentsOfADelivery\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ItemsBelowTheArrangedFeatures\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListsDuringARefreshTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemDatesAndProgressTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/DeliveriesByHandOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/UpperItemTeamsAndSizeTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/UnitsOnAnyLevel\/ActiveWorkOnAnyLevelTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/FlowMetricsOverGraphQl\/ProcessBehaviourAndHistoryOverGraphQlTest\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/AnItemCountsOnlyTheLevelDirectlyBelowTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter "(FullyQualifiedName~AnItemCountsOnlyTheLevelDirectlyBelowTest|FullyQualifiedName~ChildrenTheReaderMayOpenTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/RightsOnAnswers\/ChildrenTheReaderMayOpenTest\.cs

None.

None.

#### Public oracle

```text
List the items of a unit, and open the details of an item, on a level at least two above the Teams, whose stored children sit on the level directly below, on a lower level, on the same level and in no unit
```

```text
Progress, unit rows, size, dates, Teams at work and the details list hold exactly the children on the level directly below
```

```text
A child from another level or from no unit is counted, named, sized or listed, or a child on the level directly below is missing
```

##### Promises

P1

P2

P3

P4

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
