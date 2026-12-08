# Architecture brief: story\-6395\-s13b\-units\-by\-id\-in\-loads

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented, ports-and-adapters. Feature B is recorded from the closed S13 DESIGN (D7 feature B rows, D8, D9, slices B1-B5 = nwdes S1-S5), not redesigned. FeatureWork (Work Items) keeps TeamId, the leaf unit id; unit names and Team objects come through IUnitReader (Modules/OrganisationSetup/Contracts). Readers of a Portfolio's Features ask IFeatureListReader.FeaturesOfPortfolio (FeatureRepository). Each removed navigation is re-mapped navigation-less in LighthouseAppContext (HasOne<Team>().WithMany().HasForeignKey(fw => fw.TeamId), Cascade; the FeaturePortfolio UsingEntity keeps its pinned PortfoliosId/FeaturesId columns with HasMany(f => f.Portfolios).WithMany()).
```

#### D2

```text
Owners. FeatureWork (Models/FeatureWork.cs) holds TeamId only. Portfolio's rules over its Features (GetFeaturesToExtrapolate, GetFeaturesToOverrideWithDefaultSize, the leaf unit ids it derives, UpdateFeatures) move to a new Work Items first-class collection PortfolioFeatures in Modules/WorkItems/Domain, built from the InfersDefaultFeatureSize answer and the Features FeaturesOfPortfolio returns; WorkItemService, PortfolioUpdater and WriteBackTriggerService build it. Portfolio.Teams (computed through FeatureWork.Team) becomes the leaf unit ids in S1 (ids from FeatureWork.TeamId; Team objects through IUnitReader), and moves into PortfolioFeatures in S3.
```

#### D3

```text
Cross-layer algebra. Domain: a Feature's work is a set of (TeamId, remaining, total); observations are the same counts and leaf unit ids as today. Application/ports: FeaturesOfPortfolio returns exactly the Features the Portfolio's join rows name, untracked, ordered by the feature ordering; IUnitReader.FindTeam answers a Team or null. Adapter: EF mapping keeps every table, column, FK, unique index (FeatureId, TeamId) and cascade; loads drop the FeatureWork-to-Team and Portfolio-to-Features includes. Infrastructure: no new effect, retry or failure path; a unit id IUnitReader no longer finds is skipped exactly as a null Team is today.
```

#### D4

```text
Claim-to-checker. No formal model: B adds no state machine, concurrency, retry or crash window; it removes navigations and includes. The S13 Quint model refresh-forecast-writes.qnt covers forecast rows only (feature A). Schema equivalence is decided by NoPendingModelChangesTest on both providers (D8); load equivalence by the existing relational reader tests and the FastWithManyFeatures classes; reference removal by the IL ratchets. TLA+ and Agda not needed. Liveness not applicable: no retry or scheduling step changes.
```

#### D5

```text
Re-size on 2026-12-07 (HEAD 2426e5dfc), measured by marking the three properties [Obsolete] in a scratch worktree and building the solution with tests (every compile-time reference reported as CS0618; equivalent to the removal's compile errors). FeatureWork.Team plus Feature.Teams: 30 files, 46 sites (11 production, 19 test); Portfolio.Teams (computed from them): 18 files (7 production, 11 test); Portfolio.Features: 65 files, 208 sites (14 production, 51 test). Design estimate was 25 and 26 files by grep. Lists: /home/benjamin/.cache/nwdes/story-6395-s13b/scratch-B2-errors.txt, /home/benjamin/.cache/nwdes/story-6395-s13b/scratch-B4-errors.txt, /home/benjamin/.cache/nwdes/story-6395-s13b/scratch-PT-errors.txt. Slice targets follow: readers move in S1/S3, removals and D9 arrange edits in S2/S4.
```

#### D6

```text
Ratchets, one rule per law. S1 lands the IL rule FeatureWorkHoldsTheLeafUnitIdArchUnitTest: production users of FeatureWork.Team, Feature.Teams and Portfolio.Teams, inline list compared both ways, empty at S1 close. S3 lands the IL rule PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest: production users of Portfolio.Features, inline list compared both ways, empty at S3 close. The IL reads lambda bodies, so each rule carries a fixed, named exemption set of the declaring types and the EF mapping only: S1 exempts FeatureWork (Team property and constructor), Feature (Teams), Portfolio (Teams) and LighthouseAppContext; S3 exempts Portfolio (Features) and LighthouseAppContext. The exemption is checked one way only (an exempt type may use the member, it need not): a both-ways exemption would force S2 and S4 to edit the frozen S1 and S3 oracles. The removal itself is guaranteed by the S2 and S4 EF model oracles and by the S10 rule NoNavigationIntoAnotherContextsEntityArchUnitTest, whose list NavigationsIntoAnotherContext.cs is a craft target losing Feature.Teams and FeatureWork.Team in S2 and Portfolio.Features in S4. The include drops belong to the reader slices: S1 drops every FeatureWork-to-Team include (FeatureRepository, DeliveryRepository, PortfolioRepository), S3 every Portfolio.Features include (PortfolioRepository). S2 and S4 hold only the removal of the declaration and the mapping plus the D9 arrange edits. No UnitsDoNotNavigateToTheirItemsArchUnitTest: Team.WorkItems was already removed by S10 feature A.
```

#### D7

```text
Leaf unit names. ItemForecast.LeafUnitsWithoutForecast(work) returns leaf unit ids (IReadOnlyList<int>, distinct), not Team objects; Delivery.LeafUnitsWithoutForecast(forecasts) answers the leaf unit ids without a forecast (the shared kernel names no unit and depends on no module); DeliveryWithLikelihoodDto and DeliveryMetricValuesProjector resolve their names with UnitNames. IUnitReader (Organisation contract) gains one batched, owner-worded read NamesOf(IReadOnlyCollection<int> teamIds) returning UnitNames, a new immutable value in Modules/OrganisationSetup/Contracts that maps a leaf unit id to its name and answers the names of a set of ids, distinct and ordered as the DTOs order them today; an id it does not hold is skipped, as a null Team was. UnitReader implements it with one query per call (no N+1). FeatureDto, FeatureListRowDto and DeliveryWithLikelihoodDto take the UnitNames as a constructor or factory argument; each controller (Features, FeatureListRows, Deliveries, DeliveryRules, DeliverySources, PortfolioMetrics, TeamMetrics, TeamFeatureSizeMetrics) and DeliveryMetricValuesProjector asks IUnitReader.NamesOf once per request for the leaf unit ids of the Features it shows. Wire DTO shapes unchanged (TeamsWithoutForecast stays a list of names). Sized by a second scratch compile on 2026-12-07 marking FeatureWork.Team, Feature.Teams, Portfolio.Teams, LeafUnitsWithoutForecast, Delivery.TeamsWithoutForecast and the three DTO entry points [Obsolete]: 66 files (25 production, 41 test); list /home/benjamin/.cache/nwdes/story-6395-s13b/scratch-S1x-errors.txt. Files that use only FeatureWork.Team in arrange stay D9 edits of S2.
```

#### D8

```text
Pinned load shape in S1. The relational contract-shape tests FeatureGraphReaderRelationalTest, FeatureListReaderRelationalTest, ForecastGatherReaderRelationalTest and FeaturesWithReferenceIdsRelationalTest asserted work.Team.Name, and PortfolioCatalogueReaderRelationalTest asserted platform.Teams names. Because S1 drops the FeatureWork-to-Team include on purpose, those rows now pin the leaf unit ids the reader brings (work.TeamId; for the Portfolio catalogue the leaf unit ids of its Features' work), with the same expected Teams expressed as ids. This deliberate change of the pinned shape is the only expected-value change S1 allows; every other existing assertion stays unchanged.
```

#### D9

```text
S2 FeatureWork constructor (host decision a, 2026-12-07): FeatureWork KEEPS its constructor taking a Team and stores only TeamId (team.Id); the Team property goes, the constructor parameter stays. Reason: the S2 oracle FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest scans members and the EF model, not constructor parameters, and the S1 IL rule FeatureWorkHoldsTheLeafUnitIdArchUnitTest exempts FeatureWork's own constructor; an int constructor would break about 20 more test files that build FeatureWork or Feature from a Team, for no observable gain. The Team-to-id conversion stays in one place (the constructor).
```
Governed slices: S2

#### D10

```text
S2 rows on removed members (host decision b, 2026-12-07): a test row that ASSERTS on Portfolio.Teams, Feature.Teams or FeatureWork.Team asserts the same teams as leaf unit ids instead (FeatureWork.TeamId, Portfolio.LeafUnitIds, Feature.LeafUnitIdsOf), the same pinned-shape principle as S1's relational rows; a row that then only repeats another row, or pins a load the design already removed, is deleted. CHANGED: PortfolioTest Teams_NoFeatures_ReturnsEmptyList, Teams_FeaturesWithNoFeatureWork_ReturnsEmptyList, Teams_SingleFeatureWithSingleTeam_ReturnsThatTeam, Teams_MultipleFeaturesDifferentTeams_ReturnsAllDistinctTeams, Teams_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce, Teams_SingleFeatureMultipleTeams_ReturnsAllTeams become LeafUnitIds_* rows asserting ids (empty, [1], {1,2}, one id, {1,2}); WorkItemServiceTest line 332 portfolio.Teams count -> portfolio.LeafUnitIds count, line 339 feature.Teams count -> Feature.LeafUnitIdsOf([feature]) count, lines 723 765 805 847 849 892 894 937 FeatureWork[i].Team == teamN -> FeatureWork[i].TeamId == teamN.Id; PortfolioRepositoryTest line 55 foundProject.Teams count 1 -> foundProject.LeafUnitIds equals [team.Id]. DELETED: PortfolioTest Teams_SameTeamIdOnDifferentInstances_IsDeduplicatedById (once only TeamId is stored, two Team instances with Id 1 give exactly the input of Teams_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce, so the row repeats it and cannot fail on its own); PortfolioRepositoryTest line 56 foundProject.Teams.Single().WorkTrackingSystemConnection.Options (it pinned the Team and connection include through FeatureWork that S1 dropped; Portfolio no longer reaches a Team at all). ARRANGE-ONLY (no assertion changes): DeliveriesControllerIntegrationTest lines 565 and 587 take the Team the fixture arranged (or read it by portfolio.LeafUnitIds.Single()) instead of portfolio.Teams.Single(); ForecastUpdaterTest line 113 and the two forecast-trigger handler tests (lines 146, 147) set up TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids. WorkItemServiceTest line 3171 (Team = existing.Team) is a WorkItem initializer, which keeps its Team, and does not change.
```
Governed slices: S2

#### D11

```text
S2 FetchShapingPropertyGuardTest (host decision c, 2026-12-07): the list WhatTheSyncOwnsRatherThanTheOperator loses nameof(Portfolio.Teams). This is a shrink of an inline list because the property no longer exists; Portfolio.Features stays. No new entry replaces it: LeafUnitIds is derived, not something the sync writes.
```
Governed slices: S2

#### D12

```text
S2 target closure check (2026-12-07, HEAD 069105a58): the crafter's saved production removal (Feature.Teams, FeatureWork.Team, Portfolio.Teams and GetTeams removed; FK mapped without a navigation in LighthouseAppContext; two lines out of NavigationsIntoAnotherContext) applied with patch -p1 in a scratch worktree; dotnet build of Lighthouse.Backend.Tests.csproj: production compiled, 100 test-project errors in 21 files, every one an S2 target after this revision (the nine added here plus 12 already listed). String and reflection uses of the removed names were searched outside migrations: none (the Team/Teams strings found are terminology, level ids and table names). The EF snapshot in the migrations assemblies still names FeatureWork's Team navigation; navigation names are no schema operation, and schema equivalence is decided by the existing no-pending-model-changes check, not by this compile check. Host tests touched: DeliveriesControllerIntegrationTest (arrange only) and PortfolioRepositoryTest (one row rewritten, one deleted) stay on IntegrationTestBase in S2, because the edit is a removed-member migration of two helpers and one row, not a row redesign; moving either class to the service-port harness is a separate improvement item for the host to offer.
```
Governed slices: S2

### Constraints

#### K1

```text
Behaviour-free: no API route, DTO shape, response, E2E, event or snapshot value change; no table, column, FK, cascade, unique index or join-table column change; NoPendingModelChangesTest green and unmodified on both providers after every mapping edit (build the migration projects first). Existing tests stay green unmodified apart from moved tests and D9 arrange edits. No architecture rule or list is loosened. No new input bounds: B validates no stored input.
```

#### K2

```text
Test rules: Lighthouse test-writing skill wins over nWave defaults; one oracle file per slice; IL ratchets read compiled IL with inline lists compared both ways and made-up offenders in a fixture namespace; load-changing slices run every class under API/Integration/FastWithManyFeatures plus the relational reader tests of the changed loads. New tests start no host.
```

#### K3

```text
Design D7 (feature B rows), D8 (schema: expected none, decided by NoPendingModelChangesTest), D9 (arrange edits only) and the B1-B5 slice rows of the S13 feature-delta are binding; feature B is recorded and implemented, not redesigned.
```

#### K4

```text
Maintainer 2026-12-05: feature B runs whatever the measured payoff; KPI 13 targets: 0 forecast rows on a Feature load and Portfolio load, warm median at least 20 percent lower on those loads.
```

#### K5

```text
Maintainer 2026-12-05: rigor thorough for S2 (B2) and S4 (B4), standard for S1, S3, S5; S10 A (join tables pinned) shipped before B4, so removing Portfolio.Features renames no column.
```

#### K6

```text
Where S10 A's cross-context navigation rule already lists a removed edge, B removes the entry from that list instead of adding its own rule (one rule per law).
```

### Reuse

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:10

Reuse

```text
Already the port for unit names and Teams by id
```

FeaturesOfPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:15

Reuse

```text
Already reads a Portfolio's Features through the join
```

FeatureWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureWork\.cs\:3

Extend

```text
Keeps TeamId; loses the Team navigation
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Extend

```text
Loses Features and its rules over them
```

PortfolioFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/DefaultSizeGuess\.cs\:1

CreateNew

```text
DefaultSizeGuess owns the size guess settings, not a Portfolio's Feature set; no Work Items type holds a Portfolio's Features
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:9

Extend

```text
Rule (c) owns navigation existence; B shrinks its list
```

### Impact

model

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:254

Changed

```text
Navigation-less re-mapping, same column and cascade
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Sqlite

UnchangedCompatible

```text
No pending model change expected (D8)
```

schema

Lighthouse\.Backend\/Lighthouse\.Migrations\.Postgres

UnchangedCompatible

```text
No pending model change expected (D8)
```

### Agreement

None.

### Not applicable

contract_tests

```text
No parties change apart: all producers and consumers of the changed members are in one deployable and change in the same commit; wire DTOs are unchanged and pinned by existing DTO and wire-contract tests
```

agreement

```text
No shared contract changes shape: API, DTO, events, snapshot values and schema are unchanged; the removed members are in-process model members whose every consumer is listed in the slice targets
```

### Boundaries

```text
Application services and repositories that load Features and Portfolios (WorkItemService, ForecastService, PortfolioUpdater, WriteBackTriggerService, FeatureRepository, PortfolioRepository, DeliveryRepository) and the IL architecture rules over the compiled backend
```

#### Driven ports

```text
IUnitReader (Organisation)
```

```text
IFeatureListReader.FeaturesOfPortfolio (Work Items)
```

```text
EF Core LighthouseAppContext (SQLite, Postgres)
```

```text
Work Items refers to Organisation units by id and asks IUnitReader; Organisation (Portfolio, Team) holds no navigation into Work Items rows; the adapters depend on the models, never the reverse
```

#### Failures

None.

### Observations

```text
Every API, DTO, reader and E2E response for Features and Portfolios before and after each slice
```

existing test assertions

```text
SQL shape and row counts, observed only by FastWithManyFeatures and KPI 13
```

```text
EF model diff between the code model and the latest migration snapshot
```

NoPendingModelChangesTest pass\/fail per provider

```text
navigation presence, which the IL ratchets observe
```

```text
Compiled IL references to FeatureWork.Team, Feature.Teams, Portfolio.Teams and Portfolio.Features, and EF navigations into another context
```

named offender list

```text
reflection or string-based access by name
```

### Equality

behaviour

```text
Two candidates are equal when every existing API, DTO, reader, event and snapshot test gives the same result and NoPendingModelChangesTest reports no change on both providers
```

### Constructors

None.

### Laws

#### L1

```text
Each removed navigation is re-mapped navigation-less with the same column, constraint, unique index and delete behaviour, so the EF model has no pending change on SQLite and Postgres
```

Invariant

Adapter

LighthouseAppContext

##### Treatment

Finite

###### Cases

```text
SQLite: NoPendingModelChangesTest
```

```text
Postgres: NoPendingModelChangesTest
```

```text
two providers, a closed set
```

##### Evidence

None.

#### L2

```text
Resolving a leaf unit id through IUnitReader gives the same Team, name or skip as the removed FeatureWork.Team navigation gave for the same rows
```

Refinement

Application

IUnitReader

##### Treatment

Finite

###### Cases

```text
unit exists
```

```text
unit deleted (cascade removed the work row)
```

```text
Feature with work for several units
```

```text
finite cases already pinned by the unchanged reader and DTO tests
```

##### Evidence

None.

#### L3

```text
FeaturesOfPortfolio returns exactly the Features Portfolio.Features held for the same join rows
```

Refinement

Adapter

FeatureRepository

##### Treatment

Finite

###### Cases

```text
portfolio with no features
```

```text
feature in two portfolios
```

```text
portfolio with many features (FastWithManyFeatures)
```

```text
pinned by PortfolioCatalogueReaderRelationalTest and parity tests, unchanged
```

##### Evidence

None.

#### L4

```text
The IL ratchet lists equal the measured offenders both ways and only shrink
```

Invariant

Infrastructure

ArchitectureTests

##### Treatment

Finite

###### Cases

```text
unlisted offender named
```

```text
listed offender gone named
```

```text
made-up offenders per list position
```

##### Evidence

None.

### Refuted

None.

### Claims

#### C1

```text
After S2 FeatureWork has no Team navigation and Feature no Teams property; after S4 Portfolio has no Features navigation
```

```text
Loading a Feature or Portfolio drags another context's graph and couples the aggregates
```

Models

```text
FeatureWork rows with TeamId; FeaturePortfolio join rows
```

FeatureWork\(int teamId\, \.\.\.\)

readers through IUnitReader and FeaturesOfPortfolio

```text
IL ratchets and NoNavigationIntoAnotherContextsEntityArchUnitTest
```

```text
reflection or string Include by name; checked by the rule reading the EF model
```

### States

Admitted

```text
FeatureWork row with a TeamId whose Team exists
```

Models

Excluded

```text
FeatureWork row with a TeamId of a deleted Team (FK cascade deletes it)
```

LighthouseAppContext

### Models

None.

### Closure

```text
navigations removed
```

Safety

Pass

DesignedNotBuilt

```text
IL ratchets plus rule (c) both-ways lists; schema by NoPendingModelChangesTest
```

##### Evidence

None.

```text
unit and Feature reads
```

Inhabitation

Pass

Observed

```text
IUnitReader.FindTeam and FeaturesOfPortfolio exist and are used in production today
```

##### Evidence

None.

```text
unit and Feature reads
```

PublicReachability

Pass

Observed

```text
existing API and reader tests reach both ports
```

##### Evidence

None.

```text
feature B
```

Liveness

Pass

DesignedNotBuilt

```text
not applicable: no retry, scheduling or waiting step changes
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption: every reader of the navigations is a compile-time reference
```

```text
responses unchanged
```

```text
a name-based Include fails at runtime in a test
```

```text
a silent null Team in a DTO
```

```text
string or reflection access; covered by rule (c) reading the EF model and the reader tests
```

crafter

#### Y2

Stressor

```text
Assumption: dropping the include does not add per-row queries
```

```text
one batched read per route
```

```text
one extra IUnitReader read per request
```

```text
N+1 reads per Feature
```

```text
observed by FastWithManyFeatures classes and KPI 13 after-run
```

crafter

#### Y3

Stressor

```text
Assumption: dropping a navigation does not rename the join columns
```

```text
FeaturePortfolio columns PortfoliosId, FeaturesId
```

```text
snapshot text change only
```

```text
pending migration
```

```text
S10 A pinned the columns; NoPendingModelChangesTest decides
```

crafter

#### Y4

Bypass

```text
Second stressor set: InMemory provider cascades only tracked rows; tests that seeded FeatureWork through Team graph
```

```text
assertions unchanged
```

```text
arrange edits per D9
```

```text
changed expected values
```

```text
tests relying on database cascade move to relational SQLite
```

acceptance\-designer

### Architectural tests

#### T1

```text
Production users of FeatureWork.Team, Feature.Teams, Portfolio.Teams: empty list, both ways; fixed exemption (one way) for FeatureWork, Feature, Portfolio and LighthouseAppContext
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureWorkHoldsTheLeafUnitIdArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureWorkHoldsTheLeafUnitIdArchUnitTest
```

#### T2

```text
No navigation into another context beyond the list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest
```

#### T3

```text
Production users of Portfolio.Features: empty list, both ways; fixed exemption (one way) for Portfolio and LighthouseAppContext
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest
```

#### T4

```text
FeatureWork has no Team navigation; TeamId FK keeps column, constraint, unique index and cascade
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest
```

#### T5

```text
Portfolio has no Features navigation; FeaturePortfolio keeps PortfoliosId and FeaturesId with cascade
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/PortfolioFeaturesJoinWithoutANavigationTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~PortfolioFeaturesJoinWithoutANavigationTest
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

```text
Contract-shape rows pin the leaf unit ids of the Portfolio's Features' work instead of platform.Teams names, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
test of a reader that moves to the leaf unit id; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs

Extend

```text
reader moves to the leaf unit id; names and Teams through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Test of the DTO that now resolves the names of Delivery.LeafUnitsWithoutForecast with UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
Delivery now answers leaf unit ids; the row composes UnitNames.Of(teams).NamesOf(delivery.LeafUnitsWithoutForecast(forecasts)) in its act line; expected names unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Reader moves to the leaf unit id; resolves the names of Delivery.LeafUnitsWithoutForecast with the UnitNames it is given, so the wire list of names is unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

```text
Asks IUnitReader.NamesOf for Delivery.LeafUnitsWithoutForecast and passes the UnitNames to the DTOs it builds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
TeamsWithoutForecast(forecasts, UnitNames) becomes LeafUnitsWithoutForecast(forecasts) answering leaf unit ids, so the shared kernel depends on no module
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
Reader moves to the leaf unit id; takes the resolved UnitNames
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

```text
One batched read NamesOf(teamIds) returning UnitNames, one query per call
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
Implements NamesOf with one query per call
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Extend

```text
Relational test of NamesOf: names of the asked ids in one query, an unknown id skipped
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UnitNames\.cs

Create

```text
Immutable value mapping leaf unit ids to names, returned by IUnitReader.NamesOf
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Extend

```text
passes UnitNames to PortfolioDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

```text
passes UnitNames to the DTO it builds; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
constructor gains IUnitReader; moved to the service-port harness (no web host); gains one row proving the unit names are read once per recording, not once per Delivery; other assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
constructor gains IUnitReader; passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/UnitsOfTheTeams\.cs

Create

```text
Shared Mock<IUnitReader> factory answering AllTeams, FindTeam and NamesOf from a team list, for the about 20 test sites where ForecastService and DependencyRefreshReporter now resolve teams only through IUnitReader
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs

Extend

```text
Gains the Teams it created, so the wall-clock probes and SharedClockBaselineFixture stop reading benchmark.Portfolio.Teams, which S2 deletes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
Publishes the new Contracts value UnitNames: one InPlace entry (OrganisationSetup) in PublishedInPlace, so ContextContractsMembershipArchUnitTest's map matches the compiled published set; no entry removed
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs

Extend

```text
Registers IUnitReader as UnitReader, together with the scoped TeamRepository and PortfolioRepository it needs, in the harness's base container before the test's own registrations, for ForecastService, which now resolves units only through it; wiring only. RealityCheckAtThePortTest, SeededForecastsStayTheSameTest and ForecastRoundWritesThroughTheStoreRelationalTest build through this harness with their own registration callbacks, none of which registers IUnitReader, and ForecastRoundWritesThroughTheStoreRelationalTest registers no TeamRepository, so they run unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs

Extend

```text
Contract-shape row pins the leaf unit id the reader brings (work.TeamId) instead of work.Team.Name, the same expected Team as an id, because S1 drops the FeatureWork-to-Team include on purpose (same pinned-shape change as the four relational reader tests)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs

Extend

```text
lists the new published Contracts value UnitNames
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
S1 wiring: Feature (Work Items' own aggregate, which holds FeatureWork.TeamId) gains the static LeafUnitIdsOf(features), the distinct leaf unit ids under a set of Features, so each route that renders Features asks IUnitReader.NamesOf once per request instead of reading FeatureWork.Team; one owner for that projection, read by the controller and FeatureListRows call sites already declared S1 targets; no navigation or mapping change (S2 still removes FeatureWork.Team and Feature.Teams in this file)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos, so the involved-team names come from IUnitReader instead of the Team graph; JSON shape and values unchanged; its production caller PortfolioController (already an S1 target) supplies unitReader.NamesOf
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos for the involved-team names, the same change as PortfolioDto; JSON shape and values unchanged; callers are PortfolioExtensions.ToPortfolioSettingDto and test arrange rows already declared S1 targets
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
S1 wiring: ToPortfolioSettingDto takes UnitNames (required) and forwards it to the PortfolioSettingDto constructor; callers PortfolioController and PortfolioExtensionsTest (both S1 targets) pass unitReader.NamesOf or a test UnitNames
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs

Extend

```text
S1 driven adapter: NamesOf(teamIds) is the one no-tracking query (id and name only, UnitNames.None for an empty set) behind UnitReader.NamesOf, the IUnitReader member S1 adds; it lives on the Organisation repository UnitReader already delegates to, so no second owner of the Team-name query appears; no mapping change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureWorkHoldsTheLeafUnitIdArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureWorkHoldsTheLeafUnitIdArchUnitTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the IL rule over the compiled backend
```

```text
No production type outside the fixed exemption (FeatureWork, Feature, Portfolio, LighthouseAppContext) reads FeatureWork.Team, Feature.Teams or Portfolio.Teams, includes included; the inline list of users is empty and compared both ways; the exemption is checked one way (an exempt type may use the member); a made-up offender per list position is named
```

```text
Any production reader or repository include still using feature.Teams or work.Team fails the rule naming Type.Member; RED today
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
Delivery names no unit. Models/Delivery.cs is shared kernel and may depend on no module (KernelRuleVerdict), so Delivery.TeamsWithoutForecast(forecasts, UnitNames) is replaced by Delivery.LeafUnitsWithoutForecast(IReadOnlyDictionary<int, ItemForecast> forecasts) returning IReadOnlyList<int>: each leaf unit id that has remaining work on one of the Delivery's Features and no forecast, once, in Feature order. Naming stays with UnitNames (Organisation contract): DeliveryWithLikelihoodDto (API) and DeliveryMetricValuesProjector (Promises) call unitNames.NamesOf(delivery.LeafUnitsWithoutForecast(forecasts)), which decides distinct and ordered names. Wire shape unchanged: TeamsWithoutForecast stays a distinct, ordered list of names; the snapshot's TeamsWithoutForecastJson is unchanged.
```

```text
DeliveryMetricSnapshotRecordingHandlerTest keeps the new row HandleAsync_SeveralDeliveries_ReadsTheUnitNamesOnceForAllOfThem, and its target, reuse and impact reasons now say so. Reason: the row is the craft test that proves the slice-review fix (the recording reads the unit names once per recording, not once per Delivery); it belongs beside the other handler rows at the service port, and the earlier reason 'assertions unchanged' was written before that fix existed (host decision on the S1 re-review finding).
```

##### Constraints

None.

##### Reuse

DeliveriesControllerIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

ForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

SharedClockBaselineFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

FeatureOrderingPolicyChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

FeatureRankChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Extend

```text
Contract-shape rows pin the leaf unit ids of the Portfolio's Features' work instead of platform.Teams names, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DtoExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

DependencyRefreshReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

FeatureListActiveWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:1

Extend

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
include no longer needed once readers move (FeatureWork to Team)
```

BlackoutForecastShiftDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Extend

```text
Test of the DTO that now resolves the names of Delivery.LeafUnitsWithoutForecast with UnitNames; wiring and arrange only, assertions unchanged
```

FeatureDtoStartForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

FeatureDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

MultiTeamJointForecastDeliveryDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Extend

```text
Delivery now answers leaf unit ids; the row composes UnitNames.Of(teams).NamesOf(delivery.LeafUnitsWithoutForecast(forecasts)) in its act line; expected names unchanged
```

FeatureMissingForecastRowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

FeatureUnknownForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

ItemForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Extend

```text
Reader moves to the leaf unit id; resolves the names of Delivery.LeafUnitsWithoutForecast with the UnitNames it is given, so the wire list of names is unchanged
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Extend

```text
Asks IUnitReader.NamesOf for Delivery.LeafUnitsWithoutForecast and passes the UnitNames to the DTOs it builds
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Extend

```text
TeamsWithoutForecast(forecasts, UnitNames) becomes LeafUnitsWithoutForecast(forecasts) answering leaf unit ids, so the shared kernel depends on no module
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

Extend

```text
Reader moves to the leaf unit id; takes the resolved UnitNames
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Extend

```text
One batched read NamesOf(teamIds) returning UnitNames, one query per call
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Extend

```text
Implements NamesOf with one query per call
```

UnitReaderTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Extend

```text
Relational test of NamesOf: names of the asked ids in one query, an unknown id skipped
```

UnitNames

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UnitNames\.cs\:1

CreateNew

```text
Immutable value mapping leaf unit ids to names, returned by IUnitReader.NamesOf
```

BaselineSettingsDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

EstimationFieldDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

PortfolioDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioDto; arrange and wiring only, assertions unchanged
```

PortfolioSettingDtoCompatibilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

StateMappingDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

FeatureListControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

FeatureListRowsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

FeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

StartForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

NewPortfolioStartingValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:1

Extend

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

FeatureLevelSettingsInRecordsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:1

Extend

```text
passes UnitNames to the DTO it builds; arrange and wiring only, assertions unchanged
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastServiceSchedulerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Extend

```text
constructor gains IUnitReader; moved to the service-port harness (no web host); gains one row proving the unit names are read once per recording, not once per Delivery; other assertions unchanged
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
constructor gains IUnitReader; passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

DependencyRefreshReporterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

FeatureListServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

UnitsOfTheTeams

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/UnitsOfTheTeams\.cs\:1

CreateNew

```text
The existing UnitRepositoryDoubles needs a team-repository mock per site; one IUnitReader double over a team list serves every site
```

FeatureGraphReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

ForecastGatherReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Extend

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

BenchmarkPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs\:29

Extend

```text
Gains the Teams it created, so the wall-clock probes and SharedClockBaselineFixture stop reading benchmark.Portfolio.Teams, which S2 deletes
```

ContextContractsMembership

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Extend

```text
Publishes the new Contracts value UnitNames: one InPlace entry (OrganisationSetup) in PublishedInPlace, so ContextContractsMembershipArchUnitTest's map matches the compiled published set; no entry removed
```

ServicePortHarness

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:1

Extend

```text
Registers IUnitReader as UnitReader, together with the scoped TeamRepository and PortfolioRepository it needs, in the harness's base container before the test's own registrations, for ForecastService, which now resolves units only through it; wiring only. RealityCheckAtThePortTest, SeededForecastsStayTheSameTest and ForecastRoundWritesThroughTheStoreRelationalTest build through this harness with their own registration callbacks, none of which registers IUnitReader, and ForecastRoundWritesThroughTheStoreRelationalTest registers no TeamRepository, so they run unchanged
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:1

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Extend

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

FeaturesWithReferenceIdsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Extend

```text
Contract-shape row pins the leaf unit id the reader brings (work.TeamId) instead of work.Team.Name, the same expected Team as an id, because S1 drops the FeatureWork-to-Team include on purpose (same pinned-shape change as the four relational reader tests)
```

OrganisationSetupPublishesItsContractsArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs\:1

Extend

```text
lists the new published Contracts value UnitNames
```

LeafUnitIdsOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:117

Extend

```text
S1 wiring: Feature (Work Items' own aggregate, which holds FeatureWork.TeamId) gains the static LeafUnitIdsOf(features), the distinct leaf unit ids under a set of Features, so each route that renders Features asks IUnitReader.NamesOf once per request instead of reading FeatureWork.Team; one owner for that projection, read by the controller and FeatureListRows call sites already declared S1 targets; no navigation or mapping change (S2 still removes FeatureWork.Team and Feature.Teams in this file)
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:13

Extend

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos, so the involved-team names come from IUnitReader instead of the Team graph; JSON shape and values unchanged; its production caller PortfolioController (already an S1 target) supplies unitReader.NamesOf
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:13

Extend

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos for the involved-team names, the same change as PortfolioDto; JSON shape and values unchanged; callers are PortfolioExtensions.ToPortfolioSettingDto and test arrange rows already declared S1 targets
```

ToPortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:11

Extend

```text
S1 wiring: ToPortfolioSettingDto takes UnitNames (required) and forwards it to the PortfolioSettingDto constructor; callers PortfolioController and PortfolioExtensionsTest (both S1 targets) pass unitReader.NamesOf or a test UnitNames
```

NamesOf

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:81

Extend

```text
S1 driven adapter: NamesOf(teamIds) is the one no-tracking query (id and name only, UnitNames.None for an empty set) behind UnitReader.NamesOf, the IUnitReader member S1 adds; it lives on the Organisation repository UnitReader already delegates to, so no second owner of the Team-name query appears; no mapping change
```

##### Impact

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Changed

```text
Contract-shape rows pin the leaf unit ids of the Portfolio's Features' work instead of platform.Teams names, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListActiveWork\.cs\:1

Changed

```text
Reader moves to the leaf unit id; names and Teams through IUnitReader
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
include no longer needed once readers move (FeatureWork to Team)
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Changed

```text
include no longer needed once readers move (FeatureWork to Team)
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Changed

```text
include no longer needed once readers move (FeatureWork to Team)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BlackoutForecastShiftDeliveryDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Changed

```text
Test of the DTO that now resolves the names of Delivery.LeafUnitsWithoutForecast with UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/MultiTeamJointForecastDeliveryDtoTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Changed

```text
Delivery now answers leaf unit ids; the row composes UnitNames.Of(teams).NamesOf(delivery.LeafUnitsWithoutForecast(forecasts)) in its act line; expected names unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Changed

```text
Test of a reader whose entry point now takes leaf unit ids or UnitNames; wiring and arrange only, assertions unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Changed

```text
Reader moves to the leaf unit id; resolves the names of Delivery.LeafUnitsWithoutForecast with the UnitNames it is given, so the wire list of names is unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf once per request and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Changed

```text
Asks IUnitReader.NamesOf for Delivery.LeafUnitsWithoutForecast and passes the UnitNames to the DTOs it builds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Changed

```text
TeamsWithoutForecast(forecasts, UnitNames) becomes LeafUnitsWithoutForecast(forecasts) answering leaf unit ids, so the shared kernel depends on no module
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

Changed

```text
Reader moves to the leaf unit id; takes the resolved UnitNames
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Changed

```text
One batched read NamesOf(teamIds) returning UnitNames, one query per call
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Changed

```text
Implements NamesOf with one query per call
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs\:1

Changed

```text
Relational test of NamesOf: names of the asked ids in one query, an unknown id skipped
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/UnitNames\.cs\:1

Changed

```text
Immutable value mapping leaf unit ids to names, returned by IUnitReader.NamesOf
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:1

Changed

```text
passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:1

Changed

```text
passes UnitNames to the DTO it builds; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Changed

```text
constructor gains IUnitReader; moved to the service-port harness (no web host); gains one row proving the unit names are read once per recording, not once per Delivery; other assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Changed

```text
constructor gains IUnitReader; passes UnitNames to PortfolioSettingDto; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Changed

```text
constructor gains IUnitReader; arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/UnitsOfTheTeams\.cs\:1

Changed

```text
Shared Mock<IUnitReader> factory answering AllTeams, FindTeam and NamesOf from a team list, for the about 20 test sites where ForecastService and DependencyRefreshReporter now resolve teams only through IUnitReader
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Changed

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Changed

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Changed

```text
Contract-shape rows pin the leaf unit ids the reader brings (work.TeamId) instead of work.Team.Name, the same expected Teams expressed as ids: a deliberate change of the pinned load shape because the FeatureWork-to-Team include is dropped on purpose; the only expected-value change S1 allows
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs\:1

Changed

```text
Gains the Teams it created, so the wall-clock probes and SharedClockBaselineFixture stop reading benchmark.Portfolio.Teams, which S2 deletes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:1

Changed

```text
Publishes the new Contracts value UnitNames: one InPlace entry (OrganisationSetup) in PublishedInPlace, so ContextContractsMembershipArchUnitTest's map matches the compiled published set; no entry removed
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ServicePortHarness\.cs\:1

Changed

```text
Registers IUnitReader as UnitReader, together with the scoped TeamRepository and PortfolioRepository it needs, in the harness's base container before the test's own registrations, for ForecastService, which now resolves units only through it; wiring only. RealityCheckAtThePortTest, SeededForecastsStayTheSameTest and ForecastRoundWritesThroughTheStoreRelationalTest build through this harness with their own registration callbacks, none of which registers IUnitReader, and ForecastRoundWritesThroughTheStoreRelationalTest registers no TeamRepository, so they run unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Changed

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Changed

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:1

Changed

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Changed

```text
Loose Mock<IUnitReader> now answers NamesOf for the controller under test (a loose mock returns null); arrange and wiring only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Changed

```text
Contract-shape row pins the leaf unit id the reader brings (work.TeamId) instead of work.Team.Name, the same expected Team as an id, because S1 drops the FeatureWork-to-Team include on purpose (same pinned-shape change as the four relational reader tests)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupPublishesItsContractsArchUnitTest\.cs\:1

Changed

```text
lists the new published Contracts value UnitNames
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:117

Changed

```text
S1 wiring: Feature (Work Items' own aggregate, which holds FeatureWork.TeamId) gains the static LeafUnitIdsOf(features), the distinct leaf unit ids under a set of Features, so each route that renders Features asks IUnitReader.NamesOf once per request instead of reading FeatureWork.Team; one owner for that projection, read by the controller and FeatureListRows call sites already declared S1 targets; no navigation or mapping change (S2 still removes FeatureWork.Team and Feature.Teams in this file)
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:13

Changed

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos, so the involved-team names come from IUnitReader instead of the Team graph; JSON shape and values unchanged; its production caller PortfolioController (already an S1 target) supplies unitReader.NamesOf
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:13

Changed

```text
S1 wiring: the constructor takes UnitNames (required) and passes it to CreateInvolvedTeamDtos for the involved-team names, the same change as PortfolioDto; JSON shape and values unchanged; callers are PortfolioExtensions.ToPortfolioSettingDto and test arrange rows already declared S1 targets
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:11

Changed

```text
S1 wiring: ToPortfolioSettingDto takes UnitNames (required) and forwards it to the PortfolioSettingDto constructor; callers PortfolioController and PortfolioExtensionsTest (both S1 targets) pass unitReader.NamesOf or a test UnitNames
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/TeamRepository\.cs\:81

Changed

```text
S1 driven adapter: NamesOf(teamIds) is the one no-tracking query (id and name only, UnitNames.None for an empty set) behind UnitReader.NamesOf, the IUnitReader member S1 adds; it lives on the Organisation repository UnitReader already delegates to, so no second owner of the Team-name query appears; no mapping change
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Touched model and service files each hold one type (FeatureWork, Feature, Portfolio, the services); LighthouseAppContext holds one type; no file of several types is touched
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

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs

Extend

```text
arrange through the navigation (D9)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureWork\.cs

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

```text
S10 rule list loses Feature.Teams and FeatureWork.Team
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

```text
Portfolio.Teams and GetTeams() are removed in S2 because GetTeams reads FeatureWork.Team, which S2 removes; Portfolio.LeafUnitIds (already present) is the id-based replacement and the existing owner of that fact.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs

Extend

```text
Six Teams_* rows assert the same teams as Portfolio.LeafUnitIds; Teams_SameTeamIdOnDifferentInstances_IsDeduplicatedById is deleted because with ids only it repeats Teams_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
Lines 332 and 339 assert team counts as Portfolio.LeafUnitIds and Feature.LeafUnitIdsOf; lines 723-937 assert FeatureWork[i].TeamId == teamN.Id instead of the removed FeatureWork.Team; line 3171 is a WorkItem initializer and does not change.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
Line 55 asserts the loaded portfolio's LeafUnitIds equal [team.Id]; line 56 (connection options through Portfolio.Teams) is deleted because it pinned the Team include that S1 dropped and Portfolio no longer reaches a Team.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
The inline list WhatTheSyncOwnsRatherThanTheOperator loses nameof(Portfolio.Teams), a shrink because the property is removed.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Extend

```text
Arrange helpers at lines 565 and 587 take the arranged Team instead of portfolio.Teams.Single(); no assertion changes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Mock set-up at line 113 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs

Extend

```text
Mock set-up at line 146 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs

Extend

```text
Mock set-up at line 147 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

```text
saves its Teams before building the Features (without the navigation EF no longer fills TeamId from an unsaved Team); deletes the Tracked<Team> == 1 row, which pinned the FeatureWork→Team include S1 dropped (D10)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest|FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~FastWithManyFeatures
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Build the EF model of LighthouseAppContext without a connection (SQLite and Postgres options) and read the FeatureWork entity type
```

```text
FeatureWork has no navigation to Team and Feature no Teams member; the FK on TeamId to Team keeps column TeamId, required, principal key Team.Id, DeleteBehavior.Cascade, and the unique index (FeatureId, TeamId)
```

```text
Today FeatureWork.Team is a navigation: the test is RED; a re-mapping that drops the FK, renames the column or changes the cascade also fails it
```

##### Promises

P1

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
Tests that build Features from Teams not yet saved now save their Teams first (arrange only). Reason: with FeatureWork.Team removed, EF no longer fixes up FeatureWork.TeamId from a Team inserted in the same SaveChanges, so such arranges fail on FK_FeatureWork_Teams_TeamId (SQLite FK 19 and Postgres). Production is unaffected: the only FeatureWork producers are the Feature(team, ...) constructors and Feature.AddOrUpdateWorkForTeam; its callers WorkItemService (lines ~766 and ~858) pass Teams loaded from the database (the work item's Team, and unitReader.AllTeams()); ForecastService.When builds an in-memory fake Feature that is never saved; the Team create paths (TeamsController, DemoDataFactory demo Team) build no Feature or FeatureWork in the same save. Checked by grep, not by a run.
```

```text
Host decision: in RepositoryConditionLookupOnBothProvidersTests the S2 crafter deletes the instance.Tracked<Team>() == 1 assertion of A_Feature_looked_up_by_a_condition_reads_and_tracks_only_its_own_graph. It pinned the FeatureWork→Team include that S1 already dropped (7ffe4bf94), hidden until now by the FK failure in its arrange, and fails on both providers (0 Teams tracked). Under D10's rule a row pinning a load the design already removed is deleted; with no navigation a Feature read cannot load a Team, which the S2 oracle proves.
```

##### Constraints

None.

##### Reuse

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DeliveryArchiveClosurePinIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

FeatureListParityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

PortfolioMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

TeamMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DeliveryCompletionForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

FeatureGraphReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

FeaturesWithReferenceIdsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

ForecastGatherReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Extend

```text
Arrange through the navigation (D9)
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

FeatureWork

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureWork\.cs\:1

Extend

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Extend

```text
S10 rule list loses Feature.Teams and FeatureWork.Team
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Extend

```text
Portfolio.Teams and GetTeams() are removed in S2 because GetTeams reads FeatureWork.Team, which S2 removes; Portfolio.LeafUnitIds (already present) is the id-based replacement and the existing owner of that fact.
```

PortfolioTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Extend

```text
Six Teams_* rows assert the same teams as Portfolio.LeafUnitIds; Teams_SameTeamIdOnDifferentInstances_IsDeduplicatedById is deleted because with ids only it repeats Teams_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce.
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Extend

```text
Lines 332 and 339 assert team counts as Portfolio.LeafUnitIds and Feature.LeafUnitIdsOf; lines 723-937 assert FeatureWork[i].TeamId == teamN.Id instead of the removed FeatureWork.Team; line 3171 is a WorkItem initializer and does not change.
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Extend

```text
Line 55 asserts the loaded portfolio's LeafUnitIds equal [team.Id]; line 56 (connection options through Portfolio.Teams) is deleted because it pinned the Team include that S1 dropped and Portfolio no longer reaches a Team.
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Extend

```text
The inline list WhatTheSyncOwnsRatherThanTheOperator loses nameof(Portfolio.Teams), a shrink because the property is removed.
```

DeliveriesControllerIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Extend

```text
Arrange helpers at lines 565 and 587 take the arranged Team instead of portfolio.Teams.Single(); no assertion changes.
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Mock set-up at line 113 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

FeatureOrderingPolicyChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Mock set-up at line 146 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

FeatureRankChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Mock set-up at line 147 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ForecastConfirmationRepositoryRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

DeliveryReadTracksNoForecastRowsRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ForecastRoundWritesThroughTheStoreRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ForecastRowsAreNotLoadedUnlessAskedRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ItemForecastStoreMaterialisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

DependencyVerdictIdentityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

PortfolioOwningTeamSaveIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

RbacExceptionEndpointsAuthorizationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Extend

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

RepositoryConditionLookupOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Extend

```text
saves its Teams before building the Features (without the navigation EF no longer fills TeamId from an unsaved Team); deletes the Tracked<Team> == 1 row, which pinned the FeatureWork→Team include S1 dropped (D10)
```

##### Impact

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeaturesWithReferenceIdsRelationalTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Changed

```text
Arrange through the navigation (D9)
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:1

Changed

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/FeatureWork\.cs\:1

Changed

```text
Declaration and mapping only: FeatureWork.Team and Feature.Teams removed, FK re-mapped navigation-less with the same column, constraint, index and cascade
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:1

Changed

```text
S10 rule list loses Feature.Teams and FeatureWork.Team
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Changed

```text
Portfolio.Teams and GetTeams() are removed in S2 because GetTeams reads FeatureWork.Team, which S2 removes; Portfolio.LeafUnitIds (already present) is the id-based replacement and the existing owner of that fact.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Changed

```text
Six Teams_* rows assert the same teams as Portfolio.LeafUnitIds; Teams_SameTeamIdOnDifferentInstances_IsDeduplicatedById is deleted because with ids only it repeats Teams_SameTeamAcrossMultipleFeatures_IsReturnedOnlyOnce.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Changed

```text
Lines 332 and 339 assert team counts as Portfolio.LeafUnitIds and Feature.LeafUnitIdsOf; lines 723-937 assert FeatureWork[i].TeamId == teamN.Id instead of the removed FeatureWork.Team; line 3171 is a WorkItem initializer and does not change.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Changed

```text
Line 55 asserts the loaded portfolio's LeafUnitIds equal [team.Id]; line 56 (connection options through Portfolio.Teams) is deleted because it pinned the Team include that S1 dropped and Portfolio no longer reaches a Team.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Changed

```text
The inline list WhatTheSyncOwnsRatherThanTheOperator loses nameof(Portfolio.Teams), a shrink because the property is removed.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:1

Changed

```text
Arrange helpers at lines 565 and 587 take the arranged Team instead of portfolio.Teams.Single(); no assertion changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Mock set-up at line 113 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Mock set-up at line 146 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Mock set-up at line 147 answers TeamIdsOf from Portfolio.LeafUnitIds instead of Portfolio.Teams ids; same values, no assertion changes.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeliveryReadTracksNoForecastRowsRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RbacExceptionEndpointsAuthorizationTests\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Changed

```text
saves its Teams before building the Features: without the navigation EF no longer fills TeamId from an unsaved Team; arrange only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Changed

```text
saves its Teams before building the Features (without the navigation EF no longer fills TeamId from an unsaved Team); deletes the Tracked<Team> == 1 row, which pinned the FeatureWork→Team include S1 dropped (D10)
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Touched model and service files each hold one type (FeatureWork, Feature, Portfolio, the services); LighthouseAppContext holds one type; no file of several types is touched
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

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
test of a reader that moves to FeaturesOfPortfolio; wiring and arrange only, assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
reader moves to FeaturesOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs

Create

```text
Work Items owner of Portfolio's rules over its Features
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
include no longer needed once readers move (Portfolio.Features)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Extend

```text
CreateInvolvedTeamDtos takes the leaf unit ids instead of reading Portfolio.LeafUnitIds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Extend

```text
constructor gains the Portfolio's leaf unit ids (Portfolio.LeafUnitIds goes)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Extend

```text
ToPortfolioSettingDto gains the leaf unit ids and passes them on
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Extend

```text
constructor gains IFeatureRepository; Get, settings and save read the Features and leaf unit ids from FeaturesOfPortfolio; the settings change releases the Features through PortfolioFeatures.Replace([]) over EveryFeatureOfPortfolio
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Extend

```text
constructor gains IFeatureListReader; the list reads each Portfolio's Features once; create passes no leaf unit ids
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Extend

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Extend

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
reads the leaf unit ids from FeaturesOfPortfolio instead of Portfolio.LeafUnitIds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs

Extend

```text
RecomputeRuleBasedDeliveries gains the Portfolio's Features as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Extend

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Extend

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Extend

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Extend

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
constructs DeliveriesController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
constructs DeliveriesController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
calls RecomputeRuleBasedDeliveries, which gains the Portfolio's Features as an argument (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Extend

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames; constructs PortfoliosController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Extend

```text
calls PortfolioSettingDto or ToPortfolioSettingDto, which gain the leaf unit ids (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
constructs DependencyRefreshReporter, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Feature gains IsHeldBy/IsNoLongerHeldBy so PortfolioController writes the join row from the Feature side without reaching Work Items' PortfolioFeatures (S3 host decision on Feature.cs).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs

Extend

```text
IFeatureListReader gains the batched FeaturesOfPortfolios read the list endpoints use instead of an N+1 (S3 batched-read decision).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
FeatureRepository implements the batched FeaturesOfPortfolios in one untracked query (S3 batched-read decision).
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs

Extend

```text
IWriteBackTriggerService's two Resolve methods take the Portfolio's Features as a second argument, because WriteBackTriggerService may not read them through an 8th constructor parameter (S107) and the Portfolio no longer carries them (S3 signature decision).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs

Extend

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs

Extend

```text
Specification's storage double answers EveryFeatureOfPortfolio from what storage holds, and its sizing reads take the Features of the Portfolio from storage instead of Portfolio.Features; same observations.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs

Extend

```text
Portfolio.LeafUnitIds goes in S3; its rows now pin Feature.LeafUnitIdsOf over the same Features (the rule moved to Work Items' Feature side), same expected ids.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs

Extend

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs

Extend

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

```text
Refresh-log test resolves services from a mocked provider: it now supplies IFeatureListReader (FeaturesHeldByThePortfolios) and IPortfolioRepository.FeatureCountOf, which the refresh path asks instead of portfolio.Features; arrange-only.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

```text
Relational test read a Portfolio's Features from the Portfolio load, which no longer includes them; it now reads them through FeatureRepository.FeaturesOfPortfolio, same expected names and unit ids.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs

Extend

```text
Shared Moq helpers for IFeatureRepository gain the EveryFeatureOfPortfolio/FeaturesOfPortfolio answers and HoldsWhatTheRefreshAdds/TheFeaturesAddedFor, so refresh tests read back the Features the refresh added now that the Portfolio no longer carries them.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/FeaturesHeldByThePortfolios\.cs

Create

```text
New test double of IFeatureListReader answering FeaturesOfPortfolio and the batched FeaturesOfPortfolios from the Features a test arranged on its Portfolios; the other reads throw NotSupportedException so an unexpected read fails loudly.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs

Extend

```text
Host decision 2: ApplicationEdgesBelowItOrIntoThePlatform list gains Promises.Application -> Services.Interfaces.Repositories.IFeatureListReader (DeliverySourceResolver and DeliveryRuleService read Features through the platform reader).
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs

Extend

```text
Host decision 3: PortfolioFeatures, born in Modules/WorkItems/Domain, goes on the Stays list.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
Host decision 5: the row 'Completion gives what a portfolio's features carried' takes its item population from IFeatureListReader.FeaturesOfPortfolio instead of PortfolioRepository.GetById(..).Features; checked not a self-comparison (expected side is the seeded rows), so moved, not deleted.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

```text
Test double only: the fake forecast run takes its feature ids from IFeatureListReader.FeaturesOfPortfolio, because ForecastUpdater hands over a Portfolio loaded without its Features; no assertion changes. Changed in the S3 commit; its S4 target stays.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

```text
Craft test of the new batched read FeatureRepository.FeaturesOfPortfolios on relational SQLite (load-shape rule); the S3 oracle is an IL rule and cannot observe grouping. Not an oracle change.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest|FullyQualifiedName~FastWithManyFeatures|FullyQualifiedName~PortfolioCatalogueReaderRelationalTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Run the IL rule over the compiled backend
```

```text
No production type outside the fixed exemption (Portfolio, LighthouseAppContext) reads Portfolio.Features, includes included; the inline list of users is empty and compared both ways; the exemption is checked one way; a made-up offender per list position is named; behaviour tests unchanged
```

```text
WorkItemService reading portfolio.Features, or PortfolioRepository including it, fails the rule naming it; RED today
```

##### Promises

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

```text
S3 ports (amended after the full filtered run, host-accepted): readers that only show or count use the existing IFeatureListReader.FeaturesOfPortfolio (untracked, forecast order, Portfolios included), FeaturesOfPortfolios, the D2 read FeaturesOfPortfolioWithoutTheirPortfolios, or IPortfolioRepository.FeatureCountOf. Every writer uses the existing IFeatureRepository.EveryFeatureOfPortfolio (tracked, Portfolios included), so the join rows are written from the Feature side and a tracked Feature is never met by an untracked copy of itself. The writers are: WorkItemService's refresh; PortfolioController's settings save that releases the Features; DeliveryRuleService's recompute (attaches the Features to a Delivery through delivery.ReplaceFeatures); DeliveriesController's delivery create and update (attach the chosen Features to a Delivery); DeliverySourceResolver (resolves the Features a Delivery is given). Reason for the last two: the full filtered run of 3a3c6e583 showed DeliveriesController and DeliverySourceResolver reading the Features untracked through IFeatureListReader and attaching them to a Delivery, so Add(delivery) met a second instance of the Portfolio ('another instance with the same key value is already being tracked'); the fix crafter moved both to EveryFeatureOfPortfolio, which is the writer rule applied, not a new rule. D3's untracked FeaturesOfPortfolio cannot carry a write.
```

```text
S3 PortfolioFeatures: Modules/WorkItems/Domain/PortfolioFeatures.cs, a sealed class over (Portfolio, IReadOnlyList<Feature>) with All, LeafUnitIds (computed live through Feature.LeafUnitIdsOf, because the refresh reads it after rewriting FeatureWork), ToExtrapolate, ToOverrideWithDefaultSize(states) and Replace(next), which drops the Portfolio from each Feature it no longer holds and adds it to each new one through Feature.Portfolios. Only Work Items code builds it; API code uses Feature.LeafUnitIdsOf, so no API type depends on a module's Domain and Models depends on no module.
```

```text
S3 leaves Portfolio.UpdateFeatures in place as the arrange-only writer; S4 removes it with the declaration. Portfolio.LeafUnitIds, GetFeaturesToExtrapolate and GetFeaturesToOverrideWithDefaultSize go in S3. Portfolio.Teams stays for S2. Reason: the spike measured 54 test compile errors from removing UpdateFeatures, all arrange edits that D9 already assigns to S4; with it kept, the test project has 62 errors in 26 files.
```

```text
S3 signature changes measured by the spike: PortfolioDto(portfolio, features, ordering, unitNames, readable); PortfolioSettingDto and ToPortfolioSettingDto gain the leaf unit ids before UnitNames (UnitNames keeps no order, so it cannot stand in); DtoExtensions.CreateInvolvedTeamDtos takes the ids; TeamExtensions.CreateTeamDto takes the Features by Portfolio. IDeliveryRuleService.RecomputeRuleBasedDeliveries does NOT change (superseded by the host decision on its pinned signature, recorded separately). Constructors gain IFeatureListReader: DeliveriesController, DeliveryRulesController, PortfoliosController, TeamController, TeamsController, DeliverySourceResolver, DependencyRefreshReporter, WriteBackTriggerService; PortfolioController and DeliveryRuleService gain IFeatureRepository (DeliveryRuleService is a writer, see host decision 1). WriteBackTriggerService would then break S107 (8 parameters), so the Features are an argument of its two Resolve methods (IWriteBackTriggerService.ResolveForecastWriteBackForPortfolio and ResolveFeatureWriteBackForPortfolio take (Portfolio, IReadOnlyList<Feature>)); no suppression.
```

```text
S3 list endpoints: PortfoliosController, TeamController and TeamsController need the Features of every Portfolio. The spike reads them one Portfolio at a time (N+1). The crafter adds one batched read to IFeatureListReader (the Features of several Portfolios grouped by Portfolio id, one query) and uses it on those three endpoints. Reason: KPI 13 targets a faster Portfolio load, which an N+1 would undo.
```

```text
Host decision 1 (amended after S3 craft, host-accepted): IDeliveryRuleService.RecomputeRuleBasedDeliveries keeps its pinned signature (Portfolio, RecordableDeliveries). DeliveryRuleService reads the Portfolio's Features itself through IFeatureRepository.EveryFeatureOfPortfolio (TRACKED), injected in its constructor, not through IFeatureListReader.FeaturesOfPortfolio. DeliveryRuleServiceApiPreservationTest (the ADR-012 pin) stays unchanged and no ADR changes. PortfolioUpdater, PortfolioUpdaterTest and ArchivedDeliveryStaleAggregateRaceIntegrationTest follow. Reason for the pin: callers of the rule service do not change shape; the Features the method needs are reachable from the Portfolio id, so widening the public signature buys nothing and would need an ADR amendment. Reason for the tracked read: the recompute attaches the Features to a Delivery (delivery.ReplaceFeatures), so it is a writer, and the design's writer rule gives writers the tracked repository; an untracked copy next to an already tracked Feature failed with 'cannot be tracked because another instance with the same key value is already being tracked' in the host-started ArchivedDeliveryStaleAggregateRace and RecurringBlackout tests. Supersedes the spike-measured re-size 'RecomputeRuleBasedDeliveries gains the Portfolio's Features' and the earlier IFeatureListReader choice.
```

```text
Host decision 2 (amended after the full filtered run, host-accepted): PromisesModuleBoundariesArchUnitTest's ApplicationEdgesBelowItOrIntoThePlatform list holds two edges for the Features of a Portfolio: DeliveryRuleService -> Lighthouse.Backend.Services.Interfaces.Repositories.IFeatureRepository and DeliverySourceResolver -> Lighthouse.Backend.Services.Interfaces.Repositories.IFeatureRepository (both tracked writer reads through EveryFeatureOfPortfolio, S3 ports decision). The edge DeliverySourceResolver -> IFeatureListReader recorded before is replaced, not kept: the crafter's fix injects IFeatureRepository into DeliverySourceResolver instead of IFeatureListReader, and the rule compares its inline list with the compiled code both ways, so the list entry follows the code (remove the IFeatureListReader edge, add the IFeatureRepository edge, exactly as the rule's failure names them). The rule file is an S3 target. Reason: each edge points into the platform repositories, which the rule's list already admits as a category; they replace a navigation into Work Items' graph, so no boundary is widened, and the reader/writer split follows the writer rule. Note: QuietWriteBackAcceptanceTest's fake forecast run takes its feature ids from IFeatureListReader.FeaturesOfPortfolio, because ForecastUpdater hands over a Portfolio loaded without its Features; a declared-target test-double edit.
```

```text
Host decision 3: WorkItemsMembershipArchUnitTest lists PortfolioFeatures on its Stays list. Reason: PortfolioFeatures is born in Modules/WorkItems/Domain (it holds Work Items' rules over a Portfolio's Features), so it is a Work Items type that stays there, and the rule demands every Work Items type in the compiled code be listed to move or to stay. The rule file is an S3 target.
```

```text
Host decision 4: ForecastUpdaterTest.Update_ShouldResolveWriteBackAgainstTheMappingsAndForecastsStoredAfterTheRound asserts on the Features passed as the Resolve argument (exactly the stored Feature) instead of resolved.Features. Same meaning: the write-back is resolved against the Feature as stored after the round; the Features no longer travel on the Portfolio but as the new second argument of IWriteBackTriggerService.ResolveForecastWriteBackForPortfolio. The test file is already an S3 target.
```

```text
Host decision 5: ItemForecastReaderRelationalTest row 'Completion gives what a portfolio's features carried' moves its reference read from PortfolioRepository.GetById(..).Features (empty in S3, because the Portfolio load no longer includes its Features) to IFeatureListReader.FeaturesOfPortfolio(portfolioId) on FeatureRepository. CHECK done by reading the test: the reference read only chooses WHICH items are compared; each compared item's answer from the reader under test (IItemForecastReader.ForecastsOf with the Completion choice) is checked against TheRowsSeededFor, the rows the test seeded itself. So the row never compares a read with itself, and it stays (MOVE, not DELETE). It keeps a case no other row pins: Completion over all four seeded items (the delivery row covers Completion over two items, the list row covers the four items with another choice). The test file becomes an S3 target (it was S2 and S4).
```

```text
Models/Feature.cs gains IsHeldBy(Portfolio) and IsNoLongerHeldBy(Portfolio), which write the Portfolio-Feature join row from the Feature side (add when absent, remove by Portfolio id). Reason: PortfolioController's settings save releases Features from a Portfolio; through these two methods it does so on the Feature itself and need not reach PortfolioFeatures in Modules/WorkItems/Domain, which the outside-types-reaching-the-domain rules forbid an API controller to use. PortfolioFeatures.Replace stays the Work Items owner of replacing a Portfolio's whole set.
```

```text
Batched read realised (refines the S3 list-endpoint decision): IFeatureListReader gains FeaturesOfPortfolios(IReadOnlyCollection<int> portfolioIds) returning IReadOnlyDictionary<int, IReadOnlyList<Feature>>, every asked id a key (empty list when none), each group read as FeaturesOfPortfolio reads it, untracked; FeatureRepository implements it with one query; the test double TestDoubles/FeaturesHeldByThePortfolios answers it per id. Used by PortfoliosController, TeamController and TeamsController so a list endpoint makes no N+1 Feature read.
```

```text
Host decision D1 (after the full filtered run): PortfolioRepositoryTest row GetById_OnARelationalDatabase_FiltersOnTheIdInTheQueryAndKeepsTheIncludes pinned the Features include of the Portfolio load, which S3 removes (D10: a row that pins a load the slice removes loses that part; the load is not restored to keep it green). The row keeps its name assertion (line ~312, found.Name is Wanted) and its id-filter assertion (line ~314, the Portfolios query contains WHERE p.Id = @), and drops the two Features-include assertions: found.Features has one item (line ~313) and some command reads FROM Features (line ~315). It is renamed so it no longer claims the includes: GetById_OnARelationalDatabase_FiltersOnTheIdInTheQuery. Its arrange (wanted.Features.Add) stays as written; S4 owns arrange edits on Portfolio.Features. The file is already an S3 target. No other row loses an assertion.
```

```text
Host decision D2 (designed after the full filtered run): the single-Portfolio page reads its Features without their Portfolios. FAILURE: Slice02OverviewReadsNamesAndCountsScenarios.Opening_Northwind_Payments_reads_Northwind_Payments_and_its_Features_not_the_rest_of_the_instance reads 2 Portfolios, not 1. CAUSE (read in the code): PortfolioController.Get loads the Portfolio through PortfolioRepository.OneWithoutForecasts (AsNoTrackingWithIdentityResolution), then reads FeatureRepository.FeaturesOfPortfolio, a second untracked query whose GetFeatures() includes Feature.Portfolios; identity resolution holds only inside one query, so the same Portfolio row (and any other Portfolio that shares a Feature) is materialised again. Before S3 the Features came inside the Portfolio load, so the Portfolio was one object. WHAT THE PAGE READS: PortfolioDto reads of each Feature only Id, Name, the FeatureWork leaf unit ids (Feature.LeafUnitIdsOf) and the fields IFeatureOrdering.Order compares (FeatureComparer over the order value or manual rank, then Id). It never reads Feature.Portfolios, and the page builds no FeatureDto: FeatureDto.Projects is built by FeatureListService, which keeps FeaturesOfPortfolio with the Portfolios, unchanged. CHANGE, for the crafter: (1) Services/Interfaces/Repositories/IFeatureListReader.cs gains IReadOnlyList<Feature> FeaturesOfPortfolioWithoutTheirPortfolios(int portfolioId), doc comment: the Features of one Portfolio in forecast order, each with its work per unit and what it depends on, but NOT its Portfolios: Feature.Portfolios is empty on everything returned, so nothing returned may name a Feature's Portfolios or be saved; nothing is tracked. (2) Services/Implementation/Repositories/FeatureRepository.cs implements it as UntrackedListRead(<Context.Features with Include(FeatureWork) and Include(DependsOnReferences), no Include(Portfolios)>.Where(feature => feature.Portfolios.Any(portfolio => portfolio.Id == portfolioId))); the Where is an EXISTS over the join table and materialises no Portfolio. Factor the two includes into one private query that GetFeatures() extends with Include(Portfolios), so the include list is written once; keep the S8733 pragma and its comment on the query that has more than one include. (3) API/PortfolioController.cs uses it at both show-only reads: Get (the features passed to PortfolioDto and to Feature.LeafUnitIdsOf) and the private LeafUnitIdsOf used by the settings page. The settings save that releases Features keeps EveryFeatureOfPortfolio. (4) Tests/TestDoubles/FeaturesHeldByThePortfolios.cs implements the new method by returning FeaturesOfPortfolio(portfolioId) (an in-memory double has no load to leave out). (5) Tests/API/PortfolioControllerTest.cs: the Mock<IFeatureRepository> setup at line ~1071 gains the same Returns for FeaturesOfPortfolioWithoutTheirPortfolios, so every existing row keeps its assertion. No other implementer exists: IFeatureRepository : IFeatureListReader is implemented only by FeatureRepository, and RepositoryLeakRatchetFixtures only takes the interface. All five files are already S3 targets. UNCHANGED: FeaturesOfPortfolio, FeaturesOfPortfolios, FeatureDto, PortfolioDto, the approved answers portfolio-northwind-platform and portfolio-northwind-platform-settings, and the Slice02 KPI test, which is not weakened and keeps both assertions (1 Portfolio; exactly the Payments Features as entities). REJECTED: (i) projecting the Portfolios' id and name for FeatureDto: this page builds no FeatureDto, and changing Feature.Portfolios' carrier reaches every FeatureDto reader (FeatureListService, the list endpoints) for no gain on this page; (ii) a SQL projection of id, name, order and leaf unit ids: the KPI row requires the Payments Features materialised as entities (Materialised.Of<Feature> equals FeaturesOfNorthwindPayments), so it would fail the row's other half; (iii) a tracked read with fix-up (EveryFeatureOfPortfolio): the Portfolio is loaded untracked so nothing fixes up to it, it would still read other Portfolios that share a Feature, and the writer rule keeps tracked reads for writers. NOT CHANGED: the list endpoints (PortfoliosController, TeamController, TeamsController) keep FeaturesOfPortfolios, which groups by Feature.Portfolios in memory and so needs them; no KPI row counts Portfolios there. FALSIFIER: the Slice02 row goes GREEN; pointing PortfolioController.Get back at FeaturesOfPortfolio makes it RED again with 'Opening one Portfolio read other Portfolios too'.
```

```text
Slice-review finding 2 (host decision): FeatureRepository.FeaturesOfPortfolios, the batched read behind the list endpoints, ran against no real database. The crafter extends FeatureListReaderRelationalTest with relational SQLite rows for it (two Portfolios sharing a Feature; a Portfolio with none is a key with an empty list; empty id list; every asked id a key; one query). This is a craft test of a new read under the load-shape rule, not an oracle change: the S3 oracle is an IL rule and cannot see grouping. Finding 1: ForecastUpdaterTest verify of FeatureCountOf asserts the real call count, not Times.AtMost(int.MaxValue), which cannot fail.
```

##### Constraints

None.

##### Reuse

PortfolioDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

FeatureSourceCapabilityArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DeliverySourceResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DefaultFeatureSizingOverrideStatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

DependencyRefreshReporterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

ZeroDefaultFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Extend

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

PortfolioDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

TeamExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

DeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

DeliverySourceResolver

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

DependencyRefreshReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Extend

```text
Reader moves to FeaturesOfPortfolio
```

PortfolioFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs\:1

CreateNew

```text
No Work Items type holds a Portfolio's Features; DefaultSizeGuess owns only the size-guess settings
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
include no longer needed once readers move (Portfolio.Features)
```

DtoExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs\:1

Extend

```text
CreateInvolvedTeamDtos takes the leaf unit ids instead of reading Portfolio.LeafUnitIds
```

PortfolioSettingDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs\:1

Extend

```text
constructor gains the Portfolio's leaf unit ids (Portfolio.LeafUnitIds goes)
```

PortfolioExtensions

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs\:1

Extend

```text
ToPortfolioSettingDto gains the leaf unit ids and passes them on
```

PortfolioController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs\:1

Extend

```text
constructor gains IFeatureRepository; Get, settings and save read the Features and leaf unit ids from FeaturesOfPortfolio; the settings change releases the Features through PortfolioFeatures.Replace([]) over EveryFeatureOfPortfolio
```

PortfoliosController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs\:1

Extend

```text
constructor gains IFeatureListReader; the list reads each Portfolio's Features once; create passes no leaf unit ids
```

TeamController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs\:1

Extend

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

TeamsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs\:1

Extend

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Extend

```text
reads the leaf unit ids from FeaturesOfPortfolio instead of Portfolio.LeafUnitIds
```

IDeliveryRuleService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs\:1

Extend

```text
RecomputeRuleBasedDeliveries gains the Portfolio's Features as an argument
```

BaselineSettingsDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

EstimationFieldDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

PortfolioSettingDtoCompatibilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

StateMappingDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

NewPortfolioStartingValueTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

FeatureLevelSettingsInRecordsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
Test or helper of a moved reader; arrange and construction only, assertions unchanged
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Extend

```text
Feature gains IsHeldBy/IsNoLongerHeldBy so PortfolioController writes the join row from the Feature side without reaching Work Items' PortfolioFeatures (S3 host decision on Feature.cs).
```

IFeatureListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Extend

```text
IFeatureListReader gains the batched FeaturesOfPortfolios read the list endpoints use instead of an N+1 (S3 batched-read decision).
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
FeatureRepository implements the batched FeaturesOfPortfolios in one untracked query (S3 batched-read decision).
```

IWriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Extend

```text
IWriteBackTriggerService's two Resolve methods take the Portfolio's Features as a second argument, because WriteBackTriggerService may not read them through an 8th constructor parameter (S107) and the Portfolio no longer carries them (S3 signature decision).
```

Slice01WriteBackCollectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:18

Extend

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

OneRefreshPerUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Extend

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

IncrementalSourceCapabilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:1

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Extend

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

Slice02ParentFromLinkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:32

Extend

```text
Specification's storage double answers EveryFeatureOfPortfolio from what storage holds, and its sizing reads take the Features of the Portfolio from storage instead of Portfolio.Features; same observations.
```

PortfolioTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Extend

```text
Portfolio.LeafUnitIds goes in S3; its rows now pin Feature.LeafUnitIdsOf over the same Features (the rule moved to Work Items' Feature side), same expected ids.
```

FeatureOrderingPolicyChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

FeatureRankChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Extend

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Extend

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

RefreshLogKeepsTheSyncModeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

Extend

```text
Refresh-log test resolves services from a mocked provider: it now supplies IFeatureListReader (FeaturesHeldByThePortfolios) and IPortfolioRepository.FeatureCountOf, which the refresh path asks instead of portfolio.Features; arrange-only.
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Extend

```text
Relational test read a Portfolio's Features from the Portfolio load, which no longer includes them; it now reads them through FeatureRepository.FeaturesOfPortfolio, same expected names and unit ids.
```

FeatureRepositoryDoubles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Extend

```text
Shared Moq helpers for IFeatureRepository gain the EveryFeatureOfPortfolio/FeaturesOfPortfolio answers and HoldsWhatTheRefreshAdds/TheFeaturesAddedFor, so refresh tests read back the Features the refresh added now that the Portfolio no longer carries them.
```

FeaturesHeldByThePortfolios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/FeaturesHeldByThePortfolios\.cs\:1

CreateNew

```text
New test double of IFeatureListReader answering FeaturesOfPortfolio and the batched FeaturesOfPortfolios from the Features a test arranged on its Portfolios; the other reads throw NotSupportedException so an unexpected read fails loudly.
```

PromisesModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Host decision 2: ApplicationEdgesBelowItOrIntoThePlatform list gains Promises.Application -> Services.Interfaces.Repositories.IFeatureListReader (DeliverySourceResolver and DeliveryRuleService read Features through the platform reader).
```

WorkItemsMembershipArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Extend

```text
Host decision 3: PortfolioFeatures, born in Modules/WorkItems/Domain, goes on the Stays list.
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Extend

```text
Host decision 5: the row 'Completion gives what a portfolio's features carried' takes its item population from IFeatureListReader.FeaturesOfPortfolio instead of PortfolioRepository.GetById(..).Features; checked not a self-comparison (expected side is the seeded rows), so moved, not deleted.
```

QuietWriteBackAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Extend

```text
Test double only: the fake forecast run takes its feature ids from IFeatureListReader.FeaturesOfPortfolio, because ForecastUpdater hands over a Portfolio loaded without its Features; no assertion changes. Changed in the S3 commit; its S4 target stays.
```

Slice00OneForecastPerBatchScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

FasterUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

Slice06SizeWarningInTheLogScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

DeliveryArchiveClosurePinIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

PortfolioDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:1

Extend

```text
Extends the existing test class: its test-side read of the Portfolio's Features moves from portfolio.Features to Work Items (IFeatureListReader/IFeatureRepository); arrange and assertions unchanged; no new test type
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Extend

```text
Existing relational reader test class of IFeatureListReader already owns the relational rows for this reader; FeaturesOfPortfolios is a member of the same reader, so its rows join it instead of a new class.
```

##### Impact

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingOverrideStatesTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/ZeroDefaultFeatureSizeTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:1

Changed

```text
Test of a moved reader; wiring and arrange only, assertions unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioDto\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/TeamExtensions\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryRuleService\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliverySourceResolver\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Changed

```text
Reader moves to FeaturesOfPortfolio
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/PortfolioFeatures\.cs\:1

Changed

```text
New Work Items owner of Portfolio's rules over its Features
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Changed

```text
include no longer needed once readers move (Portfolio.Features)
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DtoExtensions\.cs

Changed

```text
CreateInvolvedTeamDtos takes the leaf unit ids instead of reading Portfolio.LeafUnitIds
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/PortfolioSettingDto\.cs

Changed

```text
constructor gains the Portfolio's leaf unit ids (Portfolio.LeafUnitIds goes)
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/Helpers\/PortfolioExtensions\.cs

Changed

```text
ToPortfolioSettingDto gains the leaf unit ids and passes them on
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioController\.cs

Changed

```text
constructor gains IFeatureRepository; Get, settings and save read the Features and leaf unit ids from FeaturesOfPortfolio; the settings change releases the Features through PortfolioFeatures.Replace([]) over EveryFeatureOfPortfolio
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfoliosController\.cs

Changed

```text
constructor gains IFeatureListReader; the list reads each Portfolio's Features once; create passes no leaf unit ids
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamController\.cs

Changed

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamsController\.cs

Changed

```text
constructor gains IFeatureListReader; passes the Features by Portfolio to CreateTeamDto
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Changed

```text
reads the leaf unit ids from FeaturesOfPortfolio instead of Portfolio.LeafUnitIds
```

production\-source

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/IDeliveryRuleService\.cs

Changed

```text
RecomputeRuleBasedDeliveries gains the Portfolio's Features as an argument
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Changed

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Changed

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Changed

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Changed

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Changed

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Changed

```text
constructs DeliveriesController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Changed

```text
constructs DeliveriesController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Changed

```text
S8 null-forgiving rule fires once the PortfolioSettingDto call changes; builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Changed

```text
calls RecomputeRuleBasedDeliveries, which gains the Portfolio's Features as an argument (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DefaultFeatureSizing\/NewPortfolioStartingValueTest\.cs

Changed

```text
builds PortfolioSettingDto, which gains the Portfolio's leaf unit ids before its UnitNames; constructs PortfoliosController, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/FeatureLevelSettingsInRecordsTest\.cs

Changed

```text
calls PortfolioSettingDto or ToPortfolioSettingDto, which gain the leaf unit ids (measured by the S3 spike compile at 069105a58)
```

test\-source

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Changed

```text
constructs DependencyRefreshReporter, whose constructor gains IFeatureListReader (measured by the S3 spike compile at 069105a58)
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Feature gains IsHeldBy/IsNoLongerHeldBy so PortfolioController writes the join row from the Feature side without reaching Work Items' PortfolioFeatures (S3 host decision on Feature.cs).
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Changed

```text
IFeatureListReader gains the batched FeaturesOfPortfolios read the list endpoints use instead of an N+1 (S3 batched-read decision).
```

source

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
FeatureRepository implements the batched FeaturesOfPortfolios in one untracked query (S3 batched-read decision).
```

interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Changed

```text
IWriteBackTriggerService's two Resolve methods take the Portfolio's Features as a second argument, because WriteBackTriggerService may not read them through an 8th constructor parameter (S107) and the Portfolio no longer carries them (S3 signature decision).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:1

Changed

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Changed

```text
Test caller of IWriteBackTriggerService's Resolve methods: passes the Portfolio's Features as the new second argument; a compile-only arrange edit, behaviour asserted unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Changed

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Changed

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Changed

```text
Acceptance recorder/test read a Portfolio's Features through portfolio.Features, which the Portfolio load no longer fills; it now asks IFeatureRepository.EveryFeatureOfPortfolio(portfolio.Id) (plus the IFeatureListReader registration where its host needs it); the recorded numbers do not change.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Changed

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Changed

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Changed

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Changed

```text
Acceptance host wiring: registers FeatureRepository as IFeatureRepository and the same scoped instance as IFeatureListReader in the test's service collection, because services built there now ask for a Portfolio's Features: DeliveryRuleService (a writer) and the refresh's writer read through IFeatureRepository, DeliverySourceResolver through IFeatureListReader; arrange-only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Changed

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Application\/IncrementalSourceCapabilityTest\.cs\:1

Changed

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:1

Changed

```text
The Work Items refresh reads back a Portfolio's Features through IFeatureRepository.EveryFeatureOfPortfolio instead of portfolio.Features, so the test's feature repository double answers that read (HoldsWhatTheRefreshAdds / an EveryFeatureOfPortfolio setup) and the assertion reads the refreshed Feature from what the refresh added; same observation.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ParentFromIssueLinks\/Slice02ParentFromLinkSpecifications\.cs\:1

Changed

```text
Specification's storage double answers EveryFeatureOfPortfolio from what storage holds, and its sizing reads take the Features of the Portfolio from storage instead of Portfolio.Features; same observations.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:1

Changed

```text
Portfolio.LeafUnitIds goes in S3; its rows now pin Feature.LeafUnitIdsOf over the same Features (the rule moved to Work Items' Feature side), same expected ids.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:1

Changed

```text
Portfolio.LeafUnitIds goes in S3; the arrange now computes the leaf unit ids with Feature.LeafUnitIdsOf(portfolio.Features); arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Changed

```text
Forecasting unit test: the forecast service now reads a Portfolio's Features through IFeatureListReader.FeaturesOfPortfolio, so the feature repository mock answers that read with the Features the test arranged on the Portfolio; arrange-only, assertions unchanged.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:1

Changed

```text
Refresh-log test resolves services from a mocked provider: it now supplies IFeatureListReader (FeaturesHeldByThePortfolios) and IPortfolioRepository.FeatureCountOf, which the refresh path asks instead of portfolio.Features; arrange-only.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Changed

```text
Relational test read a Portfolio's Features from the Portfolio load, which no longer includes them; it now reads them through FeatureRepository.FeaturesOfPortfolio, same expected names and unit ids.
```

test\-helper

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Changed

```text
Shared Moq helpers for IFeatureRepository gain the EveryFeatureOfPortfolio/FeaturesOfPortfolio answers and HoldsWhatTheRefreshAdds/TheFeaturesAddedFor, so refresh tests read back the Features the refresh added now that the Portfolio no longer carries them.
```

test\-helper

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/FeaturesHeldByThePortfolios\.cs\:1

Changed

```text
New test double of IFeatureListReader answering FeaturesOfPortfolio and the batched FeaturesOfPortfolios from the Features a test arranged on its Portfolios; the other reads throw NotSupportedException so an unexpected read fails loudly.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PromisesModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
Host decision 2: ApplicationEdgesBelowItOrIntoThePlatform list gains Promises.Application -> Services.Interfaces.Repositories.IFeatureListReader (DeliverySourceResolver and DeliveryRuleService read Features through the platform reader).
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/WorkItemsMembershipArchUnitTest\.cs\:1

Changed

```text
Host decision 3: PortfolioFeatures, born in Modules/WorkItems/Domain, goes on the Stays list.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Changed

```text
Host decision 5: the row 'Completion gives what a portfolio's features carried' takes its item population from IFeatureListReader.FeaturesOfPortfolio instead of PortfolioRepository.GetById(..).Features; checked not a self-comparison (expected side is the seeded rows), so moved, not deleted.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Changed

```text
Test double only: the fake forecast run takes its feature ids from IFeatureListReader.FeaturesOfPortfolio, because ForecastUpdater hands over a Portfolio loaded without its Features; no assertion changes. Changed in the S3 commit; its S4 target stays.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice06SizeWarningInTheLogScenarios\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:1

Changed

```text
reads the Portfolio's Features through Work Items; the Portfolio load no longer includes them; test read only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Changed

```text
Gains relational rows for FeaturesOfPortfolios: two Portfolios sharing a Feature each list it; a Portfolio with no Features is a key with an empty list; an empty id list gives an empty map; every asked id is a key; the batch runs as one query.
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
Touched model and service files each hold one type (FeatureWork, Feature, Portfolio, the services); LighthouseAppContext holds one type; no file of several types is touched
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

###### Y5

Stressor

```text
Assumption: tests that arrange a Portfolio's Features through UpdateFeatures or Features.Add keep their meaning once readers ask Work Items
```

```text
Behaviour tests assert the same answers
```

```text
Arrange edits that store the Features or set up the mocked reader
```

```text
A changed assertion, or a test deleted to go green
```

```text
Not measured: the spike's test project did not compile, so Test-Fast was not run; 46 compiling test files arrange Portfolio.Features and may fail at runtime (listed in /home/benjamin/.cache/nwdes/story-6395-s13b/s3-failures.txt). Each one that fails is an S3 arrange edit.
```

crafter

###### Y6

Stressor

```text
Assumption: deleting a Portfolio still removes its join rows once PortfolioRepository.Remove no longer includes Features
```

```text
No join row outlives a deleted Portfolio
```

```text
The database cascade on the join table removes them (relational providers)
```

```text
A join row left behind, or an EF error on delete
```

```text
InMemory does not cascade untracked rows; PortfolioDeleteSerialisationTests and PortfolioRepositoryTest would show it; not measured in the spike
```

crafter

##### Architectural tests

None.

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Extend

```text
Arrange stores the Features explicitly; letting go of every Feature removes the links from the Feature side
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Extend

```text
Arrange stores both Portfolios' Features explicitly; dropping a Feature from a Portfolio loads the Feature with its Portfolios and removes the link there
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs

Extend

```text
Adds a Feature to a stored Portfolio: links from the Feature side and stores the Feature explicitly
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeletionIntegrationTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs

Extend

```text
Stored Features are added explicitly; the faked unchanged-forecast outcome takes the Feature ids from the database, because the Portfolio it is handed holds no Features
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Extend

```text
The S10 list loses Portfolio.Features
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Extend

```text
Its stored-collection exclusion list names Portfolio.Features; the entry goes with the property (the list becomes empty, nothing loosened)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs

Extend

```text
Arrange holds the Feature on the Portfolio from the Feature side once; the extra feature.Portfolios.Add of the same Portfolio double-counts it (forecast ran twice)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs

Extend

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in the full run)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Extend

```text
Arrange links Features from the Feature side and stores them explicitly; GetProjectById_ProjectHasInvolvedTeams and GetProjectById_ProjectHasFeatures read the loaded Portfolio's Features, so they read the Features of the Portfolio through FeatureRepository instead
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs

Extend

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Join mapped one-sided: HasMany(f => f.Portfolios).WithMany() with the explicit FeaturePortfolio UsingEntity; table, PortfoliosId/FeaturesId columns, key, index and both cascades unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Extend

```text
Removes the Features declaration and UpdateFeatures; Feature.Portfolios is the only side of the link
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/PortfolioFeaturesJoinWithoutANavigationTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter FullyQualifiedName~PortfolioFeaturesJoinWithoutANavigationTest|FullyQualifiedName~NoNavigationIntoAnotherContextsEntityArchUnitTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~FastWithManyFeatures
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Build the EF model without a connection and read the Portfolio entity type and the FeaturePortfolio join entity
```

```text
Portfolio has no Features navigation; Feature.Portfolios remains; FeaturePortfolio keeps columns PortfoliosId and FeaturesId, both FKs cascading
```

```text
Today Portfolio.Features is a skip navigation: RED; a dropped navigation that renames a join column or changes a cascade also fails it
```

##### Promises

P2

P3

P4

#### Prefactoring

```text
L1 test-arrange move: every test that holds Features through Portfolio.Features or UpdateFeatures links them from the Feature side (IsHeldBy), keeps its own list and stores Features explicitly, while the navigation still exists; makes the removal commit a four-file change
```

```text
Every existing test outcome: the full filtered dotnet test stays green with no assertion change beyond the D10 rows named in the S4 decisions
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration
```

#### Records

##### Decisions

```text
Mapping without the navigation: modelBuilder.Entity<Feature>().HasMany(f => f.Portfolios).WithMany().UsingEntity("FeaturePortfolio", ...) with the existing explicit PortfoliosId/FeaturesId foreign keys, key, index and both cascades. Measured in the scratch spike: production compiles with no other change (S3 left no production reader) and NoPendingModelChangesTest stays green unmodified on Sqlite and on Postgres in the full filtered run.
```

```text
Tests arrange the Portfolio-Feature link from the Feature side: feature.IsHeldBy(portfolio) to hold, IsNoLongerHeldBy or Feature.Portfolios.RemoveAll to let go; a test that needs the set keeps its own List<Feature>, and test doubles answer from that list. No test-side substitute for Portfolio.Features (no static holder keyed on the Portfolio): the spike used one only to measure the breakage; it is not part of the design.
```

```text
EF arrange stores Features explicitly (context.Features.Add or the Feature repository) before saving. Measured reason: without Portfolio.Features EF no longer discovers the Features from the saved Portfolio, so they were never inserted; that caused about 120 of the 129 first full-run failures (FK failure, empty reads, Feature id 0). A Feature added with a new Portfolio in Feature.Portfolios inserts that Portfolio too. Feature.IsHeldBy compares Portfolios by id, so a Feature held by two Portfolios is linked only after both Portfolios are saved (two unsaved Portfolios both have id 0 and the second link is skipped).
```

```text
Rows that change beyond arrange (D10): PortfolioRepositoryTest GetProjectById_ProjectHasInvolvedTeams_LoadsCorrectlyFromDatabase and GetProjectById_ProjectHasFeatures_LoadsCorrectlyFromDatabase asserted the loaded Portfolio's Features; they read the Portfolio's Features through FeatureRepository (IFeatureListReader.FeaturesOfPortfolio) on the same database instead, keeping their leaf-unit-id and count assertions. FeatureRankChangedForecastTriggerHandlerTest drops its second feature.Portfolios.Add of the same Portfolio (IsHeldBy already links it; doubled, the forecast ran twice). ForecastRoundsKeepTheirRefreshLogEntryTest's faked unchanged outcome takes the Feature ids from the database. FetchShapingPropertyGuardTest's stored-collection exclusion list loses nameof(Portfolio.Features). No other row loses an assertion.
```

```text
Size and order: 76 files (Portfolio.cs, LighthouseAppContext.cs, NavigationsIntoAnotherContext.cs, FetchShapingPropertyGuardTest.cs and 72 test files), about 240 compile sites, mechanical, under a day with the spike diff as the map of sites. The crafter makes two commits: first a behaviour-free test commit moving every arrange off Portfolio.Features/UpdateFeatures while the navigation still exists (full filtered suite green), then the removal commit. One slice; no re-cut.
```

```text
The spike's test-only PortfolioHeldFeatures (a ConditionalWeakTable keyed on the Portfolio) does not ship: it would bring Portfolio.Features back as a hidden side table that tests share and that no database read fills. The crafter instead, per site: keeps a local List<Feature> of the Features the test links; links each from the Feature side with feature.IsHeldBy(portfolio); in EF-backed tests adds those Features to the context or the Feature repository before saving (saving the Portfolios first where one Feature is held by two new Portfolios); and lets test doubles (FeaturesHeldByThePortfolios, Moq setups) answer from that local list. No new support file in TestDoubles.
```

##### Constraints

None.

##### Reuse

IsHeldBy

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:117

Reuse

```text
The Work Items side writer of the Portfolio link; every test arrange that held a Feature through Portfolio.Features or UpdateFeatures links through it (IsNoLongerHeldBy to let go)
```

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:28

Extend

```text
Owner of the FeaturePortfolio mapping; the explicit UsingEntity pinned by S10 stays, WithMany(p => p.Features) becomes WithMany()
```

Portfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs\:5

Extend

```text
Owner of the removed navigation and UpdateFeatures; both go
```

ForecastRoundsKeepTheirRefreshLogEntryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs\:46

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:22

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:23

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:18

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

BaselineSettingsDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs\:7

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

EstimationFieldDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs\:8

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs\:8

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioSettingDtoCompatibilityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs\:23

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

SettingsOwnerDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs\:20

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

StateMappingDtoRoundTripTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs\:7

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioExtensionsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs\:14

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:30

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ArchivedDeliveryStaleAggregateRaceIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs\:32

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ArchivedDeliveryWriteRefusalIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:32

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveriesControllerIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs\:14

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveryArchiveClosurePinIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:27

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveryFeatureSelectionScopeIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:31

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

BenchmarkPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FasterUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs\:56

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FastWithManyFeaturesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:41

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:23

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

Slice05LighterRoundsScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs\:31

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastedStartDateAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:78

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

StartForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:36

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs\:26

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioOwningTeamSaveIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs\:19

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

RecurringBlackoutRulesDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:20

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastWhileItUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:38

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamDeleteSerialisationTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs\:27

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamDeletionIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeletionIntegrationTest\.cs\:9

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfoliosControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs\:26

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs\:31

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

NavigationsIntoAnotherContext

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs\:8

Extend

```text
S10 list, one rule per law: loses Portfolio.Features
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:40

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FeatureSourceCapabilityArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs\:20

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FetchShapingPropertyGuardTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs\:33

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

CycleTimeOutliersWireContractTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs\:16

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:34

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:34

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

LighterRoundsOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs\:30

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs\:5

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:32

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:30

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:30

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:29

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:21

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:21

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:24

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FeatureOrderingPolicyChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs\:28

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

FeatureRankChangedForecastTriggerHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs\:27

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:22

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:19

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:30

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveryRuleServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs\:11

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliverySourceResolverTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs\:18

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:31

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DependencyRefreshReporterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:20

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

WorkItemServiceFetchDecisionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs\:17

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

WorkItemServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs\:21

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeliveryRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs\:8

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs\:33

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

RefreshLogKeepsTheSyncModeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs\:31

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamDataRefreshedGoldTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs\:12

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

DeletionTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs\:14

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

PortfolioRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs\:18

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

TeamRepositoryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs\:9

Extend

```text
Existing test class keeps its rows; only its arrange (or the named D10 row) changes
```

Slice01WriteBackCollectionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs\:18

Extend

```text
Existing test class keeps its rows; only its arrange changes
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:18

Extend

```text
Existing test class keeps its rows; only its arrange changes
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:19

Extend

```text
Existing test class keeps its rows; only its arrange changes
```

FeaturesOfPortfolio

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:15

Reuse

```text
Assertions that read a stored Portfolio's Features read them here; S3 moved every production reader
```

##### Impact

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/BaselineSettingsDtoTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/EstimationFieldDtoTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioDtoTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/PortfolioSettingDtoCompatibilityTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/SettingsOwnerDtoRoundTripTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/StateMappingDtoRoundTripTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/PortfolioExtensionsTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryStaleAggregateRaceIntegrationTest\.cs

Changed

```text
Arrange stores the Features explicitly; letting go of every Feature removes the links from the Feature side
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveriesControllerIntegrationTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Changed

```text
Arrange stores both Portfolios' Features explicitly; dropping a Feature from a Portfolio loads the Feature with its Portfolios and removes the link there
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/BenchmarkPortfolio\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs

Changed

```text
Adds a Feature to a stored Portfolio: links from the Feature side and stores the Feature explicitly
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FasterUpdates\/FasterUpdatesAcceptanceTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioDeleteSerialisationTests\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/PortfolioOwningTeamSaveIntegrationTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/Slice01WriteBackCollectionSpecifications\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeleteSerialisationTests\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TeamDeletionIntegrationTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfoliosControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamsControllerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs

Changed

```text
Stored Features are added explicitly; the faked unchanged-forecast outcome takes the Feature ids from the database, because the Portfolio it is handed holds no Features
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NavigationsIntoAnotherContext\.cs

Changed

```text
The S10 list loses Portfolio.Features
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureSourceCapabilityArchUnitTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FetchShapingPropertyGuardTest\.cs

Changed

```text
Its stored-collection exclusion list names Portfolio.Features; the entry goes with the property (the list becomes empty, nothing loosened)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/CycleTimeOutliersWireContractTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/PortfolioTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureOrderingPolicyChangedForecastTriggerHandlerTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/Policies\/FeatureRankChangedForecastTriggerHandlerTest\.cs

Changed

```text
Arrange holds the Feature on the Portfolio from the Feature side once; the extra feature.Portfolios.Add of the same Portfolio double-counts it (forecast ran twice)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryRuleServiceTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliverySourceResolverTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceFetchDecisionTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/WorkItemServiceTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Repository\/DeliveryRepositoryTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdaterTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RefreshLogKeepsTheSyncModeTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DomainEvents\/TeamDataRefreshedGoldTest\.cs

Changed

```text
EF arrange: compile edit plus explicit store; the Features were inserted only by graph discovery from Portfolio.Features, so without it they were never saved (FK failure, empty reads, Feature id 0 in 
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioRepositoryTest\.cs

Changed

```text
Arrange links Features from the Feature side and stores them explicitly; GetProjectById_ProjectHasInvolvedTeams and GetProjectById_ProjectHasFeatures read the loaded Portfolio's Features, so they read
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/TeamRepositoryTest\.cs

Changed

```text
Compile edit only: arrange or test double used Portfolio.Features/UpdateFeatures as a holder; links from the Feature side (IsHeldBy) and keeps its own list; no assertion changes
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Changed

```text
Join mapped one-sided: HasMany(f => f.Portfolios).WithMany() with the explicit FeaturePortfolio UsingEntity; table, PortfoliosId/FeaturesId columns, key, index and both cascades unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Portfolio\.cs

Changed

```text
Removes the Features declaration and UpdateFeatures; Feature.Portfolios is the only side of the link
```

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

None.

docs\/feature\/story\-6395\-s13\-aggregate\-boundaries\-in\-persistence\/design\/kpi13\-measurements\.md

#### Verification

```text
grep -n B5 docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/design/kpi13-measurements.md
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Maintainer reads kpi13-measurements.md
```

```text
Unit side and Portfolio load after-run on a fresh baseline copy recorded; catalogue entries closed
```

```text
Missing after-run row
```

##### Promises

P5

#### Prefactoring

None.

#### Records

##### Decisions

None.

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
Touched model and service files each hold one type (FeatureWork, Feature, Portfolio, the services); LighthouseAppContext holds one type; no file of several types is touched
```

reuse

```text
S5 changes no code: KPI 13 after-run and catalogue entries are documents
```

impact

```text
No code target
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
